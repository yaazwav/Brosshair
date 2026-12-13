using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using Brosshair.App.Interop;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure;
using Brosshair.Infrastructure.Logging;
using Brosshair.Infrastructure.Repositories;
using Brosshair.Infrastructure.Services;

namespace Brosshair.App.ViewModels;

public sealed class MonitorOptionViewModel : ObservableObject
{
    private bool _isSelected;

    public MonitorOptionViewModel(string? deviceId, string title, string detail, bool isSelected)
    {
        DeviceId = deviceId;
        Title = title;
        Detail = detail;
        _isSelected = isSelected;
    }

    public string? DeviceId { get; }
    public string Title { get; }
    public string Detail { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed class SettingsViewModel : ObservableObject, IActivatablePage
{
    private readonly SettingsService _settings;
    private readonly StartupService _startup;
    private readonly OverlayController _overlay;
    private readonly HotkeyService _hotkeys;
    private readonly PresetRepository _presets;
    private readonly IDialogService _dialogs;
    private readonly FileLogger _logger;
    private readonly AppPaths _paths;
    private readonly DiscordRpcService _discord;

    private string _statusMessage = string.Empty;
    private string _hotkeyStatus = "Genel kısayollar uygulama başladığında etkinleştirilir.";
    private bool _hotkeyStatusIsError;
    private string _logTail = string.Empty;

    public SettingsViewModel(
        SettingsService settings,
        StartupService startup,
        OverlayController overlay,
        HotkeyService hotkeys,
        PresetRepository presets,
        IDialogService dialogs,
        FileLogger logger,
        AppPaths paths,
        DiscordRpcService discord)
    {
        _settings = settings;
        _startup = startup;
        _overlay = overlay;
        _hotkeys = hotkeys;
        _presets = presets;
        _dialogs = dialogs;
        _logger = logger;
        _paths = paths;
        _discord = discord;

        OpenDataFolderCommand = new RelayCommand(() => DwmHelper.OpenFolder(_paths.RootDirectory));
        OpenLogsFolderCommand = new RelayCommand(() => DwmHelper.OpenFolder(_paths.LogsDirectory));
        BackupNowCommand = new AsyncRelayCommand(BackupNowAsync);
        ImportPresetsCommand = new AsyncRelayCommand(ImportPresetsAsync);
        ExportPresetsCommand = new AsyncRelayCommand(ExportPresetsAsync);
        RestoreDefaultsCommand = new AsyncRelayCommand(RestoreDefaultsAsync);
        RefreshMonitorsCommand = new RelayCommand(() => _overlay.RefreshMonitors());
        RefreshLogCommand = new RelayCommand(RefreshLog);
        CopyDiagnosticsCommand = new RelayCommand(CopyDiagnostics);
        SelectMonitorCommand = new RelayCommand(parameter =>
        {
            if (parameter is MonitorOptionViewModel option) SelectMonitor(option.DeviceId);
        });

        _settings.GeneralChanged += (_, _) => RefreshFromSettings();
        _settings.StyleChanged += (_, _) => OnPropertyChanged(nameof(CurrentAccentSummary));
        _overlay.MonitorsChanged += (_, _) => RefreshMonitors();
        _overlay.StateChanged += (_, _) => OnPropertyChanged(nameof(OverlayStatusText));
        _discord.StatusChanged += (_, _) =>
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null || dispatcher.CheckAccess()) RefreshDiscordStatus();
            else dispatcher.BeginInvoke(new Action(RefreshDiscordStatus));
        };

        RefreshMonitors();
        RefreshLog();
    }

    public ObservableCollection<MonitorOptionViewModel> Monitors { get; } = new();

    public bool StartWithWindows
    {
        get => _settings.Current.StartWithWindows;
        set
        {
            if (_settings.Current.StartWithWindows == value) return;
            try
            {
                var path = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Brosshair.exe");
                _startup.SetEnabled(value, path);
                _settings.Update(settings => settings.StartWithWindows = value);
                StatusMessage = value ? "Brosshair Windows ile birlikte başlayacak." : "Windows ile başlatma kapatıldı.";
            }
            catch (Exception ex)
            {
                _logger.Error("Could not change the startup setting.", ex);
                StatusMessage = ex.Message;
            }
            OnPropertyChanged();
        }
    }

    public bool MinimizeToTray
    {
        get => _settings.Current.MinimizeToTray;
        set
        {
            if (_settings.Current.MinimizeToTray == value) return;
            _settings.Update(settings => settings.MinimizeToTray = value);
            OnPropertyChanged();
        }
    }

    public bool StartMinimized
    {
        get => _settings.Current.HideOnStartup;
        set
        {
            if (_settings.Current.HideOnStartup == value) return;
            _settings.Update(settings => settings.HideOnStartup = value);
            OnPropertyChanged();
        }
    }

    public bool CloseToTray
    {
        get => _settings.Current.CloseToTray;
        set
        {
            if (_settings.Current.CloseToTray == value) return;
            _settings.Update(settings => settings.CloseToTray = value);
            OnPropertyChanged();
        }
    }

    public bool ShowTrayIcon
    {
        get => _settings.Current.ShowTrayIcon;
        set
        {
            if (_settings.Current.ShowTrayIcon == value) return;
            _settings.Update(settings => settings.ShowTrayIcon = value);
            OnPropertyChanged();
        }
    }

    public bool DiscordRpcEnabled
    {
        get => _settings.Current.DiscordRpcEnabled;
        set
        {
            if (_settings.Current.DiscordRpcEnabled == value) return;

            _settings.Update(settings => settings.DiscordRpcEnabled = value);
            OnPropertyChanged();
            RefreshDiscordStatus();
            StatusMessage = value
                ? "Discord Rich Presence açıldı; Discord çalışıyorsa bağlanacak."
                : "Discord Rich Presence kapatıldı; etkinlik ve bağlantı temizlendi.";
        }
    }

    public string DiscordStatusText => _settings.Current.DiscordRpcEnabled ? _discord.StatusText : "Discord Rich Presence kapalı.";
    public bool DiscordConnected => _settings.Current.DiscordRpcEnabled && _discord.IsConnected;

    public bool OverlayEnabled
    {
        get => _settings.Current.OverlayEnabled;
        set
        {
            _settings.SetOverlayEnabled(value);
            OnPropertyChanged();
            OnPropertyChanged(nameof(OverlayStatusText));
        }
    }

    public string OverlayStatusText => _overlay.StatusText();

    public double OverlayOffsetX
    {
        get => _settings.Current.OverlayOffsetX;
        set
        {
            if (Math.Abs(_settings.Current.OverlayOffsetX - value) < 0.5) return;
            _settings.Update(settings => settings.OverlayOffsetX = value);
            OnPropertyChanged();
        }
    }

    public double OverlayOffsetY
    {
        get => _settings.Current.OverlayOffsetY;
        set
        {
            if (Math.Abs(_settings.Current.OverlayOffsetY - value) < 0.5) return;
            _settings.Update(settings => settings.OverlayOffsetY = value);
            OnPropertyChanged();
        }
    }

    public HotkeyDefinition ToggleHotkey
    {
        get => _settings.Current.Hotkeys.ToggleOverlay;
        set => TryUpdateHotkeys(toggle: value, hide: null);
    }

    public HotkeyDefinition HideHotkey
    {
        get => _settings.Current.Hotkeys.HideOverlay;
        set => TryUpdateHotkeys(toggle: null, hide: value);
    }

    public string HotkeyStatus
    {
        get => _hotkeyStatus;
        private set => SetProperty(ref _hotkeyStatus, value);
    }

    public bool HotkeyStatusIsError
    {
        get => _hotkeyStatusIsError;
        private set => SetProperty(ref _hotkeyStatusIsError, value);
    }

    public string CurrentAccentSummary => $"Vurgu {_settings.Current.AccentHex} · Tema {ThemeLabel}";
    private string ThemeLabel => _settings.Current.Theme switch
    {
        Brosshair.Core.Models.ThemeMode.Light => "Açık",
        Brosshair.Core.Models.ThemeMode.Dark => "Koyu",
        _ => "Sistem"
    };

    public string VersionText => $"Brosshair {AppInfo.Version} · x64 · .NET {Environment.Version}";
    public string OsText => RuntimeInformation.OSDescription;
    public string DataPath => _paths.RootDirectory;
    public string SettingsPath => _paths.SettingsFile;
    public string PresetsPath => _paths.PresetsFile;
    public string LogsPath => _paths.LogsDirectory;

    public string LogTail
    {
        get => _logTail;
        private set => SetProperty(ref _logTail, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public ICommand OpenDataFolderCommand { get; }
    public ICommand OpenLogsFolderCommand { get; }
    public ICommand BackupNowCommand { get; }
    public ICommand ImportPresetsCommand { get; }
    public ICommand ExportPresetsCommand { get; }
    public ICommand RestoreDefaultsCommand { get; }
    public ICommand RefreshMonitorsCommand { get; }
    public ICommand SelectMonitorCommand { get; }
    public ICommand RefreshLogCommand { get; }
    public ICommand CopyDiagnosticsCommand { get; }

    public void OnNavigatedTo()
    {
        RefreshMonitors();
        RefreshLog();
        RefreshFromSettings();
    }

    public void SetHotkeyStatus(string message, bool isError)
    {
        HotkeyStatus = message;
        HotkeyStatusIsError = isError;
    }

    private void TryUpdateHotkeys(HotkeyDefinition? toggle, HotkeyDefinition? hide)
    {
        var desired = new HotkeySettings
        {
            ToggleOverlay = toggle ?? _settings.Current.Hotkeys.ToggleOverlay,
            HideOverlay = hide ?? _settings.Current.Hotkeys.HideOverlay
        };

        if (!_hotkeys.TryApply(desired, out var error))
        {
            HotkeyStatus = error ?? "Kısayollar kaydedilemedi.";
            HotkeyStatusIsError = true;
            OnPropertyChanged(nameof(ToggleHotkey));
            OnPropertyChanged(nameof(HideHotkey));
            return;
        }

        _settings.Update(settings => settings.Hotkeys = desired);
        HotkeyStatus = $"Etkin: {desired.ToggleOverlay.Display()} ve {desired.HideOverlay.Display()}.";
        HotkeyStatusIsError = false;
        OnPropertyChanged(nameof(ToggleHotkey));
        OnPropertyChanged(nameof(HideHotkey));
        StatusMessage = "Genel kısayollar güncellendi.";
    }

    private void SelectMonitor(string? deviceId)
    {
        _overlay.SelectMonitor(deviceId);
        RefreshMonitorSelection();
        StatusMessage = deviceId is null ? "Birincil ekran takip ediliyor." : "Katman monitörü güncellendi.";
    }

    private void RefreshMonitors()
    {
        var selectedId = _settings.Current.MonitorDeviceId;
        Monitors.Clear();
        Monitors.Add(new MonitorOptionViewModel(
            null,
            "Otomatik",
            "Birincil ekranı takip et, değişse bile.",
            string.IsNullOrWhiteSpace(selectedId)));

        foreach (var monitor in _overlay.Monitors)
        {
            Monitors.Add(new MonitorOptionViewModel(
                monitor.DeviceId,
                monitor.FriendlyName,
                $"{monitor.ResolutionText} · {monitor.Dpi} DPI · {(monitor.IsPrimary ? "Birincil" : "İkincil")}",
                string.Equals(selectedId, monitor.DeviceId, StringComparison.OrdinalIgnoreCase)));
        }
    }

    private void RefreshMonitorSelection()
    {
        var selectedId = _settings.Current.MonitorDeviceId;
        foreach (var monitor in Monitors)
            monitor.IsSelected = string.IsNullOrWhiteSpace(selectedId)
                ? monitor.DeviceId is null
                : string.Equals(monitor.DeviceId, selectedId, StringComparison.OrdinalIgnoreCase);
    }

    private void RefreshFromSettings()
    {
        OnAllPropertiesChanged();
        RefreshMonitorSelection();
        RefreshDiscordStatus();
    }

    private void RefreshLog()
    {
        var lines = _logger.ReadRecent(160);
        LogTail = lines.Length == 0 ? "Henüz günlük kaydı yok." : string.Join(Environment.NewLine, lines);
    }

    private void RefreshDiscordStatus()
    {
        OnPropertyChanged(nameof(DiscordStatusText));
        OnPropertyChanged(nameof(DiscordConnected));
    }

    private async Task BackupNowAsync()
    {
        try
        {
            await _settings.SaveNowAsync();
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(_paths.BackupDirectory);
            var count = 0;
            foreach (var source in new[] { _paths.SettingsFile, _paths.PresetsFile })
            {
                if (!File.Exists(source)) continue;
                var destination = Path.Combine(_paths.BackupDirectory, $"{Path.GetFileNameWithoutExtension(source)}-manual-{stamp}.json");
                File.Copy(source, destination, overwrite: true);
                count++;
            }
            StatusMessage = count == 0 ? "Henüz yedeklenecek bir şey yok." : $"Yedek oluşturuldu: {_paths.BackupDirectory}.";
            await _dialogs.ShowAsync("Yedekleme tamamlandı",
                count == 0
                    ? "Henüz yedeklenecek ayar veya hazır ayar verisi yok."
                    : $"{count} veri dosyası şuraya yedeklendi:\n{_paths.BackupDirectory}");
        }
        catch (Exception ex)
        {
            _logger.Error("Manual backup failed.", ex);
            await _dialogs.ShowAsync("Yedekleme başarısız", ex.Message);
        }
    }

    private async Task ImportPresetsAsync()
    {
        var path = _dialogs.PickOpenFile("Nişangah hazır ayarlarını içe aktar", "Brosshair hazır ayarları (*.json)|*.json|Tüm dosyalar (*.*)|*.*");
        if (path is null) return;
        try
        {
            var json = await File.ReadAllTextAsync(path);
            var result = await _presets.ImportAsync(json);
            StatusMessage = $"{result.Added} hazır ayar içe aktarıldı.";
            await _dialogs.ShowAsync("İçe aktarma tamamlandı", $"{result.Added} hazır ayar içe aktarıldı.");
        }
        catch (Exception ex)
        {
            _logger.Error("Preset import failed.", ex);
            await _dialogs.ShowAsync("İçe aktarma başarısız", ex.Message);
        }
    }

    private async Task ExportPresetsAsync()
    {
        var path = _dialogs.PickSaveFile("Nişangah hazır ayarlarını dışa aktar", "Brosshair hazır ayarları (*.json)|*.json", $"brosshair-presets-{DateTime.Now:yyyyMMdd}.json");
        if (path is null) return;
        try
        {
            await _presets.ExportAsync(path, includeBuiltIns: true);
            StatusMessage = "Hazır ayarlar dışa aktarıldı.";
            await _dialogs.ShowAsync("Dışa aktarma tamamlandı", $"Hazır ayarlar şuraya aktarıldı:\n{path}");
        }
        catch (Exception ex)
        {
            _logger.Error("Preset export failed.", ex);
            await _dialogs.ShowAsync("Dışa aktarma başarısız", ex.Message);
        }
    }

    private async Task RestoreDefaultsAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Varsayılanlara dön",
            "Görünüm, katman, başlangıç ve kısayol ayarları varsayılanlarına sıfırlansın mı? Özel hazır ayarların ve favorilerin korunur, önceki ayar dosyası arşivlenir.",
            "Varsayılanlara dön",
            danger: true);
        if (!confirmed) return;

        try
        {
            await _settings.ResetAsync();
            _hotkeys.TryApply(_settings.Current.Hotkeys, out var error);
            SetHotkeyStatus(error ?? "Varsayılan kısayollar etkin.", error is not null);
            RefreshFromSettings();
            RefreshLog();
            StatusMessage = "Varsayılanlar geri yüklendi. Önceki ayar dosyası arşivlendi.";
        }
        catch (Exception ex)
        {
            _logger.Error("Restoring defaults failed.", ex);
            await _dialogs.ShowAsync("Geri yükleme başarısız", ex.Message);
        }
    }

    private void CopyDiagnostics()
    {
        try
        {
            var text = string.Join(Environment.NewLine,
                $"Brosshair {AppInfo.Version}",
                $"İşletim sistemi: {RuntimeInformation.OSDescription}",
                $"Çalışma zamanı: .NET {Environment.Version}",
                $"Mimari: {RuntimeInformation.ProcessArchitecture}",
                $"Ayarlar: {_paths.SettingsFile}",
                $"Hazır ayarlar: {_paths.PresetsFile}",
                $"Günlükler: {_paths.LogsDirectory}",
                $"Monitörler: {_overlay.Monitors.Count}",
                $"Katman: {_overlay.StatusText()}",
                "---- son günlük ----",
                LogTail);
            Clipboard.SetText(text);
            StatusMessage = "Tanılama panoya kopyalandı.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Tanılama kopyalanamadı: {ex.Message}";
        }
    }
}
