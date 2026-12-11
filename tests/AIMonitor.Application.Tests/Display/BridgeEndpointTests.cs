using System.Globalization;
using AIMonitor.Application.Display;

namespace AIMonitor.Application.Tests.Display;

/// <summary>R-031 S2 / R8: the "tcp:N" port name of the CenterMonitor Bridge.</summary>
public sealed class BridgeEndpointTests
{
    [Fact]
    public void Constants_MatchTheSpec()
    {
        Assert.Equal("tcp:", BridgeEndpoint.Prefix);
        Assert.Equal(7782, BridgeEndpoint.DefaultPort);
        Assert.Equal(1, BridgeEndpoint.MinPort);
        Assert.Equal(65535, BridgeEndpoint.MaxPort);
        Assert.Equal(TimeSpan.FromSeconds(3), BridgeEndpoint.RetryInterval);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(80, true)]
    [InlineData(7782, true)]
    [InlineData(65535, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(65536, false)]
    [InlineData(int.MinValue, false)]
    [InlineData(int.MaxValue, false)]
    public void IsValidPort_AcceptsOneToSixtyFiveThousandFiveHundredThirtyFive(int port, bool expected) =>
        Assert.Equal(expected, BridgeEndpoint.IsValidPort(port));

    [Theory]
    [InlineData("7782", 7782)]
    [InlineData("07782", 7782)]
    [InlineData("1", 1)]
    [InlineData("65535", 65535)]
    [InlineData("  80  ", 80)]
    [InlineData("\t80\r\n", 80)]
    [InlineData("00001", 1)]
    public void ParsePortText_AcceptsOneToFiveAsciiDigitsInRange(string text, int expected) =>
        Assert.Equal(expected, BridgeEndpoint.ParsePortText(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("00000")]
    [InlineData("65536")]
    [InlineData("99999")]
    [InlineData("+80")]
    [InlineData("-80")]
    [InlineData("80a")]
    [InlineData("8 0")]
    [InlineData("123456")]
    [InlineData("000001")]
    [InlineData("١٢")]
    [InlineData("80.0")]
    public void ParsePortText_RejectsEverythingElse(string? text) =>
        Assert.Null(BridgeEndpoint.ParsePortText(text));

    [Theory]
    [InlineData("tcp:7782", 7782)]
    [InlineData("TCP:80", 80)]
    [InlineData("Tcp:1", 1)]
    [InlineData("tcp:65535", 65535)]
    [InlineData("tcp:07782", 7782)]
    public void TryParse_AcceptsPrefixCaseInsensitivelyThenDigits(string name, int expected)
    {
        Assert.True(BridgeEndpoint.TryParse(name, out var port));
        Assert.Equal(expected, port);
    }

    [Theory]
    [InlineData("tcp:")]
    [InlineData("tcp:0")]
    [InlineData("tcp:65536")]
    [InlineData("tcp: 80")]
    [InlineData("tcp:80 ")]
    [InlineData("tcp:+80")]
    [InlineData("tcp:localhost:80")]
    [InlineData("tcp:123456")]
    [InlineData("tcp:١٢")]
    [InlineData("COM5")]
    [InlineData("auto")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParse_RejectsEverythingElse_AndZeroesThePort(string? name)
    {
        Assert.False(BridgeEndpoint.TryParse(name, out var port));
        Assert.Equal(0, port);
    }

    [Theory]
    [InlineData(7782, "tcp:7782")]
    [InlineData(1, "tcp:1")]
    [InlineData(65535, "tcp:65535")]
    public void PortName_FormatsThePrefixAndThePort(int port, string expected)
    {
        Assert.Equal(expected, BridgeEndpoint.PortName(port));
        Assert.True(BridgeEndpoint.TryParse(expected, out var back));
        Assert.Equal(port, back);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    [InlineData(-5)]
    public void PortName_InvalidPort_ThrowsArgumentOutOfRange(int port) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BridgeEndpoint.PortName(port));

    [Fact]
    public void DisplayName_ShowsLoopbackAndPort() =>
        Assert.Equal("CenterMonitor Bridge (127.0.0.1:7782)", BridgeEndpoint.DisplayName(7782));

    [Fact]
    public void DisplayName_UsesInvariantDigits_UnderAnyCulture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            Assert.Equal("CenterMonitor Bridge (127.0.0.1:65535)", BridgeEndpoint.DisplayName(65535));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    public void DisplayName_InvalidPort_ThrowsArgumentOutOfRange(int port) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BridgeEndpoint.DisplayName(port));
}
