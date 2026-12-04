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

## Partner Center identity (owner, 2026-12-04)

`store-identity.json` = `{"IdentityName":"PenguinStudio.AIMonitor","Publisher":"CN=62D389B7-9B90-47C0-93E0-D15854DD8EED","PublisherDisplayName":"Penguin Studio"}`.
Package family name `PenguinStudio.AIMonitor_cs60r2v6k4tz6`, Store ID `9PKHT3RXJT0G`. DisplayName `AIMonitor`.

## Coding Owner decisions after Inspector A (2026-12-04; Inspector opencode gemini-4-hydrogen high)

These supersede the rows above where they differ.

| Id | Decision |
|---|---|
| G1 (A1) | S4 also covers `win-x64-self-contained.pubxml` `<TargetFramework>` and `tools/AIMonitor.ScreenEvidence` (same TFM and `SupportedOSPlatformVersion` 10.0.17763.0). Inno build and ScreenEvidence must keep working. |
| G2 (A2) | Manifest exactly: root namespaces default `foundation/windows10`, `uap`, `uap5`, `rescap`; `IgnorableNamespaces="uap uap5 rescap"`; `Identity Name/Publisher/Version` + `ProcessorArchitecture="x64"`; `Properties` DisplayName `AIMonitor`, PublisherDisplayName, Logo `Assets\StoreLogo.png`; `TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.17763.0" MaxVersionTested="10.0.26100.0"`; `Resources/Resource Language="en-us"`; `Application Id="AIMonitor" Executable="AIUsageMonitor.exe" EntryPoint="Windows.FullTrustApplication"`; `uap:VisualElements DisplayName="AIMonitor" Description="AI usage and quota monitor" BackgroundColor="transparent" Square150x150Logo Square44x44Logo` with child `uap:DefaultTile Wide310x150Logo Square310x310Logo`; extension `uap5:StartupTask TaskId="AIMonitorStartup" Enabled="false" DisplayName="AIMonitor"` inside `uap5:Extension Category="windows.startupTask"`; capability `rescap:Capability Name="runFullTrust"`. Assets (file → px): `StoreLogo.png` 50×50 · `Square44x44Logo.png` 44×44 · `Square44x44Logo.targetsize-{16,24,32,48,256}_altform-unplated.png` n×n · `Square150x150Logo.png` 150×150 · `Wide310x150Logo.png` 310×150 (icon centred, transparent) · `Square310x310Logo.png` 310×310. Generated once by a committed script `tools/make_msix_assets.py` from `assets/icon.ico`; PNGs committed. |
| G3 (A3) | Packaging runs `makepri createconfig /cf priconfig.xml /dq en-US /o` and `makepri new /pr <stage> /cf priconfig.xml /of <stage>\resources.pri /o` before `makeappx pack`; makepri found beside makeappx or via `-MakePriPath`. |
| G4 (A4) | `store-identity.json` holds the real values above (no placeholders in the repo); the placeholder check stays for a file passed with `-IdentityPath`. WACK is run by the owner on the dev-registered package: `appcert.exe test -packagefullname <full name> -reportoutputpath <xml>` (admin). The `.msix` itself is never signed by us; Partner Center certification is the final check. |
| G5 (A5) | Seams (exact): **S1** `AIMonitor.Application.Windows.IAppChannel { bool IsStorePackage { get; } bool LaunchedByStartupTask { get; } }`; `AIMonitor.Infrastructure.Windows.PackageAppChannel(Func<int>? packageNameStatus = null, Func<bool>? startupActivation = null)` — `packageNameStatus` returns the Win32 result of `GetCurrentPackageFullName(ref len, null)`; 0 or 122 → packaged; anything else → not packaged; `LaunchedByStartupTask` is false when not packaged, otherwise `startupActivation()` (default reads `AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask`, any exception → false). **S5** `AIMonitor.Application.Settings.AppDataLocation` static: `string FolderName(bool isStorePackage)` → `"AIUsageMonitor"` / `"AIUsageMonitor.Store"`; `bool RunsLegacyMigration(bool isStorePackage)` → `!isStorePackage`. **S3** `AIMonitor.Infrastructure.Windows.PackagedStartupRegistrar(IStartupTaskHandle task)`, `public const string StartupTaskId = "AIMonitorStartup"`; `public enum PackagedStartupState { Disabled, DisabledByUser, Enabled, DisabledByPolicy, EnabledByPolicy }`; `public interface IStartupTaskHandle { Task<PackagedStartupState> GetStateAsync(); Task<PackagedStartupState> RequestEnableAsync(); void Disable(); }`; the WinRT adapter `WinRtStartupTaskHandle` is not unit-tested. **S2** see G7. **S7** packaging moves to `scripts/package-msix.ps1 -PublishDir -StageDir -OutputDir -IdentityPath -Version [-MakeAppxPath] [-MakePriPath] [-StageOnly]`; `-StageOnly` writes the stage (manifest, assets, files) and stops before makepri/makeappx; `build_installer.ps1 -Msix` calls it with the repo paths. Tests call `package-msix.ps1` on temp folders only. |
| G6 (A6) | `PackagedStartupRegistrar` runs every handle call through `Task.Run(...).GetAwaiter().GetResult()` so the UI thread never waits on a WinRT operation itself. `SettingsViewModel.SaveAsync`: when `Register`/`Unregister` throws `InvalidOperationException`, the other settings stay saved, `StartWithWindows` is set (property and session) to `GetRegistrationState() ?? false`, and `SaveFailed` is raised with the exception message (the dialog shows it and stays open, existing behaviour). Applies to both channels. |
| G7 (A7) | `AboutViewModel(IVersionChecker? versionChecker = null, bool storeChannel = false)`: with `storeChannel` it never constructs or calls a checker, `UpdateStatus` = "Updates come from Microsoft Store.", `IsUpdateCheckAvailable` = false, `CheckUpdatesCommand.CanExecute` = false. `AboutDialog`: `CheckButton` and `ReleasesButton` collapsed when `IsUpdateCheckAvailable` is false; `UpdateStatusText` stays visible. `MainWindowViewModel.IsUpdateCheckAvailable` (get/set, default true): menu item collapsed when false; `CheckForUpdatesCommand` does nothing when false. App in Store channel: no `UpdateCoordinator`, no `GitHubVersionChecker`, no launch check. |
| G8 (A8) | Store channel with no settings file: `firstLaunch = true`, save `new AppSettings()` once (no registry reads), then reconcile as today. |
| G9 (A9) | `Register` succeeds when the resulting state is `Enabled` or `EnabledByPolicy`; otherwise throws the S3 message. Login start in the Store channel starts in the tray: `IAppChannel.LaunchedByStartupTask` counts like `--tray` in the start-hidden decision. Tooltip at `SettingsDialog.xaml:56` becomes channel-neutral: "Starts AIMonitor when you sign in to Windows. You can also change this in Settings › Apps › Startup." |
| G10 (A10) | Stage `LICENSE` as `LICENSE.txt`. `.msixupload` built with `System.IO.Compression.ZipFile` (entry = the .msix file name). |
| G11 (A11) | `PRIVACY.md` also states: local CLI tools (`codex`, `agy`, `opencode`, `ccusage`) are started on the machine and use the user's own logins; temporary `%TEMP%\aimonitor-codex-*` folders are created and removed; the inactive Gemini client is not counted as a destination (state that only registered providers are contacted, and list them from `App.xaml.cs` registrations). |
| G12 (A12) | Path guards: `artifacts`, `artifacts\msix`, `artifacts\msix\stage` must be inside the repo and not reparse points before `stage` is cleaned; `installer_out\` is never cleaned. `msix-dev-install.ps1 -Remove` reads `IdentityName` from `store-identity.json` and runs `Get-AppxPackage -Name <it> \| Remove-AppxPackage`. |

## Coding Owner decisions after the Test Author's questions (2026-12-04)

| Id | Decision |
|---|---|
| G13 (G8 seam) | `AIMonitor.Application.Settings.StoreProfileInitializer.InitializeAsync(ISettingsStore store, CancellationToken ct = default) : Task<bool>` — when `!store.Exists` saves `new AppSettings()` once and returns true (first launch); otherwise saves nothing and returns false. Reads no registry. App uses it in the Store channel instead of the legacy migration. |
| G14 (G9 seam) | `TrayPolicy.IsStartHiddenRequested(IReadOnlyList<string> args, bool launchedByStartupTask) : bool` — true when any arg is `--minimized`, `--tray` or `-m`, or `launchedByStartupTask`. App passes its result to `ShouldStartHidden`. |
| G15 | `IStartupTaskHandle` and `PackagedStartupState` live in `AIMonitor.Infrastructure.Windows`. `IsRegistered()` = `GetRegistrationState() ?? false`. Placeholder marker in an identity file = any value containing `PLACEHOLDER`; `package-msix.ps1` then exits non-zero with a message containing "placeholder". `-StageDir`/`-OutputDir` passed explicitly may be any folder; the G12 repo guards apply to the default `artifacts\msix` paths used by `build_installer.ps1`. Windows SDK tools: located from `HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows Kits\Installed Roots` `KitsRoot10` + `bin\<newest>d` (this machine: `D:\Program Files\Windows Kits\10\`), overridable by `-MakeAppxPath`/`-MakePriPath`. |

## Coding Owner decisions after integration and Reviewer2 (2026-12-04)

| Id | Decision |
|---|---|
| G16 (Test Author ambiguity 7) | Any exception from `IStartupTaskHandle.RequestEnableAsync` (or `Disable`) is wrapped as `InvalidOperationException` with the S3 message (for `Disable`: "Windows could not turn off start-up for AIMonitor."), original exception as `InnerException`; G6 only reports `InvalidOperationException` to the user. |
| G17 (Reviewer2 #1, #2) | `Docs/PRIVACY.md` must describe what the code does today, not promise more: `ccusage` and the OpenCode sign-in check run whatever the provider switches say; OpenAI requests can use a key from `OPENAI_ADMIN_KEY`, `OPENAI_API_KEY` or an Admin-shaped key in Codex's auth file as well as a key saved in AIMonitor. No behaviour change in this phase. |
| G18 (Reviewer2 #3) | In `SettingsViewModel.SaveAsync`, when start-up registration fails the dialog stays open and is not treated as saved: `_saved` stays false (so Cancel still restores live previews) until a later Save succeeds; the settings written before the failure remain written. |

## Coding Owner decisions after Reviewer1 (2026-12-04; Reviewer1 Claude Fable)

| Id | Decision |
|---|---|
| G19 (R1 #1, #2, #12) | `package-msix.ps1`: an existing stage folder is cleaned only when it is empty or holds the `.msix-stage` marker; otherwise exit non-zero ("Stage folder is not empty and was not created by package-msix.ps1"). Refuse a `-StageDir` that equals, contains or lies inside `-PublishDir`, `-OutputDir` or the repo root. The marker is removed before `makepri` runs, so `resources.pri` never lists it. Missing `KitsRoot10` value falls through to the PATH lookup. Placeholder check = the exact, case-sensitive text `PLACEHOLDER` (G15), nothing wider. |
| G20 (R1 #3) | Accepted: the single-file exe grows (~82 → ~101 MB) for both channels because of the Windows SDK projection. Update the pubxml size comment; add `Microsoft.Windows.SDK.NET` and `WinRT.Runtime` (C#/WinRT, MIT) to `THIRD-PARTY-NOTICES.md`. |
| G21 (R1 #5, #11) | `StartupSettingsReconciler`: an `InvalidOperationException` from `Register` is caught and the sync step still runs, so `StartWithWindows` matches Windows after first launch. `PackagedStartupRegistrar.Unregister`: when the state after `Disable()` is still `Enabled`/`EnabledByPolicy`, throw `InvalidOperationException` "Start-up for AIMonitor is set by your organisation and cannot be turned off here." (G6 shows it). |
| G22 (R1 #9, #10) | The Store package turns off file-system write virtualization so AIMonitor and the CLIs it starts (codex, agy, opencode, ccusage) write to the user's real AppData, same as the Inno copy: manifest `Properties` gets `desktop6:FileSystemWriteVirtualization` = `disabled` and `desktop6:RegistryWriteVirtualization` = `disabled`, namespace `desktop6` added to `IgnorableNamespaces`, capability `rescap:Capability Name="unvirtualizedResources"`. `STORE_SUBMISSION.md` gives the justification text for both restricted capabilities. Data therefore stays in `%LOCALAPPDATA%\AIUsageMonitor.Store` and survives uninstall; `PRIVACY.md` says so. To be confirmed on the dev install (owner check). |
| G23 (R1 #6, #7, #8) | `STORE_SUBMISSION.md` finds `appcert.exe` under `KitsRoot10`. `msix-dev-install.ps1 -Remove` removes only packages with `IsDevelopmentMode` true. `PRIVACY.md` adds the registry reads (legacy settings key on Inno first launch, Windows theme key), the HKCU `Run` value (Inno), the Store start-up task state and the settings backup copy. |

## Out of scope

Signing, certificates, Partner Center actions, data migration between channels, MSIX for ARM64/x86, App Installer
auto-update, firmware.

## Tests the phase must have (Test Author, from this spec only)

S1 detection mapping with an injected native call (success, insufficient buffer, 15700, other error → not packaged) ·
S2 Store channel: no checker/downloader constructed or called, menu item collapsed, About shows the Store line and no
button; non-Store unchanged · S3 state mapping for all five `StartupTaskState` values via an injected task adapter,
Register enabled/not-enabled/exception, Unregister · S5 folder name and migration skipped per channel · S6 manifest
template: well-formed XML after token replacement, version 4-part ending `.0`, runFullTrust, StartupTask id matches the
code constant, every asset referenced exists with the stated pixel size · S7 `package-msix.ps1 -StageOnly` on temp
folders: placeholder identity → error, stage contains exe, `LICENSE.txt`, docs, Assets and the filled manifest; (where
makeappx is available) a full run produces both files · G6 registration failure in `SaveAsync` · G8 Store first launch ·
G9 Register with `EnabledByPolicy`, start hidden when launched by the startup task.

## Verification

Release build 0 warnings; tests per project with the CPU limit; `dotnet format --verify-no-changes`;
`scripts/verify_packages.ps1`; `python -m unittest discover -s tests/verification`; ScreenEvidence (About dialog in the
Store channel, both themes); `build_installer.ps1 -Msix`; WACK on the .msix (owner runs `appcert.exe`, needs admin);
dev install via S8 and manual check of tray, refresh, ESP32 COM and Start with Windows.
