using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Brosshair.App.Services;
using Brosshair.App.ViewModels;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure;
using Brosshair.Infrastructure.Logging;
using Brosshair.Infrastructure.Repositories;
using Brosshair.Infrastructure.Services;
using Brosshair.Infrastructure.Storage;
using Brosshair.Overlay;

namespace Brosshair.App;

/// <summary>
/// Composition root. Builds every service by hand (the object graph is small and explicit),
/// owns the single-instance guard, and wires the shell, tray, hotkeys and overlay together.
/// </summary>
public partial class App : Application
{
    private const string MutexName = @"Local\Brosshair.SingleInstance.7E4E1E5A";
    private const string ActivateEventName = @"Local\Brosshair.Activate.7E4E1E5A";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _activateWait;

    private AppPaths _paths = null!;
    private FileLogger _logger = null!;
    private SettingsService _settings = null!;
    private PresetRepository _presets = null!;
    private StartupService _startup = null!;
    private ThemeService _theme = null!;
    private OverlayController _overlay = null!;
    private HotkeyService _hotkeys = null!;
    private TrayService _tray = null!;
    private IDialogService _dialogs = null!;
    private DiscordRpcService _discord = null!;
    private MainViewModel _mainViewModel = null!;
    private bool _startMinimized;
    private bool _initialized;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    public bool IsExiting { get; private set; }
    public SettingsService SettingsService => _settings;
    public TrayService Tray => _tray;
    public AppPaths Paths => _paths;
    public IDialogService Dialogs => _dialogs;

    protected override void OnStartup(StartupEventArgs e)
    {
        _startMinimized = e.Args.Any(arg =>
            string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(arg, "/minimized", StringComparison.OrdinalIgnoreCase));

        try
        {
            _singleInstanceMutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
            if (!createdNew)
            {
                SignalExistingInstance();
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
                Shutdown();
                return;
            }
        }
        catch (Exception ex)
        {
            // A broken mutex must never block startup.
            System.Diagnostics.Debug.WriteLine($"Single-instance mutex failed: {ex}");
        }

        try
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
            _activateWait = ThreadPool.RegisterWaitForSingleObject(
                _activateEvent,
                (_, _) => Dispatcher.BeginInvoke(new Action(ShowMainWindow), DispatcherPriority.Send),
                null,
                Timeout.Infinite,
                executeOnlyOnce: false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Activation event failed: {ex}");
        }

        base.OnStartup(e);
        _ = BootstrapAsync(e.Args);
    }

    private async Task BootstrapAsync(string[] args)
    {
        try
        {
            _paths = AppPaths.CreateDefault();
            _paths.EnsureDirectories();
            _logger = new FileLogger(_paths);
            _logger.Info($"Brosshair starting. OS={Environment.OSVersion}, .NET={Environment.Version}, x64={Environment.Is64BitProcess}, args={string.Join(' ', args)}");

            var store = new JsonFileStore(_logger);
            var settingsRepository = new SettingsRepository(_paths, store, _logger);
            _presets = new PresetRepository(_paths, store, _logger);
            _startup = new StartupService(_logger);
            _settings = new SettingsService(settingsRepository, _logger);
            _dialogs = new DialogService();

            await _settings.InitializeAsync();
            await _presets.LoadAsync();

            var monitorService = new MonitorService(_logger);
            var overlayService = new OverlayService();
            _overlay = new OverlayController(_settings, monitorService, overlayService, _logger);
            _hotkeys = new HotkeyService(_logger);
            _tray = new TrayService(_logger);
            _theme = new ThemeService(_settings, settingsRepository);
            _discord = new DiscordRpcService(_logger);

            _mainViewModel = new MainViewModel(
                _settings,
                _presets,
                _overlay,
                _hotkeys,
                _startup,
                _dialogs,
                _logger,
                _paths,
                _theme,
                _discord);

            var window = new MainWindow { DataContext = _mainViewModel };
            MainWindow = window;

            _theme.Apply();
            _theme.AttachWindow(window);

            WireTray();
            WireHotkeys();
            WireSettings();

            var handle = new WindowInteropHelper(window).Handle;
            _hotkeys.Attach(handle);
            if (!_hotkeys.TryApply(_settings.Current.Hotkeys, out var hotkeyError) && hotkeyError is not null)
                _logger.Warn($"Global shortcuts were not registered: {hotkeyError}");

            _tray.Initialize(_settings.Current.ShowTrayIcon);
            _tray.UpdateState(_settings.Current.OverlayEnabled, _settings.IsOverlayHidden);

            _overlay.Initialize();
            UpdateDiscordPresence();
            _discord.Start();
            window.Closed += (_, _) => _logger.Info("Main window closed.");
            window.Loaded += OnMainWindowLoaded;

            _initialized = true;

            var hide = _startMinimized || _settings.Current.HideOnStartup;
            if (hide && _settings.Current.ShowTrayIcon)
            {
                _logger.Info("Starting minimized to the tray.");
                window.ShowInTaskbar = false;
                window.Hide();
            }
            else
            {
                window.Show();
            }

            _logger.Info("Startup complete.");
        }
        catch (Exception ex)
        {
            _logger?.Error("Startup failed.", ex);
            MessageBox.Show(
                $"Brosshair başlatılamadı.\n\n{ex.Message}\n\nAyrıntılar günlük dosyasına yazıldı.",
                "Brosshair – başlatma hatası",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            RequestExit();
        }
    }

    private void OnMainWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (MainWindow is MainWindow window)
        {
            _theme.AttachWindow(window);
            if (_startMinimized && _settings.Current.ShowTrayIcon && window.IsVisible)
                window.HideToTray(showBalloon: false);
        }
    }

    private void WireTray()
    {
        _tray.ShowRequested += (_, _) => ShowMainWindow();
        _tray.ToggleOverlayRequested += (_, _) => _overlay.ToggleOverlay();
        _tray.ToggleHiddenRequested += (_, _) => _overlay.ToggleHidden();
        _tray.SettingsRequested += (_, _) =>
        {
            ShowMainWindow();
            _mainViewModel.Navigate("settings");
        };
        _tray.ExitRequested += (_, _) => RequestExit();
    }

    private void WireHotkeys()
    {
        _hotkeys.ToggleRequested += (_, _) => _overlay.ToggleOverlay();
        _hotkeys.HideRequested += (_, _) => _overlay.ToggleHidden();
    }

    private void WireSettings()
    {
        _settings.GeneralChanged += (_, _) => OnGeneralSettingsChanged();
        _settings.StyleChanged += (_, _) =>
        {
            _tray.UpdateState(_settings.Current.OverlayEnabled, _settings.IsOverlayHidden);
            UpdateDiscordPresence();
        };
        _settings.OverlayVisibilityChanged += (_, _) =>
        {
            _tray.UpdateState(_settings.Current.OverlayEnabled, _settings.IsOverlayHidden);
            UpdateDiscordPresence();
        };
    }

    private void UpdateDiscordPresence()
    {
        if (_discord is null || _settings is null) return;
        try
        {
            var visible = _settings.Current.OverlayEnabled && !_settings.IsOverlayHidden;
            _discord.Configure(
                _settings.Current.DiscordRpcEnabled,
                DiscordRpcProtocol.BuildActivity(_settings.Current, visible));
        }
        catch (Exception ex)
        {
            _logger.Warn("Updating the Discord presence failed.", ex);
        }
    }

    private void OnGeneralSettingsChanged()
    {
        try
        {
            _tray.SetVisible(_settings.Current.ShowTrayIcon);
            _tray.UpdateState(_settings.Current.OverlayEnabled, _settings.IsOverlayHidden);
            _theme.Apply();
            if (MainWindow is MainWindow window) _theme.AttachWindow(window);
            UpdateDiscordPresence();
        }
        catch (Exception ex)
        {
            _logger.Error("Applying updated settings failed.", ex);
        }
    }

    public void ShowMainWindow()
    {
        if (IsExiting) return;
        if (MainWindow is MainWindow window)
        {
            window.ShowFromTray();
            window.Activate();
        }
    }

    public void RequestExit()
    {
        if (IsExiting) return;
        IsExiting = true;
        _logger?.Info("Exit requested.");
        try
        {
            MainWindow?.Close();
        }
        catch
        {
            // Close is best effort; Shutdown follows.
        }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.Info("Brosshair shutting down.");

        try
        {
            _activateWait?.Unregister(null);
            _activateWait = null;
            _activateEvent?.Dispose();
            _activateEvent = null;
        }
        catch
        {
            // Ignore activation cleanup failures.
        }

        try
        {
            if (_initialized && _settings is not null)
                Task.Run(() => _settings.SaveNowAsync()).Wait(TimeSpan.FromSeconds(4));
        }
        catch (Exception ex)
        {
            _logger?.Warn("Final settings save did not complete.", ex);
        }

        SafeDispose(_tray, "tray");
        SafeDispose(_discord, "Discord Rich Presence");
        SafeDispose(_hotkeys, "hotkeys");
        SafeDispose(_overlay, "overlay");
        SafeDispose(_settings, "settings");

        try
        {
            if (_singleInstanceMutex is not null)
            {
                _singleInstanceMutex.ReleaseMutex();
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
            }
        }
        catch
        {
            // The mutex may not be owned if startup failed early.
        }

        base.OnExit(e);
    }

    private void SafeDispose(IDisposable? disposable, string name)
    {
        try
        {
            disposable?.Dispose();
        }
        catch (Exception ex)
        {
            _logger?.Warn($"Disposing {name} failed.", ex);
        }
    }

    private static void SignalExistingInstance()
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try
            {
                using var handle = EventWaitHandle.OpenExisting(ActivateEventName);
                handle.Set();
                return;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                Thread.Sleep(50);
            }
            catch
            {
                return;
            }
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logger?.Error("Unhandled UI exception.", e.Exception);
        e.Handled = true;
        try
        {
            MessageBox.Show(
                $"Brosshair beklenmeyen bir hatayla karşılaştı ve kapanacak.\n\n{e.Exception.Message}",
                "Brosshair – beklenmeyen hata",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch
        {
            // Showing the error is best effort.
        }
        RequestExit();
    }

    private void OnDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
            _logger?.Error("Unhandled background exception.", exception);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger?.Error("Unobserved task exception.", e.Exception);
        e.SetObserved();
    }
}
