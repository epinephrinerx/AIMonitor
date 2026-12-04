using System.Windows.Controls;
using AIMonitor.Application.Providers;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Tray;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-027 Q2, Q3, Q4, Q7 and decisions E2, E6, E10, E11: the main window service/quota view switch,
/// the settings row and preview path, and the quota page tabs — written from Docs/SPEC_R027.md only
/// (§5.6). Expected values are copied from the spec or hand-derived; the hand calculations are in
/// the test comments. The tests compile once the phase-2 code lands.
/// </summary>
[Collection("Wpf")]
public sealed class MainViewTests
{
    private static Meter SessionMeter(double percent = 40.0) => new("session", "session", "Session", "5-hour window", percent);
    private static Meter WeeklyMeter() => new("weekly", "weekly", "Weekly", "All models", 30.0);
    private static Meter OtherMeter() => new("other", "other", "Monthly", "", 10.0);

    private static ProviderSnapshot Configured(string id, params Meter[] meters) => new(id, configured: true, meters: meters);
    private static ProviderSnapshot NotSetUp(string id) => new(id, configured: false);
    private static ProviderSnapshot Failed(string id, string error) => new(id, configured: false, error: error);

    // Q3: the service view is today's list [Claude, OpenAI, Agy, OpenCode, Overview, All agents].
    private static void AssertTabs(MainWindowViewModel vm, params object[] tabs) => Assert.Equal(tabs, vm.Tabs);

    // ── Q3: Tabs content and order in both views ─────────────────────────────────

    [Fact]
    public async Task ApplyView_RoundTrip_KeepsTheProviderListInServiceView()
    {
        // Q3: service view → [ClaudeTab, OpenAiTab, AgyTab, OpenCodeTab, OverviewTab, AllAgentsTab],
        // the same tab instances after a quota round trip.
        await using var fixture = new Fixture(new AppSettings());

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        fixture.Main.ApplyView(AppSettings.MainViewByService);

        Assert.False(fixture.Main.IsQuotaView);
        AssertTabs(
            fixture.Main,
            fixture.Main.ClaudeTab,
            fixture.Main.OpenAiTab,
            fixture.Main.AgyTab,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);
    }

    [Fact]
    public async Task ApplyView_QuotaWithoutAnyData_KeepsOnlySessionPagePerE3()
    {
        // E3: nothing loaded yet → no page has a section → SessionPage is still included so the tab
        // bar is never without a quota page; Q3: the tail [OpenCode, Overview, All agents] follows.
        await using var fixture = new Fixture(new AppSettings());

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);

        Assert.True(fixture.Main.IsQuotaView);
        AssertTabs(
            fixture.Main,
            fixture.Main.SessionPage,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);
        Assert.Same(fixture.Main.SessionPage, fixture.Main.SelectedTab); // Q3: a provider tab was selected → SessionPage
    }

    [Fact]
    public async Task ApplyView_QuotaWithAllServicesNotSetUp_TabsAreSessionThenTheTail()
    {
        // E3/E1 hand: every service is refreshed as never set up without error → Configured false →
        // skipped → all three pages Build empty → only the SessionPage fallback is in Tabs.
        await using var fixture = new Fixture(new AppSettings());
        await fixture.Main.RefreshAsync(); // the clients default to NotSetUp

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);

        AssertTabs(
            fixture.Main,
            fixture.Main.SessionPage,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);
    }

    [Fact]
    public async Task QuotaView_PagesAreIncludedOnlyWhereTheirBuildHasSections()
    {
        // Q3/E3: Claude = [Session, Weekly], Codex = [Session], AGY not set up → the Session page has
        // 2 sections and the Weekly page 1, so both are in Tabs; the Other page Builds empty (Claude
        // and Codex have meters but none of Other, AGY is skipped) → OtherPage is not in Tabs (Q3:
        // "+ OtherPage only when it has at least one meter").
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), WeeklyMeter()));
        fixture.OpenAi.Handler = (_, _) => Task.FromResult(Configured("openai", SessionMeter()));
        await fixture.Main.RefreshAsync();

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);

        AssertTabs(
            fixture.Main,
            fixture.Main.SessionPage,
            fixture.Main.WeeklyPage,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);
        Assert.DoesNotContain(fixture.Main.OtherPage, fixture.Main.Tabs);
    }

    [Fact]
    public async Task QuotaView_OtherPageJoinsWhenAnOtherMeterArrives()
    {
        // Q3/Q7: OtherPage appears when a refresh gives a configured service an Other meter; its slot
        // is after Weekly and before OpenCode (the Q3 order).
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter()));
        await fixture.Main.RefreshAsync();
        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        Assert.DoesNotContain(fixture.Main.OtherPage, fixture.Main.Tabs);

        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), OtherMeter()));
        await fixture.Main.RefreshAsync();

        AssertTabs(
            fixture.Main,
            fixture.Main.SessionPage,
            fixture.Main.OtherPage,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);
    }

    [Fact]
    public async Task ApplyView_QuotaValueIsExact_OtherValuesStayTheServiceView()
    {
        // Q3: IsQuotaView is true only for exactly "quota"; anything else is the service view.
        await using var fixture = new Fixture(new AppSettings());
        var tabsEvents = 0;
        fixture.Main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.Tabs))
            {
                tabsEvents++;
            }
        };

        fixture.Main.ApplyView("QUOTA"); // Q1/Q3 exact match: wrong case is not the quota view
        Assert.False(fixture.Main.IsQuotaView);
        Assert.Equal(0, tabsEvents); // E11: the tab sequence did not change

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        Assert.True(fixture.Main.IsQuotaView);
        Assert.Equal(1, tabsEvents);

        fixture.Main.ApplyView(""); // Q3: "true only for quota" → back to the service view
        Assert.False(fixture.Main.IsQuotaView);
        Assert.Equal(2, tabsEvents);
    }

    // ── Q3/E2: selection mapping ─────────────────────────────────────────────────

    [Fact]
    public async Task ApplyView_MapsProviderToSessionAndBackToTheLastProviderTab_AndNeverPersists()
    {
        // Q3: provider tab selected → service→quota selects SessionPage; quota page selected →
        // quota→service selects the last provider tab (ActiveProviderTabId's tab). E2: neither
        // mapping saves ActiveProvider — the store records nothing.
        await using var fixture = new Fixture(new AppSettings { ActiveProvider = "openai" });
        Assert.Same(fixture.Main.OpenAiTab, fixture.Main.SelectedTab); // restored at construction

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        Assert.Same(fixture.Main.SessionPage, fixture.Main.SelectedTab);
        Assert.Same(fixture.Main.SessionPage, fixture.Main.SelectedTabItem);

        fixture.Main.ApplyView(AppSettings.MainViewByService);
        Assert.Same(fixture.Main.OpenAiTab, fixture.Main.SelectedTab); // the last provider tab (ActiveProviderTabId "openai")
        Assert.Equal("openai", fixture.Session.Current.ActiveProvider); // never overwritten by the mapping

        await fixture.Session.FlushAsync();
        Assert.Empty(fixture.Store.SavedSettings); // E2: no save on any mapping path
    }

    [Theory]
    [InlineData("opencode")]
    [InlineData("overview")]
    public async Task ApplyView_KeepsOpenCodeAndOverviewSelectedInBothViews(string activeProvider)
    {
        // Q3/E6: OpenCode/Overview stay selected service→quota→service.
        await using var fixture = new Fixture(new AppSettings { ActiveProvider = activeProvider });
        var tab = fixture.Main.SelectedTab;
        Assert.Equal(activeProvider, tab.ProviderId); // E4 (R-015/R-016) restores them; unchanged here

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        Assert.True(fixture.Main.IsQuotaView);
        Assert.Same(tab, fixture.Main.SelectedTab);
        Assert.Same(tab, fixture.Main.SelectedTabItem);

        fixture.Main.ApplyView(AppSettings.MainViewByService);
        Assert.False(fixture.Main.IsQuotaView);
        Assert.Same(tab, fixture.Main.SelectedTab);
    }

    [Fact]
    public async Task ApplyView_KeepsAllAgentsSelectedInBothViews()
    {
        // Q3/E6: All agents stays selected in both views (E10: it is not affected by the quota view).
        await using var fixture = new Fixture(new AppSettings());
        fixture.Main.SelectedTabItem = fixture.Main.AllAgentsTab; // a user click persists "all-agents"
        await fixture.Session.FlushAsync();

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        Assert.True(fixture.Main.IsAllAgentsSelected);
        Assert.Same(fixture.Main.AllAgentsTab, fixture.Main.SelectedTabItem);
        Assert.Same(fixture.Main.ClaudeTab, fixture.Main.SelectedTab); // the content tab stays (R-014 C1)

        fixture.Main.ApplyView(AppSettings.MainViewByService);
        Assert.True(fixture.Main.IsAllAgentsSelected);
        Assert.Same(fixture.Main.AllAgentsTab, fixture.Main.SelectedTabItem);
    }

    // ── E11: the Tabs notification rule ──────────────────────────────────────────

    [Fact]
    public async Task Tabs_NotificationOnlyWhenTheTabSequenceChanges()
    {
        // E11: PropertyChanged(Tabs) exactly when the sequence of tab objects changes; never for a
        // repeated ApplyView with the same view and the same pages; a data update that keeps the
        // membership raises nothing.
        await using var fixture = new Fixture(new AppSettings());
        var tabsEvents = 0;
        fixture.Main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.Tabs))
            {
                tabsEvents++;
            }
        };

        fixture.Main.ApplyView(AppSettings.MainViewByService); // already the service view
        Assert.Equal(0, tabsEvents);

        fixture.Main.ApplyView(AppSettings.MainViewByQuota); // [Session] + tail (E3): a real change
        Assert.Equal(1, tabsEvents);

        fixture.Main.ApplyView(AppSettings.MainViewByQuota); // repeated, the same pages
        Assert.Equal(1, tabsEvents);

        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), OtherMeter()));
        await fixture.Main.RefreshAsync(); // OtherPage joins the bar
        Assert.Equal(2, tabsEvents);

        await fixture.Main.RefreshAsync(); // same membership, only values rebuilt
        Assert.Equal(2, tabsEvents);

        fixture.Main.ApplyView(AppSettings.MainViewByService);
        Assert.Equal(3, tabsEvents);

        fixture.Main.ApplyView(AppSettings.MainViewByService); // repeated
        Assert.Equal(3, tabsEvents);
    }

    // ── Q4: the quota page tabs ──────────────────────────────────────────────────

    [Fact]
    public async Task QuotaPages_HaveTheSpecIdentity_AndIsQuotaPageIsOnlyOnThem()
    {
        // Q4: ProviderId quota-session/quota-weekly/quota-other; display/tab title = PageTitle;
        // IsQuotaPage true on the pages and false on every other tab.
        await using var fixture = new Fixture(new AppSettings());
        var main = fixture.Main;

        Assert.Equal("quota-session", main.SessionPage.ProviderId);
        Assert.Equal("quota-weekly", main.WeeklyPage.ProviderId);
        Assert.Equal("quota-other", main.OtherPage.ProviderId);
        Assert.Equal("Session", main.SessionPage.DisplayName); // WidgetGauges.PageTitle(Session)
        Assert.Equal("Weekly", main.WeeklyPage.DisplayName);
        Assert.Equal("Other", main.OtherPage.DisplayName);
        Assert.Equal("Session", main.SessionPage.TabTitle);
        Assert.Equal("Weekly", main.WeeklyPage.TabTitle);
        Assert.Equal("Other", main.OtherPage.TabTitle);

        Assert.True(main.SessionPage.IsQuotaPage);
        Assert.True(main.WeeklyPage.IsQuotaPage);
        Assert.True(main.OtherPage.IsQuotaPage);
        Assert.False(main.ClaudeTab.IsQuotaPage);
        Assert.False(main.OpenAiTab.IsQuotaPage);
        Assert.False(main.AgyTab.IsQuotaPage);
        Assert.False(main.OpenCodeTab.IsQuotaPage);
        Assert.False(main.OverviewTab.IsQuotaPage);
    }

    [Fact]
    public async Task SelectingQuotaPages_PersistsTheirProviderIds()
    {
        // Q4: selecting a quota page persists ActiveProvider = its ProviderId (Q1 keeps the id).
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), WeeklyMeter()));
        await fixture.Main.RefreshAsync();
        fixture.Main.ApplyView(AppSettings.MainViewByQuota);

        fixture.Main.SelectedTabItem = fixture.Main.WeeklyPage; // a user click (E2: only clicks persist)
        await fixture.Session.FlushAsync();
        Assert.Equal("quota-weekly", fixture.Session.Current.ActiveProvider);
        Assert.Equal("quota-weekly", fixture.Store.SavedSettings[^1].ActiveProvider);

        fixture.Main.SelectedTabItem = fixture.Main.SessionPage;
        await fixture.Session.FlushAsync();
        Assert.Equal("quota-session", fixture.Session.Current.ActiveProvider);
        Assert.False(fixture.Main.IsAllAgentsSelected);
    }

    [Fact]
    public async Task QuotaPages_NeverShowTheProviderChrome()
    {
        // Q4: the pages never show the setup card, error banner, empty message, supplementary
        // details, stats, charts or notes — even while their source services do.
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(new ProviderSnapshot(
            "claude",
            configured: true,
            meters: [SessionMeter()],
            error: "Token expired",
            historyError: "history gap",
            valueNote: "The service reports request counts, not tokens"));
        await fixture.Main.RefreshAsync();

        foreach (var page in new[] { fixture.Main.SessionPage, fixture.Main.WeeklyPage, fixture.Main.OtherPage })
        {
            Assert.False(page.ShowSetupCard);
            Assert.False(page.HasError);
            Assert.Equal("", page.ErrorMessage);
            Assert.Null(page.EmptyMessage);
            Assert.False(page.ShowSupplementary);
            Assert.Empty(page.StatTiles);
            Assert.False(page.HasHistory);
            Assert.False(page.HasHistoryNote);
            Assert.False(page.HasValueNote);
        }

        // The source tab still shows the error banner (the pages hide it, the provider tab does not).
        Assert.True(fixture.Main.ClaudeTab.HasError);
        Assert.True(fixture.Main.ClaudeTab.HasValueNote);
    }

    [Fact]
    public void IsQuotaPage_IsDeclaredOnProviderTabViewModelOnly()
    {
        // E10: IsQuotaPage exists on ProviderTabViewModel only; All agents has its own type and no
        // such property (the XAML binds it through SelectedTab, always a ProviderTabViewModel).
        Assert.NotNull(typeof(ProviderTabViewModel).GetProperty(nameof(ProviderTabViewModel.IsQuotaPage)));
        Assert.Null(typeof(AllAgentsTabViewModel).GetProperty(nameof(ProviderTabViewModel.IsQuotaPage)));
    }

    // ── Q7: the rebuild after provider updates ───────────────────────────────────

    [Fact]
    public async Task QuotaPages_SectionsMatchTheProviderTabMetersExactly()
    {
        // Q7: Meters = the tab's Meters, Configured = !ShowSetupCard (E1), Error = ErrorMessage →
        // the pages hold the very MeterDisplayItem instances the service view shows.
        // Q5 hand: Claude = [Session, Weekly, Monthly], Codex = [Session], AGY not set up →
        // Session: [Claude, Codex] each 1 meter → Columns 1 on both; Weekly: [Claude]; Other: [Claude].
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), WeeklyMeter(), OtherMeter()));
        fixture.OpenAi.Handler = (_, _) => Task.FromResult(Configured("openai", SessionMeter()));
        var main = fixture.Main;
        await main.RefreshAsync();

        main.ApplyView(AppSettings.MainViewByQuota);

        var session = main.SessionPage.MeterSections;
        Assert.Equal(["Claude", "Codex"], session.Select(static s => s.Heading).ToList());
        Assert.Equal(["claude", "openai"], session.Select(static s => s.ProviderId).ToList());
        Assert.Same(main.ClaudeTab.Meters[0], session[0].Meters[0]);
        Assert.Same(main.OpenAiTab.Meters[0], session[1].Meters[0]);
        Assert.Equal([1, 1], session.Select(static s => s.Columns).ToList());

        var weekly = Assert.Single(main.WeeklyPage.MeterSections);
        Assert.Equal("Claude", weekly.Heading);
        Assert.Same(main.ClaudeTab.Meters[1], Assert.Single(weekly.Meters));

        var other = Assert.Single(main.OtherPage.MeterSections);
        Assert.Equal("Claude", other.Heading);
        Assert.Same(main.ClaudeTab.Meters[2], Assert.Single(other.Meters));

        // Q5/E1: the not-set-up AGY tab contributes nothing anywhere.
        Assert.DoesNotContain("Antigravity", session.Select(static s => s.Heading));

        // Q8: the service view keeps plain sections — MeterSection.ProviderId defaults to "".
        Assert.All(main.ClaudeTab.MeterSections, static s => Assert.Equal("", s.ProviderId));
    }

    [Fact]
    public async Task ProviderUpdate_RebuildsPageSections_ValuesFollowTheNewMeters()
    {
        // Q7: every provider update rebuilds the pages — after a refresh the sections hold the new
        // MeterDisplayItem instances (40% → 70%), not the previous ones; the Tabs sequence is stable
        // so E11 raises no notification.
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(40.0)));
        fixture.OpenAi.Handler = (_, _) => Task.FromResult(Configured("openai", SessionMeter(40.0)));
        var main = fixture.Main;
        await main.RefreshAsync();
        main.ApplyView(AppSettings.MainViewByQuota);
        var stale = main.ClaudeTab.Meters[0];
        // Q5: the Session page holds [Claude, Codex]; the Claude section is first (service order).
        Assert.Same(stale, Assert.Single(main.SessionPage.MeterSections[0].Meters));

        var tabsEvents = 0;
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.Tabs))
            {
                tabsEvents++;
            }
        };
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(70.0)));
        await main.RefreshAsync();

        Assert.NotSame(stale, main.ClaudeTab.Meters[0]);
        Assert.Same(main.ClaudeTab.Meters[0], Assert.Single(main.SessionPage.MeterSections[0].Meters));
        Assert.Equal(70.0, main.SessionPage.MeterSections[0].Meters[0].Value); // equal to the service view value
        Assert.Equal(0, tabsEvents); // E11: same tab objects, only values changed
    }

    [Fact]
    public async Task OtherPageSelectionFallsBackToSessionWhenThePageDisappears_WithoutPersisting()
    {
        // Q7: if OtherPage was selected and disappears, select SessionPage. E2: that fallback is not
        // persisted — the click saved "quota-other" and nothing saves after it.
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), OtherMeter()));
        var main = fixture.Main;
        await main.RefreshAsync();
        main.ApplyView(AppSettings.MainViewByQuota);
        Assert.Contains(main.OtherPage, main.Tabs); // E3: the page has a section

        main.SelectedTabItem = main.OtherPage; // a user click (Q4)
        await fixture.Session.FlushAsync();
        Assert.Equal("quota-other", fixture.Session.Current.ActiveProvider);

        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter()));
        await main.RefreshAsync(); // the Other section Builds empty now → the page leaves Tabs

        Assert.DoesNotContain(main.OtherPage, main.Tabs);
        Assert.Same(main.SessionPage, main.SelectedTab); // Q7: the fallback
        await fixture.Session.FlushAsync();
        Assert.Equal(["quota-other"], fixture.Store.SavedSettings.Select(static s => s.ActiveProvider).ToList()); // E2
        Assert.Equal("quota-other", fixture.Session.Current.ActiveProvider); // the fallback stays unpersisted
    }

    [Fact]
    public async Task FailedProvider_GetsPlaceholderSectionsOnEveryPage_NeverSetUpProviderIsSkipped()
    {
        // E1/Q7: Claude fails (error, no meters) → Configured = !ShowSetupCard || HasError = true →
        // the Q6 placeholder on all three pages; OpenAI and AGY never set up → Configured false →
        // skipped entirely (no "Codex"/"Antigravity" headings).
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Failed("claude", "Timeout\nretry later"));
        var main = fixture.Main;
        await main.RefreshAsync();

        main.ApplyView(AppSettings.MainViewByQuota);

        // E3: every page has at least the placeholder section → all three pages are in Tabs.
        AssertTabs(main, main.SessionPage, main.WeeklyPage, main.OtherPage, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab);

        var session = Assert.Single(main.SessionPage.MeterSections);
        Assert.Equal("Claude", session.Heading); // Q5: the placeholder section keeps the plain ShortName
        Assert.Equal("claude", session.ProviderId);
        var placeholder = Assert.Single(session.Meters);
        Assert.Equal("Session", placeholder.GaugeTitle); // Q6
        Assert.Equal("Timeout", placeholder.Subtitle); // E9: first non-blank line of the error
    }

    [Fact]
    public async Task QuotaView_LeavesProviderTabsAndTrayReadingsUntouched()
    {
        // Q3: ProviderTabs and the tray are never changed by the view switch — the readings after a
        // quota-view refresh equal the service-view readings for the same data.
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(40.0)));
        fixture.OpenAi.Handler = (_, _) => Task.FromResult(Configured("openai", SessionMeter(55.0)));
        var tray = new FakeTrayReadingsSink();
        fixture.Main.AttachTray(tray);

        await fixture.Main.RefreshAsync();
        var before = tray.RecordedUpdates[^1].Select(static r => (r.ProviderId, r.Percentage)).ToList();
        var providerTabs = fixture.Main.ProviderTabs;

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);
        await fixture.Main.RefreshAsync();

        Assert.Same(providerTabs, fixture.Main.ProviderTabs); // never rebuilt
        Assert.Equal(["claude", "openai", "agy"], providerTabs.Select(static t => t.ProviderId).ToList());
        var after = tray.RecordedUpdates[^1].Select(static r => (r.ProviderId, r.Percentage)).ToList();
        Assert.Equal(before, after); // the tray keeps seeing the three provider tabs
        Assert.Equal(2, tray.RecordedUpdates.Count);
    }

    // ── E6: startup selection and mapping ────────────────────────────────────────

    [Fact]
    public async Task Startup_QuotaViewWithPersistedProvider_SelectsSession_AndSavesNothing()
    {
        // Q3/E6: startup in quota view with a persisted provider id → SessionPage; E2: the startup
        // mapping never writes settings.
        var initial = new AppSettings { MainView = "quota", ActiveProvider = "openai" };
        await using var fixture = new Fixture(initial);
        var main = fixture.Main;

        Assert.True(main.IsQuotaView);
        AssertTabs(main, main.SessionPage, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab); // E3: nothing loaded
        Assert.Same(main.SessionPage, main.SelectedTab);
        Assert.Same(main.SessionPage, main.SelectedTabItem);
        await fixture.Session.FlushAsync();
        Assert.Empty(fixture.Store.SavedSettings); // E2
        Assert.Equal("openai", fixture.Session.Current.ActiveProvider); // not rewritten
    }

    [Fact]
    public async Task Startup_ServiceViewWithPersistedQuotaId_SelectsClaude_AndSavesNothing()
    {
        // Q3/E6: startup in service view with a persisted quota-* id → ClaudeTab; E2: nothing saved.
        var initial = new AppSettings { MainView = "service", ActiveProvider = "quota-session" };
        await using var fixture = new Fixture(initial);
        var main = fixture.Main;

        Assert.False(main.IsQuotaView);
        AssertTabs(main, main.ClaudeTab, main.OpenAiTab, main.AgyTab, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab);
        Assert.Same(main.ClaudeTab, main.SelectedTab);
        await fixture.Session.FlushAsync();
        Assert.Empty(fixture.Store.SavedSettings);
        Assert.Equal("quota-session", fixture.Session.Current.ActiveProvider); // Q1 keeps the id
    }

    [Fact]
    public async Task Startup_QuotaViewWithAPersistedPageNotInTabs_SelectsSession_AndStaysWhenItArrives()
    {
        // E6: startup in quota view with "quota-weekly" while the Weekly page is not in Tabs →
        // SessionPage; when that page appears later the selection does not move.
        var initial = new AppSettings { MainView = "quota", ActiveProvider = "quota-weekly" };
        await using var fixture = new Fixture(initial);
        var main = fixture.Main;
        Assert.DoesNotContain(main.WeeklyPage, main.Tabs); // nothing loaded (E3)
        Assert.Same(main.SessionPage, main.SelectedTab);

        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), WeeklyMeter()));
        await main.RefreshAsync();

        Assert.Contains(main.WeeklyPage, main.Tabs); // the page appeared
        Assert.Same(main.SessionPage, main.SelectedTab); // E6: the selection stays put
        await fixture.Session.FlushAsync();
        Assert.Empty(fixture.Store.SavedSettings); // E2
    }

    // ── Q3 via the appliers (the settings path, D16) ─────────────────────────────

    [Fact]
    public async Task LiveSettingsApplier_ApplySwitchesTheMainView()
    {
        // Q3: LiveSettingsApplier.Apply calls ApplyView right after ApplyAppearance.
        await using var fixture = new Fixture(new AppSettings());
        var applier = new LiveSettingsApplier(
            widgetViewModel: new WidgetViewModel([new ProviderTabViewModel("claude", "Claude")]),
            mainViewModel: fixture.Main,
            createTray: () => new NullTrayHost(),
            setRefreshInterval: _ => { },
            isAnyWindowVisible: () => true,
            showDashboard: () => { });
        try
        {
            applier.Apply(new AppSettings { MeterStyle = "bar", MainView = "quota" });
            Assert.True(fixture.Main.IsBarStyle); // ApplyAppearance ran
            Assert.True(fixture.Main.IsQuotaView);
            Assert.Contains(fixture.Main.SessionPage, fixture.Main.Tabs);

            applier.Apply(new AppSettings { MeterStyle = "bar", MainView = "service" });
            Assert.False(fixture.Main.IsQuotaView);
            Assert.DoesNotContain(fixture.Main.SessionPage, fixture.Main.Tabs);
        }
        finally
        {
            applier.Shutdown();
        }
    }

    [Fact]
    public async Task AppearanceApplier_ApplySwitchesTheMainView_EveryApply()
    {
        // Q3 + D16 (the settings preview path): AppearanceApplier.Apply also calls ApplyView, every time.
        await using var fixture = new Fixture(new AppSettings());
        var applier = new AppearanceApplier(_ => { }, null, (_, _) => { }, 0, 0, fixture.Main);

        applier.Apply(new AppSettings { MainView = AppSettings.MainViewByQuota });
        Assert.True(fixture.Main.IsQuotaView);
        Assert.Contains(fixture.Main.SessionPage, fixture.Main.Tabs);

        applier.Apply(new AppSettings { MainView = AppSettings.MainViewByService });
        Assert.False(fixture.Main.IsQuotaView);
        AssertTabs(
            fixture.Main,
            fixture.Main.ClaudeTab,
            fixture.Main.OpenAiTab,
            fixture.Main.AgyTab,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);

        applier.Apply(new AppSettings { MainView = AppSettings.MainViewByQuota }); // every Apply re-drives
        Assert.True(fixture.Main.IsQuotaView);
    }

    // ── Q2: the SettingsViewModel row — preview, save, cancel ────────────────────

    [Fact]
    public void SettingsViewModel_MainView_InitialisesFromTheEntrySettings()
    {
        // Q2: the bindable MainView starts at the entry settings' value (the MeterStyle pattern).
        var defaultEntry = new AppSettings();
        using var defaultSession = new SettingsSession(new FakeSettingsStore(defaultEntry), defaultEntry);
        var defaultVm = new SettingsViewModel(defaultSession, new FakeStartupRegistrar());
        Assert.Equal(AppSettings.MainViewByService, defaultVm.MainView);

        var quotaEntry = new AppSettings { MainView = "quota" };
        using var quotaSession = new SettingsSession(new FakeSettingsStore(quotaEntry), quotaEntry);
        var quotaVm = new SettingsViewModel(quotaSession, new FakeStartupRegistrar());
        Assert.Equal("quota", quotaVm.MainView);
    }

    [Fact]
    public void SettingsViewModel_MainView_ChangePreviewsLive_WithoutTouchingSessionOrStore()
    {
        // Q2: changing MainView previews immediately, like MeterStyle. E2: the preview never writes settings.
        var initial = new AppSettings();
        var store = new FakeSettingsStore(initial);
        using var session = new SettingsSession(store, initial);
        var previews = new List<AppSettings>();
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), previews.Add);

        vm.MainView = "quota";

        Assert.Equal("quota", previews[^1].MainView);
        Assert.Equal("quota", vm.MainView);
        Assert.Equal(AppSettings.MainViewByService, session.Current.MainView);
        Assert.Null(store.SavedSettings);
    }

    [Fact]
    public async Task SettingsViewModel_MainView_SavePersists()
    {
        // Q2: Save writes MainView into the store and the session.
        var initial = new AppSettings();
        var store = new FakeSettingsStore(initial);
        using var session = new SettingsSession(store, initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), _ => { }) { MainView = "quota" };

        await vm.SaveAsync();

        Assert.Equal("quota", store.SavedSettings!.MainView);
        Assert.Equal("quota", session.Current.MainView);
    }

    [Fact]
    public void SettingsViewModel_MainView_CancelRestoresTheEntryValue_ViaPreview()
    {
        // Q2/E2: Cancel previews the entry MainView back (not the default — the entry value).
        var initial = new AppSettings { MainView = "quota" };
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var previews = new List<AppSettings>();
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), previews.Add);

        vm.MainView = "service";
        vm.Cancel();

        Assert.Equal("quota", previews[^1].MainView);
        Assert.Equal("quota", session.Current.MainView); // never saved (E2)
    }

    [Fact]
    public async Task SettingsPreview_SwitchesTheMainView_CancelSwitchesBack_NothingIsSaved()
    {
        // Q2 + E2 + the D16 preview path: the preview reaches the main window through the applier;
        // the ApplyView mapping never persists; Cancel restores the entry MainView and maps the
        // selection back through the same preview path.
        var initial = new AppSettings(); // service view, claude
        await using var fixture = new Fixture(initial);
        var applier = new LiveSettingsApplier(
            widgetViewModel: new WidgetViewModel([new ProviderTabViewModel("claude", "Claude")]),
            mainViewModel: fixture.Main,
            createTray: () => new NullTrayHost(),
            setRefreshInterval: _ => { },
            isAnyWindowVisible: () => true,
            showDashboard: () => { });
        try
        {
            var vm = new SettingsViewModel(fixture.Session, new FakeStartupRegistrar(), applier.Apply);

            vm.MainView = "quota";
            Assert.True(fixture.Main.IsQuotaView); // the preview switched the live view
            Assert.Same(fixture.Main.SessionPage, fixture.Main.SelectedTab);

            vm.Cancel();
            Assert.False(fixture.Main.IsQuotaView); // restored through the preview path
            Assert.Same(fixture.Main.ClaudeTab, fixture.Main.SelectedTab); // the mapping back (Q3)

            await fixture.Session.FlushAsync();
            Assert.Empty(fixture.Store.SavedSettings); // E2: preview and Cancel write no settings
            Assert.Equal(AppSettings.MainViewByService, fixture.Session.Current.MainView);
        }
        finally
        {
            applier.Shutdown();
        }
    }

    // ── Q2: the Settings dialog combo ────────────────────────────────────────────

    [Fact]
    public void SettingsDialog_MainViewComboBox_HasTheSpecItemsInOrder()
    {
        // Q2: ComboBox MainViewComboBox with "By service · default" (Tag service) and
        // "By quota type" (Tag quota), SelectedValuePath like the R-026 combos.
        var initial = new AppSettings();
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        WpfTestHost.Run(() =>
        {
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var combo = (ComboBox)dialog.FindName("MainViewComboBox")!;
            var items = combo.Items.OfType<ComboBoxItem>().ToList();
            Assert.Equal(["By service · default", "By quota type"], items.Select(static i => (string?)i.Content).ToList());
            Assert.Equal(["service", "quota"], items.Select(static i => (string?)i.Tag).ToList());
            Assert.Equal("Tag", combo.SelectedValuePath);
            Assert.Equal(AppSettings.MainViewByService, combo.SelectedValue); // entry default selected
        });
    }

    [Fact]
    public void SettingsDialog_MainViewComboBox_DrivesAndFollowsTheViewModel()
    {
        // Q2: two-way like MeterStyleComboBox — the combo drives SettingsViewModel.MainView and
        // follows it; nothing reaches the session until Save (E2).
        var initial = new AppSettings { MainView = "quota" };
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        WpfTestHost.Run(() =>
        {
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var combo = (ComboBox)dialog.FindName("MainViewComboBox")!;
            Assert.Equal("quota", combo.SelectedValue); // reflects the entry value

            combo.SelectedItem = combo.Items[0];
            Assert.Equal(AppSettings.MainViewByService, vm.MainView);
            Assert.Equal(AppSettings.MainViewByQuota, session.Current.MainView); // E2: the combo alone writes no settings

            vm.MainView = "quota";
            Assert.Equal(AppSettings.MainViewByQuota, combo.SelectedValue);
        });
    }

    // ── test helpers (the pattern of AppearanceTests / MainWindowViewModelTests) ──

    /// <summary>MainWindowViewModel behind three switchable provider clients; every save is recorded.</summary>
    private sealed class Fixture : IAsyncDisposable
    {
        private readonly LatestRefreshCoordinator _coordinator;

        public Fixture(AppSettings initial)
        {
            Claude = new TestQuotaClient((_, _) => Task.FromResult(NotSetUp("claude")));
            OpenAi = new TestQuotaClient((_, _) => Task.FromResult(NotSetUp("openai")));
            Agy = new TestQuotaClient((_, _) => Task.FromResult(NotSetUp("agy")));
            _coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase(
            [
                new ProviderClientRegistration("claude", Claude),
                new ProviderClientRegistration("openai", OpenAi),
                new ProviderClientRegistration("agy", Agy),
            ]));
            Store = new BlockingSettingsStore(initial);
            Store.Release(); // any attempted save completes and is recorded — E2 tests assert none happen
            Session = new SettingsSession(Store, initial);
            Main = new MainWindowViewModel(_coordinator, Session);
        }

        public TestQuotaClient Claude { get; }
        public TestQuotaClient OpenAi { get; }
        public TestQuotaClient Agy { get; }
        public BlockingSettingsStore Store { get; }
        public SettingsSession Session { get; }
        public MainWindowViewModel Main { get; }

        public async ValueTask DisposeAsync()
        {
            Session.Dispose();
            await _coordinator.DisposeAsync();
        }
    }

    private sealed class TestQuotaClient(Func<ProviderSnapshotRequest, CancellationToken, Task<ProviderSnapshot>> handler) : IProviderQuotaClient
    {
        public Func<ProviderSnapshotRequest, CancellationToken, Task<ProviderSnapshot>> Handler { get; set; } = handler;

        public Task<ProviderSnapshot> GetSnapshotAsync(ProviderSnapshotRequest request, CancellationToken cancellationToken)
            => Handler(request, cancellationToken);
    }

    private sealed class FakeTrayReadingsSink : ITrayReadingsSink
    {
        public List<IReadOnlyList<TrayReading>> RecordedUpdates { get; } = [];

        public void UpdateReadings(IEnumerable<TrayReading> readings)
        {
            RecordedUpdates.Add(readings.ToList());
        }
    }

    private sealed class NullTrayHost : ITrayHost
    {
        public void UpdateReadings(IEnumerable<TrayReading> readings)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeSettingsStore(AppSettings initial) : ISettingsStore
    {
        public bool Exists => true;
        public AppSettings? SavedSettings { get; private set; }

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(initial);

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            SavedSettings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeStartupRegistrar : IStartupRegistrar
    {
        public bool IsRegisteredResult { get; set; }

        public bool IsRegistered() => IsRegisteredResult;

        public void Register(string executablePath, string arguments = "")
        {
        }

        public void Unregister()
        {
        }
    }
}
