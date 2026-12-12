# SPEC R-032 — radio groups without GroupName

Requirement: `Requirements.md` R-032. Cause and fix pattern: `Docs/SPEC_R031.md` R11.

## Background
WPF scopes a `RadioButton.GroupName` group by the element's PresentationSource root. That root is null both for a
window not yet shown and for a window closed but not yet garbage-collected, so radios of two such windows share one
static group. With TwoWay `IsChecked` bindings, checking a radio in a newly created window unchecks the same-named radio
in the old window, and WPF then checks another radio of the old window; that writes into the old view model and, through
the shared group, can uncheck the new window's radio and change the new view model.
In R-031 this made a reopened Settings dialog switch itself to bridge mode in 9 of 10 test runs.

## S1 — scope (exactly these radios)
| Window | Radios | GroupName today | Bindings |
|---|---|---|---|
| `SettingsDialog.xaml` | `WidgetPagesByServiceRadio`, `WidgetPagesByQuotaRadio` | `WidgetPages` | `WidgetPagesByService`, `WidgetPagesByQuota` (SettingsViewModel; previews live, R-025) |
| `EspDisplayWindow.xaml` | `ViewKeepRadio`, `ViewQuotaRadio`, `ViewServiceRadio` | `EspView` | `IsViewKeep`, `IsViewQuota`, `IsViewService` (EspDisplayViewModel) |
| `EspDisplayWindow.xaml` | `StyleKeepRadio`, `StyleGaugeRadio`, `StyleBarRadio` | `EspStyle` | `IsStyleKeep`, `IsStyleGauge`, `IsStyleBar` |

## S2 — change
Remove the `GroupName` attribute from the eight radios above. Each group must be the only set of RadioButtons that are
direct children of one parent panel; if a parent panel holds radios of two groups or another RadioButton, wrap each group
in its own `StackPanel` with no other change to layout (same margins, order, texts, styles, names, bindings).
No other change in XAML, view models or code-behind. No new `GroupName` anywhere in `src/**/*.xaml`.

## S3 — tests (Test Author; tests only)
1. For each of the three groups: every radio has an empty `GroupName`; all radios of the group share one parent; that
   parent has no RadioButton children outside the group. No `GroupName=` in any `src/**/*.xaml` (read the files from the
   repository, as existing XAML tests do).
2. Each group still behaves as one group: checking one radio unchecks the others of the same group, in a shown window.
3. Regression, per window (no forced GC; `GC.KeepAlive(first)` at the end):
   - Settings: dialog 1 with WidgetPages = by quota created, shown offscreen and closed; dialog 2 with by service created
     and shown → dialog 2 shows "One service per page" checked and its view model stays by service; view model 1 stays
     by quota.
   - ESP32 window: window 1 with view = service and style = bar created, shown offscreen and closed; window 2 with view
     = quota and style = gauge → window 2 shows those checked and its view model keeps them; view model 1 keeps service/bar.
   These regression tests must fail on the current code before the fix is merged (Test Author runs them once against
   the unfixed branch and reports the result; if one does not fail, say so — it still stays as a guard).
4. Existing tests that assert `GroupName="WidgetPages"`, `"EspView"` or `"EspStyle"` (if any) change to the new rule.

## S4 — not in scope
Texts, order, look, view-model logic, R-031 radios, other windows.

## Inspector A resolutions (2026-12-12) — override S1–S3 where they differ
- **R1 (A-01, A-02).** Both regression tests: create window 2, show it offscreen, assert by control name (S1 names),
  close window 2 in `finally`, `GC.KeepAlive(first)` at the end. Also assert window 1's previously checked radios
  (`WidgetPagesByQuotaRadio`; `ViewServiceRadio`, `StyleBarRadio`) are still checked after window 2 is shown, and the
  non-selected radios of window 2 are unchecked.
- **R2 (A-03).** Checked on 2026-12-12: the eight S1 radios are the only `GroupName` attributes in `src/**/*.xaml`
  (bin/ and obj/ excluded). After the fix there are none; the S3.1 file check scans `src/**/*.xaml` excluding bin/obj.
  If another occurrence appears, stop and report to the Coding Owner.
- **R3 (A-04).** "Parent" means the logical parent (`FrameworkElement.Parent`); "children" means the parent panel's
  direct `Panel.Children`. Radios of other groups may be in nested panels.
- **R4 (A-05).** A wrapper `StackPanel`, if needed, takes the attached layout properties (Grid.Row/Column, DockPanel.Dock)
  and margin the radios' block had and the same orientation; radios keep their own margins, order, styles, names, bindings.
- **R5 (A-06).** S3.2 drives selection with `radio.IsChecked = true` in a shown offscreen window, for each radio of each
  group, and asserts the other radios of that group become false while the checked radio of every other group in the same
  window (ESP32: View vs Style; Settings: Pages vs the R-031 connection radios) stays true.

## Test findings (2026-12-12) — Coding Owner decision
- **R6.** Reliable trigger (found by the Test Author with a stack trace): window 1 closes with a layout pass still
  pending (`InvalidateMeasure()` before close); showing window 2 runs that pass from `HwndTarget.OnResize` while window
  2's root is not yet set, so both windows' radios have a null root and share the `GroupName` group. The Settings Pages
  and R-031 connection regression tests now use this sequence and fail 6/6 with `GroupName`, pass 6/6 without.
- **R7.** The ESP32 window (SizeToContent) attaches its bindings after its root is set, so the trigger was not reproduced
  in 30+ variants, and its view-model setters ignore `false`. Its regression test stays as a guard only; the ESP radios
  are covered by the structure tests and the file scan. Removing `GroupName` there is kept for consistency (no behaviour
  change; S4 holds).
