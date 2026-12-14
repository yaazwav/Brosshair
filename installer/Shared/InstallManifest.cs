using System;
using System.Collections.Generic;
using System.IO;

namespace Brosshair.Installer;

/// <summary>
/// Records exactly which files the installer placed so that uninstall only removes its own files
/// and leaves user created content alone.
/// </summary>
public static class InstallManifest
{
    public const string FileName = "install-manifest.txt";
    private const string Header = "# Brosshair install manifest v1";

    public static void Write(string directory, IEnumerable<string> relativePaths)
    {
        var lines = new List<string> { Header };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in relativePaths)
        {
            if (!TryNormalizeRelative(raw, out var relative)) continue;
            if (seen.Add(relative)) lines.Add(relative);
        }

        var path = Path.Combine(directory, FileName);
        var temp = path + ".tmp";
        File.WriteAllLines(temp, lines);
        if (File.Exists(path)) File.Delete(path);
        File.Move(temp, path);
    }

    public static List<string> Read(string directory)
    {
        var result = new List<string>();
        var path = Path.Combine(directory, FileName);
        if (!File.Exists(path)) return result;

        foreach (var line in File.ReadAllLines(path))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal)) continue;
            if (TryNormalizeRelative(trimmed, out var relative)) result.Add(relative);
        }

        return result;
    }

    public static void Delete(string directory)
    {
        try
        {
            var path = Path.Combine(directory, FileName);
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Best effort.
        }
    }

    public static bool TryNormalizeRelative(string path, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(path)) return false;

        var value = path.Trim().Replace('\\', '/');
        if (value.StartsWith("/", StringComparison.Ordinal) || value.Contains(":")) return false;

        var segments = new List<string>();
        foreach (var segment in value.Split('/'))
        {
            if (segment.Length == 0 || segment == ".") continue;
            if (segment == "..") return false;
            if (segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            segments.Add(segment);
        }

        if (segments.Count == 0) return false;
        normalized = string.Join("/", segments);
        return true;
    }
}
