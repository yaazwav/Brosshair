using System.Windows;
using System.Windows.Threading;
using Brosshair.Core.Models;

namespace Brosshair.Overlay;

/// <summary>Owns the overlay window lifetime and marshals updates onto the UI thread.</summary>
public sealed class OverlayService : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly OverlayWindow _window;
    private readonly object _gate = new();
    private bool _disposed;
    private bool _lastVisible;
    private CrosshairStyle? _lastStyle;
    private MonitorInfo? _lastMonitor;
    private double _lastOffsetX;
    private double _lastOffsetY;

    public OverlayService()
    {
        _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        _window = new OverlayWindow();
        _window.DisplayConfigurationChanged += (_, _) =>
        {
            // Refresh only the same monitor immediately; the controller replaces MonitorInfo
            // with fresh bounds after enumerating displays.
            if (_lastMonitor is not null && _lastStyle is not null)
                Apply(_lastStyle, _lastMonitor, _lastOffsetX, _lastOffsetY, _lastVisible);
        };
    }

    public event EventHandler? DisplayConfigurationChanged
    {
        add => _window.DisplayConfigurationChanged += value;
        remove => _window.DisplayConfigurationChanged -= value;
    }

    public bool IsOverlayVisible => _window.IsVisible;

    public void Apply(CrosshairStyle style, MonitorInfo monitor, double offsetX, double offsetY, bool visible)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(monitor);
        lock (_gate)
        {
            if (_disposed) return;
            _lastStyle = style.Clone();
            _lastMonitor = monitor;
            _lastOffsetX = offsetX;
            _lastOffsetY = offsetY;
            _lastVisible = visible;
        }
        RunOnUi(() =>
        {
            if (_disposed) return;
            _window.SetStyle(style);
            if (visible) _window.ShowAt(monitor, offsetX, offsetY);
            else _window.HideOverlay();
        });
    }

    public void Shutdown()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
        }
        RunOnUi(() =>
        {
            try { _window.Shutdown(); }
            catch
            {
                // Shutdown is best effort; the process is exiting.
            }
        }, block: true);
    }

    private void RunOnUi(Action action, bool block = false)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
            return;
        }
        if (block) _dispatcher.Invoke(action);
        else _dispatcher.BeginInvoke(action, DispatcherPriority.Normal);
    }

    public void Dispose()
    {
        Shutdown();
    }
}
