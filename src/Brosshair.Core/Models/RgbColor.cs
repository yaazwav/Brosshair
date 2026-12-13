namespace Brosshair.Core.Models;

/// <summary>Represents an opaque RGB color used by crosshair styles.</summary>
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static RgbColor White => new(255, 255, 255);
    public static RgbColor Black => new(0, 0, 0);

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    public override string ToString() => ToHex();

    /// <summary>
    /// Parses <c>#RRGGBB</c>, <c>#RGB</c>, <c>RRGGBB</c>, or <c>rgb(r, g, b)</c>.
    /// Returns false for null, empty, out-of-range or malformed input.
    /// </summary>
    public static bool TryParse(string? text, out RgbColor color)
    {
        color = White;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var value = text.Trim();

        if (value.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
        {
            var open = value.IndexOf('(');
            var close = value.LastIndexOf(')');
            if (open < 0 || close < open) return false;
            var inner = value[(open + 1)..close];
            var parts = inner.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3) return false;
            if (!byte.TryParse(parts[0], out var r) || !byte.TryParse(parts[1], out var g) || !byte.TryParse(parts[2], out var b))
                return false;
            color = new RgbColor(r, g, b);
            return true;
        }

        if (value.StartsWith('#')) value = value[1..];
        if (value.Length == 3)
        {
            if (!TryHex(value[0], out var r) || !TryHex(value[1], out var g) || !TryHex(value[2], out var b))
                return false;
            color = new RgbColor((byte)(r * 17), (byte)(g * 17), (byte)(b * 17));
            return true;
        }

        if (value.Length != 6) return false;
        if (!byte.TryParse(value[..2], System.Globalization.NumberStyles.HexNumber, null, out var rr) ||
            !byte.TryParse(value[2..4], System.Globalization.NumberStyles.HexNumber, null, out var gg) ||
            !byte.TryParse(value[4..6], System.Globalization.NumberStyles.HexNumber, null, out var bb))
            return false;

        color = new RgbColor(rr, gg, bb);
        return true;
    }

    public static RgbColor Parse(string text)
        => TryParse(text, out var color) ? color : throw new FormatException($"'{text}' is not a valid color. Use #RRGGBB or rgb(r, g, b).");

    private static bool TryHex(char c, out int value)
    {
        if (c is >= '0' and <= '9') { value = c - '0'; return true; }
        if (c is >= 'a' and <= 'f') { value = c - 'a' + 10; return true; }
        if (c is >= 'A' and <= 'F') { value = c - 'A' + 10; return true; }
        value = 0;
        return false;
    }
}
