using System.Text;
using System.Text.Json;
using Brosshair.Core.Services;

namespace Brosshair.Infrastructure.Storage;

/// <summary>
/// Durable JSON persistence: atomic replace, rolling .bak backup, and quarantine of malformed
/// files instead of silently discarding them. All operations are async and cancellation-aware.
/// </summary>
public sealed class JsonFileStore
{
    private readonly IAppLogger _logger;
    private readonly JsonSerializerOptions _options;

    public JsonFileStore(IAppLogger logger, JsonSerializerOptions? options = null)
    {
        _logger = logger;
        _options = options ?? new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<T?> LoadAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path)) return default;

        try
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            return await JsonSerializer.DeserializeAsync<T>(stream, _options, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            Quarantine(path, "invalid JSON", ex);
            return default;
        }
        catch (IOException ex)
        {
            _logger.Error($"Could not read '{path}'.", ex);
            return default;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.Error($"Access denied while reading '{path}'.", ex);
            return default;
        }
    }

    public async Task SaveAsync<T>(string path, T value, string? backupDirectory = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(value);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        var temporary = path + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, value, _options, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            if (File.Exists(path))
            {
                BackUp(path, backupDirectory);
            }

            File.Move(temporary, path, overwrite: true);
            _logger.Debug($"Saved {Path.GetFileName(path)}.");
        }
        finally
        {
            TryDelete(temporary);
        }
    }

    private void BackUp(string path, string? backupDirectory)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(backupDirectory))
            {
                Directory.CreateDirectory(backupDirectory);
                var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                var backup = Path.Combine(backupDirectory, $"{Path.GetFileNameWithoutExtension(path)}-{stamp}{Path.GetExtension(path)}");
                File.Copy(path, backup, overwrite: true);
            }
            File.Copy(path, path + ".bak", overwrite: true);
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not back up '{Path.GetFileName(path)}'.", ex);
        }
    }

    private void Quarantine(string path, string reason, Exception ex)
    {
        _logger.Error($"'{Path.GetFileName(path)}' is unreadable ({reason}). A quarantined copy was kept and defaults will be used.", ex);
        try
        {
            var corrupt = $"{path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Move(path, corrupt, overwrite: true);
        }
        catch (Exception moveEx)
        {
            _logger.Warn("Could not quarantine the unreadable file.", moveEx);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Best effort.
        }
    }
}
