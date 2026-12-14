using System;
using System.IO;

namespace Brosshair.Installer;

/// <summary>Creates and removes shell shortcuts through the built-in WScript.Shell COM object.</summary>
public static class ShortcutHelper
{
    public static void CreateOrDelete(bool create, string shortcutPath, string targetPath, string workingDirectory)
    {
        if (create) Create(shortcutPath, targetPath, workingDirectory);
        else DeleteIfOwned(shortcutPath, targetPath);
    }

    public static void Create(string shortcutPath, string targetPath, string workingDirectory)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) return;

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDirectory;
            shortcut.IconLocation = targetPath + ",0";
            shortcut.Description = ProductInfo.Name;
            shortcut.Save();
        }
        catch
        {
            // Shortcuts are a convenience; never fail the install because of them.
        }
    }

    /// <summary>
    /// Deletes the shortcut only when it points at this installation's executable. Shortcuts that
    /// belong to another application or installation are left untouched.
    /// </summary>
    public static void DeleteIfOwned(string shortcutPath, string expectedTarget)
    {
        try
        {
            if (!File.Exists(shortcutPath)) return;

            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) return;

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            string? target = shortcut.TargetPath;

            if (!InstallPathPolicy.IsSamePath(target, expectedTarget)) return;

            File.Delete(shortcutPath);
        }
        catch
        {
            // Best effort.
        }
    }
}
