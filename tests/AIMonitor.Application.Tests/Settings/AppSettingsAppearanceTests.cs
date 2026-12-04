using AIMonitor.Application.Settings;

namespace AIMonitor.Application.Tests.Settings;

/// <summary>R-026/R-028 S1: the meter style and gauge size settings default, keep exact values, and normalise anything else.</summary>
public sealed class AppSettingsAppearanceTests
{
    [Fact]
    public void Defaults_AreGaugeAndLarge()
    {
        var settings = new AppSettings();

        Assert.Equal("gauge", settings.MeterStyle);
        Assert.Equal("large", settings.GaugeSize);
        Assert.Equal(AppSettings.MeterStyleGauge, settings.MeterStyle);
        Assert.Equal(AppSettings.MeterStyleBar, "bar");
        Assert.Equal(AppSettings.GaugeSizeLarge, settings.GaugeSize);
        Assert.Equal(AppSettings.GaugeSizeMedium, "medium");
        Assert.Equal(AppSettings.GaugeSizeSmall, "small");
    }

    [Fact]
    public void ConstructedWithoutTheNewKeys_LoadsAsTheDefaults()
    {
        // S1 "settings files without the keys load as the defaults": a JSON store deserialises each
        // missing key by leaving the record-initialiser default in place, which this mirrors. A load
        // through the real JsonSettingsStore belongs to the Infrastructure tests (out of this scope).
        var settings = new AppSettings { Theme = "dark", ActiveProvider = "agy" };

        Assert.Equal(AppSettings.MeterStyleGauge, settings.MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, settings.GaugeSize);
        Assert.Equal(AppSettings.MeterStyleGauge, settings.Normalize().MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, settings.Normalize().GaugeSize);
    }

    [Theory]
    [InlineData("gauge", "gauge")]
    [InlineData("bar", "bar")]
    [InlineData("Gauge", "gauge")]
    [InlineData("BAR", "gauge")]
    [InlineData("pages", "gauge")]
    [InlineData("", "gauge")]
    [InlineData(" gauge", "gauge")]
    public void Normalize_MeterStyleIsExactMatchOnly(string stored, string expected)
    {
        var normalized = (new AppSettings { MeterStyle = stored }).Normalize();

        Assert.Equal(expected, normalized.MeterStyle);
    }

    [Theory]
    [InlineData("large", "large")]
    [InlineData("medium", "medium")]
    [InlineData("small", "small")]
    [InlineData("Large", "large")]
    [InlineData("MEDIUM", "large")]
    [InlineData("xl", "large")]
    [InlineData("", "large")]
    [InlineData(" medium", "large")]
    public void Normalize_GaugeSizeIsExactMatchOnly(string stored, string expected)
    {
        var normalized = (new AppSettings { GaugeSize = stored }).Normalize();

        Assert.Equal(expected, normalized.GaugeSize);
    }

    [Fact]
    public void Normalize_NullValues_BecomeTheDefaults()
    {
        var normalized = (new AppSettings { MeterStyle = null!, GaugeSize = null! }).Normalize();

        Assert.Equal(AppSettings.MeterStyleGauge, normalized.MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, normalized.GaugeSize);
    }

    [Fact]
    public void Normalize_KeepsValidCombinations_AndIsStableForTheDefaults()
    {
        var barSmall = (new AppSettings { MeterStyle = "bar", GaugeSize = "small" }).Normalize();
        Assert.Equal("bar", barSmall.MeterStyle);
        Assert.Equal("small", barSmall.GaugeSize);

        var twice = (new AppSettings { MeterStyle = "junk", GaugeSize = "junk" }).Normalize().Normalize();
        Assert.Equal(AppSettings.MeterStyleGauge, twice.MeterStyle);
        Assert.Equal(AppSettings.GaugeSizeLarge, twice.GaugeSize);
    }
}
