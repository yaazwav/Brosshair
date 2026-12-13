using Brosshair.Infrastructure;

namespace Brosshair.App.Tests;

public class AppPathsTests
{
    [Fact]
    public void PathsAreBuiltUnderTheGivenRoot()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);

        Assert.Equal(Path.GetFullPath(temp.Path), paths.RootDirectory);
        Assert.Equal(Path.Combine(paths.RootDirectory, "settings.json"), paths.SettingsFile);
        Assert.Equal(Path.Combine(paths.RootDirectory, "presets.json"), paths.PresetsFile);
        Assert.Equal(Path.Combine(paths.RootDirectory, "logs"), paths.LogsDirectory);
        Assert.Equal(Path.Combine(paths.RootDirectory, "backups"), paths.BackupDirectory);
    }

    [Fact]
    public void EnsureDirectoriesCreatesRootLogsAndBackups()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Combine("app-data"));

        var info = paths.EnsureDirectories();

        Assert.True(Directory.Exists(paths.RootDirectory));
        Assert.True(Directory.Exists(paths.LogsDirectory));
        Assert.True(Directory.Exists(paths.BackupDirectory));
        Assert.Equal(paths.RootDirectory, info.FullName);
    }

    [Fact]
    public void TimestampedBackupPathIsUnderBackupDirectoryAndKeepsExtension()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);

        var backup = paths.CreateTimestampedBackupPath(paths.SettingsFile);

        Assert.StartsWith(paths.BackupDirectory, backup, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(".json", backup);
        Assert.Contains("settings-", Path.GetFileName(backup));
        Assert.True(Directory.Exists(paths.BackupDirectory));
    }

    [Fact]
    public void CreateDefaultUsesBrosshairSupportFolder()
    {
        var paths = AppPaths.CreateDefault();
        Assert.Equal("Brosshair", Path.GetFileName(paths.RootDirectory));
    }

    [Fact]
    public void BlankRootIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new AppPaths("   "));
    }
}
