using Brosshair.Core.Services;
using Microsoft.Win32;

namespace Brosshair.Infrastructure.Services;

public interface IStartupService
{
    bool IsEnabled(string executablePath);
    void SetEnabled(bool enabled, string executablePath);
}

/// <summary>Manages the per-user Run registry value used for "Start with Windows".</summary>
public sealed class StartupService : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Brosshair";
    private readonly IAppLogger _logger;

    public StartupService(IAppLogger logger) => _logger = logger;

    public bool IsEnabled(string executablePath)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var value = key?.GetValue(ValueName) as string;
            if (string.IsNullOrWhiteSpace(value)) return false;
            var normalized = value.Trim().Trim('"');
            var argsIndex = normalized.IndexOf(" --", StringComparison.Ordinal);
            if (argsIndex > 0) normalized = normalized[..argsIndex];
            return string.Equals(Path.GetFullPath(normalized), Path.GetFullPath(executablePath), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.Warn("Could not read the startup registry value.", ex);
            return false;
        }
    }

    public void SetEnabled(bool enabled, string executablePath)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (key is null) throw new InvalidOperationException("Windows başlangıç kayıt defteri anahtarı kullanılamıyor.");

            if (enabled)
                key.SetValue(ValueName, $"\"{executablePath}\" --minimized", RegistryValueKind.String);
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);

            _logger.Info(enabled ? "Start with Windows enabled." : "Start with Windows disabled.");
        }
        catch (Exception ex)
        {
            _logger.Error("Could not update the startup registry value.", ex);
            throw new InvalidOperationException("Windows başlangıcı güncellenemedi. İzinlerini kontrol edip yeniden dene.", ex);
        }
    }
}
