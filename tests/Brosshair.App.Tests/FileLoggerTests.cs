using Brosshair.Core.Services;
using Brosshair.Infrastructure;
using Brosshair.Infrastructure.Logging;

namespace Brosshair.App.Tests;

public class FileLoggerTests
{
    [Fact]
    public void LoggerWritesLevelsAndMessagesToItsLogFile()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);
        var logger = new FileLogger(paths);

        logger.Debug("debug message");
        logger.Info("info message");
        logger.Warn("warning message");
        logger.Error("error message", new InvalidOperationException("boom"));

        var text = File.ReadAllText(logger.LogFilePath);
        Assert.Contains("DEBUG", text);
        Assert.Contains("debug message", text);
        Assert.Contains("INFO ", text);
        Assert.Contains("info message", text);
        Assert.Contains("WARNING", text);
        Assert.Contains("warning message", text);
        Assert.Contains("ERROR", text);
        Assert.Contains("error message", text);
        Assert.Contains("InvalidOperationException", text);
    }

    [Fact]
    public void LogFilePathIsInsideLogsDirectory()
    {
        using var temp = new TempDirectory();
        var paths = new AppPaths(temp.Path);
        var logger = new FileLogger(paths);

        Assert.StartsWith(paths.LogsDirectory, logger.LogFilePath, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(".log", logger.LogFilePath);
    }

    [Fact]
    public void LoggerNeverThrowsForNullExceptionOrEmptyMessage()
    {
        using var temp = new TempDirectory();
        var logger = new FileLogger(new AppPaths(temp.Path));

        logger.Write(LogLevel.Info, string.Empty, null);

        Assert.True(File.Exists(logger.LogFilePath));
    }
}
