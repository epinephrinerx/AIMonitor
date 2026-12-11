using System.Net;
using System.Net.Sockets;
using System.Text;
using AIMonitor.Application.Display;
using AIMonitor.Infrastructure.Display;
using AIMonitor.TestSupport;

namespace AIMonitor.Infrastructure.Tests.Display;

/// <summary>
/// R-031 S4 / R2 / R4 / R5 / R7: the TCP connection to the CenterMonitor Bridge. Only loopback sockets on an
/// ephemeral port are used; the wrapped serial port is a fake.
/// </summary>
public sealed class DisplayConnectionPortTests : IDisposable
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly FakeSerialDisplayPort _serial = new();
    private readonly List<IDisposable> _cleanup = [];

    public DisplayConnectionPortTests() => _listener.Start();

    public void Dispose()
    {
        foreach (var item in _cleanup)
        {
            try { item.Dispose(); } catch { /* ignore */ }
        }

        _listener.Stop();
    }

    private int ListenerPort => ((IPEndPoint)_listener.LocalEndpoint).Port;

    private string BridgeName => BridgeEndpoint.PortName(ListenerPort);

    private DisplayConnectionPort CreatePort() => new(_serial);

    /// <summary>Opens the bridge connection and accepts it on the listener side.</summary>
    private (ISerialDisplayConnection Client, TcpClient Server) Connect()
    {
        var accept = _listener.AcceptTcpClientAsync();
        var client = CreatePort().Open(BridgeName);
        _cleanup.Add(client);
        Assert.True(accept.Wait(Wait), "The listener never accepted the connection.");
        var server = accept.Result;
        _cleanup.Add(server);
        return (client, server);
    }

    private static byte[] ReadExactly(TcpClient server, int count)
    {
        using var cts = new CancellationTokenSource(Wait);
        var buffer = new byte[count];
        var stream = server.GetStream();
        var read = 0;
        while (read < count)
        {
            var n = stream.ReadAsync(buffer.AsMemory(read, count - read), cts.Token).AsTask().GetAwaiter().GetResult();
            Assert.True(n > 0, "The peer closed before the expected bytes arrived.");
            read += n;
        }

        return buffer;
    }

    private static string ReadServerLine(TcpClient server)
    {
        var sb = new StringBuilder();
        while (true)
        {
            var b = ReadExactly(server, 1)[0];
            if (b == (byte)'\n')
            {
                return sb.ToString();
            }

            sb.Append((char)b);
        }
    }

    private static void Send(TcpClient server, string text)
    {
        var bytes = new UTF8Encoding(false).GetBytes(text);
        server.GetStream().Write(bytes, 0, bytes.Length);
        server.GetStream().Flush();
    }

    private static void Send(TcpClient server, byte[] bytes)
    {
        server.GetStream().Write(bytes, 0, bytes.Length);
        server.GetStream().Flush();
    }

    // ---- S4 construction and routing ----

    [Fact]
    public void Constructor_NullSerial_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new DisplayConnectionPort(null!));

    [Fact]
    public void GetPortNames_ComesFromTheWrappedSerialPortOnly()
    {
        _serial.Add("COM3");
        _serial.Add("COM7");

        var names = CreatePort().GetPortNames();

        Assert.Equal(["COM3", "COM7"], names);
        Assert.DoesNotContain(names, n => n.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(1, _serial.GetPortNamesCalls);
    }

    [Fact]
    public void Open_NonTcpName_GoesToTheWrappedSerialPort()
    {
        var device = _serial.Add("COM5", DisplayFeed.ExpectedPong);

        using var connection = CreatePort().Open("COM5");

        Assert.Equal(["COM5"], _serial.Opened);
        Assert.Equal("COM5", connection.PortName);
        Assert.Equal(1, device.OpenConnections);
    }

    [Theory]
    [InlineData("tcp:localhost:7782")]
    [InlineData("tcp:0")]
    [InlineData("tcp:")]
    [InlineData("TCP:65536")]
    [InlineData("tcp: 80")]
    public void Open_MalformedTcpName_ThrowsArgumentException_WithoutTouchingTheSerialPort(string name)
    {
        Assert.Throws<ArgumentException>(() => CreatePort().Open(name));

        Assert.Empty(_serial.Opened);
    }

    [Fact]
    public void Open_NothingListening_ThrowsIoOrSocketException_NeverAggregate()
    {
        var free = new TcpListener(IPAddress.Loopback, 0);
        free.Start();
        var port = ((IPEndPoint)free.LocalEndpoint).Port;
        free.Stop();

        var ex = Record.Exception(() => CreatePort().Open(BridgeEndpoint.PortName(port)));

        Assert.NotNull(ex);
        Assert.True(ex is IOException or SocketException, $"Unexpected {ex!.GetType()}");
        Assert.Empty(_serial.Opened);
    }

    [Fact]
    public void Open_PortNameIsEchoedExactly_AndPrefixIsCaseInsensitive()
    {
        var name = "TCP:" + ListenerPort;
        var accept = _listener.AcceptTcpClientAsync();

        using var connection = CreatePort().Open(name);
        _cleanup.Add(accept.GetAwaiter().GetResult());

        Assert.Equal(name, connection.PortName);
        Assert.Empty(_serial.Opened);
    }

    [Fact]
    public void Open_ConnectsToIpv4Loopback()
    {
        var (_, server) = Connect();

        var remote = (IPEndPoint)server.Client.RemoteEndPoint!;
        Assert.Equal(IPAddress.Loopback, remote.Address);
    }

    [Fact]
    public void PortName_IsTheNamePassedToOpen()
    {
        var (client, _) = Connect();

        Assert.Equal(BridgeName, client.PortName);
        Assert.StartsWith("tcp:", client.PortName);
    }

    // ---- writing ----

    [Fact]
    public void WriteLine_SendsUtf8WithoutBomAndALineFeed()
    {
        var (client, server) = Connect();

        client.WriteLine("ping é");

        var expected = new UTF8Encoding(false).GetBytes("ping é\n");
        Assert.Equal(expected, ReadExactly(server, expected.Length));
    }

    [Fact]
    public void WriteLine_LargeLine_IsSentCompletely()
    {
        var (client, server) = Connect();
        var line = new string('x', 300_000);
        var received = Task.Run(() => ReadExactly(server, line.Length + 1));

        client.WriteLine(line);

        Assert.True(received.Wait(Wait));
        Assert.Equal(line.Length + 1, received.Result.Length);
        Assert.Equal((byte)'\n', received.Result[^1]);
    }

    // ---- reading ----

    [Fact]
    public void PingPong_TrimsTheCarriageReturn()
    {
        var (client, server) = Connect();

        client.WriteLine(DisplayFeed.PingLine);
        Assert.Equal("ping", ReadServerLine(server));
        Send(server, "pong aimonitor-cyd 1\r\n");

        Assert.Equal(DisplayFeed.ExpectedPong, client.ReadLine(Wait));
    }

    [Fact]
    public void ReadLine_OnlyOneTrailingCarriageReturnIsRemoved()
    {
        var (client, server) = Connect();

        Send(server, "a\r\r\nb\n");

        Assert.Equal("a\r", client.ReadLine(Wait));
        Assert.Equal("b", client.ReadLine(Wait));
    }

    [Fact]
    public void ReadLine_TwoLinesInOneSegment_AreReturnedOneByOne()
    {
        var (client, server) = Connect();

        Send(server, "ok\npong aimonitor-cyd 1\n");

        Assert.Equal("ok", client.ReadLine(Wait));
        Assert.Equal("pong aimonitor-cyd 1", client.ReadLine(Wait));
    }

    [Fact]
    public void ReadLine_OneLineSplitAcrossSegments_IsJoined()
    {
        var (client, server) = Connect();
        var read = Task.Run(() => client.ReadLine(Wait));

        Send(server, "pong aimon");
        Thread.Sleep(150);
        Send(server, "itor-cyd 1\r");
        Thread.Sleep(150);
        Send(server, "\n");

        Assert.True(read.Wait(Wait));
        Assert.Equal("pong aimonitor-cyd 1", read.Result);
    }

    [Fact]
    public void ReadLine_MultiByteCharacterSplitAcrossSegments_DecodesCorrectly()
    {
        var (client, server) = Connect();
        var bytes = new UTF8Encoding(false).GetBytes("ok é€\n");
        var split = Array.IndexOf(bytes, (byte)0xC3) + 1; // between the two bytes of 'é'
        var read = Task.Run(() => client.ReadLine(Wait));

        Send(server, bytes[..split]);
        Thread.Sleep(150);
        Send(server, bytes[split..]);

        Assert.True(read.Wait(Wait));
        Assert.Equal("ok é€", read.Result);
    }

    [Fact]
    public void ReadLine_NothingArrives_ReturnsNullAfterTheTimeout()
    {
        var (client, _) = Connect();
        var started = DateTime.UtcNow;

        var line = client.ReadLine(TimeSpan.FromMilliseconds(200));

        Assert.Null(line);
        Assert.True(DateTime.UtcNow - started >= TimeSpan.FromMilliseconds(150));
    }

    [Fact]
    public void ReadLine_PartialLineIsKeptAcrossATimeout()
    {
        var (client, server) = Connect();
        Send(server, "pong aimon");

        Assert.Null(client.ReadLine(TimeSpan.FromMilliseconds(200)));

        Send(server, "itor-cyd 1\n");
        Assert.Equal("pong aimonitor-cyd 1", client.ReadLine(Wait));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ReadLine_ZeroOrNegativeTimeout_ReturnsNullWhenNoFullLineIsBuffered_AndDoesNotThrow(int milliseconds)
    {
        var (client, server) = Connect();

        Assert.Null(client.ReadLine(TimeSpan.FromMilliseconds(milliseconds)));

        Send(server, "partial");
        Thread.Sleep(100);
        Assert.Null(client.ReadLine(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void ReadLine_ZeroTimeout_ReturnsALineThatIsAlreadyAvailable()
    {
        var (client, server) = Connect();
        Send(server, "ok\nsecond\n");
        Thread.Sleep(150);

        Assert.Equal("ok", client.ReadLine(TimeSpan.Zero));
        Assert.Equal("second", client.ReadLine(TimeSpan.Zero));
    }

    [Fact]
    public void ReadLine_UnterminatedLineLongerThan65536Bytes_ThrowsIOException()
    {
        var (client, server) = Connect();
        var sender = Task.Run(() =>
        {
            try { Send(server, new byte[70_000].Select(static _ => (byte)'a').ToArray()); } catch (IOException) { }
        });

        Assert.Throws<IOException>(() => client.ReadLine(Wait));
        sender.Wait(Wait);
    }

    // ---- peer close (R2, R5) ----

    [Fact]
    public void PeerClose_ReadLineThrowsIOException_ThenWriteLineOnTheSameConnectionThrowsIOException()
    {
        var (client, server) = Connect();
        server.Close();

        var read = Assert.Throws<IOException>(() => client.ReadLine(Wait));
        Assert.Contains("closed", read.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<IOException>(() => client.WriteLine("ping"));
        Assert.Throws<IOException>(() => client.ReadLine(TimeSpan.FromMilliseconds(100)));
    }

    [Fact]
    public void PeerClosesAnIdleConnection_FirstWriteLineThrowsIOException_WithoutAnEarlierRead()
    {
        var (client, server) = Connect();
        server.Close();
        Thread.Sleep(200);

        Assert.Throws<IOException>(() => client.WriteLine("ping"));
    }

    [Fact]
    public void PeerClose_AfterAnUnterminatedPartialLine_ThrowsIOException()
    {
        var (client, server) = Connect();
        Send(server, "pong aim");
        server.Close();

        Assert.Throws<IOException>(() => client.ReadLine(Wait));
    }

    [Fact]
    public void PeerClose_CompleteLinesAlreadyBufferedAreReturnedBeforeTheEofIsReported()
    {
        var (client, server) = Connect();
        Send(server, "ok\nlast\npartial");
        server.Close();
        Thread.Sleep(200);

        Assert.Equal("ok", client.ReadLine(Wait));
        Assert.Equal("last", client.ReadLine(Wait));
        Assert.Throws<IOException>(() => client.ReadLine(Wait));
    }

    // ---- stale input (R7) ----

    [Fact]
    public void WriteLine_DiscardsASecondLineFromAnEarlierSegment()
    {
        var (client, server) = Connect();
        Send(server, "ok\nstale-second\n");
        Assert.Equal("ok", client.ReadLine(Wait));

        client.WriteLine("ping");
        Assert.Equal("ping", ReadServerLine(server));
        Send(server, "pong aimonitor-cyd 1\n");

        Assert.Equal("pong aimonitor-cyd 1", client.ReadLine(Wait));
    }

    [Fact]
    public void WriteLine_DiscardsALineThePeerSentBeforeTheWrite()
    {
        var (client, server) = Connect();
        Send(server, "stale ok\n");
        Thread.Sleep(200);

        client.WriteLine("ping");
        Assert.Equal("ping", ReadServerLine(server));
        Send(server, "pong aimonitor-cyd 1\n");

        Assert.Equal("pong aimonitor-cyd 1", client.ReadLine(Wait));
    }

    // ---- dispose ----

    [Fact]
    public void Dispose_Twice_DoesNotThrow()
    {
        var (client, _) = Connect();

        client.Dispose();
        var ex = Record.Exception(client.Dispose);

        Assert.Null(ex);
    }

    [Fact]
    public void Dispose_AfterThePeerClosed_DoesNotThrow()
    {
        var (client, server) = Connect();
        server.Close();
        Thread.Sleep(100);
        Assert.Throws<IOException>(() => client.ReadLine(Wait));

        var ex = Record.Exception(client.Dispose);

        Assert.Null(ex);
    }

    [Fact]
    public void Dispose_ClosesTheSocket_SoThePeerSeesEndOfStream()
    {
        var (client, server) = Connect();

        client.Dispose();

        var buffer = new byte[1];
        using var cts = new CancellationTokenSource(Wait);
        var n = server.GetStream().ReadAsync(buffer, cts.Token).AsTask().GetAwaiter().GetResult();
        Assert.Equal(0, n);
    }

    // ---- through DisplayFeed ----

    [Fact]
    public void DisplayFeed_ConnectsOverTheBridge_AndSendsAFrame()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 11, 8, 0, 0, TimeSpan.Zero));
        using var feed = new DisplayFeed(CreatePort(), clock);
        var serverLines = new List<string>();
        var serverTask = Task.Run(() =>
        {
            using var server = _listener.AcceptTcpClient();
            var stream = server.GetStream();
            var reader = new StreamReader(stream, new UTF8Encoding(false));
            stream.ReadTimeout = 5000;
            for (var i = 0; i < 2; i++)
            {
                var line = reader.ReadLine()!;
                lock (serverLines) { serverLines.Add(line); }
                var reply = line == DisplayFeed.PingLine ? DisplayFeed.ExpectedPong + "\r\n" : "ok\r\n";
                var bytes = Encoding.UTF8.GetBytes(reply);
                stream.Write(bytes, 0, bytes.Length);
            }
        });
        feed.Configure(true, BridgeName);
        feed.Publish(_ => "frame-1");

        feed.Step();

        Assert.True(serverTask.Wait(Wait));
        Assert.Equal(DisplayFeedState.Connected, feed.State);
        Assert.Equal(BridgeName, feed.ConnectedPort);
        Assert.Equal([DisplayFeed.PingLine, "frame-1"], serverLines);
    }
}
