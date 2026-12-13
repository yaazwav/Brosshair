using System.Runtime.InteropServices;
using Brosshair.Core.Models;
using Brosshair.Core.Services;

namespace Brosshair.Overlay;

/// <summary>Enumerates real Windows monitors with bounds, friendly names and per-monitor DPI.</summary>
public sealed class MonitorService
{
    private readonly IAppLogger? _logger;

    public MonitorService(IAppLogger? logger = null) => _logger = logger;

    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var monitors = new List<MonitorInfo>();
        try
        {
            NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMonitor, _, _, _) =>
            {
                var info = new NativeMethods.MONITORINFOEX
                {
                    cbSize = Marshal.SizeOf<NativeMethods.MONITORINFOEX>()
                };
                if (!NativeMethods.GetMonitorInfo(hMonitor, ref info)) return true;

                var device = info.szDevice.TrimEnd('\0');
                var dpi = 96u;
                try
                {
                    if (NativeMethods.GetDpiForMonitor(hMonitor, 0, out var dpiX, out _) == 0 && dpiX > 0)
                        dpi = dpiX;
                }
                catch (DllNotFoundException)
                {
                    // Windows 8.1+ only; fall back to 96 DPI.
                }
                catch (EntryPointNotFoundException)
                {
                    // Same fallback for unusual environments.
                }

                monitors.Add(new MonitorInfo(
                    device,
                    GetFriendlyName(device),
                    info.rcMonitor.Left,
                    info.rcMonitor.Top,
                    info.rcMonitor.Right - info.rcMonitor.Left,
                    info.rcMonitor.Bottom - info.rcMonitor.Top,
                    (info.dwFlags & 1) != 0,
                    dpi));
                return true;
            }, IntPtr.Zero);
        }
        catch (Exception ex)
        {
            _logger?.Write(LogLevel.Error, "Monitor enumeration failed.", ex);
        }

        if (monitors.Count == 0)
        {
            var width = NativeMethods.GetSystemMetrics(0);
            var height = NativeMethods.GetSystemMetrics(1);
            monitors.Add(new MonitorInfo("primary", "Birincil ekran", 0, 0, width, height, true, 96));
        }

        return monitors;
    }

    private static string GetFriendlyName(string deviceName)
    {
        try
        {
            var device = new NativeMethods.DISPLAY_DEVICE { cb = Marshal.SizeOf<NativeMethods.DISPLAY_DEVICE>() };
            if (NativeMethods.EnumDisplayDevices(deviceName, 0, ref device, 1))
                return string.IsNullOrWhiteSpace(device.DeviceString) ? deviceName : device.DeviceString.TrimEnd('\0');
        }
        catch
        {
            // Friendly names are optional.
        }
        return deviceName;
    }
}
