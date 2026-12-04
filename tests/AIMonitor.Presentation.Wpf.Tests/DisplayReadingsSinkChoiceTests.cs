using System.Text.Json;
using AIMonitor.Application.Display;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Display;
using AIMonitor.Presentation.Wpf.Tray;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-029 F1 (replaces P3/P4): <see cref="DisplayReadingsSink"/> keeps the stored view/style pair, republishes the last
/// readings when the pair changes, and does nothing when the pair is the same. Expected values come from the spec.
/// </summary>
public sealed class DisplayReadingsSinkChoiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Bangkok = TimeSpan.FromHours(7);

    private static TrayReading Claude(string title) => new(
        "claude", "Claude", "XX", 0.0, Severity.Normal, "", true)
    {
        Windows =
        [
            new MeterDisplayItem
            {
                Title = title,
                Subtitle = "5-hour window",
                Value = 42.0,
                HasPercent = true,
                Severity = Severity.Normal,
            },
        ],
    };

    private static JsonElement Parse(string line) => JsonDocument.Parse(line).RootElement;

    private static (FakeSerialDisplayPort Port, FakeSerialDisplayPort.FakeDevice Device, DisplayFeed Feed) CreateFeed()
    {
        var port = new FakeSerialDisplayPort();
        var device = port.Add("COM5", DisplayFeed.ExpectedPong);
        var feed = new DisplayFeed(port, new FakeClock(Now));
        feed.Configure(true, "auto");
        return (port, device, feed);
    }

    [Fact]
    public void TwoArgumentConstructor_StillWorks_AndSendsNoChoiceFields()
    {
        // F1: the 2-argument call stays valid; the initial pair is ("", "") so the frame has no choice fields.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok);

        sink.UpdateReadings([Claude("Session")]);
        feed.Step();

        var root = Parse(device.Frames.Single());
        Assert.False(root.TryGetProperty("style", out _));
        Assert.False(root.TryGetProperty("view", out _));
        Assert.Equal(1, root.GetProperty("p").GetArrayLength());
    }

    [Fact]
    public void InitialPair_FromTheStartupSettings_IsSentWithTheFirstFrame()
    {
        // F1: the startup settings are passed to the sink's constructor and used for the first frame.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok, "quota", "gauge");

        sink.UpdateReadings([Claude("Session")]);
        feed.Step();

        var root = Parse(device.Frames.Single());
        Assert.Equal("quota", root.GetProperty("view").GetString());
        Assert.Equal("gauge", root.GetProperty("style").GetString());
    }

    [Fact]
    public void ApplyChoice_BeforeAnyReadings_PublishesNothing()
    {
        // F1: no readings have been received, so a changed pair is stored but nothing is sent.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok);

        var changed = sink.ApplyChoice("service", "bar");
        feed.Step();

        // F14: the change is stored and reported (true), but nothing is published before readings arrive.
        Assert.True(changed);
        Assert.Empty(device.Frames);

        // F14: a later UpdateReadings uses the stored pair.
        sink.UpdateReadings([Claude("Session")]);
        feed.Step();
        var root = Parse(device.Frames.Single());
        Assert.Equal("service", root.GetProperty("view").GetString());
        Assert.Equal("bar", root.GetProperty("style").GetString());
    }

    [Fact]
    public void ApplyChoice_NormalisesOverAStoredPair_AndOmitsBothFieldsWhenUnknown()
    {
        // F7/F8: stored ("service","bar"); ("Service","bar ") normalises to ("","") which differs, so it returns true
        // and the next frame omits both fields.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok, "service", "bar");
        sink.UpdateReadings([Claude("Session")]);
        feed.Step();

        var changed = sink.ApplyChoice("Service", "bar ");
        feed.Step();

        Assert.True(changed);
        var root = Parse(device.Frames.Last());
        Assert.False(root.TryGetProperty("view", out _));
        Assert.False(root.TryGetProperty("style", out _));
    }

    [Fact]
    public void ApplyChoice_AfterReadings_RepublishesTheLastReadingsWithTheNewPair()
    {
        // F1 / P4: a changed pair is sent on the feed's next step, with the same readings and the new view/style.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok);
        sink.UpdateReadings([Claude("Session")]);
        feed.Step();

        var changed = sink.ApplyChoice("service", "bar");
        feed.Step();

        Assert.True(changed);
        Assert.Equal(2, device.Frames.Count());
        var republished = Parse(device.Frames.Last());
        Assert.Equal("service", republished.GetProperty("view").GetString());
        Assert.Equal("bar", republished.GetProperty("style").GetString());
        Assert.Equal("Session", republished.GetProperty("p")[0].GetProperty("w")[0].GetProperty("t").GetString());
    }

    [Fact]
    public void ApplyChoice_ChangeOfOnlyOneField_RepublishesWithBothFields()
    {
        // F1: the stored pair is compared as a whole; a change of style alone republishes too.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok, "service", "gauge");
        sink.UpdateReadings([Claude("Session")]);
        feed.Step();

        Assert.True(sink.ApplyChoice("service", "bar"));
        feed.Step();

        var root = Parse(device.Frames.Last());
        Assert.Equal("service", root.GetProperty("view").GetString());
        Assert.Equal("bar", root.GetProperty("style").GetString());
    }

    [Fact]
    public void ApplyChoice_SamePair_ReturnsFalse_AndPublishesNothing()
    {
        // F1: the same pair returns false and does nothing; the heartbeat clock has not moved, so no frame is sent.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok, "service", "bar");
        sink.UpdateReadings([Claude("Session")]);
        feed.Step();
        var framesBefore = device.Frames.Count();

        var changed = sink.ApplyChoice("service", "bar");
        feed.Step();

        Assert.False(changed);
        Assert.Equal(framesBefore, device.Frames.Count());
    }

    [Fact]
    public void ApplyChoice_NormalisesTheValues_SoAnUnknownValueIsTheSamePairAsNotChosen()
    {
        // F8 (referred to by F1, not written in the spec table): unknown values normalise to "" as in F7.
        // Stored ("", "") and ApplyChoice("Quota", "Bar") normalise to the same pair, so it returns false.
        var (_, _, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok);
        sink.UpdateReadings([Claude("Session")]);

        Assert.False(sink.ApplyChoice("Quota", "Bar"));
        Assert.False(sink.ApplyChoice(null, null));
    }

    [Fact]
    public void UpdateReadings_WithAnEmptyList_CountsAsReceivedReadings()
    {
        // F1: UpdateReadings([]) counts as received readings, so a later pair change publishes an empty frame.
        var (_, device, feed) = CreateFeed();
        using var _feed = feed;
        var sink = new DisplayReadingsSink(feed, _ => Bangkok);
        sink.UpdateReadings([]);
        feed.Step();

        Assert.True(sink.ApplyChoice("service", null));
        feed.Step();

        var root = Parse(device.Frames.Last());
        Assert.Equal("service", root.GetProperty("view").GetString());
        Assert.False(root.TryGetProperty("style", out _));
        Assert.Equal(0, root.GetProperty("p").GetArrayLength());
    }

    [Fact]
    public void ApplyChoice_ReadsTheStoredPairAtBuildTime_ForLaterHeartbeats()
    {
        // F1: UpdateReadings builds frames with the stored pair, so heartbeats after the change carry the new pair.
        var clock = new FakeClock(Now);
        var port = new FakeSerialDisplayPort();
        var display = port.Add("COM5", DisplayFeed.ExpectedPong);
        using var feed = new DisplayFeed(port, clock);
        feed.Configure(true, "auto");
        var sink = new DisplayReadingsSink(feed, _ => Bangkok);
        sink.UpdateReadings([Claude("Session")]);
        feed.Step();
        sink.ApplyChoice("service", "bar");
        feed.Step();

        clock.UtcNow = Now + DisplayFeed.HeartbeatInterval;
        feed.Step();

        var heartbeat = Parse(display.Frames.Last());
        Assert.Equal("service", heartbeat.GetProperty("view").GetString());
        Assert.Equal("bar", heartbeat.GetProperty("style").GetString());
        Assert.Equal((Now + DisplayFeed.HeartbeatInterval).ToUnixTimeSeconds(), heartbeat.GetProperty("now").GetInt64());
    }
}
