using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using Brosshair.App.ViewModels;

namespace Brosshair.App;

public partial class MainWindow : Window
{
    private const int WmGetMinMaxInfo = 0x0024;
    private const int MonitorDefaultToNearest = 2;

    private MainViewModel? _viewModel;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        StateChanged += (_, _) => UpdateMaximizeGlyph();
        Loaded += (_, _) => UpdateMaximizeGlyph();
    }

    /// <summary>
    /// A borderless window otherwise maximizes over the taskbar. Constrain the maximize
    /// bounds to the monitor work area (also correct for multi-monitor and docked taskbars).
    /// </summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle)?.AddHook(WindowProc);
    }

    private static IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmGetMinMaxInfo) return IntPtr.Zero;

        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
        {
            var minMax = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            minMax.MaxPosition.X = info.Work.Left - info.Monitor.Left;
            minMax.MaxPosition.Y = info.Work.Top - info.Monitor.Top;
            minMax.MaxSize.X = info.Work.Right - info.Work.Left;
            minMax.MaxSize.Y = info.Work.Bottom - info.Work.Top;
            Marshal.StructureToPtr(minMax, lParam, true);
            handled = true;
        }
        return IntPtr.Zero;
    }

    public bool IsHiddenToTray { get; private set; }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null) _viewModel.PageChanged -= OnPageChanged;
        _viewModel = DataContext as MainViewModel;
        if (_viewModel is not null) _viewModel.PageChanged += OnPageChanged;
    }

    private void OnPageChanged(object? sender, EventArgs e)
    {
        var app = (App)Application.Current;
        if (app.SettingsService.Current.ReducedMotion)
        {
            PageHost.BeginAnimation(OpacityProperty, null);
            PageHost.Opacity = 1;
            return;
        }

        PageHost.Opacity = 0;
        var duration = TryFindResource("MotionDurationNormal") is Duration d ? d : new Duration(TimeSpan.FromMilliseconds(170));
        var easing = TryFindResource("MotionEaseOut") is IEasingFunction ease ? ease : new CubicEase { EasingMode = EasingMode.EaseOut };
        PageHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = easing });
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (DataContext is MainViewModel vm) vm.SearchCommand.Execute(null);
        e.Handled = true;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        if (app.SettingsService.Current.MinimizeToTray)
            HideToTray(showBalloon: true);
        else
            WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        var app = (App)Application.Current;
        if (!app.IsExiting)
        {
            e.Cancel = true;
            if (app.SettingsService.Current.CloseToTray)
            {
                HideToTray(showBalloon: true);
            }
            else
            {
                app.RequestExit();
            }
            return;
        }
        base.OnClosing(e);
    }

    public void HideToTray(bool showBalloon)
    {
        Hide();
        IsHiddenToTray = true;
        if (showBalloon)
            ((App)Application.Current).Tray.ShowBalloon("Brosshair hâlâ çalışıyor", "Katman çalışmaya devam ediyor. Stüdyoyu yeniden açmak için tepsi simgesine çift tıkla.");
    }

    public void ShowFromTray()
    {
        if (!IsVisible) Show();
        IsHiddenToTray = false;
        WindowState = WindowState.Normal;
        ShowInTaskbar = true;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void UpdateMaximizeGlyph()
    {
        MaximizeButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        MaximizeButton.ToolTip = WindowState == WindowState.Maximized ? "Geri yükle" : "Ekranı kapla";
    }
}
