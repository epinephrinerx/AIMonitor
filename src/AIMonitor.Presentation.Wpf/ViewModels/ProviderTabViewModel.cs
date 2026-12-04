using System.Globalization;
using System.Windows.Media;
using AIMonitor.Domain;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace AIMonitor.Presentation.Wpf.ViewModels;

public sealed class MeterDisplayItem : ViewModelBase
{
    public string Title { get; init; } = "";

    /// <summary>R-027: stands in for a service with nothing to show on a quota page; not a reading.</summary>
    internal bool IsPlaceholder { get; init; }

    /// <summary>The dashboard card's label: <see cref="Title"/> without the "Section · " prefix its
    /// section heading already shows. Widget and tray keep the full <see cref="Title"/>.</summary>
    public string GaugeTitle
    {
        get => string.IsNullOrEmpty(_gaugeTitle) ? Title : _gaugeTitle;
        init => _gaugeTitle = value;
    }

    private readonly string _gaugeTitle = "";

    public string Section { get; init; } = "";

    public string Subtitle { get; init; } = "";
    public double Value { get; init; }
    public string ValueText { get; init; } = "0%";
    public Severity Severity { get; init; } = Severity.Normal;
    public Brush GaugeBrush { get; init; } = Brushes.Teal;

    /// <summary>Glyph plus word ("✓ Normal", "⚠ High") so colour never carries severity alone.</summary>
    public string SeverityText { get; init; } = "";

    /// <summary>"Resets in 2h 5m · 17:50", "No reset scheduled", or the server's lock reason.</summary>
    public string ResetText { get; init; } = "";

    /// <summary>The five-hour (session) window, which the widget caption and tray speak for.</summary>
    public bool IsFiveHour { get; init; }

    /// <summary>Widget wording: "resets in 2h 5m  ·  17:50", "no reset scheduled", "resetting now".</summary>
    public string ResetCompact { get; init; } = "";

    /// <summary>False when the service exposes no denominator ("--"); the tray then shows <see cref="Detail"/>.</summary>
    public bool HasPercent { get; init; }

    public string Detail { get; init; } = "";

    public DateTimeOffset? ResetsAt { get; init; }

    public string? LockedReason { get; init; }
}

/// <summary>One row of gauge cards under an optional heading. <see cref="Columns"/> is shared by
/// every section of a tab so cards line up across rows. <see cref="HasMultipleRows"/> indicates
/// whether the section wraps to more than one row (R-016 I11).</summary>
public sealed record MeterSection(string Heading, IReadOnlyList<MeterDisplayItem> Meters, int Columns)
{
    /// <summary>True when the section wraps to more than one row (I11).</summary>
    public bool HasMultipleRows => Meters.Count > Columns;

    /// <summary>The service this section belongs to on a quota page (R-027), for its logo; empty otherwise.</summary>
    public string ProviderId { get; init; } = "";
}

/// <summary>A plain numeric readout shown in the stats row under the gauges.</summary>
public sealed record StatTile(string Label, string Value, string Detail);

public sealed class ProviderTabViewModel : ViewModelBase
{
    private string _status = "Checking...";
    private string _statusDetail = "";
    private Severity _severity = Severity.Normal;
    private IReadOnlyList<MeterDisplayItem> _meters = [];
    private IReadOnlyList<MeterSection> _meterSections = [];
    private IReadOnlyList<UsageHistoryBucket> _chartBuckets = [];
    private IReadOnlyList<DailyCost> _chartCosts = [];
    private IReadOnlyList<string> _chartSeries = [];
    private IReadOnlyList<UsageHistoryBreakdown> _modelRows = [];
    private IReadOnlyList<UsageHistoryBreakdown> _projectRows = [];
    private string _chartMetric = "Total tokens";
    private string _chartTitle = "Usage per day";
    private string _modelTitle = "By model";
    private string _projectTitle = "By project";
    private string _historyNote = "";
    private string _valueNote = "";
    private bool _hasHistory;
    private string _statsSummary = "";
    private string _accountInfo = "";
    private string _errorMessage = "";
    private string? _emptyMessage;
    private int _meterColumns;
    private int _meterColumnsCap = int.MaxValue;
    private IReadOnlyList<StatTile> _statTiles = [];
    private SupplementaryDetailsViewModel? _supplementary;
    private bool _showSupplementary;
    private string _tabTitle;
    private string _accountLabel = "";
    private bool _showSetupCard;
    private bool _isConfigured;
    private bool _hasSnapshot;
    private DateTimeOffset? _lastUpdated;
    private AgentUsageSummary? _agentUsage;
    private bool _baseShowSupplementary;

    private bool _updatingFromSnapshot;

    /// <summary>R-027: a page of the by-quota view (Session, Weekly, Other) rather than one service.</summary>
    public bool IsQuotaPage { get; init; }

    /// <summary>Raised when the meters, the set-up state or the error change (once per snapshot); feeds the quota pages.</summary>
    internal event Action? QuotaInputsChanged;

    internal void SetQuotaSections(IReadOnlyList<MeterSection> sections)
    {
        MeterColumns = sections.Count > 0 ? sections[0].Columns : 0;
        MeterSections = sections;
    }

    private void RaiseQuotaInputsChanged()
    {
        if (!_updatingFromSnapshot)
        {
            QuotaInputsChanged?.Invoke();
        }
    }

    public ProviderTabViewModel(string providerId, string displayName)
    {
        ProviderId = providerId;
        DisplayName = displayName;
        _tabTitle = displayName;

        // I13: Overview tab derives its behavior from ProviderId.
        var isOverview = string.Equals(providerId, OverviewSnapshotBuilder.ProviderId, StringComparison.OrdinalIgnoreCase);
        if (isOverview)
        {
            _emptyMessage = "Checking ccusage..."; // I3 state 1 initial
            _meterColumnsCap = 3; // I5
        }
    }

    /// <summary>Tab caption: the name plus the lead meter's percentage, e.g. "Claude 12%".</summary>
    public string TabTitle
    {
        get => _tabTitle;
        private set => SetProperty(ref _tabTitle, value);
    }

    /// <summary>Header line under the app title: the account, or why there is none.</summary>
    public string AccountLabel
    {
        get => _accountLabel;
        private set => SetProperty(ref _accountLabel, value);
    }

    public IReadOnlyList<StatTile> StatTiles
    {
        get => _statTiles;
        private set => SetProperty(ref _statTiles, value);
    }

    public SupplementaryDetailsViewModel? Supplementary
    {
        get => _supplementary;
        private set
        {
            if (SetProperty(ref _supplementary, value))
            {
                OnPropertyChanged(nameof(SupplementaryRows));
                OnPropertyChanged(nameof(ActivityPills));
                OnPropertyChanged(nameof(ResetBadge));
                OnPropertyChanged(nameof(ResetSummary));
                OnPropertyChanged(nameof(ResetDetails));
                OnPropertyChanged(nameof(ResetTitle));
                OnPropertyChanged(nameof(HasResetInfo));
                OnPropertyChanged(nameof(HasSupplementaryRows));
                OnPropertyChanged(nameof(HasSupplementaryActivity));
                OnPropertyChanged(nameof(ActivityTitle));
            }
        }
    }

    public bool ShowSupplementary
    {
        get => _showSupplementary;
        private set => SetProperty(ref _showSupplementary, value);
    }

    public IReadOnlyList<SupplementaryRowViewModel> SupplementaryRows => _supplementary?.Rows ?? [];
    public IReadOnlyList<SupplementaryPillViewModel> ActivityPills => _supplementary?.ActivityPills ?? [];
    public string ResetBadge => _supplementary?.ResetBadge ?? "";
    public string ResetSummary => _supplementary?.ResetSummary ?? "";
    public string ResetDetails => _supplementary?.ResetDetails ?? "";
    public string ResetTitle => _supplementary?.ResetTitle ?? "Rate Limit Resets";
    public bool HasResetInfo => _supplementary?.HasResetInfo ?? false;
    public bool HasSupplementaryRows => _supplementary?.HasRows ?? false;
    public bool HasSupplementaryActivity => _supplementary?.HasActivity ?? false;
    public string ActivityTitle => _supplementary?.ActivityTitle ?? "Activity";

    /// <summary>True when the service is not set up and has nothing to show yet.</summary>
    public bool ShowSetupCard
    {
        get => _showSetupCard;
        private set
        {
            if (SetProperty(ref _showSetupCard, value))
            {
                RaiseQuotaInputsChanged();
            }
        }
    }

    /// <summary>True once the service is set up (connected, limited or expired).</summary>
    public bool IsConfigured
    {
        get => _isConfigured;
        private set => SetProperty(ref _isConfigured, value);
    }

    /// <summary>True once any snapshot has been received; before that every service counts as showable.</summary>
    public bool HasSnapshot
    {
        get => _hasSnapshot;
        private set => SetProperty(ref _hasSnapshot, value);
    }

    /// <summary>When the last reading was taken, for the widget's "updated … ago" line.</summary>
    public DateTimeOffset? LastUpdated
    {
        get => _lastUpdated;
        set => SetProperty(ref _lastUpdated, value);
    }

    public bool HasError => !string.IsNullOrEmpty(_errorMessage);

    public string SetupTitle => $"{DisplayName} is not set up yet";

    public string SetupHint => ProviderMeta.TryGet(ProviderId)?.SetupHint ?? "";

    public string ProviderId { get; }
    public string DisplayName { get; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string StatusDetail
    {
        get => _statusDetail;
        set => SetProperty(ref _statusDetail, value);
    }

    public Severity Severity
    {
        get => _severity;
        set => SetProperty(ref _severity, value);
    }

    public IReadOnlyList<MeterDisplayItem> Meters
    {
        get => _meters;
        set
        {
            if (SetProperty(ref _meters, value))
            {
                MeterSections = BuildSections(value);
                RaiseQuotaInputsChanged();
            }
        }
    }

    private IReadOnlyList<MeterSection> BuildSections(IReadOnlyList<MeterDisplayItem> meters)
    {
        var groups = meters.GroupBy(m => m.Section, StringComparer.Ordinal).ToList();
        var rawColumns = groups.Count == 0 ? 0 : groups.Max(g => g.Count());
        var columns = Math.Min(rawColumns, _meterColumnsCap);
        MeterColumns = columns;
        return groups.Select(g => new MeterSection(g.Key, g.ToList(), columns)).ToList();
    }

    /// <summary><see cref="Meters"/> grouped by <see cref="Meter.Section"/> in first-seen order;
    /// a provider without sections yields one unheaded row, as before.</summary>
    public IReadOnlyList<MeterSection> MeterSections
    {
        get => _meterSections;
        private set => SetProperty(ref _meterSections, value);
    }

    /// <summary>Day buckets for the stacked chart (oldest first).</summary>
    public IReadOnlyList<UsageHistoryBucket> ChartBuckets
    {
        get => _chartBuckets;
        private set => SetProperty(ref _chartBuckets, value);
    }

    public IReadOnlyList<string> ChartSeries
    {
        get => _chartSeries;
        private set => SetProperty(ref _chartSeries, value);
    }

    /// <summary>Optional priced costs aligned with <see cref="ChartBuckets"/> by day (same order).</summary>
    public IReadOnlyList<DailyCost> ChartCosts
    {
        get => _chartCosts;
        private set => SetProperty(ref _chartCosts, value);
    }

    public string ChartMetric
    {
        get => _chartMetric;
        private set => SetProperty(ref _chartMetric, value);
    }

    /// <summary>"Usage per day · last 14 days".</summary>
    public string ChartTitle
    {
        get => _chartTitle;
        private set => SetProperty(ref _chartTitle, value);
    }

    public IReadOnlyList<UsageHistoryBreakdown> ModelRows
    {
        get => _modelRows;
        private set
        {
            if (SetProperty(ref _modelRows, value))
            {
                OnPropertyChanged(nameof(HasModelRows));
            }
        }
    }

    public IReadOnlyList<UsageHistoryBreakdown> ProjectRows
    {
        get => _projectRows;
        private set
        {
            if (SetProperty(ref _projectRows, value))
            {
                OnPropertyChanged(nameof(HasProjectRows));
            }
        }
    }

    public string ModelTitle
    {
        get => _modelTitle;
        private set => SetProperty(ref _modelTitle, value);
    }

    public string ProjectTitle
    {
        get => _projectTitle;
        private set => SetProperty(ref _projectTitle, value);
    }

    /// <summary>True when there is a history to chart; hides the three chart cards otherwise.</summary>
    public bool HasHistory
    {
        get => _hasHistory;
        private set => SetProperty(ref _hasHistory, value);
    }

    public bool HasModelRows => _modelRows.Count > 0;

    public bool HasProjectRows => _projectRows.Count > 0;

    /// <summary>A history-only problem, shown above the charts rather than in the top error banner.</summary>
    public string HistoryNote
    {
        get => _historyNote;
        private set
        {
            if (SetProperty(ref _historyNote, value))
            {
                OnPropertyChanged(nameof(HasHistoryNote));
            }
        }
    }

    public bool HasHistoryNote => !string.IsNullOrEmpty(_historyNote);

    /// <summary>Provider footnote under the charts (e.g. Gemini reports request counts, not tokens).</summary>
    public string ValueNote
    {
        get => _valueNote;
        private set
        {
            if (SetProperty(ref _valueNote, value))
            {
                OnPropertyChanged(nameof(HasValueNote));
            }
        }
    }

    public bool HasValueNote => !string.IsNullOrEmpty(_valueNote);

    public string StatsSummary
    {
        get => _statsSummary;
        set => SetProperty(ref _statsSummary, value);
    }

    public string AccountInfo
    {
        get => _accountInfo;
        set => SetProperty(ref _accountInfo, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
                RaiseQuotaInputsChanged();
            }
        }
    }

    /// <summary>
    /// Text shown in the provider area when there are no meters (R-016 I3). Null for every tab
    /// except the Overview, which uses it for "Checking ccusage...", "No agent usage recorded this
    /// month" and the rollover "Waiting for this month's ccusage data" (I4).
    /// </summary>
    public string? EmptyMessage
    {
        get => _emptyMessage;
        internal set
        {
            if (SetProperty(ref _emptyMessage, value))
            {
                OnPropertyChanged(nameof(HasEmptyMessage));
            }
        }
    }

    public bool HasEmptyMessage => !string.IsNullOrEmpty(_emptyMessage);

    /// <summary>
    /// Hands off the Overview tab's empty-state message from the builder (I12). Non-Overview tabs
    /// ignore the call. MainWindowViewModel calls this after UpdateFromSnapshot with the result of
    /// OverviewSnapshotBuilder.EmptyMessage.
    /// </summary>
    public void UpdateOverviewEmptyMessage(string? message)
    {
        var isOverview = string.Equals(ProviderId, OverviewSnapshotBuilder.ProviderId, StringComparison.OrdinalIgnoreCase);
        if (isOverview)
        {
            EmptyMessage = message;
        }
    }

    /// <summary>
    /// Gauge-column cap used by <see cref="BuildSections"/>. Overview uses 3 (I5); every other tab
    /// keeps the existing uncapped behaviour. Set before the first snapshot is applied.
    /// </summary>
    public void SetMeterColumnsCap(int cap)
    {
        if (cap < 1) throw new ArgumentOutOfRangeException(nameof(cap));
        _meterColumnsCap = cap;
    }

    /// <summary>
    /// Effective column count across <see cref="MeterSections"/>; exposed so tests can assert the
    /// Overview cap without rendering (I5). Equals the shared per-section column count.
    /// </summary>
    public int MeterColumns
    {
        get => _meterColumns;
        private set => SetProperty(ref _meterColumns, value);
    }

    /// <summary>
    /// Sets the ccusage summary shown in the supplementary rows (R-014 P4). The rows are rebuilt
    /// immediately; a later <see cref="UpdateFromSnapshot"/> keeps using this summary.
    /// </summary>
    public void SetAgentUsage(AgentUsageSummary? summary)
    {
        _agentUsage = SupportsAgentUsage ? summary : null;
        ApplyAgentUsage();
    }

    /// <summary>Provider ids whose tab shows ccusage rows (C9/E3); all others ignore a summary.</summary>
    private bool SupportsAgentUsage =>
        AppendsAgentUsage
        || string.Equals(ProviderId, "agy", StringComparison.OrdinalIgnoreCase)
        || string.Equals(ProviderId, "opencode", StringComparison.OrdinalIgnoreCase);

    /// <summary>Claude and OpenAI append the ccusage rows to their existing supplementary rows (C8).</summary>
    private bool AppendsAgentUsage =>
        string.Equals(ProviderId, "claude", StringComparison.OrdinalIgnoreCase)
        || string.Equals(ProviderId, "openai", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Rebuilds the supplementary rows from the base rows plus the stored ccusage summary. AGY and
    /// OpenCode show only the ccusage rows (C8/E3); Claude/OpenAI keep their existing rows and append (C8) when the
    /// section is visible, otherwise they show a ccusage-only section (C20). When no summary line is
    /// present the pre-existing visibility rule is restored (C10), and an unchanged set of ccusage
    /// rows does not rebuild the section (C21).
    /// </summary>
    private void ApplyAgentUsage()
    {
        var agentRows = BuildAgentUsageRows();
        var currentAgentRows = _supplementary?.Rows.Where(r => r.Group == "ccusage").ToList() ?? [];

        if (AppendsAgentUsage)
        {
            if (_baseShowSupplementary)
            {
                // UpdateFromSnapshot assigns a non-null section for Claude/OpenAI before calling this (C24).
                var section = _supplementary!;

                if (!RowsMatch(currentAgentRows, agentRows))
                {
                    var rows = section.Rows.Where(r => r.Group != "ccusage").ToList();
                    rows.AddRange(agentRows);
                    Supplementary = CopyWithRows(section, rows);
                }

                ShowSupplementary = true;
                return;
            }

            if (agentRows.Count == 0)
            {
                // C10: drop the ccusage rows and restore the existing visibility rule.
                if (_supplementary is not null && currentAgentRows.Count > 0)
                {
                    Supplementary = IsAgentUsageOnly(_supplementary)
                        ? null
                        : CopyWithRows(_supplementary, _supplementary.Rows.Where(r => r.Group != "ccusage").ToList());
                }

                ShowSupplementary = false;
                return;
            }

            // C20: the base section is hidden (or there is no snapshot yet), so show only the ccusage rows.
            if (_supplementary is null || !IsAgentUsageOnly(_supplementary) || !RowsMatch(currentAgentRows, agentRows))
            {
                Supplementary = BuildAgentUsageOnly(agentRows);
            }

            ShowSupplementary = true;
            return;
        }

        // AGY and OpenCode: the section exists only while a ccusage line is present (C8/E3).
        if (agentRows.Count > 0)
        {
            if (_supplementary is null || !IsAgentUsageOnly(_supplementary) || !RowsMatch(currentAgentRows, agentRows))
            {
                Supplementary = BuildAgentUsageOnly(agentRows);
            }

            ShowSupplementary = true;
        }
        else
        {
            if (_supplementary is not null)
            {
                Supplementary = null;
            }

            ShowSupplementary = false;
        }
    }

    private SupplementaryDetailsViewModel BuildAgentUsageOnly(IReadOnlyList<SupplementaryRowViewModel> agentRows) => new()
    {
        ProviderId = ProviderId,
        ResetTitle = "",
        Rows = agentRows,
    };

    /// <summary>True for a section that holds nothing but the ccusage rows (C19/C20): no reset part, no activity.</summary>
    private static bool IsAgentUsageOnly(SupplementaryDetailsViewModel details) =>
        !details.HasResetInfo
        && details.ActivityPills.Count == 0
        && string.IsNullOrEmpty(details.ActivityNote)
        && details.Rows.All(r => r.Group == "ccusage");

    private static bool RowsMatch(
        IReadOnlyList<SupplementaryRowViewModel> left,
        IReadOnlyList<SupplementaryRowViewModel> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            var a = left[i];
            var b = right[i];
            if (!string.Equals(a.Label, b.Label, StringComparison.Ordinal)
                || !string.Equals(a.Value, b.Value, StringComparison.Ordinal)
                || !string.Equals(a.Detail, b.Detail, StringComparison.Ordinal)
                || !string.Equals(a.Badge, b.Badge, StringComparison.Ordinal)
                || !string.Equals(a.Group, b.Group, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private List<SupplementaryRowViewModel> BuildAgentUsageRows()
    {
        var rows = new List<SupplementaryRowViewModel>(2);
        if (_agentUsage?.Today is { } today)
        {
            rows.Add(AgentUsageRow("Today (ccusage)", today));
        }

        if (_agentUsage?.ThisMonth is { } month)
        {
            rows.Add(AgentUsageRow("This month (ccusage)", month));
        }

        return rows;
    }

    private static SupplementaryRowViewModel AgentUsageRow(string label, AgentUsageLine line) => new()
    {
        Label = label,
        Value = $"{line.TokensText} · {line.CostText}",
        Group = "ccusage",
    };

    private static SupplementaryDetailsViewModel CopyWithRows(
        SupplementaryDetailsViewModel source,
        IReadOnlyList<SupplementaryRowViewModel> rows) => new()
        {
            ProviderId = source.ProviderId,
            SectionTitle = source.SectionTitle,
            ResetTitle = source.ResetTitle,
            ResetBadge = source.ResetBadge,
            ResetSummary = source.ResetSummary,
            ResetDetails = source.ResetDetails,
            Rows = rows,
            ActivityPills = source.ActivityPills,
            ActivityTitle = source.ActivityTitle,
            ActivityNote = source.ActivityNote,
            IsResetDetailsExpanded = source.IsResetDetailsExpanded,
        };

    public void UpdateFromSnapshot(ProviderSnapshot snapshot, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _updatingFromSnapshot = true;
        try
        {
            UpdateFromSnapshotCore(snapshot, now);
        }
        finally
        {
            _updatingFromSnapshot = false;
            QuotaInputsChanged?.Invoke();
        }
    }

    private void UpdateFromSnapshotCore(ProviderSnapshot snapshot, DateTimeOffset? now)
    {
        var reference = now ?? DateTimeOffset.UtcNow;

        if (snapshot.Detection is not null)
        {
            Status = snapshot.Detection.State switch
            {
                DetectionState.Connected => "Connected",
                DetectionState.Limited => "Limited",
                DetectionState.Expired => "Expired",
                _ => "Not connected"
            };

            StatusDetail = !string.IsNullOrEmpty(snapshot.Detection.Hint)
                ? snapshot.Detection.Hint
                : snapshot.Detection.SourceLabel;
        }
        else
        {
            Status = snapshot.Ok ? "Connected" : (snapshot.Error is not null ? "Error" : "Not connected");
            StatusDetail = snapshot.Error ?? "";
        }

        AccountInfo = !string.IsNullOrEmpty(snapshot.Account) ? $"Account: {snapshot.Account}" : "";
        // R-019 E13e: IsConfigured is also true when the snapshot has AdminOnly set (Admin API
        // succeeded and OAuth is missing, expired or rejected 401/403).
        var configuredNow = snapshot.AdminOnly
            || (snapshot.Detection is null
                ? snapshot.Ok
                : snapshot.Detection.State is DetectionState.Connected or DetectionState.Limited or DetectionState.Expired);
        // 1.3.3: the banner is for a failing, configured service; a history gap is reported where the charts would be.
        ErrorMessage = snapshot.Error ?? "";
        HistoryNote = string.IsNullOrEmpty(snapshot.HistoryError) ? "" : $"⚠ {snapshot.HistoryError}";
        ValueNote = snapshot.ValueNote;

        // Meters
        var meterList = new List<MeterDisplayItem>();
        foreach (var m in snapshot.Meters)
        {
            var effSev = m.EffectiveSeverity;
            var brush = AIMonitor.Presentation.Wpf.Theme.ThemeManager.SeverityBrush(effSev);

            var valText = m.Percent.HasValue ? $"{m.Percent.Value:F0}%" : "--";
            var (glyph, word) = SeverityLabels.Describe(effSev);

            meterList.Add(new MeterDisplayItem
            {
                Title = m.Title,
                GaugeTitle = m.Section.Length > 0 && m.Title.StartsWith(m.Section + " · ", StringComparison.Ordinal)
                    ? m.Title[(m.Section.Length + 3)..]
                    : m.Title,
                Section = m.Section,
                Subtitle = m.Subtitle,
                Value = m.Percent ?? 0.0,
                ValueText = valText,
                Severity = effSev,
                GaugeBrush = brush,
                SeverityText = $"{glyph} {word}",
                ResetText = FormatResetText(m, reference),
                ResetCompact = FormatResetCompact(m, reference),
                HasPercent = m.Percent.HasValue,
                Detail = m.Detail,
                ResetsAt = m.ResetsAt,
                LockedReason = m.LockedReason,
                IsFiveHour = m.Percent.HasValue && (m.Kind == "session"
                    || string.Equals(m.Subtitle.Trim(), "5-hour window", StringComparison.OrdinalIgnoreCase)),
            });
        }
        Meters = meterList;

        // History charts: stacked daily usage plus the by-model / by-project breakdowns.
        var history = snapshot.History;
        if (history is not null && history.Buckets.Count > 0)
        {
            var suffix = $" · last {history.Days} days";
            var chartBuckets = history.Buckets.OrderBy(b => b.Day).TakeLast(history.Days).ToList();
            ChartBuckets = chartBuckets;
            ChartCosts = AlignCosts(history.DailyCosts, chartBuckets);
            ChartSeries = history.Series;
            ChartMetric = history.Metric;
            ChartTitle = "Usage per day" + suffix;
            ModelRows = history.ByModel;
            ModelTitle = "By model" + suffix;
            ProjectRows = history.ByProject;
            ProjectTitle = history.ProjectLabel + suffix;
            HasHistory = true;
        }
        else
        {
            ChartBuckets = [];
            ChartCosts = [];
            ChartSeries = [];
            ModelRows = [];
            ProjectRows = [];
            HasHistory = false;
        }

        TabTitle = meterList.FirstOrDefault(m => m.ValueText != "--") is { } lead
            ? $"{DisplayName} {lead.ValueText}"
            : DisplayName;

        LastUpdated = snapshot.FetchedAt;
        IsConfigured = configuredNow;
        HasSnapshot = true;
        // Every other provider keeps R-004's setup card. Only the OpenCode tab and the Overview
        // tab never show it, so an error-only snapshot shows the error banner instead (E10, R-016
        // I3), and a configured snapshot with no meters does not draw an empty gauge card.
        // R-019 E13e: configuredNow is true when snapshot.AdminOnly is true, so the setup card is
        // already hidden for admin-only Claude without a dedicated clause here.
        var isOpenCode = string.Equals(ProviderId, "opencode", StringComparison.OrdinalIgnoreCase);
        var isOverview = string.Equals(ProviderId, OverviewSnapshotBuilder.ProviderId, StringComparison.OrdinalIgnoreCase);
        var isClaude = string.Equals(ProviderId, "claude", StringComparison.OrdinalIgnoreCase);
        ShowSetupCard = !configuredNow && meterList.Count == 0 && !isOpenCode && !isOverview;
        AccountLabel = !string.IsNullOrEmpty(snapshot.Account)
            ? snapshot.Account
            : ShowSetupCard ? $"{DisplayName} is not configured yet" : "";

        // I14: Overview caption is always plain "Overview", never "Overview NN%".
        if (isOverview)
        {
            TabTitle = DisplayName;
        }

        var isOpenAi = string.Equals(ProviderId, "openai", StringComparison.OrdinalIgnoreCase);

        if (isClaude || isOpenAi)
        {
            var wasExpanded = Supplementary?.IsResetDetailsExpanded ?? false;
            Supplementary = BuildSupplementary(snapshot, isClaude, isOpenAi);
            Supplementary.IsResetDetailsExpanded = wasExpanded;
        }
        else
        {
            Supplementary = null;
        }

        // C26: set after the section is assigned, so a BuildSupplementary exception cannot leave the
        // base flag true while the section is still null.
        _baseShowSupplementary = (isClaude || isOpenAi)
            && (configuredNow || snapshot.Stats.Any(IsSupplementaryStat));

        ApplyAgentUsage();

        StatTiles = snapshot.Stats.Where(s => !_baseShowSupplementary || !IsSupplementaryStat(s)).Select(t => new StatTile(t.Label, t.Value, t.Detail)).ToList();

        // Stats summary
        if (snapshot.Stats.Count > 0)
        {
            StatsSummary = string.Join("  |  ", snapshot.Stats.Select(s => $"{s.Label}: {s.Value}"));
        }
        else
        {
            StatsSummary = "";
        }
    }

    private static IReadOnlyList<DailyCost> AlignCosts(
        IReadOnlyList<DailyCost> costs,
        IReadOnlyList<UsageHistoryBucket> buckets)
    {
        if (costs.Count == 0)
        {
            return [];
        }

        var byDay = new Dictionary<DateOnly, DailyCost>();
        foreach (var cost in costs)
        {
            byDay[cost.Day] = cost;
        }

        var aligned = new List<DailyCost>(buckets.Count);
        foreach (var bucket in buckets)
        {
            if (byDay.TryGetValue(bucket.Day, out var cost))
            {
                aligned.Add(cost);
            }
        }

        return aligned;
    }

    private static bool IsSupplementaryStat(Stat s)
    {
        var label = s.Label;
        if (label.Equals("Plan", StringComparison.OrdinalIgnoreCase) || label.EndsWith("· Plan", StringComparison.OrdinalIgnoreCase))
            return true;
        if (label.Equals("Credits", StringComparison.OrdinalIgnoreCase) || label.EndsWith("· Credits", StringComparison.OrdinalIgnoreCase))
            return true;
        if (label.Equals("Limit reason", StringComparison.OrdinalIgnoreCase) || label.EndsWith("· Limit reason", StringComparison.OrdinalIgnoreCase))
            return true;
        if (label.StartsWith("Rate limit reset", StringComparison.OrdinalIgnoreCase))
            return true;
        if (label.Equals("Current streak", StringComparison.OrdinalIgnoreCase)
            || label.Equals("Longest streak", StringComparison.OrdinalIgnoreCase)
            || label.Equals("Longest turn", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private SupplementaryDetailsViewModel BuildSupplementary(ProviderSnapshot snapshot, bool isClaude, bool isOpenAi)
    {
        string resetTitle;
        string resetBadge;
        string resetSummary;
        string resetDetails;

        if (isClaude)
        {
            resetTitle = "Limit Resets (Claude)";
            resetBadge = "Not verified";
            resetSummary = "AIMonitor cannot verify reset offers here. Check Settings > Usage on Claude web/Desktop.";
            resetDetails = "Official Claude Limit Reset Procedure\n\n"
                + "Claude limit resets are managed directly within the official Anthropic interface:\n"
                + "1. Open Claude on Web (claude.ai) or Claude Desktop (not mobile app, IDE extension, or terminal).\n"
                + "2. Navigate to Settings > Usage.\n"
                + "3. Under Resets, check if an offer is present.\n"
                + "4. Click Reset for free > Confirm.\n\n"
                + "Rules: Redemption is irreversible. Normal weekly schedule remains unchanged. Extra usage credits are distinct. Shared account benefits Claude Code and mobile.\n\n"
                + "Reference: support.claude.com/en/articles/17007452";
        }
        else
        {
            resetTitle = "Rate Limit Resets (Codex)";
            var resetStat = snapshot.Stats.FirstOrDefault(s => s.Label.StartsWith("Rate limit reset", StringComparison.OrdinalIgnoreCase));
            if (resetStat is not null)
            {
                if (long.TryParse(resetStat.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) && count >= 0)
                {
                    if (count > 0)
                    {
                        resetBadge = $"Available: {count}";
                        var expiry = !string.IsNullOrEmpty(resetStat.Detail) ? resetStat.Detail : "Next expiry unknown";
                        resetSummary = $"{count} reset rights available · {expiry}. These are separate from paid credits.";
                    }
                    else
                    {
                        resetBadge = "0 Credits";
                        resetSummary = "0 Rate Limit Reset Credits · Confirmed no reset credits available on this account (count = 0).";
                    }

                    resetDetails = "Codex Reset Details\n\n"
                        + "Earned reset rights are reported via Codex App Server account/rateLimits/read. When availableCount > 0, users may restore a capped quota window.\n\n"
                        + "Read-Only Notice: AIMonitor is a read-only monitor. Reset redemption is managed via official client. No redemption action is executed here.\n\n"
                        + "Reference: learn.chatgpt.com/docs/app-server";
                }
                else
                {
                    resetBadge = "Not verified";
                    resetSummary = "Reset Credits Status: Not verified · Server returned malformed or unconfirmed status.";
                    resetDetails = "Codex Reset Details\n\n"
                        + "Server returned malformed or unconfirmed status. Entitlement cannot be verified by AIMonitor.\n\n"
                        + "Read-Only Notice: AIMonitor is a read-only monitor. No redemption action is executed here.\n\n"
                        + "Reference: learn.chatgpt.com/docs/app-server";
                }
            }
            else
            {
                resetBadge = "Not verified";
                resetSummary = "Reset Credits Status: Not verified · No confirmed reset data (not zero). Entitlement cannot be verified by AIMonitor.";
                resetDetails = "Codex Reset Details\n\n"
                    + "No confirmed reset data (not zero). Entitlement cannot be verified by AIMonitor.\n\n"
                    + "Read-Only Notice: AIMonitor is a read-only monitor. No redemption action is executed here.\n\n"
                    + "Reference: learn.chatgpt.com/docs/app-server";
            }
        }

        var isApiMode = isOpenAi && snapshot.Detection?.SourceId is "manual" or "env";
        if (isApiMode)
        {
            resetTitle = "Codex reset rights";
            resetBadge = "Not available in API mode";
            resetSummary = "Organization API usage does not report ChatGPT/Codex reset rights.";
            resetDetails = "Use your Codex ChatGPT login to view earned reset rights. AIMonitor performs no redemption.";
        }

        var rows = new List<SupplementaryRowViewModel>();

        foreach (var s in snapshot.Stats)
        {
            if (s.Label.Equals("Plan", StringComparison.OrdinalIgnoreCase) || s.Label.EndsWith("· Plan", StringComparison.OrdinalIgnoreCase))
            {
                rows.Add(new SupplementaryRowViewModel
                {
                    Label = s.Label,
                    Value = s.Value,
                    Detail = s.Detail,
                    Badge = "Plan",
                    Group = "Plan"
                });
            }
            else if (s.Label.Equals("Credits", StringComparison.OrdinalIgnoreCase) || s.Label.EndsWith("· Credits", StringComparison.OrdinalIgnoreCase))
            {
                rows.Add(new SupplementaryRowViewModel
                {
                    Label = s.Label,
                    Value = s.Value,
                    Detail = s.Detail,
                    Badge = "Credits",
                    Group = "Credits"
                });
            }
            else if (s.Label.Equals("Limit reason", StringComparison.OrdinalIgnoreCase) || s.Label.EndsWith("· Limit reason", StringComparison.OrdinalIgnoreCase))
            {
                rows.Add(new SupplementaryRowViewModel
                {
                    Label = s.Label,
                    Value = s.Value,
                    Detail = s.Detail,
                    Badge = "Limit",
                    Group = "Limit reason"
                });
            }
        }

        if (!rows.Any(r => r.Group == "Plan"))
        {
            if (isClaude)
            {
                rows.Insert(0, new SupplementaryRowViewModel
                {
                    Label = "Plan",
                    Value = "Not reported",
                    Detail = "Check your plan in Claude",
                    Badge = "Plan",
                    Group = "Plan"
                });
            }
            else if (isOpenAi)
            {
                rows.Insert(0, new SupplementaryRowViewModel
                {
                    Label = "Plan",
                    Value = "Not reported",
                    Detail = "Plan not reported via API",
                    Badge = "Plan",
                    Group = "Plan"
                });
            }
        }

        if (!rows.Any(r => r.Group == "Credits"))
        {
            if (isClaude)
            {
                rows.Add(new SupplementaryRowViewModel
                {
                    Label = "Workspace Credits",
                    Value = "Not verified",
                    Detail = "Check Claude for extra usage balance",
                    Badge = "Credits",
                    Group = "Credits"
                });
            }
            else if (isOpenAi)
            {
                rows.Add(new SupplementaryRowViewModel
                {
                    Label = "Workspace Credits",
                    Value = "Not reported",
                    Detail = "Workspace credit balance unavailable",
                    Badge = "Credits",
                    Group = "Credits"
                });
            }
        }

        // Activity
        var activityPills = new List<SupplementaryPillViewModel>();
        string activityTitle;
        string activityNote;

        var currentStreak = snapshot.Stats.FirstOrDefault(s => s.Label.Equals("Current streak", StringComparison.OrdinalIgnoreCase));
        var longestStreak = snapshot.Stats.FirstOrDefault(s => s.Label.Equals("Longest streak", StringComparison.OrdinalIgnoreCase));
        var longestTurn = snapshot.Stats.FirstOrDefault(s => s.Label.Equals("Longest turn", StringComparison.OrdinalIgnoreCase));

        if (currentStreak is not null || longestStreak is not null || longestTurn is not null)
        {
            activityTitle = "Codex Activity";
            activityNote = "From account/usage/read summary · Metrics hide when null.";
            if (currentStreak is not null) activityPills.Add(new SupplementaryPillViewModel { Label = "Current streak", Value = currentStreak.Value });
            if (longestStreak is not null) activityPills.Add(new SupplementaryPillViewModel { Label = "Longest streak", Value = longestStreak.Value });
            if (longestTurn is not null) activityPills.Add(new SupplementaryPillViewModel { Label = "Longest turn", Value = longestTurn.Value });
        }
        else if (isClaude)
        {
            activityTitle = "Claude Telemetry Notes";
            activityNote = "Resets apply to 5-hour session or weekly quota as indicated by offer. Check Settings > Usage in Claude.";
            activityPills.Add(new SupplementaryPillViewModel { Label = "Scope", Value = "Session / Weekly" });
            activityPills.Add(new SupplementaryPillViewModel { Label = "Cross-client", Value = "Web / Desktop / Code" });
        }
        else
        {
            activityTitle = "Codex Activity";
            activityNote = "Activity telemetry not reported";
        }

        if (isApiMode)
        {
            activityTitle = "Account activity";
            activityNote = "Codex activity is not available in organization API mode.";
        }

        return new SupplementaryDetailsViewModel
        {
            ProviderId = ProviderId,
            ResetTitle = resetTitle,
            ResetBadge = resetBadge,
            ResetSummary = resetSummary,
            ResetDetails = resetDetails,
            Rows = rows,
            ActivityPills = activityPills,
            ActivityTitle = activityTitle,
            ActivityNote = activityNote
        };
    }

    private static string FormatResetCompact(Meter meter, DateTimeOffset now)
    {
        if (!string.IsNullOrEmpty(meter.LockedReason))
        {
            return meter.LockedReason;
        }

        var display = ResetDisplayFormatter.Format(meter.ResetsAt, now, TimeZoneInfo.Local);
        if (display is null)
        {
            return "no reset scheduled";
        }

        return display.Countdown == "now" ? "resetting now" : $"resets in {display.Countdown}  ·  {display.LocalTime}";
    }

    private static string FormatResetText(Meter meter, DateTimeOffset now)
    {
        var display = ResetDisplayFormatter.Format(meter.ResetsAt, now, TimeZoneInfo.Local);
        if (display is null)
        {
            return string.IsNullOrEmpty(meter.LockedReason) ? "No reset scheduled" : meter.LockedReason;
        }

        return display.Countdown == "now"
            ? "Resetting now"
            : $"Resets in {display.Countdown} · {display.LocalTime}";
    }
}
