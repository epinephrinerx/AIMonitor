using AIMonitor.Application.Display;
using AIMonitor.Application.Settings;
using AIMonitor.Presentation.Wpf.Tray;

namespace AIMonitor.Presentation.Wpf.Display;

/// <summary>
/// Receives the same readings as the tray and hands them to the <see cref="DisplayFeed"/> (R-022). Separate from the
/// tray sink on purpose: the tray host also implements <see cref="ITrayNotifier"/>, which a combined sink would hide.
/// </summary>
internal sealed class DisplayReadingsSink : ITrayReadingsSink
{
    private readonly DisplayFeed _feed;
    private readonly Func<DateTimeOffset, TimeSpan> _utcOffset;
    private string _view;
    private string _style;
    private List<TrayReading>? _readings;

    public DisplayReadingsSink(
        DisplayFeed feed,
        Func<DateTimeOffset, TimeSpan>? utcOffset = null,
        string? view = null,
        string? style = null)
    {
        _feed = feed ?? throw new ArgumentNullException(nameof(feed));
        _utcOffset = utcOffset ?? (static now => TimeZoneInfo.Local.GetUtcOffset(now));
        _view = AppSettings.NormalizeEspDisplayView(view);
        _style = AppSettings.NormalizeEspDisplayStyle(style);
    }

    public void UpdateReadings(IEnumerable<TrayReading> readings)
    {
        ArgumentNullException.ThrowIfNull(readings);
        _readings = readings.ToList();
        Publish();
    }

    /// <summary>
    /// Takes the board's view and style (R-029). Returns false and does nothing when the normalised pair equals the
    /// stored one; otherwise stores it and, if readings were ever received, publishes them again so the board gets a
    /// frame with the new choice without waiting for a refresh. Call on the UI thread, like <see cref="UpdateReadings"/>.
    /// </summary>
    public bool ApplyChoice(string? view, string? style)
    {
        var newView = AppSettings.NormalizeEspDisplayView(view);
        var newStyle = AppSettings.NormalizeEspDisplayStyle(style);
        if (newView == _view && newStyle == _style)
        {
            return false;
        }

        _view = newView;
        _style = newStyle;
        if (_readings is not null)
        {
            Publish();
        }

        return true;
    }

    private void Publish()
    {
        var snapshot = _readings!;
        var view = _view;
        var style = _style;
        _feed.Publish(now => DisplayFrame.Build(snapshot, now, _utcOffset(now), view, style));
    }
}
