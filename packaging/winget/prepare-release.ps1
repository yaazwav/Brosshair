param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [Parameter(Mandatory = $true)]
    [string]$SetupPath,

    [Parameter(Mandatory = $true)]
    [string]$InstallerUrl,

    [string]$OutputRoot,

    [switch]$SkipUrlCheck
)

$ErrorActionPreference = 'Stop'

if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version must look like 1.2.3 (got '$Version')."
}

if (-not (Test-Path $SetupPath)) {
    throw "Setup not found: $SetupPath"
}

if ($InstallerUrl -notmatch "/v$([regex]::Escape($Version))/") {
    throw "InstallerUrl must point at the v$Version release asset (got '$InstallerUrl')."
}

if (-not $SkipUrlCheck) {
    Write-Host "Checking $InstallerUrl ..."
    try {
        $response = Invoke-WebRequest -Uri $InstallerUrl -Method Head -UseBasicParsing -MaximumRedirection 10
        if ($response.StatusCode -lt 200 -or $response.StatusCode -ge 400) {
            throw "HTTP $($response.StatusCode)"
        }
    }
    catch {
        throw "InstallerUrl is not reachable: $InstallerUrl ($($_.Exception.Message)). Publish the release first or use -SkipUrlCheck for an offline dry run."
    }
}

$hash = (Get-FileHash $SetupPath -Algorithm SHA256).Hash
Write-Host "Setup SHA-256: $hash"

if (-not $OutputRoot) {
    $OutputRoot = Join-Path $PSScriptRoot 'pending'
}

$manifestDir = Join-Path $OutputRoot "manifests\y\yaazwav\Brosshair\$Version"
New-Item -ItemType Directory -Force -Path $manifestDir | Out-Null

$versionManifest = @"
PackageIdentifier: yaazwav.Brosshair
PackageVersion: $Version
DefaultLocale: en-US
ManifestType: version
ManifestVersion: 1.6.0
"@

$installerManifest = @"
PackageIdentifier: yaazwav.Brosshair
PackageVersion: $Version
InstallerType: exe
Scope: user
InstallModes:
  - interactive
  - silent
  - silentWithProgress
InstallerSwitches:
  Interactive: /LAUNCH
  Silent: /S /NOLAUNCH
  SilentWithProgress: /S /NOLAUNCH
UpgradeBehavior: install
AppsAndFeaturesEntries:
  - DisplayName: Brosshair
    Publisher: Brosshair
    DisplayVersion: $Version
Installers:
  - Architecture: x64
    InstallerUrl: $InstallerUrl
    InstallerSha256: $hash
ManifestType: installer
ManifestVersion: 1.6.0
"@

$localeManifest = @"
PackageIdentifier: yaazwav.Brosshair
PackageVersion: $Version
PackageLocale: en-US
Publisher: yaazwav
PublisherUrl: https://github.com/yaazwav
PublisherSupportUrl: https://github.com/yaazwav/Brosshair/issues
PackageName: Brosshair
PackageUrl: https://github.com/yaazwav/Brosshair
License: MIT
LicenseUrl: https://github.com/yaazwav/Brosshair/blob/main/LICENSE
ShortDescription: Crosshair studio and click-through desktop overlay for Windows.
Description: Brosshair is a crosshair editor and always-on-top, click-through desktop overlay for Windows. It ships with presets, share codes, global hotkeys and a system tray menu, and needs no account, cloud or telemetry.
Tags:
  - crosshair
  - overlay
  - gaming
  - fps
ReleaseNotesUrl: https://github.com/yaazwav/Brosshair/releases
ManifestType: defaultLocale
ManifestVersion: 1.6.0
"@

$files = @{
    'yaazwav.Brosshair.yaml' = $versionManifest
    'yaazwav.Brosshair.installer.yaml' = $installerManifest
    'yaazwav.Brosshair.locale.en-US.yaml' = $localeManifest
}

foreach ($name in $files.Keys) {
    $path = Join-Path $manifestDir $name
    [IO.File]::WriteAllText($path, ($files[$name] -replace "`r`n", "`n"), (New-Object Text.UTF8Encoding $false))
    Write-Host "Wrote $path"
}

Write-Host ''
Write-Host "Review the files, then copy '$manifestDir' to"
Write-Host "  packaging\winget\manifests\y\yaazwav\Brosshair\$Version"
Write-Host 'and open the pull request against microsoft/winget-pkgs.'
