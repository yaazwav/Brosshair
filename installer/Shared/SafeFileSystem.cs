using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Brosshair.Installer;

/// <summary>
/// File system operations that never follow junctions, symlinks or other reparse points and never
/// leave the given root directory.
/// </summary>
public static class SafeFileSystem
{
    public static void CreateDirectorySafe(string root, string directory)
    {
        var rootFull = InstallPathPolicy.Normalize(root);
        var target = InstallPathPolicy.Normalize(directory);

        if (!InstallPathPolicy.IsUnder(target, rootFull))
            throw new InstallSecurityException("Kurulum hedefi güvenli sınırların dışında: " + target);

        if (InstallPathPolicy.IsReparsePoint(rootFull))
            throw new InstallSecurityException("Kurulum klasörü bir bağlantı (reparse point): " + rootFull);

        var relative = target.Substring(rootFull.Length).TrimStart(Path.DirectorySeparatorChar);
        var current = rootFull;

        foreach (var segment in relative.Split(new[] { Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);

            if (Directory.Exists(current))
            {
                if (InstallPathPolicy.IsReparsePoint(current))
                    throw new InstallSecurityException("Kurulum klasöründe bağlantı (reparse point) bulundu: " + current);
            }
            else if (File.Exists(current))
            {
                throw new InstallSecurityException("Kurulum hedefi bir dosyayla çakışıyor: " + current);
            }
            else
            {
                Directory.CreateDirectory(current);
            }
        }
    }

    public static void EnsureRegularTargetFile(string root, string target)
    {
        var rootFull = InstallPathPolicy.Normalize(root);
        var full = InstallPathPolicy.Normalize(target);

        if (!InstallPathPolicy.IsStrictlyUnder(full, rootFull))
            throw new InstallSecurityException("Kurulum hedefi güvenli sınırların dışında: " + full);

        if (PathContainsReparsePoint(rootFull, full))
            throw new InstallSecurityException("Kurulum hedefi bir bağlantı (reparse point) üzerinden geçiyor: " + full);

        if (Directory.Exists(full))
            throw new InstallSecurityException("Kurulum hedefi bir klasörle çakışıyor: " + full);

        if (File.Exists(full) && InstallPathPolicy.IsReparsePoint(full))
            throw new InstallSecurityException("Kurulum hedefi bir bağlantı (reparse point): " + full);
    }

    public static bool PathContainsReparsePoint(string root, string target)
    {
        try
        {
            var rootFull = InstallPathPolicy.Normalize(root);
            var full = InstallPathPolicy.Normalize(target);
            if (!InstallPathPolicy.IsUnder(full, rootFull)) return true;

            if (InstallPathPolicy.IsReparsePoint(rootFull)) return true;

            var relative = full.Substring(rootFull.Length).TrimStart(Path.DirectorySeparatorChar);
            var current = rootFull;
            foreach (var segment in relative.Split(new[] { Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, segment);
                if ((File.Exists(current) || Directory.Exists(current)) && InstallPathPolicy.IsReparsePoint(current))
                    return true;
            }

            return false;
        }
        catch
        {
            return true;
        }
    }

    /// <summary>Lists files while skipping reparse points, so a junction cannot lead outside the root.</summary>
    public static List<string> EnumerateFilesWithoutReparse(string root)
    {
        var files = new List<string>();
        var pending = new Stack<string>();
        pending.Push(InstallPathPolicy.Normalize(root));

        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            string[] entries;
            try
            {
                entries = Directory.GetFileSystemEntries(directory);
            }
            catch
            {
                continue;
            }

            foreach (var entry in entries)
            {
                FileAttributes attributes;
                try
                {
                    attributes = File.GetAttributes(entry);
                }
                catch
                {
                    continue;
                }

                if ((attributes & FileAttributes.ReparsePoint) != 0) continue;

                if ((attributes & FileAttributes.Directory) != 0) pending.Push(entry);
                else files.Add(entry);
            }
        }

        return files;
    }

    public static bool DeleteFileUnderRoot(string root, string path)
    {
        try
        {
            var rootFull = InstallPathPolicy.Normalize(root);
            var full = Path.IsPathRooted(path)
                ? InstallPathPolicy.Normalize(path)
                : InstallPathPolicy.Normalize(Path.Combine(rootFull, path));

            if (!InstallPathPolicy.IsStrictlyUnder(full, rootFull)) return false;
            if (!File.Exists(full)) return false;
            if (InstallPathPolicy.IsReparsePoint(full)) return false;
            if (PathContainsReparsePoint(rootFull, full)) return false;

            File.SetAttributes(full, FileAttributes.Normal);
            File.Delete(full);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void DeleteEmptyDirectories(string root)
    {
        var rootFull = InstallPathPolicy.Normalize(root);
        var directories = new List<string>();
        var pending = new Stack<string>();
        pending.Push(rootFull);

        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            if (InstallPathPolicy.IsReparsePoint(directory)) continue;
            directories.Add(directory);

            string[] entries;
            try
            {
                entries = Directory.GetDirectories(directory);
            }
            catch
            {
                continue;
            }

            foreach (var entry in entries)
            {
                if (!InstallPathPolicy.IsReparsePoint(entry)) pending.Push(entry);
            }
        }

        directories.Sort((left, right) => right.Length.CompareTo(left.Length));
        foreach (var directory in directories)
        {
            try
            {
                if (!Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
            }
            catch
            {
                // Not empty or in use.
            }
        }
    }

    public static bool IsEmpty(string directory)
    {
        try
        {
            return !Directory.EnumerateFileSystemEntries(directory).Any();
        }
        catch
        {
            return false;
        }
    }

    public static bool ContainsOnlyEntry(string directory, string allowedPath)
    {
        try
        {
            var entries = Directory.GetFileSystemEntries(directory);
            return entries.Length == 1 && InstallPathPolicy.IsSamePath(entries[0], allowedPath);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes a tree without following reparse points. Reparse entries are unlinked, never traversed.
    /// </summary>
    public static void DeleteTreeWithoutFollowingReparse(string root)
    {
        var rootFull = InstallPathPolicy.Normalize(root);
        if (!Directory.Exists(rootFull)) return;

        if (InstallPathPolicy.IsReparsePoint(rootFull))
        {
            try { Directory.Delete(rootFull, recursive: false); } catch { }
            return;
        }

        var directories = new List<string>();
        var pending = new Stack<string>();
        pending.Push(rootFull);

        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            directories.Add(directory);

            string[] entries;
            try
            {
                entries = Directory.GetFileSystemEntries(directory);
            }
            catch
            {
                continue;
            }

            foreach (var entry in entries)
            {
                FileAttributes attributes;
                try
                {
                    attributes = File.GetAttributes(entry);
                }
                catch
                {
                    continue;
                }

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    try
                    {
                        if ((attributes & FileAttributes.Directory) != 0) Directory.Delete(entry, recursive: false);
                        else File.Delete(entry);
                    }
                    catch
                    {
                        // Best effort.
                    }
                    continue;
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    pending.Push(entry);
                }
                else
                {
                    try
                    {
                        File.SetAttributes(entry, FileAttributes.Normal);
                        File.Delete(entry);
                    }
                    catch
                    {
                        // Best effort.
                    }
                }
            }
        }

        directories.Sort((left, right) => right.Length.CompareTo(left.Length));
        foreach (var directory in directories)
        {
            try
            {
                if (!Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
            }
            catch
            {
                // In use.
            }
        }
    }
}
