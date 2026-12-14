using System;
using System.IO;

namespace Brosshair.Installer;

public enum InstallerMode
{
    Install,
    Uninstall
}

/// <summary>Static product facts shared by the setup and uninstall executables.</summary>
public static class ProductInfo
{
    public const string Name = "Brosshair";
    public const string Version = "1.1.0";
    public const string Publisher = "Brosshair";
    public const string AppExeName = "Brosshair.exe";
    public const string UninstallerName = "Brosshair-Uninstall.exe";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Brosshair";
    public const string DiscordApplicationId = "1581622737804206102";

    public static string DefaultInstallDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Brosshair");

    public static string UserDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Brosshair");

    public static string DesktopShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Brosshair.lnk");

    public static string StartMenuShortcutPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Brosshair.lnk");
}

public sealed class InstallOptions
{
    public string InstallDirectory { get; set; } = ProductInfo.DefaultInstallDirectory;
    public bool DesktopShortcut { get; set; } = true;
    public bool StartMenuShortcut { get; set; } = true;
    public bool LaunchAfterInstall { get; set; } = true;
    public bool RemoveUserData { get; set; }
    public bool Silent { get; set; }
    public bool InstallDirectorySpecified { get; set; }
    /// <summary>Set by the engine when the running uninstaller is scheduled for deletion at reboot.</summary>
    public bool PendingReboot { get; set; }
    /// <summary>Set by the engine when the running uninstaller could not be scheduled and remains on disk.</summary>
    public bool LeftoverFiles { get; set; }
    /// <summary>The running uninstaller that could not be deleted, when known.</summary>
    public string? LeftoverPath { get; set; }
}

public sealed class InstallProgress
{
    public InstallProgress(double percent, string status)
    {
        Percent = percent;
        Status = status;
    }

    public double Percent { get; }
    public string Status { get; }
}

public sealed class InstalledVersion
{
    public InstalledVersion(string version, string location)
    {
        Version = version;
        Location = location;
    }

    public string Version { get; }
    public string Location { get; }
    public bool IsUpdate => true;
}
