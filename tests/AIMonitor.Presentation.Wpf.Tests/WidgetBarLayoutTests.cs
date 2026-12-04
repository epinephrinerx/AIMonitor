using AIMonitor.Application.Settings;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-028 phase 1 (spec S9 / D12 / D20, S10): WidgetLayout.ComputeBars and the widget's bar path.
/// All expected numbers are hand-calculated from the S9 definitions with the existing constants
/// Margin = 11, Gap = 6, FramePad = 5 and the spec's BarTrack = 6, at header 16, line 12:
/// room = h − (11 + 16 + 5) − 11 − footer, footer = 12 + 4 = 16 when hasStatus;
/// full = 2·5 + 12 + 3 + 6 + 3 + 12 = 46; compact = 2·5 + 12 + 3 + 6 = 31;
/// fit(n) = max(0, floor((room + 6) / (n + 6))).
/// </summary>
public sealed class WidgetBarLayoutTests
{
    private const double Header = 16.0;
    private const double Line = 12.0;
    private const double Full = 46.0; // hand: 2·FramePad(5) + 12 + 3 + BarTrack(6) + 3 + 12
    private const double Compact = 31.0; // hand: 2·FramePad(5) + 12 + 3 + BarTrack(6)

    // ---- S9: ComputeBars ----

    [Fact]
    public void ComputeBars_RoomExactlyOneFullRow_IsNotTooSmall()
    {
        // Boundary of the TooSmall branch: h 89 → room 46 = full exactly → fit(46) = 1 ≥ 1, not too small.
        // (D12 lists the meters-3 outcome — compact gains nothing — as a separate case below.)
        var result = WidgetLayout.ComputeBars(230.0, 89.0, 1, Header, Line, hasStatus: false);

        Assert.Equal(1, result.Count);
        Assert.Equal(Full, result.RowHeight);
        Assert.True(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_AllFitInFullRows_ShowDetail()
    {
        // D12: h 175 → room 132; fit(46) = floor(138/52) = 2 ≥ meters 2 → (2, 46, true, false).
        var result = WidgetLayout.ComputeBars(230.0, 175.0, 2, Header, Line, hasStatus: false);

        Assert.Equal(2, result.Count);
        Assert.Equal(Full, result.RowHeight);
        Assert.True(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_CompactGainsRows_SwitchesToCompactWithoutDetail()
    {
        // D12: h 175 → fit(46) = 2, fit(31) = floor(138/37) = 3 > 2; meters 3 → (3, 31, false, false).
        var result = WidgetLayout.ComputeBars(230.0, 175.0, 3, Header, Line, hasStatus: false);

        Assert.Equal(3, result.Count);
        Assert.Equal(Compact, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_CountCappedByMeterCount()
    {
        // D12: h 175 → fit(46) = 2, fit(31) = 3; meters 5 → min(3, 5) → (3, 31, false, false).
        var result = WidgetLayout.ComputeBars(230.0, 175.0, 5, Header, Line, hasStatus: false);

        Assert.Equal(3, result.Count);
        Assert.Equal(Compact, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_TooSmallForEvenOneCompactRow()
    {
        // D12: h 70 → room 27; fit(46) = 0, fit(31) = floor(33/37) = 0 → (1, 31, false, true).
        var result = WidgetLayout.ComputeBars(230.0, 70.0, 3, Header, Line, hasStatus: false);

        Assert.Equal(1, result.Count);
        Assert.Equal(Compact, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.True(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_CompactGainsNothing_KeepsTheDetailRow()
    {
        // D12: h 89 → room 46; fit(46) = 1, fit(31) = floor(52/37) = 1 — no gain → full row stays: (1, 46, true, false).
        var result = WidgetLayout.ComputeBars(230.0, 89.0, 3, Header, Line, hasStatus: false);

        Assert.Equal(1, result.Count);
        Assert.Equal(Full, result.RowHeight);
        Assert.True(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Theory]
    [InlineData(150.0)] // D12: width never changes the count (row is the full content width)
    [InlineData(230.0)]
    [InlineData(300.0)]
    public void ComputeBars_IgnoresWidth(double width)
    {
        // D12 worked case, h 175, meters 3 → (3, 31, false, false) at every width.
        var result = WidgetLayout.ComputeBars(width, 175.0, 3, Header, Line, hasStatus: false);

        Assert.Equal(3, result.Count);
        Assert.Equal(Compact, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_FooterReducesRoom_CompactWinsEarlier()
    {
        // D12: hasStatus, footer 16 → room 116; fit(46) = floor(122/52) = 2 < meters 3,
        // fit(31) = floor(122/37) = 3 → (3, 31, false, false).
        var result = WidgetLayout.ComputeBars(230.0, 175.0, 3, Header, Line, hasStatus: true);

        Assert.Equal(3, result.Count);
        Assert.Equal(Compact, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_FooterStillFitsAllInFullRows()
    {
        // D12: hasStatus, h 175 → room 116; fit(46) = 2 ≥ meters 2 → (2, 46, true, false).
        var result = WidgetLayout.ComputeBars(230.0, 175.0, 2, Header, Line, hasStatus: true);

        Assert.Equal(2, result.Count);
        Assert.Equal(Full, result.RowHeight);
        Assert.True(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_FooterAtH158_CompactGainsNothing_KeepsTwoFullRows()
    {
        // D20: h 158, header 16, line 12, meters 3, hasStatus true → (2, 46, true, false).
        // Hand: room = 158 − (11 + 16 + 5) − 11 − (12 + 4) = 99;
        // fit(46) = floor((99 + 6) / (46 + 6)) = floor(105/52) = 2 < meters 3;
        // fit(31) = floor(105/37) = 2 — compact gains no row (2 > 2 is false) → nFull ≥ 1 branch:
        // (2, 46, true, false).
        var result = WidgetLayout.ComputeBars(230.0, 158.0, 3, Header, Line, hasStatus: true);

        Assert.Equal(2, result.Count);
        Assert.Equal(Full, result.RowHeight);
        Assert.True(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void ComputeBars_H158WithoutFooter_CompactGainsARow_ThreeCompactRows()
    {
        // D20 contrast: the same case without the footer is (3, 31, false, false).
        // Hand: room = 158 − (11 + 16 + 5) − 11 = 115;
        // fit(46) = floor(121/52) = 2 < meters 3; fit(31) = floor(121/37) = 3 > 2 →
        // (min(3, 3), 31, false, false). The 16 px footer is what flips the outcome.
        var result = WidgetLayout.ComputeBars(230.0, 158.0, 3, Header, Line, hasStatus: false);

        Assert.Equal(3, result.Count);
        Assert.Equal(Compact, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Theory]
    [InlineData(0)] // D12: meters 0 → (0, 0, false, false)
    [InlineData(-2)] // S9: meterCount ≤ 0 → all zero/false
    public void ComputeBars_NoMeters_IsAllZero(int meterCount)
    {
        var result = WidgetLayout.ComputeBars(230.0, 175.0, meterCount, Header, Line, hasStatus: false);

        Assert.Equal(0, result.Count);
        Assert.Equal(0.0, result.RowHeight);
        Assert.False(result.ShowDetail);
        Assert.False(result.TooSmall);
    }

    [Fact]
    public void BarTrack_IsTheSpecConstant()
    {
        // S9: the bar row's track height constant, used in the full/compact hand maths above.
        Assert.Equal(6.0, WidgetLayout.BarTrack);
    }

    // ---- S10: WidgetViewModel bar path ----

    [Fact]
    public void Widget_BarStyle_TakesComputeBarsCountNotTheWidthCount()
    {
        // S9/S10/D12 hand: at 150×175 the width-based gauge path keeps 2 of 3 meters, the bar path fits all 3
        // (room 132: fit(46) = 2 < 3, fit(31) = 3 → (3, 31, false, false)).
        var vm = CreateWidget(meters: 3);

        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        Assert.True(vm.IsBarStyle);
        Assert.Equal(3, vm.Gauges.Count);
        Assert.Equal(31.0, vm.RowHeight); // S9 compact, D12 case
        Assert.False(vm.ShowDetail);
    }

    [Fact]
    public void Widget_GaugeStyle_StillTakesTheWidthBasedCount()
    {
        // S10: the gauge path is untouched — same 150×175 fixture takes 2 meters by width (R-025 behaviour).
        var vm = CreateWidget(meters: 3);

        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleGauge });

        Assert.False(vm.IsBarStyle);
        Assert.Equal(2, vm.Gauges.Count);
    }

    [Fact]
    public void Widget_BarStyle_TakesTheFirstCountGaugesOfThePage()
    {
        // S10/D4: the first ComputeBars.Count gauges, in page order; the rest are not shown.
        // Hand (S9/D12, 150×175, no footer): room 132; fit(46) = 2 < meters 3, fit(31) = 3 →
        // ComputeBars = (3, 31, false, false) → the page's first 3 gauges M1..M3.
        var vm = CreateWidget(meters: 4);
        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        Assert.Equal(3, vm.Gauges.Count);
        Assert.Equal(["M1", "M2", "M3"], vm.Gauges.Select(g => g.Caption));
    }

    [Fact]
    public void Widget_BarStyle_CompactGainDropsTheLastMeterOfThePage()
    {
        // Hand: 230×113 → room 70; fit(46) = floor(76/52) = 1, fit(31) = floor(76/37) = 2 > 1 →
        // ComputeBars = (2, 31, false, false); the page keeps its first two gauges.
        var vm = CreateWidget(meters: 3);
        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        vm.UpdateLayout(230.0, 113.0, Header, Line);

        Assert.Equal(2, vm.Gauges.Count);
        Assert.Equal(["M1", "M2"], vm.Gauges.Select(g => g.Caption));
        Assert.Equal(31.0, vm.RowHeight);
        Assert.False(vm.ShowDetail);
    }

    [Fact]
    public void Widget_BarStyle_ShowDetailFollowsComputeBars()
    {
        // Hand: 230×89 → room 46; fit(46) = 1 = fit(31) → compact gains nothing → (1, 46, true, false).
        var vm = CreateWidget(meters: 3);
        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        vm.UpdateLayout(230.0, 89.0, Header, Line);

        Assert.Single(vm.Gauges); // the height-based bar count; the width-based gauge path would keep 2 here
        Assert.True(vm.ShowDetail);
        Assert.Equal(46.0, vm.RowHeight);
        Assert.False(vm.IsTooSmall);
    }

    [Fact]
    public void Widget_BarStyle_TooSmall_MatchesTheGaugePathPresentation()
    {
        // D9/S10: h 70, meters 3 → (1, 31, false, true); IsTooSmall drives the existing empty-state/
        // too-small presentation (WidgetWindow collapses the items panel), so no rows are drawn.
        var vm = CreateWidget(meters: 3);
        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        vm.UpdateLayout(230.0, 70.0, Header, Line);

        Assert.True(vm.IsBarStyle);
        Assert.True(vm.IsTooSmall);
    }

    [Fact]
    public void Widget_BarStyle_NoMeters_KeepsTheEmptyState()
    {
        // D9: zero meters → (0, 0, false, false) and the existing empty presentation, no rows drawn.
        var vm = CreateWidget(meters: 0);
        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        vm.UpdateLayout(230.0, 175.0, Header, Line);

        Assert.Empty(vm.Gauges);
        Assert.False(vm.IsTooSmall);
        Assert.False(string.IsNullOrEmpty(vm.EmptyMessage));
    }

    [Fact]
    public void Widget_StyleChange_RecalculatesAtOnce_WithoutAnotherLayoutUpdate()
    {
        // S10: a style change recalculates at once (no new UpdateLayout call between the two assertions).
        var vm = CreateWidget(meters: 3);
        vm.UpdateLayout(150.0, 175.0, Header, Line);
        Assert.Equal(2, vm.Gauges.Count); // gauge path first

        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        Assert.Equal(3, vm.Gauges.Count);
        Assert.Equal(31.0, vm.RowHeight);

        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleGauge });

        Assert.False(vm.IsBarStyle);
        Assert.Equal(2, vm.Gauges.Count); // back to the width-based count immediately
    }

    [Fact]
    public void Widget_BarStyle_PagingStillStepsThroughServices()
    {
        // S10: paging does not change in bar style (behaviour guard).
        var claude = CreateConfiguredTab("claude", "Claude");
        var gemini = CreateConfiguredTab("gemini", "Gemini");
        var vm = new WidgetViewModel([claude, gemini]);
        vm.ApplySettings(new AppSettings { MeterStyle = AppSettings.MeterStyleBar });

        Assert.True(vm.CanPage);
        vm.NextProvider();
        Assert.Same(gemini, vm.CurrentProvider);
        vm.NextProvider();
        Assert.Same(claude, vm.CurrentProvider);
    }

    private static ProviderTabViewModel CreateConfiguredTab(string id, string name)
    {
        var tab = new ProviderTabViewModel(id, name);
        tab.Meters = [new MeterDisplayItem { Title = "M1", ValueText = "10%" }];
        return tab;
    }

    private static WidgetViewModel CreateWidget(int meters)
    {
        var tab = new ProviderTabViewModel("claude", "Claude")
        {
            Meters = [.. Enumerable.Range(1, meters)
                .Select(i => new MeterDisplayItem { Title = $"M{i}", ValueText = $"{i * 10}%" })],
        };
        var vm = new WidgetViewModel([tab]);
        vm.UpdateLayout(150.0, 175.0, Header, Line);
        return vm;
    }
}
