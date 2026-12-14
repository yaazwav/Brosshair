using System.Diagnostics;
using System.IO;

namespace Brosshair.Installer.Tests;

public sealed class SafeFileSystemTests
{
    [Fact]
    public void CreateDirectorySafeCreatesNestedFolders()
    {
        using var temp = new TempDirectory();
        var target = Path.Combine(temp.Path, "a", "b", "c");

        SafeFileSystem.CreateDirectorySafe(temp.Path, target);

        Assert.True(Directory.Exists(target));
    }

    [Fact]
    public void CreateDirectorySafeRejectsOutsideRoot()
    {
        using var temp = new TempDirectory();
        using var outside = new TempDirectory();

        Assert.Throws<InstallSecurityException>(
            () => SafeFileSystem.CreateDirectorySafe(temp.Path, Path.Combine(outside.Path, "x")));
    }

    [Fact]
    public void DeleteFileUnderRootOnlyDeletesInside()
    {
        using var temp = new TempDirectory();
        using var outside = new TempDirectory();
        var inside = temp.File("a.dll");
        var outsideFile = outside.File("keep.dll");

        Assert.True(SafeFileSystem.DeleteFileUnderRoot(temp.Path, inside));
        Assert.False(SafeFileSystem.DeleteFileUnderRoot(temp.Path, outsideFile));

        Assert.False(File.Exists(inside));
        Assert.True(File.Exists(outsideFile));
    }

    [Fact]
    public void DeleteFileUnderRootRejectsTraversal()
    {
        using var temp = new TempDirectory();
        using var outside = new TempDirectory();
        var outsideFile = outside.File("keep.dll");

        Assert.False(SafeFileSystem.DeleteFileUnderRoot(temp.Path, "..\\keep.dll"));
        Assert.True(File.Exists(outsideFile));
    }

    [Fact]
    public void DeleteEmptyDirectoriesPrunesNestedFolders()
    {
        using var temp = new TempDirectory();
        var nested = Path.Combine(temp.Path, "a", "b");
        Directory.CreateDirectory(nested);
        File.WriteAllText(Path.Combine(temp.Path, "keep.txt"), "x");

        SafeFileSystem.DeleteEmptyDirectories(temp.Path);

        Assert.False(Directory.Exists(Path.Combine(temp.Path, "a")));
        Assert.True(Directory.Exists(temp.Path));
    }

    [Fact]
    public void DeleteTreeRemovesFilesAndDirectories()
    {
        using var temp = new TempDirectory();
        temp.File("a/b/c.dll");
        temp.File("root.txt");

        SafeFileSystem.DeleteTreeWithoutFollowingReparse(temp.Path);

        Assert.False(Directory.Exists(temp.Path));
    }

    [Fact]
    public void DoesNotTraverseJunctions()
    {
        using var root = new TempDirectory();
        using var outside = new TempDirectory();
        var secret = outside.File("secret.txt", "keep me");
        var junction = Path.Combine(root.Path, "link");

        if (!TryCreateJunction(junction, outside.Path)) return;

        Assert.DoesNotContain(secret, SafeFileSystem.EnumerateFilesWithoutReparse(root.Path));

        SafeFileSystem.DeleteTreeWithoutFollowingReparse(root.Path);

        Assert.True(File.Exists(secret));
        Assert.False(Directory.Exists(root.Path));
    }

    private static bool TryCreateJunction(string junction, string target)
    {
        try
        {
            var start = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{junction}\" \"{target}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(start);
            if (process is null) return false;
            process.WaitForExit(10000);
            return process.ExitCode == 0 && Directory.Exists(junction);
        }
        catch
        {
            return false;
        }
    }
}
