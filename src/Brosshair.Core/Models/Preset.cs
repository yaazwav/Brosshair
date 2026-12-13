namespace Brosshair.Core.Models;

public enum CrosshairShape
{
    Classic,
    Dot,
    Circle,
    TShape,
    Cross,
    Square,
    Custom
}

/// <summary>Named, reusable crosshair configurations.</summary>
public sealed class Preset
{
    public const int MaxNameLength = 64;
    public const int MaxDescriptionLength = 240;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Adsız nişangah";
    public string Category { get; set; } = PresetCategories.Custom;
    public string Description { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
    public int SortOrder { get; set; }
    public CrosshairStyle Style { get; set; } = CrosshairStyle.CreateDefault();

    public Preset Clone() => new()
    {
        Id = Id,
        Name = Name,
        Category = Category,
        Description = Description,
        IsBuiltIn = IsBuiltIn,
        SortOrder = SortOrder,
        Style = Style.Clone()
    };

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new InvalidOperationException("Hazır ayar adı gerekli.");
        Name = Name.Trim();
        if (Name.Length > MaxNameLength)
            throw new InvalidOperationException($"Hazır ayar adı en fazla {MaxNameLength} karakter olabilir.");
        Category = string.IsNullOrWhiteSpace(Category) ? PresetCategories.Custom : Category.Trim();
        if (Description.Length > MaxDescriptionLength)
            Description = Description[..MaxDescriptionLength];
        Style.ClampInPlace();
    }
}

public static class PresetCategories
{
    public const string All = "All";
    public const string Favorites = "Favorites";
    public const string Classic = "Classic";
    public const string Dot = "Dot";
    public const string Circle = "Circle";
    public const string TShape = "T-Shape";
    public const string Square = "Square";
    public const string Minimal = "Minimal";
    public const string Bold = "Bold";
    public const string Tactical = "Tactical";
    public const string Colorful = "Colorful";
    public const string Custom = "Custom";

    public static readonly string[] Ordered =
    [
        All, Favorites, Classic, Dot, Circle, TShape, Square, Minimal, Bold, Tactical, Colorful, Custom
    ];
}
