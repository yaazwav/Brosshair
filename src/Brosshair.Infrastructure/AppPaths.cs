using Brosshair.Core.Services;

namespace Brosshair.Infrastructure;

/// <summary>Centralized application data locations. Everything lives under %APPDATA%\Brosshair.</summary>
public sealed class AppPaths
{
    public AppPaths(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        RootDirectory = Path.GetFullPath(rootDirectory);
    }

    public string RootDirectory { get; }
    public string SettingsFile => Path.Combine(RootDirectory, "settings.json");
    public string PresetsFile => Path.Combine(RootDirectory, "presets.json");
    public string LogsDirectory => Path.Combine(RootDirectory, "logs");
    public string BackupDirectory => Path.Combine(RootDirectory, "backups");

    public static AppPaths CreateDefault()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return new AppPaths(Path.Combine(appData, AppInfo.SupportFolderName));
    }

    public DirectoryInfo EnsureDirectories()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(BackupDirectory);
        return new DirectoryInfo(RootDirectory);
    }

    public string CreateTimestampedBackupPath(string sourceFile)
    {
        EnsureDirectories();
        var name = Path.GetFileNameWithoutExtension(sourceFile);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        return Path.Combine(BackupDirectory, $"{name}-{stamp}{Path.GetExtension(sourceFile)}");
    }
}
