# AIMonitor Privacy Policy

Last updated: 2026-12-11 · Applies to AIMonitor 2.1.0 and later, from Microsoft Store, the Inno Setup installer or the portable build.

AIMonitor is a Windows desktop app that shows how much of your AI services' usage limits you have used. It has no
server of its own. **Nothing about you or your usage is sent to the developer, and the app contains no telemetry,
analytics, advertising or crash reporting.** The source code is public at https://github.com/epinephrinerx/AIMonitor,
so every statement below can be checked.

## What the app reads on your computer

Read only, never changed. A service's own requests (next section) happen only when that service is switched on, but two
checks run whatever the switches say: AIMonitor runs `ccusage` (agent token counts) and checks OpenCode's sign-in
(`auth.json` or `opencode auth list`) on every refresh.

- Sign-in files that the tools of those services already keep in your Windows profile: Claude Code (`~/.claude`,
  `.credentials.json`, and the transcript logs under `projects`), Codex (`~/.codex`, `auth.json`), OpenCode
  (`auth.json` under its data folder, or the output of `opencode auth list`). For AGY the app only runs the `agy` program.
- Usage figures that local command-line tools print: `ccusage` (token counts from Claude and Codex logs), `agy`
  (`agy -p "/usage"`), `opencode` and `codex app-server`. AIMonitor starts them on your machine and they use your own
  logins. The `codex app-server` call runs under a temporary `%TEMP%\aimonitor-codex-*` folder that is created for the
  call and deleted when it ends; your real Codex login and settings are not touched.
- Windows serial port names (to list COM ports for the optional ESP32 display).
- Registry: on the first launch of the Inno / portable copy, the old Python version's settings key
  (`HKCU\Software\AIUsageMonitor`) is read once to import your settings (never changed or deleted); Windows' own
  theme setting is read to follow light or dark mode. The Inno / portable copy writes one `Run` value
  (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) when you turn on Start with Windows. The Store copy uses a
  Windows start-up task instead and reads its on/off state from Windows.

## Where requests go

AIMonitor makes a request only to read your own usage and quota. It uses a sign-in you already have or an Admin key you
type into AIMonitor yourself. OpenAI requests can use an Admin key saved in AIMonitor, the environment variables `OPENAI_ADMIN_KEY` or `OPENAI_API_KEY`,
or an Admin-shaped key found in Codex's `auth.json`. Only the providers registered in the app are contacted (Claude, OpenAI / Codex, AGY);
the app's inactive Gemini client is not used and contacts nothing.

| Destination | Why | Sent |
|---|---|---|
| `api.anthropic.com` (`/api/oauth/usage`) | Claude plan limits | Your Claude Code access token as a bearer credential |
| `api.anthropic.com` (`/v1/organizations/usage_report/messages`, `/v1/organizations/cost_report`) | Claude API usage and cost, only if you save an Anthropic Admin key | That Admin key |
| `api.openai.com` (`/v1/organization/usage/completions`, `/v1/organization/costs`) | OpenAI API usage and spend, only if you save an OpenAI Admin key | That Admin key |
| OpenAI / ChatGPT services, through the local `codex app-server` | Codex plan limits | Done by the Codex program with your Codex sign-in; AIMonitor passes it the access token through the program's standard input |
| Antigravity services, through the local `agy` program | AGY quota | Done by `agy` with its own sign-in |
| GitHub (`api.github.com`, `github.com`, `objects.githubusercontent.com`, `release-assets.githubusercontent.com`) | Looking for a newer release and downloading its installer after you agree | A read-only request with no account data. **Only the Inno Setup / portable copy. The Microsoft Store copy never contacts GitHub.** |

The local tools above (`codex`, `agy`, `opencode`, `ccusage`) make their own network connections under their own
privacy terms. For example `ccusage` may fetch public model price lists. AIMonitor does not control or see that.

## What AIMonitor stores

- `settings.json` (your choices: theme, refresh interval, which services are on, window sizes, budgets, ESP32 port,
  etc.) and `secrets.dat` in `%LOCALAPPDATA%\AIUsageMonitor` (Inno / portable copy) or
  `%LOCALAPPDATA%\AIUsageMonitor.Store` (Microsoft Store copy). The Store copy keeps its own separate settings and
  history from the Inno copy.
- An Admin key you type into the Connect dialog is encrypted with Windows DPAPI
  for your Windows account (`secrets.dat`); it is never written in plain text and not shown again.
- A downloaded installer, in `%TEMP%\AIUsageMonitor-update`, only in the Inno / portable copy and only after you choose to update.
- A usage report file only where you choose to save one (Save to Log).

- If `settings.json` cannot be read, a copy of it is kept beside it as `settings.json.bak` before a fresh file is written.

The Store copy writes to the real `%LOCALAPPDATA%\AIUsageMonitor.Store` (the package turns off AppData virtualization),
so this folder stays after you uninstall; delete it yourself to remove the data.

Usage figures are held in memory and shown; they are not uploaded anywhere. Uninstalling the app removes the program;
delete the folder above to remove your settings.

## ESP32 desk display (optional, off by default)

If you switch it on and pick a COM port, AIMonitor writes one text line at a time to that port: service names, window
names, percentages, severity, reset times and stale, error or lock status. Never your account, e-mail or credentials.
In both the installer and Microsoft Store copies, choosing CenterMonitor Bridge sends the same lines over TCP to
127.0.0.1 on the chosen port (this PC only, never the network, with no TLS or login).

## Children, sharing and selling

AIMonitor is not directed to children. It does not sell, share or give your data to anyone, because the developer
never receives it.

## Contact and changes

Questions or requests: open an issue at https://github.com/epinephrinerx/AIMonitor/issues. Changes to this policy are
published in this file with a new date.
