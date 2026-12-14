using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Brosshair.Installer;

/// <summary>
/// File list of the published application, embedded into the uninstaller at build time. It lets an
/// uninstall of a legacy installation (one without install-manifest.txt) remove only files that
/// belong to Brosshair and leave user created files untouched.
/// </summary>
public static class LegacyPayloadList
{
    private const string ResourceName = "Brosshair.LegacyPayload.txt";

    public static HashSet<string> Load()
    {
        var lines = new List<string>();
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
            if (stream is not null)
            {
                using var reader = new StreamReader(stream);
                string? line;
                while ((line = reader.ReadLine()) is not null) lines.Add(line);
            }
        }
        catch
        {
            // A missing list only makes the fallback more conservative.
        }

        return ParseLines(lines);
    }

    public static HashSet<string> ParseLines(IEnumerable<string> lines)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines)
        {
            if (InstallManifest.TryNormalizeRelative(line, out var relative)) result.Add(relative);
        }
        return result;
    }

    /// <summary>
    /// Decides which files an uninstall may delete. A manifest is authoritative; otherwise the
    /// embedded legacy list is used; without either, only the two executables are removed. Files
    /// that Brosshair did not install are never included.
    /// </summary>
    public static List<string> ResolveRemovalFiles(IReadOnlyList<string> manifest, IReadOnlyCollection<string> legacyPayload)
    {
        var result = new List<string>();

        if (manifest.Count > 0) result.AddRange(manifest);
        else if (legacyPayload.Count > 0) result.AddRange(legacyPayload);
        else result.Add(ProductInfo.AppExeName);

        result.Add(ProductInfo.UninstallerName);

        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
