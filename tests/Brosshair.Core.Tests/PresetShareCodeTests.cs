using Brosshair.Core.Models;
using Brosshair.Core.Services;

namespace Brosshair.Core.Tests;

public class PresetShareCodeTests
{
    private static Preset CreatePreset(string name = "Shared Crosshair") => new()
    {
        Id = "shared-id",
        Name = name,
        Category = PresetCategories.Tactical,
        Description = "A crosshair shared between players.",
        IsBuiltIn = true,
        Style = new CrosshairStyle
        {
            Length = 14,
            Thickness = 2.5,
            Gap = 5,
            Color = new RgbColor(12, 200, 90),
            ShowCenterDot = true,
            ShowCircle = true,
            CircleDiameter = 34,
            OffsetX = 12,
            OffsetY = -6
        }
    };

    [Fact]
    public void CreateAndParseRoundTripsEverySharedValue()
    {
        var preset = CreatePreset();
        var code = PresetShareCode.Create(preset);
        var restored = PresetShareCode.Parse(code);

        Assert.StartsWith("BRX1.", code);
        Assert.Equal(preset.Id, restored.Id);
        Assert.Equal(preset.Name, restored.Name);
        Assert.Equal(preset.Category, restored.Category);
        Assert.Equal(preset.Description, restored.Description);
        Assert.False(restored.IsBuiltIn);
        Assert.Equal(preset.Style.Length, restored.Style.Length);
        Assert.Equal(preset.Style.Thickness, restored.Style.Thickness);
        Assert.Equal(preset.Style.Gap, restored.Style.Gap);
        Assert.Equal(preset.Style.Color, restored.Style.Color);
        Assert.True(restored.Style.ShowCenterDot);
        Assert.True(restored.Style.ShowCircle);
        Assert.Equal(preset.Style.CircleDiameter, restored.Style.CircleDiameter);
        Assert.Equal(12, restored.Style.OffsetX);
        Assert.Equal(-6, restored.Style.OffsetY);
    }

    [Fact]
    public void ShareCodeIsCompactAndUsesUrlSafeCharacters()
    {
        var code = PresetShareCode.Create(CreatePreset());
        var payload = code["BRX1.".Length..];

        Assert.DoesNotContain('+', payload);
        Assert.DoesNotContain('/', payload);
        Assert.DoesNotContain('=', payload);
        Assert.DoesNotContain('\n', code);
        Assert.True(code.Length < 700, $"Share code was unexpectedly long: {code.Length} characters.");
    }

    [Fact]
    public void ParseToleratesWhitespaceAndLineBreaksFromClipboard()
    {
        var code = PresetShareCode.Create(CreatePreset("Wrapped"));
        var wrapped = $"  {code[..20]}\n{code[20..60]}\r\n{code[60..]}  ";

        var restored = PresetShareCode.Parse(wrapped);

        Assert.Equal("Wrapped", restored.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a share code")]
    [InlineData("BRX1.only-one-part")]
    [InlineData("BRX1..checksum")]
    [InlineData("BRX2.payload.checksum")]
    public void ParseRejectsMissingOrUnknownCodes(string code)
    {
        Assert.Throws<PresetImportException>(() => PresetShareCode.Parse(code));
    }

    [Fact]
    public void ParseRejectsTamperedPayload()
    {
        var code = PresetShareCode.Create(CreatePreset());
        var parts = code.Split('.');
        var payload = parts[1].ToCharArray();
        payload[0] = payload[0] == 'A' ? 'B' : 'A';
        var tampered = $"{parts[0]}.{new string(payload)}.{parts[2]}";

        var exception = Assert.Throws<PresetImportException>(() => PresetShareCode.Parse(tampered));
        Assert.Contains("doğrulanamadı", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseRejectsTruncatedCode()
    {
        var code = PresetShareCode.Create(CreatePreset());
        var truncated = code[..^6];

        Assert.Throws<PresetImportException>(() => PresetShareCode.Parse(truncated));
    }

    [Fact]
    public void TryParseReturnsTheValidationMessageInsteadOfThrowing()
    {
        Assert.False(PresetShareCode.TryParse("garbage", out var preset, out var error));
        Assert.Null(preset);
        Assert.False(string.IsNullOrWhiteSpace(error));

        var code = PresetShareCode.Create(CreatePreset("Try parse"));
        Assert.True(PresetShareCode.TryParse(code, out preset, out error));
        Assert.NotNull(preset);
        Assert.Null(error);
    }

    [Fact]
    public void LooksLikeShareCodeOnlyAcceptsTheExpectedPrefix()
    {
        var code = PresetShareCode.Create(CreatePreset());

        Assert.True(PresetShareCode.LooksLikeShareCode(code));
        Assert.True(PresetShareCode.LooksLikeShareCode($"  {code}  "));
        Assert.False(PresetShareCode.LooksLikeShareCode(null));
        Assert.False(PresetShareCode.LooksLikeShareCode(""));
        Assert.False(PresetShareCode.LooksLikeShareCode("BRX1"));
        Assert.False(PresetShareCode.LooksLikeShareCode("{\"name\":\"JSON\"}"));
    }

    [Fact]
    public void CreateRejectsInvalidPresetNames()
    {
        var preset = CreatePreset("   ");

        Assert.Throws<InvalidOperationException>(() => PresetShareCode.Create(preset));
    }
}
