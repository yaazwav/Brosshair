using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Brosshair.Core.Models;
using Brosshair.Core.Rendering;

namespace Brosshair.Overlay;

/// <summary>
/// Borderless, transparent, click-through, non-activating topmost window that hosts the
/// crosshair. The window is only as large as needed and is repositioned when displays change.
/// </summary>
public sealed class OverlayWindow : Window
{
    private const double RenderPaddingPixels = 2;
    private const int ReassertTopmostMilliseconds = 5000;

    private readonly CrosshairView _view;
    private readonly DispatcherTimer _topmostTimer;
    private HwndSource? _source;
    private bool _visible;
    private MonitorInfo? _lastMonitor;
    private double _lastOffsetX;
    private double _lastOffsetY;
    private CrosshairBounds _geometryBounds;
    private double _renderOriginX;
    private double _renderOriginY;
    private int _windowWidthPixels = 1;
    private int _windowHeightPixels = 1;

    public OverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SizeToContent = SizeToContent.Manual;
        Width = 1;
        Height = 1;
        Left = -32000;
        Top = -32000;
        Focusable = false;
        IsHitTestVisible = false;
        Title = "Brosshair Katmanı";

        _view = new CrosshairView
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            IsHitTestVisible = false
        };
        Content = new Grid { Background = Brushes.Transparent, IsHitTestVisible = false, Children = { _view } };

        _topmostTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(ReassertTopmostMilliseconds)
        };
        _topmostTimer.Tick += (_, _) =>
        {
            if (_visible && _lastMonitor is not null) ReassertTopmost();
        };

        SourceInitialized += OnSourceInitialized;
        Closed += OnClosed;
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) _topmostTimer.Start();
            else _topmostTimer.Stop();
        };
    }

    public event EventHandler? DisplayConfigurationChanged;

    public void SetStyle(CrosshairStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        var snapshot = style.Clone();
        _view.CrosshairStyle = snapshot;

        var primitives = CrosshairGeometryBuilder.Build(snapshot);
        _geometryBounds = CrosshairGeometryBuilder.GetBounds(primitives);
        if (primitives.Count == 0)
        {
            _windowWidthPixels = 1;
            _windowHeightPixels = 1;
            _renderOriginX = 0;
            _renderOriginY = 0;
        }
        else
        {
            _windowWidthPixels = Math.Max(1, (int)Math.Ceiling(_geometryBounds.Width + RenderPaddingPixels * 2));
            _windowHeightPixels = Math.Max(1, (int)Math.Ceiling(_geometryBounds.Height + RenderPaddingPixels * 2));
            _renderOriginX = RenderPaddingPixels - _geometryBounds.Left;
            _renderOriginY = RenderPaddingPixels - _geometryBounds.Top;
        }

        _view.RenderOriginX = _renderOriginX;
        _view.RenderOriginY = _renderOriginY;
    }

    public void ShowAt(MonitorInfo monitor, double offsetX, double offsetY)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        _lastMonitor = monitor;
        _lastOffsetX = offsetX;
        _lastOffsetY = offsetY;

        var scale = monitor.Scale;
        if (!double.IsFinite(scale) || scale <= 0) scale = 1;
        _view.DpiScale = scale;

        if (!IsVisible) Show();
        PositionWindow(monitor, offsetX, offsetY, scale);
        _visible = true;
        _topmostTimer.Start();
    }

    public void HideOverlay()
    {
        _visible = false;
        _topmostTimer.Stop();
        if (IsVisible) Hide();
    }

    public void Shutdown()
    {
        _visible = false;
        _topmostTimer.Stop();
        DisposeSource();
        Close();
    }

    private void PositionWindow(MonitorInfo monitor, double offsetX, double offsetY, double scale)
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        // Geometry and monitor coordinates are both expressed in physical pixels.
        // The render origin places the geometry's top-left edge inside the padded window,
        // while the window itself is anchored around the requested crosshair center.
        var widthPixels = _windowWidthPixels;
        var heightPixels = _windowHeightPixels;
        Width = widthPixels / scale;
        Height = heightPixels / scale;

        var anchorX = monitor.CenterX + offsetX;
        var anchorY = monitor.CenterY + offsetY;
        var x = (int)Math.Round(anchorX - _renderOriginX);
        var y = (int)Math.Round(anchorY - _renderOriginY);

        NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HWND_TOPMOST,
            x,
            y,
            widthPixels,
            heightPixels,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOOWNERZORDER);
    }

    private void ReassertTopmost()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HWND_TOPMOST,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE |
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOOWNERZORDER);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _source = HwndSource.FromHwnd(handle);
        _source?.AddHook(WndProc);

        var extended = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        extended |= NativeMethods.WS_EX_TRANSPARENT |
                    NativeMethods.WS_EX_TOOLWINDOW |
                    NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE, new IntPtr(extended));

        if (_lastMonitor is not null)
            PositionWindow(_lastMonitor, _lastOffsetX, _lastOffsetY, _lastMonitor.Scale);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case NativeMethods.WM_MOUSEACTIVATE:
                handled = true;
                return new IntPtr(NativeMethods.MA_NOACTIVATE);
            case NativeMethods.WM_DISPLAYCHANGE:
                DisplayConfigurationChanged?.Invoke(this, EventArgs.Empty);
                if (_lastMonitor is not null && _visible)
                    PositionWindow(_lastMonitor, _lastOffsetX, _lastOffsetY, _lastMonitor.Scale);
                break;
        }
        return IntPtr.Zero;
    }

    private void OnClosed(object? sender, EventArgs e) => DisposeSource();

    private void DisposeSource()
    {
        if (_source is null) return;
        _source.RemoveHook(WndProc);
        _source = null;
    }
}
