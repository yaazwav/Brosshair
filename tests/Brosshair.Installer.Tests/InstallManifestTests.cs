using System.IO;
using System.Linq;

namespace Brosshair.Installer.Tests;

public sealed class InstallManifestTests
{
    [Fact]
    public void WriteAndReadRoundTrip()
    {
        using var temp = new TempDirectory();

        InstallManifest.Write(temp.Path, new[] { "Brosshair.exe", "sub\\file.dll", "Brosshair.exe", "../evil.dll" });
        var entries = InstallManifest.Read(temp.Path);

        Assert.Equal(new[] { "Brosshair.exe", "sub/file.dll" }, entries);
    }

    [Fact]
    public void ReadIgnoresTraversalAndAbsoluteEntries()
    {
        using var temp = new TempDirectory();
        File.WriteAllLines(Path.Combine(temp.Path, InstallManifest.FileName), new[]
        {
            "# header",
            "valid/file.dll",
            "../outside.dll",
            "C:\\Windows\\evil.dll",
            "sub/../../evil.dll",
            ""
        });

        Assert.Equal(new[] { "valid/file.dll" }, InstallManifest.Read(temp.Path));
    }

    [Fact]
    public void ReadReturnsEmptyWhenManifestIsMissing()
    {
        using var temp = new TempDirectory();
        Assert.Empty(InstallManifest.Read(temp.Path));
    }

    [Theory]
    [InlineData("a/b.dll", true)]
    [InlineData("a\\b.dll", true)]
    [InlineData("../b.dll", false)]
    [InlineData("/b.dll", false)]
    [InlineData("C:\\b.dll", false)]
    [InlineData("", false)]
    public void TryNormalizeRelativeValidates(string input, bool expected)
    {
        Assert.Equal(expected, InstallManifest.TryNormalizeRelative(input, out _));
    }

    [Fact]
    public void DeleteRemovesManifest()
    {
        using var temp = new TempDirectory();
        InstallManifest.Write(temp.Path, new[] { "a.dll" });
        InstallManifest.Delete(temp.Path);

        Assert.False(File.Exists(Path.Combine(temp.Path, InstallManifest.FileName)));
    }
}
