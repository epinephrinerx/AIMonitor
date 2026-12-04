# SPEC R-029 — ESP32 display window: view and style for the board (desktop side)

Requirement: `Requirements.md` R-029 (✅). Base: `bdec097` on `agent/claude-r026-r029`. Phase 3 of 3. Coding Owner: Claude Code (Opus 5.5).

Scope decision (user, 2026-12-04): this repo does the desktop side only. The firmware belongs to the
`D:\Dev\ESP32\AIMonitor` session: `style` is its R-003 (phase 2), `view` is its R-004 (phase 3). This repo never edits
that folder. Field contract agreed with that session (its `docs/specs/PHASE2.md` §1.1, 2, 5, 6 is the source; draft until
it confirms after its Inspector A):

- top-level optional `"style"`: `"gauge"` | `"bar"`; exact, case-sensitive. Board: omitted keeps its stored value, anything else → gauge.
- top-level optional `"view"`: `"quota"` | `"service"`; same rules (anything else → quota). Boards without R-004 ignore it.
- protocol stays `"v":1`. The board may answer an extra line `style N` after `ok`; the PC ignores it.
- send both in every frame, heartbeats included.

## Facts (code as of `bdec097`)

- `DisplayFrame.Build(readings, now, utcOffset)` writes `{"v":1,"now":…,"tz":…,"p":[…]}` (Utf8JsonWriter); trims windows
  to stay under `MaxLineLength`.
- `DisplayReadingsSink.UpdateReadings` publishes `now => DisplayFrame.Build(snapshot, now, offset)` to `DisplayFeed`; the
  feed sends a newly published frame on its next step and resends the latest every 30 s.
- `App.xaml.cs` builds the feed and sink (line ~191) and reconfigures the feed on settings change (~305).
- Settings: `EspDisplayEnabled`, `EspDisplayPort`; group `EspDisplayGroup` in `SettingsDialog.xaml`; main menu `_Settings`.
- `DisplayFeed` only reads replies while probing (`ping` → up to `MaxProbeLines` lines until `pong aimonitor-cyd 1`, other lines skipped); frames are written without reading. The board may print `ok`, `style N`, `rotation N` or `hello aimonitor-cyd 1` at any time.

## Changes

| Id | Where | Requirement |
|---|---|---|
| P1 | `AppSettings` | `EspDisplayView` and `EspDisplayStyle`, both default `""` = **not chosen yet** (consts `EspDisplayViewQuota = "quota"`, `EspDisplayViewService = "service"`, `EspDisplayStyleGauge = "gauge"`, `EspDisplayStyleBar = "bar"`). `Normalize()` keeps only those exact values, anything else (wrong case, null, unknown) → `""`. Separate from `MainView`/`MeterStyle`. |
| P2 | `DisplayFrame.Build(readings, now, utcOffset, view, style)` | After `"tz"` writes `"style"` then `"view"`, each **only when** its value is one of the exact P1 values; when `""`/unknown the field is **omitted** (never `null`) so the board keeps what it remembers (firmware contract). The 3-argument overload forwards `""`, `""` (frame byte-identical to today). Line-length trimming unchanged (present fields count toward the limit). |
| P3 | `DisplayReadingsSink` | Takes `Func<(string View, string Style)>` (current settings); keeps the last readings; new `Republish()` publishes the last readings again with the current view/style (no-op before the first readings). Frame built at send time reads the current values. |
| P4 | `App.xaml.cs` | Pass the settings accessor to the sink; on settings change, when `EspDisplayView` or `EspDisplayStyle` differ from the last applied pair, call `Republish()` so the board gets a frame on the feed's next step (well under 2 s) without waiting for a refresh. |
| P5 | new `EspDisplayWindow` (+ `EspDisplayViewModel`) | Menu `Settings › ESP32 display…` (after `_Settings…`). Modal, owner = main window. Two groups: "View" — radio buttons "Keep the board's choice" (`""`, selected while not chosen), "By quota type (Session / Weekly / Other)" (`quota`) and "By service (one page per service)" (`service`); "Style" — "Keep the board's choice" (`""`), "Gauge" (`gauge`) and "Bar" (`bar`). Note line under View: "By service needs ESP32 firmware with view support; older firmware keeps showing quota pages." Note under Style: "Needs ESP32 firmware with bar support." Buttons OK / Cancel / Apply: Apply and OK save through `SettingsSession` (only these two fields change); Cancel closes without saving (values applied by an earlier Apply stay). When `EspDisplayEnabled` is false a line at the top says "The ESP32 display is off — switch it on in Settings." (the window still works). Both themes; min size so nothing overlaps at 100% and 150% scale. |
| P6 | `SettingsDialog.xaml` ESP32 group | Add a link-style button "View and style…" that opens the same window (owner = settings dialog). |
| P7 | ScreenEvidence | New renders `esp-display-{theme}` (enabled, service + bar selected) and `esp-display-off-{theme}`. Every other existing render unchanged except `settings-{theme}` (new button). |
| P8 | Docs | `docs/` of this repo: add the two fields to the desktop-side protocol notes if such a file exists (do not copy the firmware spec); README/CHANGELOG line if the repo keeps one for features. |

## Contract update from the firmware session (2026-12-04, its PHASE2.md §6 after its Inspector A round 1; not final)

- Omitted field = board keeps its stored value; any other value incl. `null` = gauge (view: quota). So the PC omits a field
  the user has never chosen (P1 `""`, P2 omit) and never sends `null`.
- Replies are not one-per-frame: after `ok` the board may print `style N`; it prints `rotation N` on rotate and
  `hello aimonitor-cyd 1` on boot. The probe must skip every unknown line.
- `view` is not yet specified by the firmware (its R-004, phase 3); sending it is harmless (ignored).

## Coding Owner decisions after Inspector A (2026-12-04; Inspector opencode gemini-4-hydrogen high, standing in for Codex)

| Id | Decision |
|---|---|
| F1 (A1, A4) | Replaces P3/P4 wiring. `DisplayReadingsSink(DisplayFeed feed, Func<DateTimeOffset, TimeSpan>? utcOffset = null, string? view = null, string? style = null)` — the 2-argument call stays valid; the initial pair is the startup settings (App passes `Current.EspDisplayView/Style`). New `public bool ApplyChoice(string? view, string? style)`: normalises (F8), returns false and does nothing when the pair equals the stored one; otherwise stores it and, if readings were ever received, publishes the last readings again with the new pair and returns true. `UpdateReadings` builds frames with the stored pair. `UpdateReadings([])` counts as received readings. App calls `ApplyChoice` from its settings-changed handler on every change (the sink decides). All calls run on the UI thread (App already dispatches settings changes there); the sink keeps the last readings in a field read by the frame lambda at build time. `Republish()` is not added. |
| F2 (A2) | Six radio buttons (three per group); tests check all six. |
| F3 (A3) | The "off" line reads `SettingsSession.Current.EspDisplayEnabled` when the window opens; collapsed when true. Apply and OK are enabled except while saving; while saving all three buttons are disabled and closing is blocked. A failed save shows "Could not save: <message>" in the window and keeps it open (same idea as `SettingsDialog`). Esc / title-bar X = Cancel; Enter = OK (`IsDefault`). |
| F4 (A5) | `""` = "Keep the board's choice" supersedes the earlier "default quota/gauge" wording; recorded in `Requirements.md` R-029. |
| F5 (A6) | P8 = update `README.md` (ESP32 section) and `Docs/ARCHITECTURE.md` §ESP32 desk display only. No new protocol or changelog file. |
| F6 (A7) | Window: `SizeToContent="WidthAndHeight"`, `ResizeMode="NoResize"`, `MinWidth="380"`, `WindowStartupLocation="CenterOwner"`. Menu item `ESP32 _display…` directly after `_Settings…` (no separator). P6 button sits under the port ComboBox, before the existing note. `esp-display-off-{theme}`: both groups on "Keep the board's choice". ScreenEvidence stays 96 DPI. |
| F7 (A8) | `DisplayFrame.Build(..., string? view, string? style)`; `null`, wrong case, padded (`"bar "`) or unknown → field omitted. Same normalisation as `AppSettings.Normalize()` (shared helper, exact ordinal match). |

## Coding Owner decisions after tests and review (2026-12-04)

| Id | Decision |
|---|---|
| F9 | Tests cancel through `EspDisplayViewModel.CancelCommand` (no `Cancel()` method). |
| F10 | The main-menu path follows the existing `_Settings…` pattern (`OpenEspDisplayCommand` → `RequestOpenEspDisplay` → `App.OpenEspDisplayWindow(this)`); the test checks the event, the owner is checked by review. |
| F11 | A submenu `MenuItem` click runs after render: tests pump the dispatcher once after `Click`. |
| F12 (Reviewer1 #1) | Saving only `EspDisplayView`/`EspDisplayStyle` must not re-run the live appearance apply: `App.OnSettingsChanged` calls `_liveSettingsApplier.Apply` only when some other setting changed compared with the previous settings (`ApplyChoice` is still called every time). Otherwise Apply in the ESP32 window, opened from Settings, reverts the dialog's unsaved preview. |
| F13 (Reviewer1 #2) | `EspDisplayViewModel(SettingsSession session, bool? displayEnabled = null)`: when opened from the Settings dialog it passes the dialog's current (unsaved) `EspDisplayEnabled`; `IsDisplayOff = !(displayEnabled ?? session.Current.EspDisplayEnabled)`. The main-menu path passes nothing. Supersedes the source named in F3 for that entry point. |
| F14 (Inspector B, M12b) | `ApplyChoice` before any readings stores the pair, publishes nothing and returns true when the pair changed; the next `UpdateReadings` uses it. |

## Out of scope

Firmware and its `docs/PROTOCOL.md`; board theme light/dark; preview of the board screen; Wi-Fi (R-023); changing
`MainView`/`MeterStyle`.

## Tests the phase must have (Test Author, from this spec only)

P1 normalisation (default `""`, exact match, wrong case, null/missing) · P2 exact JSON for each combination incl. omitted fields (9 = 3×3), field
order (`v, now, tz, style, view, p`), unknown inputs → omitted, never `null`, 3-argument overload byte-identical to today, trimming still under `MaxLineLength` with the new fields ·
P3 `Republish` before/after readings, uses current values at build time · P4 a settings change of view or style causes
exactly one republish; unrelated setting changes cause none · P5 view model load/apply/OK/Cancel semantics, only the two
fields change, the "off" line, realized-window check of the four radio buttons and notes · P6 button opens the window ·
the probe skips `ok`, `style 1`, `rotation 2`, `hello aimonitor-cyd 1` before the pong.

## Verification

Release build (0 warnings), tests per project, `dotnet format AIMonitor.sln --verify-no-changes` (main tree),
`pwsh scripts/verify_packages.ps1`, `python -m unittest discover -s tests/verification`, ScreenEvidence inspected.
Board check (criteria 2–4 of R-029) waits for the firmware session's build on COM7; until then, frames are checked
against the agreed contract only.
