using AIMonitor.Application.Display;

namespace AIMonitor.Application.Settings;

public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public bool StartWithWindows { get; init; } = true;

    public bool MinimizeToTray { get; init; } = true;

    public bool ShowTrayIcon { get; init; } = true;

    /// <summary>Set once the "Still watching" balloon has been shown, so it appears only the first time the window parks in the tray.</summary>
    public bool TrayHintShown { get; init; }

    public string Theme { get; init; } = "system";

    public int DashboardWidth { get; init; } = 1120;

    public int DashboardHeight { get; init; } = 820;

    public int RefreshIntervalSeconds { get; init; } = 180;

    public double WidgetOpacity { get; init; } = 0.92;

    public bool WidgetAlwaysOnTop { get; init; } = true;

    public bool WidgetRotationEnabled { get; init; } = true;

    /// <summary>
    /// How the widget pages (R-025): "service" shows one service per page (the original widget), "quota" one kind
    /// of quota per page with a gauge per service, as the ESP32 desk display does.
    /// </summary>
    public string WidgetPages { get; init; } = WidgetPagesByService;

    public const string WidgetPagesByService = "service";
    public const string WidgetPagesByQuota = "quota";

    /// <summary>How meters are drawn in the main window and the widget (R-028): "gauge" (default) or "bar".</summary>
    public string MeterStyle { get; init; } = MeterStyleGauge;

    public const string MeterStyleGauge = "gauge";
    public const string MeterStyleBar = "bar";

    /// <summary>Size of the meter cards in the main window (R-026): "large" (default), "medium" or "small".</summary>
    public string GaugeSize { get; init; } = GaugeSizeLarge;

    public const string GaugeSizeLarge = "large";
    public const string GaugeSizeMedium = "medium";
    public const string GaugeSizeSmall = "small";

    /// <summary>
    /// What the main window's tabs show (R-027): "service" (default) one tab per service, "quota" one tab per kind of
    /// quota (Session, Weekly, Other) with every service on it.
    /// </summary>
    public string MainView { get; init; } = MainViewByService;

    public const string MainViewByService = "service";
    public const string MainViewByQuota = "quota";

    public bool ShowConnectionsAtStartup { get; init; } = true;

    public int ChartRangeDays { get; init; } = 14;

    public string ChartMetric { get; init; } = "Total tokens";

    public string ActiveProvider { get; init; } = "claude";

    /// <summary>Send quota readings to the ESP32 desk display over serial or a local TCP bridge (R-031). Off unless switched on.</summary>
    public bool EspDisplayEnabled { get; init; }

    /// <summary>Serial port of the ESP32 desk display, e.g. "COM5", or "auto" to find it by handshake (R-022).</summary>
    public string EspDisplayPort { get; init; } = "auto";

    public const string EspDisplayConnectionCom = "com";
    public const string EspDisplayConnectionBridge = "bridge";
    public string EspDisplayConnection { get; init; } = EspDisplayConnectionCom;
    public int EspBridgePort { get; init; } = BridgeEndpoint.DefaultPort;
    public bool EspDisplayUsesBridge() => EspDisplayConnection == EspDisplayConnectionBridge;
    public string EspDisplayFeedPort() => EspDisplayUsesBridge()
        ? BridgeEndpoint.PortName(BridgeEndpoint.IsValidPort(EspBridgePort) ? EspBridgePort : BridgeEndpoint.DefaultPort)
        : NormalizeDisplayPort(EspDisplayPort);

    /// <summary>
    /// What the ESP32 board shows (R-029): "quota" or "service"; "" = not chosen yet, so frames omit the field and the
    /// board keeps what it remembers. Separate from <see cref="MainView"/>.
    /// </summary>
    public string EspDisplayView { get; init; } = "";

    public const string EspDisplayViewQuota = "quota";
    public const string EspDisplayViewService = "service";

    /// <summary>How the ESP32 board draws meters (R-029): "gauge" or "bar"; "" = not chosen yet (field omitted). Separate from <see cref="MeterStyle"/>.</summary>
    public string EspDisplayStyle { get; init; } = "";

    public const string EspDisplayStyleGauge = "gauge";
    public const string EspDisplayStyleBar = "bar";

    public IReadOnlyDictionary<string, ProviderPreference> Providers { get; init; } =
        new Dictionary<string, ProviderPreference>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Monthly budget in USD per ccusage agent name (e.g. opencode, claude, codex).
    /// An empty dictionary means no budgets are set.
    /// </summary>
    public IReadOnlyDictionary<string, decimal> AgentBudgets { get; init; } =
        new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Opaque Qt geometry retained during the forward-only migration. A later WPF geometry
    /// adapter may consume recognized values; unknown encodings remain preserved, not invented.
    /// </summary>
    public IReadOnlyDictionary<string, string> LegacyGeometry { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public AppSettings Normalize()
    {
        var theme = Theme is "system" or "light" or "dark" ? Theme : "system";
        var metric = ChartMetric is "Total tokens" or "Output tokens" or "Equivalent value"
            ? ChartMetric
            : "Total tokens";
        var range = ChartRangeDays is 7 or 14 or 30 or 90 ? ChartRangeDays : 14;
        var rememberSize = DashboardWidth == 0 && DashboardHeight == 0;
        var activeProvider = ActiveProvider switch
        {
            "gemini" => "agy",
            "claude" or "openai" or "agy" or "all-agents" or "opencode" or "overview"
                or "quota-session" or "quota-weekly" or "quota-other" => ActiveProvider,
            _ => "claude",
        };
        var providers = Providers is null
            ? new Dictionary<string, ProviderPreference>(StringComparer.OrdinalIgnoreCase)
            : Providers.Where(static pair => pair.Value is not null)
                .ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        if (!providers.ContainsKey("agy") && providers.TryGetValue("gemini", out var legacyGemini))
        {
            providers["agy"] = new ProviderPreference(legacyGemini.Enabled);
        }

        var budgets = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        if (AgentBudgets is not null)
        {
            foreach (var pair in AgentBudgets)
            {
                if (string.IsNullOrWhiteSpace(pair.Key))
                {
                    continue;
                }

                var key = pair.Key.Trim().ToLowerInvariant();
                var rounded = Math.Round(pair.Value, 2, MidpointRounding.AwayFromZero);
                if (rounded <= 0m || rounded > 1_000_000m)
                {
                    // E18: invalid values are skipped and never remove or replace an entry.
                    continue;
                }

                budgets[key] = rounded;
            }
        }

        return this with
        {
            SchemaVersion = CurrentSchemaVersion,
            Theme = theme,
            DashboardWidth = rememberSize ? 0 : Math.Max(760, DashboardWidth),
            DashboardHeight = rememberSize ? 0 : Math.Max(560, DashboardHeight),
            // 0 means "Manual only" (1.3.3 INTERVAL_OPTIONS); anything else is clamped.
            RefreshIntervalSeconds = RefreshIntervalSeconds == 0 ? 0 : Math.Clamp(RefreshIntervalSeconds, 30, 86_400),
            WidgetOpacity = Math.Clamp(WidgetOpacity, 0.25, 1.0),
            WidgetPages = WidgetPages == WidgetPagesByQuota ? WidgetPagesByQuota : WidgetPagesByService,
            MeterStyle = MeterStyle == MeterStyleBar ? MeterStyleBar : MeterStyleGauge,
            GaugeSize = GaugeSize is GaugeSizeMedium or GaugeSizeSmall ? GaugeSize : GaugeSizeLarge,
            MainView = MainView == MainViewByQuota ? MainViewByQuota : MainViewByService,
            ChartRangeDays = range,
            ChartMetric = metric,
            ActiveProvider = activeProvider,
            EspDisplayPort = NormalizeDisplayPort(EspDisplayPort),
            EspDisplayConnection = EspDisplayConnection is EspDisplayConnectionCom or EspDisplayConnectionBridge
                ? EspDisplayConnection
                : EspDisplayConnectionCom,
            EspBridgePort = BridgeEndpoint.IsValidPort(EspBridgePort) ? EspBridgePort : BridgeEndpoint.DefaultPort,
            EspDisplayView = NormalizeEspDisplayView(EspDisplayView),
            EspDisplayStyle = NormalizeEspDisplayStyle(EspDisplayStyle),
            Providers = providers,
            AgentBudgets = budgets,
            LegacyGeometry = LegacyGeometry is null
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : LegacyGeometry
                    .Where(static pair => pair.Value is not null)
                    .ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.OrdinalIgnoreCase),
        };
    }

    /// <summary>"quota" or "service" (exact, case-sensitive, no trimming); anything else, including null, is "" (not chosen). Shared with the serial frame.</summary>
    public static string NormalizeEspDisplayView(string? view) =>
        view is EspDisplayViewQuota or EspDisplayViewService ? view : "";

    /// <summary>"gauge" or "bar" (exact, case-sensitive, no trimming); anything else, including null, is "" (not chosen). Shared with the serial frame.</summary>
    public static string NormalizeEspDisplayStyle(string? style) =>
        style is EspDisplayStyleGauge or EspDisplayStyleBar ? style : "";

    /// <summary>"auto", or a Windows port name "COM1".."COM256" in upper case; anything else falls back to "auto".</summary>
    public static string NormalizeDisplayPort(string? port)
    {
        var trimmed = port?.Trim() ?? "";
        if (trimmed.Length > 3
            && trimmed.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(trimmed.AsSpan(3), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var number)
            && number is >= 1 and <= 256
            && trimmed[3] != '0')
        {
            return "COM" + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return "auto";
    }
}

public sealed record ProviderPreference(bool Enabled = true, string Extra = "");
