using AIMonitor.Application.Display;
using AIMonitor.TestSupport;

namespace AIMonitor.Application.Tests.Display;

/// <summary>
/// R-029 contract (firmware PHASE2.md §6): after <c>ok</c> the board may print <c>style N</c>; it prints
/// <c>rotation N</c> on rotate and <c>hello aimonitor-cyd 1</c> on boot. The probe skips every unknown line.
/// </summary>
public sealed class DisplayFeedProbeLinesTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Probe_SkipsOkStyleRotationAndHelloLines_BeforeThePong_OnAnExplicitPort()
    {
        // Contract: 4 unknown lines + pong = 5 reads, within MaxProbeLines (6); the feed connects and sends the frame.
        var port = new FakeSerialDisplayPort();
        var display = port.Add("COM5", "ok", "style 1", "rotation 2", "hello aimonitor-cyd 1", DisplayFeed.ExpectedPong);
        using var feed = new DisplayFeed(port, new FakeClock(Start));
        feed.Configure(true, "COM5");
        feed.Publish(now => "frame@" + now.ToUnixTimeSeconds());

        feed.Step();

        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Equal("COM5", feed.ConnectedPort);
        Assert.Single(display.Frames);
    }

    [Fact]
    public void Probe_SkipsOkStyleRotationAndHelloLines_BeforeThePong_OnAutoPort()
    {
        // Same 4 unknown lines on the automatic search: the one port whose pong arrives is the display.
        var port = new FakeSerialDisplayPort();
        var display = port.Add("COM5", "ok", "style 1", "rotation 2", "hello aimonitor-cyd 1", DisplayFeed.ExpectedPong);
        using var feed = new DisplayFeed(port, new FakeClock(Start));
        feed.Configure(true, "auto");
        feed.Publish(now => "frame@" + now.ToUnixTimeSeconds());

        feed.Step();

        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Equal("COM5", feed.ConnectedPort);
        Assert.Single(display.Frames);
    }
}
