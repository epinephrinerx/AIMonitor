using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;

namespace AIMonitor.Presentation.Wpf.Controls;

/// <summary>
/// Service logos for the widget (R-025), the same marks the ESP32 display uses. They are trademarks of their owners
/// and only identify the service. Codex is a black mark, so it is kept as a mask and drawn in the theme's text colour;
/// a service without a logo gets a circle with its first letter, as on the display.
/// </summary>
internal static class ServiceLogo
{
    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.Ordinal);

    internal static string? FileFor(string providerId) => providerId switch
    {
        "claude" => "claude.png",
        "openai" => "codex.png",
        "agy" => "agy.png",
        _ => null,
    };

    internal static bool IsMask(string providerId) => providerId == "openai";

    /// <summary>The short name the display puts beside the logo: "Codex" and "Antigravity" rather than the tab names.</summary>
    internal static string ShortName(string providerId, string displayName) => providerId switch
    {
        "openai" => "Codex",
        "agy" => "Antigravity",
        _ => displayName,
    };

    internal static ImageSource? Image(string providerId)
    {
        var file = FileFor(providerId);
        if (file is null)
        {
            return null;
        }

        lock (Cache)
        {
            if (Cache.TryGetValue(file, out var cached))
            {
                return cached;
            }

            ImageSource? image = null;
            try
            {
                // Touching the scheme registers pack:// when no WPF Application is running (tests, ScreenEvidence).
                _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri($"pack://application:,,,/AIUsageMonitor;component/Assets/Logos/{file}", UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                image = bitmap;
            }
            catch (Exception ex) when (ex is IOException or UriFormatException or NotSupportedException or InvalidOperationException)
            {
                // A missing resource falls back to the letter badge rather than failing the widget.
                image = null;
            }

            Cache[file] = image;
            return image;
        }
    }

    /// <summary>Draws the logo of <paramref name="providerId"/> into <paramref name="box"/>.</summary>
    internal static void Draw(DrawingContext dc, string providerId, string name, Rect box, Brush ink, double pixelsPerDip)
    {
        ArgumentNullException.ThrowIfNull(dc);
        if (box.Width <= 0 || box.Height <= 0)
        {
            return;
        }

        var image = Image(providerId);
        if (image is not null && IsMask(providerId))
        {
            dc.PushOpacityMask(new ImageBrush(image) { Stretch = Stretch.Uniform, Viewbox = new Rect(0, 0, 1, 1) });
            dc.DrawRectangle(ink, null, box);
            dc.Pop();
            return;
        }

        if (image is not null)
        {
            dc.DrawImage(image, box);
            return;
        }

        var accent = System.Windows.Application.Current?.Resources["AccentBrush"] as Brush ?? Brushes.SteelBlue;
        var centre = new Point(box.X + (box.Width / 2.0), box.Y + (box.Height / 2.0));
        dc.DrawEllipse(accent, null, centre, box.Width / 2.0, box.Height / 2.0);
        var letter = string.IsNullOrEmpty(name) ? "?" : name[..1].ToUpperInvariant();
        var text = new FormattedText(
            letter,
            CultureInfo.CurrentCulture,
            System.Windows.FlowDirection.LeftToRight,
            new Typeface(System.Windows.SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            Math.Max(6.0, box.Height * 0.62),
            Brushes.White,
            pixelsPerDip);
        dc.DrawText(text, new Point(centre.X - (text.Width / 2.0), centre.Y - (text.Height / 2.0)));
    }
}

/// <summary>The logo as an element, for the widget header when it pages by service (R-025).</summary>
public sealed class ServiceLogoView : FrameworkElement
{
    public static readonly DependencyProperty ProviderIdProperty =
        DependencyProperty.Register(nameof(ProviderId), typeof(string), typeof(ServiceLogoView),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ServiceNameProperty =
        DependencyProperty.Register(nameof(ServiceName), typeof(string), typeof(ServiceLogoView),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public string ProviderId
    {
        get => (string)GetValue(ProviderIdProperty);
        set => SetValue(ProviderIdProperty, value);
    }

    public string ServiceName
    {
        get => (string)GetValue(ServiceNameProperty);
        set => SetValue(ServiceNameProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var side = Math.Min(ActualWidth, ActualHeight);
        if (side <= 0 || string.IsNullOrEmpty(ProviderId))
        {
            return;
        }

        var ink = System.Windows.Application.Current?.Resources["TextPrimaryBrush"] as Brush ?? Brushes.Black;
        var box = new Rect((ActualWidth - side) / 2.0, (ActualHeight - side) / 2.0, side, side);
        ServiceLogo.Draw(drawingContext, ProviderId, ServiceName, box, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }
}
