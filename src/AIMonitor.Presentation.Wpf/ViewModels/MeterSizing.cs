using AIMonitor.Application.Settings;

namespace AIMonitor.Presentation.Wpf.ViewModels;

/// <summary>Measurements of a main-window meter card for one gauge size (R-026).</summary>
public sealed record MeterMetrics(
    double GaugeHeight,
    double BarThickness,
    double PadX,
    double PadY,
    double SeverityFont,
    double ResetFont,
    double BarTitleFont,
    double BarValueFont);

/// <summary>Maps the gauge size setting to card measurements. Pure.</summary>
public static class MeterSizing
{
    private static readonly MeterMetrics Large = new(190, 12, 12, 10, 12, 11, 13, 15);
    private static readonly MeterMetrics Medium = new(150, 9, 10, 8, 12, 11, 12, 14);
    private static readonly MeterMetrics Small = new(110, 6, 8, 6, 11, 10, 11, 13);

    /// <summary>The metrics for <paramref name="gaugeSize"/>; anything unknown is large.</summary>
    public static MeterMetrics For(string gaugeSize) => gaugeSize switch
    {
        AppSettings.GaugeSizeMedium => Medium,
        AppSettings.GaugeSizeSmall => Small,
        _ => Large,
    };
}
