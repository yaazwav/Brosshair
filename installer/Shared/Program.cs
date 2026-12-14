using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Brosshair.Installer;

public static class Program
{
    private static bool _silent;

    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            var options = Parse(args, out var silent, out var uninstallRequested);
            _silent = silent;

#if INSTALLER
            IntegrityExpectations.PayloadZip = IntegrityConstants.PayloadZip;
            IntegrityExpectations.UninstallerExe = IntegrityConstants.UninstallerExe;
            IntegrityExpectations.AppExe = IntegrityConstants.AppExe;
#endif

            var mode = ResolveMode(uninstallRequested);

            if (mode == InstallerMode.Uninstall)
            {
                options.InstallDirectory = ResolveUninstallDirectory(options);
                WriteLog("Uninstall target: " + options.InstallDirectory);
            }

            if (silent) return RunSilent(mode, options);

            var application = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            application.Run(new InstallerWindow(mode, options));
            return 0;
        }
        catch (Exception ex)
        {
            WriteLog("Fatal: " + ex);
            if (!_silent)
            {
                var title = ex is InstallSecurityException || ex is IntegrityException
                    ? "Brosshair güvenlik denetimi"
                    : "Brosshair";
                MessageBox.Show(
                    "Brosshair kurulumu başlatılamadı.\n\n" + ex.Message,
                    title,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            if (ex is IntegrityException) return 3;
            if (ex is InstallSecurityException) return 2;
            return 1;
        }
    }

    private static InstallerMode ResolveMode(bool uninstallRequested)
    {
#if UNINSTALLER
        return InstallerMode.Uninstall;
#else
        return uninstallRequested ? InstallerMode.Uninstall : InstallerMode.Install;
#endif
    }

    private static InstallOptions Parse(string[] args, out bool silent, out bool uninstallRequested)
    {
        silent = false;
        uninstallRequested = false;
        var options = new InstallOptions();

        foreach (var raw in args)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var argument = raw.Trim();
            var separator = argument.IndexOf('=');
            var name = (separator >= 0 ? argument.Substring(0, separator) : argument).ToUpperInvariant();
            var value = separator >= 0 ? argument.Substring(separator + 1).Trim('"') : null;

            switch (name)
            {
                case "/S":
                case "/SILENT":
                    silent = true;
                    options.Silent = true;
                    break;
                case "/UNINSTALL":
                    uninstallRequested = true;
                    break;
                case "/DIR":
                case "/D":
                case "/FROM":
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        options.InstallDirectory = value!;
                        options.InstallDirectorySpecified = true;
                    }
                    break;
                case "/DESKTOP":
                    options.DesktopShortcut = true;
                    break;
                case "/NODESKTOP":
                    options.DesktopShortcut = false;
                    break;
                case "/STARTMENU":
                    options.StartMenuShortcut = true;
                    break;
                case "/NOSTARTMENU":
                    options.StartMenuShortcut = false;
                    break;
                case "/LAUNCH":
                    options.LaunchAfterInstall = true;
                    break;
                case "/NOLAUNCH":
                    options.LaunchAfterInstall = false;
                    break;
                case "/KEEPDATA":
                    options.RemoveUserData = false;
                    break;
                case "/DELETEDATA":
                    options.RemoveUserData = true;
                    break;
            }
        }

        // Silent installs stay quiet unless the caller explicitly asks for the app to launch.
        if (silent && !args.Any(a => string.Equals(a, "/LAUNCH", StringComparison.OrdinalIgnoreCase)))
            options.LaunchAfterInstall = false;

        return options;
    }

    /// <summary>
    /// The uninstall target is only ever the registered installation. /FROM is accepted for
    /// compatibility but must match that registration exactly.
    /// </summary>
    private static string ResolveUninstallDirectory(InstallOptions options)
    {
        var registered = InstallEngine.FindRegisteredInstallDirectory();
        if (string.IsNullOrWhiteSpace(registered))
            throw new InstallSecurityException(
                "Bilgisayarda kayıtlı bir Brosshair kurulumu bulunamadı. Kaldırma işlemi için Windows'taki yüklü uygulamalar kaydı gereklidir.");

        var registeredPath = registered!;
        var target = registeredPath;
        if (options.InstallDirectorySpecified)
        {
            string requested;
            try
            {
                requested = Path.GetFullPath(options.InstallDirectory);
            }
            catch (Exception ex)
            {
                throw new InstallSecurityException("Belirtilen kaldırma klasörü geçerli değil.", ex);
            }

            if (!InstallPathPolicy.IsSamePath(requested, registeredPath))
                throw new InstallSecurityException(
                    "Belirtilen klasör (/FROM) kayıtlı Brosshair kurulumuyla eşleşmiyor. Güvenlik için yalnızca kayıtlı kurulum klasörü kaldırılabilir.");

            target = requested;
        }

        InstallPathPolicy.EnsureSafeUninstallTarget(target);
        return target;
    }

    private static int RunSilent(InstallerMode mode, InstallOptions options)
    {
        WriteLog($"{mode} started: dir={options.InstallDirectory}, desktop={options.DesktopShortcut}, " +
                 $"startMenu={options.StartMenuShortcut}, launch={options.LaunchAfterInstall}, removeData={options.RemoveUserData}");
        try
        {
            if (mode == InstallerMode.Install)
            {
                InstallEngine.InstallAsync(options, null).GetAwaiter().GetResult();
                if (options.LaunchAfterInstall) InstallEngine.LaunchInstalledApp(options.InstallDirectory);
            }
            else
            {
                InstallEngine.UninstallAsync(options, null).GetAwaiter().GetResult();
                if (options.PendingReboot)
                    WriteLog("Uninstall: remaining files were scheduled for deletion at reboot.");
                else if (options.LeftoverFiles)
                    WriteLog("Uninstall: files remain in " + options.InstallDirectory +
                             (string.IsNullOrEmpty(options.LeftoverPath)
                                 ? " (preserved user files)."
                                 : " (running uninstaller: " + options.LeftoverPath + ")."));
                else
                    WriteLog("Uninstall: no leftovers.");
            }

            WriteLog($"{mode} completed.");
            return 0;
        }
        catch (IntegrityException ex)
        {
            WriteLog($"{mode} integrity failure: {ex}");
            return 3;
        }
        catch (InstallSecurityException ex)
        {
            WriteLog($"{mode} security failure: {ex}");
            return 2;
        }
        catch (Exception ex)
        {
            WriteLog($"{mode} failed: {ex}");
            return 1;
        }
    }

    private static void WriteLog(string message)
    {
        try
        {
            var path = Path.Combine(Path.GetTempPath(), "Brosshair-Setup.log");
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never break the installer.
        }
    }
}
