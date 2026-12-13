using Brosshair.App.Mvvm;
using Brosshair.Core.Models;

namespace Brosshair.App.ViewModels;

public sealed class PresetItemViewModel : ObservableObject
{
    public PresetItemViewModel(Preset preset, bool isFavorite, bool isActive = false)
    {
        Model = preset;
        IsFavorite = isFavorite;
        IsActive = isActive;
    }

    public Preset Model { get; }
    public string Id => Model.Id;
    public string Name => Model.Name;
    public string Category => PresetCategoryLabels.Translate(Model.Category);
    public string Description => string.IsNullOrWhiteSpace(Model.Description) ? "Özel nişangah." : Model.Description;
    public bool IsBuiltIn => Model.IsBuiltIn;
    public bool CanDelete => !Model.IsBuiltIn;
    public string ColorHex => Model.Style.Color.ToHex();
    public string KindLabel => Model.IsBuiltIn ? "Yerleşik" : "Özel";
    public CrosshairStyle PreviewStyle => Model.Style.Clone();
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name[..1].ToUpperInvariant();

    private bool _isFavorite;
    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed class CategoryItemViewModel : ObservableObject
{
    public CategoryItemViewModel(string name, int count, bool isSelected)
    {
        Name = name;
        Count = count;
        _isSelected = isSelected;
    }

    public string Name { get; }
    public string Label => PresetCategoryLabels.Translate(Name);

    private int _count;
    public int Count
    {
        get => _count;
        set => SetProperty(ref _count, value);
    }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed record ColorSwatch(string Hex, string Name);

internal static class PresetCategoryLabels
{
    public static string Translate(string? category) => category switch
    {
        PresetCategories.All => "Tümü",
        PresetCategories.Favorites => "Favoriler",
        PresetCategories.Classic => "Klasik",
        PresetCategories.Dot => "Nokta",
        PresetCategories.Circle => "Daire",
        PresetCategories.TShape => "T Biçimli",
        PresetCategories.Square => "Kare",
        PresetCategories.Minimal => "Minimal",
        PresetCategories.Bold => "Kalın",
        PresetCategories.Tactical => "Taktik",
        PresetCategories.Colorful => "Renkli",
        PresetCategories.Custom => "Özel",
        _ => category ?? string.Empty
    };
}
