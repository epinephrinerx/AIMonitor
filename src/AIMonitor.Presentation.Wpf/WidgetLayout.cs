namespace AIMonitor.Presentation.Wpf;

/// <summary>
/// Layout calculation result for the compact floating widget.
/// </summary>
public readonly record struct WidgetLayoutResult(
    int Count,
    double Arc,
    int CaptionLines,
    bool InlineValue,
    bool TooSmall,
    double Cell,
    bool ShowStatusWord = false,
    bool ShowCountdown = false,
    bool ShowBar = false);

/// <summary>
/// R-028 bar layout: how many bar rows fit, how tall each is, and whether a row carries its detail line
/// (state word and countdown).
/// </summary>
public readonly record struct WidgetBarLayoutResult(int Count, double RowHeight, bool ShowDetail, bool TooSmall);

/// <summary>
/// Pure layout calculation logic for the compact floating widget,
/// faithfully ported from Python 1.3.3 compact.py.
/// Contains no WPF dependencies beyond standard primitives (double, int, bool).
/// </summary>
public static class WidgetLayout
{
    public const double Margin = 11.0;
    public const double ArcMax = 76.0;
    public const double ArcMin = 44.0;
    public const double ArcFloor = 28.0;
    public const double Gap = 6.0;
    public const double InlineValueMin = 46.0;
    public const double MinWidth = 150.0;
    public const double MinHeight = 96.0;
    public const double MaxEdge = 300.0;
    public const double DefaultWidth = 230.0;
    public const double DefaultHeight = 175.0;
    public const double ResizeMargin = 7.0;

    /// <summary>R-025: space between a gauge's frame and its contents, on every side.</summary>
    public const double FramePad = 5.0;

    /// <summary>R-025: the time-left bar under the countdown and the gap above it.</summary>
    public const double BarHeight = 4.0;
    public const double BarGap = 3.0;

    /// <summary>R-028: height of the track in a bar row.</summary>
    public const double BarTrack = 6.0;

    /// <summary>R-025: the smallest arc that still has room for the state word under the percentage.</summary>
    public const double StatusWordMin = 52.0;

    /// <summary>
    /// Computes gauge layout based on widget dimensions, available meters, and font metrics.
    /// Following 1.3.3 paintEvent strictly: gauge count is determined solely by width.
    /// <para>
    /// <paramref name="framed"/> lays out the R-025 gauge: a frame around each one, and under the caption a countdown
    /// line and a time-left bar. When height runs short they go first, the bar and then the countdown, before the
    /// subtitle; the state word inside the arc goes when the arc gets too small for it. None of this changes the
    /// gauge count, which still follows the width (the frame padding is part of each cell).
    /// </para>
    /// </summary>
    public static WidgetLayoutResult Compute(
        double width,
        double height,
        int meterCount,
        double headerHeight,
        double lineHeight,
        bool hasStatus,
        bool framed = false,
        int maxCaptionLines = 2)
    {
        if (meterCount <= 0)
        {
            return new WidgetLayoutResult(0, 0.0, 0, false, false, 0.0);
        }

        double y = Margin + headerHeight + 5.0;
        double contentWidth = width - (2.0 * Margin);
        double footer = hasStatus ? lineHeight + 4.0 : 0.0;
        double pad = framed ? 2.0 * FramePad : 0.0;

        // Gauge count is decided by width alone; height must NEVER reduce count.
        int count = meterCount;
        while (count > 1 && ((contentWidth - (Gap * (count - 1))) / count) - pad < ArcMin)
        {
            count--;
        }

        double byWidth = ((contentWidth - (Gap * (count - 1))) / count) - pad;
        double room = height - y - Margin - footer - pad;
        int captionLines = Math.Clamp(maxCaptionLines, 1, 2);
        bool countdown = framed;
        bool bar = framed;
        double labelBlock = LabelBlock(lineHeight, captionLines, countdown, bar);
        double arc = Math.Min(ArcMax, Math.Min(byWidth, room - labelBlock));

        // R-025: the bar, then the countdown, give way before the subtitle does.
        if (arc < ArcMin && bar)
        {
            bar = false;
            labelBlock = LabelBlock(lineHeight, captionLines, countdown, bar);
            arc = Math.Min(ArcMax, Math.Min(byWidth, room - labelBlock));
        }

        if (arc < ArcMin && countdown)
        {
            countdown = false;
            labelBlock = LabelBlock(lineHeight, captionLines, countdown, bar);
            arc = Math.Min(ArcMax, Math.Min(byWidth, room - labelBlock));
        }

        // Subtitle is sacrificed first if vertical room is tight; title is never dropped.
        if (arc < ArcMin && captionLines > 1)
        {
            captionLines = 1;
            labelBlock = LabelBlock(lineHeight, captionLines, countdown, bar);
            arc = Math.Min(ArcMax, Math.Min(byWidth, room - labelBlock));
        }

        bool tooSmall = false;
        if (arc < ArcFloor)
        {
            if (room < ArcFloor + labelBlock)
            {
                tooSmall = true;
            }
            else
            {
                arc = ArcFloor;
            }
        }

        bool inlineValue = arc >= InlineValueMin;
        double cell = (contentWidth - (Gap * (count - 1))) / count;

        return new WidgetLayoutResult(
            count, arc, captionLines, inlineValue, tooSmall, cell,
            ShowStatusWord: framed && !tooSmall && arc >= StatusWordMin,
            ShowCountdown: countdown && !tooSmall,
            ShowBar: bar && !tooSmall);
    }

    /// <summary>
    /// R-028: rows of the bar style, stacked vertically. A full row is a caption line, the track and a detail
    /// line; a compact row drops the detail line. Compact rows are used only when they fit more rows than full
    /// ones; the count is never changed by width.
    /// </summary>
    public static WidgetBarLayoutResult ComputeBars(
        double width,
        double height,
        int meterCount,
        double headerHeight,
        double lineHeight,
        bool hasStatus)
    {
        if (meterCount <= 0)
        {
            return new WidgetBarLayoutResult(0, 0.0, false, false);
        }

        double room = height - (Margin + headerHeight + 5.0) - Margin - (hasStatus ? lineHeight + 4.0 : 0.0);
        double full = (2.0 * FramePad) + lineHeight + 3.0 + BarTrack + 3.0 + lineHeight;
        double compact = (2.0 * FramePad) + lineHeight + 3.0 + BarTrack;

        int Fit(double rowHeight) => Math.Max(0, (int)Math.Floor((room + Gap) / (rowHeight + Gap)));

        int nFull = Fit(full);
        if (nFull >= meterCount)
        {
            return new WidgetBarLayoutResult(meterCount, full, true, false);
        }

        int nCompact = Fit(compact);
        if (nCompact > nFull)
        {
            return new WidgetBarLayoutResult(Math.Min(nCompact, meterCount), compact, false, false);
        }

        return nFull >= 1
            ? new WidgetBarLayoutResult(nFull, full, true, false)
            : new WidgetBarLayoutResult(1, compact, false, true);
    }

    /// <summary>Height under the arc: caption lines, then (R-025) the countdown line and the bar.</summary>
    internal static double LabelBlock(double lineHeight, int captionLines, bool countdown, bool bar) =>
        (lineHeight * captionLines) + 3.0 + (countdown ? lineHeight : 0.0) + (bar ? BarGap + BarHeight : 0.0);

    /// <summary>
    /// Calculates the minimum useful height for the widget based on font metrics.
    /// Margin + headerHeight + 5 + ArcFloor + lineHeight + 3 + lineHeight + 4 + Margin + 1, plus (R-025) the
    /// padding of the gauge frame above and below.
    /// </summary>
    public static double MinimumUsefulHeight(double headerHeight, double lineHeight) =>
        Margin + headerHeight + 5.0 + ArcFloor + lineHeight + 3.0 + lineHeight + 4.0 + Margin + 1.0 + (2.0 * FramePad);

    /// <summary>
    /// Clamps widget dimensions to [MinWidth, MaxEdge] and [effectiveMinH, MaxEdge]
    /// where effectiveMinH = min(MaxEdge, max(MinHeight, minHeight)), preventing min > max.
    /// </summary>
    public static (double W, double H) Clamp(double w, double h, double minHeight)
    {
        double clampedW = Math.Clamp(w, MinWidth, MaxEdge);
        double effectiveMinH = Math.Min(MaxEdge, Math.Max(MinHeight, minHeight));
        double clampedH = Math.Clamp(h, effectiveMinH, MaxEdge);
        return (clampedW, clampedH);
    }
}
