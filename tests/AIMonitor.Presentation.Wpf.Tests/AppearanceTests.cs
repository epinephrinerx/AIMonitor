using System.Windows;
using System.Windows.Controls;
using AIMonitor.Application.Providers;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Presentation.Wpf.Tray;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-026/R-028 phase 1 (spec S2, S4, S5, S6, D2, D13, D14, D16, D20): the Appearance settings preview/save/cancel
/// like WidgetPages, reach both view models through LiveSettingsApplier and AppearanceApplier, and MeterSizing and
/// MainWindowViewModel carry the spec's exact metrics. Expected values come from the spec only.
/// </summary>
public sealed class AppearanceTests
{
    // ---- S2: SettingsViewModel preview / save / cancel ----

    [Fact]
    public void SettingsViewModel_InitialisesMeterStyleAndGaugeSizeFromTheEntrySettings()
    {
        // S2: both properties start at the entry settings' values.
        var entry = new AppSettings { MeterStyle = "bar", GaugeSize = "small" };
        using var session = new SettingsSession(new FakeSettingsStore(entry), entry);

        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        Assert.Equal("bar", vm.MeterStyle);
        Assert.Equal("small", vm.GaugeSize);
    }

    [Fact]
    public void SettingsViewModel_DefaultEntry_GivesGaugeAndLarge()
    {
        // S1 defaults surface in S2: an unconfigured install shows "Gauge · default" / "Large · default".
        var initial = new AppSettings();
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        Assert.Equal(AppSettings.MeterStyleGauge, vm.MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, vm.GaugeSize);
    }

    [Fact]
    public void Appearance_PreviewLive_SamePathAsWidgetPages_WithoutTouchingSessionOrStore()
    {
        // S2: changing either value previews immediately, like WidgetPages does (R-025).
        var initial = new AppSettings();
        var store = new FakeSettingsStore(initial);
        using var session = new SettingsSession(store, initial);
        var previews = new List<AppSettings>();

        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), previews.Add);
        Assert.Equal(AppSettings.MeterStyleGauge, vm.MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, vm.GaugeSize);

        vm.MeterStyle = "bar";
        Assert.Equal("bar", previews[^1].MeterStyle);
        Assert.Equal("bar", vm.MeterStyle);

        vm.GaugeSize = "medium";
        Assert.Equal("medium", previews[^1].GaugeSize);
        Assert.Equal(AppSettings.MeterStyleGauge, session.Current.MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, session.Current.GaugeSize);
        Assert.Null(store.SavedSettings);
    }

    [Fact]
    public async Task Appearance_SavePersistsBothValues()
    {
        // S2: Save writes MeterStyle and GaugeSize into the store and the session.
        var initial = new AppSettings();
        var store = new FakeSettingsStore(initial);
        using var session = new SettingsSession(store, initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), _ => { })
        {
            MeterStyle = "bar",
            GaugeSize = "medium",
        };

        await vm.SaveAsync();

        Assert.Equal("bar", store.SavedSettings!.MeterStyle);
        Assert.Equal("medium", store.SavedSettings.GaugeSize);
        Assert.Equal("bar", session.Current.MeterStyle);
        Assert.Equal("medium", session.Current.GaugeSize);
    }

    [Fact]
    public void Appearance_CancelRestoresBothEntryValues()
    {
        // S2: Cancel previews the entry settings back, like WidgetPages.
        var initial = new AppSettings { MeterStyle = "gauge", GaugeSize = "large" };
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var previews = new List<AppSettings>();
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), previews.Add);

        vm.MeterStyle = "bar";
        vm.GaugeSize = "small";
        vm.Cancel();

        Assert.Equal(AppSettings.MeterStyleGauge, previews[^1].MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, previews[^1].GaugeSize);
    }

    [Fact]
    public void Appearance_CancelWithNonGaugeEntryValues_RestoresThoseValuesNotTheDefaults()
    {
        // S2: the entry values are restored, whatever they are.
        var initial = new AppSettings { MeterStyle = "bar", GaugeSize = "medium" };
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var previews = new List<AppSettings>();
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar(), previews.Add);

        vm.MeterStyle = "gauge";
        vm.GaugeSize = "large";
        vm.Cancel();

        Assert.Equal("bar", previews[^1].MeterStyle);
        Assert.Equal("medium", previews[^1].GaugeSize);
    }

    // ---- S5: MeterSizing table ----

    [Theory]
    [InlineData("large", 190.0, 12.0, 12.0, 10.0)] // S5 large → (190, 12, 12, 10)
    [InlineData("medium", 150.0, 9.0, 10.0, 8.0)] // S5 medium → (150, 9, 10, 8)
    [InlineData("small", 110.0, 6.0, 8.0, 6.0)] // S5 small → (110, 6, 8, 6)
    [InlineData("gauge", 190.0, 12.0, 12.0, 10.0)] // S5 "any other value → large"
    [InlineData("Large", 190.0, 12.0, 12.0, 10.0)] // S5 unknown, case-sensitive like WidgetPages
    [InlineData("", 190.0, 12.0, 12.0, 10.0)] // S5 unknown → large
    [InlineData("huge", 190.0, 12.0, 12.0, 10.0)] // S5 unknown → large
    public void MeterSizing_For_ReturnsTheSpecGeometry(string gaugeSize, double gaugeHeight, double barThickness, double padX, double padY)
    {
        var metrics = MeterSizing.For(gaugeSize);

        Assert.Equal(gaugeHeight, metrics.GaugeHeight);
        Assert.Equal(barThickness, metrics.BarThickness);
        Assert.Equal(padX, metrics.PadX);
        Assert.Equal(padY, metrics.PadY);
    }

    [Theory]
    [InlineData("large", 12.0, 11.0, 13.0, 15.0)] // D2 large → 12, 11, 13, 15
    [InlineData("medium", 12.0, 11.0, 12.0, 14.0)] // D2 medium → 12, 11, 12, 14
    [InlineData("small", 11.0, 10.0, 11.0, 13.0)] // D2 small → 11, 10, 11, 13
    [InlineData("other", 12.0, 11.0, 13.0, 15.0)] // D2 on S5: unknown → large's row
    public void MeterSizing_For_ReturnsTheSpecTextSizes(string gaugeSize, double severity, double reset, double barTitle, double barValue)
    {
        var metrics = MeterSizing.For(gaugeSize);

        Assert.Equal(severity, metrics.SeverityFont);
        Assert.Equal(reset, metrics.ResetFont);
        Assert.Equal(barTitle, metrics.BarTitleFont);
        Assert.Equal(barValue, metrics.BarValueFont);
    }

    // ---- S6: MainWindowViewModel state (D13: assert resulting state, not call counts) ----

    [Fact]
    public async Task MainWindowViewModel_BeforeAnyApplyAppearance_LooksLikeGaugeLarge()
    {
        // S6: before the first call the values equal gauge/large (the current look).
        await using var fixture = new MainViewModelFixture();
        var main = fixture.Main;

        Assert.False(main.IsBarStyle);
        Assert.Equal(190.0, main.GaugeHeight); // S5 large
        Assert.Equal(12.0, main.BarThickness); // S5 large
        Assert.Equal(new Thickness(12, 10, 12, 10), main.CardPadding); // S5 large padX/padY
    }

    [Theory]
    [InlineData("bar", "large", true, 190.0, 12.0, 12.0, 10.0)] // S5/S6
    [InlineData("bar", "medium", true, 150.0, 9.0, 10.0, 8.0)] // S5/S6
    [InlineData("bar", "small", true, 110.0, 6.0, 8.0, 6.0)] // S5/S6
    [InlineData("gauge", "medium", false, 150.0, 9.0, 10.0, 8.0)] // S6: gauge style keeps the sized metrics
    [InlineData("gauge", "large", false, 190.0, 12.0, 12.0, 10.0)] // S6: the default combination
    public async Task MainWindowViewModel_ApplyAppearance_SetsTheSpecState(string meterStyle, string gaugeSize, bool isBar, double gaugeHeight, double barThickness, double padX, double padY)
    {
        // S6 + D13: the resulting state on MainWindowViewModel; numbers hand-copied from the S5 table.
        await using var fixture = new MainViewModelFixture();

        fixture.Main.ApplyAppearance(meterStyle, gaugeSize);

        Assert.Equal(isBar, fixture.Main.IsBarStyle);
        Assert.Equal(gaugeHeight, fixture.Main.GaugeHeight);
        Assert.Equal(barThickness, fixture.Main.BarThickness);
        Assert.Equal(new Thickness(padX, padY, padX, padY), fixture.Main.CardPadding);
    }

    [Fact]
    public async Task MainWindowViewModel_ApplyAppearance_JunkValues_FallBackToGaugeLargeLikeNormalize()
    {
        // S5 "any other value → large"; S6 IsBarStyle is true only for exactly "bar". (S1 normalises
        // persisted settings; this asserts the view model is safe even when handed raw values.)
        await using var fixture = new MainViewModelFixture();

        fixture.Main.ApplyAppearance("BAR", "huge");

        Assert.False(fixture.Main.IsBarStyle);
        Assert.Equal(190.0, fixture.Main.GaugeHeight);
        Assert.Equal(12.0, fixture.Main.BarThickness);
        Assert.Equal(new Thickness(12, 10, 12, 10), fixture.Main.CardPadding);
    }

    [Theory]
    [InlineData("medium", 12.0, 11.0, 12.0, 14.0)] // D2 medium → 12, 11, 12, 14
    [InlineData("small", 11.0, 10.0, 11.0, 13.0)] // D2 small → 11, 10, 11, 13
    public async Task MainWindowViewModel_ApplyAppearance_SetsTheSpecTextSizes(string gaugeSize, double severity, double reset, double barTitle, double barValue)
    {
        // D20/D2: the view model exposes MeterMetrics' text sizes after ApplyAppearance (D13: resulting state).
        // Values hand-copied from the D2 rows: SeverityFont, ResetFont, BarTitleFont, BarValueFont.
        await using var fixture = new MainViewModelFixture();

        fixture.Main.ApplyAppearance("gauge", gaugeSize);

        Assert.Equal(severity, fixture.Main.SeverityFont);
        Assert.Equal(reset, fixture.Main.ResetFont);
        Assert.Equal(barTitle, fixture.Main.BarTitleFont);
        Assert.Equal(barValue, fixture.Main.BarValueFont);
    }

    [Fact]
    public async Task MainWindowViewModel_ApplyAppearance_RaisesNotificationsOnlyWhenValuesChange()
    {
        // S6: change notifications only when a value changes.
        await using var fixture = new MainViewModelFixture();
        var main = fixture.Main;
        var changes = new List<string?>();
        main.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        main.ApplyAppearance("gauge", "large"); // S6: the state already equals gauge/large → nothing fires
        Assert.Empty(changes);

        main.ApplyAppearance("gauge", "large"); // still unchanged
        Assert.Empty(changes);

        changes.Clear();
        main.ApplyAppearance("bar", "medium");
        Assert.Contains(nameof(MainWindowViewModel.IsBarStyle), changes);
        Assert.Contains(nameof(MainWindowViewModel.GaugeHeight), changes);
        Assert.Contains(nameof(MainWindowViewModel.BarThickness), changes);
        Assert.Contains(nameof(MainWindowViewModel.CardPadding), changes);

        changes.Clear();
        main.ApplyAppearance("bar", "medium"); // identical again → nothing fires
        Assert.Empty(changes);

        changes.Clear();
        main.ApplyAppearance("gauge", "medium"); // style only: the size metrics stay put (S5 medium == medium)
        Assert.Contains(nameof(MainWindowViewModel.IsBarStyle), changes);
        Assert.DoesNotContain(nameof(MainWindowViewModel.GaugeHeight), changes);
        Assert.DoesNotContain(nameof(MainWindowViewModel.BarThickness), changes);
        Assert.DoesNotContain(nameof(MainWindowViewModel.CardPadding), changes);
    }

    [Fact]
    public async Task MainWindowViewModel_SizeChangeLargeToMedium_NotifiesExactlyTheChangedProperties()
    {
        // D20: large → medium raises PropertyChanged for exactly the properties whose value changed.
        // Hand (S5/D2): GaugeHeight 190→150, BarThickness 12→9, CardPadding (12,10)→(10,8),
        // BarTitleFont 13→12, BarValueFont 15→14 — five changes. SeverityFont 12→12 and ResetFont 11→11
        // are equal at large and medium (D2) and IsBarStyle stays gauge (S6) → no notification for them.
        await using var fixture = new MainViewModelFixture();
        var main = fixture.Main;
        main.ApplyAppearance("gauge", "large"); // the baseline state (S6: fresh equals gauge/large)

        var raised = new List<string>();
        main.PropertyChanged += (_, e) => raised.Add(e.PropertyName!);

        main.ApplyAppearance("gauge", "medium");

        // Ordinal-sorted; set equality with duplicates kept, so a repeated or extra notification fails too.
        string[] expected =
        [
            nameof(MainWindowViewModel.BarThickness),
            nameof(MainWindowViewModel.BarTitleFont),
            nameof(MainWindowViewModel.BarValueFont),
            nameof(MainWindowViewModel.CardPadding),
            nameof(MainWindowViewModel.GaugeHeight),
        ];
        Assert.Equal(expected, raised.OrderBy(static n => n, StringComparer.Ordinal));
        Assert.DoesNotContain(nameof(MainWindowViewModel.SeverityFont), raised);
        Assert.DoesNotContain(nameof(MainWindowViewModel.ResetFont), raised);
        Assert.DoesNotContain(nameof(MainWindowViewModel.IsBarStyle), raised);
    }

    [Fact]
    public async Task MainWindowViewModel_SizeChangeMediumToSmall_NotifiesExactlyTheChangedProperties()
    {
        // D20: medium → small also raises SeverityFont and ResetFont, which were silent large→medium.
        // Hand (S5/D2): GaugeHeight 150→110, BarThickness 9→6, CardPadding (10,8)→(8,6),
        // BarTitleFont 12→11, BarValueFont 14→13, SeverityFont 12→11, ResetFont 11→10 — seven changes;
        // IsBarStyle stays gauge → not notified.
        await using var fixture = new MainViewModelFixture();
        var main = fixture.Main;
        main.ApplyAppearance("gauge", "medium"); // the baseline state

        var raised = new List<string>();
        main.PropertyChanged += (_, e) => raised.Add(e.PropertyName!);

        main.ApplyAppearance("gauge", "small");

        string[] expected =
        [
            nameof(MainWindowViewModel.BarThickness),
            nameof(MainWindowViewModel.BarTitleFont),
            nameof(MainWindowViewModel.BarValueFont),
            nameof(MainWindowViewModel.CardPadding),
            nameof(MainWindowViewModel.GaugeHeight),
            nameof(MainWindowViewModel.ResetFont),
            nameof(MainWindowViewModel.SeverityFont),
        ];
        Assert.Equal(expected, raised.OrderBy(static n => n, StringComparer.Ordinal));
        Assert.Contains(nameof(MainWindowViewModel.SeverityFont), raised);
        Assert.Contains(nameof(MainWindowViewModel.ResetFont), raised);
        Assert.DoesNotContain(nameof(MainWindowViewModel.IsBarStyle), raised);
    }

    // ---- S4: LiveSettingsApplier ----

    [Fact]
    public async Task LiveSettingsApplier_EveryApplyDrivesTheMainWindowAppearanceState()
    {
        // S4 + D13: after each Apply the main view model shows exactly the applied combination.
        await using var fixture = new ApplierFixture(new AppSettings());

        fixture.Applier.Apply(new AppSettings { MeterStyle = "bar", GaugeSize = "medium" });
        Assert.True(fixture.Main.IsBarStyle);
        Assert.Equal(150.0, fixture.Main.GaugeHeight); // S5 medium
        Assert.Equal(9.0, fixture.Main.BarThickness); // S5 medium
        Assert.Equal(new Thickness(10, 8, 10, 8), fixture.Main.CardPadding); // S5 medium padX/padY

        fixture.Applier.Apply(new AppSettings { MeterStyle = "gauge", GaugeSize = "small" });
        Assert.False(fixture.Main.IsBarStyle);
        Assert.Equal(110.0, fixture.Main.GaugeHeight); // S5 small
        Assert.Equal(6.0, fixture.Main.BarThickness); // S5 small
        Assert.Equal(new Thickness(8, 6, 8, 6), fixture.Main.CardPadding); // S5 small padX/padY
    }

    [Fact]
    public async Task LiveSettingsApplier_MeterStyleChange_ReappliesTheWidget()
    {
        // S4: MeterStyle joins the widget change check, so a style change calls WidgetViewModel.ApplySettings.
        await using var fixture = new ApplierFixture(new AppSettings());

        fixture.Applier.Apply(new AppSettings());
        Assert.Equal(1, fixture.Widget.ApplySettingsCallCount); // the first apply always runs (pre-existing behaviour)
        Assert.False(fixture.Widget.IsBarStyle);

        fixture.Applier.Apply(new AppSettings { MeterStyle = "bar" });

        Assert.Equal(2, fixture.Widget.ApplySettingsCallCount);
        Assert.True(fixture.Widget.IsBarStyle);
    }

    [Fact]
    public async Task LiveSettingsApplier_GaugeSizeChange_LeavesTheWidgetUntouched()
    {
        // S4: GaugeSize does not affect the widget; it joins no change check.
        await using var fixture = new ApplierFixture(new AppSettings());

        fixture.Applier.Apply(new AppSettings());
        var before = fixture.Widget.ApplySettingsCallCount;
        Assert.Equal(190.0, fixture.Main.GaugeHeight); // S5 large before any size change

        fixture.Applier.Apply(new AppSettings { GaugeSize = "small" });

        Assert.Equal(before, fixture.Widget.ApplySettingsCallCount);
        Assert.Equal(110.0, fixture.Main.GaugeHeight); // S5 small: the main window still updates
    }

    [Fact]
    public async Task LiveSettingsApplier_RepeatedApplyWithSameAppearance_DoesNotRearrangeTheWidget()
    {
        // S4: only a tracked change re-applies the widget (same guard style as the R-025 WidgetPages test).
        await using var fixture = new ApplierFixture(new AppSettings());

        fixture.Applier.Apply(new AppSettings()); // first apply always runs (pre-existing behaviour)
        Assert.Equal(1, fixture.Widget.ApplySettingsCallCount);

        fixture.Applier.Apply(new AppSettings { MeterStyle = "bar", GaugeSize = "small" }); // a tracked style change
        Assert.Equal(2, fixture.Widget.ApplySettingsCallCount);

        fixture.Applier.Apply(new AppSettings { MeterStyle = "bar", GaugeSize = "small" }); // identical
        fixture.Applier.Apply(new AppSettings { MeterStyle = "bar", GaugeSize = "medium" }); // size is not tracked (S4)
        Assert.Equal(2, fixture.Widget.ApplySettingsCallCount);

        fixture.Applier.Apply(new AppSettings { MeterStyle = "gauge", GaugeSize = "medium" });
        Assert.Equal(3, fixture.Widget.ApplySettingsCallCount);
        Assert.False(fixture.Widget.IsBarStyle);
    }

    // ---- D16: AppearanceApplier reaches the main window ----

    [Fact]
    public async Task AppearanceApplier_WithMainViewModel_ApplyDrivesMainWindowAppearance_EveryTime()
    {
        // D16: AppearanceApplier gains a last optional ctor parameter MainWindowViewModel? mainViewModel = null
        // and Apply calls mainViewModel?.ApplyAppearance(settings.MeterStyle, settings.GaugeSize) every time
        // (after the theme step). App.xaml.cs passes _mainViewModel, so a settings preview reaches the main window.
        // Hand (S5/S6): bar + small → IsBarStyle true (only "bar"), GaugeHeight 110 (small row);
        // then gauge + large → false / 190, proving every Apply re-drives, not only a changed one.
        // Fails (does not even compile) until the D16 constructor lands — expected per the decision note.
        await using var fixture = new MainViewModelFixture();
        var applier = new AppearanceApplier(_ => { }, null, (_, _) => { }, 0, 0, fixture.Main);

        applier.Apply(new AppSettings { MeterStyle = AppSettings.MeterStyleBar, GaugeSize = AppSettings.GaugeSizeSmall });

        Assert.True(fixture.Main.IsBarStyle);
        Assert.Equal(110.0, fixture.Main.GaugeHeight); // S5 small

        applier.Apply(new AppSettings { MeterStyle = AppSettings.MeterStyleGauge, GaugeSize = AppSettings.GaugeSizeLarge });

        Assert.False(fixture.Main.IsBarStyle);
        Assert.Equal(190.0, fixture.Main.GaugeHeight); // S5 large
    }

    // ---- D14: Settings dialog Appearance combos ----

    [Fact]
    public void SettingsDialog_AppearanceComboBoxes_ExistByNameWithTheSpecTagsInOrder()
    {
        // S3/D14: MeterStyleComboBox "Gauge · default"(gauge), "Bar"(bar); GaugeSizeComboBox
        // "Large · default"(large), "Medium"(medium), "Small"(small) — Tags in order, existing dialog style.
        var initial = new AppSettings();
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        WpfTestHost.Run(() =>
        {
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var meterStyle = dialog.FindName("MeterStyleComboBox") as ComboBox;
            Assert.NotNull(meterStyle);
            Assert.Equal(["gauge", "bar"], TagValues(meterStyle));

            var gaugeSize = dialog.FindName("GaugeSizeComboBox") as ComboBox;
            Assert.NotNull(gaugeSize);
            Assert.Equal(["large", "medium", "small"], TagValues(gaugeSize));
        });
    }

    [Fact]
    public void SettingsDialog_AppearanceComboBoxes_SelectionAndViewModelStayInSync()
    {
        // S2/S3/D14: the combos reflect the view model and drive it back (SelectedValuePath="Tag", bound).
        var initial = new AppSettings();
        using var session = new SettingsSession(new FakeSettingsStore(initial), initial);
        var vm = new SettingsViewModel(session, new FakeStartupRegistrar());

        WpfTestHost.Run(() =>
        {
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var meterStyle = (ComboBox)dialog.FindName("MeterStyleComboBox")!;
            var gaugeSize = (ComboBox)dialog.FindName("GaugeSizeComboBox")!;
            Assert.Equal("Tag", meterStyle.SelectedValuePath);
            Assert.Equal("Tag", gaugeSize.SelectedValuePath);
            Assert.Equal(AppSettings.MeterStyleGauge, meterStyle.SelectedValue); // defaults selected
            Assert.Equal(AppSettings.GaugeSizeLarge, gaugeSize.SelectedValue);

            meterStyle.SelectedItem = meterStyle.Items[1];
            gaugeSize.SelectedItem = gaugeSize.Items[2];
            Assert.Equal("bar", vm.MeterStyle);
            Assert.Equal("small", vm.GaugeSize);

            vm.GaugeSize = "medium";
            Assert.Equal("medium", gaugeSize.SelectedValue);
        });
    }

    private static IEnumerable<string?> TagValues(ItemsControl combo) =>
        combo.Items.OfType<ComboBoxItem>().Select(item => item.Tag as string);

    /// <summary>A MainWindowViewModel with no live data, enough for appearance state assertions.</summary>
    private sealed class MainViewModelFixture : IAsyncDisposable
    {
        private readonly LatestRefreshCoordinator _coordinator;
        private readonly SettingsSession _session;

        public MainViewModelFixture()
        {
            _coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase([]));
            var initial = new AppSettings();
            _session = new SettingsSession(new BlockingSettingsStore(initial), initial);
            Main = new MainWindowViewModel(_coordinator, _session);
        }

        public MainWindowViewModel Main { get; }

        public async ValueTask DisposeAsync()
        {
            _session.Dispose();
            await _coordinator.DisposeAsync();
        }
    }

    /// <summary>MainWindowViewModel + WidgetViewModel behind one LiveSettingsApplier (S4 wiring).</summary>
    private sealed class ApplierFixture : IAsyncDisposable
    {
        private readonly LatestRefreshCoordinator _coordinator;
        private readonly SettingsSession _session;

        public ApplierFixture(AppSettings initial)
        {
            _coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase([]));
            _session = new SettingsSession(new BlockingSettingsStore(initial), initial);
            Main = new MainWindowViewModel(_coordinator, _session);
            Widget = new WidgetViewModel([new ProviderTabViewModel("claude", "Claude")]);
            Applier = new LiveSettingsApplier(
                widgetViewModel: Widget,
                mainViewModel: Main,
                createTray: () => new NullTrayHost(),
                setRefreshInterval: _ => { },
                isAnyWindowVisible: () => true,
                showDashboard: () => { });
        }

        public MainWindowViewModel Main { get; }

        public WidgetViewModel Widget { get; }

        public LiveSettingsApplier Applier { get; }

        public async ValueTask DisposeAsync()
        {
            Applier.Shutdown();
            _session.Dispose();
            await _coordinator.DisposeAsync();
        }
    }

    private sealed class FakeSettingsStore(AppSettings initial) : ISettingsStore
    {
        public bool Exists => true;
        public AppSettings? SavedSettings { get; private set; }

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(initial);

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

    private sealed class NullTrayHost : ITrayHost
    {
        public void UpdateReadings(IEnumerable<TrayReading> readings)
        {
        }

        public void Dispose()
        {
        }
    }
}
