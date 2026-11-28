using System.Globalization;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Display;

namespace AIMonitor.Presentation.Wpf.ViewModels;

/// <summary>The kind of quota window, the way the ESP32 display pages them (R-025).</summary>
public enum QuotaPage
{
    Session,
    Weekly,
    Other,
}

/// <summary>What the small word under the percentage says.</summary>
public enum GaugeStatus
{
    None,
    Severity,
    Locked,
    Stale,
    NoData,
}

/// <summary>
/// One framed gauge of the widget (R-025, after the ESP32 display's <c>drawGauge</c>): the arc and percentage, a word
/// for the state, a caption (window name, or service logo and name), a countdown to the reset and a bar for the time
/// left in the window.
/// </summary>
public sealed record WidgetGauge
{
    public string ProviderId { get; init; } = "";

    /// <summary>First caption line: the window name ("Session") or, on a quota page, the service name.</summary>
    public string Caption { get; init; } = "";

    /// <summary>Second caption line in muted type ("All models", or the model group on a quota page).</summary>
    public string SubCaption { get; init; } = "";

    /// <summary>Draw the service logo in front of <see cref="Caption"/> (quota pages, where the caption is the service).</summary>
    public bool LogoInCaption { get; init; }

    public double Value { get; init; }

    public string ValueText { get; init; } = "--";

    public bool HasPercent { get; init; }

    public Severity Severity { get; init; } = Severity.Normal;

    public GaugeStatus Status { get; init; }

    public string StatusText { get; init; } = "";

    public DateTimeOffset? ResetsAt { get; init; }

    /// <summary>How long the window runs, for the time-left bar; null when it is not known (no bar is drawn).</summary>
    public TimeSpan? WindowLength { get; init; }

    /// <summary>The service's last refresh failed and this is the reading from before it: drawn in grey.</summary>
    public bool IsStale { get; init; }

    /// <summary>The window this gauge draws; null for a service on a quota page that has nothing to show.</summary>
    public MeterDisplayItem? Meter { get; init; }
}

/// <summary>Builds <see cref="WidgetGauge"/>s and holds the ESP32 display's rules for naming and paging windows.</summary>
public static class WidgetGauges
{
    public static readonly TimeSpan SessionLength = TimeSpan.FromHours(5);
    public static readonly TimeSpan WeeklyLength = TimeSpan.FromDays(7);

    /// <summary>"Session" and "Weekly" anywhere in the window name, as the firmware's <c>categoryOf</c>.</summary>
    public static QuotaPage PageOf(MeterDisplayItem meter)
    {
        ArgumentNullException.ThrowIfNull(meter);
        var name = DisplayFrame.WindowName(meter.Title, meter.Subtitle);
        if (name.Contains("session", StringComparison.OrdinalIgnoreCase))
        {
            return QuotaPage.Session;
        }

        return name.Contains("weekly", StringComparison.OrdinalIgnoreCase) ? QuotaPage.Weekly : QuotaPage.Other;
    }

    /// <summary>The window length the bar measures against: 5 hours, 7 days, or unknown for any other window.</summary>
    public static TimeSpan? LengthOf(QuotaPage page) => page switch
    {
        QuotaPage.Session => SessionLength,
        QuotaPage.Weekly => WeeklyLength,
        _ => null,
    };

    /// <summary>
    /// The window name with the page word taken out (firmware <c>subLabel</c>): "Weekly Fable" → "Fable",
    /// "Gemini Session" → "Gemini", "Session" → "".
    /// </summary>
    public static string SubLabel(MeterDisplayItem meter, QuotaPage page)
    {
        ArgumentNullException.ThrowIfNull(meter);
        var name = DisplayFrame.WindowName(meter.Title, meter.Subtitle);
        var word = page switch
        {
            QuotaPage.Session => "session",
            QuotaPage.Weekly => "weekly",
            _ => "",
        };
        if (word.Length > 0)
        {
            var at = name.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            if (at >= 0)
            {
                name = name.Remove(at, word.Length);
            }
        }

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts).Trim(' ', '-');
    }

    /// <summary>A gauge for one window of the service the widget is showing (pages by service).</summary>
    public static WidgetGauge ForWindow(string providerId, MeterDisplayItem meter, bool stale)
    {
        ArgumentNullException.ThrowIfNull(meter);
        var (status, text) = StatusOf(meter, stale);
        return new WidgetGauge
        {
            ProviderId = providerId,
            Caption = meter.Title,
            SubCaption = meter.Subtitle,
            Value = meter.Value,
            ValueText = meter.ValueText,
            HasPercent = meter.HasPercent,
            Severity = meter.Severity,
            Status = status,
            StatusText = text,
            ResetsAt = meter.ResetsAt,
            WindowLength = LengthOf(PageOf(meter)),
            IsStale = stale,
            Meter = meter,
        };
    }

    /// <summary>The header of a quota page.</summary>
    public static string PageTitle(QuotaPage page) => page switch
    {
        QuotaPage.Session => "Session",
        QuotaPage.Weekly => "Weekly",
        _ => "Other",
    };

    /// <summary>The pages that have at least one window, in order (Session, Weekly, Other); Session when none has.</summary>
    public static IReadOnlyList<QuotaPage> PagesOf(IEnumerable<MeterDisplayItem> windows)
    {
        ArgumentNullException.ThrowIfNull(windows);
        var present = windows.Select(PageOf).ToHashSet();
        var pages = Enum.GetValues<QuotaPage>().Where(present.Contains).ToList();
        return pages.Count > 0 ? pages : [QuotaPage.Session];
    }

    /// <summary>The short name the display puts beside the logo: "Codex" and "Antigravity" rather than the tab names.</summary>
    public static string ShortName(string providerId, string displayName) => providerId switch
    {
        "openai" => "Codex",
        "agy" => "Antigravity",
        _ => displayName,
    };

    /// <summary>
    /// The window a service shows on <paramref name="page"/> (firmware <c>collectItems</c>): the one named exactly like
    /// the page ("Weekly", not "Weekly Fable"), otherwise the first of that kind; null when it has none.
    /// </summary>
    public static MeterDisplayItem? Pick(IEnumerable<MeterDisplayItem> windows, QuotaPage page)
    {
        ArgumentNullException.ThrowIfNull(windows);
        MeterDisplayItem? first = null;
        foreach (var window in windows.Where(w => PageOf(w) == page))
        {
            if (SubLabel(window, page).Length == 0)
            {
                return window;
            }

            first ??= window;
        }

        return first;
    }

    /// <summary>
    /// A quota page: one gauge per service, in service order. A service with no windows at all shows "--" and why on
    /// every page; one that has windows but none of this kind is left off the page.
    /// </summary>
    public static IEnumerable<WidgetGauge> ForPage(IEnumerable<Tray.TrayReading> readings, QuotaPage page)
    {
        ArgumentNullException.ThrowIfNull(readings);
        foreach (var reading in readings)
        {
            var name = ShortName(reading.ProviderId, reading.ProviderName);
            if (reading.Windows.Count == 0)
            {
                yield return new WidgetGauge
                {
                    ProviderId = reading.ProviderId,
                    Caption = name,
                    LogoInCaption = true,
                    Status = GaugeStatus.NoData,
                    StatusText = string.IsNullOrWhiteSpace(reading.Detail) ? "No data" : reading.Detail,
                };
                continue;
            }

            if (Pick(reading.Windows, page) is not { } window)
            {
                continue;
            }

            var (status, text) = StatusOf(window, reading.IsStale);
            yield return new WidgetGauge
            {
                ProviderId = reading.ProviderId,
                Caption = name,
                SubCaption = SubLabel(window, page),
                LogoInCaption = true,
                Value = window.Value,
                ValueText = window.HasPercent ? window.ValueText : "--",
                HasPercent = window.HasPercent,
                Severity = window.Severity,
                Status = status,
                StatusText = text,
                ResetsAt = window.ResetsAt,
                WindowLength = LengthOf(page),
                IsStale = reading.IsStale,
                Meter = window,
            };
        }
    }

    /// <summary>The state word: Locked, Stale, or the severity word when there is a percentage; nothing otherwise.</summary>
    internal static (GaugeStatus Status, string Text) StatusOf(MeterDisplayItem meter, bool stale)
    {
        if (!string.IsNullOrEmpty(meter.LockedReason))
        {
            return (GaugeStatus.Locked, "Locked");
        }

        if (stale)
        {
            return (GaugeStatus.Stale, "Stale");
        }

        return meter.HasPercent
            ? (GaugeStatus.Severity, SeverityLabels.Describe(meter.Severity).Label)
            : (GaugeStatus.None, "");
    }
}

/// <summary>The countdown under each gauge, worded as on the ESP32 display (firmware <c>drawCountdown</c>).</summary>
public static class WidgetCountdown
{
    /// <summary>
    /// The countdown to <paramref name="resetsAt"/> in a long and a short form; the gauge draws the long one when it
    /// fits. <paramref name="hoursOnly"/> (session windows) always counts in hours: "2h 05m 09s". Other windows count
    /// days once there is one: "3d 04h 12m". Both are empty when no reset time is known.
    /// </summary>
    public static (string Full, string Compact) Format(DateTimeOffset? resetsAt, DateTimeOffset now, bool hoursOnly)
    {
        if (resetsAt is not DateTimeOffset reset)
        {
            return ("", "");
        }

        if (reset <= now)
        {
            return ("reset now", "now");
        }

        var left = reset - now;
        var total = (long)left.TotalSeconds;
        long d = total / 86400, h = total % 86400 / 3600, m = total % 3600 / 60, s = total % 60;
        var inv = CultureInfo.InvariantCulture;
        if (hoursOnly)
        {
            var hours = total / 3600;
            return (string.Format(inv, "{0}h {1:00}m {2:00}s", hours, m, s), string.Format(inv, "{0}:{1:00}:{2:00}", hours, m, s));
        }

        if (d > 0)
        {
            return (string.Format(inv, "{0}d {1:00}h {2:00}m", d, h, m), string.Format(inv, "{0}d {1:00}:{2:00}", d, h, m));
        }

        if (h > 0)
        {
            return (string.Format(inv, "{0}h {1:00}m {2:00}s", h, m, s), string.Format(inv, "{0}:{1:00}:{2:00}", h, m, s));
        }

        return (string.Format(inv, "{0}m {1:00}s", m, s), string.Format(inv, "{0}:{1:00}", m, s));
    }

    /// <summary>
    /// The share of the window still to run: 1 when it has just started, 0 at the reset. Null when the reset or the
    /// window length is unknown, so no bar is drawn rather than a guessed one.
    /// </summary>
    public static double? TimeLeftFraction(DateTimeOffset? resetsAt, DateTimeOffset now, TimeSpan? length)
    {
        if (resetsAt is not DateTimeOffset reset || length is not TimeSpan span || span <= TimeSpan.Zero)
        {
            return null;
        }

        return Math.Clamp((reset - now) / span, 0.0, 1.0);
    }
}
