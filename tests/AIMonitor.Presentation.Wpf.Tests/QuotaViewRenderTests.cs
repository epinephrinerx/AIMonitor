using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AIMonitor.Application.Providers;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Controls;
using AIMonitor.Presentation.Wpf.Theme;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-027 E20 (Inspector B): realized-window tests for the quota view — MainWindow / SettingsDialog
/// opened the way the existing WPF tests open them (WpfTestHost STA host, ShowOffscreen, Realize,
/// FindName). Each test builds its view model AND window on the host dispatcher thread (inside
/// Run/RunAsync), so like the app the view model captures a real UI context and the settings sync
/// posts are drained by the same dispatcher pump as the layout. Expected values come from the spec
/// and its decisions only (§5.6): E13 (QuotaEmptyMessage "No quota data yet" visible only on an
/// empty quota page, collapsed on a page with sections and in service view), Q4/Q8 (on a quota page
/// every named non-gauge element of the content panel is collapsed while in service view the
/// elements with data show as without R-027; a section has a 16×16 ServiceLogoView before its
/// heading only when ProviderId is set), E15 (a long E5 heading trims to an ellipsis inside the row
/// — TextTrimming and layout facts, not pixels), E16 (ServiceLogoView repaints after a ThemeManager
/// switch and not after unload — before/after bitmaps + the subscription itself) and Q2 (the "Main
/// window view" label + MainViewComboBox come right after the Gauge size row). Windows close and the
/// theme returns to the host's "dark" before every test ends.
/// </summary>
[Collection("Wpf")]
public sealed class QuotaViewRenderTests
{
    private static Meter SessionMeter() => new("session", "session", "Session", "5-hour window", 40.0);
    private static Meter WeeklyMeter() => new("weekly", "weekly", "Weekly", "All models", 30.0);

    // ── E13: QuotaEmptyMessage ────────────────────────────────────────────────────

    [Fact]
    public async Task E13_QuotaEmptyMessage_VisibleWithItsTextOnlyOnAnEmptyQuotaPage()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            // Startup in quota view, nothing loaded: E12 keeps SessionPage alone in Tabs and E6
            // selects it — an empty quota page → the E13 line shows, visible, with its exact text.
            // (ShowConnectionsAtStartup offscreen like MainWindowTests: the connections page would
            // replace the tab content, which is not what these content-panel rules are about.)
            var (vm, session, clients, disposeVm) = CreateViewModel(new AppSettings { MainView = "quota", ShowConnectionsAtStartup = false });
            var (window, close) = ShowMainWindow(vm, session);
            try
            {
                var empty = RequireElement(window, "QuotaEmptyMessage");
                Assert.Equal(Visibility.Visible, empty.Visibility);
                Assert.True(empty.IsVisible);
                Assert.Equal("No quota data yet", TextOf(empty));

                // A page with sections (a refresh gives the Session page Claude's meter) → collapsed,
                // while the gauge content itself renders.
                clients["claude"] = Snapshot("claude", configured: true, meters: [SessionMeter()]);
                await vm.RefreshAsync();
                WpfTestHost.Realize(window);
                Assert.NotEmpty(vm.SessionPage.MeterSections);
                Assert.Equal(Visibility.Collapsed, empty.Visibility);
                Assert.False(empty.IsVisible);
                Assert.Contains("Claude", VisibleTexts(window));
                Assert.True(RequireElement(window, "GaugeRow").IsVisible);

                // Service view (same data, Claude selected): the quota empty line stays collapsed.
                vm.ApplyView(AppSettings.MainViewByService);
                vm.SelectedTabItem = vm.ClaudeTab;
                await session.FlushAsync();
                WpfTestHost.Realize(window);
                Assert.Equal(Visibility.Collapsed, empty.Visibility);
                Assert.False(empty.IsVisible);
            }
            finally
            {
                close();
                disposeVm();
            }
        });
    }

    // ── Q4/Q8: the content panel on a quota page vs the service view ─────────────

    [Fact]
    public async Task Q4_Q8_QuotaPage_CollapsesEveryNonGaugeElement_ServiceView_StillShowsErrorAndStats()
    {
        // Claude: configured with a meter, an error, a stat and a value note → in service view its
        // ErrorBanner, StatsRow and ValueNote are visible (exactly as without R-027; the configured
        // tab shows no setup card and the overview line stays hidden); the quota page collapses all
        // eleven named non-gauge elements and keeps the gauge sections.
        await WpfTestHost.RunAsync(async () =>
        {
            var (vm, session, clients, disposeVm) = CreateViewModel(new AppSettings { ShowConnectionsAtStartup = false });
            clients["claude"] = Snapshot(
                "claude",
                configured: true,
                meters: [SessionMeter()],
                error: "Token expired — sign in again",
                stats: [new Stat("Requests today", "128")],
                valueNote: "The service reports request counts, not tokens");
            clients["openai"] = Snapshot("openai", configured: true, meters: [SessionMeter()]);
            await vm.RefreshAsync();
            vm.ApplyView(AppSettings.MainViewByQuota);
            vm.SelectedTabItem = vm.SessionPage;
            await session.FlushAsync();

            var (window, close) = ShowMainWindow(vm, session);
            try
            {
                foreach (var name in new[]
                {
                    "ErrorBanner", "SetupCard", "OverviewEmptyMessage", "SupplementaryDetails",
                    "StatsRow", "HistoryNote", "DailyChartCard", "BreakdownRow", "ModelCard",
                    "ProjectCard", "ValueNote",
                })
                {
                    var element = RequireElement(window, name);
                    Assert.Equal(Visibility.Collapsed, element.Visibility); // Q8: collapsed, not removed
                    Assert.False(element.IsVisible);
                }

                var gaugeRow = RequireElement(window, "GaugeRow");
                Assert.True(gaugeRow.IsVisible); // the gauge/bar card itself stays
                // E5: Claude's section carries the error suffix in its heading; Codex's is the plain
                // ShortName — both prove the section (and its heading row) actually rendered.
                var texts = VisibleTexts(window);
                Assert.Contains("Codex", texts);
                Assert.Contains(texts, static t => t == "Claude — Token expired — sign in again");

                // Service view, the very same data: the elements with data show as before the change.
                vm.ApplyView(AppSettings.MainViewByService);
                vm.SelectedTabItem = vm.ClaudeTab;
                await session.FlushAsync();
                WpfTestHost.Realize(window);

                var errorBanner = RequireElement(window, "ErrorBanner");
                Assert.Equal(Visibility.Visible, errorBanner.Visibility);
                Assert.True(errorBanner.IsVisible);
                Assert.True(RequireElement(window, "StatsRow").IsVisible);
                Assert.True(RequireElement(window, "ValueNote").IsVisible);
                Assert.Equal(Visibility.Collapsed, RequireElement(window, "SetupCard").Visibility); // configured
                Assert.Equal(Visibility.Collapsed, RequireElement(window, "OverviewEmptyMessage").Visibility);
                Assert.True(gaugeRow.IsVisible);
            }
            finally
            {
                close();
                disposeVm();
            }
        });
    }

    // ── Q8: the section logo ───────────────────────────────────────────────────────

    [Fact]
    public async Task Q8_SectionsWithProviderId_GetA16LogoBeforeTheHeading_ServiceView_HasNoLogo()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            var (vm, session, clients, disposeVm) = CreateViewModel(new AppSettings { ShowConnectionsAtStartup = false });
            clients["claude"] = Snapshot("claude", configured: true, meters: [SessionMeter()]);
            clients["openai"] = Snapshot("openai", configured: true, meters: [SessionMeter(), WeeklyMeter()]);
            await vm.RefreshAsync();
            vm.ApplyView(AppSettings.MainViewByQuota);
            vm.SelectedTabItem = vm.SessionPage;
            await session.FlushAsync();

            var (window, close) = ShowMainWindow(vm, session);
            try
            {
                var content = RequireElement(window, "ProviderContentScrollViewer");

                // Q8: one visible 16×16 ServiceLogoView per section (both sections carry a
                // ProviderId: claude, openai).
                var logos = Descendants(content).OfType<ServiceLogoView>().Where(static l => l.IsVisible).ToList();
                Assert.Equal(2, logos.Count);
                foreach (var logo in logos)
                {
                    Assert.Equal(16.0, logo.ActualWidth, 1); // Q8: 16×16
                    Assert.Equal(16.0, logo.ActualHeight, 1);
                }

                foreach (var heading in new[] { "Claude", "Codex" })
                {
                    var text = Assert.Single(Descendants(content).OfType<TextBlock>(),
                        t => t.IsVisible && t.Text == heading);

                    // The logo on the heading's row sits BEFORE the heading text: its right edge is
                    // left of the text's left edge (the 6 px margin lives in that gap) and it shares
                    // the heading's vertical band. Transforms, not pixels.
                    var rowLogo = logos.Where(l =>
                    {
                        var p = l.TransformToVisual(text).Transform(new Point(0, 0));
                        return p.Y > -l.ActualHeight && p.Y < text.ActualHeight;
                    }).ToList();
                    var logo = Assert.Single(rowLogo);
                    var offset = logo.TransformToVisual(text).Transform(new Point(0, 0));
                    Assert.True(offset.X + logo.ActualWidth <= 0.5,
                        $"the {heading} logo must precede the heading text (origin offset {offset.X}).");
                }

                // Q8: a section with an empty ProviderId has none visible — the service view keeps
                // ProviderId "" on its sections (asserted in MainViewTests), and the same content
                // panel then shows no realized logo.
                vm.ApplyView(AppSettings.MainViewByService);
                vm.SelectedTabItem = vm.ClaudeTab;
                await session.FlushAsync();
                WpfTestHost.Realize(window);
                Assert.DoesNotContain(
                    Descendants(content).OfType<ServiceLogoView>(),
                    static l => l.IsVisible);
            }
            finally
            {
                close();
                disposeVm();
            }
        });
    }

    // ── E15: the long E5 heading trims inside the row ─────────────────────────────

    [Fact]
    public async Task E15_LongE5HeadingAtANarrowWindow_TrimsWithAnEllipsisInsideTheRow()
    {
        // E5 hand: a configured service with meters AND an error → Heading = ShortName + " — " + the
        // error trimmed per E9; a 60-char error stays 60 → heading = "Claude — " + 60 × 'E'.
        // Startup quota view (E6: SessionPage selected); the narrow window forces E15 trimming.
        var error60 = new string('E', 60);
        var heading = "Claude — " + error60;

        await WpfTestHost.RunAsync(async () =>
        {
            var (vm, session, clients, disposeVm) = CreateViewModel(new AppSettings { MainView = "quota", ShowConnectionsAtStartup = false });
            clients["claude"] = Snapshot("claude", configured: true, meters: [SessionMeter()], error: error60);
            await vm.RefreshAsync();
            var (window, close) = ShowMainWindow(vm, session, width: 300);
            try
            {
                var content = RequireElement(window, "ProviderContentScrollViewer");
                var text = Assert.Single(Descendants(content).OfType<TextBlock>(),
                    t => t.IsVisible && t.Text == heading);

                // E15: one line with ellipsis trimming.
                Assert.Equal(TextTrimming.CharacterEllipsis, text.TextTrimming);

                // Layout facts, not pixels: the rendered block never exceeds its row, and the row
                // fits inside the content viewport at this window width.
                var row = (FrameworkElement)VisualTreeHelper.GetParent(text)!;
                Assert.True(text.ActualWidth <= row.ActualWidth + 0.5,
                    $"the heading block ({text.ActualWidth}) must not run past its row ({row.ActualWidth}).");
                var viewport = Assert.IsType<ScrollViewer>(content);
                Assert.True(row.ActualWidth <= viewport.ViewportWidth + 0.5,
                    $"the heading row ({row.ActualWidth}) must stay inside the viewport ({viewport.ViewportWidth}).");

                // The full text needs more width than the block got → with CharacterEllipsis WPF
                // ends the drawn line with "…" (no pixels read).
                var dpi = VisualTreeHelper.GetDpi(text);
                var full = new FormattedText(
                    text.Text,
                    CultureInfo.CurrentUICulture,
                    text.FlowDirection,
                    new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch),
                    text.FontSize,
                    Brushes.Black,
                    dpi.PixelsPerDip);
                Assert.True(full.WidthIncludingTrailingWhitespace > text.ActualWidth + 0.5,
                    $"the heading ({full.WidthIncludingTrailingWhitespace}) should not fit its {text.ActualWidth}-wide block.");
            }
            finally
            {
                close();
                disposeVm();
            }
        });
    }

    // ── E16: the logo repaints after a theme switch, not after unload ─────────────

    [Fact]
    public async Task E16_ServiceLogoView_RepaintsOnThemeChange_AndNotAfterUnload()
    {
        await WpfTestHost.RunAsync(async () =>
        {
            // The host starts on "dark"; realized as a plain content window like the Supplementary
            // render test (a realized ServiceLogoView, ProviderId openai → the Codex mark). The
            // subscription is checked per instance (reference), so logos other tests left un-drained
            // cannot skew this test's facts.
            var logo = new ServiceLogoView { ProviderId = "openai", ServiceName = "Codex" };
            Assert.False(LogoSubscribed(logo)); // not even constructed-loaded yet
            var window = new Window { Content = logo, Width = 120, Height = 120 };
            var offscreen = WpfTestHost.ShowOffscreen(window);
            try
            {
                Assert.True(logo.IsVisible);
                var dark = RenderLogo(logo);
                Assert.True(HasInk(dark), "the realized Codex logo must draw pixels");
                Assert.True(LogoSubscribed(logo)); // E16: subscribed to the theme manager while realized

                // Theme switch → the D17 InvalidateVisual → the live tree repaints: pump the
                // dispatcher so posted work and render passes run, then compare the rendered ink.
                ThemeManager.Instance.ApplyTheme("light");
                await PumpRenderAsync(window);
                var light = RenderLogo(logo);
                Assert.True(Differ(dark, light), "the Codex logo ink must change when the theme switches");

                // Unload → unsubscribed: the next switch must not reach it any more (nothing
                // repaints it, and no handler leaks on the singleton). WPF raises Unloaded during the
                // teardown the dispatcher runs after Close, so pump before reading the subscription.
                offscreen.Dispose(); // window.Close() → Unloaded
                offscreen = null;
                Assert.False(logo.IsVisible);
                await PumpRenderAsync(window);
                Assert.False(LogoSubscribed(logo)); // E16: the handler is gone
                ThemeManager.Instance.ApplyTheme("dark");
                await PumpRenderAsync(window);
            }
            finally
            {
                try
                {
                    offscreen?.Dispose(); // no-op when the unload path already closed it
                }
                catch
                {
                }

                ThemeManager.Instance.ApplyTheme("dark"); // leave the shared host as its fixture found it
            }
        });
    }

    // ── Q2: the Main window view row sits right after the Gauge size row ──────────

    [Fact]
    public void Q2_SettingsDialog_MainViewRowComesRightAfterTheGaugeSizeRow()
    {
        var initial = new AppSettings();
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        WpfTestHost.Run(() =>
        {
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var gaugeCombo = dialog.FindName("GaugeSizeComboBox") as ComboBox;
            var mainCombo = dialog.FindName("MainViewComboBox") as ComboBox;
            Assert.NotNull(gaugeCombo);
            Assert.NotNull(mainCombo);
            Assert.True(gaugeCombo.IsVisible, "the Gauge size row must be realized for the order check");
            Assert.True(mainCombo.IsVisible, "the Main window view row must be realized for the order check");

            // Q2: the row controls are children of the dialog's appearance rows panel. The
            // "Main window view" label sits directly before the MainViewComboBox (their row), and
            // between the Gauge size combo and that label only plain TextBlocks (the gauge-size
            // note) may sit — no other row's control and no second label — so the Main window view
            // row is the row right after the Gauge size row.
            var mainParent = VisualTreeHelper.GetParent(mainCombo);
            var gaugeParent = VisualTreeHelper.GetParent(gaugeCombo);
            var panel = Assert.IsType<StackPanel>(mainParent);
            Assert.Same(gaugeParent, panel);
            var iGauge = IndexOf(panel, gaugeCombo);
            var iMain = IndexOf(panel, mainCombo);
            Assert.True(iGauge >= 0 && iMain > iGauge, "MainViewComboBox must come after the Gauge size combo in the rows panel");

            var label = Assert.IsType<TextBlock>(panel.Children[iMain - 1]);
            Assert.Equal("Main window view", label.Text); // the label and the combo are one row

            for (var i = iGauge + 1; i < iMain - 1; i++)
            {
                var between = Assert.IsType<TextBlock>(panel.Children[i]); // notes only — no inserted control/panel row
                Assert.NotEqual("Main window view", between.Text); // and no earlier start of the row
            }
        });
    }

    private static int IndexOf(Panel panel, UIElement child)
    {
        for (var i = 0; i < panel.Children.Count; i++)
        {
            if (ReferenceEquals(panel.Children[i], child))
            {
                return i;
            }
        }

        return -1;
    }

    // ── helpers ────────────────────────────────────────────────────────────────────

    /// <summary>The view model + session behind three dictionary-fed provider clients (the
    /// MainViewTests fixture shape), built on the calling thread — every caller is inside
    /// WpfTestHost.Run/RunAsync, so like the app the view model captures the dispatcher's UI
    /// context and its settings sync posts drain under the same pump as the layout.</summary>
    private static (MainWindowViewModel Vm, SettingsSession Session, Dictionary<string, ProviderSnapshot> Snapshots, Action Dispose)
        CreateViewModel(AppSettings initial)
    {
        var snapshots = new Dictionary<string, ProviderSnapshot>
        {
            ["claude"] = new("claude", configured: false),
            ["openai"] = new("openai", configured: false),
            ["agy"] = new("agy", configured: false),
        };
        var coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase(
        [
            new ProviderClientRegistration("claude", new SnapshotClient(snapshots, "claude")),
            new ProviderClientRegistration("openai", new SnapshotClient(snapshots, "openai")),
            new ProviderClientRegistration("agy", new SnapshotClient(snapshots, "agy")),
        ]));
        var store = new BlockingSettingsStore(initial);
        store.Release(); // any attempted save completes and is recorded
        var session = new SettingsSession(store, initial);
        var vm = new MainWindowViewModel(coordinator, session);
        return (vm, session, snapshots, () =>
        {
            session.Dispose();
            _ = coordinator.DisposeAsync();
        }
        );
    }

    private static ProviderSnapshot Snapshot(
        string id,
        bool configured,
        IReadOnlyList<Meter>? meters = null,
        string error = "",
        IReadOnlyList<Stat>? stats = null,
        string valueNote = "")
        => new(id, configured: configured, meters: meters ?? [], error: error, stats: stats ?? [], valueNote: valueNote);

    private sealed class SnapshotClient(Dictionary<string, ProviderSnapshot> snapshots, string id) : IProviderQuotaClient
    {
        public Task<ProviderSnapshot> GetSnapshotAsync(ProviderSnapshotRequest request, CancellationToken cancellationToken)
            => Task.FromResult(snapshots[id]);
    }

    /// <summary>MainWindow shown offscreen the way MainWindowTests does; the returned action closes
    /// the window and releases the host guard. Must run on the host dispatcher (inside Run/RunAsync).</summary>
    private static (Window Window, Action Close) ShowMainWindow(
        MainWindowViewModel vm,
        SettingsSession session,
        double width = 900,
        double height = 700)
    {
        var window = new MainWindow(vm, session) { Width = width, Height = height };
        var offscreen = WpfTestHost.ShowOffscreen(window);
        return (window, () =>
        {
            try
            {
                window.Close();
            }
            catch
            {
                // already closed
            }

            offscreen.Dispose();
        }
        );
    }

    /// <summary>Runs the pending dispatcher work (settings-sync posts queue at Normal) and lets WPF
    /// complete a render/layout pass: two nested awaits at Loaded and Input priority so everything
    /// above each level — including Render-priority draws — runs before returning.</summary>
    private static async Task PumpRenderAsync(Window window)
    {
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Input);
        await Task.Yield();
    }

    private static FrameworkElement RequireElement(Window window, string name)
    {
        var element = window.FindName(name) as FrameworkElement;
        Assert.NotNull(element); // the spec names these elements inside the window
        return element;
    }

    private static IEnumerable<DependencyObject> Children(DependencyObject node)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            yield return VisualTreeHelper.GetChild(node, i);
        }
    }

    /// <summary>Depth-first document order over the realized visual tree.</summary>
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in Children(root))
        {
            yield return child;
            foreach (var nested in Descendants(child))
            {
                yield return nested;
            }
        }
    }

    private static List<string> VisibleTexts(Window window) =>
        Descendants(window).OfType<TextBlock>().Where(static t => t.IsVisible).Select(static t => t.Text).ToList();

    /// <summary>The E13 line's text whether QuotaEmptyMessage is the TextBlock itself or its host.</summary>
    private static string TextOf(FrameworkElement element) =>
        element is TextBlock direct
            ? direct.Text
            : string.Concat(Descendants(element).OfType<TextBlock>().Select(static t => t.Text));

    // E16 helpers.

    /// <summary>True while the given logo instance has a handler on the theme manager — every
    /// delegate field of the singleton is inspected and matched by reference, so the fact does not
    /// depend on private naming nor on logos other tests may still have queued to unsubscribe.
    /// A logo that missed E16's unsubscribe keeps its handler here after its window closed.</summary>
    private static bool LogoSubscribed(ServiceLogoView logo)
    {
        var manager = ThemeManager.Instance;
        foreach (var field in manager.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
        {
            if (field.GetValue(manager) is not MulticastDelegate multicast)
            {
                continue;
            }

            foreach (var handler in multicast.GetInvocationList())
            {
                if (ReferenceEquals(handler.Target, logo))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Renders the logo as realized (it stretches to the host, and its natural DesiredSize
    /// is 0×0 — Q8's 16×16 is checked in the quota-page test, not forced here so the committed
    /// render content of the live tree is what the bitmap compares capture).</summary>
    private static byte[] RenderLogo(ServiceLogoView logo)
    {
        var width = Math.Max(1, (int)Math.Ceiling(logo.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(logo.ActualHeight));
        var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(logo);
        var pixels = new byte[width * height * 4];
        rtb.CopyPixels(pixels, width * 4, 0);
        return pixels;
    }

    private static bool HasInk(byte[] pixels)
    {
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool Differ(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
        {
            return true;
        }

        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
            {
                return true;
            }
        }

        return false;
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
