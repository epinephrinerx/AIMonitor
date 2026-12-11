using System.Globalization;

namespace AIMonitor.Application.Display;

public static class BridgeEndpoint
{
    public const string Prefix = "tcp:";
    public const int DefaultPort = 7782;
    public const int MinPort = 1;
    public const int MaxPort = 65535;
    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(3);

    public static bool IsValidPort(int port) => port is >= MinPort and <= MaxPort;

    public static int? ParsePortText(string? text)
    {
        var value = text?.Trim();
        if (value is null || value.Length is < 1 or > 5 || value.Any(static c => !char.IsAsciiDigit(c))) return null;
        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && IsValidPort(port) ? port : null;
    }

    public static string PortName(int port) => IsValidPort(port)
        ? Prefix + port.ToString(CultureInfo.InvariantCulture)
        : throw new ArgumentOutOfRangeException(nameof(port));

    public static bool TryParse(string? portName, out int port)
    {
        port = 0;
        if (portName is null || !portName.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return false;
        var value = portName.AsSpan(Prefix.Length);
        if (value.Length is < 1 or > 5) return false;
        foreach (var c in value) if (!char.IsAsciiDigit(c)) return false;
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out port) && IsValidPort(port)) return true;
        port = 0;
        return false;
    }

    public static string DisplayName(int port) => IsValidPort(port)
        ? $"CenterMonitor Bridge (127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)})"
        : throw new ArgumentOutOfRangeException(nameof(port));
}
