# AIMonitor

A native Windows desktop monitor for AI usage quota: Claude, OpenAI / Codex and AGY in one window.
Version 2.0 is a rewrite of the Python 1.3.3 application in C# / WPF (.NET 10).
Core automated checks pass; final screen and upgrade acceptance is tracked in
[`Docs/PARITY_ACCEPTANCE.md`](Docs/PARITY_ACCEPTANCE.md).

Two shapes in one app: a **dashboard** with a tab per service, and a compact **desk widget** (at most 300 × 300) that can
stay on top and go translucent. It also lives in the system tray, where the icon shows your five-hour window as a
filled tile with the percentage written across it.

## Installing

Run `AIUsageMonitor Setup 2.0.0.exe` (installs per user, no administrator rights needed), or run `AIUsageMonitor 2.0.0.exe` directly without installing. The first launch
imports the settings of a Python 1.3.x install if there is one; nothing in the old registry keys is deleted.
The installer uses the Python 1.3.3 product identity for in-place upgrades. An experimental 2.0 installation
made with the former separate product identity needs a separate migration check before release.

### Microsoft Store

AIMonitor is also published in the Microsoft Store (MSIX). The Store copy updates through the Store, keeps its own
settings and history separate from the installer copy, and never contacts GitHub. Build it with
`.\build_installer.ps1 -SkipInstaller -Msix` (needs the Windows SDK); the owner steps are in `Docs/STORE_SUBMISSION.md`
and the privacy policy is `Docs/PRIVACY.md`.

## What each service can report

| Service | Source | Shows |
|---|---|---|
| Claude | Your existing Claude Code login (read-only) and local transcripts | Session and weekly windows, usage per day by model and project, equivalent API value |
| OpenAI / Codex | Your Codex ChatGPT login (read-only), or an optional Admin API key | Codex quota windows, optional API spend against a monthly budget |
| AGY | Your existing Antigravity CLI sign-in; `agy -p "/usage" --output-format json` | Shared Gemini and Claude/GPT model-pool quotas for 5-hour and weekly windows, used percentage and reset time |

AGY replaces the former Gemini Cloud Monitoring connection. Install/sign in to AGY through its own
client, ensure `agy.exe` is available on PATH, then Refresh in AIMonitor. AGY needs no API key,
service-account file or Google Cloud project in this app. Old saved Gemini credentials are retained
but are not used. AGY quota pools are separate from standalone Claude/Codex subscriptions; AGY
usage does not supply the app's token, cost or daily-history charts.

Nothing is invented: when a service reports no percentage, the app shows a dash rather than a guess. The app never
writes to another tool's credentials and never sends your usage anywhere.

## Using it

- **Dashboard**: metric, range and refresh interval selectors; severity words on every gauge ("✓ Normal", "⚠ High");
  reset countdowns; a stacked usage chart per day with By model and By project breakdowns.
- **Widget**: Ctrl+W or the Widget button. Right-click for Expand, Refresh, Show (which service), Always on top and
  Opacity. Double-click to expand again.
- **Tray**: double-click to reopen; right-click lists every quota window with a live countdown.
- **Settings**: theme, default window size, start with Windows, minimise to tray, per-service monitoring.
- **Keyboard**: F5 refresh, Ctrl+W widget, Ctrl+L usage log, Ctrl+P print report, Ctrl+Q exit, F1 this readme.
- **ESP32 desk display** (optional, off by default): Settings > ESP32 desk display sends the tray's quota readings
  over USB serial or to the CenterMonitor Bridge on 127.0.0.1 (Settings > ESP32 desk display > Connection; default port 7782). Only service and window names,
  percentages, severity and reset times are sent. Settings > ESP32 display... (or "View and style..." in the ESP32 group
  of Settings) chooses what the board shows (by quota type or by service) and how it draws meters (gauge or bar); a
  choice you never made is not sent, so the board keeps its own. By service and bar need matching board firmware.

## Credential handling

Keys you save in the app are sealed with Windows DPAPI for your user account. Existing logins of other tools are only
ever read.

## Building

```
dotnet build AIMonitor.sln
dotnet test AIMonitor.sln --no-build
.\build_installer.ps1
```

`build_installer.ps1` builds, tests, publishes a self-contained win-x64 build and compiles the Inno Setup installer
(Inno Setup 6 required).

Use `-IsccPath <path-to-ISCC.exe>` to select a portable compiler, or `-SkipInstaller` to build only the
self-contained executable. Version numbers come from `Directory.Build.props`; the script also creates
the versioned portable filename. See [`Docs/TESTING.md`](Docs/TESTING.md) for reproducible verification
and synthetic screen evidence commands.

## Licence

GPL-3.0-or-later. See `LICENSE` and `THIRD-PARTY-NOTICES.md`.
