using AIMonitor.Application.Display;
using AIMonitor.Application.Settings;

namespace AIMonitor.Application.Tests.Settings;

/// <summary>R-031 S1 / R8: the display connection choice (USB serial or CenterMonitor Bridge) in the settings.</summary>
public sealed class AppSettingsBridgeTests
{
    [Fact]
    public void Defaults_AreComAnd7782()
    {
        var settings = new AppSettings();

        Assert.Equal("com", settings.EspDisplayConnection);
        Assert.Equal(7782, settings.EspBridgePort);
        Assert.False(settings.EspDisplayUsesBridge());
        Assert.Equal("com", AppSettings.EspDisplayConnectionCom);
        Assert.Equal("bridge", AppSettings.EspDisplayConnectionBridge);
        var normalized = settings.Normalize();
        Assert.Equal("com", normalized.EspDisplayConnection);
        Assert.Equal(7782, normalized.EspBridgePort);
    }

    [Theory]
    [InlineData("com", "com")]
    [InlineData("bridge", "bridge")]
    [InlineData("COM", "com")]
    [InlineData("Bridge", "com")]
    [InlineData("BRIDGE", "com")]
    [InlineData(" bridge", "com")]
    [InlineData("bridge ", "com")]
    [InlineData("", "com")]
    [InlineData("tcp", "com")]
    [InlineData(null, "com")]
    public void Normalize_KeepsOnlyExactComOrBridge(string? input, string expected) =>
        Assert.Equal(expected, new AppSettings { EspDisplayConnection = input! }.Normalize().EspDisplayConnection);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(80, 80)]
    [InlineData(7782, 7782)]
    [InlineData(65535, 65535)]
    [InlineData(0, 7782)]
    [InlineData(-1, 7782)]
    [InlineData(65536, 7782)]
    [InlineData(int.MaxValue, 7782)]
    public void Normalize_BridgePortOutsideRangeBecomes7782(int input, int expected) =>
        Assert.Equal(expected, new AppSettings { EspBridgePort = input }.Normalize().EspBridgePort);

    [Fact]
    public void BridgeChoice_NeverAltersTheSavedComPort()
    {
        var settings = new AppSettings
        {
            EspDisplayConnection = "bridge",
            EspBridgePort = 9000,
            EspDisplayPort = "com7"
        }.Normalize();

        Assert.Equal("COM7", settings.EspDisplayPort);
        Assert.Equal("bridge", settings.EspDisplayConnection);
        Assert.True(settings.EspDisplayUsesBridge());
    }

    [Fact]
    public void EspDisplayFeedPort_BridgeMode_IsTcpAndThePort()
    {
        var settings = new AppSettings { EspDisplayConnection = "bridge", EspBridgePort = 9000, EspDisplayPort = "COM5" };

        Assert.Equal("tcp:9000", settings.EspDisplayFeedPort());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(65536)]
    public void EspDisplayFeedPort_BridgeModeWithInvalidPort_UsesDefaultWithoutThrowing(int port)
    {
        var settings = new AppSettings { EspDisplayConnection = "bridge", EspBridgePort = port };

        Assert.Equal("tcp:7782", settings.EspDisplayFeedPort());
    }

    [Theory]
    [InlineData("COM5", "COM5")]
    [InlineData("com5", "COM5")]
    [InlineData("auto", "auto")]
    [InlineData("", "auto")]
    [InlineData(null, "auto")]
    [InlineData("tcp:7782", "auto")]
    [InlineData("garbage", "auto")]
    public void EspDisplayFeedPort_ComMode_IsTheNormalizedComPort_NeverTcp(string? comPort, string expected)
    {
        var settings = new AppSettings { EspDisplayConnection = "com", EspBridgePort = 9000, EspDisplayPort = comPort! };

        Assert.Equal(expected, settings.EspDisplayFeedPort());
    }

    [Fact]
    public void EspDisplayFeedPort_UnknownConnectionValue_IsTreatedAsCom()
    {
        var settings = new AppSettings { EspDisplayConnection = "Bridge", EspDisplayPort = "COM3" };

        Assert.False(settings.EspDisplayUsesBridge());
        Assert.Equal("COM3", settings.EspDisplayFeedPort());
    }

    [Fact]
    public void EspDisplayFeedPort_InBridgeMode_IsAcceptedByBridgeEndpointTryParse()
    {
        var settings = new AppSettings { EspDisplayConnection = "bridge", EspBridgePort = 1234 };

        Assert.True(BridgeEndpoint.TryParse(settings.EspDisplayFeedPort(), out var port));
        Assert.Equal(1234, port);
    }
}
