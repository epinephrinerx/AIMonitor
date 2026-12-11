using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using AIMonitor.Application.Display;

namespace AIMonitor.Infrastructure.Display;

/// <summary>Routes local TCP bridge endpoints to sockets and other names to USB serial.</summary>
public sealed class DisplayConnectionPort : ISerialDisplayPort
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);
    private readonly ISerialDisplayPort _serial;

    public DisplayConnectionPort() : this(new SerialPortDisplayPort()) { }

    public DisplayConnectionPort(ISerialDisplayPort serial) => _serial = serial ?? throw new ArgumentNullException(nameof(serial));

    public IReadOnlyList<string> GetPortNames() => _serial.GetPortNames();

    public ISerialDisplayConnection Open(string portName)
    {
        if (portName is not null && BridgeEndpoint.TryParse(portName, out var port)) return OpenBridge(portName, port);
        if (portName is not null && portName.StartsWith(BridgeEndpoint.Prefix, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid CenterMonitor Bridge port.", nameof(portName));
        return _serial.Open(portName!);
    }

    private static BridgeConnection OpenBridge(string name, int port)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true, SendTimeout = 1000 };
        try
        {
            using var timeout = new CancellationTokenSource(ConnectTimeout);
            try
            {
                socket.ConnectAsync(new IPEndPoint(IPAddress.Loopback, port), timeout.Token).AsTask().GetAwaiter().GetResult();
            }
            catch (OperationCanceledException ex)
            {
                throw new IOException($"CenterMonitor Bridge did not accept a connection on 127.0.0.1:{port}.", ex);
            }
            return new BridgeConnection(socket, name);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    internal sealed class BridgeConnection(Socket socket, string name) : ISerialDisplayConnection
    {
        private const int MaxPartialLineBytes = 65_536;
        private readonly List<byte> _buffer = [];
        private bool _closed;
        public string PortName => name;

        public void WriteLine(string line)
        {
            EnsureOpen();
            _buffer.Clear();
            var scratch = new byte[4096];
            try
            {
                while (socket.Poll(0, SelectMode.SelectRead))
                {
                    var count = socket.Receive(scratch, SocketFlags.None);
                    if (count == 0) throw MarkClosed();
                }
                var bytes = Encoding.UTF8.GetBytes(line + "\n");
                var sent = 0;
                while (sent < bytes.Length) sent += socket.Send(bytes, sent, bytes.Length - sent, SocketFlags.None);
            }
            catch (SocketException ex) { throw new IOException("CenterMonitor Bridge connection failed.", ex); }
            catch (ObjectDisposedException ex) { throw new IOException("CenterMonitor Bridge closed the connection.", ex); }
        }

        public string? ReadLine(TimeSpan timeout)
        {
            EnsureOpen();
            var deadline = Stopwatch.GetTimestamp() + (long)Math.Max(0, timeout.TotalSeconds * Stopwatch.Frequency);
            var scratch = new byte[4096];
            while (true)
            {
                var newline = _buffer.IndexOf((byte)'\n');
                if (newline >= 0)
                {
                    var length = newline > 0 && _buffer[newline - 1] == (byte)'\r' ? newline - 1 : newline;
                    var result = Encoding.UTF8.GetString(CollectionsMarshal.AsSpan(_buffer)[..length]);
                    _buffer.RemoveRange(0, newline + 1);
                    return result;
                }
                if (_buffer.Count > MaxPartialLineBytes) throw new IOException("CenterMonitor Bridge line exceeded 65,536 bytes.");

                var remainingTicks = deadline - Stopwatch.GetTimestamp();
                try
                {
                    if (timeout <= TimeSpan.Zero || remainingTicks <= 0)
                    {
                        if (!socket.Poll(0, SelectMode.SelectRead)) return null;
                    }
                    else
                    {
                        var micros = (int)Math.Min(int.MaxValue, Math.Max(1, remainingTicks * 1_000_000L / Stopwatch.Frequency));
                        if (!socket.Poll(micros, SelectMode.SelectRead)) return null;
                    }

                    var count = socket.Receive(scratch, SocketFlags.None);
                    if (count == 0) throw MarkClosed();
                    for (var i = 0; i < count; i++) _buffer.Add(scratch[i]);
                }
                catch (SocketException ex) { throw new IOException("CenterMonitor Bridge connection failed.", ex); }
                catch (ObjectDisposedException ex) { throw new IOException("CenterMonitor Bridge closed the connection.", ex); }
            }
        }

        private void EnsureOpen()
        {
            if (_closed) throw new IOException("CenterMonitor Bridge closed the connection.");
        }

        private IOException MarkClosed()
        {
            _closed = true;
            return new IOException("CenterMonitor Bridge closed the connection.");
        }

        public void Dispose()
        {
            _closed = true;
            try { socket.Shutdown(SocketShutdown.Both); } catch { }
            try { socket.Dispose(); } catch { }
        }
    }
}
