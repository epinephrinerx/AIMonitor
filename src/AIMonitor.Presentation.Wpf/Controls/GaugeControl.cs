using System.Globalization;
using System.Windows;
using System.Windows.Media;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf.Theme;
using AIMonitor.Presentation.Wpf.ViewModels;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace AIMonitor.Presentation.Wpf.Controls;

internal readonly record struct CompactGaugeLayout(Rect Ring, Rect Title, Rect Subtitle, double Height);

/// <summary>
/// The dashboard (non-compact) caption/subtitle layout decision (R-018 G3): the maximum text width
/// the caption and subtitle may span and the number of lines the caption may use.
/// </summary>
internal readonly record struct DashboardTextLayout(double MaxTextWidth, int CaptionMaxLines);

/// <summary>
/// A lightweight, custom-drawn vector gauge control implemented via DrawingContext.
/// Satisfies ADR-0001: custom-drawn gauge control with native DPI scaling and theme awareness.
/// </summary>
public sealed class GaugeControl : FrameworkElement
{
    // R-018 D13: the gauge geometry factors shared by OnRender and ComputeDashboardText so the
    // pure helper's caption-top decision matches exactly where OnRender draws the caption.
    private const double CentreYFactor = 0.48;
    private const double RadiusFactor = 0.38;
    private const double CaptionOffsetFactor = 0.45;

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ValueTextProperty =
        DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(GaugeControl),
            new FrameworkPropertyMetadata("0%", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(GaugeControl),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(GaugeControl),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GaugeBrushProperty =
        DependencyProperty.Register(nameof(GaugeBrush), typeof(Brush), typeof(GaugeControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SeverityProperty =
        DependencyProperty.Register(nameof(Severity), typeof(Severity), typeof(GaugeControl),
            new FrameworkPropertyMetadata(Severity.Normal, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowSubtitleProperty =
        DependencyProperty.Register(nameof(ShowSubtitle), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowInlineValueProperty =
        DependencyProperty.Register(nameof(ShowInlineValue), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CaptionLinesProperty =
        DependencyProperty.Register(nameof(CaptionLines), typeof(int), typeof(GaugeControl),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ArcSizeProperty =
        DependencyProperty.Register(nameof(ArcSize), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty CaptionLineHeightProperty =
        DependencyProperty.Register(nameof(CaptionLineHeight), typeof(double), typeof(GaugeControl),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>R-025: the widget's framed gauge. When set (with <see cref="CaptionLines"/>), it supplies everything drawn.</summary>
    public static readonly DependencyProperty GaugeProperty =
        DependencyProperty.Register(nameof(Gauge), typeof(WidgetGauge), typeof(GaugeControl),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>R-025: the clock the countdown and the time-left bar are drawn against; the widget moves it every second.</summary>
    public static readonly DependencyProperty NowProperty =
        DependencyProperty.Register(nameof(Now), typeof(DateTimeOffset), typeof(GaugeControl),
            new FrameworkPropertyMetadata(default(DateTimeOffset), FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowStatusWordProperty =
        DependencyProperty.Register(nameof(ShowStatusWord), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowCountdownProperty =
        DependencyProperty.Register(nameof(ShowCountdown), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowBarProperty =
        DependencyProperty.Register(nameof(ShowBar), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>R-028: with a <see cref="Gauge"/>, draw a bar row (caption, value, track, detail line) instead of the widget cell.</summary>
    public static readonly DependencyProperty BarRowProperty =
        DependencyProperty.Register(nameof(BarRow), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>R-028: the bar row carries its detail line (state word and countdown).</summary>
    public static readonly DependencyProperty ShowDetailProperty =
        DependencyProperty.Register(nameof(ShowDetail), typeof(bool), typeof(GaugeControl),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool BarRow
    {
        get => (bool)GetValue(BarRowProperty);
        set => SetValue(BarRowProperty, value);
    }

    public bool ShowDetail
    {
        get => (bool)GetValue(ShowDetailProperty);
        set => SetValue(ShowDetailProperty, value);
    }

    public WidgetGauge? Gauge
    {
        get => (WidgetGauge?)GetValue(GaugeProperty);
        set => SetValue(GaugeProperty, value);
    }

    public DateTimeOffset Now
    {
        get => (DateTimeOffset)GetValue(NowProperty);
        set => SetValue(NowProperty, value);
    }

    public bool ShowStatusWord
    {
        get => (bool)GetValue(ShowStatusWordProperty);
        set => SetValue(ShowStatusWordProperty, value);
    }

    public bool ShowCountdown
    {
        get => (bool)GetValue(ShowCountdownProperty);
        set => SetValue(ShowCountdownProperty, value);
    }

    public bool ShowBar
    {
        get => (bool)GetValue(ShowBarProperty);
        set => SetValue(ShowBarProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string ValueText
    {
        get => (string)GetValue(ValueTextProperty);
        set => SetValue(ValueTextProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    /// <summary>Explicit fill override. When null the fill follows <see cref="Severity"/> and the active theme.</summary>
    public Brush? GaugeBrush
    {
        get => (Brush?)GetValue(GaugeBrushProperty);
        set => SetValue(GaugeBrushProperty, value);
    }

    public Severity Severity
    {
        get => (Severity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    private Brush FillBrush => GaugeBrush ?? ThemeManager.SeverityBrush(Severity);

    public GaugeControl()
    {
        Loaded += (_, _) => ThemeManager.Instance.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => ThemeManager.Instance.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged() => Dispatcher.InvokeAsync(InvalidateVisual);

    public bool ShowSubtitle
    {
        get => (bool)GetValue(ShowSubtitleProperty);
        set => SetValue(ShowSubtitleProperty, value);
    }

    public bool ShowInlineValue
    {
        get => (bool)GetValue(ShowInlineValueProperty);
        set => SetValue(ShowInlineValueProperty, value);
    }

    public int CaptionLines
    {
        get => (int)GetValue(CaptionLinesProperty);
        set => SetValue(CaptionLinesProperty, value);
    }

    public double ArcSize
    {
        get => (double)GetValue(ArcSizeProperty);
        set => SetValue(ArcSizeProperty, value);
    }

    public double CaptionLineHeight
    {
        get => (double)GetValue(CaptionLineHeightProperty);
        set => SetValue(CaptionLineHeightProperty, value);
    }

    private static double NonNegative(double value) =>
        double.IsFinite(value) && value > 0.0 ? value : 0.0;

    internal static CompactGaugeLayout ComputeCompactLayout(double width, double arc, int captionLines, double lineHeight)
    {
        double safeWidth = NonNegative(width);
        double safeArc = NonNegative(arc);
        int safeLines = captionLines < 0 ? 0 : captionLines;
        double safeLineHeight = NonNegative(lineHeight);

        var ring = new Rect((safeWidth / 2.0) - (safeArc / 2.0), 0.0, safeArc, safeArc);
        var title = new Rect(0.0, safeArc + 2.0, safeWidth, safeLineHeight);
        var subtitle = safeLines >= 2
            ? new Rect(0.0, safeArc + 2.0 + safeLineHeight, safeWidth, safeLineHeight)
            : Rect.Empty;
        var height = safeArc + 2.0 + (safeLines * safeLineHeight);
        return new CompactGaugeLayout(ring, title, subtitle, height);
    }

    /// <summary>
    /// Pure dashboard caption/subtitle layout decision (R-018 G3/D8/D12), unit-testable without
    /// rendering. The text box spans <c>width − 8</c> (never below 1); the caption sits at
    /// <c>center.Y + radius * 0.45</c> and the subtitle keeps a bottom margin of 4. Two caption
    /// lines are allowed unless, with a subtitle drawn, they would overlap its top
    /// (<c>captionTop + lines × captionLineHeight &gt; height − subtitleHeight − 2</c>, the 2 px
    /// gap per D12); then the caption is reduced to one line, never hidden.
    /// </summary>
    internal static DashboardTextLayout ComputeDashboardText(
        double width, double height, double captionLineHeight, double subtitleHeight, bool hasSubtitle)
    {
        double safeWidth = NonNegative(width);
        double safeHeight = NonNegative(height);
        double safeCaptionLineHeight = NonNegative(captionLineHeight);
        double safeSubtitleHeight = NonNegative(subtitleHeight);

        double maxTextWidth = Math.Max(1.0, safeWidth - 8.0);
        double captionTop = (safeHeight * CentreYFactor)
            + (Math.Min(safeWidth, safeHeight) * RadiusFactor * CaptionOffsetFactor);

        int captionLines = 2;
        if (hasSubtitle
            && captionTop + (captionLines * safeCaptionLineHeight) > safeHeight - safeSubtitleHeight - 2.0)
        {
            captionLines = 1;
        }

        return new DashboardTextLayout(maxTextWidth, captionLines);
    }

    /// <summary>
    /// R-026 E18: the width a caption of <paramref name="textHeight"/> has between the two ends of the ring. The ring is
    /// open at the bottom (its ends sit 0.643 radius below the centre), so the room is the chord at the lowest ring row
    /// the caption reaches, less the stroke, and 4 px of air.
    /// </summary>
    internal static double ComputeCaptionFreeWidth(double radius, double strokeThickness, double captionOffset, double textHeight)
    {
        double r = NonNegative(radius);
        double endDrop = r * Math.Sin(40.0 * Math.PI / 180.0);
        double drop = Math.Min(NonNegative(captionOffset) + NonNegative(textHeight), endDrop);
        double half = Math.Sqrt(Math.Max(0.0, (r * r) - (drop * drop))) - (NonNegative(strokeThickness) / 2.0);
        return Math.Max(1.0, (2.0 * half) - 4.0);
    }

    /// <summary>
    /// R-026 E18b: the free width for caption line <paramref name="line"/> (0-based): the chord between the ring ends
    /// at that line's own ink rows when the line reaches the ring, otherwise the whole text width.
    /// </summary>
    internal static double CaptionLineWidth(double radius, double strokeThickness, double captionOffset, double lineHeight, int line, double maxTextWidth)
    {
        double r = NonNegative(radius);
        double endDrop = r * Math.Sin(40.0 * Math.PI / 180.0);
        double top = NonNegative(captionOffset) + (line * NonNegative(lineHeight)) + (0.2 * NonNegative(lineHeight));
        if (top >= endDrop + (NonNegative(strokeThickness) / 2.0))
        {
            return maxTextWidth;
        }

        return Math.Min(maxTextWidth, ComputeCaptionFreeWidth(r, strokeThickness, top, 0.6 * NonNegative(lineHeight)));
    }

    /// <summary>Greedy word wrap; the text that does not fit in <paramref name="widths"/>.Length lines goes to the last one.</summary>
    private static List<string> WrapWords(string text, double[] widths, Func<string, double> measure)
    {
        var lines = new List<string>();
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = "";
        var index = 0;
        for (var w = 0; w < words.Length; w++)
        {
            var candidate = current.Length == 0 ? words[w] : current + " " + words[w];
            if (current.Length == 0 || index >= widths.Length - 1 || measure(candidate) <= widths[index])
            {
                current = candidate;
                continue;
            }

            lines.Add(current);
            index++;
            current = words[w];
        }

        lines.Add(current);
        return lines;
    }

    private void DrawDashboardCaption(
        DrawingContext dc, string captionText, FormattedText natural, Typeface typeface, double fontSize, Brush brush,
        Point center, double radius, double stroke, double captionTop, DashboardTextLayout layout)
    {
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FormattedText Make(string text) => new(
            text, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, typeface, fontSize, brush, pixelsPerDip);
        double Measure(string text) => Make(text).Width;

        var lineHeight = natural.Height;
        var offset = radius * CaptionOffsetFactor;
        var lineCount = Math.Max(1, layout.CaptionMaxLines);
        var free = new double[lineCount];
        for (var i = 0; i < lineCount; i++)
        {
            free[i] = CaptionLineWidth(radius, stroke, offset, lineHeight, i, layout.MaxTextWidth);
        }

        // The layout as it has always been: a single line, or wrapped to the text width. Kept when nothing in it
        // reaches the ring, so such captions render exactly as before.
        var legacy = natural.Width <= layout.MaxTextWidth
            ? [captionText]
            : WrapWords(captionText, Enumerable.Repeat(layout.MaxTextWidth, lineCount).ToArray(), Measure);
        var legacyFits = legacy.Count <= lineCount && legacy.Select((l, i) => Measure(l) <= free[i]).All(ok => ok);
        if (legacyFits)
        {
            if (natural.Width <= layout.MaxTextWidth)
            {
                dc.DrawText(natural, new Point(center.X - natural.Width / 2.0, captionTop));
                return;
            }

            natural.MaxTextWidth = layout.MaxTextWidth;
            natural.MaxLineCount = layout.CaptionMaxLines;
            natural.Trimming = TextTrimming.CharacterEllipsis;
            natural.TextAlignment = TextAlignment.Center;
            dc.DrawText(natural, new Point(4.0, captionTop));
            return;
        }

        var lines = WrapWords(captionText, free, Measure);
        for (var i = 0; i < lines.Count && i < lineCount; i++)
        {
            var line = Make(lines[i]);
            var top = captionTop + (i * lineHeight);
            if (line.Width <= free[i])
            {
                dc.DrawText(line, new Point(center.X - line.Width / 2.0, top));
                continue;
            }

            // The text that still does not fit: this line takes what is left, trimmed with an ellipsis.
            line.MaxTextWidth = free[i];
            line.MaxLineCount = 1;
            line.Trimming = TextTrimming.CharacterEllipsis;
            line.TextAlignment = TextAlignment.Center;
            dc.DrawText(line, new Point(center.X - free[i] / 2.0, top));
        }
    }

    internal static string FormatCaptionText(string title, string valueText, bool showInlineValue)
    {
        if (showInlineValue)
        {
            return title;
        }

        if (string.IsNullOrWhiteSpace(valueText))
        {
            return title;
        }

        return string.IsNullOrWhiteSpace(title) ? valueText : $"{title} {valueText}";
    }

    /// <summary>R-025: the framed widget gauge's height, matching the room <see cref="WidgetLayout.Compute"/> gave it.</summary>
    internal static double WidgetCellHeight(double arc, int captionLines, double lineHeight, bool countdown, bool bar) =>
        (2.0 * WidgetLayout.FramePad) + NonNegative(arc) + 2.0
        + (Math.Max(0, captionLines) * NonNegative(lineHeight))
        + (countdown ? NonNegative(lineHeight) : 0.0)
        + (bar ? WidgetLayout.BarGap + WidgetLayout.BarHeight : 0.0);

    protected override Size MeasureOverride(Size availableSize)
    {
        if (BarRow && Gauge is not null)
        {
            double rowWidth = double.IsFinite(availableSize.Width) ? NonNegative(availableSize.Width) : 0.0;
            double rowHeight = double.IsFinite(availableSize.Height)
                ? NonNegative(availableSize.Height)
                : (2.0 * WidgetLayout.FramePad) + (2.0 * NonNegative(CaptionLineHeight)) + 3.0 + WidgetLayout.BarTrack + 3.0;
            return new Size(rowWidth, rowHeight);
        }

        if (CaptionLines > 0 && Gauge is not null)
        {
            double cellHeight = WidgetCellHeight(ArcSize, CaptionLines, CaptionLineHeight, ShowCountdown, ShowBar);
            double cellWidth = double.IsFinite(availableSize.Width) && availableSize.Width > 0
                ? availableSize.Width
                : NonNegative(ArcSize) + (2.0 * WidgetLayout.FramePad);
            return new Size(cellWidth, cellHeight);
        }

        if (CaptionLines > 0)
        {
            double safeArc = NonNegative(ArcSize);
            double safeLineHeight = NonNegative(CaptionLineHeight);
            int safeLines = CaptionLines < 0 ? 0 : CaptionLines;

            bool isFiniteW = double.IsFinite(availableSize.Width);
            double widthForLayout = isFiniteW ? NonNegative(availableSize.Width) : safeArc;
            var layout = ComputeCompactLayout(widthForLayout, safeArc, safeLines, safeLineHeight);
            double desiredW = (isFiniteW && availableSize.Width > 0) ? availableSize.Width : safeArc;
            return new Size(NonNegative(desiredW), layout.Height);
        }

        double w = !double.IsNaN(Width) ? Width : availableSize.Width;
        double h = !double.IsNaN(Height) ? Height : availableSize.Height;
        var side = Math.Min(w, h);
        if (double.IsInfinity(side) || side <= 0) side = 140;
        return new Size(side, side);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        if (BarRow && Gauge is { } barGauge)
        {
            RenderBarRow(dc, barGauge);
            return;
        }

        if (CaptionLines > 0 && Gauge is { } gauge)
        {
            RenderWidgetCell(dc, gauge);
            return;
        }

        if (CaptionLines > 0)
        {
            RenderCompact(dc);
            return;
        }

        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 20 || height < 20) return;

        var center = new Point(width / 2.0, height * CentreYFactor);
        var radius = Math.Min(width, height) * RadiusFactor;
        var strokeThickness = Math.Max(4, radius * 0.16);

        var trackBrush = (System.Windows.Application.Current?.Resources["TrackBrush"] as Brush) ?? Brushes.LightGray;
        var trackPen = new Pen(trackBrush, strokeThickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        // Gauge arc spans from 140° to 400° (260° sweep)
        const double startAngle = 140.0;
        const double totalSweep = 260.0;

        // Draw track arc
        DrawArc(dc, center, radius, startAngle, totalSweep, trackPen);

        // Draw progress arc
        var pct = Math.Clamp(Value, 0.0, 100.0) / 100.0;
        if (pct > 0.001)
        {
            var fillSweep = totalSweep * pct;
            var fillPen = new Pen(FillBrush, strokeThickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            DrawArc(dc, center, radius, startAngle, fillSweep, fillPen);
        }

        // Draw text: Value, Title, Subtitle
        var textPrimaryBrush = (System.Windows.Application.Current?.Resources["TextPrimaryBrush"] as Brush) ?? Brushes.Black;
        var textSecondaryBrush = (System.Windows.Application.Current?.Resources["TextSecondaryBrush"] as Brush) ?? Brushes.Gray;
        var fontFamily = System.Windows.SystemFonts.MessageFontFamily;
        var typeface = new Typeface(fontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var subTypeface = new Typeface(fontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        // Value text (e.g. 45% in center) - only if ShowInlineValue is true
        if (ShowInlineValue)
        {
            var valFormatted = new FormattedText(
                ValueText,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                typeface,
                Math.Max(12, radius * 0.46),
                textPrimaryBrush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);

            dc.DrawText(valFormatted, new Point(center.X - valFormatted.Width / 2.0, center.Y - valFormatted.Height / 2.0));
        }

        // Title text (e.g. Session or Session 45% when !ShowInlineValue)
        var captionText = FormatCaptionText(Title, ValueText, ShowInlineValue);
        var hasSubtitle = ShowSubtitle && !string.IsNullOrEmpty(Subtitle);
        var captionTop = center.Y + radius * CaptionOffsetFactor;

        // R-018 G1/G2/G3: build the natural single-line metrics first, then let the pure helper
        // decide the maximum text width and how many caption lines fit above the subtitle.
        var titleFormatted = string.IsNullOrEmpty(captionText)
            ? null
            : new FormattedText(
                captionText,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                typeface,
                Math.Max(10, radius * 0.24),
                textPrimaryBrush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var subFormatted = hasSubtitle
            ? new FormattedText(
                Subtitle,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                subTypeface,
                Math.Max(9, radius * 0.18),
                textSecondaryBrush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip)
            : null;
        var layout = ComputeDashboardText(
            width,
            height,
            titleFormatted?.Height ?? 0.0,
            subFormatted?.Height ?? 0.0,
            hasSubtitle);

        if (titleFormatted is not null)
        {
            DrawDashboardCaption(
                dc, captionText, titleFormatted, typeface, Math.Max(10, radius * 0.24), textPrimaryBrush,
                center, radius, strokeThickness, captionTop, layout);
        }

        // Subtitle text (e.g. Resets in 2h) - only if ShowSubtitle is true
        if (subFormatted is not null)
        {
            // R-018 G2: one trimmed line spanning the card width, same bottom position.
            subFormatted.MaxTextWidth = layout.MaxTextWidth;
            subFormatted.MaxLineCount = 1;
            subFormatted.Trimming = TextTrimming.CharacterEllipsis;
            subFormatted.TextAlignment = TextAlignment.Center;
            dc.DrawText(subFormatted, new Point(4.0, height - subFormatted.Height - 4));
        }
    }

    private void RenderCompact(DrawingContext dc)
    {
        double width = NonNegative(ActualWidth);
        double arc = NonNegative(ArcSize);
        if (width <= 0.0 || arc <= 0.0) return;

        int captionLines = CaptionLines < 0 ? 0 : CaptionLines;
        double lineHeight = NonNegative(CaptionLineHeight);

        var layout = ComputeCompactLayout(width, arc, captionLines, lineHeight);

        double thickness = Math.Max(4.0, arc * 0.11);
        double inset = (thickness / 2.0) + 1.0;
        var box = new Rect(
            layout.Ring.X + inset,
            layout.Ring.Y + inset,
            Math.Max(0.0, layout.Ring.Width - (2.0 * inset)),
            Math.Max(0.0, layout.Ring.Height - (2.0 * inset)));
        double radius = box.Width / 2.0;
        var center = new Point(layout.Ring.X + (layout.Ring.Width / 2.0), layout.Ring.Y + (layout.Ring.Height / 2.0));

        const double startAngle = 135.0;
        const double totalSweep = 270.0;

        var trackBrush = (System.Windows.Application.Current?.Resources["TrackBrush"] as Brush) ?? Brushes.LightGray;
        var trackPen = new Pen(trackBrush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        DrawArc(dc, center, radius, startAngle, totalSweep, trackPen);

        var pct = Math.Clamp(Value, 0.0, 100.0) / 100.0;
        if (pct > 0.001)
        {
            var fillSweep = totalSweep * pct;
            var fillPen = new Pen(FillBrush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            DrawArc(dc, center, radius, startAngle, fillSweep, fillPen);
        }

        double ppd = 1.0;
        try
        {
            ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        }
        catch
        {
            // Fall back when visual is not attached to a presentation source
        }

        var textPrimaryBrush = (System.Windows.Application.Current?.Resources["TextPrimaryBrush"] as Brush) ?? Brushes.Black;
        var textSecondaryBrush = (System.Windows.Application.Current?.Resources["TextSecondaryBrush"] as Brush) ?? Brushes.Gray;
        var fontFamily = System.Windows.SystemFonts.MessageFontFamily;

        if (ShowInlineValue && !string.IsNullOrEmpty(ValueText))
        {
            var valueTypeface = new Typeface(fontFamily, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            var valFormatted = new FormattedText(
                ValueText,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                valueTypeface,
                Math.Max(8.0, arc * 0.267),
                textPrimaryBrush,
                ppd);

            dc.DrawText(valFormatted, new Point(center.X - (valFormatted.Width / 2.0), center.Y - (valFormatted.Height / 2.0)));
        }

        var captionTypeface = new Typeface(fontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        double maxTextWidth = Math.Max(1.0, width);

        var captionText = FormatCaptionText(Title, ValueText, ShowInlineValue);
        if (!string.IsNullOrEmpty(captionText))
        {
            var titleFormatted = new FormattedText(
                captionText,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                captionTypeface,
                10.0,
                textPrimaryBrush,
                ppd)
            {
                MaxTextWidth = maxTextWidth,
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
                TextAlignment = TextAlignment.Center
            };

            dc.DrawText(titleFormatted, new Point(0.0, layout.Title.Top));
        }

        if (ShowSubtitle && captionLines >= 2 && !string.IsNullOrEmpty(Subtitle))
        {
            var subFormatted = new FormattedText(
                Subtitle,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                captionTypeface,
                10.0,
                textSecondaryBrush,
                ppd)
            {
                MaxTextWidth = maxTextWidth,
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
                TextAlignment = TextAlignment.Center
            };

            dc.DrawText(subFormatted, new Point(0.0, layout.Subtitle.Top));
        }
    }

    private static Brush Resource(string key, Brush fallback) =>
        System.Windows.Application.Current?.Resources[key] as Brush ?? fallback;

    /// <summary>
    /// R-025: one framed gauge of the widget, after the ESP32 display's <c>drawGauge</c>. Top to bottom: arc with the
    /// percentage and the state word, the caption (logo and service name on quota pages), the muted second line, the
    /// countdown and the time-left bar. Lines the layout left out are not drawn, so nothing overprints.
    /// </summary>
    private void RenderWidgetCell(DrawingContext dc, WidgetGauge gauge)
    {
        double width = NonNegative(ActualWidth);
        double arc = NonNegative(ArcSize);
        if (width <= 0.0 || arc <= 0.0) return;

        double pad = WidgetLayout.FramePad;
        double lineHeight = NonNegative(CaptionLineHeight);
        int captionLines = Math.Max(0, CaptionLines);
        double height = WidgetCellHeight(arc, captionLines, lineHeight, ShowCountdown, ShowBar);

        double ppd = 1.0;
        try
        {
            ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        }
        catch
        {
            // Fall back when visual is not attached to a presentation source
        }

        var ink = Resource("TextPrimaryBrush", Brushes.Black);
        var ink2 = Resource("TextSecondaryBrush", Brushes.Gray);
        var muted = Resource("TextMutedBrush", Brushes.Gray);
        var track = Resource("TrackBrush", Brushes.LightGray);
        var family = System.Windows.SystemFonts.MessageFontFamily;
        var regular = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var semiBold = new Typeface(family, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        // Frame around the service, as on the display.
        var framePen = new Pen(muted, 1.0);
        dc.DrawRoundedRectangle(null, framePen, new Rect(0.5, 0.5, Math.Max(0.0, width - 1.0), Math.Max(0.0, height - 1.0)), 6.0, 6.0);

        // Arc
        double thickness = Math.Max(4.0, arc * 0.11);
        double inset = (thickness / 2.0) + 1.0;
        var center = new Point(width / 2.0, pad + (arc / 2.0));
        double radius = Math.Max(0.0, (arc / 2.0) - inset);
        const double startAngle = 135.0;
        const double totalSweep = 270.0;
        DrawArc(dc, center, radius, startAngle, totalSweep, new Pen(track, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        var pct = gauge.HasPercent ? Math.Clamp(gauge.Value, 0.0, 100.0) / 100.0 : 0.0;
        if (pct > 0.001)
        {
            var fill = gauge.IsStale ? muted : ThemeManager.SeverityBrush(gauge.Severity);
            DrawArc(dc, center, radius, startAngle, totalSweep * pct, new Pen(fill, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        }

        // Percentage, nudged up when the state word sits under it; "--" in muted type when there is none.
        bool statusWord = ShowStatusWord && !string.IsNullOrEmpty(gauge.StatusText);
        if (ShowInlineValue && !string.IsNullOrEmpty(gauge.ValueText))
        {
            var value = new FormattedText(
                gauge.ValueText, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, semiBold,
                Math.Max(8.0, arc * 0.267), gauge.HasPercent ? ink : muted, ppd);
            double valueY = center.Y - (value.Height / 2.0) - (statusWord ? arc * 0.05 : 0.0);
            dc.DrawText(value, new Point(center.X - (value.Width / 2.0), valueY));
        }

        if (statusWord)
        {
            var statusBrush = gauge.Status switch
            {
                GaugeStatus.Locked => ThemeManager.SeverityBrush(Severity.Critical),
                GaugeStatus.Stale or GaugeStatus.NoData => muted,
                _ => ThemeManager.SeverityBrush(gauge.Severity),
            };
            var status = new FormattedText(
                gauge.StatusText, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, regular,
                Math.Max(7.5, arc * 0.125), statusBrush, ppd)
            {
                MaxTextWidth = Math.Max(1.0, radius * 1.5),
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
                TextAlignment = TextAlignment.Center,
            };
            dc.DrawText(status, new Point(center.X - (status.MaxTextWidth / 2.0), center.Y + (radius * 0.42)));
        }

        double inner = Math.Max(1.0, width - (2.0 * pad));
        double y = pad + arc + 2.0;

        // Caption: the window name, or the service logo and name on a quota page.
        if (captionLines >= 1 && !string.IsNullOrEmpty(gauge.Caption))
        {
            var captionBrush = gauge.IsStale ? muted : ink;
            double logo = gauge.LogoInCaption ? Math.Round(lineHeight * 0.95) : 0.0;
            double gap = logo > 0 ? 3.0 : 0.0;
            var caption = new FormattedText(
                gauge.Caption, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, gauge.LogoInCaption ? semiBold : regular,
                10.0, captionBrush, ppd)
            {
                MaxTextWidth = Math.Max(1.0, inner - logo - gap),
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            double total = logo + gap + caption.WidthIncludingTrailingWhitespace;
            double left = (width - Math.Min(total, inner)) / 2.0;
            if (logo > 0)
            {
                ServiceLogo.Draw(dc, gauge.ProviderId, gauge.Caption, new Rect(left, y + ((lineHeight - logo) / 2.0), logo, logo), ink, ppd);
            }

            dc.DrawText(caption, new Point(left + logo + gap, y));
        }

        y += lineHeight;
        if (captionLines >= 2)
        {
            if (!string.IsNullOrEmpty(gauge.SubCaption))
            {
                dc.DrawText(CenteredLine(gauge.SubCaption, muted, inner, ppd, regular), new Point(pad, y));
            }

            y += lineHeight;
        }

        if (ShowCountdown)
        {
            bool hoursOnly = gauge.WindowLength == WidgetGauges.SessionLength;
            var (full, compact) = WidgetCountdown.Format(gauge.ResetsAt, Now, hoursOnly);
            if (full.Length > 0)
            {
                var line = CenteredLine(full, ink2, inner, ppd, regular);
                if (line.WidthIncludingTrailingWhitespace > inner)
                {
                    line = CenteredLine(compact, ink2, inner, ppd, regular);
                }

                dc.DrawText(line, new Point(pad, y));
            }

            y += lineHeight;
        }

        if (ShowBar && WidgetCountdown.TimeLeftFraction(gauge.ResetsAt, Now, gauge.WindowLength) is double timeLeft)
        {
            double barX = pad + 2.0;
            double barW = Math.Max(0.0, width - (2.0 * barX));
            double barY = y + WidgetLayout.BarGap;
            double r = WidgetLayout.BarHeight / 2.0;
            dc.DrawRoundedRectangle(track, null, new Rect(barX, barY, barW, WidgetLayout.BarHeight), r, r);
            double fillW = barW * timeLeft;
            if (fillW >= WidgetLayout.BarHeight)
            {
                var accent = gauge.IsStale ? muted : Resource("AccentBrush", Brushes.SteelBlue);
                dc.DrawRoundedRectangle(accent, null, new Rect(barX, barY, fillW, WidgetLayout.BarHeight), r, r);
            }
        }
    }

    /// <summary>
    /// R-028: one meter as a bar row. Line 1 is the caption (logo, name, muted sub-caption) with the value at the
    /// right, then the track, then (when the layout allows) the state word and the countdown. The value is always
    /// drawn whole; the sub-caption and then the caption give way to it, and the countdown to the state word.
    /// </summary>
    private void RenderBarRow(DrawingContext dc, WidgetGauge gauge)
    {
        double width = NonNegative(ActualWidth);
        double height = NonNegative(ActualHeight);
        double lineHeight = NonNegative(CaptionLineHeight);
        if (width <= 0.0 || height <= 0.0) return;

        double pad = WidgetLayout.FramePad;
        double inner = Math.Max(1.0, width - (2.0 * pad));

        double ppd = 1.0;
        try
        {
            ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        }
        catch
        {
            // Fall back when visual is not attached to a presentation source
        }

        var ink = Resource("TextPrimaryBrush", Brushes.Black);
        var ink2 = Resource("TextSecondaryBrush", Brushes.Gray);
        var muted = Resource("TextMutedBrush", Brushes.Gray);
        var family = System.Windows.SystemFonts.MessageFontFamily;
        var regular = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var semiBold = new Typeface(family, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var bold = new Typeface(family, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        dc.DrawRoundedRectangle(null, new Pen(muted, 1.0), new Rect(0.5, 0.5, Math.Max(0.0, width - 1.0), Math.Max(0.0, height - 1.0)), 6.0, 6.0);

        // Value and bar share one brush: muted when stale, the level colour with a percentage, plain without.
        var valueBrush = gauge.IsStale ? muted : gauge.HasPercent ? ThemeManager.SeverityBrush(gauge.Severity) : ink;
        double y = pad;

        // Line 1: the value is drawn whole at the right; the caption area is what remains less 6 px.
        double valueWidth = 0.0;
        if (!string.IsNullOrEmpty(gauge.ValueText))
        {
            var value = new FormattedText(
                gauge.ValueText, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, bold, 10.0, valueBrush, ppd);
            valueWidth = value.WidthIncludingTrailingWhitespace;
            dc.DrawText(value, new Point(pad + inner - valueWidth, y));
        }

        double area = Math.Max(0.0, inner - valueWidth - (valueWidth > 0 ? 6.0 : 0.0));
        double logo = Math.Round(lineHeight * 0.95);
        bool drawLogo = gauge.LogoInCaption && area >= logo + 24.0;
        double logoGap = drawLogo ? 3.0 : 0.0;
        double x = pad;
        double room = area - (drawLogo ? logo + logoGap : 0.0);
        if (drawLogo)
        {
            ServiceLogo.Draw(dc, gauge.ProviderId, gauge.Caption, new Rect(x, y + ((lineHeight - logo) / 2.0), logo, logo), ink, ppd);
            x += logo + logoGap;
        }

        if (room >= 1.0 && !string.IsNullOrEmpty(gauge.Caption))
        {
            var caption = new FormattedText(
                gauge.Caption, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight,
                gauge.LogoInCaption ? semiBold : regular, 10.0, gauge.IsStale ? muted : ink, ppd);
            double natural = caption.WidthIncludingTrailingWhitespace;
            caption.MaxTextWidth = Math.Max(1.0, Math.Min(natural, room));
            caption.MaxLineCount = 1;
            caption.Trimming = TextTrimming.CharacterEllipsis;
            dc.DrawText(caption, new Point(x, y));

            double left = room - natural;
            if (left >= 8.0 && !string.IsNullOrEmpty(gauge.SubCaption))
            {
                var sub = new FormattedText(
                    " · " + gauge.SubCaption, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, regular, 10.0, muted, ppd)
                {
                    MaxTextWidth = left,
                    MaxLineCount = 1,
                    Trimming = TextTrimming.CharacterEllipsis,
                };
                dc.DrawText(sub, new Point(x + natural, y));
            }
        }

        y += lineHeight + 3.0;

        // Track and fill.
        var track = Resource("TrackBrush", Brushes.LightGray);
        double barHeight = WidgetLayout.BarTrack;
        double r = barHeight / 2.0;
        dc.DrawRoundedRectangle(track, null, new Rect(pad, y, inner, barHeight), r, r);
        double fillWidth = MeterBar.FillWidth(inner, gauge.Value, gauge.HasPercent, barHeight);
        if (fillWidth > 0.0)
        {
            dc.DrawRoundedRectangle(valueBrush, null, new Rect(pad, y, fillWidth, barHeight), r, r);
        }

        y += barHeight + 3.0;
        if (!ShowDetail)
        {
            return;
        }

        // Detail line: the state word first, never trimmed below its full width; then the countdown if it fits.
        double statusWidth = 0.0;
        if (!string.IsNullOrEmpty(gauge.StatusText))
        {
            var statusBrush = gauge.Status switch
            {
                GaugeStatus.Locked => ThemeManager.SeverityBrush(Severity.Critical),
                GaugeStatus.Stale or GaugeStatus.NoData => muted,
                _ => ThemeManager.SeverityBrush(gauge.Severity),
            };
            var status = new FormattedText(
                gauge.StatusText, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, regular, 10.0, statusBrush, ppd)
            {
                MaxTextWidth = inner,
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            statusWidth = status.WidthIncludingTrailingWhitespace;
            dc.DrawText(status, new Point(pad, y));
        }

        bool hoursOnly = gauge.WindowLength == WidgetGauges.SessionLength;
        var (full, compact) = WidgetCountdown.Format(gauge.ResetsAt, Now, hoursOnly);
        double available = inner - statusWidth - (statusWidth > 0 ? 6.0 : 0.0);
        foreach (var text in new[] { full, compact })
        {
            if (text.Length == 0)
            {
                break;
            }

            var countdown = new FormattedText(
                text, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, regular, 10.0, ink2, ppd);
            double countdownWidth = countdown.WidthIncludingTrailingWhitespace;
            if (countdownWidth <= available)
            {
                dc.DrawText(countdown, new Point(pad + inner - countdownWidth, y));
                break;
            }
        }
    }

    private static FormattedText CenteredLine(string text, Brush brush, double width, double ppd, Typeface typeface) =>
        new(text, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, typeface, 10.0, brush, ppd)
        {
            MaxTextWidth = width,
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
            TextAlignment = TextAlignment.Center,
        };

    private static void DrawArc(DrawingContext dc, Point center, double radius, double startAngleDeg, double sweepAngleDeg, Pen pen)
    {
        if (sweepAngleDeg <= 0) return;

        var startRad = startAngleDeg * Math.PI / 180.0;
        var endRad = (startAngleDeg + sweepAngleDeg) * Math.PI / 180.0;

        var pStart = new Point(center.X + radius * Math.Cos(startRad), center.Y + radius * Math.Sin(startRad));
        var pEnd = new Point(center.X + radius * Math.Cos(endRad), center.Y + radius * Math.Sin(endRad));

        var isLargeArc = sweepAngleDeg > 180.0;

        var figure = new PathFigure { StartPoint = pStart, IsClosed = false };
        figure.Segments.Add(new ArcSegment(pEnd, new Size(radius, radius), 0, isLargeArc, SweepDirection.Clockwise, true));

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);

        dc.DrawGeometry(null, pen, geometry);
    }
}
