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
