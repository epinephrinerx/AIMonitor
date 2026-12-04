using System.Windows.Input;
using System.Windows.Threading;
using AIMonitor.Application.Settings;
using AIMonitor.Domain;
using AIMonitor.Presentation.Wpf;
using Brush = System.Windows.Media.Brush;

namespace AIMonitor.Presentation.Wpf.ViewModels;

/// <summary>
/// ViewModel for the compact floating widget window (PAR-019, PAR-020), following 1.3.3 <c>CompactView</c>
/// and the widget half of <c>main_window.py</c>:
/// - the widget cycles every four seconds through the services that returned data, never an unconfigured one
/// - chevrons appear only when there is somewhere to go, and step immediately without a network fetch
/// - choosing a service pins it; "All services" restores rotation; a click restarts the interval
/// - each gauge carries its state word, countdown and time-left bar (R-025); the footer says how old the reading is
/// R-025 adds a second way to page, chosen in Settings: one kind of quota per page (Session, Weekly, Other) with a
/// gauge per service, as the ESP32 desk display does. Rotation, the chevrons, pinning and the Show menu then step
/// through those pages instead of the services.
/// </summary>
public sealed class WidgetViewModel : ViewModelBase
{
    private readonly IReadOnlyList<ProviderTabViewModel> _providers;
    private readonly DispatcherTimer _rotationTimer;
    private int _rotateIndex;
    private string? _pinnedId;
    private bool _pagesByQuota;
    private int _pageIndex;
    private QuotaPage? _pinnedPage;
    private IReadOnlyList<QuotaPage> _pages = [QuotaPage.Session];
    private readonly Dictionary<string, IReadOnlyList<MeterDisplayItem>> _lastGood = new(StringComparer.Ordinal);
    private string _headerTitle = "";
    private string _headerProviderId = "";
    private bool _rotationEnabled = true;
    private bool _isActive;
    private double _opacity = 0.92;
    private bool _alwaysOnTop = true;

    private double _lastWidth = WidgetLayout.DefaultWidth;
    private double _lastHeight = WidgetLayout.DefaultHeight;
    private double _lastHeaderHeight;
    private double _lastLineHeight;

    private IReadOnlyList<MeterDisplayItem> _visibleMeters = [];
    private double _arcSize;
    private double _cell;
    private int _captionLines = 2;
    private double _lineHeight;
    private double _headerHeight;
    private double _headerRowHeight;
    private double _footerRowHeight;
    private bool _showSubtitle = true;
    private bool _inlineValue = true;
    private bool _isTooSmall;
    private bool _isBarStyle;
    private double _rowHeight;
    private bool _showDetail;
    private string _statusText = "";
    private string _emptyMessage = "";
    private IReadOnlyList<WidgetGauge> _gauges = [];
    private DateTimeOffset _now = DateTimeOffset.UtcNow;
    private bool _showStatusWord;
    private bool _showCountdown;
    private bool _showBar;
    private bool _showFooter;
    private bool _canPage;

    public WidgetViewModel(IReadOnlyList<ProviderTabViewModel> providers)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));

        NextProviderCommand = new RelayCommand(NextProvider);
        PreviousProviderCommand = new RelayCommand(PreviousProvider);
        TogglePinCommand = new RelayCommand(() => IsPinned = !IsPinned);

        foreach (var provider in _providers)
        {
            provider.PropertyChanged += (s, e) =>
            {
                switch (e.PropertyName)
                {
                    case nameof(ProviderTabViewModel.IsConfigured):
                    case nameof(ProviderTabViewModel.HasSnapshot):
                        // The set of showable services changed; the chevrons and the timer depend on it.
                        OnPropertyChanged(nameof(CurrentProvider));
                        SyncRotation();
                        RecalculateLayout();
                        break;
                    case nameof(ProviderTabViewModel.Meters):
                    case nameof(ProviderTabViewModel.Status):
                    case nameof(ProviderTabViewModel.LastUpdated):
                    case nameof(ProviderTabViewModel.ErrorMessage):
                        // A quota page draws every service, so any of them changing redraws it.
                        if (_pagesByQuota || ReferenceEquals(s, CurrentProvider))
                        {
                            RecalculateLayout();
                        }

                        break;
                }
            };
        }

        _rotationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _rotationTimer.Tick += (s, e) => AdvanceRotation();

        RecalculateLayout();
    }

    /// <summary>Where the widget looks when rotation is off and nothing is pinned: the dashboard's tab.</summary>
    public Func<string?>? ActiveProviderSource { get; set; }

    public event Action? RequestExpand;

    public event Action? RequestRefresh;

    public event Action? RequestQuit;

    public ProviderTabViewModel? CurrentProvider
    {
        get
        {
            if (_providers.Count == 0)
            {
                return null;
            }

            if (_pinnedId is not null && _providers.FirstOrDefault(p => p.ProviderId == _pinnedId) is { } pinned)
            {
                return pinned;
            }

            var showable = Showable();
            if (!_rotationEnabled)
            {
                var active = ActiveProviderSource?.Invoke();
                return _providers.FirstOrDefault(p => p.ProviderId == active) ?? _providers[0];
            }

            return showable[_rotateIndex % showable.Count];
        }
    }

    /// <summary>"Services worth cycling through: the ones that returned data" (1.3.3 <c>_rotatable_ids</c>).</summary>
    private IReadOnlyList<ProviderTabViewModel> Showable()
    {
        if (!_providers.Any(p => p.HasSnapshot))
        {
            return _providers;
        }

        var configured = _providers.Where(p => p.IsConfigured).ToList();
        return configured.Count > 0 ? configured : _providers;
    }

    /// <summary>True when the chevrons would take you somewhere.</summary>
    public bool CanPage
    {
        get => _canPage;
        private set => SetProperty(ref _canPage, value);
    }

    public string? PinnedProviderId => _pinnedId;

    public bool IsPinned
    {
        get => _pagesByQuota ? _pinnedPage is not null : _pinnedId is not null;
        set
        {
            if (value == IsPinned)
            {
                return;
            }

            if (_pagesByQuota)
            {
                _pinnedPage = value ? CurrentPage : null;
            }
            else
            {
                _pinnedId = value ? CurrentProvider?.ProviderId : null;
            }

            AfterSelectionChanged();
        }
    }

    /// <summary>R-025: the widget pages by kind of quota rather than by service (Settings › Widget mode).</summary>
    public bool PagesByQuota
    {
        get => _pagesByQuota;
        private set
        {
            if (SetProperty(ref _pagesByQuota, value))
            {
                AfterSelectionChanged();
            }
        }
    }

    /// <summary>The quota pages that have something on them, in the display's order: Session, Weekly, Other.</summary>
    public IReadOnlyList<QuotaPage> Pages => _pages;

    /// <summary>The quota page on screen when <see cref="PagesByQuota"/> is on.</summary>
    public QuotaPage CurrentPage
    {
        get
        {
            if (_pinnedPage is QuotaPage pinned && _pages.Contains(pinned))
            {
                return pinned;
            }

            return _rotationEnabled ? _pages[_pageIndex % _pages.Count] : _pages[0];
        }
    }

    /// <summary>The header text: the service's name, or the page name ("Session") when paging by quota.</summary>
    public string HeaderTitle
    {
        get => _headerTitle;
        private set => SetProperty(ref _headerTitle, value);
    }

    /// <summary>Whose logo the header shows; empty on a quota page, where every gauge has its own.</summary>
    public string HeaderProviderId
    {
        get => _headerProviderId;
        private set => SetProperty(ref _headerProviderId, value);
    }

    /// <summary>Settings flag: cycle through the services (unless one is pinned).</summary>
    public bool RotationEnabled
    {
        get => _rotationEnabled;
        private set
        {
            if (SetProperty(ref _rotationEnabled, value))
            {
                AfterSelectionChanged();
            }
        }
    }

    /// <summary>"All services (rotate)" is the checked item in the Show menu.</summary>
    public bool IsRotatingAll => _rotationEnabled && !IsPinned;

    public IReadOnlyList<ProviderTabViewModel> Providers => _providers;

    public double Opacity
    {
        get => _opacity;
        set => SetProperty(ref _opacity, value);
    }

    public bool AlwaysOnTop
    {
        get => _alwaysOnTop;
        set => SetProperty(ref _alwaysOnTop, value);
    }

    public IReadOnlyList<MeterDisplayItem> VisibleMeters
    {
        get => _visibleMeters;
        private set
        {
            if (SetProperty(ref _visibleMeters, value))
            {
                OnPropertyChanged(nameof(HasMeters));
            }
        }
    }

    public bool HasMeters => _visibleMeters.Count > 0;

    public double ArcSize
    {
        get => _arcSize;
        private set => SetProperty(ref _arcSize, value);
    }

    public double Cell
    {
        get => _cell;
        private set => SetProperty(ref _cell, value);
    }

    public int CaptionLines
    {
        get => _captionLines;
        private set => SetProperty(ref _captionLines, value);
    }

    public double LineHeight
    {
        get => _lineHeight;
        private set => SetProperty(ref _lineHeight, value);
    }

    public double HeaderHeight
    {
        get => _headerHeight;
        private set => SetProperty(ref _headerHeight, value);
    }

    public double HeaderRowHeight
    {
        get => _headerRowHeight;
        private set => SetProperty(ref _headerRowHeight, value);
    }

    public double FooterRowHeight
    {
        get => _footerRowHeight;
        private set => SetProperty(ref _footerRowHeight, value);
    }

    public bool ShowSubtitle
    {
        get => _showSubtitle;
        private set => SetProperty(ref _showSubtitle, value);
    }

    public bool InlineValue
    {
        get => _inlineValue;
        private set => SetProperty(ref _inlineValue, value);
    }

    /// <summary>R-028: the widget shows one bar row per meter instead of gauges.</summary>
    public bool IsBarStyle
    {
        get => _isBarStyle;
        private set
        {
            if (SetProperty(ref _isBarStyle, value))
            {
                RecalculateLayout();
            }
        }
    }

    /// <summary>R-028: height of a bar row.</summary>
    public double RowHeight
    {
        get => _rowHeight;
        private set => SetProperty(ref _rowHeight, value);
    }

    /// <summary>R-028: bar rows carry their detail line (state word and countdown).</summary>
    public bool ShowDetail
    {
        get => _showDetail;
        private set => SetProperty(ref _showDetail, value);
    }

    public bool IsTooSmall
    {
        get => _isTooSmall;
        private set => SetProperty(ref _isTooSmall, value);
    }

    /// <summary>"updated just now" / "updated 5m ago"; empty until the service has been read once.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool ShowFooter
    {
        get => _showFooter;
        private set => SetProperty(ref _showFooter, value);
    }

    /// <summary>"Waiting for data…", the service's error, or "X is not configured yet." when no gauge can be drawn.</summary>
    public string EmptyMessage
    {
        get => _emptyMessage;
        private set => SetProperty(ref _emptyMessage, value);
    }

    /// <summary>
    /// R-025: what the framed gauges draw, one per shown window. Each carries its own state word and reset time,
    /// which replace the single severity and reset lines the widget had under the gauges.
    /// </summary>
    public IReadOnlyList<WidgetGauge> Gauges
    {
        get => _gauges;
        private set => SetProperty(ref _gauges, value);
    }

    /// <summary>The clock the countdowns and time-left bars are drawn against; moved about once a second.</summary>
    public DateTimeOffset Now
    {
        get => _now;
        private set => SetProperty(ref _now, value);
    }

    public bool ShowStatusWord
    {
        get => _showStatusWord;
        private set => SetProperty(ref _showStatusWord, value);
    }

    public bool ShowCountdown
    {
        get => _showCountdown;
        private set => SetProperty(ref _showCountdown, value);
    }

    public bool ShowBar
    {
        get => _showBar;
        private set => SetProperty(ref _showBar, value);
    }

    /// <summary>
    /// Gets the number of times <see cref="ApplySettings"/> has been called.
    /// Used for verification that settings are forwarded on every apply.
    /// </summary>
    public int ApplySettingsCallCount { get; private set; }

    /// <summary>
    /// Applies updated opacity, always-on-top and rotation settings to the widget.
    /// Property-changed notifications are only raised when property values actually change.
    /// </summary>
    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ApplySettingsCallCount++;
        Opacity = settings.WidgetOpacity;
        AlwaysOnTop = settings.WidgetAlwaysOnTop;
        RotationEnabled = settings.WidgetRotationEnabled;
        PagesByQuota = settings.WidgetPages == AppSettings.WidgetPagesByQuota;
        IsBarStyle = settings.MeterStyle == AppSettings.MeterStyleBar;
    }

    /// <summary>The widget window is on screen: run the rotation timer only while it is.</summary>
    public void SetActive(bool active)
    {
        _isActive = active;
        SyncRotation();
        if (active)
        {
            RecalculateLayout();
        }
    }

    /// <summary>
    /// Updates the widget layout dimensions and recalculates visible meters and gauge sizing.
    /// </summary>
    public void UpdateLayout(double width, double height, double headerHeight, double lineHeight)
    {
        _lastWidth = width;
        _lastHeight = height;
        _lastHeaderHeight = headerHeight;
        _lastLineHeight = lineHeight;
        RecalculateLayout();
    }

    /// <summary>Re-reads the age of the reading; called about once a second while the widget is up.</summary>
    public void RefreshStatus(DateTimeOffset? now = null) => RecalculateLayout(now);

    private void RecalculateLayout(DateTimeOffset? now = null)
    {
        var clock = now ?? DateTimeOffset.UtcNow;
        Now = clock;

        List<WidgetGauge> candidates;
        DateTimeOffset? lastUpdated;
        string emptyMessage;
        if (_pagesByQuota)
        {
            // R-025: the readings the ESP32 display gets, so a failed refresh shows the last values as Stale.
            var readings = QuotaReadings();
            var pages = WidgetGauges.PagesOf(readings.SelectMany(r => r.Windows));
            if (!_pages.SequenceEqual(pages))
            {
                _pages = pages;
                OnPropertyChanged(nameof(Pages));
            }

            var page = CurrentPage;
            candidates = WidgetGauges.ForPage(readings, page).ToList();
            lastUpdated = _providers.Where(p => readings.Any(r => r.ProviderId == p.ProviderId))
                .Select(p => p.LastUpdated).Where(t => t.HasValue).DefaultIfEmpty(null).Min();
            HeaderTitle = WidgetGauges.PageTitle(page);
            HeaderProviderId = "";
            emptyMessage = candidates.Count > 0 ? "" : "Waiting for data…";
        }
        else
        {
            var currentProvider = CurrentProvider;
            var providerId = currentProvider?.ProviderId ?? "";
            candidates = (currentProvider?.Meters ?? [])
                .Where(HasValue)
                .Select(m => WidgetGauges.ForWindow(providerId, m, stale: false))
                .ToList();
            lastUpdated = currentProvider?.LastUpdated;
            HeaderTitle = currentProvider?.DisplayName ?? "";
            HeaderProviderId = providerId;
            emptyMessage = candidates.Count > 0 ? "" : FormatEmptyMessage(currentProvider);
        }

        StatusText = FormatStatus(lastUpdated, clock);
        var hasStatus = !string.IsNullOrEmpty(StatusText);

        var barLayout = _isBarStyle
            ? WidgetLayout.ComputeBars(_lastWidth, _lastHeight, candidates.Count, _lastHeaderHeight, _lastLineHeight, hasStatus)
            : default;
        var layout = _isBarStyle
            ? new WidgetLayoutResult(
                barLayout.Count, 0.0, 1, false, barLayout.TooSmall, _lastWidth - (2.0 * WidgetLayout.Margin))
            : WidgetLayout.Compute(
                _lastWidth,
                _lastHeight,
                candidates.Count,
                _lastHeaderHeight,
                _lastLineHeight,
                hasStatus,
                framed: true,
                // A quota page without any second line (no model groups) gives that line to the arc.
                maxCaptionLines: _pagesByQuota && candidates.All(g => g.SubCaption.Length == 0) ? 1 : 2);

        var gauges = candidates.Take(layout.Count).ToList();
        var newVisibleMeters = gauges.Where(g => g.Meter is not null).Select(g => g.Meter!).ToList();
        if (!VisibleMeters.SequenceEqual(newVisibleMeters, ReferenceEqualityComparer.Instance))
        {
            VisibleMeters = newVisibleMeters;
        }

        if (!Gauges.SequenceEqual(gauges))
        {
            Gauges = gauges;
        }

        Cell = layout.Cell;
        CaptionLines = layout.CaptionLines;
        ArcSize = layout.Arc;
        ShowSubtitle = layout.CaptionLines == 2;
        InlineValue = layout.InlineValue;
        IsTooSmall = layout.TooSmall;
        ShowStatusWord = layout.ShowStatusWord;
        ShowCountdown = layout.ShowCountdown;
        ShowBar = layout.ShowBar;
        RowHeight = barLayout.RowHeight;
        ShowDetail = barLayout.ShowDetail;

        LineHeight = _lastLineHeight;
        HeaderHeight = _lastHeaderHeight;
        HeaderRowHeight = _lastHeaderHeight + 5.0;
        FooterRowHeight = hasStatus ? _lastLineHeight + 4.0 : 0.0;

        EmptyMessage = emptyMessage;
        CanPage = PageCount() > 1;
        OnPropertyChanged(nameof(IsRotatingAll));
        if (_isBarStyle)
        {
            PlaceBarFooter(barLayout, gauges.Count, hasStatus);
        }
        else
        {
            PlaceCaptionLines(layout, gauges.Count, hasStatus);
        }

        // Quota pages come and go with the data, and the timer only runs when there is more than one.
        if (_pagesByQuota)
        {
            SyncRotation();
        }
    }

    /// <summary>
    /// What a quota page draws from: the tray's readings (last good values kept, marked stale), less the services
    /// that were never set up. Nothing until the first refresh has answered.
    /// </summary>
    private IReadOnlyList<Tray.TrayReading> QuotaReadings()
    {
        if (!_providers.Any(p => p.HasSnapshot))
        {
            return [];
        }

        var readings = Tray.TrayReadings.Build(_providers, _lastGood);
        return readings
            .Where((reading, i) => reading.Windows.Count > 0
                || _providers[i].IsConfigured
                || !string.IsNullOrEmpty(_providers[i].ErrorMessage))
            .ToList();
    }

    private int PageCount() => _pagesByQuota ? _pages.Count : Showable().Count;

    /// <summary>
    /// Shows the "updated … ago" footer when it fits under the gauges; it is dropped rather than overprinted
    /// (1.3.3 <c>paintEvent</c>). The gauges carry their own state word and countdown (R-025).
    /// </summary>
    private void PlaceCaptionLines(WidgetLayoutResult layout, int shown, bool hasStatus)
    {
        if (shown == 0 || layout.TooSmall)
        {
            ShowFooter = hasStatus && !layout.TooSmall && shown == 0;
            return;
        }

        var line = _lastLineHeight;
        var top = WidgetLayout.Margin + _lastHeaderHeight + 5.0;
        var bottom = top + Controls.GaugeControl.WidgetCellHeight(layout.Arc, layout.CaptionLines, line, layout.ShowCountdown, layout.ShowBar);
        var footerTop = _lastHeight - WidgetLayout.Margin - (hasStatus ? line : 0.0);
        ShowFooter = hasStatus && bottom <= footerTop;
    }

    /// <summary>The footer rule for bar rows: the rows already left room for it, so it shows unless nothing is drawn.</summary>
    private void PlaceBarFooter(WidgetBarLayoutResult layout, int shown, bool hasStatus)
    {
        if (shown == 0 || layout.TooSmall)
        {
            ShowFooter = hasStatus && !layout.TooSmall && shown == 0;
            return;
        }

        var top = WidgetLayout.Margin + _lastHeaderHeight + 5.0;
        var bottom = top + (shown * layout.RowHeight) + ((shown - 1) * WidgetLayout.Gap);
        var footerTop = _lastHeight - WidgetLayout.Margin - (hasStatus ? _lastLineHeight : 0.0);
        ShowFooter = hasStatus && bottom <= footerTop;
    }

    internal static string FormatStatus(DateTimeOffset? lastUpdated, DateTimeOffset now)
    {
        if (lastUpdated is not DateTimeOffset last)
        {
            return "";
        }

        var age = now - last;
        return age.TotalSeconds < 10 ? "updated just now" : $"updated {ResetDisplayFormatter.FormatCountdown(age)} ago";
    }

    private string FormatEmptyMessage(ProviderTabViewModel? provider)
    {
        if (provider is null)
        {
            return "Waiting for data…";
        }

        if (!string.IsNullOrEmpty(provider.ErrorMessage))
        {
            return provider.ErrorMessage;
        }

        return provider.HasSnapshot && !provider.IsConfigured
            ? $"{provider.DisplayName} is not configured yet."
            : "Waiting for data…";
    }

    /// <summary>
    /// Determines whether a meter has a value according to the existing convention in ProviderTabViewModel.cs:
    /// meter is present, ValueText is not empty/whitespace, and ValueText is not the unvalued placeholder "--".
    /// </summary>
    private static bool HasValue(MeterDisplayItem? meter) =>
        meter is not null && !string.IsNullOrWhiteSpace(meter.ValueText) && meter.ValueText != "--";

    public ICommand NextProviderCommand { get; }
    public ICommand PreviousProviderCommand { get; }
    public ICommand TogglePinCommand { get; }

    public void NextProvider() => Page(1);

    public void PreviousProvider() => Page(-1);

    /// <summary>
    /// Steps to the next showable service now, without a fetch. With rotation off or a service pinned, the
    /// only way to say "show that one" is to pin it; otherwise the rotation index moves and its interval restarts.
    /// </summary>
    private void Page(int step)
    {
        if (_pagesByQuota)
        {
            StepQuotaPage(step);
            return;
        }

        var showable = Showable();
        if (showable.Count < 2)
        {
            return;
        }

        var here = Math.Max(0, ListIndex(showable, CurrentProvider));
        var target = (here + step + showable.Count) % showable.Count;

        if (_pinnedId is not null || !_rotationEnabled)
        {
            _pinnedId = showable[target].ProviderId;
        }
        else
        {
            _rotateIndex = target;
        }

        AfterSelectionChanged();
        if (_rotationTimer.IsEnabled)
        {
            _rotationTimer.Stop();
            _rotationTimer.Start();
        }
    }

    /// <summary>R-025: the same stepping over quota pages; a pinned page or rotation off moves the pin.</summary>
    private void StepQuotaPage(int step)
    {
        var count = _pages.Count;
        if (count < 2)
        {
            return;
        }

        var here = Math.Max(0, IndexOfPage(CurrentPage));
        var target = (here + step + count) % count;
        if (_pinnedPage is not null || !_rotationEnabled)
        {
            _pinnedPage = _pages[target];
        }
        else
        {
            _pageIndex = target;
        }

        AfterSelectionChanged();
        if (_rotationTimer.IsEnabled)
        {
            _rotationTimer.Stop();
            _rotationTimer.Start();
        }
    }

    private int IndexOfPage(QuotaPage page)
    {
        for (var i = 0; i < _pages.Count; i++)
        {
            if (_pages[i] == page)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>R-025 menu choice when paging by quota: pins that page, as choosing a service pins the service.</summary>
    public void ShowPage(QuotaPage page)
    {
        _pinnedPage = page;
        _rotationEnabled = false;
        AfterSelectionChanged();
        OnPropertyChanged(nameof(RotationEnabled));
    }

    /// <summary>A menu choice: pins the service so rotating away does not undo the click a second later.</summary>
    public void ShowProvider(string providerId)
    {
        _pinnedId = providerId;
        _rotationEnabled = false;
        AfterSelectionChanged();
        OnPropertyChanged(nameof(RotationEnabled));
    }

    /// <summary>"All services (rotate)": unpin and start cycling again.</summary>
    public void ShowAllProviders()
    {
        _pinnedId = null;
        _pinnedPage = null;
        _rotationEnabled = true;
        AfterSelectionChanged();
        OnPropertyChanged(nameof(RotationEnabled));
    }

    public void Expand() => RequestExpand?.Invoke();

    public void Refresh() => RequestRefresh?.Invoke();

    public void Quit() => RequestQuit?.Invoke();

    private void AdvanceRotation()
    {
        if (_pagesByQuota)
        {
            if (_pages.Count < 2)
            {
                return;
            }

            _pageIndex = (Math.Max(0, IndexOfPage(CurrentPage)) + 1) % _pages.Count;
            AfterSelectionChanged();
            return;
        }

        var showable = Showable();
        if (showable.Count < 2)
        {
            return;
        }

        _rotateIndex = (_rotateIndex + 1) % showable.Count;
        AfterSelectionChanged();
    }

    private void AfterSelectionChanged()
    {
        OnPropertyChanged(nameof(CurrentProvider));
        OnPropertyChanged(nameof(IsPinned));
        OnPropertyChanged(nameof(PinnedProviderId));
        OnPropertyChanged(nameof(IsRotatingAll));
        SyncRotation();
        RecalculateLayout();
    }

    /// <summary>Run the timer only while the widget is up, rotating, unpinned and has somewhere to go.</summary>
    private void SyncRotation()
    {
        var rotate = _isActive && _rotationEnabled && !IsPinned && PageCount() > 1;
        if (rotate && !_rotationTimer.IsEnabled)
        {
            _rotationTimer.Start();
        }
        else if (!rotate && _rotationTimer.IsEnabled)
        {
            _rotationTimer.Stop();
        }
    }

    internal bool IsRotationTimerRunning => _rotationTimer.IsEnabled;

    private static int ListIndex(IReadOnlyList<ProviderTabViewModel> list, ProviderTabViewModel? item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }
}
