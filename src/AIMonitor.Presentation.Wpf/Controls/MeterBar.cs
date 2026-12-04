using System.Windows;
using System.Windows.Media;
using AIMonitor.Presentation.Wpf.Theme;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace AIMonitor.Presentation.Wpf.Controls;

/// <summary>R-028: a rounded horizontal bar, a track with a fill from the left, drawn at the control's size.</summary>
public sealed class MeterBar : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(MeterBar),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty HasValueProperty =
        DependencyProperty.Register(nameof(HasValue), typeof(bool), typeof(MeterBar),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(MeterBar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public MeterBar()
    {
        Loaded += (_, _) => ThemeManager.Instance.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => ThemeManager.Instance.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged() => Dispatcher.InvokeAsync(InvalidateVisual);

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public bool HasValue
    {
        get => (bool)GetValue(HasValueProperty);
        set => SetValue(HasValueProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>
    /// Width of the fill: 0 without a value or at 0 or below; the whole track at 100 or above; otherwise the
    /// proportion of the track but at least <paramref name="thickness"/> (a small value still shows a dot).
    /// </summary>
    public static double FillWidth(double trackWidth, double value, bool hasValue, double thickness)
    {
        if (!double.IsFinite(trackWidth) || trackWidth <= 0)
        {
            return 0;
        }

        if (!hasValue || double.IsNaN(value) || value <= 0)
        {
            return 0;
        }

        if (value >= 100)
        {
            return trackWidth;
        }

        var minimum = double.IsFinite(thickness) && thickness > 0 ? thickness : 0;
        return Math.Min(trackWidth, Math.Max(trackWidth * value / 100.0, minimum));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var track = System.Windows.Application.Current?.Resources["TrackBrush"] as Brush ?? Brushes.LightGray;
        var radius = height / 2.0;
        drawingContext.DrawRoundedRectangle(track, null, new Rect(0, 0, width, height), radius, radius);

        var fillWidth = FillWidth(width, Value, HasValue, height);
        if (fillWidth > 0 && Fill is { } fill)
        {
            drawingContext.DrawRoundedRectangle(fill, null, new Rect(0, 0, fillWidth, height), radius, radius);
        }
    }
}
