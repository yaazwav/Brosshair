using Brosshair.Core.Geometry;
using Brosshair.Core.Models;

namespace Brosshair.Core.Rendering;

/// <summary>
/// The single source of truth for crosshair geometry. Both the editor preview and the live
/// overlay use this builder, guaranteeing pixel-identical results.
/// </summary>
public static class CrosshairGeometryBuilder
{
    public static IReadOnlyList<CrosshairPrimitive> Build(CrosshairStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        var fills = new List<CrosshairPrimitive>(10);
        var angle = AngleMath.Normalize(style.Rotation);

        if (style.ShowRight)
            AddArm(fills, style.Gap + style.Length / 2, 0, style.Length, style.Thickness, angle);
        if (style.ShowLeft)
            AddArm(fills, -(style.Gap + style.Length / 2), 0, style.Length, style.Thickness, angle);
        if (style.ShowTop)
            AddArm(fills, 0, -(style.Gap + style.Length / 2), style.Thickness, style.Length, angle);
        if (style.ShowBottom)
            AddArm(fills, 0, style.Gap + style.Length / 2, style.Thickness, style.Length, angle);

        if (style.ShowCenterDot)
            AddShape(fills, CrosshairPrimitiveKind.Ellipse, style.DotSize, style.DotSize, 0, 0);

        if (style.ShowCircle)
            AddShape(fills, CrosshairPrimitiveKind.Ellipse, style.CircleDiameter, style.CircleDiameter, 0, style.CircleThickness);

        if (style.ShowSquare)
            AddShape(fills, CrosshairPrimitiveKind.Rectangle, style.SquareSize, style.SquareSize, angle, style.SquareThickness);

        if (fills.Count == 0) return [];

        var offsetX = style.OffsetX;
        var offsetY = style.OffsetY;
        if (offsetX != 0 || offsetY != 0)
        {
            for (var i = 0; i < fills.Count; i++)
                fills[i] = fills[i] with { CenterX = fills[i].CenterX + offsetX, CenterY = fills[i].CenterY + offsetY };
        }

        if (!style.ShowOutline || style.OutlineThickness <= 0)
            return fills;

        var result = new List<CrosshairPrimitive>(fills.Count * 2);
        foreach (var fill in fills)
            result.Add(fill.ToOutline(style.OutlineThickness));
        result.AddRange(fills);
        return result;
    }

    private static void AddArm(List<CrosshairPrimitive> target, double centerX, double centerY, double width, double height, double angle)
    {
        var (x, y) = AngleMath.Rotate(centerX, centerY, angle);
        target.Add(new CrosshairPrimitive(CrosshairPrimitiveKind.Rectangle, x, y, width, height, angle, false));
    }

    private static void AddShape(List<CrosshairPrimitive> target, CrosshairPrimitiveKind kind, double width, double height, double rotation, double strokeThickness)
    {
        target.Add(new CrosshairPrimitive(kind, 0, 0, width, height, kind == CrosshairPrimitiveKind.Ellipse ? 0 : rotation, false, strokeThickness));
    }

    /// <summary>Computes the axis-aligned bounds of a primitive list. Used for preview scaling and tests.</summary>
    public static CrosshairBounds GetBounds(IEnumerable<CrosshairPrimitive> primitives)
    {
        ArgumentNullException.ThrowIfNull(primitives);
        double left = double.PositiveInfinity, top = double.PositiveInfinity;
        double right = double.NegativeInfinity, bottom = double.NegativeInfinity;
        var any = false;

        foreach (var p in primitives)
        {
            any = true;
            if (p.Kind == CrosshairPrimitiveKind.Ellipse)
            {
                var grow = p.StrokeThickness / 2;
                left = Math.Min(left, p.CenterX - p.Width / 2 - grow);
                right = Math.Max(right, p.CenterX + p.Width / 2 + grow);
                top = Math.Min(top, p.CenterY - p.Height / 2 - grow);
                bottom = Math.Max(bottom, p.CenterY + p.Height / 2 + grow);
                continue;
            }

            var hw = p.Width / 2 + p.StrokeThickness / 2;
            var hh = p.Height / 2 + p.StrokeThickness / 2;
            foreach (var (cx, cy) in new[] { (-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh) })
            {
                var (rx, ry) = AngleMath.Rotate(cx, cy, p.RotationDegrees);
                left = Math.Min(left, p.CenterX + rx);
                right = Math.Max(right, p.CenterX + rx);
                top = Math.Min(top, p.CenterY + ry);
                bottom = Math.Max(bottom, p.CenterY + ry);
            }
        }

        return any ? new CrosshairBounds(left, top, right, bottom) : new CrosshairBounds(0, 0, 0, 0);
    }
}
