using Brosshair.Core.Geometry;
using Brosshair.Core.Models;
using Brosshair.Core.Rendering;

namespace Brosshair.Core.Tests;

public class AngleMathTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(360, 0)]
    [InlineData(450, 90)]
    [InlineData(-90, 270)]
    [InlineData(-450, 270)]
    [InlineData(725, 5)]
    public void Normalize_ReturnsValueInZeroTo360(double input, double expected)
    {
        Assert.Equal(expected, AngleMath.Normalize(input), 9);
    }

    [Fact]
    public void Normalize_NonFiniteInputBecomesZero()
    {
        Assert.Equal(0, AngleMath.Normalize(double.NaN));
        Assert.Equal(0, AngleMath.Normalize(double.PositiveInfinity));
        Assert.Equal(0, AngleMath.Normalize(double.NegativeInfinity));
    }

    [Fact]
    public void Rotate_90DegreesTurnsRightIntoTowardsBottom()
    {
        var (x, y) = AngleMath.Rotate(10, 0, 90);
        Assert.Equal(0, x, 9);
        Assert.Equal(10, y, 9);
    }

    [Fact]
    public void Rotate_360DegreesIsIdentity()
    {
        var (x, y) = AngleMath.Rotate(3.5, -7.25, 360);
        Assert.Equal(3.5, x, 9);
        Assert.Equal(-7.25, y, 9);
    }
}

public class CrosshairGeometryBuilderTests
{
    [Fact]
    public void DefaultStyleBuildsFourArmRectangles()
    {
        var primitives = CrosshairGeometryBuilder.Build(CrosshairStyle.CreateDefault());

        Assert.Equal(4, primitives.Count);
        Assert.All(primitives, p => Assert.Equal(CrosshairPrimitiveKind.Rectangle, p.Kind));
        Assert.All(primitives, p => Assert.False(p.IsOutline));

        var right = Assert.Single(primitives, p => p.CenterX > 0 && p.CenterY == 0);
        Assert.Equal(11, right.CenterX, 6);
        Assert.Equal(10, right.Width, 6);
        Assert.Equal(2, right.Height, 6);

        var left = Assert.Single(primitives, p => p.CenterX < 0 && p.CenterY == 0);
        Assert.Equal(-11, left.CenterX, 6);

        var top = Assert.Single(primitives, p => p.CenterX == 0 && p.CenterY < 0);
        Assert.Equal(2, top.Width, 6);
        Assert.Equal(10, top.Height, 6);

        var bottom = Assert.Single(primitives, p => p.CenterX == 0 && p.CenterY > 0);
        Assert.Equal(11, bottom.CenterY, 6);
    }

    [Fact]
    public void HiddenArmsAreNotRendered()
    {
        var style = new CrosshairStyle
        {
            ShowLeft = false,
            ShowRight = true,
            ShowTop = false,
            ShowBottom = false
        };

        var primitive = Assert.Single(CrosshairGeometryBuilder.Build(style));
        Assert.True(primitive.CenterX > 0);
        Assert.Equal(0, primitive.CenterY, 6);
    }

    [Fact]
    public void NoVisibleGeometryReturnsEmptyList()
    {
        var style = new CrosshairStyle
        {
            ShowLeft = false,
            ShowRight = false,
            ShowTop = false,
            ShowBottom = false,
            ShowCenterDot = false,
            ShowCircle = false,
            ShowSquare = false
        };

        Assert.Empty(CrosshairGeometryBuilder.Build(style));
    }

    [Fact]
    public void CenterDotCircleAndSquareAreBuiltWithExpectedKinds()
    {
        var style = new CrosshairStyle
        {
            ShowLeft = false,
            ShowRight = false,
            ShowTop = false,
            ShowBottom = false,
            ShowCenterDot = true,
            DotSize = 4,
            ShowCircle = true,
            CircleDiameter = 30,
            CircleThickness = 2,
            ShowSquare = true,
            SquareSize = 32,
            SquareThickness = 2
        };

        var primitives = CrosshairGeometryBuilder.Build(style);
        Assert.Equal(3, primitives.Count);

        var dot = Assert.Single(primitives, p => p.Kind == CrosshairPrimitiveKind.Ellipse && !p.IsStroke);
        Assert.Equal(4, dot.Width, 6);
        Assert.Equal(4, dot.Height, 6);

        var circle = Assert.Single(primitives, p => p.Kind == CrosshairPrimitiveKind.Ellipse && p.IsStroke);
        Assert.Equal(30, circle.Width, 6);
        Assert.Equal(2, circle.StrokeThickness, 6);

        var square = Assert.Single(primitives, p => p.Kind == CrosshairPrimitiveKind.Rectangle);
        Assert.Equal(32, square.Width, 6);
        Assert.True(square.IsStroke);
    }

    [Fact]
    public void OutlinePrimitivesComeFirstAndWrapFilledArms()
    {
        var style = CrosshairStyle.CreateDefault();
        style.ShowOutline = true;
        style.OutlineThickness = 1.5;

        var primitives = CrosshairGeometryBuilder.Build(style);
        Assert.Equal(8, primitives.Count);
        Assert.All(primitives.Take(4), p => Assert.True(p.IsOutline));
        Assert.All(primitives.Skip(4), p => Assert.False(p.IsOutline));

        var outline = primitives[0];
        Assert.Equal(13, outline.Width, 6);
        Assert.Equal(5, outline.Height, 6);
        Assert.Equal(0, outline.StrokeThickness, 6);
    }

    [Fact]
    public void OutlineOfStrokedCircleKeepsDiameterAndIncreasesStroke()
    {
        var style = new CrosshairStyle
        {
            ShowLeft = false,
            ShowRight = false,
            ShowTop = false,
            ShowBottom = false,
            ShowCircle = true,
            CircleDiameter = 28,
            CircleThickness = 1.5,
            ShowOutline = true,
            OutlineThickness = 1
        };

        var primitives = CrosshairGeometryBuilder.Build(style);
        Assert.Equal(2, primitives.Count);
        Assert.True(primitives[0].IsOutline);
        Assert.Equal(28, primitives[0].Width, 6);
        Assert.Equal(3.5, primitives[0].StrokeThickness, 6);
    }

    [Fact]
    public void RotationMovesArmCentersAndKeepsArmRotation()
    {
        var style = new CrosshairStyle
        {
            ShowLeft = false,
            ShowRight = true,
            ShowTop = false,
            ShowBottom = false,
            Rotation = 90
        };

        var primitive = Assert.Single(CrosshairGeometryBuilder.Build(style));
        Assert.Equal(0, primitive.CenterX, 6);
        Assert.Equal(11, primitive.CenterY, 6);
        Assert.Equal(90, primitive.RotationDegrees, 6);
    }

    [Fact]
    public void OffsetIsAppliedToEveryPrimitive()
    {
        var style = CrosshairStyle.CreateDefault();
        style.OffsetX = 5;
        style.OffsetY = -7;

        var primitives = CrosshairGeometryBuilder.Build(style);
        Assert.Contains(primitives, p => Math.Abs(p.CenterX - 16) < 0.001 && Math.Abs(p.CenterY + 7) < 0.001);
        Assert.Contains(primitives, p => Math.Abs(p.CenterX + 6) < 0.001 && Math.Abs(p.CenterY + 7) < 0.001);
        Assert.Contains(primitives, p => Math.Abs(p.CenterX - 5) < 0.001 && Math.Abs(p.CenterY + 18) < 0.001);
        Assert.Contains(primitives, p => Math.Abs(p.CenterX - 5) < 0.001 && Math.Abs(p.CenterY - 4) < 0.001);
    }

    [Fact]
    public void BoundsOfDefaultStyleAreSymmetric()
    {
        var bounds = CrosshairGeometryBuilder.GetBounds(CrosshairGeometryBuilder.Build(CrosshairStyle.CreateDefault()));

        Assert.Equal(-16, bounds.Left, 6);
        Assert.Equal(-16, bounds.Top, 6);
        Assert.Equal(16, bounds.Right, 6);
        Assert.Equal(16, bounds.Bottom, 6);
        Assert.Equal(32, bounds.Width, 6);
        Assert.Equal(32, bounds.Height, 6);
        Assert.Equal(0, bounds.CenterX, 6);
        Assert.Equal(0, bounds.CenterY, 6);
    }

    [Fact]
    public void BoundsOfEmptyListAreZero()
    {
        var bounds = CrosshairGeometryBuilder.GetBounds([]);
        Assert.Equal(0, bounds.Width);
        Assert.Equal(0, bounds.Height);
    }

    [Fact]
    public void ClampInPlaceKeepsEveryValueInItsDocumentedRange()
    {
        var style = new CrosshairStyle
        {
            Length = -5,
            Thickness = 100,
            Gap = -1,
            Rotation = -90,
            Opacity = 0,
            DotSize = 0,
            CircleDiameter = 9999,
            CircleThickness = 100,
            SquareSize = -1,
            SquareThickness = 100,
            OutlineThickness = 100,
            OffsetX = -9999,
            OffsetY = 9999
        };

        style.ClampInPlace();

        Assert.Equal(CrosshairStyle.MinLength, style.Length);
        Assert.Equal(CrosshairStyle.MaxThickness, style.Thickness);
        Assert.Equal(CrosshairStyle.MinGap, style.Gap);
        Assert.Equal(270, style.Rotation);
        Assert.Equal(CrosshairStyle.MinOpacity, style.Opacity);
        Assert.Equal(1, style.DotSize);
        Assert.Equal(400, style.CircleDiameter);
        Assert.Equal(CrosshairStyle.MaxThickness, style.CircleThickness);
        Assert.Equal(1, style.SquareSize);
        Assert.Equal(20, style.SquareThickness);
        Assert.Equal(20, style.OutlineThickness);
        Assert.Equal(-2000, style.OffsetX);
        Assert.Equal(2000, style.OffsetY);
    }
}
