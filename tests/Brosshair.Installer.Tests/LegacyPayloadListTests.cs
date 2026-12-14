using System.Collections.Generic;

namespace Brosshair.Installer.Tests;

public sealed class LegacyPayloadListTests
{
    [Fact]
    public void ParseLinesNormalizesAndDropsUnsafeEntries()
    {
        var result = LegacyPayloadList.ParseLines(new[]
        {
            "Brosshair.exe",
            "sub\\file.dll",
            "../evil.dll",
            "C:\\Windows\\evil.dll",
            "",
            "Brosshair.exe"
        });

        Assert.Equal(2, result.Count);
        Assert.Contains("Brosshair.exe", result);
        Assert.Contains("sub/file.dll", result);
    }

    [Fact]
    public void ManifestIsAuthoritativeWhenPresent()
    {
        var result = LegacyPayloadList.ResolveRemovalFiles(
            new List<string> { "app/a.dll" },
            new HashSet<string> { "old/b.dll" });

        Assert.Contains("app/a.dll", result);
        Assert.DoesNotContain("old/b.dll", result);
        Assert.Contains(ProductInfo.UninstallerName, result);
    }

    [Fact]
    public void LegacyListIsUsedWithoutManifest()
    {
        var result = LegacyPayloadList.ResolveRemovalFiles(
            new List<string>(),
            new HashSet<string> { "old/b.dll" });

        Assert.Contains("old/b.dll", result);
        Assert.Contains(ProductInfo.UninstallerName, result);
        Assert.DoesNotContain("user-notes.txt", result);
    }

    [Fact]
    public void FallbackRemovesOnlyTheExecutables()
    {
        var result = LegacyPayloadList.ResolveRemovalFiles(
            new List<string>(),
            new HashSet<string>());

        Assert.Equal(2, result.Count);
        Assert.Contains(ProductInfo.AppExeName, result);
        Assert.Contains(ProductInfo.UninstallerName, result);
    }

    [Fact]
    public void DuplicateEntriesAreCollapsed()
    {
        var result = LegacyPayloadList.ResolveRemovalFiles(
            new List<string> { ProductInfo.UninstallerName },
            new HashSet<string>());

        Assert.Single(result);
        Assert.Equal(ProductInfo.UninstallerName, result[0]);
    }
}
