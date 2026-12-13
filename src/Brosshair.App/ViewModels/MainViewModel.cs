using System.Collections.ObjectModel;
using System.Windows.Input;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Services;
using Brosshair.Infrastructure;
using Brosshair.Infrastructure.Logging;
using Brosshair.Infrastructure.Repositories;
using Brosshair.Infrastructure.Services;

namespace Brosshair.App.ViewModels;

public sealed class NavigationItemViewModel
{
    public NavigationItemViewModel(string key, string title, string glyph, object page)
    {
        Key = key;
        Title = title;
        Glyph = glyph;
        Page = page;
    }

    public string Key { get; }
    public string Title { get; }
    public string Glyph { get; }
    public object Page { get; }
}

public sealed class MainViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly OverlayController _overlay;
    private readonly NavigationService _navigation;
    private NavigationItemViewModel? _selectedNavigation;
    private object _currentPage;
    private string _searchText = string.Empty;

    public MainViewModel(
        SettingsService settings,
        PresetRepository presets,
        OverlayController overlay,
        HotkeyService hotkeys,
        StartupService startup,
        IDialogService dialogs,
        FileLogger logger,
        AppPaths paths,
        ThemeService theme,
        DiscordRpcService discord)
    {
        _settings = settings;
        _overlay = overlay;
        _navigation = new NavigationService();

        Home = new HomeViewModel(settings, presets, overlay, _navigation);
        Library = new LibraryViewModel(settings, presets, dialogs, _navigation, logger);
        Editor = new EditorViewModel(settings, presets, dialogs, logger);
        Appearance = new AppearanceViewModel(settings);
        Settings = new SettingsViewModel(settings, startup, overlay, hotkeys, presets, dialogs, logger, paths, discord);
        About = new AboutViewModel(paths, dialogs);

        NavigationItems = new ObservableCollection<NavigationItemViewModel>
        {
            new("home", "Ana Sayfa", "\uE80F", Home),
            new("library", "Nişangah Kitaplığı", "\uE8F1", Library),
            new("editor", "Nişangah Düzenleyici", "\uE70F", Editor),
            new("appearance", "Görünüm", "\uE790", Appearance),
            new("settings", "Genel Ayarlar", "\uE713", Settings),
            new("about", "Hakkında", "\uE946", About)
        };

        _currentPage = Home;
        _selectedNavigation = NavigationItems[0];

        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is string key) Navigate(key);
        });
        SearchCommand = new RelayCommand(() =>
        {
            Library.SearchText = SearchText;
            Navigate("library");
        });
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);

        _navigation.NavigateRequested += Navigate;
        _settings.GeneralChanged += (_, _) => RefreshStatus();
        _settings.StyleChanged += (_, _) => RefreshStatus();
        _settings.OverlayVisibilityChanged += (_, _) => RefreshStatus();
        _overlay.StateChanged += (_, _) => RefreshStatus();
    }

    public HomeViewModel Home { get; }
    public LibraryViewModel Library { get; }
    public EditorViewModel Editor { get; }
    public AppearanceViewModel Appearance { get; }
    public SettingsViewModel Settings { get; }
    public AboutViewModel About { get; }

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    public NavigationItemViewModel? SelectedNavigation
    {
        get => _selectedNavigation;
        set
        {
            if (!SetProperty(ref _selectedNavigation, value) || value is null) return;
            CurrentPage = value.Page;
            if (value.Page is IActivatablePage activatable) activatable.OnNavigatedTo();
            PageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public object CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public bool OverlayEnabled => _settings.Current.OverlayEnabled;
    public bool OverlayHidden => _settings.IsOverlayHidden;
    public string OverlayStatusText => _overlay.StatusText();
    public string VersionText => $"v{AppInfo.Version}";

    public ICommand NavigateCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand ClearSearchCommand { get; }

    public event EventHandler? PageChanged;

    public void Navigate(string key)
    {
        var item = NavigationItems.FirstOrDefault(n => string.Equals(n.Key, key, StringComparison.OrdinalIgnoreCase));
        if (item is null) return;
        if (ReferenceEquals(item, SelectedNavigation))
        {
            if (item.Page is IActivatablePage activatable) activatable.OnNavigatedTo();
            return;
        }
        SelectedNavigation = item;
    }

    private void RefreshStatus()
    {
        OnPropertyChanged(nameof(OverlayEnabled));
        OnPropertyChanged(nameof(OverlayHidden));
        OnPropertyChanged(nameof(OverlayStatusText));
    }
}
