using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure.Repositories;

namespace Brosshair.App.Services;

/// <summary>
/// Holds the live application state, exposes change notifications to every view model and
/// persists changes with a short debounce so slider drags never block the UI thread.
/// </summary>
public sealed class SettingsService : IDisposable
{
    private readonly SettingsRepository _repository;
    private readonly IAppLogger _logger;
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private CancellationTokenSource? _debounce;
    private AppSettings _current = new();

    public SettingsService(SettingsRepository repository, IAppLogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public AppSettings Current => _current;
    public bool IsOverlayHidden { get; private set; }
    public string SettingsPath => _repository.SettingsPath;

    public event EventHandler? StyleChanged;
    public event EventHandler? GeneralChanged;
    public event EventHandler? LibraryStateChanged;
    public event EventHandler? OverlayVisibilityChanged;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _current = await _repository.LoadAsync(cancellationToken).ConfigureAwait(true);
        _current.OverlayHidden = false;
        IsOverlayHidden = false;
    }

    public void Update(Action<AppSettings> mutation, bool save = true)
    {
        ArgumentNullException.ThrowIfNull(mutation);
        mutation(_current);
        _current.Normalize();
        GeneralChanged?.Invoke(this, EventArgs.Empty);
        if (save) SaveSoon();
    }

    /// <summary>
    /// Replaces the active crosshair. Preset application records recent history; editor edits
    /// mark the crosshair as custom.
    /// </summary>
    public void ApplyStyle(CrosshairStyle style, string? presetId, string? presetName, bool fromEditor)
    {
        ArgumentNullException.ThrowIfNull(style);
        _current.Style = style.Clone();
        _current.Style.ClampInPlace();

        if (!string.IsNullOrWhiteSpace(presetId))
        {
            _current.ActivePresetId = presetId;
            _current.ActivePresetName = presetName;
            AddRecentInternal(presetId);
            LibraryStateChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (fromEditor)
        {
            _current.ActivePresetId = null;
            _current.ActivePresetName = null;
        }

        StyleChanged?.Invoke(this, EventArgs.Empty);
        SaveSoon();
    }

    public void SetOverlayEnabled(bool enabled)
    {
        if (_current.OverlayEnabled == enabled) return;
        _current.OverlayEnabled = enabled;
        if (enabled) IsOverlayHidden = false;
        GeneralChanged?.Invoke(this, EventArgs.Empty);
        OverlayVisibilityChanged?.Invoke(this, EventArgs.Empty);
        SaveSoon();
    }

    public void SetOverlayHidden(bool hidden)
    {
        if (IsOverlayHidden == hidden) return;
        IsOverlayHidden = hidden;
        OverlayVisibilityChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool ToggleFavorite(string presetId) => SetFavorite(presetId, !IsFavorite(presetId));

    /// <summary>Sets the favorite flag explicitly so imports can add a preset without toggling.</summary>
    public bool SetFavorite(string presetId, bool isFavorite)
    {
        if (string.IsNullOrWhiteSpace(presetId)) return false;

        var currentlyFavorite = IsFavorite(presetId);
        if (currentlyFavorite == isFavorite) return isFavorite;

        if (isFavorite) _current.FavoritePresetIds.Add(presetId);
        else _current.FavoritePresetIds.RemoveAll(id => string.Equals(id, presetId, StringComparison.OrdinalIgnoreCase));

        LibraryStateChanged?.Invoke(this, EventArgs.Empty);
        SaveSoon();
        return isFavorite;
    }

    public bool IsFavorite(string presetId) =>
        _current.FavoritePresetIds.Contains(presetId, StringComparer.OrdinalIgnoreCase);

    public void AddRecent(string presetId)
    {
        AddRecentInternal(presetId);
        LibraryStateChanged?.Invoke(this, EventArgs.Empty);
        SaveSoon();
    }

    private void AddRecentInternal(string presetId)
    {
        _current.RecentPresetIds.RemoveAll(id => string.Equals(id, presetId, StringComparison.OrdinalIgnoreCase));
        _current.RecentPresetIds.Insert(0, presetId);
        if (_current.RecentPresetIds.Count > 12) _current.RecentPresetIds.RemoveRange(12, _current.RecentPresetIds.Count - 12);
    }

    public async Task<AppSettings> ResetAsync(CancellationToken cancellationToken = default)
    {
        CancelPendingSave();
        _current = await _repository.ResetAsync(cancellationToken).ConfigureAwait(true);
        IsOverlayHidden = false;
        GeneralChanged?.Invoke(this, EventArgs.Empty);
        StyleChanged?.Invoke(this, EventArgs.Empty);
        LibraryStateChanged?.Invoke(this, EventArgs.Empty);
        OverlayVisibilityChanged?.Invoke(this, EventArgs.Empty);
        return _current;
    }

    public void SaveSoon()
    {
        var cts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _debounce, cts);
        if (previous is not null)
        {
            try { previous.Cancel(); } catch { }
            previous.Dispose();
        }
        _ = PersistAfterDelayAsync(cts.Token);
    }

    private async Task PersistAfterDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(550, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        await SaveNowAsync(CancellationToken.None).ConfigureAwait(false);
    }

    public async Task SaveNowAsync(CancellationToken cancellationToken = default)
    {
        await _saveGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _repository.SaveAsync(_current.Clone(), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error("Settings could not be saved.", ex);
        }
        finally
        {
            _saveGate.Release();
        }
    }

    private void CancelPendingSave()
    {
        var cts = Interlocked.Exchange(ref _debounce, null);
        if (cts is null) return;
        try { cts.Cancel(); } catch { }
        cts.Dispose();
    }

    public void Dispose()
    {
        CancelPendingSave();
        _saveGate.Dispose();
    }
}
