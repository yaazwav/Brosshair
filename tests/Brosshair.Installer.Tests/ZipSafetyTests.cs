using System;
using System.IO;

namespace Brosshair.Installer.Tests;

public sealed class ZipSafetyTests
{
    [Theory]
    [InlineData("Brosshair.exe", "Brosshair.exe")]
    [InlineData("sub/dir/file.dll", "sub/dir/file.dll")]
    [InlineData("sub\\dir\\file.dll", "sub/dir/file.dll")]
    [InlineData("./sub/file.dll", "sub/file.dll")]
    public void NormalizesValidNames(string input, string expected)
    {
        Assert.Equal(expected, ZipSafety.NormalizeEntryName(input));
    }

    [Theory]
    [InlineData("../evil.exe")]
    [InlineData("sub/../../evil.exe")]
    [InlineData("/absolute.exe")]
    [InlineData("\\absolute.exe")]
    [InlineData("C:\\Windows\\evil.exe")]
    [InlineData("sub/file.dll:stream")]
    [InlineData("CON")]
    [InlineData("sub/COM1.txt")]
    public void RejectsUnsafeNames(string input)
    {
        Assert.Throws<InstallSecurityException>(() => ZipSafety.NormalizeEntryName(input));
    }

    [Fact]
    public void ResolveEntryPathStaysInsideRoot()
    {
        using var temp = new TempDirectory();
        var target = ZipSafety.ResolveEntryPath(temp.Path, "sub/file.dll");

        Assert.True(InstallPathPolicy.IsStrictlyUnder(target, temp.Path));
        Assert.Throws<InstallSecurityException>(() => ZipSafety.ResolveEntryPath(temp.Path, "../outside.dll"));
    }

    [Fact]
    public void EntrySizeLimitsAccumulate()
    {
        var limits = new ZipLimits { MaxEntryBytes = 100, MaxTotalBytes = 150 };
        long total = 0;

        ZipSafety.ValidateEntrySize(100, ref total, limits);
        Assert.Throws<InstallSecurityException>(() => ZipSafety.ValidateEntrySize(60, ref total, limits));
    }

    [Fact]
    public void EntrySizeLimitRejectsSingleOversizedEntry()
    {
        var limits = new ZipLimits { MaxEntryBytes = 10, MaxTotalBytes = 100 };
        long total = 0;

        Assert.Throws<InstallSecurityException>(() => ZipSafety.ValidateEntrySize(11, ref total, limits));
    }
}
