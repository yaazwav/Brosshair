using System.Diagnostics;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Overlay;

namespace Brosshair.App.Services;

/// <summary>Coordinates the live overlay with persisted settings and cached monitor layout.</summary>
public sealed class OverlayController : IDisposable
{
    private readonly SettingsService _settings;
    private readonly MonitorService _monitorService;
    private readonly OverlayService _overlayService;
    private readonly IAppLogger _logger;
    private IReadOnlyList<MonitorInfo> _monitors = Array.Empty<MonitorInfo>();
    private bool _initialized;

    public OverlayController(SettingsService settings, MonitorService monitorService, OverlayService overlayService, IAppLogger logger)
    {
        _settings = settings;
        _monitorService = monitorService;
        _overlayService = overlayService;
        _logger = logger;
    }

    public event EventHandler? MonitorsChanged;
    public event EventHandler? StateChanged;

    public IReadOnlyList<MonitorInfo> Monitors => _monitors;

    public MonitorInfo? CurrentMonitor => MonitorLayout.Select(_monitors, _settings.Current.MonitorDeviceId);

    public bool IsVisible => _settings.Current.OverlayEnabled && !_settings.IsOverlayHidden;
    public bool IsHidden => _settings.IsOverlayHidden;

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        RefreshMonitors(raiseEvent: false);
        _settings.StyleChanged += (_, _) => Apply();
        _settings.GeneralChanged += (_, _) => Apply();
        _settings.OverlayVisibilityChanged += (_, _) => { Apply(); StateChanged?.Invoke(this, EventArgs.Empty); };
        _overlayService.DisplayConfigurationChanged += (_, _) => HandleDisplayChange();
        Apply();
    }

    private void HandleDisplayChange()
    {
        try
        {
            RefreshMonitors();
            Apply();
            _logger.Info("Display configuration changed; overlay repositioned.");
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to handle a display configuration change.", ex);
        }
    }

    public void RefreshMonitors(bool raiseEvent = true)
    {
        _monitors = _monitorService.GetMonitors();
        foreach (var monitor in _monitors)
            _logger.Debug($"Monitor: {monitor.FriendlyName} {monitor.ResolutionText} @ {monitor.Dpi} DPI, primary={monitor.IsPrimary}, id={monitor.DeviceId}");
        if (raiseEvent) MonitorsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Apply()
    {
        try
        {
            var monitor = CurrentMonitor;
            if (monitor is null)
            {
                _logger.Warn("No monitor is available; overlay update skipped.");
                return;
            }

            var style = _settings.Current.Style.Clone();
            style.OffsetX = 0;
            style.OffsetY = 0;
            _overlayService.Apply(
                style,
                monitor,
                _settings.Current.OverlayOffsetX,
                _settings.Current.OverlayOffsetY,
                IsVisible);
        }
        catch (Exception ex)
        {
            _logger.Error("Overlay update failed.", ex);
        }
    }

    public void ToggleOverlay() => _settings.SetOverlayEnabled(!_settings.Current.OverlayEnabled);

    public void SetOverlayEnabled(bool enabled) => _settings.SetOverlayEnabled(enabled);

    public void ToggleHidden()
    {
        _settings.SetOverlayHidden(!_settings.IsOverlayHidden);
        if (_settings.IsOverlayHidden)
            _logger.Info("Overlay hidden via shortcut.");
        else
            _logger.Info("Overlay shown via shortcut.");
    }

    public void SelectMonitor(string? deviceId)
    {
        _settings.Update(s => s.MonitorDeviceId = deviceId);
        Apply();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void OpenDataFolder(string path) => DwmHelperShim.Open(path);

    public string StatusText()
    {
        if (!_settings.Current.OverlayEnabled) return "Katman kapalı";
        if (_settings.IsOverlayHidden) return "Katman gizli";
        var monitor = CurrentMonitor;
        return monitor is null ? "Katman etkin" : $"Katman etkin: {monitor.FriendlyName}";
    }

    public void Dispose()
    {
        _overlayService.Dispose();
    }

    private static class DwmHelperShim
    {
        public static void Open(string path)
        {
            try
            {
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
            }
            catch
            {
                // Non-critical.
            }
        }
    }
}
