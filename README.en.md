<p align="center"><img src="docs/branding/brosshair.png" width="84" alt="Brosshair logo"></p>

<h1 align="center">Brosshair</h1>

<p align="center">
  <a href="README.md">Türkçe</a> ·
  <b>English</b>
</p>

<p align="center"><b>A focused crosshair studio and click-through desktop overlay for Windows.</b><br>
A transparent crosshair that always stays on top of your games; live preview, presets and fine tuning.<br>
Windows 10/11 x64. No account, cloud or telemetry.</p>

<p align="center">
  <a href="https://github.com/yaazwav/Brosshair/releases"><b>Download</b></a> ·
  <a href="#quick-start"><b>Quick start</b></a> ·
  <a href="#screenshots"><b>Screenshots</b></a>
</p>

<p align="center">
  <a href="https://github.com/yaazwav/Brosshair/actions/workflows/ci.yml"><img src="https://github.com/yaazwav/Brosshair/actions/workflows/ci.yml/badge.svg" alt="CI status"></a>
  <a href="https://github.com/yaazwav/Brosshair/releases"><img src="https://img.shields.io/github/v/release/yaazwav/Brosshair?label=release" alt="Latest release"></a>
  <a href="#system-requirements"><img src="https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4" alt="Windows 10/11 x64"></a>
  <a href="https://dotnet.microsoft.com/download/dotnet/10.0"><img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-3DA639" alt="MIT license"></a>
</p>

<p align="center"><img src="docs/screenshots/home-dark.png" width="900" alt="Brosshair Home: active crosshair, overlay state and recent presets"><br>
<sub>Home: active crosshair, overlay state and recent presets.</sub></p>

Brosshair has two parts: a **transparent overlay** drawn on top of your games and a **desktop studio** where you control it. The overlay always stays on top, passes mouse clicks through to the game and never steals focus. Start from a preset or fine-tune every line, color and gap in the editor with a live preview.

## What you can do

| Use it for | What it gives you |
|---|---|
| **Desktop overlay** | Click-through, always-on-top crosshair that never steals focus; monitor selection and Per-Monitor v2 DPI support |
| **Crosshair editing** | Left/right/top/bottom lines, center dot, circle and square frame; length, thickness, gap, color, opacity, rotation and X/Y offset |
| **Presets** | Category filters, favorites, recents and `BRX1` share codes for import/export |
| **Control** | Global hotkeys (default `Ctrl+Alt+F8` overlay, `Ctrl+Alt+F9` hide) and a system tray menu |
| **Connection** | Optional Discord Rich Presence over local Discord IPC only; no game data is shared |
| **Appearance** | Fluent-based light/dark themes, Windows Mica backdrop and a customizable accent color |

## Download

Both options contain the same application; only the installation method differs.

| Option | When to use it |
|---|---|
| **[Brosshair Setup.exe](https://github.com/yaazwav/Brosshair/releases/download/v1.1.0/Brosshair-Setup.exe)** | **Easy installation.** Creates shortcuts, adds Brosshair to Windows "Installed apps" and can be removed from there or with its own uninstaller. No administrator rights required. |
| **[Portable ZIP](https://github.com/yaazwav/Brosshair/releases/download/v1.1.0/Brosshair-Windows-x64.zip)** | **No-install use.** Extract the ZIP into a folder and run `Brosshair.exe`. Deleting the folder removes it. |

> **Security notice:** On VirusTotal, 66 of 67 engines reported no detection; the only flag is Trapmine's machine-learning `Malicious.moderate.ml.score`, which we assess as a **likely false positive** based on the available evidence. The file is not digitally signed, so Windows SmartScreen may warn you. Verify the SHA-256 of the downloaded file against the accompanying `.sha256` file. Details: [docs/release/WEBSITE-SECURITY-NOTICE.md](docs/release/WEBSITE-SECURITY-NOTICE.md).

A `.sha256` checksum accompanies each file. To verify:

```powershell
Get-FileHash .\Brosshair-Setup.exe -Algorithm SHA256
```

Before running anything, the Setup also verifies its embedded payload and uninstaller with SHA-256; a modified file stops the installation with a security error.

Because the binaries are not code-signed yet, Windows SmartScreen may show an "Unknown publisher" warning on first launch; choose "More info" → "Run anyway" to continue. Signing options and the process are documented in [`installer/SIGNING.md`](installer/SIGNING.md).

## Code signing policy

Brosshair binaries are currently unsigned. An application to the [SignPath Foundation](https://signpath.org/) for free open-source code signing is planned once eligibility is confirmed; it has not been submitted yet. Policy and status: [docs/release/CODE-SIGNING-POLICY.md](docs/release/CODE-SIGNING-POLICY.md).

## Quick start

1. **Download:** pick one of the two options above.
2. **Open:** run Setup.exe, or extract the ZIP and start `Brosshair.exe`.
3. **Pick:** choose a crosshair from the Library or build your own in the Editor.
4. **Tune:** select the monitor and fine position on the Overlay tab, then turn the overlay on.
5. **Play:** toggle the overlay (`Ctrl+Alt+F8`) or hide it temporarily (`Ctrl+Alt+F9`).

Your settings are saved automatically, so the next launch picks up where you left off.

## Screenshots

| Library | Editor |
|---|---|
| ![Presets, categories and selected crosshair preview](docs/screenshots/library-dark.png) | ![Live preview and fine-tuning controls](docs/screenshots/editor-dark.png) |
| **Settings** | **Appearance (light theme)** |
| ![Tabbed settings: general, overlay, shortcuts, connection, data](docs/screenshots/settings-dark.png) | ![Theme, accent color and accessibility options](docs/screenshots/appearance-light.png) |

And the Home page in the light theme: ![Home in the light theme](docs/screenshots/home-light.png)

## System requirements

| | |
|---|---|
| **Operating system** | Windows 10 or Windows 11, 64-bit |
| **Download size** | Setup.exe ≈ 65 MB · Portable ZIP ≈ 65 MB |
| **Disk space** | ≈ 155 MB after installation |
| **Runtime** | Nothing to install: the app carries .NET with it (self-contained) |
| **Development** | .NET 10 SDK |
| **Optional** | Discord desktop app (for Rich Presence) |

## Uninstall

- **Installed with Setup:** Windows Settings → Apps → Installed apps → **Brosshair** → **Uninstall**. The uninstaller keeps your settings, presets and backups by default; you can also choose to remove that data.
- **Portable build:** delete the application folder. To remove settings too, delete `%APPDATA%\Brosshair`.

## Privacy

Brosshair collects no telemetry and needs no account. Optional Discord Rich Presence talks only to the local Discord client; it shares just the active crosshair name and overlay state. Settings, presets and logs stay on this computer under `%APPDATA%\Brosshair`.

## Development

Build and test from source:

```powershell
git clone https://github.com/yaazwav/Brosshair.git
cd Brosshair
dotnet build Brosshair.slnx
dotnet test Brosshair.slnx
dotnet run --project src/Brosshair.App/Brosshair.App.csproj
```

Build Setup.exe:

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-setup.ps1
```

Project layout:

| Folder | Contents |
|---|---|
| `src/Brosshair.App` | WPF UI, MVVM, themes and services |
| `src/Brosshair.Core` | Models, geometry, preset and Discord protocol logic |
| `src/Brosshair.Infrastructure` | Storage, settings/preset repositories, logging, Discord RPC |
| `src/Brosshair.Overlay` | Transparent overlay window and crosshair rendering |
| `installer` | Fluent Setup.exe and uninstaller |
| `tests` | Core, infrastructure and XAML resource tests |

## Contributing

Use GitHub issues for bug reports and suggestions. Before opening a pull request, make sure the build and tests pass:

```powershell
dotnet build Brosshair.slnx
dotnet test Brosshair.slnx
```

## License

[MIT](LICENSE)
