using AIMonitor.Application.Settings;

namespace AIMonitor.Application.Tests.Settings;

/// <summary>R-022: the ESP32 display settings default to off and keep only valid port names.</summary>
public sealed class AppSettingsEspDisplayTests
{
    [Fact]
    public void Defaults_AreOff_AndAutomaticPort()
    {
        var settings = new AppSettings();

        Assert.False(settings.EspDisplayEnabled);
        Assert.Equal("auto", settings.EspDisplayPort);
        Assert.False(settings.Normalize().EspDisplayEnabled);
        Assert.Equal("auto", settings.Normalize().EspDisplayPort);
    }

    [Theory]
    [InlineData("COM5", "COM5")]
    [InlineData("com5", "COM5")]
    [InlineData("  COM12 ", "COM12")]
    [InlineData("COM1", "COM1")]
    [InlineData("COM256", "COM256")]
    [InlineData("auto", "auto")]
    [InlineData("AUTO", "auto")]
    [InlineData("", "auto")]
    [InlineData(null, "auto")]
    [InlineData("COM0", "auto")]
    [InlineData("COM05", "auto")]
    [InlineData("COM257", "auto")]
    [InlineData("COM", "auto")]
    [InlineData("COM-1", "auto")]
    [InlineData("COM5x", "auto")]
    [InlineData("/dev/ttyUSB0", "auto")]
    [InlineData(@"\\.\COM5", "auto")]
    public void NormalizeDisplayPort_KeepsWindowsPortNamesOnly(string? input, string expected)
    {
        Assert.Equal(expected, AppSettings.NormalizeDisplayPort(input));
        Assert.Equal(expected, new AppSettings { EspDisplayPort = input! }.Normalize().EspDisplayPort);
    }

    [Fact]
    public void Normalize_KeepsTheEnabledChoice()
    {
        var settings = new AppSettings { EspDisplayEnabled = true, EspDisplayPort = "com7" }.Normalize();

        Assert.True(settings.EspDisplayEnabled);
        Assert.Equal("COM7", settings.EspDisplayPort);
    }

    [Fact]
    public void EspDisplayChoices_DefaultToNotChosen()
    {
        // R-029 P1: both default "" = not chosen yet, so the PC omits the field and the board keeps its own choice.
        var settings = new AppSettings();

        Assert.Equal("", settings.EspDisplayView);
        Assert.Equal("", settings.EspDisplayStyle);
        Assert.Equal("", settings.Normalize().EspDisplayView);
        Assert.Equal("", settings.Normalize().EspDisplayStyle);
    }

    [Fact]
    public void EspDisplayChoiceConstants_AreTheProtocolValues()
    {
        // R-029 P1: the exact strings of the field contract (firmware PHASE2.md §1.1, §2).
        Assert.Equal("quota", AppSettings.EspDisplayViewQuota);
        Assert.Equal("service", AppSettings.EspDisplayViewService);
        Assert.Equal("gauge", AppSettings.EspDisplayStyleGauge);
        Assert.Equal("bar", AppSettings.EspDisplayStyleBar);
    }

    [Theory]
    [InlineData("quota", "quota")]
    [InlineData("service", "service")]
    [InlineData("", "")]
    [InlineData("Quota", "")]
    [InlineData("SERVICE", "")]
    [InlineData("service ", "")]
    [InlineData(" quota", "")]
    [InlineData("tree", "")]
    [InlineData(null, "")]
    public void NormalizeEspDisplayView_KeepsExactValuesOnly(string? input, string expected)
    {
        // R-029 P1: exact, case-sensitive match; anything else becomes "".
        Assert.Equal(expected, new AppSettings { EspDisplayView = input! }.Normalize().EspDisplayView);
    }

    [Theory]
    [InlineData("gauge", "gauge")]
    [InlineData("bar", "bar")]
    [InlineData("", "")]
    [InlineData("Gauge", "")]
    [InlineData("BAR", "")]
    [InlineData("bar ", "")]
    [InlineData("dot", "")]
    [InlineData(null, "")]
    public void NormalizeEspDisplayStyle_KeepsExactValuesOnly(string? input, string expected)
    {
        // R-029 P1: exact, case-sensitive match; anything else becomes "".
        Assert.Equal(expected, new AppSettings { EspDisplayStyle = input! }.Normalize().EspDisplayStyle);
    }

    [Fact]
    public void EspDisplayChoices_AreSeparateFromTheTrayMeterSettings()
    {
        // R-029 P1: the board choices never change MainView or MeterStyle.
        var defaults = new AppSettings();
        var settings = new AppSettings { EspDisplayView = "service", EspDisplayStyle = "bar" }.Normalize();

        Assert.Equal(defaults.MainView, settings.MainView);
        Assert.Equal(defaults.MeterStyle, settings.MeterStyle);
    }
}
