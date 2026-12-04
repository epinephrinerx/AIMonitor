using System.Windows.Media;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Theme;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-027 Q5/Q6 and decisions E5, E7, E8, E9, E12 and E19(b): the pure quota-page builder
/// <see cref="QuotaPages.Build"/>. E12 changes only what the caller passes as Configured
/// (HasSnapshot &amp;&amp; (!ShowSetupCard || HasError)) and which pages enter Tabs (real meters only —
/// that half is covered in MainViewTests); the builder rules here are the Q5/Q6 ones. After E17's
/// removal the class exposes only Build, and only Build is exercised here. Expected values and hand
/// calculations come from the R-027 spec and its review decisions only; the tests compile once the
/// phase-2 code lands (§5.6).
/// </summary>
public sealed class QuotaPagesTests
{
    // The Q5 input tuple, exactly as the spec declares it.
    private static (string ProviderId, string DisplayName, IReadOnlyList<MeterDisplayItem> Meters, bool Configured, string Error) Svc(
        string providerId,
        string displayName,
        IReadOnlyList<MeterDisplayItem>? meters = null,
        bool configured = true,
        string error = "")
        => (providerId, displayName, meters ?? [], configured, error);

    private static IReadOnlyList<MeterSection> Build(
        QuotaPage page,
        params (string ProviderId, string DisplayName, IReadOnlyList<MeterDisplayItem> Meters, bool Configured, string Error)[] services)
        => QuotaPages.Build(services, page);

    // WidgetGauges.PageOf pages by the window name: "Session" → Session, "Weekly" → Weekly,
    // anything else (e.g. "Monthly") → Other; an empty subtitle keeps the name plain.
    private static MeterDisplayItem Window(string title) => new()
    {
        Title = title,
        Subtitle = "",
        Value = 40.0,
        ValueText = "40%",
        HasPercent = true,
        Severity = Severity.Normal,
    };

    // ── Q5: the section rules ──────────────────────────────────────────────────────

    [Fact]
    public void Build_SkipsUnconfiguredServices_EvenWhenTheyHaveMeters()
    {
        // Q5: a service with Configured false is skipped. E12: the never-set-up service (setup card,
        // no error) and the never-refreshed service (no snapshot) both reach the builder as false,
        // so neither gets a placeholder.
        var claudeSession = Window("Session");
        var codexSession = Window("Session");

        var sections = Build(
            QuotaPage.Session,
            Svc("claude", "Claude", [claudeSession]),
            Svc("openai", "OpenAI / Codex", [codexSession], configured: false));

        var section = Assert.Single(sections);
        Assert.Equal("Claude", section.Heading);
        Assert.Equal("claude", section.ProviderId);
        Assert.Same(claudeSession, Assert.Single(section.Meters));
    }

    [Fact]
    public void Build_KeepsEveryMeterOfThePage_InItsOriginalOrder()
    {
        // Q5: Meters = all its meters with PageOf(m) == page, in their original order.
        var s1 = Window("Session");
        var w1 = Window("Weekly");
        var s2 = Window("Session Fable");
        var o1 = Window("Monthly");
        var s3 = Window("Session GPT");

        var sections = Build(QuotaPage.Session, Svc("claude", "Claude", [s1, w1, s2, o1, s3]));

        var section = Assert.Single(sections);
        Assert.Equal([s1, s2, s3], section.Meters);
    }

    [Fact]
    public void Build_SectionsFollowServiceOrder_AndHeadingsUseShortName()
    {
        // Q5: services in the given order; Heading = WidgetGauges.ShortName(id, name).
        // Hand: openai → "Codex", agy → "Antigravity" (R-025); claude keeps the display name.
        var sections = Build(
            QuotaPage.Session,
            Svc("claude", "Claude", [Window("Session")]),
            Svc("openai", "OpenAI / Codex", [Window("Session")]),
            Svc("agy", "Gemini / AGY", [Window("Session")]));

        Assert.Equal(["Claude", "Codex", "Antigravity"], sections.Select(static s => s.Heading).ToList());
        Assert.Equal(["claude", "openai", "agy"], sections.Select(static s => s.ProviderId).ToList());
    }

    [Fact]
    public void Build_ConfiguredServiceWithoutMeters_GetsOnePlaceholderSection()
    {
        // Q5: a configured service with no meters at all (error or still loading) → one placeholder meter.
        // Hand: one section with one meter → Columns = max(1, min 1) = 1.
        var sections = Build(QuotaPage.Session, Svc("claude", "Claude", error: "Timeout"));

        var section = Assert.Single(sections);
        Assert.Equal("Claude", section.Heading);
        Assert.Equal("claude", section.ProviderId);
        Assert.Equal(1, section.Columns);
        var placeholder = Assert.Single(section.Meters);
        Assert.False(placeholder.HasPercent);
    }

    [Fact]
    public void Build_ConfiguredServiceWithMetersNoneOfThisPage_AddsNoSection()
    {
        // Q5: a service that has meters but none of this page → no section (not a placeholder).
        var sections = Build(
            QuotaPage.Session,
            Svc("claude", "Claude", [Window("Weekly")]),
            Svc("openai", "OpenAI / Codex", [Window("Session")]));

        var section = Assert.Single(sections);
        Assert.Equal("Codex", section.Heading);
    }

    [Fact]
    public void Build_Columns_IsTheLargestSectionCountOnEverySection()
    {
        // Q5: Columns = the largest section's meter count (min 1), the same for every section.
        // Hand: Claude 1, Codex 3 → largest 3, ≤ 4 so no cap (E8) → Columns 3 on both sections.
        var sections = Build(
            QuotaPage.Session,
            Svc("claude", "Claude", [Window("Session")]),
            Svc("openai", "OpenAI / Codex", [Window("Session"), Window("Session"), Window("Session")]));

        Assert.Equal(["Claude", "Codex"], sections.Select(static s => s.Heading).ToList());
        Assert.Equal([3, 3], sections.Select(static s => s.Columns).ToList());
    }

    [Fact]
    public void Build_NoSectionRemains_ReturnsAnEmptyList()
    {
        // Q5: returns an empty list when no section remains. E12: such a page is not in Tabs — and a
        // build that only produced placeholder sections keeps the page out just the same (the
        // caller-side rule, covered in MainViewTests).
        Assert.Empty(Build(QuotaPage.Session, Svc("claude", "Claude", configured: false), Svc("openai", "OpenAI / Codex", configured: false)));
        Assert.Empty(Build(QuotaPage.Weekly, Svc("claude", "Claude", [Window("Session")]))); // meters exist, none of this page
        Assert.Empty(Build(QuotaPage.Other)); // nothing at all
    }

    [Fact]
    public void Build_EachPageHoldsItsOwnSections_AcrossTheServices()
    {
        // E12/Q5 hand: Claude = [Session, Weekly], Codex = [Session], AGY not set up →
        // Session → [Claude, Codex]; Weekly → [Claude]; Other → empty (Claude/Codex have meters but
        // none of Other; AGY is skipped), so the Other page holds no real meter and is not in Tabs.
        var services = new[]
        {
            Svc("claude", "Claude", [Window("Session"), Window("Weekly")]),
            Svc("openai", "OpenAI / Codex", [Window("Session")]),
            Svc("agy", "Gemini / AGY", configured: false),
        };

        Assert.Equal(["Claude", "Codex"], Build(QuotaPage.Session, services).Select(static s => s.Heading).ToList());
        Assert.Equal(["Claude"], Build(QuotaPage.Weekly, services).Select(static s => s.Heading).ToList());
        Assert.Empty(Build(QuotaPage.Other, services));
    }

    // ── E12: the failed service gets the placeholder ───────────────────────────────

    [Fact]
    public void Build_FailedServiceWithErrorAndNoMeters_GetsThePlaceholderWithErrorAsSubtitle()
    {
        // E12: a service that received a snapshot and failed arrives as Configured true
        // (HasSnapshot && (!ShowSetupCard || HasError)) with no meters → the Q6 placeholder with the
        // error as its subtitle; the never-set-up service (Configured false) is skipped.
        var sections = Build(
            QuotaPage.Session,
            Svc("agy", "Gemini / AGY", error: "Timeout contacting the gateway"),
            Svc("openai", "OpenAI / Codex", configured: false));

        var section = Assert.Single(sections);
        Assert.Equal("Antigravity", section.Heading); // E19(b): the placeholder keeps the plain ShortName
        var placeholder = Assert.Single(section.Meters);
        Assert.Equal("Timeout contacting the gateway", placeholder.Subtitle);
    }

    [Fact]
    public void Build_PlaceholderSectionHeading_IsPlainShortName_EvenWithAnErrorToTrim()
    {
        // E19(b): the E5 suffix applies only to sections with real meters — a placeholder section's
        // heading is the plain ShortName and the error surfaces solely as the placeholder subtitle.
        // Hand: 61-char error → subtitle 59 chars + "…" (E9); the heading never gains " — …".
        var over61 = new string('E', 60) + "!";

        var sections = Build(QuotaPage.Weekly, Svc("agy", "Gemini / AGY", error: over61));

        var section = Assert.Single(sections);
        Assert.Equal("Antigravity", section.Heading);
        Assert.DoesNotContain(" — ", section.Heading, StringComparison.Ordinal);
        Assert.Equal(new string('E', 59) + "…", Assert.Single(section.Meters).Subtitle);
    }

    // ── E5: a configured service with meters and an error ──────────────────────────

    [Fact]
    public void Build_MetersAndError_HeadingCarriesTheTrimmedError_MetersStayAsTheyAre()
    {
        // E5: Heading = ShortName + " — " + error trimmed per E9; the meters are shown as they are.
        // E19(b): this suffix belongs to real-meter sections only — see the placeholder tests above.
        // Hand: "Rate limit hit\ntry later" → first non-blank line "Rate limit hit" → "Claude — Rate limit hit".
        var session = Window("Session");

        var sections = Build(QuotaPage.Session, Svc("claude", "Claude", [session], error: "Rate limit hit\ntry later"));

        var section = Assert.Single(sections);
        Assert.Equal("Claude — Rate limit hit", section.Heading);
        Assert.Same(session, Assert.Single(section.Meters));
        Assert.Equal(40.0, session.Value); // the meter keeps the values the service view shows
    }

    [Fact]
    public void Build_MetersWithBlankError_HeadingHasNoSuffix()
    {
        // E9: empty/whitespace-only error → no suffix on the heading.
        var sections = Build(QuotaPage.Session, Svc("claude", "Claude", [Window("Session")], error: "   \n  "));

        Assert.Equal("Claude", Assert.Single(sections).Heading);
    }

    [Fact]
    public void Build_MetersAndErrorButNoneOfThisPage_StillAddsNoSection()
    {
        // Q5/E5 boundary: the error suffixes the heading of a section that exists; it does not
        // conjure one — the meters are all of Weekly, so the Session page has no section.
        var sections = Build(QuotaPage.Session, Svc("claude", "Claude", [Window("Weekly")], error: "Timeout"));

        Assert.Empty(sections);
    }

    // ── Q6/E7: the placeholder meter ───────────────────────────────────────────────

    [Theory]
    [InlineData(QuotaPage.Session, "Session")] // Q6: GaugeTitle = WidgetGauges.PageTitle(Session)
    [InlineData(QuotaPage.Weekly, "Weekly")]
    [InlineData(QuotaPage.Other, "Other")]
    public void Placeholder_HasTheSpecFields(QuotaPage page, string title)
    {
        // Q6: GaugeTitle = PageTitle(page); Subtitle "No data" when the error is empty; Value 0;
        // ValueText "--"; HasPercent false; Severity Normal; SeverityText and ResetText empty.
        var placeholder = Assert.Single(Assert.Single(Build(page, Svc("claude", "Claude"))).Meters);

        Assert.Equal(title, placeholder.GaugeTitle);
        Assert.Equal("No data", placeholder.Subtitle);
        Assert.Equal(0.0, placeholder.Value);
        Assert.Equal("--", placeholder.ValueText);
        Assert.False(placeholder.HasPercent);
        Assert.Equal(Severity.Normal, placeholder.Severity);
        Assert.Equal("", placeholder.SeverityText);
        Assert.Equal("", placeholder.ResetText);
    }

    [Fact]
    public void Placeholder_BrushIsTheNormalSeverityBrush_GaugeAndBarAgree()
    {
        // E7/Q6: the brush a meter without a percentage already uses = the SeverityBrush(Normal) path.
        // Hand: the fixed traffic-light green #0CA30C (ThemePalette.StatusGood), not the record default Teal.
        var placeholder = Assert.Single(Assert.Single(Build(QuotaPage.Session, Svc("claude", "Claude"))).Meters);
        var expected = Assert.IsType<SolidColorBrush>(ThemeManager.SeverityBrush(Severity.Normal)).Color;

        var brush = Assert.IsType<SolidColorBrush>(placeholder.GaugeBrush);
        Assert.Equal(expected, brush.Color);
        Assert.NotEqual(Colors.Teal, brush.Color);
    }

    // ── E9: the error trimming, shared by the placeholder subtitle and the E5 heading ──

    [Theory]
    [InlineData("  \n  Timeout  ", "Timeout")] // E9 example: first non-blank line, trimmed
    [InlineData("Line one\nLine two", "Line one")] // E9: split on CR/LF, first line wins
    [InlineData("Line one\r\nLine two", "Line one")] // E9: CRLF splits too
    [InlineData("   \n\t\n  ", "No data")] // E9: blank-only → "No data" for the placeholder
    public void Placeholder_SubtitleIsTheFirstNonBlankTrimmedErrorLine(string error, string expected)
    {
        var placeholder = Assert.Single(Assert.Single(Build(QuotaPage.Session, Svc("claude", "Claude", error: error))).Meters);

        Assert.Equal(expected, placeholder.Subtitle);
    }

    [Fact]
    public void Placeholder_SubtitleCutsErrorsAtSixtyCharacters()
    {
        // E9 hand: 60 chars → unchanged; 61 chars → first 59 characters + "…" (60 in total).
        var exact60 = new string('E', 60);
        var over61 = new string('E', 60) + "!";

        var kept = Assert.Single(Assert.Single(Build(QuotaPage.Session, Svc("claude", "Claude", error: exact60))).Meters);
        Assert.Equal(exact60, kept.Subtitle);

        var cut = Assert.Single(Assert.Single(Build(QuotaPage.Session, Svc("claude", "Claude", error: over61))).Meters);
        Assert.Equal(new string('E', 59) + "…", cut.Subtitle);
        Assert.Equal(60, cut.Subtitle.Length); // 59 letters + the ellipsis
    }

    [Fact]
    public void HeadingErrorSuffix_UsesTheSameSixtyCharacterCut()
    {
        // E5/E9 hand: a 61-char error → heading "Antigravity — " + 59 chars + "…".
        var over61 = new string('E', 60) + "!";

        var sections = Build(QuotaPage.Session, Svc("agy", "Gemini / AGY", [Window("Session")], error: over61));

        Assert.Equal("Antigravity — " + new string('E', 59) + "…", Assert.Single(sections).Heading);
    }

    // ── E8: the column cap ─────────────────────────────────────────────────────────

    [Fact]
    public void Build_ColumnsAreCappedAtFour_AndExtraMetersWrap()
    {
        // E8: Columns = min(largest section count, 4). Hand: Claude 6 → min(6, 4) = 4, and 6 > 4 so
        // the section wraps (HasMultipleRows); Codex 2 keeps 2 ≤ 4 → no wrap; both sections share 4.
        var sessions = new MeterDisplayItem[] { Window("Session"), Window("Session"), Window("Session"), Window("Session"), Window("Session"), Window("Session") };
        var codex = new MeterDisplayItem[] { Window("Session"), Window("Session") };

        var sections = Build(QuotaPage.Session, Svc("claude", "Claude", sessions), Svc("openai", "OpenAI / Codex", codex));

        Assert.Equal([4, 4], sections.Select(static s => s.Columns).ToList());
        Assert.True(sections[0].HasMultipleRows); // hand: 6 meters > 4 columns
        Assert.False(sections[1].HasMultipleRows); // hand: 2 meters ≤ 4 columns
    }

    [Fact]
    public void Build_ExactlyFourMeters_KeepsFourColumnsWithoutWrapping()
    {
        // E8 boundary hand: largest = 4 → min(4, 4) = 4; HasMultipleRows = 4 > 4 = false.
        var four = new MeterDisplayItem[] { Window("Session"), Window("Session"), Window("Session"), Window("Session") };

        var section = Assert.Single(Build(QuotaPage.Session, Svc("claude", "Claude", four)));

        Assert.Equal(4, section.Columns);
        Assert.False(section.HasMultipleRows);
    }

    [Fact]
    public void Build_PlaceholderCountsAsItsMeterForTheColumnLargest()
    {
        // Q5/E8 hand: Claude is a placeholder (1 meter), Codex has 2 session meters →
        // largest 2 → Columns 2 on both sections, the placeholder section included.
        var sections = Build(
            QuotaPage.Session,
            Svc("claude", "Claude"),
            Svc("openai", "OpenAI / Codex", [Window("Session"), Window("Session")]));

        Assert.Equal([2, 2], sections.Select(static s => s.Columns).ToList());
        Assert.Single(sections[0].Meters); // the placeholder is one meter
    }
}
