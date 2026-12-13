using System.Globalization;
using System.Text;
using Brosshair.Core.Services;

namespace Brosshair.Infrastructure.Logging;

/// <summary>Thread-safe rolling file logger. Never throws into application code.</summary>
public sealed class FileLogger : IAppLogger
{
    private readonly object _gate = new();
    private readonly string _directory;
    private const long MaxBytes = 2 * 1024 * 1024;

    public FileLogger(AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        _directory = paths.LogsDirectory;
        Directory.CreateDirectory(_directory);
        LogFilePath = Path.Combine(_directory, $"brosshair-{DateTime.Now:yyyyMMdd}.log");
    }

    public string LogFilePath { get; }

    public void Write(LogLevel level, string message, Exception? exception = null)
    {
        try
        {
            var line = new StringBuilder()
                .Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
                .Append(' ')
                .Append(level.ToString().ToUpperInvariant().PadRight(5))
                .Append(' ')
                .Append(message);

            if (exception is not null)
                line.AppendLine().Append(exception);

            lock (_gate)
            {
                Directory.CreateDirectory(_directory);
                var path = Path.Combine(_directory, $"brosshair-{DateTime.Now:yyyyMMdd}.log");
                RotateIfNeeded(path);
                File.AppendAllText(path, line.AppendLine().ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must never crash the application.
        }
    }

    private static void RotateIfNeeded(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (info.Exists && info.Length > MaxBytes)
                File.Move(path, path + ".1", true);
        }
        catch
        {
            // Ignore rotation failures.
        }
    }

    public string[] ReadRecent(int maxLines = 400)
    {
        try
        {
            if (!File.Exists(LogFilePath)) return [];
            var lines = File.ReadAllLines(LogFilePath);
            return lines.Length <= maxLines ? lines : lines[^maxLines..];
        }
        catch (Exception ex)
        {
            return [$"Could not read log file: {ex.Message}"];
        }
    }

    public string[] GetLogFiles()
    {
        try
        {
            return Directory.Exists(_directory)
                ? Directory.GetFiles(_directory, "*.log*").OrderByDescending(File.GetLastWriteTimeUtc).ToArray()
                : [];
        }
        catch
        {
            return [];
        }
    }
}
