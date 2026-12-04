using System.Collections.Concurrent;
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
/// R-027 Q2, Q3, Q4, Q7 and decisions E2, E6, E10, E11, E12, E14, E19: the main window
/// service/quota view switch, the settings row and preview path, and the quota page tabs — written
/// from the R-027 spec and its review decisions only (§5.6; E12 replaces the E1/E3 rules, E14 the
/// null-write behaviour, E19 answers the round-1 questions 2, 3, 4 and 6). Expected values are
/// copied from the spec or hand-derived; the hand calculations are in the test comments.
/// The tests compile once the phase-2 code lands.
/// Round 4 (handoff 1): the fixture installs a private <see cref="QueuedSyncContext"/> around the
/// view model's construction — the same pattern as MainWindowViewModelAgyCompositionTests /
/// MainWindowViewModelOpenCodeChartWiringTests — because the app always builds the view model on a
/// thread that has a UI SynchronizationContext. Without one the settings-changed sync the view model
/// captures posts to the thread pool and races the next tab click (the SelectingQuotaPages flake);
/// with it, every step settles deterministically: click → flush → pump. Every flush site therefore
/// goes through <c>Fixture.SettleAsync</c> (flush, then Drain).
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
    public async Task ApplyView_QuotaWithoutAnyData_KeepsOnlySessionPagePerE12()
    {
        // E12 replaces E3: every tab is before its first refresh (HasSnapshot false) → Configured
        // false → skipped, so no page holds a real meter and no page qualifies — SessionPage still
        // stays so the tab bar is never without a quota page; Q3: the tail [OpenCode, Overview, All
        // agents] follows. Skipped services get no placeholder either (this was the E1 gap E12
        // closes), so even the fallback page has no sections (E13 renders the "No quota data yet" line).
        await using var fixture = new Fixture(new AppSettings());

        Assert.False(fixture.Main.ClaudeTab.HasSnapshot);
        Assert.False(fixture.Main.OpenAiTab.HasSnapshot);
        Assert.False(fixture.Main.AgyTab.HasSnapshot);

        fixture.Main.ApplyView(AppSettings.MainViewByQuota);

        Assert.True(fixture.Main.IsQuotaView);
        AssertTabs(
            fixture.Main,
            fixture.Main.SessionPage,
            fixture.Main.OpenCodeTab,
            fixture.Main.OverviewTab,
            fixture.Main.AllAgentsTab);
        Assert.Same(fixture.Main.SessionPage, fixture.Main.SelectedTab); // Q3: a provider tab was selected → SessionPage
        Assert.Empty(fixture.Main.SessionPage.MeterSections);
    }

    [Fact]
    public async Task ApplyView_QuotaWithAllServicesNotSetUp_TabsAreSessionThenTheTail()
    {
        // E12 hand: every service receives a snapshot but is never set up and has no error →
        // HasSnapshot && (!ShowSetupCard || HasError) is false → Configured false → skipped → all
        // three pages Build without a section → only the SessionPage fallback is in Tabs.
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
    public async Task QuotaView_PagesAreIncludedOnlyWhereTheirSectionsHoldRealMeters()
    {
        // Q3/E12: Claude = [Session, Weekly], Codex = [Session], AGY not set up (skipped) → the
        // Session page holds two real-meter sections and the Weekly page one, so both are in Tabs;
        // the Other page holds no section at all (Claude and Codex have meters but none of Other) →
        // not in Tabs (a page joins only when one of its sections holds a real, non-placeholder meter).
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
        // Q3/Q7/E12: OtherPage appears when a refresh gives a configured service a real Other meter;
        // its slot is after Weekly and before OpenCode (the Q3 order).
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

        await fixture.SettleAsync();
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
        await fixture.SettleAsync();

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

        fixture.Main.ApplyView(AppSettings.MainViewByQuota); // [Session] + tail (E12 fallback): a real change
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

    // ── E14: null writes to SelectedTabItem ────────────────────────────────────────

    [Fact]
    public async Task SelectedTabItem_NullWriteOutsideTabsReplacement_ClearsExactlyAsBeforeR027()
    {
        // E14 revises the null-write guard: a null write is ignored ONLY while Tabs is being replaced;
        // at any other time it behaves as before the change — the base MainWindowViewModel default
        // branch stores null, raises PropertyChanged(SelectedTabItem), and leaves SelectedTab and the
        // persisted settings alone. Checked in both views so the guard cannot outlive a replacement.
        await using var fixture = new Fixture(new AppSettings());
        var main = fixture.Main;
        main.SelectedTabItem = main.ClaudeTab; // a user click — a no-op here: the fixture starts with ClaudeTab selected (AppSettings default ActiveProvider "claude") and the setter returns early on the same reference, as before R-027
        await fixture.SettleAsync();
        var itemEvents = 0;
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.SelectedTabItem))
            {
                itemEvents++;
            }
        };

        main.SelectedTabItem = null; // service view, no Tabs replacement in flight
        Assert.Null(main.SelectedTabItem);
        Assert.Same(main.ClaudeTab, main.SelectedTab); // the content tab stays (base default branch)
        Assert.Equal(1, itemEvents); // one notification, like before the change

        main.SelectedTabItem = main.ClaudeTab; // re-select so the switch maps a provider tab (Q3)
        await fixture.SettleAsync();
        main.ApplyView(AppSettings.MainViewByQuota); // the replacement maps the selection (E12 fallback)
        Assert.Same(main.SessionPage, main.SelectedTabItem);
        itemEvents = 0;

        main.SelectedTabItem = null; // E14: the ignore window closed with the replacement
        Assert.Null(main.SelectedTabItem);
        Assert.Same(main.SessionPage, main.SelectedTab);
        Assert.Equal(1, itemEvents);

        await fixture.SettleAsync();
        // Exactly one save: the re-select click persisted "claude" — the first click hit the
        // already-selected ClaudeTab (same-reference early return, so it persisted nothing, as before
        // R-027) and the null writes and the mapping saved nothing either (E2).
        Assert.Single(fixture.Store.SavedSettings);
    }

    [Fact]
    public async Task SelectedTabItem_NullWriteDuringTabsReplacement_IsIgnored()
    {
        // E14: while Tabs is being replaced the tab bar resets its selection — WPF drives the
        // ListBox re-bind synchronously from PropertyChanged(Tabs), so that null write lands inside
        // the replacement window and must be ignored; the mapped selection survives (E19(c): the
        // item and the content tab stay in sync). The handler below writes exactly what the rebuilt
        // tab bar writes at that moment.
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter()));
        var main = fixture.Main;
        await main.RefreshAsync();
        main.SelectedTabItem = main.ClaudeTab; // a user click
        var seenDuringReplacement = new List<object?>();
        main.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.Tabs))
            {
                main.SelectedTabItem = null; // the rebuilt tab bar clearing its selection
                seenDuringReplacement.Add(main.SelectedTabItem);
            }
        };

        main.ApplyView(AppSettings.MainViewByQuota);

        Assert.NotEmpty(seenDuringReplacement); // the replacement notified (E11)
        Assert.All(seenDuringReplacement, static item => Assert.NotNull(item)); // E14: the null write was ignored
        Assert.Same(main.SessionPage, main.SelectedTab);
        Assert.Same(main.SessionPage, main.SelectedTabItem); // E19(c)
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
        await fixture.SettleAsync();
        Assert.Equal("quota-weekly", fixture.Session.Current.ActiveProvider);
        Assert.Equal("quota-weekly", fixture.Store.SavedSettings[^1].ActiveProvider);

        fixture.Main.SelectedTabItem = fixture.Main.SessionPage;
        await fixture.SettleAsync();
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
        // Q7/E12: Meters = the tab's Meters, Configured = HasSnapshot && (!ShowSetupCard || HasError),
        // Error = ErrorMessage → the pages hold the very MeterDisplayItem instances the service view shows.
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

        // E12: the not-set-up AGY tab (snapshot, setup card, no error) contributes nothing anywhere.
        Assert.DoesNotContain("Antigravity", session.Select(static s => s.Heading), StringComparer.Ordinal);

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
        Assert.Contains(main.OtherPage, main.Tabs); // E12: the page holds a real meter

        main.SelectedTabItem = main.OtherPage; // a user click (Q4)
        await fixture.SettleAsync();
        Assert.Equal("quota-other", fixture.Session.Current.ActiveProvider);

        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter()));
        await main.RefreshAsync(); // the Other page now holds no real meter → it leaves Tabs (E12)

        Assert.DoesNotContain(main.OtherPage, main.Tabs);
        Assert.Same(main.SessionPage, main.SelectedTab); // Q7: the fallback
        await fixture.SettleAsync();
        Assert.Equal(["quota-other"], fixture.Store.SavedSettings.Select(static s => s.ActiveProvider).ToList()); // E2
        Assert.Equal("quota-other", fixture.Session.Current.ActiveProvider); // the fallback stays unpersisted
    }

    [Fact]
    public async Task FailedProviderOnly_PlaceholdersNeverKeepAPageAlive_SessionPageStaysAlone()
    {
        // E12 replaces E1/E3: Claude fails (snapshot, error, no meters) → Configured = HasSnapshot &&
        // (!ShowSetupCard || HasError) → true → a Q6 placeholder section on every page's build; OpenAI
        // and AGY never set up → Configured false → skipped. No page holds a REAL meter, so none
        // qualifies — placeholders never keep a page alive, and the placeholder-only Other page does
        // not appear — and only the SessionPage fallback is in Tabs, carrying the placeholder.
        await using var fixture = new Fixture(new AppSettings());
        fixture.Claude.Handler = (_, _) => Task.FromResult(Failed("claude", "Timeout\nretry later"));
        var main = fixture.Main;
        await main.RefreshAsync();

        main.ApplyView(AppSettings.MainViewByQuota);

        AssertTabs(main, main.SessionPage, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab);
        Assert.DoesNotContain(main.WeeklyPage, main.Tabs); // placeholder-only → absent (E12)
        Assert.DoesNotContain(main.OtherPage, main.Tabs); // placeholder-only Other does not appear

        var session = Assert.Single(main.SessionPage.MeterSections);
        Assert.Equal("Claude", session.Heading); // E19(b): the placeholder heading is the plain ShortName
        Assert.Equal("claude", session.ProviderId);
        var placeholder = Assert.Single(session.Meters);
        Assert.Equal("Session", placeholder.GaugeTitle); // Q6
        Assert.Equal("Timeout", placeholder.Subtitle); // E9: first non-blank line of the error
    }

    [Fact]
    public async Task NeverRefreshedDisabledService_IsSkipped_EvenThoughItHasNoSetupCard()
    {
        // E12 ("a disabled service (never refreshed) ... is skipped"): OpenAI is disabled in Settings,
        // so the refresh passes it no snapshot at all (base RefreshProvidersUseCase: disabled providers
        // are never called) → OpenAiTab.HasSnapshot false. Its old E1 formula value would have been
        // true (!ShowSetupCard while nothing ever arrived), which is exactly the gap E12 closes: the
        // disabled service must not get a "Codex" placeholder section. Claude's real Session meters
        // keep only the Session page in Tabs; AGY (not set up) is skipped too.
        var initial = new AppSettings
        {
            Providers = new Dictionary<string, ProviderPreference> { ["openai"] = new(Enabled: false) },
        };
        await using var fixture = new Fixture(initial);
        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter()));
        var main = fixture.Main;
        await main.RefreshAsync();

        Assert.False(main.OpenAiTab.HasSnapshot);
        Assert.False(main.OpenAiTab.ShowSetupCard); // the state the old E1 formula misread as configured

        main.ApplyView(AppSettings.MainViewByQuota);

        AssertTabs(main, main.SessionPage, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab);
        var session = Assert.Single(main.SessionPage.MeterSections);
        Assert.Equal("Claude", session.Heading);
        Assert.Equal("claude", session.ProviderId);
    }

    [Fact]
    public async Task FailedServicePlusWeeklyOnlyService_OnlyWeeklyQualifies_AndTheSwitchSelectsItPerE19a()
    {
        // E12 hand: Claude failed (error, no meters → placeholder-only sections on all three pages,
        // which never keep a page in Tabs) + Codex with one real Weekly meter → only the Weekly page
        // holds a real meter, so SessionPage and OtherPage are NOT in Tabs (the SessionPage fallback
        // applies only when no page qualifies). E19(a): the service→quota mapping targets SessionPage,
        // it is absent → the first quota page in Tabs (WeeklyPage); E19(c): SelectedTabItem follows;
        // E2: the mapping persists nothing. AGY never set up → skipped.
        await using var fixture = new Fixture(new AppSettings { ActiveProvider = "openai" });
        fixture.Claude.Handler = (_, _) => Task.FromResult(Failed("claude", "Timeout\nretry later"));
        fixture.OpenAi.Handler = (_, _) => Task.FromResult(Configured("openai", WeeklyMeter()));
        var main = fixture.Main;
        await main.RefreshAsync();
        Assert.Same(main.OpenAiTab, main.SelectedTab);

        main.ApplyView(AppSettings.MainViewByQuota);

        AssertTabs(main, main.WeeklyPage, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab);
        Assert.DoesNotContain(main.SessionPage, main.Tabs); // placeholder-only → absent (E12)
        Assert.DoesNotContain(main.OtherPage, main.Tabs); // placeholder-only → absent (E12)
        Assert.Same(main.WeeklyPage, main.SelectedTab); // E19(a): SessionPage absent → first quota page in Tabs
        Assert.Same(main.WeeklyPage, main.SelectedTabItem); // E19(c): both stay in sync

        // E12: the placeholder appears on the present page, before Codex's real section (service order).
        var weekly = main.WeeklyPage.MeterSections;
        Assert.Equal(["Claude", "Codex"], weekly.Select(static s => s.Heading).ToList()); // E19(b): plain heading
        var placeholder = Assert.Single(weekly[0].Meters);
        Assert.Equal("Weekly", placeholder.GaugeTitle); // Q6 for this page
        Assert.Equal("Timeout", placeholder.Subtitle); // Q6/E9: the error shows as the subtitle
        Assert.Equal("--", placeholder.ValueText); // Q6
        Assert.Same(main.OpenAiTab.Meters[0], Assert.Single(weekly[1].Meters)); // Q7: the real meter instance
        Assert.Equal([1, 1], weekly.Select(static s => s.Columns).ToList()); // Q5/E8: largest section count 1

        main.ApplyView(AppSettings.MainViewByService);
        Assert.Same(main.OpenAiTab, main.SelectedTab); // Q3: quota→service → the last provider tab
        await fixture.SettleAsync();
        Assert.Empty(fixture.Store.SavedSettings); // E2: no mapping path (E19(a) included) persists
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
        AssertTabs(main, main.SessionPage, main.OpenCodeTab, main.OverviewTab, main.AllAgentsTab); // E12: nothing loaded → fallback
        Assert.Same(main.SessionPage, main.SelectedTab);
        Assert.Same(main.SessionPage, main.SelectedTabItem);
        await fixture.SettleAsync();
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
        await fixture.SettleAsync();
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
        Assert.DoesNotContain(main.WeeklyPage, main.Tabs); // nothing loaded → only the SessionPage fallback (E12)
        Assert.Same(main.SessionPage, main.SelectedTab);

        fixture.Claude.Handler = (_, _) => Task.FromResult(Configured("claude", SessionMeter(), WeeklyMeter()));
        await main.RefreshAsync();

        Assert.Contains(main.WeeklyPage, main.Tabs); // the page appeared
        Assert.Same(main.SessionPage, main.SelectedTab); // E6: the selection stays put
        await fixture.SettleAsync();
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

            await fixture.SettleAsync();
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

    /// <summary>MainWindowViewModel behind three switchable provider clients; every save is recorded.
    /// The view model is constructed with <see cref="Context"/> installed (the Agy/wiring tests'
    /// ConstructViewModel pattern) so the settings-changed sync it captures posts to that queue
    /// instead of the thread pool; <see cref="SettleAsync"/> waits for the save flush and then drains
    /// the queue, so a click's whole persist-and-sync round trip completes before the next step.</summary>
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
            Context = new QueuedSyncContext();
            var previous = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(Context);
            try
            {
                Main = new MainWindowViewModel(_coordinator, Session);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }

        public TestQuotaClient Claude { get; }
        public TestQuotaClient OpenAi { get; }
        public TestQuotaClient Agy { get; }
        public BlockingSettingsStore Store { get; }
        public SettingsSession Session { get; }
        public MainWindowViewModel Main { get; }

        /// <summary>The single-threaded context the view model captured at construction (its stand-in
        /// UI thread); every posted settings sync lands here and runs on the test thread at Drain.</summary>
        public QueuedSyncContext Context { get; }

        /// <summary>Waits for pending saves, then runs everything the view model's captured context
        /// queued during them — the flush-plus-pump the flaky SelectingQuotaPages test needs.</summary>
        public async Task SettleAsync()
        {
            await Session.FlushAsync();
            Context.Drain();
        }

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

    /// <summary>Round 4 (handoff 1): the same private helper the Agy-composition and OpenCode-chart
    /// wiring tests keep — queues every Post, runs nothing until the test calls <see cref="Drain"/>.
    /// Installed around the view model's construction so it captures this context as its UI context;
    /// restoring the test thread's own context afterwards means the test's awaits never block on it.
    /// Send throws because the settings sync must post (F23), and a re-posting body is failed fast by
    /// the drain guard instead of hanging the run.</summary>
    private sealed class QueuedSyncContext : SynchronizationContext
    {
        private const int DrainGuard = 64;

        private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queue = new();
        private int _postCount;

        /// <summary>Total Post calls received, from any thread.</summary>
        public int PostCount => Volatile.Read(ref _postCount);

        /// <summary>Callbacks queued and not yet drained.</summary>
        public int PendingCount => _queue.Count;

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _postCount);
            _queue.Enqueue((d, state));
        }

        public override void Send(SendOrPostCallback d, object? state) =>
            throw new InvalidOperationException("The settings sync must Post to the captured context, never Send (F23).");

        /// <summary>Runs the queued callbacks FIFO on the calling thread WITHOUT installing this
        /// context — the drained body must not depend on Current.</summary>
        public void Drain()
        {
            for (var run = 0; _queue.TryDequeue(out var item); run++)
            {
                if (run >= DrainGuard)
                {
                    throw new InvalidOperationException(
                        "The settings sync re-posted to its own context: the queue never drains (re-post loop).");
                }

                item.Callback(item.State);
            }
        }
    }
}
