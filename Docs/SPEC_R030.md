# SPEC R-030 — Microsoft Store channel (MSIX)

Requirement: `Requirements.md` R-030 (✅). Base: `ce9279d` (`main`, release 2.1.0). Branch `agent/claude-r030-msix`.
Coding Owner: Claude Code (Opus 5.5).

User decisions (2026-12-04): Store signs the package (no certificate of ours); the Inno Setup installer and GitHub
release continue unchanged; Store and Inno copies keep **separate** settings and history; the owner has reserved the
app name in Partner Center and submits the package; the privacy policy is written by us.

## Facts (code as of `ce9279d`)

- One WPF exe, published self-contained single-file by `win-x64-self-contained.pubxml` to `publish\win-x64\AIUsageMonitor.exe`;
  `build_installer.ps1` builds, tests, publishes, then compiles `installer\AIMonitor2.iss`. Version source: `Directory.Build.props` `VersionPrefix` (3 parts).
- Data: `App.xaml.cs:83` `%LOCALAPPDATA%\AIUsageMonitor\settings.json` + `secrets.dat` (DPAPI). Only these files are
  written by the app (plus the update download and a user-chosen log export). Provider credentials under the user
  profile (`~/.claude`, `~/.codex`, OpenCode, Antigravity) are only read.
- First launch with no settings runs the read-only legacy registry migration (ADR-0002).
- Start with Windows: `WindowsStartupRegistrar` (HKCU `Run`, value `AIUsageMonitor`) behind `IStartupRegistrar`;
  `StartupSettingsReconciler` syncs `StartWithWindows` with it at startup; Settings dialog uses it at `App.xaml.cs:425`.
- Updates: `UpdateCoordinator` (`GitHubVersionChecker` + `UpdateDownloader`) checks on every launch
  (`App.xaml.cs:247`), menu `Check for _updates…` (`MainWindow.xaml:50`), About dialog `CheckButton`.
- Single instance: per-user named mutex + pipe; a Store copy and an Inno copy therefore never run at the same time (accepted).
- All projects target `net10.0` / `net10.0-windows` (no Windows SDK projection).
- Repository is public: `https://github.com/epinephrinerx/AIMonitor`.

## Changes

| Id | Where | Requirement |
|---|---|---|
| S1 | `Application` new `IAppChannel` (`bool IsStorePackage`) + Infrastructure `PackageAppChannel` | Runtime detection, **one exe for both channels**: packaged when `GetCurrentPackageFullName` (kernel32) returns `ERROR_SUCCESS` or `ERROR_INSUFFICIENT_BUFFER`; `APPMODEL_ERROR_NO_PACKAGE` (15700) → not packaged. Computed once at startup. |
| S2 | Updates | When `IsStorePackage`: no `UpdateCoordinator` is created, no launch check, no GitHub request of any kind; menu `Check for _updates…` is collapsed; the About dialog hides `CheckButton` and its status text and shows "Updates come from Microsoft Store." Inno/portable copy: unchanged. |
| S3 | Start with Windows | New `PackagedStartupRegistrar : IStartupRegistrar` using WinRT `Windows.ApplicationModel.StartupTask` with TaskId `AIMonitorStartup` (declared in the manifest, `Enabled="false"`). State: `Enabled`, `EnabledByPolicy` → true; `Disabled`, `DisabledByUser`, `DisabledByPolicy` → false; any exception → null. `Register` → `RequestEnableAsync`; result not enabled → `InvalidOperationException` "Windows blocked start-up for AIMonitor. Turn it on in Settings › Apps › Startup." `Unregister` → `Disable()`. `executablePath`/`arguments` ignored (manifest owns the command). App picks the registrar from S1. Reconciler unchanged (its fresh-profile default still applies). |
| S4 | Target framework | Projects that need S3 (Infrastructure, Presentation.Wpf and their test projects) move to `net10.0-windows10.0.19041.0` with `SupportedOSPlatformVersion` 10.0.17763.0. `net10.0` projects unchanged. Inno copy must still run on the same Windows versions as 2.1.0. |
| S5 | Data folder | Store copy uses `%LOCALAPPDATA%\AIUsageMonitor.Store\` (new folder name so Windows' AppData redirection never reads or modifies the Inno files) and **skips the legacy registry migration** (fresh profile). Inno copy unchanged. |
| S6 | `installer\msix\` | `AppxManifest.template.xml` (tokens `$IdentityName$`, `$Publisher$`, `$PublisherDisplayName$`, `$Version$`), `store-identity.json` (the three Partner Center values; not secret, committed), `Assets\` PNGs generated once from `assets\icon.ico` (StoreLogo 50, Square44x44Logo 44 + targetsize-16/24/32/48/256 unplated, Square150x150Logo 150, Wide310x150Logo, Square310x310Logo; transparent background). Manifest: `TargetDeviceFamily Windows.Desktop` MinVersion 10.0.17763.0, `EntryPoint="Windows.FullTrustApplication"`, capability `runFullTrust`, `uap5:StartupTask` (S3), DisplayName `AIMonitor` (R-024), language `en-us`. Version = `VersionPrefix` + `.0`. |
| S7 | `build_installer.ps1 -Msix` (and `-MakeAppxPath`) | After publish: stage `artifacts\msix\stage\` (exe, README, LICENSE, THIRD-PARTY-NOTICES, Assets, generated manifest), `makeappx pack /o /h SHA256` → `installer_out\AIMonitor_<ver>_x64.msix` (unsigned), then `AIMonitor_<ver>_x64.msixupload` (zip containing the .msix). Fails with a clear message when `store-identity.json` still holds placeholders or makeappx is missing. Same output-path guards as the publish step. `-Msix` does not change the Inno step. |
| S8 | `scripts\msix-dev-install.ps1` | Local test without a certificate: `Add-AppxPackage -Register artifacts\msix\stage\AppxManifest.xml` (needs Windows Developer Mode) and `-Remove` to uninstall. |
| S9 | `Docs\PRIVACY.md` | Privacy policy (English): what is read locally, where requests go (each provider endpoint the code calls; GitHub only in the non-Store copy), what is stored and how (DPAPI), ESP32 serial content, no telemetry/ads/analytics, no data sent to the developer, contact = GitHub issues. Every claim must be checked against the code (list the endpoints found). URL for Partner Center: `https://github.com/epinephrinerx/AIMonitor/blob/main/Docs/PRIVACY.md`. |
| S10 | Docs | `Docs\adr\0004-microsoft-store-channel.md` (adds a channel; ADR-0003 stays for Inno) · `Docs\STORE_SUBMISSION.md` (owner steps: identity values, build, WACK `appcert.exe`, upload, listing fields, runFullTrust justification text) · README install section · `Docs/ARCHITECTURE.md` packaging line. |

## Out of scope

Signing, certificates, Partner Center actions, data migration between channels, MSIX for ARM64/x86, App Installer
auto-update, firmware.

## Tests the phase must have (Test Author, from this spec only)

S1 detection mapping with an injected native call (success, insufficient buffer, 15700, other error → not packaged) ·
S2 Store channel: no checker/downloader constructed or called, menu item collapsed, About shows the Store line and no
button; non-Store unchanged · S3 state mapping for all five `StartupTaskState` values via an injected task adapter,
Register enabled/not-enabled/exception, Unregister · S5 folder name and migration skipped per channel · S6 manifest
template: well-formed XML after token replacement, version 4-part ending `.0`, runFullTrust, StartupTask id matches the
code constant, every asset referenced exists with the stated pixel size · S7 script: placeholder identity → error;
(where makeappx is available) produces both files.

## Verification

Release build 0 warnings; tests per project with the CPU limit; `dotnet format --verify-no-changes`;
`scripts/verify_packages.ps1`; `python -m unittest discover -s tests/verification`; ScreenEvidence (About dialog in the
Store channel, both themes); `build_installer.ps1 -Msix`; WACK on the .msix (owner runs `appcert.exe`, needs admin);
dev install via S8 and manual check of tray, refresh, ESP32 COM and Start with Windows.
