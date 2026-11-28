using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>R-025: the widget's framed gauges, worded and paged as on the ESP32 display (firmware <c>ui.cpp</c>).</summary>
public sealed class WidgetGaugeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    private static MeterDisplayItem Window(string title, string subtitle, double? percent = 40, Severity severity = Severity.Normal, string? locked = null) => new()
    {
        Title = title,
        Subtitle = subtitle,
        Value = percent ?? 0,
        ValueText = percent is null ? "--" : $"{percent:F0}%",
        HasPercent = percent is not null,
        Severity = severity,
        LockedReason = locked,
    };

    [Theory]
    [InlineData(0, 2, 5, 9, true, "2h 05m 09s", "2:05:09")]
    [InlineData(0, 0, 5, 9, true, "0h 05m 09s", "0:05:09")]
    [InlineData(3, 4, 12, 30, false, "3d 04h 12m", "3d 04:12")]
    [InlineData(0, 2, 5, 9, false, "2h 05m 09s", "2:05:09")]
    [InlineData(0, 0, 5, 9, false, "5m 09s", "5:09")]
    public void Countdown_WordsTheTimeLeftLikeTheDisplay(int d, int h, int m, int s, bool hoursOnly, string full, string compact)
    {
        var (f, c) = WidgetCountdown.Format(Now + new TimeSpan(d, h, m, s), Now, hoursOnly);
        Assert.Equal(full, f);
        Assert.Equal(compact, c);
    }

    [Fact]
    public void Countdown_IsEmptyWithoutAResetTime_AndSaysResetOnceItHasPassed()
    {
        Assert.Equal(("", ""), WidgetCountdown.Format(null, Now, true));
        Assert.Equal(("reset now", "now"), WidgetCountdown.Format(Now.AddSeconds(-1), Now, false));
    }

    [Fact]
    public void TimeLeft_IsTheShareOfTheWindowStillToRun_AndUnknownWithoutLengthOrReset()
    {
        Assert.Equal(0.5, WidgetCountdown.TimeLeftFraction(Now.AddMinutes(150), Now, TimeSpan.FromHours(5)));
        Assert.Equal(1.0, WidgetCountdown.TimeLeftFraction(Now.AddHours(9), Now, TimeSpan.FromHours(5)));
        Assert.Equal(0.0, WidgetCountdown.TimeLeftFraction(Now.AddHours(-1), Now, TimeSpan.FromHours(5)));
        Assert.Null(WidgetCountdown.TimeLeftFraction(Now.AddHours(1), Now, null));
        Assert.Null(WidgetCountdown.TimeLeftFraction(null, Now, TimeSpan.FromHours(5)));
    }

    [Theory]
    [InlineData("Session", "5-hour window", QuotaPage.Session, "")]
    [InlineData("Weekly", "All models", QuotaPage.Weekly, "")]
    [InlineData("Weekly", "Fable only", QuotaPage.Weekly, "Fable")]
    [InlineData("Gemini Models · Session", "5-hour window", QuotaPage.Session, "Gemini Models")]
    [InlineData("Claude and GPT models · Weekly", "Weekly window", QuotaPage.Weekly, "Claude and GPT models")]
    [InlineData("Monthly", "Credits", QuotaPage.Other, "Monthly Credits")]
    public void Pages_FollowTheWindowName_AndTheSubLabelDropsThePageWord(string title, string subtitle, QuotaPage page, string sub)
    {
        var window = Window(title, subtitle);
        Assert.Equal(page, WidgetGauges.PageOf(window));
        Assert.Equal(sub, WidgetGauges.SubLabel(window, page));
    }

    [Fact]
    public void Pick_PrefersTheWindowNamedExactlyLikeThePage_ElseTheFirstOfItsKind()
    {
        var fable = Window("Weekly", "Fable only");
        var all = Window("Weekly", "All models");
        var session = Window("Session", "5-hour window");
        Assert.Same(all, WidgetGauges.Pick([session, fable, all], QuotaPage.Weekly));

        var gemini = Window("Gemini Models · Weekly", "Weekly window");
        var other = Window("Claude and GPT models · Weekly", "Weekly window");
        Assert.Same(gemini, WidgetGauges.Pick([gemini, other], QuotaPage.Weekly));

        Assert.Null(WidgetGauges.Pick([session], QuotaPage.Weekly));
    }

    [Fact]
    public void PagesOf_ListsThePagesInDisplayOrder_AndFallsBackToSession()
    {
        Assert.Equal([QuotaPage.Session, QuotaPage.Weekly, QuotaPage.Other],
            WidgetGauges.PagesOf([Window("Monthly", "Credits"), Window("Weekly", ""), Window("Session", "")]));
        Assert.Equal([QuotaPage.Session], WidgetGauges.PagesOf([]));
    }

    [Theory]
    [InlineData("openai", "OpenAI / Codex", "Codex")]
    [InlineData("agy", "Gemini / AGY", "Antigravity")]
    [InlineData("claude", "Claude", "Claude")]
    public void ShortName_MatchesTheDisplay(string id, string displayName, string expected) =>
        Assert.Equal(expected, WidgetGauges.ShortName(id, displayName));

    [Fact]
    public void WindowLength_IsFiveHoursOrSevenDays_AndUnknownOtherwise()
    {
        Assert.Equal(TimeSpan.FromHours(5), WidgetGauges.LengthOf(QuotaPage.Session));
        Assert.Equal(TimeSpan.FromDays(7), WidgetGauges.LengthOf(QuotaPage.Weekly));
        Assert.Null(WidgetGauges.LengthOf(QuotaPage.Other));
    }

    [Fact]
    public void StateWord_IsLockedThenStaleThenSeverity_AndNothingWithoutAPercentage()
    {
        Assert.Equal((GaugeStatus.Locked, "Locked"), WidgetGauges.StatusOf(Window("Session", "", 50, locked: "Out of credits"), stale: true));
        Assert.Equal((GaugeStatus.Stale, "Stale"), WidgetGauges.StatusOf(Window("Session", "", 50), stale: true));
        Assert.Equal((GaugeStatus.Severity, "Very high"), WidgetGauges.StatusOf(Window("Session", "", 85, Severity.VeryHigh), stale: false));
        Assert.Equal((GaugeStatus.None, ""), WidgetGauges.StatusOf(Window("Session", "", null), stale: false));
    }

    [Fact]
    public void FramedLayout_DropsBarThenCountdownThenSubtitle_WithoutChangingTheGaugeCount()
    {
        // header 16, line 12, no footer: 32 px above the gauges, 11 below, 10 of frame padding.
        static WidgetLayoutResult At(double height) => WidgetLayout.Compute(230, height, 3, 16, 12, hasStatus: false, framed: true);

        var full = At(200);
        Assert.True(full.ShowBar);
        Assert.True(full.ShowCountdown);
        Assert.Equal(2, full.CaptionLines);

        var noBar = At(140);
        Assert.False(noBar.ShowBar);
        Assert.True(noBar.ShowCountdown);

        var noCountdown = At(130);
        Assert.False(noCountdown.ShowCountdown);
        Assert.Equal(2, noCountdown.CaptionLines);

        var oneLine = At(115);
        Assert.Equal(1, oneLine.CaptionLines);

        Assert.All(new[] { full, noBar, noCountdown, oneLine }, r => Assert.Equal(3, r.Count));
    }

    [Fact]
    public void FramedLayout_ShowsTheStateWordOnlyWhenTheArcHasRoomForIt()
    {
        Assert.True(WidgetLayout.Compute(300, 300, 3, 16, 12, false, framed: true).ShowStatusWord);
        Assert.False(WidgetLayout.Compute(150, 300, 2, 16, 12, false, framed: true).ShowStatusWord);
        Assert.False(WidgetLayout.Compute(300, 300, 3, 16, 12, false).ShowStatusWord); // the unframed layout never draws it
    }
}
