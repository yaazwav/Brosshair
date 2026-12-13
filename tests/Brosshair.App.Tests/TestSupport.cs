using Brosshair.Core.Services;

namespace Brosshair.App.Tests;

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "BrosshairTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Combine(params string[] parts)
    {
        var all = new string[parts.Length + 1];
        all[0] = Path;
        parts.CopyTo(all, 1);
        return System.IO.Path.Combine(all);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch
        {
            // Best-effort cleanup for test runs.
        }
    }
}

internal sealed class TestLogger : IAppLogger
{
    public List<string> Messages { get; } = new();
    public List<Exception?> Exceptions { get; } = new();
    public string LogFilePath => "test.log";

    public void Write(LogLevel level, string message, Exception? exception = null)
    {
        Messages.Add($"{level}: {message}");
        Exceptions.Add(exception);
    }
}
