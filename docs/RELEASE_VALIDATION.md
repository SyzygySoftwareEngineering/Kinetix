# Kinetix release validation

Status as of 6 December 2026: **release-readiness work in progress**. This document distinguishes automated checks from tests that require an isolated Windows machine.

## Release artifact checked

- Tag: `v0.1.0-beta.1`
- Installer: `Kinetix-Setup.exe`, 49,942,579 bytes
- Published installer SHA-256, from the GitHub release asset digest: `bc0651c6ace790fd7cc25e7a27314e2d622e39f7d2cc294a208da40eed2deb99`
- The website's pinned `website/src/data/release.ts` uses this tag and digest. Its installer size label of 47.6 MB is consistent with the asset size in MiB.

## Checks run on the development machine

| Check | Result | Evidence |
| --- | --- | --- |
| `dotnet test Kinetix.sln --no-restore` | Pass | 14 passed, 0 failed, 0 skipped |
| `npm run build` in `website/` | Pass | TypeScript check and Vite production build completed |
| Release asset digest vs. website digest | Pass | Both show the SHA-256 above |

These checks do not prove that the installer or mods work on a fresh Windows installation.

## Clean Windows 10 22H2 x64 gate — not run

No isolated disposable Windows 10 test machine was identified during this check. Record the VM image/build, tester, date, and exact installer hash when this gate is run. Use the published installer, not a local debug build.

| Scenario | Expected result | Actual result |
| --- | --- | --- |
| Install as a standard user | No admin prompt; Start menu shortcut, uninstaller, optional desktop shortcut | Not run |
| First launch without .NET SDK | App starts; expected setup/account state appears | Not run |
| Transparent Taskbar: enable, restart, disable | Effect applies and original taskbar appearance returns | Not run |
| Taskbar Clock Seconds: enable, restart, disable | Seconds appear and original clock state returns | Not run |
| Explorer Extensions & Hidden Files: enable, restart, disable | Selected Explorer settings apply and original values return | Not run |
| Disable Windows Tips & Suggestions: enable, restart, disable | Selected suggestions stop and original values return | Not run |
| Active Title Bar Accent: enable, restart, disable | Accent applies and original title bar state returns | Not run |
| Floating Dock: enable, restart, disable | Dock appears, survives expected restart, and removes cleanly | Not run |
| Apply failure or interruption | No false success; rollback or recovery is available | Not run |
| Safe Mode recovery | All active mods are disabled and supported values restored | Not run |
| Uninstall with active mods | User is told about or receives safe restoration; no orphaned active effects | Not run |

For each mod, capture the initial state, action, visible effect or setting value, and restored state. Record failures with logs from `%LocalAppData%\Kinetix\logs` and screenshots where useful. Do not mark this gate passed until every applicable scenario has evidence.

## Remaining release gates

- Replace the production unconfigured/simulated app update path with a real, tested release check and honest manual-install flow.
- Obtain legitimate code-signing credentials or service if signed distribution is desired. The current installer remains unsigned; no signing key is stored in this repository.
- Recheck artifact hash, website release metadata, and installer behavior for every new release.
