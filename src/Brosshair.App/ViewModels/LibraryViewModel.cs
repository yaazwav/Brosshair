using System.Collections.ObjectModel;
using System.Windows.Input;
using Brosshair.App.Mvvm;
using Brosshair.App.Services;
using Brosshair.Core.Models;
using Brosshair.Core.Services;
using Brosshair.Infrastructure.Repositories;

namespace Brosshair.App.ViewModels;

public sealed class LibraryViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly PresetRepository _presets;
    private readonly IDialogService _dialogs;
    private readonly NavigationService _navigation;
    private readonly IAppLogger _logger;

    private string _searchText = string.Empty;
    private string _selectedCategory = PresetCategories.All;
    private PresetItemViewModel? _selectedPreset;
    private string _statusMessage = string.Empty;
    private bool _isBusy;

    public LibraryViewModel(
        SettingsService settings,
        PresetRepository presets,
        IDialogService dialogs,
        NavigationService navigation,
        IAppLogger logger)
    {
        _settings = settings;
        _presets = presets;
        _dialogs = dialogs;
        _navigation = navigation;
        _logger = logger;

        SelectCategoryCommand = new RelayCommand(parameter =>
        {
            var name = parameter as string ?? (parameter as CategoryItemViewModel)?.Name;
            if (!string.IsNullOrWhiteSpace(name)) SelectedCategory = name;
        });
        ApplyCommand = new RelayCommand(_ => ApplySelected(), _ => SelectedPreset is not null);
        SelectPresetCommand = new RelayCommand(parameter =>
        {
            if (parameter is PresetItemViewModel item) SelectedPreset = item;
        });
        ToggleFavoriteCommand = new RelayCommand(parameter =>
        {
            var target = parameter as PresetItemViewModel ?? SelectedPreset;
            if (target is not null) ToggleFavorite(target);
        });
        DeleteCommand = new AsyncRelayCommand(DeleteSelectedAsync, () => SelectedPreset?.CanDelete == true);
        CustomizeCommand = new RelayCommand(_ =>
        {
            if (SelectedPreset is null) return;
            _settings.ApplyStyle(SelectedPreset.Model.Style, SelectedPreset.Id, SelectedPreset.Name, fromEditor: false);
            _navigation.Navigate("editor");
        });
        ImportCommand = new AsyncRelayCommand(ImportAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        ShareCommand = new AsyncRelayCommand(ShareSelectedAsync, () => SelectedPreset is not null);
        ImportCodeCommand = new AsyncRelayCommand(ImportFromCodeAsync);
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);

        _settings.LibraryStateChanged += (_, _) => Refresh(keepSelection: true);
        _settings.StyleChanged += (_, _) => UpdateActiveState();
        _settings.GeneralChanged += (_, _) => Refresh(keepSelection: true);
        _presets.Changed += (_, _) => Refresh(keepSelection: true);
        _navigation.NavigateRequested += key =>
        {
            if (string.Equals(key, "library", StringComparison.OrdinalIgnoreCase)) Refresh(keepSelection: true);
        };

        RebuildCategories();
        Refresh(keepSelection: false);
    }

    public ObservableCollection<PresetItemViewModel> Presets { get; } = new();
    public ObservableCollection<CategoryItemViewModel> Categories { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value)) Refresh(keepSelection: true);
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (string.Equals(_selectedCategory, value, StringComparison.Ordinal)) return;
            _selectedCategory = value;
            OnPropertyChanged();
            foreach (var category in Categories)
                category.IsSelected = string.Equals(category.Name, value, StringComparison.OrdinalIgnoreCase);
            Refresh(keepSelection: true);
        }
    }

    public PresetItemViewModel? SelectedPreset
    {
        get => _selectedPreset;
        set
        {
            if (!SetProperty(ref _selectedPreset, value)) return;
            _selectedId = value?.Id;
            foreach (var preset in Presets)
                preset.IsSelected = ReferenceEquals(preset, value);
            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(SelectedPreviewStyle));
            OnPropertyChanged(nameof(SelectedDescription));
            OnPropertyChanged(nameof(SelectedHeader));
            OnPropertyChanged(nameof(SelectedBadges));
            OnPropertyChanged(nameof(FavoriteButtonText));
            RaiseCommandStates();
        }
    }

    public bool HasSelection => SelectedPreset is not null;
    public CrosshairStyle? SelectedPreviewStyle => SelectedPreset?.PreviewStyle;
    public string SelectedDescription => SelectedPreset?.Description ?? string.Empty;
    public string SelectedHeader => SelectedPreset is null ? "Bir nişangah seç" : SelectedPreset.Name;
    public string SelectedBadges => SelectedPreset is null
        ? string.Empty
        : $"{SelectedPreset.Category} · {SelectedPreset.KindLabel}";
    public string FavoriteButtonText => SelectedPreset?.IsFavorite == true ? "Favorilerden çıkar" : "Favorilere ekle";

    public int ResultCount => Presets.Count;
    public string ResultCountText => ResultCount == 1 ? "1 nişangah" : $"{ResultCount} nişangah";
    public bool IsEmpty => Presets.Count == 0;

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public ICommand SelectCategoryCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand SelectPresetCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CustomizeCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand ShareCommand { get; }
    public ICommand ImportCodeCommand { get; }
    public ICommand ClearSearchCommand { get; }

    public void ApplySelected()
    {
        if (SelectedPreset is null) return;
        _settings.ApplyStyle(SelectedPreset.Model.Style, SelectedPreset.Id, SelectedPreset.Name, fromEditor: false);
        UpdateActiveState();
        StatusMessage = $"'{SelectedPreset.Name}' katmana uygulandı.";
    }

    private void ToggleFavorite(PresetItemViewModel item)
    {
        var isFavorite = _settings.ToggleFavorite(item.Id);
        item.IsFavorite = isFavorite;
        OnPropertyChanged(nameof(FavoriteButtonText));
        UpdateFavoriteCount();
        if (string.Equals(SelectedCategory, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase))
            Refresh(keepSelection: true);
        StatusMessage = isFavorite ? $"'{item.Name}' favorilere eklendi." : $"'{item.Name}' favorilerden çıkarıldı.";
    }

    private async Task DeleteSelectedAsync()
    {
        var item = SelectedPreset;
        if (item is null || !item.CanDelete) return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Özel hazır ayarı sil",
            $"'{item.Name}' silinsin mi? Bu işlem geri alınamaz. Yerleşik hazır ayarlar hiçbir zaman etkilenmez.",
            "Sil",
            danger: true);
        if (!confirmed) return;

        try
        {
            await _presets.DeleteCustomAsync(item.Id);
            StatusMessage = $"'{item.Name}' silindi.";
            if (string.Equals(_settings.Current.ActivePresetId, item.Id, StringComparison.OrdinalIgnoreCase))
            {
                // Keep the current appearance but stop referencing a deleted preset.
                _settings.ApplyStyle(_settings.Current.Style, null, null, fromEditor: true);
            }
            Refresh(keepSelection: false);
        }
        catch (Exception ex)
        {
            _logger.Error("Deleting a preset failed.", ex);
            await _dialogs.ShowAsync("Hazır ayar silinemedi", ex.Message);
        }
    }

    private async Task ImportAsync()
    {
        var path = _dialogs.PickOpenFile("Nişangah hazır ayarlarını içe aktar", "Brosshair hazır ayarları (*.json)|*.json|Tüm dosyalar (*.*)|*.*");
        if (path is null) return;

        IsBusy = true;
        try
        {
            var json = await File.ReadAllTextAsync(path);
            var result = await _presets.ImportAsync(json);
            Refresh(keepSelection: false);
            StatusMessage = $"{result.Added} hazır ayar içe aktarıldı.";
            var renamed = result.Renamed > 0 ? $"\n{result.Renamed} hazır ayarın adı zaten kullanıldığı için değiştirildi." : string.Empty;
            await _dialogs.ShowAsync("İçe aktarma tamamlandı", $"'{Path.GetFileName(path)}' dosyasından {result.Added} hazır ayar içe aktarıldı.{renamed}");
        }
        catch (PresetImportException ex)
        {
            _logger.Warn("Preset import failed validation.", ex);
            await _dialogs.ShowAsync("İçe aktarma başarısız", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Preset import failed.", ex);
            await _dialogs.ShowAsync("İçe aktarma başarısız", $"Dosya içe aktarılamadı.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExportAsync()
    {
        var path = _dialogs.PickSaveFile(
            "Nişangah hazır ayarlarını dışa aktar",
            "Brosshair hazır ayarları (*.json)|*.json|Tüm dosyalar (*.*)|*.*",
            $"brosshair-presets-{DateTime.Now:yyyyMMdd}.json");
        if (path is null) return;

        IsBusy = true;
        try
        {
            await _presets.ExportAsync(path, includeBuiltIns: true);
            StatusMessage = $"{_presets.GetAll().Count} hazır ayar dışa aktarıldı.";
            await _dialogs.ShowAsync("Dışa aktarma tamamlandı", $"Tüm hazır ayarlar şuraya aktarıldı:\n{path}");
        }
        catch (Exception ex)
        {
            _logger.Error("Preset export failed.", ex);
            await _dialogs.ShowAsync("Dışa aktarma başarısız", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ShareSelectedAsync()
    {
        var item = SelectedPreset;
        if (item is null) return;

        try
        {
            var code = PresetShareCode.Create(item.Model);
            await _dialogs.ShowShareCodeAsync("Nişangahı paylaş", item.Name, code);
            StatusMessage = $"'{item.Name}' için paylaşım kodu oluşturuldu.";
        }
        catch (Exception ex)
        {
            _logger.Error("Creating a share code failed.", ex);
            await _dialogs.ShowAsync("Paylaşım kodu oluşturulamadı", ex.Message);
        }
    }

    private async Task ImportFromCodeAsync()
    {
        var input = await _dialogs.PromptShareCodeAsync("Paylaşım koduyla içe aktar");
        if (input is null) return;

        IsBusy = true;
        try
        {
            var imported = await _presets.ImportShareCodeAsync(input.Code);
            var isFavorite = input.AddToFavorites
                ? _settings.SetFavorite(imported.Id, true)
                : _settings.IsFavorite(imported.Id);

            if (!isFavorite && string.Equals(SelectedCategory, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase))
                SelectedCategory = PresetCategories.All;

            Refresh(keepSelection: false);
            var item = Presets.FirstOrDefault(p => string.Equals(p.Id, imported.Id, StringComparison.OrdinalIgnoreCase));
            if (item is not null) SelectedPreset = item;

            StatusMessage = isFavorite
                ? $"'{imported.Name}' içe aktarıldı ve favorilere eklendi."
                : $"'{imported.Name}' içe aktarıldı.";

            var favoriteNote = isFavorite
                ? "\nNişangah favorilerine eklendi."
                : "\nNişangahı kitaplıktan favorilerine ekleyebilirsin.";
            await _dialogs.ShowAsync("İçe aktarma tamamlandı", $"'{imported.Name}' paylaşım kodundan içe aktarıldı.{favoriteNote}");
        }
        catch (PresetImportException ex)
        {
            _logger.Warn("Share code import failed validation.", ex);
            await _dialogs.ShowAsync("Paylaşım kodu geçersiz", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Share code import failed.", ex);
            await _dialogs.ShowAsync("İçe aktarma başarısız", $"Paylaşım kodu içe aktarılamadı.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RebuildCategories()
    {
        var favoriteCount = _settings.Current.FavoritePresetIds.Count;
        var all = _presets.GetAll();
        var names = new List<string> { PresetCategories.All, PresetCategories.Favorites };
        names.AddRange(BuiltInPresetCatalog.Categories);
        if (_presets.CustomPresets.Count > 0 || all.Any(p => p.Category == PresetCategories.Custom))
            names.Add(PresetCategories.Custom);

        Categories.Clear();
        foreach (var name in names.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var count = string.Equals(name, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase)
                ? favoriteCount
                : PresetFilter.CountInCategory(all, name, null);
            Categories.Add(new CategoryItemViewModel(name, count, string.Equals(name, _selectedCategory, StringComparison.OrdinalIgnoreCase)));
        }
    }

    private void UpdateFavoriteCount()
    {
        var category = Categories.FirstOrDefault(c => string.Equals(c.Name, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase));
        if (category is not null) category.Count = _settings.Current.FavoritePresetIds.Count;
    }

    private void UpdateActiveState()
    {
        foreach (var item in Presets)
            item.IsActive = string.Equals(item.Id, _settings.Current.ActivePresetId, StringComparison.OrdinalIgnoreCase);
    }

    private void Refresh(bool keepSelection)
    {
        var previousId = keepSelection ? _selectedId ?? SelectedPreset?.Id : null;
        var all = _presets.GetAll();
        var filtered = PresetFilter.Apply(
            all,
            SearchText,
            SelectedCategory,
            favoritesOnly: string.Equals(SelectedCategory, PresetCategories.Favorites, StringComparison.OrdinalIgnoreCase),
            favoriteIds: _settings.Current.FavoritePresetIds);

        _selectedId = previousId;
        Presets.Clear();
        foreach (var preset in filtered)
            Presets.Add(new PresetItemViewModel(preset, _settings.IsFavorite(preset.Id), preset.Id == _settings.Current.ActivePresetId));

        RebuildCategories();
        OnPropertyChanged(nameof(ResultCount));
        OnPropertyChanged(nameof(ResultCountText));
        OnPropertyChanged(nameof(IsEmpty));

        var restored = previousId is null ? null : Presets.FirstOrDefault(p => string.Equals(p.Id, previousId, StringComparison.OrdinalIgnoreCase));
        SelectedPreset = restored ?? Presets.FirstOrDefault();
        RaiseCommandStates();
    }

    private string? _selectedId;

    private void RaiseCommandStates()
    {
        (ApplyCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (DeleteCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (CustomizeCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ShareCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }
}
