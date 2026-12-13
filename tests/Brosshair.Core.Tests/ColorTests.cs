using Brosshair.Core.Models;

namespace Brosshair.Core.Tests;

public class RgbColorTests
{
    [Theory]
    [InlineData("#FF0080", 255, 0, 128)]
    [InlineData("#ff0080", 255, 0, 128)]
    [InlineData("FF0080", 255, 0, 128)]
    [InlineData("#F08", 255, 0, 136)]
    [InlineData("f08", 255, 0, 136)]
    [InlineData("rgb(255, 0, 128)", 255, 0, 128)]
    [InlineData("RGB(1,2,3)", 1, 2, 3)]
    [InlineData("  #00FF00  ", 0, 255, 0)]
    public void TryParse_AcceptsSupportedFormats(string text, byte r, byte g, byte b)
    {
        Assert.True(RgbColor.TryParse(text, out var color));
        Assert.Equal(new RgbColor(r, g, b), color);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#GG0000")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("rgb(1,2)")]
    [InlineData("rgb(256,0,0)")]
    [InlineData("rgb(-1,0,0)")]
    [InlineData("red")]
    public void TryParse_RejectsMalformedOrOutOfRangeInput(string? text)
    {
        Assert.False(RgbColor.TryParse(text, out _));
    }

    [Fact]
    public void ToHex_IsUppercaseSixDigitForm()
    {
        Assert.Equal("#0A0B0C", new RgbColor(10, 11, 12).ToHex());
        Assert.Equal("#FFFFFF", RgbColor.White.ToHex());
        Assert.Equal("#000000", RgbColor.Black.ToHex());
    }

    [Fact]
    public void Parse_ThrowsForInvalidInput()
    {
        Assert.Throws<FormatException>(() => RgbColor.Parse("not-a-color"));
    }

    [Fact]
    public void Parse_ReturnsColorForValidInput()
    {
        Assert.Equal(new RgbColor(18, 52, 86), RgbColor.Parse("#123456"));
    }
}
