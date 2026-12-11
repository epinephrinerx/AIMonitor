using System.Globalization;
using System.IO;
using System.Windows.Input;
using AIMonitor.Application.Display;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;

namespace AIMonitor.Presentation.Wpf.ViewModels;

/// <summary>
/// ViewModel for the Settings dialog with live preview, atomic save, and revert on discard/cancel.
/// Conforms to PAR-026, PAR-027, and 1.3.3 parity.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly SettingsSession _session;
    private readonly IStartupRegistrar _startupRegistrar;
    private readonly Action<AppSettings>? _applyPreview;
    private readonly AppSettings _entrySettings;

    private string _theme;
    private bool _startWithWindows;
    private bool _minimizeToTray;
    private bool _showTrayIcon;
    private int _refreshIntervalSeconds;
    private double _widgetOpacity;
    private bool _widgetAlwaysOnTop;
    private bool _widgetPagesByQuota;
    private string _meterStyle;
    private string _gaugeSize;
    private string _mainView;
    private int _chartRangeDays;
    private WindowSizeOption _selectedWindowSize;

    private string _refreshIntervalText;
    private string _refreshIntervalError = "";

    private bool _discarded;
    private bool _saved;
    private bool _isSaving;
    private bool _hasBudgetError;

    private readonly List<AgentBudgetRowViewModel> _budgetRows;

    private bool _espDisplayEnabled;
    private bool _espDisplayUsesBridge;
    private string _espBridgePortText;
    private DisplayPortOption _selectedDisplayPort;

    /// <summary>The session this dialog edits; the ESP32 view/style window (R-029) saves into the same one.</summary>
    public SettingsSession Session => _session;

    public bool IsSaving
    {
        get => _isSaving;
        private set => SetProperty(ref _isSaving, value);
    }

    public SettingsViewModel(
        SettingsSession session,
        IStartupRegistrar startupRegistrar,
        Action<AppSettings>? applyPreview = null,
        IReadOnlyList<string>? knownAgents = null,
        IReadOnlyList<string>? serialPortNames = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _startupRegistrar = startupRegistrar ?? throw new ArgumentNullException(nameof(startupRegistrar));
        _applyPreview = applyPreview;
        _entrySettings = session.Current;

        _theme = _entrySettings.Theme;
        _startWithWindows = _entrySettings.StartWithWindows;
        _minimizeToTray = _entrySettings.MinimizeToTray;
        _showTrayIcon = _entrySettings.ShowTrayIcon;
        _refreshIntervalSeconds = _entrySettings.RefreshIntervalSeconds;
        _refreshIntervalText = _refreshIntervalSeconds.ToString(CultureInfo.InvariantCulture);
        Providers =
        [
            .. ProviderMeta.All.Select(meta => new ProviderToggle(
                meta.Id,
                meta.DisplayName,
                string.IsNullOrEmpty(meta.Tagline) ? "Sign-in is managed on the Connections page." : meta.Tagline,
                !_entrySettings.Providers.TryGetValue(meta.Id, out var pref) || pref.Enabled)),
        ];
        _widgetOpacity = Math.Clamp(_entrySettings.WidgetOpacity, 0.25, 1.0);
        _widgetAlwaysOnTop = _entrySettings.WidgetAlwaysOnTop;
        _widgetPagesByQuota = _entrySettings.WidgetPages == AppSettings.WidgetPagesByQuota;
        _meterStyle = _entrySettings.MeterStyle;
        _gaugeSize = _entrySettings.GaugeSize;
        _mainView = _entrySettings.MainView;
        _chartRangeDays = _entrySettings.ChartRangeDays;
        _selectedWindowSize = WindowSizeOption.FromSize(_entrySettings.DashboardWidth, _entrySettings.DashboardHeight);

        _budgetRows = CreateBudgetRows(knownAgents);
        _hasBudgetError = _budgetRows.Any(static r => r.HasError);

        _espDisplayEnabled = _entrySettings.EspDisplayEnabled;
        _espDisplayUsesBridge = _entrySettings.EspDisplayUsesBridge();
        _espBridgePortText = _entrySettings.EspBridgePort.ToString(CultureInfo.InvariantCulture);
        DisplayPortOptions = DisplayPortOption.Build(serialPortNames, _entrySettings.EspDisplayPort);
        _selectedDisplayPort = DisplayPortOptions.First(o =>
            string.Equals(o.Value, AppSettings.NormalizeDisplayPort(_entrySettings.EspDisplayPort), StringComparison.OrdinalIgnoreCase));

        SaveCommand = new RelayCommand(
            async () => await ExecuteSaveCommandAsync(),
            () => !HasIntervalError && !HasBudgetError && !HasBridgePortError);
        CancelCommand = new RelayCommand(Cancel);
    }

    public string Theme
    {
        get => _theme;
        set
        {
            if (SetProperty(ref _theme, value))
            {
                ApplyPreview();
            }
        }
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => SetProperty(ref _startWithWindows, value);
    }

    public bool MinimizeToTray
    {
        get => _minimizeToTray;
        set => SetProperty(ref _minimizeToTray, value);
    }

    public bool ShowTrayIcon
    {
        get => _showTrayIcon;
        set => SetProperty(ref _showTrayIcon, value);
    }

    public int RefreshIntervalSeconds
    {
        get => _refreshIntervalSeconds;
        set
        {
            if (SetProperty(ref _refreshIntervalSeconds, value))
            {
                SetIntervalText(value.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    /// <summary>What the Check interval box holds; parsed and validated as it is typed.</summary>
    public string RefreshIntervalText
    {
        get => _refreshIntervalText;
        set
        {
            SetIntervalText(value ?? "");
            if (!HasIntervalError && int.TryParse(_refreshIntervalText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
            {
                SetProperty(ref _refreshIntervalSeconds, seconds, nameof(RefreshIntervalSeconds));
            }
        }
    }

    /// <summary>Why the interval cannot be saved, or empty. 0 means "Manual only".</summary>
    public string RefreshIntervalError
    {
        get => _refreshIntervalError;
        private set
        {
            if (SetProperty(ref _refreshIntervalError, value))
            {
                OnPropertyChanged(nameof(HasIntervalError));
                (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasIntervalError => _refreshIntervalError.Length > 0;

    /// <summary>True when any budget row is invalid.</summary>
    public bool HasBudgetError => _hasBudgetError;

    /// <summary>"Monitor this service" per provider; a switched-off service is skipped by the refresh.</summary>
    public IReadOnlyList<ProviderToggle> Providers { get; }

    /// <summary>Editable monthly budget rows, ordered with OpenCode first.</summary>
    public IReadOnlyList<AgentBudgetRowViewModel> BudgetRows => _budgetRows;

    internal static string ValidateInterval(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return "Enter a number of seconds, or 0 for manual refresh only.";
        }

        if (!int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            return "Use whole seconds (digits only), or 0 for manual refresh only.";
        }

        return seconds == 0 || seconds is >= 30 and <= 86_400
            ? ""
            : "Use 0 (manual only) or between 30 and 86,400 seconds.";
    }

    private void SetIntervalText(string text)
    {
        _refreshIntervalText = text;
        OnPropertyChanged(nameof(RefreshIntervalText));
        RefreshIntervalError = ValidateInterval(text);
    }

    private List<AgentBudgetRowViewModel> CreateBudgetRows(IReadOnlyList<string>? knownAgents)
    {
        var agents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddKnownAgent(agents, "opencode");
        foreach (var key in _entrySettings.AgentBudgets.Keys)
        {
            AddKnownAgent(agents, key);
        }

        if (knownAgents is not null)
        {
            foreach (var agent in knownAgents)
            {
                AddKnownAgent(agents, agent);
            }
        }

        return agents
            .Select(a => (Agent: a, DisplayName: AgentUsagePresenter.AgentDisplayName(a)))
            .OrderBy(a => string.Equals(a.Agent, "opencode", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(a => new AgentBudgetRowViewModel(
                a.Agent,
                a.DisplayName,
                _entrySettings.AgentBudgets.TryGetValue(a.Agent, out var value)
                    ? value.ToString("0.00", CultureInfo.InvariantCulture)
                    : null,
                OnBudgetRowChanged))
            .ToList();
    }

    private static void AddKnownAgent(HashSet<string> agents, string? agent)
    {
        var normalised = agent?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(normalised))
        {
            agents.Add(normalised);
        }
    }

    private void OnBudgetRowChanged()
    {
        var hasError = _budgetRows.Any(static r => r.HasError);
        if (SetProperty(ref _hasBudgetError, hasError, nameof(HasBudgetError)))
        {
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        ApplyPreview();
    }

    private IReadOnlyDictionary<string, decimal> BuildBudgetsFromRows()
    {
        var budgets = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in _budgetRows)
        {
            if (row.TryGetValue(out var value))
            {
                budgets[row.Agent] = Math.Round(value, 2, MidpointRounding.AwayFromZero);
            }
        }

        return budgets;
    }

    public double WidgetOpacity
    {
        get => _widgetOpacity;
        set
        {
            var clamped = Math.Clamp(value, 0.25, 1.0);
            if (SetProperty(ref _widgetOpacity, clamped))
            {
                OnPropertyChanged(nameof(OpacityPercent));
                ApplyPreview();
            }
        }
    }

    public int OpacityPercent => (int)Math.Round(_widgetOpacity * 100);

    public bool WidgetAlwaysOnTop
    {
        get => _widgetAlwaysOnTop;
        set
        {
            if (SetProperty(ref _widgetAlwaysOnTop, value))
            {
                ApplyPreview();
            }
        }
    }

    /// <summary>R-025: one kind of quota per widget page, a gauge per service, as on the ESP32 display.</summary>
    public bool WidgetPagesByQuota
    {
        get => _widgetPagesByQuota;
        set
        {
            if (SetProperty(ref _widgetPagesByQuota, value))
            {
                OnPropertyChanged(nameof(WidgetPagesByService));
                ApplyPreview();
            }
        }
    }

    /// <summary>The other radio button of the same choice.</summary>
    public bool WidgetPagesByService
    {
        get => !_widgetPagesByQuota;
        set => WidgetPagesByQuota = !value;
    }

    private string WidgetPages => _widgetPagesByQuota ? AppSettings.WidgetPagesByQuota : AppSettings.WidgetPagesByService;

    /// <summary>R-028: "gauge" or "bar", previewed live.</summary>
    public string MeterStyle
    {
        get => _meterStyle;
        set
        {
            if (SetProperty(ref _meterStyle, value))
            {
                ApplyPreview();
            }
        }
    }

    /// <summary>R-026: "large", "medium" or "small", previewed live.</summary>
    public string GaugeSize
    {
        get => _gaugeSize;
        set
        {
            if (SetProperty(ref _gaugeSize, value))
            {
                ApplyPreview();
            }
        }
    }

    /// <summary>R-027: "service" or "quota", previewed live.</summary>
    public string MainView
    {
        get => _mainView;
        set
        {
            if (SetProperty(ref _mainView, value))
            {
                ApplyPreview();
            }
        }
    }

    public int ChartRangeDays
    {
        get => _chartRangeDays;
        set => SetProperty(ref _chartRangeDays, value);
    }

    /// <summary>Send quota readings to the ESP32 desk display (R-022). Applied on Save.</summary>
    public bool EspDisplayEnabled
    {
        get => _espDisplayEnabled;
        set
        {
            if (!SetProperty(ref _espDisplayEnabled, value)) return;
            OnPropertyChanged(nameof(IsComPortEnabled));
            OnPropertyChanged(nameof(IsBridgePortEnabled));
            OnPropertyChanged(nameof(HasBridgePortError));
            RaiseSaveCanExecuteChanged();
        }
    }

    public bool EspDisplayUsesBridge
    {
        get => _espDisplayUsesBridge;
        set
        {
            if (!SetProperty(ref _espDisplayUsesBridge, value)) return;
            OnPropertyChanged(nameof(EspDisplayUsesCom));
            OnPropertyChanged(nameof(IsComPortEnabled));
            OnPropertyChanged(nameof(IsBridgePortEnabled));
            OnPropertyChanged(nameof(HasBridgePortError));
            RaiseSaveCanExecuteChanged();
        }
    }

    public bool EspDisplayUsesCom
    {
        get => !EspDisplayUsesBridge;
        set => EspDisplayUsesBridge = !value;
    }

    public string EspBridgePortText
    {
        get => _espBridgePortText;
        set
        {
            var text = value ?? "";
            if (!SetProperty(ref _espBridgePortText, text)) return;
            OnPropertyChanged(nameof(EspBridgePortError));
            OnPropertyChanged(nameof(HasBridgePortError));
            RaiseSaveCanExecuteChanged();
        }
    }

    public string EspBridgePortError => BridgeEndpoint.ParsePortText(EspBridgePortText) is null
        ? "Enter a number from 1 to 65535."
        : "";

    public bool HasBridgePortError => EspBridgePortError.Length > 0 && IsBridgePortEnabled;
    public bool IsComPortEnabled => EspDisplayEnabled && !EspDisplayUsesBridge;
    public bool IsBridgePortEnabled => EspDisplayEnabled && EspDisplayUsesBridge;

    private void RaiseSaveCanExecuteChanged() => (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();

    /// <summary>"Find automatically" followed by the serial ports present when the dialog opened.</summary>
    public IReadOnlyList<DisplayPortOption> DisplayPortOptions { get; }

    public DisplayPortOption SelectedDisplayPort
    {
        get => _selectedDisplayPort;
        set => SetProperty(ref _selectedDisplayPort, value ?? DisplayPortOptions[0]);
    }

    public IReadOnlyList<WindowSizeOption> WindowSizeOptions => WindowSizeOption.All;

    public WindowSizeOption SelectedWindowSize
    {
        get => _selectedWindowSize;
        set
        {
            var option = value ?? WindowSizeOption.Standard;
            if (SetProperty(ref _selectedWindowSize, option))
            {
                ApplyPreview();
            }
        }
    }

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }

    public event Action<bool>? RequestClose;
    public event Action<string>? SaveFailed;

    private void ApplyPreview()
    {
        _applyPreview?.Invoke(_session.Current with
        {
            Theme = Theme,
            WidgetOpacity = WidgetOpacity,
            WidgetAlwaysOnTop = WidgetAlwaysOnTop,
            WidgetPages = WidgetPages,
            MeterStyle = MeterStyle,
            GaugeSize = GaugeSize,
            MainView = MainView,
            DashboardWidth = SelectedWindowSize.Width,
            DashboardHeight = SelectedWindowSize.Height,
            AgentBudgets = BuildBudgetsFromRows()
        });
    }

    private async Task ExecuteSaveCommandAsync()
    {
        try
        {
            await SaveAsync().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            var message = ex is UnauthorizedAccessException
                ? "Failed to save settings: Access denied."
                : "Failed to save settings due to an I/O error.";
            SaveFailed?.Invoke(message);
        }
    }

    public async Task SaveAsync()
    {
        string? startupFailure = null;
        IsSaving = true;
        try
        {
            await _session.UpdateAsync(s => s with
            {
                Theme = Theme,
                StartWithWindows = StartWithWindows,
                MinimizeToTray = MinimizeToTray,
                ShowTrayIcon = ShowTrayIcon,
                RefreshIntervalSeconds = RefreshIntervalSeconds,
                Providers = WithProviderToggles(s.Providers),
                WidgetOpacity = WidgetOpacity,
                WidgetAlwaysOnTop = WidgetAlwaysOnTop,
                WidgetPages = WidgetPages,
                MeterStyle = MeterStyle,
                GaugeSize = GaugeSize,
                MainView = MainView,
                ChartRangeDays = ChartRangeDays,
                DashboardWidth = SelectedWindowSize.Width,
                DashboardHeight = SelectedWindowSize.Height,
                AgentBudgets = BuildBudgetsFromRows(),
                EspDisplayEnabled = EspDisplayEnabled,
                EspDisplayPort = SelectedDisplayPort.Value,
                EspDisplayConnection = EspDisplayUsesBridge ? AppSettings.EspDisplayConnectionBridge : AppSettings.EspDisplayConnectionCom,
                EspBridgePort = BridgeEndpoint.ParsePortText(EspBridgePortText) ?? _entrySettings.EspBridgePort
            }).ConfigureAwait(true);

            // Update Windows startup entry only on Save (PAR-024, PAR-027)
            try
            {
                if (StartWithWindows)
                {
                    var exePath = Environment.ProcessPath ?? "";
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        _startupRegistrar.Register(exePath, "--tray");
                    }
                }
                else
                {
                    _startupRegistrar.Unregister();
                }
            }
            catch (InvalidOperationException ex)
            {
                // R-030: Windows can refuse the request (Store start-up task turned off by the user or policy).
                // The other settings stay saved; the checkbox shows what Windows actually has, and the dialog stays open.
                startupFailure = ex.Message;
            }
            catch
            {
                // Non-fatal if startup registration fails (e.g. registry restricted)
            }

            // A failed start-up registration is not a finished save: Cancel still restores the live previews.
            _saved = startupFailure is null;

            if (startupFailure is not null)
            {
                var actual = _startupRegistrar.GetRegistrationState() ?? false;
                StartWithWindows = actual;
                await _session.UpdateAsync(s => s with { StartWithWindows = actual }).ConfigureAwait(true);
            }
        }
        finally
        {
            IsSaving = false;
        }

        if (startupFailure is not null)
        {
            SaveFailed?.Invoke(startupFailure);
            return;
        }

        RequestClose?.Invoke(true);
    }

    private IReadOnlyDictionary<string, ProviderPreference> WithProviderToggles(IReadOnlyDictionary<string, ProviderPreference> current)
    {
        var updated = new Dictionary<string, ProviderPreference>(current, StringComparer.OrdinalIgnoreCase);
        foreach (var toggle in Providers)
        {
            var extra = updated.TryGetValue(toggle.Id, out var pref) ? pref.Extra : "";
            updated[toggle.Id] = new ProviderPreference(toggle.IsEnabled, extra);
        }

        return updated;
    }

    public void Discard()
    {
        if (IsSaving || _saved || _discarded)
        {
            return;
        }

        _discarded = true;
        _applyPreview?.Invoke(_session.Current with
        {
            Theme = _entrySettings.Theme,
            WidgetOpacity = _entrySettings.WidgetOpacity,
            WidgetAlwaysOnTop = _entrySettings.WidgetAlwaysOnTop,
            WidgetPages = _entrySettings.WidgetPages,
            MeterStyle = _entrySettings.MeterStyle,
            GaugeSize = _entrySettings.GaugeSize,
            MainView = _entrySettings.MainView,
            DashboardWidth = _entrySettings.DashboardWidth,
            DashboardHeight = _entrySettings.DashboardHeight,
            AgentBudgets = _entrySettings.AgentBudgets
        });
    }

    public void Cancel()
    {
        Discard();
        RequestClose?.Invoke(false);
    }
}
