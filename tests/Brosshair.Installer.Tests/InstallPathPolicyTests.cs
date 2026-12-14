using System;
using System.IO;

namespace Brosshair.Installer.Tests;

public sealed class InstallPathPolicyTests
{
    [Fact]
    public void IsUnderAcceptsChildAndRejectsSibling()
    {
        var root = Path.Combine(Path.GetTempPath(), "brosshair-root");

        Assert.True(InstallPathPolicy.IsUnder(Path.Combine(root, "sub", "file.dll"), root));
        Assert.True(InstallPathPolicy.IsUnder(root, root));
        Assert.False(InstallPathPolicy.IsUnder(root + "-other", root));
        Assert.False(InstallPathPolicy.IsUnder(Path.GetTempPath(), root));
    }

    [Fact]
    public void IsSamePathIgnoresTrailingSeparatorAndCase()
    {
        var root = Path.Combine(Path.GetTempPath(), "Brosshair");

        Assert.True(InstallPathPolicy.IsSamePath(root, root + Path.DirectorySeparatorChar));
        Assert.True(InstallPathPolicy.IsSamePath(root.ToUpperInvariant(), root));
        Assert.False(InstallPathPolicy.IsSamePath(root, root + "-other"));
    }

    [Fact]
    public void RejectsDriveRootsAndProfileFolders()
    {
        var driveRoot = Path.GetPathRoot(Path.GetTempPath())!;
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(driveRoot));
        Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(Path.GetTempPath()));
        if (!string.IsNullOrEmpty(windows)) Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(windows));
        if (!string.IsNullOrEmpty(profile)) Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(profile));
        if (!string.IsNullOrEmpty(appData)) Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(appData));
        if (!string.IsNullOrEmpty(localAppData)) Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(localAppData));
    }

    [Fact]
    public void RejectsParentsOfTheDefaultInstallFolder()
    {
        var programs = Path.GetDirectoryName(ProductInfo.DefaultInstallDirectory)!;
        Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(programs));
        Assert.False(InstallPathPolicy.IsUnsafeDeletionTarget(ProductInfo.DefaultInstallDirectory));
    }

    [Fact]
    public void RejectsPathsInsideUserData()
    {
        Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(ProductInfo.UserDataDirectory));
        Assert.True(InstallPathPolicy.IsUnsafeDeletionTarget(Path.Combine(ProductInfo.UserDataDirectory, "sub")));
    }

    [Fact]
    public void AcceptsApplicationSubfolder()
    {
        using var temp = new TempDirectory();
        Assert.False(InstallPathPolicy.IsUnsafeDeletionTarget(Path.Combine(temp.Path, "Brosshair")));
        Assert.False(InstallPathPolicy.IsUnsafeDeletionTarget(temp.Path));
    }

    [Fact]
    public void LooksLikeInstallRequiresBothMarkers()
    {
        using var temp = new TempDirectory();
        Assert.False(InstallPathPolicy.LooksLikeBrosshairInstall(temp.Path));

        temp.File(ProductInfo.AppExeName);
        Assert.False(InstallPathPolicy.LooksLikeBrosshairInstall(temp.Path));

        temp.File(ProductInfo.UninstallerName);
        Assert.True(InstallPathPolicy.LooksLikeBrosshairInstall(temp.Path));
    }

    [Fact]
    public void EnsureSafeUninstallTargetRejectsMissingMarkers()
    {
        using var temp = new TempDirectory();
        Assert.Throws<InstallSecurityException>(() => InstallPathPolicy.EnsureSafeUninstallTarget(temp.Path));
    }

    [Fact]
    public void EnsureSafeUninstallTargetAcceptsRealInstallFolder()
    {
        using var temp = new TempDirectory();
        temp.File(ProductInfo.AppExeName);
        temp.File(ProductInfo.UninstallerName);

        InstallPathPolicy.EnsureSafeUninstallTarget(Path.Combine(temp.Path, "."));
    }

    [Fact]
    public void EnsureSafeUninstallTargetRejectsMissingFolder()
    {
        using var temp = new TempDirectory();
        Assert.Throws<InstallSecurityException>(
            () => InstallPathPolicy.EnsureSafeUninstallTarget(Path.Combine(temp.Path, "missing")));
    }

    [Fact]
    public void EnsureSafeInstallTargetAcceptsNormalFolder()
    {
        using var temp = new TempDirectory();
        InstallPathPolicy.EnsureSafeInstallTarget(Path.Combine(temp.Path, "Brosshair"));
    }

    [Fact]
    public void EnsureSafeInstallTargetRejectsProtectedFolder()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (string.IsNullOrEmpty(windows)) return;

        Assert.Throws<InstallSecurityException>(() => InstallPathPolicy.EnsureSafeInstallTarget(windows));
    }
}
