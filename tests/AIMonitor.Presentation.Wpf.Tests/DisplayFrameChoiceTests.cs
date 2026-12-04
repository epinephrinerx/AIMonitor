using System.Text.Json;
using AIMonitor.Application.Display;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Display;
using AIMonitor.Presentation.Wpf.Tray;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-029 P2 and F7 and the field contract (firmware PHASE2.md §1.1, §2, §5, §6): top-level optional "style" and "view"
/// after "tz" and before "p", each written only for its exact value; "" / null / unknown / padded values are omitted.
/// </summary>
public sealed class DisplayFrameChoiceTests
{
    // 2026-11-23 08:00:00 UTC: Unix time 1795420800 (date -u -d "2026-11-23 08:00:00" +%s).
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);
    private const long NowUnix = 1795420800;

    // Bangkok +07:00 = 420 minutes.
    private static readonly TimeSpan Bangkok = TimeSpan.FromHours(7);

    private static MeterDisplayItem Window(string title, double percent = 42.0) => new()
    {
        Title = title,
        Subtitle = "5-hour window",
        Value = percent,
        HasPercent = true,
        Severity = Severity.Normal,
    };

    private static TrayReading Reading(string id, string name, IReadOnlyList<MeterDisplayItem> windows) =>
        new(id, name, "XX", 0.0, Severity.Normal, "", windows.Count > 0) { Windows = windows };

    private static JsonElement Parse(string line) => JsonDocument.Parse(line).RootElement;

    [Theory]
    // P2: "" (not chosen) omits both fields; this is byte-for-byte today's frame.
    [InlineData("", "", @"{""v"":1,""now"":1795420800,""tz"":420,""p"":[]}")]
    [InlineData("", "gauge", @"{""v"":1,""now"":1795420800,""tz"":420,""style"":""gauge"",""p"":[]}")]
    [InlineData("", "bar", @"{""v"":1,""now"":1795420800,""tz"":420,""style"":""bar"",""p"":[]}")]
    [InlineData("quota", "", @"{""v"":1,""now"":1795420800,""tz"":420,""view"":""quota"",""p"":[]}")]
    [InlineData("quota", "gauge", @"{""v"":1,""now"":1795420800,""tz"":420,""style"":""gauge"",""view"":""quota"",""p"":[]}")]
    [InlineData("quota", "bar", @"{""v"":1,""now"":1795420800,""tz"":420,""style"":""bar"",""view"":""quota"",""p"":[]}")]
    [InlineData("service", "", @"{""v"":1,""now"":1795420800,""tz"":420,""view"":""service"",""p"":[]}")]
    [InlineData("service", "gauge", @"{""v"":1,""now"":1795420800,""tz"":420,""style"":""gauge"",""view"":""service"",""p"":[]}")]
    [InlineData("service", "bar", @"{""v"":1,""now"":1795420800,""tz"":420,""style"":""bar"",""view"":""service"",""p"":[]}")]
    public void Frame_WritesEachChoiceOnlyWhenChosen_InTheContractOrder(string view, string style, string expected)
    {
        // P2: 3 view states x 3 style states = 9 exact frames; field order v, now, tz, style, view, p.
        var line = DisplayFrame.Build([], Now, Bangkok, view, style);

        Assert.Equal(expected, line);
    }

    [Fact]
    public void Frame_FieldOrder_IsVNowTzStyleViewP()
    {
        // P2 field order: "style" then "view", both after "tz" and before "p".
        var root = Parse(DisplayFrame.Build([], Now, Bangkok, "service", "bar"));

        Assert.Equal(["v", "now", "tz", "style", "view", "p"], root.EnumerateObject().Select(p => p.Name).ToArray());
    }

    [Theory]
    // F7: null, wrong case, padded and unknown values are omitted, never written as null.
    [InlineData(null, null)]
    [InlineData("Quota", "Bar")]
    [InlineData("SERVICE", "GAUGE")]
    [InlineData("service ", "bar ")]
    [InlineData(" service", " bar")]
    [InlineData("tree", "dot")]
    [InlineData("", "unknown")]
    [InlineData("tree", "")]
    public void UnknownOrPaddedChoices_AreOmitted(string? view, string? style)
    {
        var root = Parse(DisplayFrame.Build([], Now, Bangkok, view, style));

        Assert.False(root.TryGetProperty("view", out _));
        Assert.False(root.TryGetProperty("style", out _));
        Assert.DoesNotContain("null", DisplayFrame.Build([], Now, Bangkok, view, style), StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownOrPaddedChoices_GiveTheSameFrameAsNotChosen()
    {
        // F7: an unknown value is treated exactly like "" (omitted), so the frame equals the not-chosen frame.
        var notChosen = DisplayFrame.Build([], Now, Bangkok, "", "");

        Assert.Equal(notChosen, DisplayFrame.Build([], Now, Bangkok, "Quota", "Bar"));
        Assert.Equal(notChosen, DisplayFrame.Build([], Now, Bangkok, "service ", "bar "));
        Assert.Equal(notChosen, DisplayFrame.Build([], Now, Bangkok, null, null));
    }

    [Fact]
    public void ThreeArgumentOverload_IsByteIdenticalToTheFiveArgumentCallWithNulls()
    {
        // P2: the 3-argument overload forwards "" and "" and must equal today's frame with nulls for the new choices.
        var readings = new[] { Reading("claude", "Claude", [Window("Session"), Window("Weekly")]) };

        var threeArgs = DisplayFrame.Build(readings, Now, Bangkok);

        Assert.Equal(threeArgs, DisplayFrame.Build(readings, Now, Bangkok, null, null));
        Assert.Equal(threeArgs, DisplayFrame.Build(readings, Now, Bangkok, "", ""));
    }

    [Fact]
    public void ThreeArgumentOverload_WritesNoChoiceFields()
    {
        // P2: the 3-argument frame has no "style" or "view" key at all.
        var root = Parse(DisplayFrame.Build([], Now, Bangkok));

        Assert.False(root.TryGetProperty("style", out _));
        Assert.False(root.TryGetProperty("view", out _));
        Assert.Equal(NowUnix, root.GetProperty("now").GetInt64());
    }

    [Theory]
    [InlineData("service", "bar")]
    [InlineData("quota", "gauge")]
    public void ChosenFields_KeepTheReadingsUnchanged(string view, string style)
    {
        // P2: adding the choices does not change the provider part of the frame.
        var readings = new[] { Reading("claude", "Claude", [Window("Session")]) };

        var plain = Parse(DisplayFrame.Build(readings, Now, Bangkok)).GetProperty("p").GetRawText();
        var chosen = Parse(DisplayFrame.Build(readings, Now, Bangkok, view, style)).GetProperty("p").GetRawText();

        Assert.Equal(plain, chosen);
    }

    [Fact]
    public void ChosenFields_CountTowardTheLineLimit_AndSurviveTrimming()
    {
        // P2: line-length trimming unchanged; the top-level choices are kept while later windows are dropped.
        var longName = new string('x', 60);
        var windows = Enumerable.Range(0, 12)
            .Select(i => Window(longName + i, 99.99))
            .ToList();
        var readings = Enumerable.Range(0, 9).Select(i => Reading(longName + i, longName, windows)).ToList();

        var line = DisplayFrame.Build(readings, Now, Bangkok, "service", "bar");
        var root = Parse(line);

        Assert.True(line.Length <= DisplayFrame.MaxLineLength, $"frame is {line.Length} bytes");
        Assert.Equal("bar", root.GetProperty("style").GetString());
        Assert.Equal("service", root.GetProperty("view").GetString());
        Assert.Equal(DisplayFrame.MaxProviders, root.GetProperty("p").GetArrayLength());
    }

    [Fact]
    public void FiveArgumentOverload_WithChoices_StillBuildsTheWholeFrameOnOneLine()
    {
        // P2: the choices do not add a line break.
        var line = DisplayFrame.Build([Reading("claude", "Claude", [Window("Session")])], Now, Bangkok, "service", "bar");

        Assert.DoesNotContain('\n', line);
        Assert.DoesNotContain('\r', line);
    }
}
