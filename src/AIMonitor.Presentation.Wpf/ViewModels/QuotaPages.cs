using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Theme;

namespace AIMonitor.Presentation.Wpf.ViewModels;

/// <summary>
/// Builds the pages of the main window's "by quota type" view (R-027): one page per kind of quota, with a section per
/// service. Pure; the numbers are the service view's, only regrouped.
/// </summary>
public static class QuotaPages
{
    private const int MaxColumns = 4;
    private const int MaxErrorLength = 60;

    public static IReadOnlyList<MeterSection> Build(
        IEnumerable<(string ProviderId, string DisplayName, IReadOnlyList<MeterDisplayItem> Meters, bool Configured, string Error)> services,
        QuotaPage page)
    {
        ArgumentNullException.ThrowIfNull(services);
        var sections = new List<(string ProviderId, string Heading, IReadOnlyList<MeterDisplayItem> Meters)>();
        foreach (var (providerId, displayName, meters, configured, error) in services)
        {
            if (!configured)
            {
                continue;
            }

            var name = WidgetGauges.ShortName(providerId, displayName);
            var oneLine = OneLine(error);
            if (meters.Count == 0)
            {
                sections.Add((providerId, name, [Placeholder(page, oneLine)]));
                continue;
            }

            var ofPage = meters.Where(m => WidgetGauges.PageOf(m) == page).ToList();
            if (ofPage.Count == 0)
            {
                continue;
            }

            sections.Add((providerId, oneLine.Length > 0 ? name + " — " + oneLine : name, ofPage));
        }

        var columns = sections.Count == 0 ? 1 : Math.Clamp(sections.Max(s => s.Meters.Count), 1, MaxColumns);
        return sections.Select(s => new MeterSection(s.Heading, s.Meters, columns) { ProviderId = s.ProviderId }).ToList();
    }

    /// <summary>True when a configured service has a window of <paramref name="page"/>.</summary>
    public static bool HasAny(
        IEnumerable<(string ProviderId, string DisplayName, IReadOnlyList<MeterDisplayItem> Meters, bool Configured, string Error)> services,
        QuotaPage page)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.Any(s => s.Configured && s.Meters.Any(m => WidgetGauges.PageOf(m) == page));
    }

    /// <summary>The meter that stands for a service with nothing to show on a page (error or still loading).</summary>
    public static MeterDisplayItem Placeholder(QuotaPage page, string error)
    {
        var oneLine = OneLine(error);
        var title = WidgetGauges.PageTitle(page);
        return new MeterDisplayItem
        {
            Title = title,
            GaugeTitle = title,
            Subtitle = oneLine.Length > 0 ? oneLine : "No data",
            Value = 0,
            ValueText = "--",
            HasPercent = false,
            Severity = Severity.Normal,
            SeverityText = "",
            ResetText = "",
            GaugeBrush = ThemeManager.SeverityBrush(Severity.Normal),
        };
    }

    /// <summary>The first non-blank line, trimmed, cut to 60 characters (59 and an ellipsis); empty when there is none.</summary>
    internal static string OneLine(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return "";
        }

        var line = error.Split('\r', '\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
        return line.Length > MaxErrorLength ? line[..(MaxErrorLength - 1)] + "…" : line;
    }
}
