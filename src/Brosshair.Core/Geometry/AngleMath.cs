namespace Brosshair.Core.Geometry;

public static class AngleMath
{
    /// <summary>Normalizes an angle to [0, 360).</summary>
    public static double Normalize(double degrees)
    {
        if (!double.IsFinite(degrees)) return 0;
        var value = degrees % 360;
        return value < 0 ? value + 360 : value;
    }

    /// <summary>Rotates a point around the origin. Positive angles rotate clockwise in screen coordinates.</summary>
    public static (double X, double Y) Rotate(double x, double y, double degrees)
    {
        var radians = degrees * Math.PI / 180.0;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        return (x * cos - y * sin, x * sin + y * cos);
    }
}
