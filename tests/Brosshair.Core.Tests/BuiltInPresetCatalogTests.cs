using Brosshair.Core.Models;
using Brosshair.Core.Rendering;
using Brosshair.Core.Services;

namespace Brosshair.Core.Tests;

public class BuiltInPresetCatalogTests
{
    [Fact]
    public void CatalogContainsAtLeastFiftyPresets()
    {
        Assert.True(BuiltInPresetCatalog.Presets.Count >= 50,
            $"Expected at least 50 built-in presets but found {BuiltInPresetCatalog.Presets.Count}.");
    }

    [Fact]
    public void CatalogIdsAndNamesAreUnique()
    {
        var ids = BuiltInPresetCatalog.Presets.Select(p => p.Id).ToList();
        var names = BuiltInPresetCatalog.Presets.Select(p => p.Name).ToList();

        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(names.Count, names.Distinct(StringComparer.CurrentCultureIgnoreCase).Count());
    }

    [Fact]
    public void CatalogUsesDeclaredCategories()
    {
        var declared = BuiltInPresetCatalog.Categories.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.All(BuiltInPresetCatalog.Presets, preset => Assert.Contains(preset.Category, declared));
        Assert.All(BuiltInPresetCatalog.Presets, preset => Assert.True(preset.IsBuiltIn));
    }

    [Fact]
    public void EveryPresetHasVisibleGeometryAndIsBuildable()
    {
        foreach (var preset in BuiltInPresetCatalog.Presets)
        {
            Assert.True(preset.Style.HasVisibleGeometry, $"'{preset.Name}' has no visible geometry.");
            var primitives = CrosshairGeometryBuilder.Build(preset.Style);
            Assert.NotEmpty(primitives);
            Assert.All(primitives, p => Assert.True(p.Width > 0 || p.Height > 0));
        }
    }

    [Fact]
    public void PresetStylesAreUniqueBySignature()
    {
        var groups = BuiltInPresetCatalog.Presets
            .GroupBy(p => p.Style.Signature(), StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => string.Join(", ", g.Select(p => p.Name)))
            .ToList();

        Assert.True(groups.Count == 0, $"Duplicate crosshair geometry: {string.Join(" | ", groups)}");
    }

    [Fact]
    public void PresetStylesAreWithinDocumentedRanges()
    {
        foreach (var preset in BuiltInPresetCatalog.Presets)
        {
            var style = preset.Style;
            Assert.InRange(style.Length, CrosshairStyle.MinLength, CrosshairStyle.MaxLength);
            Assert.InRange(style.Thickness, CrosshairStyle.MinThickness, CrosshairStyle.MaxThickness);
            Assert.InRange(style.Gap, CrosshairStyle.MinGap, CrosshairStyle.MaxGap);
            Assert.InRange(style.Rotation, 0, 359.999);
            Assert.InRange(style.Opacity, CrosshairStyle.MinOpacity, CrosshairStyle.MaxOpacity);
            Assert.InRange(style.OutlineThickness, 0, 20);
        }
    }

    [Fact]
    public void CatalogCategoriesArePartOfTheDeclaredOrder()
    {
        var ordered = PresetCategories.Ordered.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.All(BuiltInPresetCatalog.Categories, category => Assert.Contains(category, ordered));
    }
}
