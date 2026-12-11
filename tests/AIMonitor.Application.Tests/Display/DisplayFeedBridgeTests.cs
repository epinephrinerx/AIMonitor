using AIMonitor.Application.Display;
using AIMonitor.TestSupport;

namespace AIMonitor.Application.Tests.Display;

/// <summary>R-031 S3 / R7 / R9: the feed treats "tcp:N" as an explicit port with a 3 s retry.</summary>
public sealed class DisplayFeedBridgeTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);
    private const string Pong = DisplayFeed.ExpectedPong;

    private readonly FakeClock _clock = new(Start);
    private readonly FakeSerialDisplayPort _port = new();

    private DisplayFeed CreateFeed() => new(_port, _clock);

    private static string FrameAt(DateTimeOffset now) => $"frame@{now.ToUnixTimeSeconds()}";

    [Theory]
    [InlineData("tcp:7782", 3)]
    [InlineData("TCP:1", 3)]
    [InlineData("tcp:65535", 3)]
    [InlineData("tcp:0", 15)]
    [InlineData("tcp:", 15)]
    [InlineData("COM5", 15)]
    [InlineData("auto", 15)]
    [InlineData("", 15)]
    [InlineData(null, 15)]
    public void RetryDelay_IsThreeSecondsForBridgeAndFifteenOtherwise(string? setting, int seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), DisplayFeed.RetryDelay(setting));

    [Fact]
    public void FailedBridgeConnect_RetriesAfterThreeSeconds_NotBefore()
    {
        using var feed = CreateFeed();
        feed.Configure(true, "tcp:7782");
        feed.Publish(FrameAt);

        feed.Step();
        Assert.Equal(["tcp:7782"], _port.Opened);
        Assert.Equal(DisplayFeedState.Searching, feed.State);

        _clock.UtcNow = Start.AddSeconds(3) - TimeSpan.FromMilliseconds(1);
        feed.Step();
        Assert.Single(_port.Opened);

        _clock.UtcNow = Start.AddSeconds(3);
        feed.Step();
        Assert.Equal(["tcp:7782", "tcp:7782"], _port.Opened);
    }

    [Fact]
    public void FailedComConnect_StillWaitsFifteenSeconds()
    {
        using var feed = CreateFeed();
        feed.Configure(true, "COM5");
        feed.Publish(FrameAt);

        feed.Step();
        Assert.Single(_port.Opened);

        _clock.UtcNow = Start.AddSeconds(14);
        feed.Step();
        Assert.Single(_port.Opened);

        _clock.UtcNow = Start.AddSeconds(15);
        feed.Step();
        Assert.Equal(2, _port.Opened.Count);
    }

    [Fact]
    public void BridgeMode_NeverListsPorts_AndOpensOnlyTheTcpName()
    {
        _port.Add("COM5", Pong);
        var bridge = _port.Add("tcp:7782", Pong);
        using var feed = CreateFeed();
        feed.Configure(true, "tcp:7782");
        feed.Publish(FrameAt);

        feed.Step();

        Assert.Equal(0, _port.GetPortNamesCalls);
        Assert.Equal(["tcp:7782"], _port.Opened);
        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Equal("tcp:7782", feed.ConnectedPort);
        Assert.Equal([FrameAt(Start)], bridge.Frames);
    }

    [Fact]
    public void SwitchingFromComToBridge_DropsTheComConnection_AndSearchesAtOnce()
    {
        var com = _port.Add("COM5", Pong);
        var bridge = _port.Add("tcp:7782", Pong);
        using var feed = CreateFeed();
        feed.Configure(true, "COM5");
        feed.Publish(FrameAt);
        feed.Step();
        Assert.Equal("COM5", feed.ConnectedPort);

        feed.Configure(true, "tcp:7782");
        feed.Step();

        Assert.Equal(0, com.OpenConnections);
        Assert.Equal("tcp:7782", feed.ConnectedPort);
        Assert.Single(bridge.Frames);
    }

    [Fact]
    public void SwitchingToBridge_DuringAComRetryWait_SearchesAtOnce()
    {
        var bridge = _port.Add("tcp:7782", Pong);
        using var feed = CreateFeed();
        feed.Configure(true, "COM5");
        feed.Publish(FrameAt);
        feed.Step();
        Assert.Equal(DisplayFeedState.Searching, feed.State);

        feed.Configure(true, "tcp:7782");
        feed.Step();

        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Single(bridge.Frames);
    }

    [Fact]
    public void BridgeWriteFailure_DropsTheConnection_AndRetriesAfterThreeSeconds()
    {
        var bridge = _port.Add("tcp:7782", Pong);
        using var feed = CreateFeed();
        feed.Configure(true, "tcp:7782");
        feed.Publish(FrameAt);
        feed.Step();
        Assert.Equal(DisplayFeedState.Connected, feed.State);

        bridge.WriteFailure = new IOException("CenterMonitor Bridge closed the connection.");
        var failAt = Start.AddSeconds(30);
        _clock.UtcNow = failAt;
        feed.Step();

        Assert.Equal(DisplayFeedState.Searching, feed.State);
        Assert.Equal(0, bridge.OpenConnections);
        var opens = _port.Opened.Count;

        _clock.UtcNow = failAt.AddSeconds(3) - TimeSpan.FromMilliseconds(1);
        feed.Step();
        Assert.Equal(opens, _port.Opened.Count);

        bridge.WriteFailure = null;
        _clock.UtcNow = failAt.AddSeconds(3);
        feed.Step();

        Assert.Equal(opens + 1, _port.Opened.Count);
        Assert.Equal(DisplayFeedState.Connected, feed.State);
    }

    [Fact]
    public void ConfigureDuringAFailedConnect_KeepsTheImmediateRetryOfTheNewSetting()
    {
        // R9: Open("COM5") calls Configure(true, "tcp:7782") (as another thread would) and then fails; the
        // failure must not push _nextAttempt out, so the next Step at the same instant tries the new port.
        var inner = new FakeSerialDisplayPort();
        inner.Add("tcp:7782", Pong);
        DisplayFeed? feed = null;
        var port = new ReconfiguringPort(inner, () => feed!.Configure(true, "tcp:7782"));
        feed = new DisplayFeed(port, _clock);
        using (feed)
        {
            feed.Configure(true, "COM5");
            feed.Publish(FrameAt);

            feed.Step();
            Assert.Equal(["COM5"], port.Attempts);

            feed.Step();

            Assert.Equal(["COM5", "tcp:7782"], port.Attempts);
            Assert.Equal(DisplayFeedState.Connected, feed.State);
            Assert.Equal("tcp:7782", feed.ConnectedPort);
        }
    }

    // ---- R13: liveness poll ----

    [Fact]
    public void Bridge_PollThrows_GoesSearching_AndReopensAfterThreeSeconds_NotBefore()
    {
        var scripted = new ScriptedPort();
        scripted.Add("tcp:7782");
        using var feed = new DisplayFeed(scripted, _clock);
        feed.Configure(true, "tcp:7782");
        feed.Publish(FrameAt);
        feed.Step();
        Assert.Equal(DisplayFeedState.Connected, feed.State);
        var first = scripted.Connections[0];

        first.PollFailure = new IOException("CenterMonitor Bridge closed the connection.");
        feed.Step();

        Assert.Equal(DisplayFeedState.Searching, feed.State);
        Assert.Null(feed.ConnectedPort);
        Assert.True(first.Disposed);
        Assert.Equal(["tcp:7782"], scripted.Opened);

        _clock.UtcNow = Start.AddSeconds(3) - TimeSpan.FromMilliseconds(1);
        feed.Step();
        Assert.Single(scripted.Opened);

        _clock.UtcNow = Start.AddSeconds(3);
        feed.Step();
        Assert.Equal(2, scripted.Opened.Count);
        Assert.Equal(DisplayFeedState.Connected, feed.State);
    }

    [Fact]
    public void ComMode_NeverPollsAfterTheHandshake()
    {
        var scripted = new ScriptedPort();
        scripted.Add("COM5");
        using var feed = new DisplayFeed(scripted, _clock);
        feed.Configure(true, "COM5");
        feed.Publish(FrameAt);
        feed.Step();
        var connection = scripted.Connections[0];
        var readsAfterHandshake = connection.Reads.Count;

        connection.PollFailure = new IOException("would be noticed if polled");
        feed.Step();
        _clock.UtcNow = Start.AddSeconds(5);
        feed.Step();

        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Equal(readsAfterHandshake, connection.Reads.Count);
        Assert.DoesNotContain(TimeSpan.Zero, connection.Reads);
    }

    [Fact]
    public void Bridge_ALineReturnedByThePoll_IsIgnored()
    {
        var scripted = new ScriptedPort();
        scripted.Add("tcp:7782");
        using var feed = new DisplayFeed(scripted, _clock);
        feed.Configure(true, "tcp:7782");
        feed.Publish(FrameAt);
        feed.Step();
        var connection = scripted.Connections[0];
        var writes = connection.Written.Count;

        connection.Pending.Enqueue("ok");
        feed.Step();

        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Equal(writes, connection.Written.Count);
        Assert.Contains(TimeSpan.Zero, connection.Reads);
    }

    [Fact]
    public void WriteFailure_ThatReconfiguresTheFeed_KeepsTheImmediateRetryOfTheNewSetting()
    {
        // R9 on the write path: WriteLine calls Configure(true, "tcp:7782") and then throws.
        var scripted = new ScriptedPort();
        scripted.Add("COM5");
        scripted.Add("tcp:7782");
        DisplayFeed? feed = null;
        feed = new DisplayFeed(scripted, _clock);
        using (feed)
        {
            feed.Configure(true, "COM5");
            feed.Publish(FrameAt);
            feed.Step();
            Assert.Equal("COM5", feed.ConnectedPort);

            scripted.Connections[0].WriteAction = () =>
            {
                feed.Configure(true, "tcp:7782");
                throw new IOException("Cable pulled.");
            };
            _clock.UtcNow = Start.AddSeconds(30);
            feed.Step();
            Assert.DoesNotContain("tcp:7782", scripted.Opened);

            feed.Step();

            Assert.Contains("tcp:7782", scripted.Opened);
            Assert.Equal("tcp:7782", feed.ConnectedPort);
        }
    }

    private sealed class ScriptedPort : ISerialDisplayPort
    {
        private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Opened { get; } = [];

        public List<ScriptedConnection> Connections { get; } = [];

        public void Add(string name) => _names.Add(name);

        public IReadOnlyList<string> GetPortNames() => _names.ToList();

        public ISerialDisplayConnection Open(string portName)
        {
            Opened.Add(portName);
            if (!_names.Contains(portName))
            {
                throw new IOException("No such port.");
            }

            var connection = new ScriptedConnection(portName);
            Connections.Add(connection);
            return connection;
        }
    }

    private sealed class ScriptedConnection(string portName) : ISerialDisplayConnection
    {
        public bool Disposed { get; private set; }

        public string PortName => portName;

        public Queue<string> Pending { get; } = new();

        public List<string> Written { get; } = [];

        public List<TimeSpan> Reads { get; } = [];

        /// <summary>Thrown by ReadLine(TimeSpan.Zero) (the liveness poll) while set.</summary>
        public Exception? PollFailure { get; set; }

        /// <summary>Runs on every write after the handshake while set.</summary>
        public Action? WriteAction { get; set; }

        public void WriteLine(string line)
        {
            if (line == DisplayFeed.PingLine)
            {
                Written.Add(line);
                Pending.Enqueue(Pong);
                return;
            }

            WriteAction?.Invoke();
            Written.Add(line);
        }

        public string? ReadLine(TimeSpan timeout)
        {
            Reads.Add(timeout);
            if (timeout == TimeSpan.Zero && PollFailure is not null)
            {
                throw PollFailure;
            }

            return Pending.Count > 0 ? Pending.Dequeue() : null;
        }

        public void Dispose() => Disposed = true;
    }

    private sealed class ReconfiguringPort(ISerialDisplayPort inner, Action onComOpen) : ISerialDisplayPort
    {
        public List<string> Attempts { get; } = [];

        public IReadOnlyList<string> GetPortNames() => inner.GetPortNames();

        public ISerialDisplayConnection Open(string portName)
        {
            Attempts.Add(portName);
            if (string.Equals(portName, "COM5", StringComparison.OrdinalIgnoreCase))
            {
                onComOpen();
                throw new IOException("Port COM5 is busy.");
            }

            return inner.Open(portName);
        }
    }
}
