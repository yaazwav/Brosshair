using Brosshair.Core.Models;
using Brosshair.Core.Services;

namespace Brosshair.Core.Tests;

public class PresetSerializerTests
{
    private static Preset CreatePreset(string name = "Test Crosshair") => new()
    {
        Id = "test-id",
        Name = name,
        Category = PresetCategories.Classic,
        Description = "A test preset",
        IsBuiltIn = true,
        Style = new CrosshairStyle
        {
            Length = 12,
            Thickness = 2.5,
            Gap = 4,
            Color = new RgbColor(10, 20, 30),
            ShowCenterDot = true
        }
    };

    [Fact]
    public void SerializePreset_RoundTripsAllValues()
    {
        var preset = CreatePreset();
        var json = PresetSerializer.SerializePreset(preset);
        var restored = PresetSerializer.DeserializePreset(json);

        Assert.Equal(preset.Id, restored.Id);
        Assert.Equal(preset.Name, restored.Name);
        Assert.Equal(preset.Category, restored.Category);
        Assert.Equal(preset.Description, restored.Description);
        Assert.Equal(preset.Style.Length, restored.Style.Length);
        Assert.Equal(preset.Style.Thickness, restored.Style.Thickness);
        Assert.Equal(preset.Style.Color, restored.Style.Color);
        Assert.True(restored.Style.ShowCenterDot);
    }

    [Fact]
    public void ExportEnvelope_RoundTripsMultiplePresets()
    {
        var json = PresetSerializer.SerializeExport([CreatePreset("One"), CreatePreset("Two")]);
        var imported = PresetSerializer.DeserializeImport(json);

        Assert.Equal(2, imported.Count);
        Assert.Equal(new[] { "One", "Two" }, imported.Select(p => p.Name));
        Assert.All(imported, p => Assert.False(p.IsBuiltIn));
    }

    [Fact]
    public void ImportAcceptsRawArray()
    {
        var json = $$"""
        [
          {
            "name": "Array Crosshair",
            "category": "Dot",
            "style": { "length": 8, "thickness": 1.5, "gap": 2, "color": { "r": 255, "g": 0, "b": 0 } }
          }
        ]
        """;

        var imported = PresetSerializer.DeserializeImport(json);
        var preset = Assert.Single(imported);
        Assert.Equal("Array Crosshair", preset.Name);
        Assert.False(preset.IsBuiltIn);
        Assert.Equal(new RgbColor(255, 0, 0), preset.Style.Color);
    }

    [Fact]
    public void ImportSingleObjectWorks()
    {
        var json = PresetSerializer.SerializePreset(CreatePreset("Single"));
        var imported = PresetSerializer.DeserializeImport(json);
        Assert.Single(imported);
        Assert.Equal("Single", imported[0].Name);
    }

    [Fact]
    public void ImportForcesCustomAndRegeneratesDuplicateIds()
    {
        var json = """
        [
          { "id": "same", "name": "First", "category": "", "style": {} },
          { "id": "same", "name": "Second", "category": "", "style": {} }
        ]
        """;

        var imported = PresetSerializer.DeserializeImport(json);
        Assert.Equal(2, imported.Count);
        Assert.NotEqual(imported[0].Id, imported[1].Id);
        Assert.All(imported, p => Assert.False(p.IsBuiltIn));
        Assert.All(imported, p => Assert.Equal(PresetCategories.Custom, p.Category));
    }

    [Fact]
    public void ImportNormalizesMissingNamesAndClampsStyle()
    {
        var json = """
        {
          "name": "   ",
          "category": "",
          "description": "",
          "style": { "length": 9999, "thickness": -5, "offsetX": 9999 }
        }
        """;

        var preset = Assert.Single(PresetSerializer.DeserializeImport(json));
        Assert.Equal("İçe aktarılan nişangah", preset.Name);
        Assert.Equal(PresetCategories.Custom, preset.Category);
        Assert.Equal(CrosshairStyle.MaxLength, preset.Style.Length);
        Assert.Equal(CrosshairStyle.MinThickness, preset.Style.Thickness);
        Assert.Equal(2000, preset.Style.OffsetX);
    }

    [Fact]
    public void ImportTruncatesOverlongNameAndDescription()
    {
        var longName = new string('n', Preset.MaxNameLength + 20);
        var longDescription = new string('d', Preset.MaxDescriptionLength + 20);
        var json = $$"""
        {
          "name": "{{longName}}",
          "description": "{{longDescription}}",
          "style": {}
        }
        """;

        var preset = Assert.Single(PresetSerializer.DeserializeImport(json));
        Assert.Equal(Preset.MaxNameLength, preset.Name.Length);
        Assert.Equal(Preset.MaxDescriptionLength, preset.Description.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    [InlineData("42")]
    [InlineData("[]")]
    public void ImportRejectsEmptyInvalidOrEmptyCollections(string json)
    {
        Assert.Throws<PresetImportException>(() => PresetSerializer.DeserializeImport(json));
    }

    [Fact]
    public void DeserializePresetRejectsEmptyImport()
    {
        Assert.Throws<PresetImportException>(() => PresetSerializer.DeserializePreset("[]"));
    }

    [Fact]
    public void PresetValidateRequiresAndTrimsName()
    {
        var preset = CreatePreset("   ");
        Assert.Throws<InvalidOperationException>(() => preset.Validate());

        preset.Name = "  Valid name  ";
        preset.Validate();
        Assert.Equal("Valid name", preset.Name);
    }

    [Fact]
    public void PresetValidateTruncatesDescriptionAndClampsStyle()
    {
        var preset = CreatePreset();
        preset.Description = new string('x', Preset.MaxDescriptionLength + 10);
        preset.Style.Length = 9999;
        preset.Validate();

        Assert.Equal(Preset.MaxDescriptionLength, preset.Description.Length);
        Assert.Equal(CrosshairStyle.MaxLength, preset.Style.Length);
    }

    [Fact]
    public void PresetValidateUsesCustomCategoryForBlankCategory()
    {
        var preset = CreatePreset();
        preset.Category = "   ";
        preset.Validate();
        Assert.Equal(PresetCategories.Custom, preset.Category);
    }
}
