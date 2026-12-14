# Winget packaging

Windows Package Manager (`winget`) installs Brosshair from a trusted local client instead of a
browser download, so users never hit the Chrome "keep anyway" prompt or the SmartScreen
"Unknown publisher" wall. This is the no-cost way to make installation friction-free.

The manifests in `manifests/` describe the `v1.0.0` release:

| File | Purpose |
|---|---|
| `yaazwav.Brosshair.yaml` | Version manifest |
| `yaazwav.Brosshair.installer.yaml` | Installer URL, SHA256 and silent switches (`/S /NOLAUNCH`) |
| `yaazwav.Brosshair.locale.en-US.yaml` | Store listing text |

## Submitting to the winget repository

1. Fork [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs).
2. Copy `manifests/y/yaazwav/Brosshair/1.0.0/` into the fork at the same path.
3. Open a pull request. The validation pipeline checks the URL, the SHA256 and the silent
   install/uninstall.

Once merged, users install with:

```powershell
winget install yaazwav.Brosshair
winget uninstall yaazwav.Brosshair
```

For every new release, add a new version folder with the new URL and hash. The hash can be
computed with:

```powershell
Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256
```

The active `manifests/.../1.0.0/` entry is intentionally kept consistent with the asset that is
actually published (`InstallerSha256: E9FA…`, verified by downloading the v1.0.0 Setup). The
newly built Setup has a different hash and must not be written into the active manifest before
its URL exists.

## Preparing the next release manifest

Run this only after the new Setup is uploaded to a GitHub release:

```powershell
.\packaging\winget\prepare-release.ps1 `
    -Version 1.0.1 `
    -SetupPath .\artifacts\setup\Brosshair-Setup.exe `
    -InstallerUrl https://github.com/yaazwav/Brosshair/releases/download/v1.0.1/Brosshair-Setup.exe
```

The script validates that the version appears in the URL, hashes the actual Setup, checks that
the URL is reachable, and writes a ready-to-copy manifest folder under
`packaging/winget/pending/` (never directly into `manifests/`). Copy it to
`manifests/y/yaazwav/Brosshair/<version>/` and open the pull request.

`wingetcreate update yaazwav.Brosshair --version <version> --urls <setup-url>` automates this.

## Other zero-cost trust improvements

- **Code signing:** [SignPath Foundation](https://signpath.org/) signs open-source projects for
  free. Once approved, sign `Brosshair-Setup.exe`, `Brosshair-Uninstall.exe` and `Brosshair.exe`
  in CI before publishing. The build script can be extended with a `signtool` step.
- **False-positive reports** (an unsigned installer that extracts an embedded payload often
  trips one ML engine):
  - Microsoft SmartScreen/WDSI: <https://www.microsoft.com/wdsi/filesubmission>
  - Google Safe Browsing (Chrome download warning):
    <https://safebrowsing.google.com/safebrowsing/report_error/>
  - VirusTotal: open the file report, click the flagging vendor and report a false positive.
