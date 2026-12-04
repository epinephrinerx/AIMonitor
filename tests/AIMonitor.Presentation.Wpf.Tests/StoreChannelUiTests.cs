using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AIMonitor.Application.Providers;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Version;
using AIMonitor.Application.Windows;
using AIMonitor.Presentation.Wpf;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-030 S2, G6, G7, G9, G14, G18: Store channel UI behavior across AboutViewModel, realized AboutDialog,
/// MainWindowViewModel/MainWindow update menu visibility, SettingsViewModel.SaveAsync registration failure,
/// SettingsDialog startup tooltip, and TrayPolicy.IsStartHiddenRequested. Expected values come from Docs/SPEC_R030.md only.
/// </summary>
[Collection("Wpf")]
public sealed class StoreChannelUiTests
{
    private const string StoreUpdateStatusText = "Updates come from Microsoft Store.";
    private const string StartupTooltipText =
        "Starts AIMonitor when you sign in to Windows. You can also change this in Settings › Apps › Startup.";

    // ---- AboutViewModel & AboutDialog (S2, G7) ----

    [Fact]
    public async Task AboutViewModel_InStoreChannel_HidesUpdatesAndNeverCallsChecker()
    {
        var checker = new CountingVersionChecker();
        var vm = new AboutViewModel(checker, storeChannel: true);

        Assert.False(vm.IsUpdateCheckAvailable);
        Assert.Equal(StoreUpdateStatusText, vm.UpdateStatus);
        Assert.False(vm.CheckUpdatesCommand.CanExecute(null));
        Assert.Equal(0, checker.Calls);

        await vm.CheckUpdatesAsync();

        Assert.Equal(0, checker.Calls);
        Assert.False(vm.IsUpdateAvailable);
        Assert.False(vm.IsChecking);
        Assert.Equal(StoreUpdateStatusText, vm.UpdateStatus);
    }

    [Fact]
    public void AboutViewModel_InStoreChannelWithoutInjectedChecker_DoesNotRequireChecker()
    {
        var vm = new AboutViewModel(storeChannel: true);

        Assert.False(vm.IsUpdateCheckAvailable);
        Assert.Equal(StoreUpdateStatusText, vm.UpdateStatus);
        Assert.False(vm.CheckUpdatesCommand.CanExecute(null));
    }

    [Fact]
    public async Task AboutViewModel_InNonStoreChannel_KeepsUpdateCheckAvailable()
    {
        var checker = new CountingVersionChecker();
        var vm = new AboutViewModel(checker, storeChannel: false);

        Assert.True(vm.IsUpdateCheckAvailable);
        Assert.True(vm.CheckUpdatesCommand.CanExecute(null));
        Assert.Contains("read-only request to GitHub", vm.UpdateStatus);

        await vm.CheckUpdatesAsync();

        Assert.Equal(1, checker.Calls);
    }

    [Fact]
    public void AboutDialog_InStoreChannel_CollapsesCheckAndReleasesButtons_AndKeepsStatusTextVisible()
    {
        WpfTestHost.Run(() =>
        {
            var vm = new AboutViewModel(storeChannel: true);
            var dialog = new AboutDialog(vm, AboutPage.Version);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var checkButton = Assert.IsType<Button>(dialog.FindName("CheckButton"));
            var releasesButton = Assert.IsType<Button>(dialog.FindName("ReleasesButton"));
            var statusText = Assert.IsType<TextBlock>(dialog.FindName("UpdateStatusText"));

            Assert.Equal(Visibility.Collapsed, checkButton.Visibility);
            Assert.Equal(Visibility.Collapsed, releasesButton.Visibility);
            Assert.Equal(Visibility.Visible, statusText.Visibility);
            Assert.Equal(StoreUpdateStatusText, statusText.Text);
        });
    }

    [Fact]
    public void AboutDialog_InNonStoreChannel_ShowsCheckAndReleasesButtons_AndStatusText()
    {
        WpfTestHost.Run(() =>
        {
            var vm = new AboutViewModel(new CountingVersionChecker(), storeChannel: false);
            var dialog = new AboutDialog(vm, AboutPage.Version);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var checkButton = Assert.IsType<Button>(dialog.FindName("CheckButton"));
            var releasesButton = Assert.IsType<Button>(dialog.FindName("ReleasesButton"));
            var statusText = Assert.IsType<TextBlock>(dialog.FindName("UpdateStatusText"));

            Assert.Equal(Visibility.Visible, checkButton.Visibility);
            Assert.Equal(Visibility.Visible, releasesButton.Visibility);
            Assert.Equal(Visibility.Visible, statusText.Visibility);
        });
    }

    // ---- MainWindowViewModel.IsUpdateCheckAvailable & menu item (S2, G7) ----

    [Fact]
    public void MainWindowViewModel_IsUpdateCheckAvailable_DefaultsTrue_AndGatesCheckForUpdatesCommand()
    {
        var coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase([]));
        var initial = new AppSettings();
        var store = new BlockingSettingsStore(initial);
        using var session = new SettingsSession(store, initial);
        try
        {
            var vm = new MainWindowViewModel(coordinator, session);
            var checkRequests = 0;
            vm.RequestCheckUpdates += () => checkRequests++;
            var changedProperties = new List<string>();
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is not null)
                {
                    changedProperties.Add(e.PropertyName);
                }
            };

            Assert.True(vm.IsUpdateCheckAvailable);
            vm.CheckForUpdatesCommand.Execute(null);
            Assert.Equal(1, checkRequests);

            vm.IsUpdateCheckAvailable = false;
            Assert.Contains(nameof(MainWindowViewModel.IsUpdateCheckAvailable), changedProperties);

            vm.CheckForUpdatesCommand.Execute(null);
            Assert.Equal(1, checkRequests);

            vm.IsUpdateCheckAvailable = true;
            vm.CheckForUpdatesCommand.Execute(null);
            Assert.Equal(2, checkRequests);
        }
        finally
        {
            _ = coordinator.DisposeAsync();
        }
    }

    [Fact]
    public void MainWindow_CheckForUpdatesMenuItem_CollapsesWhenIsUpdateCheckAvailableIsFalse()
    {
        WpfTestHost.Run(() =>
        {
            var coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase([]));
            var initial = new AppSettings { ShowConnectionsAtStartup = false };
            var store = new BlockingSettingsStore(initial);
            using var session = new SettingsSession(store, initial);
            var vm = new MainWindowViewModel(coordinator, session);

            var window = new MainWindow(vm, session)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -32000,
                Top = -32000,
                ShowInTaskbar = false,
                ShowActivated = false,
            };

            try
            {
                window.Show();
                WpfTestHost.Realize(window);

                var menu = Assert.Single(Descendants<Menu>(window));
                var aboutMenu = menu.Items.OfType<MenuItem>().Single(m => m.Header as string == "_About");
                var checkMenuItem = aboutMenu.Items.OfType<MenuItem>().Single(m => m.Header as string == "Check for _updates…");

                Assert.Equal(Visibility.Visible, checkMenuItem.Visibility);

                vm.IsUpdateCheckAvailable = false;
                WpfTestHost.Realize(window);
                Assert.Equal(Visibility.Collapsed, checkMenuItem.Visibility);

                vm.IsUpdateCheckAvailable = true;
                WpfTestHost.Realize(window);
                Assert.Equal(Visibility.Visible, checkMenuItem.Visibility);
            }
            finally
            {
                window.Close();
                window.RequestExplicitExit();
                _ = coordinator.DisposeAsync();
            }
        });
    }

    // ---- SettingsViewModel.SaveAsync registration failure (G6, G18) ----

    [Fact]
    public async Task SettingsViewModel_SaveAsync_WhenRegisterThrowsInvalidOperation_KeepsOtherSettingsSaved_RevertsStartup_AndRaisesSaveFailed()
    {
        var initial = new AppSettings
        {
            Theme = "light",
            StartWithWindows = false,
            RefreshIntervalSeconds = 60,
        };
        var store = new BlockingSettingsStore(initial);
        store.Release();
        using var session = new SettingsSession(store, initial);

        const string blockedMessage =
            "Windows blocked start-up for AIMonitor. Turn it on in Settings › Apps › Startup.";
        var registrar = new FailingStartupRegistrar
        {
            RegistrationStateResult = false,
            RegisterException = new InvalidOperationException(blockedMessage),
        };
        var vm = new SettingsViewModel(session, registrar);

        bool? closeResult = null;
        vm.RequestClose += result => closeResult = result;
        var failures = new List<string>();
        vm.SaveFailed += msg => failures.Add(msg);

        vm.Theme = "dark";
        vm.RefreshIntervalSeconds = 120;
        vm.StartWithWindows = true;

        await vm.SaveAsync();

        Assert.Null(closeResult);
        Assert.False(vm.IsSaving);
        Assert.Equal([blockedMessage], failures);
        Assert.False(vm.StartWithWindows);
        Assert.False(session.Current.StartWithWindows);
        Assert.Equal("dark", session.Current.Theme);
        Assert.Equal(120, session.Current.RefreshIntervalSeconds);

        var lastSaved = store.SavedSettings[^1];
        Assert.False(lastSaved.StartWithWindows);
        Assert.Equal("dark", lastSaved.Theme);
        Assert.Equal(120, lastSaved.RefreshIntervalSeconds);
    }

    [Fact]
    public async Task SettingsViewModel_SaveAsync_WhenRegisterThrowsAndRegistrationStateIsNull_SetsStartWithWindowsFalse()
    {
        var initial = new AppSettings { Theme = "light", StartWithWindows = false };
        var store = new BlockingSettingsStore(initial);
        store.Release();
        using var session = new SettingsSession(store, initial);

        var registrar = new FailingStartupRegistrar
        {
            RegistrationStateResult = null,
            RegisterException = new InvalidOperationException("startup blocked"),
        };
        var vm = new SettingsViewModel(session, registrar);

        var closeCount = 0;
        vm.RequestClose += _ => closeCount++;
        var failures = new List<string>();
        vm.SaveFailed += failures.Add;

        vm.Theme = "dark";
        vm.StartWithWindows = true;

        await vm.SaveAsync();

        Assert.Equal(0, closeCount);
        Assert.Equal(["startup blocked"], failures);
        Assert.False(vm.StartWithWindows);
        Assert.False(session.Current.StartWithWindows);
        Assert.Equal("dark", session.Current.Theme);
        Assert.False(store.SavedSettings[^1].StartWithWindows);
    }

    [Fact]
    public async Task SettingsViewModel_SaveAsync_WhenUnregisterThrowsInvalidOperation_RevertsToActualRegistrationStateAndRaisesSaveFailed()
    {
        var initial = new AppSettings { Theme = "light", StartWithWindows = true };
        var store = new BlockingSettingsStore(initial);
        store.Release();
        using var session = new SettingsSession(store, initial);

        var registrar = new FailingStartupRegistrar
        {
            RegistrationStateResult = true,
            UnregisterException = new InvalidOperationException("cannot disable startup"),
        };
        var vm = new SettingsViewModel(session, registrar);

        var closeCount = 0;
        vm.RequestClose += _ => closeCount++;
        var failures = new List<string>();
        vm.SaveFailed += failures.Add;

        vm.Theme = "dark";
        vm.StartWithWindows = false;

        await vm.SaveAsync();

        Assert.Equal(0, closeCount);
        Assert.False(vm.IsSaving);
        Assert.Equal(["cannot disable startup"], failures);
        Assert.True(vm.StartWithWindows);
        Assert.True(session.Current.StartWithWindows);
        Assert.True(store.SavedSettings[^1].StartWithWindows);
        Assert.Equal("dark", session.Current.Theme);
        Assert.Equal("dark", store.SavedSettings[^1].Theme);
    }

    [Fact]
    public async Task SettingsViewModel_SaveAsync_WhenRegisterThrowsInvalidOperation_LeavesSavedFalse_SoCancelRestoresPreviews()
    {
        var initial = new AppSettings
        {
            Theme = "light",
            StartWithWindows = false,
            RefreshIntervalSeconds = 60,
        };
        var store = new BlockingSettingsStore(initial);
        store.Release();
        using var session = new SettingsSession(store, initial);

        const string blockedMessage =
            "Windows blocked start-up for AIMonitor. Turn it on in Settings › Apps › Startup.";
        var registrar = new FailingStartupRegistrar
        {
            RegistrationStateResult = false,
            RegisterException = new InvalidOperationException(blockedMessage),
        };
        var previewCalls = new List<AppSettings>();
        var vm = new SettingsViewModel(session, registrar, s => previewCalls.Add(s));

        var closeResults = new List<bool>();
        vm.RequestClose += closeResults.Add;
        var failures = new List<string>();
        vm.SaveFailed += failures.Add;

        vm.StartWithWindows = true;
        await vm.SaveAsync();

        Assert.Empty(closeResults);
        Assert.Equal([blockedMessage], failures);
        Assert.False(vm.StartWithWindows);
        Assert.False(session.Current.StartWithWindows);

        vm.Theme = "dark";
        Assert.NotEmpty(previewCalls);
        Assert.Equal("dark", previewCalls[^1].Theme);

        var countBeforeCancel = previewCalls.Count;
        vm.Cancel();

        Assert.Equal([false], closeResults);
        Assert.Equal(countBeforeCancel + 1, previewCalls.Count);
        Assert.Equal("light", previewCalls[^1].Theme);
        Assert.False(previewCalls[^1].StartWithWindows);
        Assert.Equal(60, previewCalls[^1].RefreshIntervalSeconds);
        Assert.Equal("light", session.Current.Theme);
        Assert.False(session.Current.StartWithWindows);
    }

    // ---- SettingsDialog startup tooltip (G9) ----

    [Fact]
    public void SettingsDialog_StartWithWindowsTooltip_IsChannelNeutral()
    {
        WpfTestHost.Run(() =>
        {
            var initial = new AppSettings();
            var store = new BlockingSettingsStore(initial);
            store.Release();
            using var session = new SettingsSession(store, initial);
            var vm = new SettingsViewModel(session, new FailingStartupRegistrar());
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var checkBox = Assert.Single(
                Descendants<CheckBox>(dialog),
                cb => cb.Content as string == "Start with Windows");

            Assert.Equal(StartupTooltipText, checkBox.ToolTip as string);
        });
    }

    // ---- TrayPolicy.IsStartHiddenRequested (G9, G14) ----

    [Theory]
    [InlineData(new string[0], false, false)]
    [InlineData(new string[0], true, true)]
    [InlineData(new[] { "--minimized" }, false, true)]
    [InlineData(new[] { "--tray" }, false, true)]
    [InlineData(new[] { "-m" }, false, true)]
    [InlineData(new[] { "--other", "--tray" }, false, true)]
    [InlineData(new[] { "--other" }, false, false)]
    [InlineData(new[] { "--other" }, true, true)]
    public void TrayPolicy_IsStartHiddenRequested_HonorsArgsAndStartupTaskLaunch(
        string[] args,
        bool launchedByStartupTask,
        bool expected)
    {
        Assert.Equal(expected, TrayPolicy.IsStartHiddenRequested(args, launchedByStartupTask));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void TrayPolicy_ShouldStartHidden_StartsInTrayWhenLaunchedByStartupTask(
        bool launchedByStartupTask,
        bool expectedHidden)
    {
        var settings = new AppSettings { ShowTrayIcon = true };
        var requested = TrayPolicy.IsStartHiddenRequested([], launchedByStartupTask);

        Assert.Equal(expectedHidden, TrayPolicy.ShouldStartHidden(settings, requested));
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }

    private sealed class CountingVersionChecker : IVersionChecker
    {
        public int Calls { get; private set; }

        public Task<ReleaseInfo> CheckLatestAsync(string installedVersion, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new ReleaseInfo("v2.1.0", "v2.1.0", "https://example.com", "2026-12-04", false));
        }
    }

    private sealed class FailingStartupRegistrar : IStartupRegistrar
    {
        public bool? RegistrationStateResult { get; set; }
        public Exception? RegisterException { get; set; }
        public Exception? UnregisterException { get; set; }

        public bool IsRegistered() => RegistrationStateResult ?? false;

        public bool? GetRegistrationState() => RegistrationStateResult;

        public void Register(string executablePath, string arguments = "")
        {
            if (RegisterException is not null)
            {
                throw RegisterException;
            }
        }

        public void Unregister()
        {
            if (UnregisterException is not null)
            {
                throw UnregisterException;
            }
        }
    }
}
