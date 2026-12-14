# Code Signing Policy

**Status:** Brosshair binaries are currently **unsigned**. An application to the
[SignPath Foundation](https://signpath.org/) has **not been submitted yet**. This document is the
policy prepared for that application; nothing here claims that signing is already in place.

## Scope

Only artifacts built from this repository's source code by the project's own build scripts may be
signed:

| Artifact | Produced by |
|---|---|
| `Brosshair.exe` | `dotnet publish` of `src/Brosshair.App` |
| `Brosshair-Uninstall.exe` | `installer/Brosshair.Uninstall` |
| `Brosshair-Setup.exe` | `installer/Brosshair.Setup` (embeds the payload and the uninstaller) |

Third-party binaries are never re-signed by this project. The Setup embeds only the project's own
payload and uninstaller, both built from this repository.

## Signing provider

Brosshair intends to use the free open-source code signing offered by
[SignPath Foundation](https://signpath.org/). If the application is accepted, the certificate is
issued to SignPath Foundation and the private key stays in SignPath's HSM. The attribution
required by SignPath will then be published as:

> Free code signing provided by SignPath.io, certificate by SignPath Foundation

At that point the publisher shown to users is **SignPath Foundation**, not an individual
maintainer. Brosshair has not received this certificate yet.

## Build and signing process

1. Build from a clean checkout of the tagged commit.
2. `installer/build-setup.ps1` publishes the app, signs `Brosshair.exe`, packs the payload, builds
   and signs the uninstaller, builds the Setup (which embeds SHA-256 values of the signed inputs),
   signs the Setup and regenerates the `.sha256` reports.
3. Every signing request is approved manually by a designated approver.
4. The signed Setup is attached to the GitHub release together with its SHA-256 report.

The build script supports `-SignThumbprint` or `-SignPfx` for local certificates. SignPath uses
its own HSM-backed workflow instead of a local private key.

## Roles

SignPath requires explicit author, reviewer and approver roles. The repository owner is
[`@yaazwav`](https://github.com/yaazwav). The final member list, team references and approver are
**to be confirmed by the maintainers** before submitting the application; this document does not
assign roles to people who have not agreed to them.

All team members must use multi-factor authentication for GitHub and SignPath. MFA status cannot
be verified from the repository and must be confirmed by each member.

## Review and approval

- Changes from non-committers are reviewed through pull requests.
- Each release requires a manual signing approval.
- Signing is refused if the artifact was not produced by the documented build.

## Privacy

Brosshair does not include telemetry or analytics. Optional Discord Rich Presence talks only to a
local Discord IPC endpoint and is off unless the user enables it. The installer writes only to the
user's own profile (`%LOCALAPPDATA%`, `%APPDATA%` and `HKCU`) and requires no administrator rights.

The app does not transfer information to networked systems unless the user explicitly requests it
(for example, by enabling Discord Rich Presence).

## Reporting a problem with a signed binary

If a binary claiming to be signed Brosshair violates this policy, report it to the maintainers at
<https://github.com/yaazwav/Brosshair/issues> and to SignPath at <support@signpath.io>.
