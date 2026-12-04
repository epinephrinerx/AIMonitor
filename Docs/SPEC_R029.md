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
- The feed's reader ignores unknown reply lines (check; the `style N` line must not count as an error).

## Changes

| Id | Where | Requirement |
|---|---|---|
| P1 | `AppSettings` | `EspDisplayView` default `"quota"` (consts `EspDisplayViewQuota = "quota"`, `EspDisplayViewService = "service"`); `EspDisplayStyle` default `"gauge"` (consts `EspDisplayStyleGauge = "gauge"`, `EspDisplayStyleBar = "bar"`). `Normalize()` keeps only those exact values, else the default. Separate from `MainView`/`MeterStyle`. |
| P2 | `DisplayFrame.Build(readings, now, utcOffset, view, style)` | Writes `"style"` and `"view"` right after `"tz"`, values normalised like P1 (unknown → defaults). Old 3-argument overload removed or forwards the defaults. Line-length trimming unchanged (the two fields count toward the limit). |
| P3 | `DisplayReadingsSink` | Takes `Func<(string View, string Style)>` (current settings); keeps the last readings; new `Republish()` publishes the last readings again with the current view/style (no-op before the first readings). Frame built at send time reads the current values. |
| P4 | `App.xaml.cs` | Pass the settings accessor to the sink; on settings change, when `EspDisplayView` or `EspDisplayStyle` differ from the last applied pair, call `Republish()` so the board gets a frame on the feed's next step (well under 2 s) without waiting for a refresh. |
| P5 | new `EspDisplayWindow` (+ `EspDisplayViewModel`) | Menu `Settings › ESP32 display…` (after `_Settings…`). Modal, owner = main window. Two groups: "View" — radio buttons "By quota type (Session / Weekly / Other) · default" (`quota`) and "By service (one page per service)" (`service`); "Style" — "Gauge · default" (`gauge`) and "Bar" (`bar`). Note line under View: "By service needs ESP32 firmware with view support; older firmware keeps showing quota pages." Note under Style: "Needs ESP32 firmware with bar support." Buttons OK / Cancel / Apply: Apply and OK save through `SettingsSession` (only these two fields change); Cancel closes without saving (values applied by an earlier Apply stay). When `EspDisplayEnabled` is false a line at the top says "The ESP32 display is off — switch it on in Settings." (the window still works). Both themes; min size so nothing overlaps at 100% and 150% scale. |
| P6 | `SettingsDialog.xaml` ESP32 group | Add a link-style button "View and style…" that opens the same window (owner = settings dialog). |
| P7 | ScreenEvidence | New renders `esp-display-{theme}` (enabled, service + bar selected) and `esp-display-off-{theme}`. Every other existing render unchanged except `settings-{theme}` (new button). |
| P8 | Docs | `docs/` of this repo: add the two fields to the desktop-side protocol notes if such a file exists (do not copy the firmware spec); README/CHANGELOG line if the repo keeps one for features. |

## Out of scope

Firmware and its `docs/PROTOCOL.md`; board theme light/dark; preview of the board screen; Wi-Fi (R-023); changing
`MainView`/`MeterStyle`.

## Tests the phase must have (Test Author, from this spec only)

P1 normalisation (defaults, exact match, wrong case, null/missing) · P2 exact JSON for each of the 4 combinations, field
order (`v, now, tz, style, view, p`), unknown inputs → defaults, trimming still under `MaxLineLength` with the new fields ·
P3 `Republish` before/after readings, uses current values at build time · P4 a settings change of view or style causes
exactly one republish; unrelated setting changes cause none · P5 view model load/apply/OK/Cancel semantics, only the two
fields change, the "off" line, realized-window check of the four radio buttons and notes · P6 button opens the window ·
the feed ignores a `style N` reply line.

## Verification

Release build (0 warnings), tests per project, `dotnet format AIMonitor.sln --verify-no-changes` (main tree),
`pwsh scripts/verify_packages.ps1`, `python -m unittest discover -s tests/verification`, ScreenEvidence inspected.
Board check (criteria 2–4 of R-029) waits for the firmware session's build on COM7; until then, frames are checked
against the agreed contract only.
