using AIMonitor.Application.Settings;

namespace AIMonitor.Application.Tests.Settings;

/// <summary>
/// R-027 Q1: AppSettings gains a MainView string that defaults to "service", keeps only the exact
/// values "service" and "quota" through Normalize(), and the ActiveProvider normalisation also
/// accepts the three quota page ids. Expected values come from Docs/SPEC_R027.md only.
/// </summary>
public sealed class AppSettingsMainViewTests
{
    [Fact]
    public void Defaults_MainViewIsService()
    {
        // Q1: new MainView string, default "service"; constants MainViewByService/"service" and MainViewByQuota/"quota".
        var settings = new AppSettings();

        Assert.Equal("service", settings.MainView);
        Assert.Equal(AppSettings.MainViewByService, settings.MainView);
        Assert.Equal("service", AppSettings.MainViewByService);
        Assert.Equal("quota", AppSettings.MainViewByQuota);
        Assert.Equal(AppSettings.MainViewByService, settings.Normalize().MainView);
    }

    [Fact]
    public void ConstructedWithoutTheKey_LoadsAsService()
    {
        // Q1: a settings file without the key keeps the record-initialiser default (the R-026/R-028 S1 pattern).
        var settings = new AppSettings { Theme = "dark", ActiveProvider = "quota-weekly" };

        Assert.Equal(AppSettings.MainViewByService, settings.MainView);
        Assert.Equal(AppSettings.MainViewByService, settings.Normalize().MainView);
    }

    [Theory]
    [InlineData("service", "service")] // Q1 exact value kept
    [InlineData("quota", "quota")] // Q1 exact value kept
    [InlineData("Service", "service")] // Q1 wrong case → "service"
    [InlineData("QUOTA", "service")] // Q1 wrong case → "service"
    [InlineData("by-quota", "service")] // Q1 other value → "service"
    [InlineData("", "service")] // Q1 missing → "service"
    [InlineData(" quota", "service")] // Q1 exact match only: not trimmed
    [InlineData("quota ", "service")] // Q1 exact match only: not trimmed
    public void Normalize_MainViewIsExactMatchOnly(string stored, string expected)
    {
        var normalized = (new AppSettings { MainView = stored }).Normalize();

        Assert.Equal(expected, normalized.MainView);
    }

    [Fact]
    public void Normalize_MainViewNull_BecomesService()
    {
        // Q1: null is "else" → "service" (mirrors the MeterStyle/GaugeSize null handling).
        var normalized = (new AppSettings { MainView = null! }).Normalize();

        Assert.Equal(AppSettings.MainViewByService, normalized.MainView);
    }

    [Theory]
    [InlineData("quota-session")] // Q1: ActiveProvider normalisation also accepts the quota page ids
    [InlineData("quota-weekly")]
    [InlineData("quota-other")]
    public void Normalize_ActiveProvider_KeepsTheQuotaPageIds(string id)
    {
        var normalized = (new AppSettings { ActiveProvider = id }).Normalize();

        Assert.Equal(id, normalized.ActiveProvider);
    }

    [Theory]
    [InlineData("Quota-Session")] // Q1 exact values only: wrong case → "claude"
    [InlineData("quota-daily")] // Q1 no such quota page
    [InlineData("quota")] // Q1 the view value is not a selection id
    [InlineData("no-such-tab")] // unchanged behaviour: unknown → "claude"
    public void Normalize_ActiveProvider_QuotaLikeIds_FallBackToClaude(string id)
    {
        var normalized = (new AppSettings { ActiveProvider = id }).Normalize();

        Assert.Equal("claude", normalized.ActiveProvider);
    }

    [Theory]
    [InlineData("claude")]
    [InlineData("openai")]
    [InlineData("agy")]
    [InlineData("all-agents")]
    [InlineData("opencode")]
    [InlineData("overview")]
    public void Normalize_ActiveProvider_KeepsTheExistingIds(string id)
    {
        // Q1 only adds the quota ids to the accepted list; every pre-existing id must survive unchanged.
        var normalized = (new AppSettings { ActiveProvider = id }).Normalize();

        Assert.Equal(id, normalized.ActiveProvider);
    }

    [Fact]
    public void Normalize_QuotaViewWithQuotaSelection_IsStableAcrossRepeatedNormalisation()
    {
        // Q1 hand: MainView "quota" + ActiveProvider "quota-weekly" both survive; a second Normalize changes nothing.
        var once = (new AppSettings { MainView = "quota", ActiveProvider = "quota-weekly" }).Normalize();
        var twice = once.Normalize();

        Assert.Equal(AppSettings.MainViewByQuota, once.MainView);
        Assert.Equal("quota-weekly", once.ActiveProvider);
        Assert.Equal(once.MainView, twice.MainView);
        Assert.Equal(once.ActiveProvider, twice.ActiveProvider);
    }
}
