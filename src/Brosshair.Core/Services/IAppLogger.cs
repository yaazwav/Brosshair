namespace Brosshair.Core.Services;

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

public interface IAppLogger
{
    void Write(LogLevel level, string message, Exception? exception = null);
    string LogFilePath { get; }
}

public static class AppLoggerExtensions
{
    public static void Info(this IAppLogger logger, string message) => logger.Write(LogLevel.Info, message);
    public static void Warn(this IAppLogger logger, string message, Exception? ex = null) => logger.Write(LogLevel.Warning, message, ex);
    public static void Error(this IAppLogger logger, string message, Exception? ex = null) => logger.Write(LogLevel.Error, message, ex);
    public static void Debug(this IAppLogger logger, string message) => logger.Write(LogLevel.Debug, message);
}

public static class AppInfo
{
    public const string Name = "Brosshair";
    public const string Version = "1.0.0";
    public const string Publisher = "Brosshair";
    public const string SupportFolderName = "Brosshair";
}
