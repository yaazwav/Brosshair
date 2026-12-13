namespace Brosshair.Core.Models;

/// <summary>
/// Describes every visual property of a crosshair. Immutable presets store a clone of this
/// object while the editor manipulates a working copy.
/// </summary>
public sealed class CrosshairStyle
{
    public const double MinLength = 1;
    public const double MaxLength = 200;
    public const double MinThickness = 0.5;
    public const double MaxThickness = 50;
    public const double MinGap = 0;
    public const double MaxGap = 200;
    public const double MinOpacity = 0.05;
    public const double MaxOpacity = 1;

    public bool ShowLeft { get; set; } = true;
    public bool ShowRight { get; set; } = true;
    public bool ShowTop { get; set; } = true;
    public bool ShowBottom { get; set; } = true;

    public double Length { get; set; } = 10;
    public double Thickness { get; set; } = 2;
    public double Gap { get; set; } = 6;
    public double Rotation { get; set; }
    public double Opacity { get; set; } = 1;

    public bool ShowCenterDot { get; set; }
    public double DotSize { get; set; } = 3;

    public bool ShowCircle { get; set; }
    public double CircleDiameter { get; set; } = 28;
    public double CircleThickness { get; set; } = 1.5;

    public bool ShowSquare { get; set; }
    public double SquareSize { get; set; } = 28;
    public double SquareThickness { get; set; } = 1.5;

    public bool ShowOutline { get; set; }
    public double OutlineThickness { get; set; } = 1;
    public RgbColor OutlineColor { get; set; } = RgbColor.Black;

    public RgbColor Color { get; set; } = new(255, 255, 255);

    public double OffsetX { get; set; }
    public double OffsetY { get; set; }

    public static CrosshairStyle CreateDefault() => new();

    public CrosshairStyle Clone() => (CrosshairStyle)MemberwiseClone();

    public void CopyFrom(CrosshairStyle other)
    {
        ArgumentNullException.ThrowIfNull(other);
        ShowLeft = other.ShowLeft;
        ShowRight = other.ShowRight;
        ShowTop = other.ShowTop;
        ShowBottom = other.ShowBottom;
        Length = other.Length;
        Thickness = other.Thickness;
        Gap = other.Gap;
        Rotation = other.Rotation;
        Opacity = other.Opacity;
        ShowCenterDot = other.ShowCenterDot;
        DotSize = other.DotSize;
        ShowCircle = other.ShowCircle;
        CircleDiameter = other.CircleDiameter;
        CircleThickness = other.CircleThickness;
        ShowSquare = other.ShowSquare;
        SquareSize = other.SquareSize;
        SquareThickness = other.SquareThickness;
        ShowOutline = other.ShowOutline;
        OutlineThickness = other.OutlineThickness;
        OutlineColor = other.OutlineColor;
        Color = other.Color;
        OffsetX = other.OffsetX;
        OffsetY = other.OffsetY;
    }

    /// <summary>Clamps numeric values to safe ranges without discarding user input silently.</summary>
    public void ClampInPlace()
    {
        Length = Math.Clamp(Length, MinLength, MaxLength);
        Thickness = Math.Clamp(Thickness, MinThickness, MaxThickness);
        Gap = Math.Clamp(Gap, MinGap, MaxGap);
        Rotation = Geometry.AngleMath.Normalize(Rotation);
        Opacity = Math.Clamp(Opacity, MinOpacity, MaxOpacity);
        DotSize = Math.Clamp(DotSize, 1, 100);
        CircleDiameter = Math.Clamp(CircleDiameter, 1, 400);
        CircleThickness = Math.Clamp(CircleThickness, MinThickness, MaxThickness);
        SquareSize = Math.Clamp(SquareSize, 1, 400);
        SquareThickness = Math.Clamp(SquareThickness, 0, 20);
        OutlineThickness = Math.Clamp(OutlineThickness, 0, 20);
        OffsetX = Math.Clamp(OffsetX, -2000, 2000);
        OffsetY = Math.Clamp(OffsetY, -2000, 2000);
    }

    /// <summary>True when at least one visible primitive would be rendered.</summary>
    public bool HasVisibleGeometry =>
        ShowLeft || ShowRight || ShowTop || ShowBottom || ShowCenterDot || ShowCircle || ShowSquare;

    /// <summary>A stable textual fingerprint used to detect duplicate presets.</summary>
    public string Signature() =>
        string.Join('|',
            ShowLeft, ShowRight, ShowTop, ShowBottom,
            Length.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            Thickness.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            Gap.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            Rotation.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            Opacity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            ShowCenterDot, DotSize.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            ShowCircle, CircleDiameter.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            CircleThickness.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            ShowSquare, SquareSize.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            SquareThickness.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            ShowOutline, OutlineThickness.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            OutlineColor.ToHex(), Color.ToHex(),
            OffsetX.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            OffsetY.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
}
