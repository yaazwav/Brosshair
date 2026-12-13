namespace Brosshair.Core.Models;

/// <summary>Immutable description of a display. All coordinates are physical pixels.</summary>
public sealed record MonitorInfo(
    string DeviceId,
    string DisplayName,
    int X,
    int Y,
    int Width,
    int Height,
    bool IsPrimary,
    uint Dpi = 96)
{
    public int CenterX => X + Width / 2;
    public int CenterY => Y + Height / 2;
    public double Scale => Dpi / 96.0;
    public string FriendlyName => string.IsNullOrWhiteSpace(DisplayName) ? DeviceId : DisplayName;
    public string ResolutionText => $"{Width} x {Height}";
}

public static class MonitorLayout
{
    /// <summary>Selects a monitor by device id, falling back to primary, then the first monitor.</summary>
    public static MonitorInfo? Select(IEnumerable<MonitorInfo> monitors, string? deviceId)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        var list = monitors.ToList();
        if (list.Count == 0) return null;
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            var match = list.FirstOrDefault(m => string.Equals(m.DeviceId, deviceId, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }
        return list.FirstOrDefault(m => m.IsPrimary) ?? list[0];
    }

    /// <summary>
    /// Computes the top-left window position (physical pixels) that centers a window on the
    /// monitor center, applying a user offset.
    /// </summary>
    public static (int X, int Y) GetCenteredPosition(MonitorInfo monitor, int windowWidth, int windowHeight, double offsetX = 0, double offsetY = 0)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        var x = (int)Math.Round(monitor.CenterX - windowWidth / 2.0 + offsetX);
        var y = (int)Math.Round(monitor.CenterY - windowHeight / 2.0 + offsetY);
        return (x, y);
    }

    /// <summary>Finds the monitor that contains a physical point; nearest monitor on gaps.</summary>
    public static MonitorInfo? FromPoint(IEnumerable<MonitorInfo> monitors, int x, int y)
    {
        var list = monitors.ToList();
        if (list.Count == 0) return null;

        var containing = list.FirstOrDefault(m =>
            x >= m.X && x < m.X + m.Width && y >= m.Y && y < m.Y + m.Height);
        if (containing is not null) return containing;

        return list.OrderBy(m =>
        {
            var dx = Math.Max(m.X - x, Math.Max(0, x - (m.X + m.Width)));
            var dy = Math.Max(m.Y - y, Math.Max(0, y - (m.Y + m.Height)));
            return (long)dx * dx + (long)dy * dy;
        }).First();
    }

    /// <summary>Ensures the crosshair origin stays within a monitor, allowing the window to clip at edges.</summary>
    public static (int X, int Y) ClampCenter(MonitorInfo monitor, double offsetX, double offsetY)
    {
        var x = Math.Clamp((int)Math.Round(monitor.CenterX + offsetX), monitor.X + 1, monitor.X + monitor.Width - 2);
        var y = Math.Clamp((int)Math.Round(monitor.CenterY + offsetY), monitor.Y + 1, monitor.Y + monitor.Height - 2);
        return (x, y);
    }
}
