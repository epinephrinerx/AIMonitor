# Microsoft Store submission (owner steps)

For R-030 / ADR-0004. Partner Center actions are the owner's; nothing here signs or uploads automatically.

## 1. Identity (already in the repo)

`installer/msix/store-identity.json` holds the three Partner Center values (Product identity page):

| Field | Value |
|---|---|
| `IdentityName` | `PenguinStudio.AIMonitor` |
| `Publisher` | `CN=62D389B7-9B90-47C0-93E0-D15854DD8EED` |
| `PublisherDisplayName` | `Penguin Studio` |

Package family name `PenguinStudio.AIMonitor_cs60r2v6k4tz6`, Store ID `9PKHT3RXJT0G`, app name `AIMonitor`.
If Partner Center ever shows different values, edit the JSON before building. They are not secret.

## 2. Build the package

Needs the Windows 10/11 SDK (`makeappx.exe`, `makepri.exe`, `appcert.exe`; the Windows App Certification Kit is part of it). The script finds the SDK through the registry (`KitsRoot10`).

```powershell
.\build_installer.ps1 -SkipInstaller -Msix          # add -MakeAppxPath / -MakePriPath if the SDK is not found
```

Output in `installer_out\`: `AIMonitor_<version>_x64.msix` (unsigned, the Store signs it) and
`AIMonitor_<version>_x64.msixupload` (zip holding the .msix; this is what you upload). The version in the manifest is
`VersionPrefix` plus `.0` (for example 2.1.0.0); the Store reserves the last part. Raise `VersionPrefix` for every submission.
The stage folder `artifacts\msix\stage` holds the exact files that were packed.

## 3. Test locally

1. Turn on Developer Mode (Settings > System > For developers).
2. `.\scripts\msix-dev-install.ps1` registers `artifacts\msix\stage\AppxManifest.xml` (no certificate needed).
3. Start AIMonitor from the Start menu and check: tray icon, refresh, the ESP32 COM port, Start with Windows (Settings
   dialog, and Windows Settings > Apps > Startup), About shows "Updates come from Microsoft Store." with no update buttons.
4. Remove it: `.\scripts\msix-dev-install.ps1 -Remove`.

## 4. Windows App Certification Kit

With the package registered (step 3), in an elevated PowerShell:

```powershell
$kits = (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows Kits\Installed Roots').KitsRoot10
$full = (Get-AppxPackage -Name PenguinStudio.AIMonitor).PackageFullName
& (Join-Path $kits 'App Certification Kit\appcert.exe') test -packagefullname $full -reportoutputpath "$PWD\wack.xml"
```

Fix any failure before uploading. Partner Center certification is the final check.

## 5. Upload

Partner Center > AIMonitor > Start submission > Packages: upload the `.msixupload`. Availability: Windows 10/11 Desktop.

## 6. Store listing fields

- Name: `AIMonitor`. Category: Developer tools (or Utilities).
- Short description: "Shows how much of your Claude, OpenAI/Codex and Antigravity limits you have used, in a dashboard, a floating widget and the tray."
- Privacy policy URL: `https://github.com/epinephrinerx/AIMonitor/blob/main/Docs/PRIVACY.md`
- Support / website: `https://github.com/epinephrinerx/AIMonitor` (issues: `.../issues`).
- Age rating questionnaire: no user content, no purchases, no online interaction.
- Screenshots: dashboard, widget, settings (light and dark).
- Properties: the app reads sign-in files of other tools and starts local command-line tools; say so in the description.

## 7. Restricted capabilities: justification (Notes for certification)

The package declares two restricted capabilities, `runFullTrust` and `unvirtualizedResources`, and turns off file-system
and registry write virtualization (`desktop6:FileSystemWriteVirtualization` / `RegistryWriteVirtualization` = disabled).

`runFullTrust`:

> AIMonitor is a desktop WPF application that must run as a full-trust process. It reads (read-only) the sign-in files
> that the user's own AI command-line tools already keep in the user profile (for example ~/.claude and ~/.codex), starts
> those tools (codex, agy, opencode, ccusage) to read usage figures, and writes to a user-selected USB serial (COM) port
> or a local TCP port on 127.0.0.1 (CenterMonitor Bridge) for the optional ESP32 desk display. These actions are not possible inside an AppContainer. Nothing is sent to the
> developer. The app has no telemetry, and the Store copy never contacts GitHub or updates itself. See the privacy policy.

`unvirtualizedResources` (and write virtualization disabled):

> AIMonitor and the command-line tools it starts (codex, agy, opencode, ccusage) must read and write the user's real
> AppData locations, exactly as the same app does outside the Store. With virtualization on, a tool started by AIMonitor
> would see a private copy of AppData instead of its own sign-in state. AIMonitor keeps its own settings in
> %LOCALAPPDATA%\AIUsageMonitor.Store; they stay there after uninstall.

Confirm on the dev install (step 3) that settings appear in that folder and the tools find their own sign-ins.

## 8. After approval

Tag the release as usual; the GitHub release and Inno installer keep shipping unchanged. Store users update through the Store.
