using System;
using System.Collections.Generic;
using System.IO;

namespace Brosshair.Installer;

/// <summary>Resource limits applied while reading the embedded payload.</summary>
public sealed class ZipLimits
{
    public int MaxEntries { get; set; } = 20000;
    public long MaxEntryBytes { get; set; } = 1024L * 1024 * 1024;
    public long MaxTotalBytes { get; set; } = 4L * 1024 * 1024 * 1024;

    public static ZipLimits Default => new ZipLimits();
}

/// <summary>
/// Validates archive entry names before anything touches the file system. Rejects absolute paths,
/// drive/ADS syntax, traversal and reserved device names.
/// </summary>
public static class ZipSafety
{
    public static string NormalizeEntryName(string entryName)
    {
        if (string.IsNullOrWhiteSpace(entryName))
            throw new InstallSecurityException("Kurulum paketinde adsız bir girdi var.");

        var value = entryName.Replace('\\', '/');
        if (value.StartsWith("/", StringComparison.Ordinal) || value.Contains(":"))
            throw new InstallSecurityException("Kurulum paketinde geçersiz bir yol var: " + entryName);

        var segments = new List<string>();
        foreach (var segment in value.Split('/'))
        {
            if (segment.Length == 0 || segment == ".") continue;
            if (segment == "..")
                throw new InstallSecurityException("Kurulum paketi klasör dışına çıkmaya çalışıyor: " + entryName);
            if (segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InstallSecurityException("Kurulum paketinde geçersiz karakter içeren bir ad var: " + entryName);
            if (IsReservedDeviceName(segment))
                throw new InstallSecurityException("Kurulum paketinde ayrılmış bir aygıt adı var: " + entryName);
            segments.Add(segment);
        }

        if (segments.Count == 0)
            throw new InstallSecurityException("Kurulum paketinde geçersiz bir girdi var: " + entryName);

        return string.Join("/", segments);
    }

    public static string ResolveEntryPath(string root, string entryName)
    {
        var relative = NormalizeEntryName(entryName);
        var rootFull = InstallPathPolicy.Normalize(root);
        var target = InstallPathPolicy.Normalize(
            Path.Combine(rootFull, relative.Replace('/', Path.DirectorySeparatorChar)));

        if (!InstallPathPolicy.IsUnder(target, rootFull))
            throw new InstallSecurityException("Kurulum paketi güvenli sınırların dışına çıkıyor: " + entryName);

        return target;
    }

    public static void ValidateEntrySize(long length, ref long totalBytes, ZipLimits limits)
    {
        if (length < 0 || length > limits.MaxEntryBytes)
            throw new InstallSecurityException("Kurulum paketindeki bir dosya izin verilen boyutu aşıyor.");

        totalBytes += length;
        if (totalBytes > limits.MaxTotalBytes)
            throw new InstallSecurityException("Kurulum paketi izin verilen toplam boyutu aşıyor.");
    }

    private static bool IsReservedDeviceName(string segment)
    {
        var name = segment.Split('.')[0].ToUpperInvariant();
        switch (name)
        {
            case "CON":
            case "PRN":
            case "AUX":
            case "NUL":
                return true;
        }

        return name.Length == 4 &&
               (name.StartsWith("COM", StringComparison.Ordinal) || name.StartsWith("LPT", StringComparison.Ordinal)) &&
               name[3] >= '1' && name[3] <= '9';
    }
}
