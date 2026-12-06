# Kinetix

Kinetix is a Windows 10 customization app built with WPF and .NET 10. It provides a catalog of built-in mods, shows what each mod changes, and keeps records needed to undo supported changes.

The app is still a beta. The download queue is simulated, app updates need a release source, and GitHub sign-in needs a public OAuth client ID with device flow enabled. Local accounts, ratings, and reports are stored on this computer.

## Download

Download the Windows installer from the [latest GitHub release](https://github.com/SyzygySoftwareEngineering/Kinetix/releases/latest). The supported target is 64-bit Windows 10 version 22H2. Setup installs for the current user without an administrator prompt. It adds a Start menu shortcut and an uninstaller; the desktop shortcut is optional.

This beta installer is not code-signed yet. Verify that downloads come from this repository. In-app updates are not configured, so new versions must be installed manually.

## Build

On Windows with the .NET 10 SDK:

```powershell
dotnet build Kinetix.sln
dotnet test Kinetix.sln
dotnet publish src/Kinetix.App/Kinetix.App.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
```

The published app is `publish/win-x64/Kinetix.exe`. Build output is not tracked in Git.

To build the setup program, install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build-installer.ps1`. The result and its SHA-256 checksum are written to `artifacts/installer`.

## Project layout

- `src/Kinetix.App` — WPF interface and startup flow
- `src/Kinetix.Core` — models, interfaces, and validation
- `src/Kinetix.Infrastructure` — local storage and Windows integrations
- `tests/Kinetix.Tests` — behavior and recovery tests
- `docs/mockups` — website design concepts; these are images, not implemented pages
- `docs/ANTIGRAVITY_WEBSITE_PROMPT.md` — website design and implementation brief
- `installer` and `scripts` — repeatable Windows setup build

## Current limits

The built-in mods affect Windows settings and should be tested on a machine where changes can be restored. Kinetix records original values and attempts rollback when an operation fails. Abrupt termination and every Windows configuration have not been exhaustively tested.
