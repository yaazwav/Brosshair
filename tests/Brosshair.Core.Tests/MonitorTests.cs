using Brosshair.Core.Models;

namespace Brosshair.Core.Tests;

public class MonitorLayoutTests
{
    private static readonly MonitorInfo Left = new("left", "Left Display", 0, 0, 1920, 1080, true, 96);
    private static readonly MonitorInfo Right = new("right", "Right Display", 1920, 0, 2560, 1440, false, 144);

    [Fact]
    public void SelectReturnsRequestedMonitorCaseInsensitively()
    {
        Assert.Equal(Right, MonitorLayout.Select([Left, Right], "RIGHT"));
    }

    [Fact]
    public void SelectFallsBackToPrimaryWhenIdIsUnknown()
    {
        Assert.Equal(Left, MonitorLayout.Select([Right, Left], "missing"));
    }

    [Fact]
    public void SelectFallsBackToFirstWhenNoPrimaryExists()
    {
        var a = Left with { IsPrimary = false };
        var b = Right with { IsPrimary = false };
        Assert.Equal(a, MonitorLayout.Select([a, b], null));
    }

    [Fact]
    public void SelectReturnsNullForEmptyList()
    {
        Assert.Null(MonitorLayout.Select([], null));
    }

    [Fact]
    public void GetCenteredPositionCentersWindowAndAppliesOffset()
    {
        var (x, y) = MonitorLayout.GetCenteredPosition(Left, 720, 720);
        Assert.Equal(600, x);
        Assert.Equal(180, y);

        var (offsetX, offsetY) = MonitorLayout.GetCenteredPosition(Left, 720, 720, 10, -20);
        Assert.Equal(610, offsetX);
        Assert.Equal(160, offsetY);
    }

    [Fact]
    public void GetCenteredPositionUsesMonitorCenterNotOrigin()
    {
        var (x, y) = MonitorLayout.GetCenteredPosition(Right, 800, 600);
        Assert.Equal(2800, x);
        Assert.Equal(420, y);
    }

    [Fact]
    public void FromPointFindsContainingMonitor()
    {
        Assert.Equal(Left, MonitorLayout.FromPoint([Left, Right], 100, 100));
        Assert.Equal(Right, MonitorLayout.FromPoint([Left, Right], 2000, 100));
    }

    [Fact]
    public void FromPointChoosesNearestMonitorWhenPointIsInAGap()
    {
        var gapMonitor = new MonitorInfo("gap", "Gap", 1920, 1080, 800, 600, false);
        var result = MonitorLayout.FromPoint([Left, gapMonitor], 1915, 1090);
        Assert.Equal(gapMonitor, result);
    }

    [Fact]
    public void FromPointReturnsNullForEmptyList()
    {
        Assert.Null(MonitorLayout.FromPoint([], 10, 10));
    }

    [Fact]
    public void ClampCenterKeepsCrosshairInsideMonitorEdges()
    {
        Assert.Equal((1, 1), MonitorLayout.ClampCenter(Left, -5000, -5000));
        Assert.Equal((1918, 1078), MonitorLayout.ClampCenter(Left, 5000, 5000));
        Assert.Equal((960, 540), MonitorLayout.ClampCenter(Left, 0, 0));
    }

    [Fact]
    public void MonitorInfoDerivedPropertiesAreCorrect()
    {
        Assert.Equal(960, Left.CenterX);
        Assert.Equal(540, Left.CenterY);
        Assert.Equal(1.5, Right.Scale, 6);
        Assert.Equal("Left Display", Left.FriendlyName);
        Assert.Equal("left", (Left with { DisplayName = "" }).FriendlyName);
        Assert.Equal("1920 x 1080", Left.ResolutionText);
    }
}
