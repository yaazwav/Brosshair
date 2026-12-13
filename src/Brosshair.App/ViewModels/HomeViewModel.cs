using System.Collections.ObjectModel;
using System.Windows.Input;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure.Repositories;

namespace Brosshair.App.ViewModels;

public sealed class HomeViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly PresetRepository _presets;
    private readonly OverlayController _overlay;
    private readonly NavigationService _navigation;
    private string _statusMessage = string.Empty;

    public HomeViewModel(SettingsService settings, PresetRepository presets, OverlayController overlay, NavigationService navigation)
    {
        _settings = settings;
        _presets = presets;
        _overlay = overlay;
        _navigation = navigation;

        ToggleOverlayCommand = new RelayCommand(() => OverlayEnabled = !OverlayEnabled);
        ToggleHiddenCommand = new RelayCommand(() => _overlay.ToggleHidden());
        ApplyPresetCommand = new RelayCommand(parameter =>
        {
            if (parameter is string id) ApplyPreset(id);
            else if (parameter is PresetItemViewModel item) ApplyPreset(item.Id);
        });
        OpenLibraryCommand = new RelayCommand(() => _navigation.Navigate("library"));
        OpenEditorCommand = new RelayCommand(() => _navigation.Navigate("editor"));
        OpenSettingsCommand = new RelayCommand(() => _navigation.Navigate("settings"));

        _settings.GeneralChanged += (_, _) => RefreshAll();
        _settings.StyleChanged += (_, _) => RefreshAll();
        _settings.LibraryStateChanged += (_, _) => RefreshAll();
        _settings.OverlayVisibilityChanged += (_, _) => RefreshAll();
        _overlay.StateChanged += (_, _) => RefreshAll();
        _presets.Changed += (_, _) => RefreshAll();

        RefreshAll();
    }

    public ObservableCollection<PresetItemViewModel> Favorites { get; } = new();
    public ObservableCollection<PresetItemViewModel> Recent { get; } = new();

    public CrosshairStyle ActiveStyle => _settings.Current.Style.Clone();
    public string ActivePresetName => _settings.Current.ActivePresetName ?? "Özel nişangah";
    public string ActivePresetSubtitle => _settings.Current.ActivePresetId is null
        ? "Stüdyoda düzenlendi"
        : $"{_settings.Current.Style.Color.ToHex()} · canlı katman stili";

    public bool OverlayEnabled
    {
        get => _settings.Current.OverlayEnabled;
        set
        {
            if (_settings.Current.OverlayEnabled == value) return;
            _settings.SetOverlayEnabled(value);
            OnPropertyChanged();
            RefreshAll();
        }
    }

    public bool OverlayHidden => _settings.IsOverlayHidden;

    public string OverlayStatus => _overlay.StatusText();
    public string MonitorName => _overlay.CurrentMonitor?.FriendlyName ?? "Ekran algılanmadı";
    public string MonitorDetail => _overlay.CurrentMonitor is { } monitor
        ? $"{monitor.ResolutionText} · {monitor.Dpi} DPI · {(monitor.IsPrimary ? "Birincil" : "İkincil")}"
        : "Katmanı konumlandırmak için bir ekran bağla.";
    public string ToggleShortcut => _settings.Current.Hotkeys.ToggleOverlay.Display();
    public string HideShortcut => _settings.Current.Hotkeys.HideOverlay.Display();
    public string OverlayToggleLabel => OverlayEnabled ? "Katman açık" : "Katman kapalı";
    public string OverlayActionLabel => OverlayEnabled ? "Kapat" : "Aç";
    public string HideActionLabel => OverlayHidden ? "Katmanı göster" : "Katmanı gizle";
    public bool HasFavorites => Favorites.Count > 0;
    public bool HasRecent => Recent.Count > 0;
    public string FavoriteEmptyText => "Kitaplıkta bir nişangahı yıldızlayarak buraya sabitle.";
    public string RecentEmptyText => "Uygulanan nişangahlar burada görünecek.";

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ICommand ToggleOverlayCommand { get; }
    public ICommand ToggleHiddenCommand { get; }
    public ICommand ApplyPresetCommand { get; }
    public ICommand OpenLibraryCommand { get; }
    public ICommand OpenEditorCommand { get; }
    public ICommand OpenSettingsCommand { get; }

    public void ApplyPreset(string presetId)
    {
        var preset = _presets.Find(presetId);
        if (preset is null)
        {
            StatusMessage = "Bu hazır ayar bulunamadı.";
            return;
        }

        _settings.ApplyStyle(preset.Style, preset.Id, preset.Name, fromEditor: false);
        StatusMessage = $"'{preset.Name}' katmana uygulandı.";
    }

    public void RefreshAll()
    {
        OnAllPropertiesChanged();
        RebuildFavorites();
        RebuildRecent();
        OnPropertyChanged(nameof(HasFavorites));
        OnPropertyChanged(nameof(HasRecent));
    }

    private void RebuildFavorites()
    {
        Favorites.Clear();
        foreach (var id in _settings.Current.FavoritePresetIds.Take(4))
        {
            var preset = _presets.Find(id);
            if (preset is null) continue;
            Favorites.Add(new PresetItemViewModel(preset, true, preset.Id == _settings.Current.ActivePresetId));
        }
    }

    private void RebuildRecent()
    {
        Recent.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in _settings.Current.RecentPresetIds)
        {
            if (!seen.Add(id)) continue;
            var preset = _presets.Find(id);
            if (preset is null) continue;
            Recent.Add(new PresetItemViewModel(preset, _settings.IsFavorite(id), preset.Id == _settings.Current.ActivePresetId));
            if (Recent.Count >= 5) break;
        }
    }
}
