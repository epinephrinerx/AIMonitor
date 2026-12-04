# SPEC R-027 — main window view by service or by kind of quota

Requirement: `Requirements.md` R-027 (✅). Base: `e80324b` on `agent/claude-r026-r029` (phase 1, R-026 + R-028, merged).
Phase 2 of 3. Coding Owner: Claude Code (Opus 5.5).

## Facts (code as of `e80324b`)

- `MainWindowViewModel`: `ClaudeTab`, `OpenAiTab`, `AgyTab` (`ProviderTabs`, also the tray's source), `OpenCodeTab`,
  `OverviewTab`, `AllAgentsTab`; `Tabs` (`IReadOnlyList<object>`) feeds the tab bar ListBox (`TabTitle` per item);
  `SelectedTabItem` / `SelectedTab` / `IsAllAgentsSelected`; selection is persisted as `AppSettings.ActiveProvider`
  (normalised to claude, openai, agy, all-agents, opencode, overview). `ActiveProviderTabId` falls back to the last
  provider tab when the selection is not a provider tab.
- `ProviderTabViewModel.Meters` (`MeterDisplayItem`s) → `MeterSections` (`MeterSection(Heading, Meters, Columns)`), drawn
  by `GaugeRow` in `MainWindow.xaml` with the phase-1 gauge/bar card. Other content in `ProviderContentScrollViewer`:
  `ErrorBanner`, `SetupCard`, `OverviewEmptyMessage`, `GaugeRow`, `SupplementaryDetails`, `StatsRow`, `HistoryNote`,
  `DailyChartCard`, `BreakdownRow`, `ModelCard`, `ProjectCard`, `ValueNote`.
- A provider tab that is not configured has `ShowSetupCard` true and no meters; a failed refresh sets `ErrorMessage`.
- R-025 helpers in `ViewModels/WidgetGauge.cs`: `QuotaPage {Session, Weekly, Other}`, `WidgetGauges.PageOf(MeterDisplayItem)`,
  `PageTitle(page)`, `PagesOf(windows)`, `ShortName(providerId, displayName)` (openai → "Codex", agy → "Antigravity").
  `Controls/ServiceLogo.cs` has `ServiceLogoView` (`ProviderId`, `ServiceName`).
- Phase 1: `ApplyAppearance(meterStyle, gaugeSize)` is called by `LiveSettingsApplier.Apply` and by `AppearanceApplier.Apply`
  (the settings preview, D16).

## Changes

| Id | Where | Requirement |
|---|---|---|
| Q1 | `AppSettings` | New `MainView` string, default `"service"`; constants `MainViewByService = "service"`, `MainViewByQuota = "quota"`; `Normalize()` keeps only those two exact values, else `"service"`. `ActiveProvider` normalisation also accepts `"quota-session"`, `"quota-weekly"`, `"quota-other"`. |
| Q2 | `SettingsViewModel` + `SettingsDialog.xaml` | Bindable string `MainView`, previewed live, saved, restored on Cancel (same pattern as `MeterStyle`). In the Appearance group, after Gauge size: label "Main window view", ComboBox `x:Name="MainViewComboBox"` with "By service · default" (Tag `service`) and "By quota type" (Tag `quota`). |
| Q3 | `MainWindowViewModel.ApplyView(string mainView)` | Called from `LiveSettingsApplier.Apply` and `AppearanceApplier.Apply` (right after `ApplyAppearance`). Sets `IsQuotaView` (true only for `"quota"`) and, when it changes, rebuilds `Tabs` (raise `PropertyChanged(nameof(Tabs))`): service view → `[ClaudeTab, OpenAiTab, AgyTab, OpenCodeTab, OverviewTab, AllAgentsTab]` (today's list); quota view → `[SessionPage, WeeklyPage]` + `OtherPage` only when it has at least one meter, then `[OpenCodeTab, OverviewTab, AllAgentsTab]`. Selection on a switch: a provider tab selected → service→quota selects `SessionPage`; a quota page selected → quota→service selects the last provider tab (`ActiveProviderTabId`'s tab); OpenCode/Overview/All agents stay selected. At startup, a persisted `quota-*` selection with service view (or a provider selection with quota view) maps the same way. `ProviderTabs` and the tray are never changed. |
| Q4 | Quota pages | `SessionPage`, `WeeklyPage`, `OtherPage` are `ProviderTabViewModel`s with ProviderId `quota-session` / `quota-weekly` / `quota-other`, display/tab title `Session` / `Weekly` / `Other` (`WidgetGauges.PageTitle`), new bool `IsQuotaPage` = true (false on every other tab). Selecting one persists `ActiveProvider` = its ProviderId. Their `MeterSections` are built by Q5; they never show the setup card, error banner, empty message, supplementary details, stats, charts or notes. |
| Q5 | new pure `ViewModels/QuotaPages.cs` | `QuotaPages.Build(IEnumerable<(string ProviderId, string DisplayName, IReadOnlyList<MeterDisplayItem> Meters, bool Configured, string Error)> services, QuotaPage page)` → `IReadOnlyList<MeterSection>`. Services in the given order (Claude, OpenAI, AGY). A service with `Configured` false is skipped. Otherwise its section: `Heading` = `WidgetGauges.ShortName(id, name)`, new `MeterSection.ProviderId` = id, `Meters` = **all** its meters with `PageOf(m) == page`, in their original order. A configured service with no meter of that page: when it has no meters at all (error or still loading) → one placeholder meter (Q6); when it has meters but none of this page → no section. `Columns` = the largest section's meter count (min 1), the same for every section of the page. Returns an empty list when no section remains. `QuotaPages.HasAny(services, page)` = any configured service has a meter of that page (used for `OtherPage`). |
| Q6 | placeholder meter | `MeterDisplayItem` with `GaugeTitle` = `PageTitle(page)`, `Subtitle` = the service's `Error` trimmed to one line (first line, max 60 chars + "…"), or "No data" when empty; `Value` 0; `ValueText` "--"; `HasPercent` false; `Severity` Normal; `SeverityText` and `ResetText` empty; neutral brush (the brush a meter without a percentage already uses). |
| Q7 | `MainWindowViewModel` updates | Every time a provider tab's meters, configured state or error change (after each refresh path that updates `ClaudeTab`/`OpenAiTab`/`AgyTab`), rebuild the three pages' `MeterSections` from those tabs: Meters = the tab's `Meters`, Configured = `!ShowSetupCard`, Error = `ErrorMessage`. Values therefore equal the service view exactly. If `OtherPage` appears or disappears while in quota view, rebuild `Tabs`; if `OtherPage` was selected and disappears, select `SessionPage`. |
| Q8 | `MainWindow.xaml` | Section heading: when `MeterSection.ProviderId` is not empty, a `ServiceLogoView` (16×16, 6 px right margin) precedes the heading text. Everything in `ProviderContentScrollViewer` except `GaugeRow` is collapsed when `SelectedTab.IsQuotaPage` is true. The gauge/bar card itself is unchanged (phase 1 style and size apply). |
| Q9 | ScreenEvidence | New renders `dashboard-quota-session-{theme}`, `dashboard-quota-weekly-{theme}`, `dashboard-quota-session-bar-{theme}`; every existing render stays pixel-identical (restore any view/selection state the tool changes). |

## Coding Owner decisions after Inspector A (2026-12-04; Inspector temporarily opencode kimi-k3.1-pro while Codex is rate-limited)

| Id | Decision |
|---|---|
| E1 (A1) | Q5/Q7 input `Configured` = `!tab.ShowSetupCard \|\| tab.HasError`. So a service that failed (error, no meters) gets the Q6 placeholder; a service never set up and without error is skipped. |
| E2 (A2) | Selection changes made by `ApplyView` (Q3 mapping, Q7 fallback) and at startup are **not** persisted: they set the selection without saving `ActiveProvider`. Only a user's tab click persists (as today). Preview therefore never writes settings; Cancel restores the entry `MainView` through the preview path and maps the selection back. |
| E3 (A3) | A quota page (Session, Weekly, Other) is in `Tabs` iff `QuotaPages.Build(..., page)` returns at least one section. If none of the three has a section (e.g. nothing loaded yet), `SessionPage` is still included so the tab bar is never without a quota page. `HasAny` is replaced by this rule. |
| E4 (A4) | Q9 pixel identity applies to every existing render except `settings-{theme}` (the dialog gains the Main window view row). |
| E5 (A5) | A configured service with meters **and** an error: its section `Heading` = `ShortName + " — " + <error trimmed per E9>`; the meters are shown as they are (same values the service view shows). |
| E6 (A6) | Startup in quota view with a persisted `quota-*` id whose page is not in `Tabs` → `SessionPage`; when that page appears later the selection does not move. Startup in service view with a persisted `quota-*` id → `ClaudeTab`. Startup in quota view with a persisted provider id (claude/openai/agy) → `SessionPage`. OpenCode/Overview/All agents are kept in both views. |
| E7 (A7) | Placeholder brush = the brush the existing code gives a meter without a percentage at Normal severity (`SeverityBrush(Severity.Normal)` path), so gauge and bar agree. |
| E8 (A8) | `Columns` = min(largest section count, 4); `UniformGrid` wraps further meters to the next row (as the existing `HasMultipleRows` margin rule handles). Extra evidence: `dashboard-quota-weekly-small-{theme}` (gauge size small). Tool DPI stays 96. |
| E9 (A9) | Error text for placeholder subtitle and E5 heading: take the first non-blank line (split on CR/LF), trim it; empty/whitespace-only → "No data" (placeholder) or no suffix (heading). If longer than 60 characters → first 59 characters + "…" (60 in total). Examples: 60 chars → unchanged; 61 chars → 59 + "…"; "  \n  Timeout  " → "Timeout". |
| E10 (A10) | `IsQuotaPage` exists on `ProviderTabViewModel` only; XAML binds it through `SelectedTab` (always a `ProviderTabViewModel`). All agents is not affected. |
| E11 (A11) | `PropertyChanged(nameof(Tabs))` is raised exactly when the sequence of tab objects changes (membership or order, compared by reference); never at construction; never for a repeated `ApplyView` with the same view and the same pages. |
## Coding Owner decisions after review (2026-12-04; Reviewer1 Fable 5.2, Reviewer2 opencode gemini-4-hydrogen high)

| Id | Decision |
|---|---|
| E12 (R1-F1) | Replaces E1 and the E3 rule. Q5/Q7 input `Configured` = the tab has received at least one snapshot (new `ProviderTabViewModel.HasSnapshot`, set in `UpdateFromSnapshot`) **and** (`!ShowSetupCard \|\| HasError`). A disabled service (never refreshed) and every service before its first refresh are skipped. A page is in `Tabs` iff at least one of its sections holds a real (non-placeholder) meter; placeholders never keep a page alive. `SessionPage` is still always included when no page qualifies. Placeholder sections (Q6) appear on the pages that are present. |
| E13 | A quota page with no sections shows one line "No quota data yet" (secondary text brush, same margin as `OverviewEmptyMessage`) instead of a blank area. |
| E14 (R1-F4) | A null write to `SelectedTabItem` is ignored only while `Tabs` is being replaced; at any other time it behaves as before the change (clears the selection item). |
| E15 (R1-F5) | Section heading (logo + text) must not run past the card row: the text takes the remaining width and trims with an ellipsis (`TextTrimming="CharacterEllipsis"`, one line). Service-view headings render pixel-identically. |
| E16 (R2) | `ServiceLogoView` subscribes to `ThemeManager.Instance.ThemeChanged` and calls `InvalidateVisual()` (same pattern as `MeterBar`, D17), unsubscribing on unload. |
| E17 (R1-F3) | Remove `QuotaPages.HasAny`. |
| E18 (R-026 reopened) | Gauge title inside the arc (all sizes): when the title is wider than the free width inside the arc at that size, it is trimmed with "…" to fit (no wrapping, no font change). Titles that already fit render pixel-identically, so existing renders do not change except where a title used to overlap the arc. |
| E18b (revises E18, after Coding Owner looked at the fix-round renders) | One-line trimming lost too much ("Gemini Models · Session" became "Gemini…" at Large). Keep the existing title wrap (up to two lines) and fit it instead: each line's wrap width is the free width inside the arc **at that line's row** (the same chord model as `ComputeCaptionFreeWidth`); only when the text still does not fit in two lines is the second line trimmed with "…". Renders where no title touched the arc before (all Large and Medium fixtures, incl. `dashboard-agy-*`) must stay pixel-identical to base; only renders where a title overlapped the arc may change. |
| E19 (Test Author questions) | (a) When the view-switch or startup mapping targets `SessionPage` but it is not in `Tabs`, select the first quota page in `Tabs`. (b) A placeholder section heading is the plain `ShortName` (the error appears only as the placeholder subtitle); E5's suffix applies only to sections with real meters. (c) Every programmatic selection keeps `SelectedTabItem` and `SelectedTab` in sync. (d) Q3's list `[SessionPage, WeeklyPage]` is superseded by E12. |
| E20 (Inspector B, opencode kimi-k3.1-pro after gemini ran out of credit; 20/25 mutants killed) | Test Author adds realized-window tests (same helpers the existing WPF tests use to open `MainWindow`/`SettingsDialog`): E13 `QuotaEmptyMessage` visible with exact text only on an empty quota page; Q4/Q8 every non-gauge element of the content panel collapsed on a quota page and visible as before in service view; Q8 section logo present (16×16) only when `ProviderId` is set; E15 a long E5 heading at a narrow width ends with "…" and stays inside the row; E16 `ServiceLogoView` repaints after a theme change; Q2 label "Main window view" sits right after the Gauge size row. M8 (E14) is re-checked once the two known test defects are fixed. Q9/E4/E18 remain evidence-only (render comparison by the Coding Owner and Integrator). |
| — (R1-F2) | Accepted: quota pages may rebuild several times per refresh; correctness is unaffected. |

## Out of scope

Widget (R-025 already has quota pages), tray, ESP32 (R-029), charts or totals across services, refresh/fetch logic,
changing the service view.

## Tests the phase must have (Test Author, from this spec only)

Q1 normalisation (MainView values, wrong case, missing; ActiveProvider quota ids) · Q2 preview/save/cancel ·
Q3 `Tabs` content and order in both views, `OtherPage` only when it has meters, selection mapping in every direction incl.
startup, `PropertyChanged(Tabs)` only on a real change, tray readings unaffected · Q4 `IsQuotaPage`, persisted id on
selection · Q5 worked cases: skip unconfigured, all windows of the page in order, service without meters → placeholder,
service with meters but none of the page → no section, Columns = largest section, empty result · Q6 placeholder fields
incl. error trimming · Q7 rebuild after a provider update (values equal the provider tab's meters) and `OtherPage`
appearing/disappearing (with selection fallback) · Q3/D16 path: `AppearanceApplier.Apply` and `LiveSettingsApplier.Apply`
switch the view.

## Verification

Release build (0 warnings), tests per project, `dotnet format AIMonitor.sln --verify-no-changes` in the main tree (CRLF),
`scripts/verify_packages.ps1`, `python -m unittest discover -s tests/verification`, ScreenEvidence renders inspected.
