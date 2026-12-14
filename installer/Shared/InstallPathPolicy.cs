using System;
using System.Collections.Generic;
using System.IO;

namespace Brosshair.Installer;

/// <summary>
/// Raised when an installer operation is refused for security reasons. The message is user facing.
/// </summary>
public sealed class InstallSecurityException : Exception
{
    public InstallSecurityException(string message) : base(message) { }
    public InstallSecurityException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Path rules shared by the setup and the uninstaller. It never touches the registry; callers decide
/// what the registered installation is and pass it here for validation.
/// </summary>
public static class InstallPathPolicy
{
    public static string Normalize(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full) ?? string.Empty;
        if (full.Length > root.Length)
            full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return full;
    }

    public static bool IsSamePath(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right)) return false;
        try
        {
            return string.Equals(Normalize(left!), Normalize(right!), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsUnder(string path, string directory)
    {
        try
        {
            var full = Normalize(path);
            var root = Normalize(directory);
            return string.Equals(full, root, StringComparison.OrdinalIgnoreCase) ||
                   full.StartsWith(WithSeparator(root), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsStrictlyUnder(string path, string directory)
    {
        try
        {
            var full = Normalize(path);
            var root = Normalize(directory);
            if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return false;
            return full.StartsWith(WithSeparator(root), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsReparsePoint(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool LooksLikeBrosshairInstall(string directory)
    {
        try
        {
            return File.Exists(Path.Combine(directory, ProductInfo.AppExeName)) &&
                   File.Exists(Path.Combine(directory, ProductInfo.UninstallerName));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Rejects roots, profile folders and their ancestors. The install folder itself is allowed.
    /// </summary>
    public static bool IsUnsafeDeletionTarget(string path)
    {
        string full;
        try
        {
            full = Normalize(path);
        }
        catch
        {
            return true;
        }

        var root = Path.GetPathRoot(full) ?? string.Empty;
        if (string.IsNullOrEmpty(root) || IsSamePath(full, root)) return true;

        foreach (var special in ProtectedDirectories())
        {
            if (string.IsNullOrEmpty(special)) continue;
            if (IsSamePath(full, special) || IsStrictlyUnder(special, full)) return true;
        }

        // Never allow a parent of the default install folder or of the user data folder.
        if (IsStrictlyUnder(ProductInfo.DefaultInstallDirectory, full)) return true;
        if (IsStrictlyUnder(ProductInfo.UserDataDirectory, full)) return true;

        // The install folder must never overlap the user data folder either.
        if (IsUnder(full, ProductInfo.UserDataDirectory)) return true;

        return false;
    }

    public static void EnsureSafeInstallTarget(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new InstallSecurityException("Kurulum klasörü seçilmedi.");

        string full;
        try
        {
            full = Normalize(directory);
        }
        catch (Exception ex)
        {
            throw new InstallSecurityException("Kurulum klasörü geçerli değil.", ex);
        }

        if (IsUnsafeDeletionTarget(full))
            throw new InstallSecurityException("Bu klasöre kurulum yapılamaz: " + full);

        if (File.Exists(full))
            throw new InstallSecurityException("Kurulum yolu bir dosyayı gösteriyor: " + full);

        if (Directory.Exists(full) && IsReparsePoint(full))
            throw new InstallSecurityException("Kurulum klasörü bir bağlantı (junction/symlink) olamaz: " + full);

        if (full.Length > 220)
            throw new InstallSecurityException("Kurulum klasörü yolu çok uzun.");
    }

    public static void EnsureSafeUninstallTarget(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new InstallSecurityException("Kaldırma klasörü belirlenemedi.");

        string full;
        try
        {
            full = Normalize(directory);
        }
        catch (Exception ex)
        {
            throw new InstallSecurityException("Kaldırma klasörü geçerli değil.", ex);
        }

        if (!Directory.Exists(full))
            throw new InstallSecurityException("Kaldırma klasörü bulunamadı: " + full);

        if (IsUnsafeDeletionTarget(full))
            throw new InstallSecurityException("Güvenlik nedeniyle bu klasör kaldırılamaz: " + full);

        if (IsReparsePoint(full))
            throw new InstallSecurityException("Kaldırma klasörü bir bağlantı (junction/symlink) olamaz: " + full);

        if (!LooksLikeBrosshairInstall(full))
            throw new InstallSecurityException("Bu klasör geçerli bir Brosshair kurulumu içermiyor: " + full);
    }

    private static string WithSeparator(string directory)
    {
        return directory.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? directory
            : directory + Path.DirectorySeparatorChar;
    }

    private static IEnumerable<string> ProtectedDirectories()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.System);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        yield return Path.GetTempPath();
    }
}
