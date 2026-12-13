using System.Text.Json;
using System.Text.Json.Serialization;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure.Storage;

namespace Brosshair.Infrastructure.Repositories;

public sealed class SettingsRepository
{
    private readonly AppPaths _paths;
    private readonly JsonFileStore _store;
    private readonly IAppLogger _logger;

    public SettingsRepository(AppPaths paths, JsonFileStore store, IAppLogger logger)
    {
        _paths = paths;
        _store = store;
        _logger = logger;
    }

    public string SettingsPath => _paths.SettingsFile;

    public static JsonSerializerOptions CreateOptions() => new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _store.LoadAsync<AppSettings>(_paths.SettingsFile, cancellationToken).ConfigureAwait(false);
        if (settings is null)
        {
            _logger.Info("No settings file found; using defaults.");
            return new AppSettings();
        }

        try
        {
            settings.Normalize();
        }
        catch (Exception ex)
        {
            _logger.Error("Settings could not be normalized; defaults restored.", ex);
            return new AppSettings();
        }
        _logger.Info("Settings loaded.");
        return settings;
    }

    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var copy = settings.Clone();
        copy.Normalize();
        copy.LastModifiedUtc = DateTimeOffset.UtcNow;
        return _store.SaveAsync(_paths.SettingsFile, copy, _paths.BackupDirectory, cancellationToken);
    }

    /// <summary>Archives the current settings file and writes a fresh default document.</summary>
    public async Task<AppSettings> ResetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (File.Exists(_paths.SettingsFile))
            {
                var backup = _paths.CreateTimestampedBackupPath(_paths.SettingsFile);
                File.Copy(_paths.SettingsFile, backup, overwrite: true);
                _logger.Info($"Settings archived to '{backup}'.");
            }
        }
        catch (Exception ex)
        {
            _logger.Warn("Could not archive settings before reset.", ex);
        }

        var defaults = new AppSettings();
        await SaveAsync(defaults, cancellationToken);
        return defaults;
    }

    public async Task<AppSettings> ApplyBackupAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        var options = CreateOptions();
        var json = await File.ReadAllTextAsync(backupPath, cancellationToken);
        var settings = JsonSerializer.Deserialize<AppSettings>(json, options)
            ?? throw new InvalidDataException("Yedek, geçerli Brosshair ayarları içermiyor.");
        settings.Normalize();
        await SaveAsync(settings, cancellationToken);
        return settings;
    }
}
