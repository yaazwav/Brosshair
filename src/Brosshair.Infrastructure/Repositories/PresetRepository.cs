using System.Text.Json;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure.Storage;

namespace Brosshair.Infrastructure.Repositories;

public sealed class PresetFileEnvelope
{
    public int SchemaVersion { get; set; } = 1;
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<Preset> Presets { get; set; } = new();
}

public sealed record PresetImportResult(int Added, int Renamed);

/// <summary>
/// Merges the immutable built-in catalog with user presets stored on disk. Built-in presets can
/// never be deleted or overwritten; all writes go through atomic, backed-up JSON persistence.
/// </summary>
public sealed class PresetRepository
{
    private readonly AppPaths _paths;
    private readonly JsonFileStore _store;
    private readonly IAppLogger _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<Preset> _custom = new();

    public PresetRepository(AppPaths paths, JsonFileStore store, IAppLogger logger)
    {
        _paths = paths;
        _store = store;
        _logger = logger;
    }

    public IReadOnlyList<Preset> BuiltIns => BuiltInPresetCatalog.Presets;
    public IReadOnlyList<Preset> CustomPresets => _custom.AsReadOnly();
    public string PresetsPath => _paths.PresetsFile;

    public event EventHandler? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _custom.Clear();
            var envelope = await _store.LoadAsync<PresetFileEnvelope>(_paths.PresetsFile, cancellationToken).ConfigureAwait(false);
            if (envelope?.Presets is null) return;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var preset in envelope.Presets)
            {
                if (preset is null) continue;
                preset.Style ??= CrosshairStyle.CreateDefault();
                preset.IsBuiltIn = false;
                preset.Id = string.IsNullOrWhiteSpace(preset.Id) || seen.Contains(preset.Id)
                    ? Guid.NewGuid().ToString("N")
                    : preset.Id;
                seen.Add(preset.Id);
                preset.Name = string.IsNullOrWhiteSpace(preset.Name) ? "Recovered crosshair" : preset.Name.Trim();
                preset.Category = string.IsNullOrWhiteSpace(preset.Category) ? PresetCategories.Custom : preset.Category;
                preset.Description ??= string.Empty;
                preset.Style.ClampInPlace();
                _custom.Add(preset);
            }
            _logger.Info($"Loaded {_custom.Count} custom preset(s).");
        }
        finally
        {
            _gate.Release();
        }
    }

    public IReadOnlyList<Preset> GetAll()
    {
        var list = new List<Preset>(BuiltIns.Count + _custom.Count);
        list.AddRange(BuiltIns);
        list.AddRange(_custom);
        return list;
    }

    public Preset? Find(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return BuiltIns.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? _custom.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Preset> SaveCustomAsync(Preset preset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(preset);
        preset.Validate();
        if (preset.IsBuiltIn) throw new InvalidOperationException("Yerleşik hazır ayarların üzerine yazılamaz.");

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var duplicateName = _custom.FirstOrDefault(p =>
                string.Equals(p.Name, preset.Name, StringComparison.CurrentCultureIgnoreCase) &&
                !string.Equals(p.Id, preset.Id, StringComparison.OrdinalIgnoreCase));
            if (duplicateName is not null)
                throw new InvalidOperationException($"'{preset.Name}' adında bir özel hazır ayar zaten var.");

            if (string.IsNullOrWhiteSpace(preset.Id) || BuiltIns.Any(p => string.Equals(p.Id, preset.Id, StringComparison.OrdinalIgnoreCase)))
                preset.Id = Guid.NewGuid().ToString("N");

            var index = _custom.FindIndex(p => string.Equals(p.Id, preset.Id, StringComparison.OrdinalIgnoreCase));
            var stored = preset.Clone();
            stored.IsBuiltIn = false;
            stored.SortOrder = BuiltIns.Count + (index >= 0 ? index : _custom.Count);

            if (index >= 0) _custom[index] = stored;
            else _custom.Add(stored);

            await PersistAsync(cancellationToken).ConfigureAwait(false);
            _logger.Info($"Saved custom preset '{stored.Name}'.");
            Changed?.Invoke(this, EventArgs.Empty);
            return stored.Clone();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteCustomAsync(string id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (BuiltIns.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Yerleşik hazır ayarlar silinemez.");

            var preset = _custom.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Özel hazır ayar artık mevcut değil.");

            _custom.Remove(preset);
            await PersistAsync(cancellationToken).ConfigureAwait(false);
            _logger.Info($"Deleted custom preset '{preset.Name}'.");
            Changed?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Imports presets from JSON, never overwriting existing IDs or names.</summary>
    public async Task<PresetImportResult> ImportAsync(string json, CancellationToken cancellationToken = default)
    {
        var imported = PresetSerializer.DeserializeImport(json);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var usedIds = CreateUsedIdSet();
            var usedNames = CreateUsedNameSet();

            var added = 0;
            var renamed = 0;
            foreach (var preset in imported)
            {
                var stored = AddImportedPreset(preset, usedIds, usedNames, ref renamed);
                _custom.Add(stored);
                added++;
            }

            await PersistAsync(cancellationToken).ConfigureAwait(false);
            _logger.Info($"Imported {added} preset(s), {renamed} renamed to avoid collisions.");
            Changed?.Invoke(this, EventArgs.Empty);
            return new PresetImportResult(added, renamed);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Imports a single preset from a Brosshair share code and returns the stored preset so the
    /// caller can immediately favorite or apply it.
    /// </summary>
    public async Task<Preset> ImportShareCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var preset = PresetShareCode.Parse(code);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var renamed = 0;
            var stored = AddImportedPreset(preset, CreateUsedIdSet(), CreateUsedNameSet(), ref renamed);
            _custom.Add(stored);

            await PersistAsync(cancellationToken).ConfigureAwait(false);
            _logger.Info($"Imported preset '{stored.Name}' from a share code{(renamed > 0 ? " (renamed to avoid collisions)" : string.Empty)}.");
            Changed?.Invoke(this, EventArgs.Empty);
            return stored.Clone();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ExportAsync(string destinationPath, bool includeBuiltIns, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        var presets = includeBuiltIns ? GetAll() : _custom.ToList();
        var json = PresetSerializer.SerializeExport(presets);

        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        if (File.Exists(destinationPath))
        {
            try
            {
                var backup = _paths.CreateTimestampedBackupPath(destinationPath);
                File.Copy(destinationPath, backup, overwrite: true);
                _logger.Info($"Existing '{Path.GetFileName(destinationPath)}' backed up before export.");
            }
            catch (Exception ex)
            {
                _logger.Warn("Could not back up the existing export file.", ex);
            }
        }

        var temp = destinationPath + ".tmp";
        await File.WriteAllTextAsync(temp, json, cancellationToken).ConfigureAwait(false);
        File.Move(temp, destinationPath, overwrite: true);
    }

    private HashSet<string> CreateUsedIdSet()
    {
        var ids = new HashSet<string>(BuiltIns.Select(p => p.Id), StringComparer.OrdinalIgnoreCase);
        ids.UnionWith(_custom.Select(p => p.Id));
        return ids;
    }

    private HashSet<string> CreateUsedNameSet() =>
        new(_custom.Select(p => p.Name), StringComparer.CurrentCultureIgnoreCase);

    private Preset AddImportedPreset(Preset preset, HashSet<string> usedIds, HashSet<string> usedNames, ref int renamed)
    {
        if (usedIds.Contains(preset.Id)) preset.Id = Guid.NewGuid().ToString("N");
        usedIds.Add(preset.Id);

        if (usedNames.Contains(preset.Name))
        {
            var baseName = preset.Name;
            var suffix = 2;
            while (usedNames.Contains($"{baseName} ({suffix})")) suffix++;
            preset.Name = $"{baseName} ({suffix})";
            renamed++;
        }
        usedNames.Add(preset.Name);

        preset.IsBuiltIn = false;
        preset.SortOrder = BuiltIns.Count + _custom.Count;
        return preset.Clone();
    }

    private Task PersistAsync(CancellationToken cancellationToken)
    {
        var envelope = new PresetFileEnvelope
        {
            UpdatedUtc = DateTimeOffset.UtcNow,
            Presets = _custom.Select(p => p.Clone()).ToList()
        };
        return _store.SaveAsync(_paths.PresetsFile, envelope, _paths.BackupDirectory, cancellationToken);
    }
}
