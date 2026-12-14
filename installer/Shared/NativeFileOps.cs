using System.Runtime.InteropServices;

namespace Brosshair.Installer;

/// <summary>Minimal native helpers used to avoid a shell based self delete.</summary>
public static class NativeFileOps
{
    private const int MoveFileDelayUntilReboot = 0x4;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool MoveFileEx(string existingFileName, string? newFileName, int flags);

    /// <summary>Schedules deletion at the next reboot. Safe for the currently running executable.</summary>
    public static bool ScheduleDeleteOnReboot(string path)
    {
        try
        {
            return MoveFileEx(path, null, MoveFileDelayUntilReboot);
        }
        catch
        {
            return false;
        }
    }
}
