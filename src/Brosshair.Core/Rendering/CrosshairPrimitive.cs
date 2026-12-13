namespace Brosshair.Core.Rendering;

public enum CrosshairPrimitiveKind
{
    Rectangle,
    Ellipse
}

/// <summary>
/// A resolution-independent drawing primitive. Coordinates are physical pixels relative to
/// the crosshair center before the renderer translates them to the screen.
/// </summary>
public readonly record struct CrosshairPrimitive(
    CrosshairPrimitiveKind Kind,
    double CenterX,
    double CenterY,
    double Width,
    double Height,
    double RotationDegrees,
    bool IsOutline,
    double StrokeThickness = 0)
{
    /// <summary>True for hollow circle/square frames drawn with a stroke.</summary>
    public bool IsStroke => StrokeThickness > 0;

    public CrosshairPrimitive Expanded(double amount) => this with
    {
        Width = Width + amount * 2,
        Height = Height + amount * 2
    };

    /// <summary>
    /// Creates the outline behind this shape. Filled shapes grow; stroked shapes keep their
    /// size and receive a thicker stroke so the outline wraps both edges.
    /// </summary>
    public CrosshairPrimitive ToOutline(double amount) => IsStroke
        ? this with { IsOutline = true, StrokeThickness = StrokeThickness + amount * 2 }
        : Expanded(amount) with { IsOutline = true };
}

public readonly record struct CrosshairBounds(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;
    public double Height => Bottom - Top;
    public double CenterX => (Left + Right) / 2;
    public double CenterY => (Top + Bottom) / 2;

    public override string ToString() =>
        $"({Left:0.##}, {Top:0.##}) - ({Right:0.##}, {Bottom:0.##})";
}
