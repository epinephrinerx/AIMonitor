using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Presentation.Wpf;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-032 S3 with Inspector A resolutions R1-R5: radio groups work without GroupName (one logical parent each), so a
/// closed but not yet collected window cannot uncheck radios in the next window. Expected values come from the spec only.
/// </summary>
[Collection("Wpf")]
public sealed class RadioGroupTests
{
    private static readonly string[] WidgetPagesRadios = ["WidgetPagesByServiceRadio", "WidgetPagesByQuotaRadio"];
    private static readonly string[] ConnectionRadios = ["EspConnectionComRadio", "EspConnectionBridgeRadio"];
    private static readonly string[] EspViewRadios = ["ViewKeepRadio", "ViewQuotaRadio", "ViewServiceRadio"];
    private static readonly string[] EspStyleRadios = ["StyleKeepRadio", "StyleGaugeRadio", "StyleBarRadio"];

    // ---- helpers ----

    private static string FindRepoRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrEmpty(current))
        {
            if (File.Exists(Path.Combine(current, "AIMonitor.sln")))
            {
                return current;
            }

            current = Directory.GetParent(current)?.FullName;
        }

        throw new FileNotFoundException("Repository root containing AIMonitor.sln could not be found.");
    }

    private static RadioButton Radio(FrameworkElement window, string name)
    {
        var radio = window.FindName(name) as RadioButton;
        Assert.NotNull(radio);
        return radio!;
    }

    private static List<RadioButton> Radios(FrameworkElement window, string[] names) =>
        names.Select(n => Radio(window, n)).ToList();

    private static string? CheckedName(FrameworkElement window, string[] names) =>
        names.SingleOrDefault(n => Radio(window, n).IsChecked == true);

    private static void AssertGroupStructure(FrameworkElement window, string[] names)
    {
        var radios = Radios(window, names);
        foreach (var radio in radios)
        {
            Assert.True(string.IsNullOrEmpty(radio.GroupName), $"{radio.Name} still has GroupName '{radio.GroupName}'");
        }

        var parent = radios[0].Parent;
        Assert.NotNull(parent);
        foreach (var radio in radios)
        {
            Assert.Same(parent, radio.Parent);
        }

        var panel = Assert.IsAssignableFrom<Panel>(parent);
        var radioChildren = panel.Children.OfType<RadioButton>().ToList();
        Assert.Equal(radios.Count, radioChildren.Count);
        foreach (var radio in radios)
        {
            Assert.Contains(radio, radioChildren);
        }
    }

    /// <summary>R5: checks each radio of the group in turn; the others of the group become false, other groups keep their choice.</summary>
    private static void AssertGroupBehaves(FrameworkElement window, string[] group, params string[][] otherGroups)
    {
        foreach (var name in group)
        {
            var before = otherGroups.Select(g => CheckedName(window, g)).ToList();

            Radio(window, name).IsChecked = true;

            foreach (var other in group)
            {
                Assert.Equal(other == name, Radio(window, other).IsChecked == true);
            }

            for (var i = 0; i < otherGroups.Length; i++)
            {
                Assert.NotNull(before[i]);
                Assert.Equal(before[i], CheckedName(window, otherGroups[i]));
            }
        }
    }

    private static SettingsSession NewSession(AppSettings settings) => new(new StoreFake(settings), settings);

    private static SettingsViewModel NewSettingsVm(SettingsSession session) =>
        new(session, new RegistrarFake(), _ => { }, serialPortNames: ["COM3"]);

    private static void WithSettingsDialog(AppSettings initial, Action<SettingsDialog, SettingsViewModel> check)
    {
        WpfTestHost.Run(() =>
        {
            using var session = NewSession(initial);
            var vm = NewSettingsVm(session);
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);
            check(dialog, vm);
        });
    }

    private static void WithEspWindow(AppSettings initial, Action<EspDisplayWindow, EspDisplayViewModel> check)
    {
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateEspSession(initial);
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);
            check(window, vm);
        });
    }

    private static (SettingsSession Session, BlockingSettingsStore Store) CreateEspSession(AppSettings initial)
    {
        var store = new BlockingSettingsStore(initial);
        store.ReleaseSource.TrySetResult();
        return (new SettingsSession(store, initial), store);
    }

    // ---- S3.1 structure ----

    [Fact]
    public void WidgetPagesRadios_HaveNoGroupName_OneParentAndNoOtherRadioInIt()
    {
        WithSettingsDialog(new AppSettings(), (dialog, _) => AssertGroupStructure(dialog, WidgetPagesRadios));
    }

    [Fact]
    public void EspViewRadios_HaveNoGroupName_OneParentAndNoOtherRadioInIt()
    {
        WithEspWindow(new AppSettings(), (window, _) => AssertGroupStructure(window, EspViewRadios));
    }

    [Fact]
    public void EspStyleRadios_HaveNoGroupName_OneParentAndNoOtherRadioInIt()
    {
        WithEspWindow(new AppSettings(), (window, _) => AssertGroupStructure(window, EspStyleRadios));
    }

    [Fact]
    public void NoXamlFileUnderSrc_ContainsGroupName()
    {
        var src = Path.Combine(FindRepoRoot(), "src");
        var separators = new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
        var files = Directory.EnumerateFiles(src, "*.xaml", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(src, f).Split(separators).Any(s =>
                s.Equals("bin", StringComparison.OrdinalIgnoreCase) || s.Equals("obj", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.NotEmpty(files);
        var offenders = files.Where(f => Regex.IsMatch(File.ReadAllText(f), @"GroupName\s*=")).ToList();
        Assert.True(offenders.Count == 0, "GroupName= found in: " + string.Join(", ", offenders));
    }

    // ---- S3.2 each group still behaves as one group (R5) ----

    [Fact]
    public void WidgetPagesRadios_BehaveAsOneGroup_IndependentOfTheConnectionRadios()
    {
        WithSettingsDialog(
            new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "com", WidgetPages = AppSettings.WidgetPagesByService },
            (dialog, _) =>
            {
                AssertGroupBehaves(dialog, WidgetPagesRadios, ConnectionRadios);
                AssertGroupBehaves(dialog, ConnectionRadios, WidgetPagesRadios);
            });
    }

    [Fact]
    public void EspViewRadios_BehaveAsOneGroup_IndependentOfTheStyleRadios()
    {
        WithEspWindow(
            new AppSettings { EspDisplayView = "quota", EspDisplayStyle = "gauge" },
            (window, _) => AssertGroupBehaves(window, EspViewRadios, EspStyleRadios));
    }

    [Fact]
    public void EspStyleRadios_BehaveAsOneGroup_IndependentOfTheViewRadios()
    {
        WithEspWindow(
            new AppSettings { EspDisplayView = "quota", EspDisplayStyle = "gauge" },
            (window, _) => AssertGroupBehaves(window, EspStyleRadios, EspViewRadios));
    }

    // ---- S3.3 regression: a closed, not yet collected window must not disturb the next one ----

    [Fact]
    public void SecondSettingsDialog_ByService_IsNotAffectedByAClosedDialogByQuota()
    {
        // The race needs a layout request still pending when dialog 1 closes (see SettingsDialogBridgeXamlTests,
        // SecondDialog_InComMode_...): dialog 2's Show runs that layout pass and dialog 2's bindings while its window
        // has no root visual yet, the same moment at which closed dialog 1 has no root, so GroupName joins them.
        WpfTestHost.Run(() =>
        {
            var firstSettings = new AppSettings { WidgetPages = AppSettings.WidgetPagesByQuota };
            using var firstSession = NewSession(firstSettings);
            var firstVm = NewSettingsVm(firstSession);
            var first = new SettingsDialog(firstVm);
            var firstEvents = new List<string>();
            using (WpfTestHost.ShowOffscreen(first))
            {
                Assert.True(firstVm.WidgetPagesByQuota);
                first.InvalidateMeasure();
            }

            foreach (var name in WidgetPagesRadios)
            {
                var radio = Radio(first, name);
                radio.Checked += (_, _) => firstEvents.Add(name + " checked");
                radio.Unchecked += (_, _) => firstEvents.Add(name + " unchecked");
            }

            var secondSettings = new AppSettings { WidgetPages = AppSettings.WidgetPagesByService };
            using var secondSession = NewSession(secondSettings);
            var secondVm = NewSettingsVm(secondSession);
            var second = new SettingsDialog(secondVm);
            try
            {
                using (WpfTestHost.ShowOffscreen(second))
                {
                    var byService = Radio(second, "WidgetPagesByServiceRadio");
                    Assert.Equal("One service per page", byService.Content);
                    Assert.True(byService.IsChecked);
                    Assert.False(Radio(second, "WidgetPagesByQuotaRadio").IsChecked);
                    Assert.True(secondVm.WidgetPagesByService);
                    Assert.False(secondVm.WidgetPagesByQuota);

                    // R1: window 1's previously checked radio stays checked, and nothing touched window 1's radios.
                    Assert.True(Radio(first, "WidgetPagesByQuotaRadio").IsChecked);
                    Assert.False(Radio(first, "WidgetPagesByServiceRadio").IsChecked);
                    Assert.True(firstEvents.Count == 0, "closed dialog's radios changed: " + string.Join(", ", firstEvents));
                }
            }
            finally
            {
                second.Close();
            }

            Assert.True(firstVm.WidgetPagesByQuota);
            Assert.False(firstVm.WidgetPagesByService);
            Assert.True(secondVm.WidgetPagesByService);
            GC.KeepAlive(first);
        });
    }

    [Fact]
    public void SecondEspWindow_QuotaAndGauge_IsNotAffectedByAClosedWindowWithServiceAndBar()
    {
        WpfTestHost.Run(() =>
        {
            var (firstSession, _) = CreateEspSession(new AppSettings { EspDisplayView = "service", EspDisplayStyle = "bar" });
            var firstVm = new EspDisplayViewModel(firstSession);
            var first = new EspDisplayWindow(firstVm);
            using (WpfTestHost.ShowOffscreen(first))
            {
                Assert.True(firstVm.IsViewService);
                Assert.True(firstVm.IsStyleBar);
                first.InvalidateMeasure();
            }

            var firstEvents = new List<string>();
            foreach (var name in EspViewRadios.Concat(EspStyleRadios))
            {
                var radio = Radio(first, name);
                radio.Checked += (_, _) => firstEvents.Add(name + " checked");
                radio.Unchecked += (_, _) => firstEvents.Add(name + " unchecked");
            }

            var (secondSession, _) = CreateEspSession(new AppSettings { EspDisplayView = "quota", EspDisplayStyle = "gauge" });
            var secondVm = new EspDisplayViewModel(secondSession);
            var second = new EspDisplayWindow(secondVm);
            try
            {
                using (WpfTestHost.ShowOffscreen(second))
                {
                    Assert.True(Radio(second, "ViewQuotaRadio").IsChecked);
                    Assert.False(Radio(second, "ViewKeepRadio").IsChecked);
                    Assert.False(Radio(second, "ViewServiceRadio").IsChecked);
                    Assert.True(Radio(second, "StyleGaugeRadio").IsChecked);
                    Assert.False(Radio(second, "StyleKeepRadio").IsChecked);
                    Assert.False(Radio(second, "StyleBarRadio").IsChecked);
                    Assert.True(secondVm.IsViewQuota);
                    Assert.True(secondVm.IsStyleGauge);

                    // R1: window 1's previously checked radios stay checked.
                    Assert.True(Radio(first, "ViewServiceRadio").IsChecked);
                    Assert.True(Radio(first, "StyleBarRadio").IsChecked);
                    Assert.True(firstEvents.Count == 0, "closed window's radios changed: " + string.Join(", ", firstEvents));
                }
            }
            finally
            {
                second.Close();
            }

            Assert.True(firstVm.IsViewService);
            Assert.True(firstVm.IsStyleBar);
            Assert.True(secondVm.IsViewQuota);
            Assert.True(secondVm.IsStyleGauge);
            GC.KeepAlive(first);
        });
    }

    private sealed class StoreFake(AppSettings initial) : ISettingsStore
    {
        public bool Exists => true;

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(initial);

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class RegistrarFake : IStartupRegistrar
    {
        public bool IsRegistered() => false;

        public void Register(string executablePath, string arguments = "")
        {
        }

        public void Unregister()
        {
        }
    }
}
