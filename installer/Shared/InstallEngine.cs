using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Brosshair.Installer;

/// <summary>
/// Per-user install/uninstall engine. It never needs administrator rights: files live under
/// %LOCALAPPDATA%\Programs and the uninstall entry is written to HKCU.
/// </summary>
public static class InstallEngine
{
    private const string PayloadResource = "Brosshair.Payload.zip";
    private const string UninstallerResource = "Brosshair.Uninstaller.exe";

    public static InstalledVersion? DetectExisting()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ProductInfo.UninstallKey);
            if (key is null) return null;
            if (key.GetValue("InstallLocation") is not string location || string.IsNullOrWhiteSpace(location)) return null;

            var full = Path.GetFullPath(location);
            if (InstallPathPolicy.IsUnsafeDeletionTarget(full)) return null;
            if (!InstallPathPolicy.LooksLikeBrosshairInstall(full)) return null;

            var version = key.GetValue("DisplayVersion") as string ?? ProductInfo.Version;
            return new InstalledVersion(version, full);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Returns the registered installation path without trusting its contents.</summary>
    public static string? FindRegisteredInstallDirectory()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ProductInfo.UninstallKey);
            if (key?.GetValue("InstallLocation") is not string location || string.IsNullOrWhiteSpace(location)) return null;
            return Path.GetFullPath(location);
        }
        catch
        {
            return null;
        }
    }

    public static Task InstallAsync(InstallOptions options, IProgress<InstallProgress>? progress, CancellationToken cancellationToken = default) =>
        Task.Run(() => Install(options, progress, cancellationToken), cancellationToken);

    private static void Install(InstallOptions options, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.InstallDirectory))
            throw new InstallSecurityException("Kurulum klasörü seçilmedi.");

        var directory = Path.GetFullPath(options.InstallDirectory);
        InstallPathPolicy.EnsureSafeInstallTarget(directory);

        if (string.IsNullOrEmpty(IntegrityExpectations.PayloadZip))
            throw new IntegrityException("Kurulum paketi bütünlük bilgileri bu derlemede tanımlı değil. Kurulum güvenli biçimde sürdürülemez.");

        Directory.CreateDirectory(directory);

        Report(progress, 2, "Çalışan Brosshair kapatılıyor…");
        StopRunningApp(directory);

        using var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResource)
            ?? throw new InstallSecurityException("Kurulum paketi bu dosyaya gömülmemiş.");
        Integrity.VerifyStream(payload, IntegrityExpectations.PayloadZip, "Kurulum paketi (Brosshair.Payload.zip)");

        using var archive = new ZipArchive(payload, ZipArchiveMode.Read);
        var entries = archive.Entries;
        var limits = ZipLimits.Default;
        if (entries.Count > limits.MaxEntries)
            throw new InstallSecurityException("Kurulum paketi beklenenden fazla dosya içeriyor.");

        var total = Math.Max(entries.Count, 1);
        var extracted = new List<string>();
        long totalBytes = 0;
        var done = 0;

        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var relative = ZipSafety.NormalizeEntryName(entry.FullName);
            var target = ZipSafety.ResolveEntryPath(directory, relative);

            if (entry.Name.Length == 0)
            {
                SafeFileSystem.CreateDirectorySafe(directory, target);
            }
            else
            {
                ZipSafety.ValidateEntrySize(entry.Length, ref totalBytes, limits);
                SafeFileSystem.CreateDirectorySafe(directory, Path.GetDirectoryName(target)!);
                SafeFileSystem.EnsureRegularTargetFile(directory, target);
                entry.ExtractToFile(target, overwrite: true);
                extracted.Add(relative);
            }

            done++;
            if (done % 8 == 0 || done == total)
                Report(progress, 5 + done * 75.0 / total, $"Dosyalar yerleştiriliyor… {done}/{total}");
        }

        Report(progress, 84, "Kaldırma aracı hazırlanıyor…");
        ExtractUninstaller(directory);
        extracted.Add(ProductInfo.UninstallerName);

        Report(progress, 88, "Dosya bütünlüğü doğrulanıyor…");
        VerifyInstalledApp(directory);

        InstallManifest.Write(directory, extracted);

        Report(progress, 92, "Kısayollar oluşturuluyor…");
        var exe = Path.Combine(directory, ProductInfo.AppExeName);
        ShortcutHelper.CreateOrDelete(options.DesktopShortcut, ProductInfo.DesktopShortcutPath, exe, directory);
        ShortcutHelper.CreateOrDelete(options.StartMenuShortcut, ProductInfo.StartMenuShortcutPath, exe, directory);

        Report(progress, 96, "Windows kayıtları yazılıyor…");
        WriteUninstallEntry(directory);

        Report(progress, 100, "Kurulum tamamlandı.");
    }

    public static Task UninstallAsync(InstallOptions options, IProgress<InstallProgress>? progress, CancellationToken cancellationToken = default) =>
        Task.Run(() => Uninstall(options, progress, cancellationToken), cancellationToken);

    private static void Uninstall(InstallOptions options, IProgress<InstallProgress>? progress, CancellationToken cancellationToken)
    {
        var directory = Path.GetFullPath(options.InstallDirectory);
        InstallPathPolicy.EnsureSafeUninstallTarget(directory);

        Report(progress, 4, "Çalışan Brosshair kapatılıyor…");
        StopRunningApp(directory);

        Report(progress, 12, "Kısayollar kaldırılıyor…");
        var exe = Path.Combine(directory, ProductInfo.AppExeName);
        ShortcutHelper.DeleteIfOwned(ProductInfo.DesktopShortcutPath, exe);
        ShortcutHelper.DeleteIfOwned(ProductInfo.StartMenuShortcutPath, exe);

        Report(progress, 20, "Windows kayıtları temizleniyor…");
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(ProductInfo.UninstallKey, throwOnMissingSubKey: false);
        }
        catch
        {
            // The entry may already be gone; uninstall must still continue.
        }

        Report(progress, 28, "Dosyalar siliniyor…");
        var manifest = InstallManifest.Read(directory);
        var removal = LegacyPayloadList.ResolveRemovalFiles(manifest, LegacyPayloadList.Load());
        var files = removal
            .Select(relative => Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar)))
            .ToList();

        for (var index = 0; index < files.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SafeFileSystem.DeleteFileUnderRoot(directory, files[index]);

            if (index % 10 == 0 || index == files.Count - 1)
                Report(progress, 28 + (index + 1) * 40.0 / Math.Max(files.Count, 1), "Dosyalar siliniyor…");
        }

        InstallManifest.Delete(directory);
        SafeFileSystem.DeleteEmptyDirectories(directory);

        var self = Assembly.GetExecutingAssembly().Location;
        var pendingReboot = false;
        try
        {
            if (InstallPathPolicy.IsStrictlyUnder(self, directory) && File.Exists(self))
            {
                pendingReboot = NativeFileOps.ScheduleDeleteOnReboot(self);
                if (pendingReboot && SafeFileSystem.ContainsOnlyEntry(directory, self))
                    NativeFileOps.ScheduleDeleteOnReboot(directory);
            }

            if (Directory.Exists(directory) && SafeFileSystem.IsEmpty(directory))
                Directory.Delete(directory);
        }
        catch
        {
            // A leftover file is harmless; it is reported to the user.
        }

        options.PendingReboot = pendingReboot && Directory.Exists(directory);
        options.LeftoverFiles = !pendingReboot && Directory.Exists(directory);
        options.LeftoverPath = options.LeftoverFiles &&
                               InstallPathPolicy.IsStrictlyUnder(self, directory) &&
                               File.Exists(self)
            ? self
            : null;

        if (options.RemoveUserData)
        {
            Report(progress, 88, "Uygulama verileri siliniyor…");
            DeleteUserData();
        }

        Report(progress, 100, options.PendingReboot
            ? "Kaldırma tamamlandı. Kalan dosyalar yeniden başlatmada silinecek."
            : options.LeftoverFiles
                ? "Kaldırma tamamlandı. Kalan dosyalar kurulum klasöründe bırakıldı."
                : "Kaldırma tamamlandı.");
    }

    /// <summary>Only processes running from this installation are touched.</summary>
    public static void StopRunningApp(string installDirectory)
    {
        var root = InstallPathPolicy.Normalize(installDirectory);
        var currentId = Process.GetCurrentProcess().Id;

        foreach (var process in Process.GetProcessesByName("Brosshair"))
        {
            try
            {
                if (process.Id == currentId) continue;

                var path = process.MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(path) || !InstallPathPolicy.IsStrictlyUnder(path!, root)) continue;

                if (process.MainWindowHandle != IntPtr.Zero && process.CloseMainWindow() && process.WaitForExit(3000))
                    continue;

                process.Kill();
                process.WaitForExit(3000);
            }
            catch
            {
                // Access denied or already exited: never abort the installer for this.
            }
            finally
            {
                process.Dispose();
            }
        }
    }

    public static void LaunchInstalledApp(string directory)
    {
        var root = InstallPathPolicy.Normalize(directory);
        var exe = Path.Combine(root, ProductInfo.AppExeName);

        if (!InstallPathPolicy.IsStrictlyUnder(exe, root) || !File.Exists(exe)) return;

        if (!string.IsNullOrEmpty(IntegrityExpectations.AppExe))
            Integrity.VerifyFile(exe, IntegrityExpectations.AppExe, "Brosshair.exe");

        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = root, UseShellExecute = true });
    }

    private static void VerifyInstalledApp(string directory)
    {
        var exe = Path.Combine(directory, ProductInfo.AppExeName);
        if (!File.Exists(exe))
            throw new InstallSecurityException("Kurulum paketi Brosshair.exe içermiyor.");

        if (!string.IsNullOrEmpty(IntegrityExpectations.AppExe))
            Integrity.VerifyFile(exe, IntegrityExpectations.AppExe, "Brosshair.exe");
    }

    private static void ExtractUninstaller(string directory)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(UninstallerResource)
            ?? throw new InstallSecurityException("Kaldırma aracı bu dosyaya gömülmemiş.");

        Integrity.VerifyStream(stream, IntegrityExpectations.UninstallerExe, "Kaldırma aracı (Brosshair-Uninstall.exe)");

        var path = Path.Combine(directory, ProductInfo.UninstallerName);
        var temp = path + ".new";

        try
        {
            using (var file = File.Create(temp))
                stream.CopyTo(file);

            if (File.Exists(path))
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }

            File.Move(temp, path);
        }
        catch (IOException ex)
        {
            throw new InstallSecurityException(
                "Kaldırma aracı güncellenemedi. Çalışan bir kaldırıcı varsa kapatıp tekrar deneyin.", ex);
        }
        finally
        {
            try
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            catch
            {
                // Best effort.
            }
        }
    }

    private static void DeleteUserData()
    {
        try
        {
            var userData = Path.GetFullPath(ProductInfo.UserDataDirectory);
            if (!Directory.Exists(userData)) return;

            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!InstallPathPolicy.IsUnder(userData, appData)) return;

            SafeFileSystem.DeleteTreeWithoutFollowingReparse(userData);
        }
        catch
        {
            // User data is best effort; never block the uninstall.
        }
    }

    private static void WriteUninstallEntry(string directory)
    {
        using var key = Registry.CurrentUser.CreateSubKey(ProductInfo.UninstallKey)
            ?? throw new InstallSecurityException("Kaldırma kaydı yazılamadı.");

        var exe = Path.Combine(directory, ProductInfo.AppExeName);
        var uninstaller = Path.Combine(directory, ProductInfo.UninstallerName);

        key.SetValue("DisplayName", ProductInfo.Name);
        key.SetValue("DisplayVersion", ProductInfo.Version);
        key.SetValue("Publisher", ProductInfo.Publisher);
        key.SetValue("DisplayIcon", exe + ",0");
        key.SetValue("InstallLocation", directory);
        key.SetValue("UninstallString", $"\"{uninstaller}\"");
        key.SetValue("QuietUninstallString", $"\"{uninstaller}\" /S /KEEPDATA");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));

        try
        {
            key.SetValue("EstimatedSize", DirectorySizeKb(directory), RegistryValueKind.DWord);
        }
        catch
        {
            // Size is informational only.
        }
    }

    private static int DirectorySizeKb(string directory)
    {
        var bytes = SafeFileSystem.EnumerateFilesWithoutReparse(directory)
            .Select(file => new FileInfo(file).Length)
            .Sum();
        return (int)Math.Min(int.MaxValue, bytes / 1024);
    }

    private static void Report(IProgress<InstallProgress>? progress, double percent, string status) =>
        progress?.Report(new InstallProgress(percent, status));
}
