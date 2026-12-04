using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using AIMonitor.Application.Providers;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Presentation.Wpf;
using AIMonitor.Presentation.Wpf.ViewModels;
using AIMonitor.TestSupport;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-029 P5, P6, F2, F3, F6: the ESP32 display window (view model and realized window), its six radio buttons, notes,
/// buttons, and the two places that open it (Settings menu item and the SettingsDialog button). Expected values come
/// from the spec only.
/// </summary>
[Collection("Wpf")]
public sealed class EspDisplayWindowTests
{
    private const string OffNoteText = "The ESP32 display is off — switch it on in Settings.";
    private const string ViewNoteText = "By service needs ESP32 firmware with view support; older firmware keeps showing quota pages.";
    private const string StyleNoteText = "Needs ESP32 firmware with bar support.";

    private static (SettingsSession Session, BlockingSettingsStore Store) CreateSession(AppSettings initial, bool autoRelease = true)
    {
        var store = new BlockingSettingsStore(initial);
        if (autoRelease)
        {
            store.ReleaseSource.TrySetResult();
        }

        return (new SettingsSession(store, initial), store);
    }

    private static AppSettings Initial() => new()
    {
        Theme = "dark",
        WidgetOpacity = 0.9,
        EspDisplayEnabled = true,
        EspDisplayPort = "COM5",
        EspDisplayView = "",
        EspDisplayStyle = "",
    };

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

    /// <summary>Raises the element's Click the way a user click does (runs its Command too).</summary>
    private static void Click(UIElement element) =>
        element.GetType()
            .GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!
            .Invoke(element, null);

    // ---- view model (P5, F3) ----

    [Fact]
    public void Load_ShowsTheStoredChoices()
    {
        // P5: the view model starts at the stored view and style.
        var (session, _) = CreateSession(new AppSettings { EspDisplayView = "service", EspDisplayStyle = "bar" });

        var vm = new EspDisplayViewModel(session);

        Assert.Equal("service", vm.View);
        Assert.Equal("bar", vm.Style);
    }

    [Fact]
    public void Load_NotChosen_StartsOnKeepTheBoardsChoice()
    {
        // P1/P5: "" (not chosen) is the starting value for both groups.
        var (session, _) = CreateSession(new AppSettings());

        var vm = new EspDisplayViewModel(session);

        Assert.Equal("", vm.View);
        Assert.Equal("", vm.Style);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void IsDisplayOff_FollowsTheEnabledSettingWhenTheWindowOpens(bool enabled, bool expectedOff)
    {
        // F3: the "off" line reads SettingsSession.Current.EspDisplayEnabled.
        var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = enabled });

        var vm = new EspDisplayViewModel(session);

        Assert.Equal(expectedOff, vm.IsDisplayOff);
    }

    [Fact]
    public void IsDisplayOff_UsesThePassedEnabledValueOverTheStoredSetting_WhenStoredIsDisabled()
    {
        // F13: stored setting disabled, Settings dialog passes true (unsaved tick) → the off line is not shown.
        var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = false });

        var vm = new EspDisplayViewModel(session, displayEnabled: true);

        Assert.False(vm.IsDisplayOff);
    }

    [Fact]
    public void IsDisplayOff_UsesThePassedEnabledValueOverTheStoredSetting_WhenStoredIsEnabled()
    {
        // F13: stored setting enabled, Settings dialog passes false (unsaved untick) → the off line is shown.
        var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = true });

        var vm = new EspDisplayViewModel(session, displayEnabled: false);

        Assert.True(vm.IsDisplayOff);
    }

    [Fact]
    public void IsDisplayOff_WithNoPassedValue_FallsBackToTheStoredSetting_WhenStoredIsDisabled()
    {
        // F13: the main menu passes nothing (null), so the stored setting (disabled) decides → off line shown.
        var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = false });

        var vm = new EspDisplayViewModel(session, displayEnabled: null);

        Assert.True(vm.IsDisplayOff);
    }

    [Fact]
    public async Task Apply_SavesOnlyTheTwoChoices()
    {
        // P5: Apply writes EspDisplayView and EspDisplayStyle; every other stored field keeps its value.
        var initial = Initial();
        var (session, store) = CreateSession(initial);
        var vm = new EspDisplayViewModel(session);

        // Another setting changes after the view model was created; Apply must keep it (no stale snapshot).
        await session.UpdateAsync(s => s with { WidgetOpacity = 0.4 });
        vm.View = "service";
        vm.Style = "bar";

        await vm.ApplyAsync();

        // Two saves: the session update above, then Apply. Apply's save must carry the later WidgetOpacity change.
        Assert.Equal(2, store.SavedSettings.Count);
        var saved = store.SavedSettings[^1];
        Assert.Equal("service", saved.EspDisplayView);
        Assert.Equal("bar", saved.EspDisplayStyle);
        Assert.Equal(initial.EspDisplayEnabled, saved.EspDisplayEnabled);
        Assert.Equal(initial.EspDisplayPort, saved.EspDisplayPort);
        Assert.Equal(initial.Theme, saved.Theme);
        Assert.Equal(0.4, saved.WidgetOpacity);
    }

    [Fact]
    public async Task Ok_SavesTheTwoChoices_AndRequestsClose()
    {
        // P5: OK saves through SettingsSession and asks the window to close with true.
        var initial = Initial();
        var (session, store) = CreateSession(initial);
        var vm = new EspDisplayViewModel(session);
        bool? closed = null;
        vm.RequestClose += result => closed = result;
        vm.View = "quota";
        vm.Style = "gauge";

        await vm.OkAsync();

        var saved = Assert.Single(store.SavedSettings);
        Assert.Equal("quota", saved.EspDisplayView);
        Assert.Equal("gauge", saved.EspDisplayStyle);
        Assert.Equal(initial.EspDisplayPort, saved.EspDisplayPort);
        Assert.Equal(true, closed);
    }

    [Fact]
    public void Cancel_WithoutApply_SavesNothing_AndKeepsTheStoredChoices()
    {
        // P5/F3: Cancel closes without saving; the edited values are dropped.
        var (session, store) = CreateSession(Initial());
        var vm = new EspDisplayViewModel(session);
        vm.View = "service";

        vm.CancelCommand.Execute(null);

        Assert.Empty(store.SavedSettings);
        Assert.Equal("", session.Current.EspDisplayView);
    }

    [Fact]
    public async Task Cancel_AfterApply_KeepsTheAppliedChoices_ButNotTheLaterEdits()
    {
        // P5: values applied by an earlier Apply stay; edits made after Apply and then cancelled are not saved.
        var (session, store) = CreateSession(Initial());
        var vm = new EspDisplayViewModel(session);
        vm.View = "service";
        await vm.ApplyAsync();
        vm.Style = "bar";

        vm.CancelCommand.Execute(null);

        var saved = Assert.Single(store.SavedSettings);
        Assert.Equal("service", saved.EspDisplayView);
        Assert.Equal("", saved.EspDisplayStyle);
        Assert.Equal("service", session.Current.EspDisplayView);
        Assert.Equal("", session.Current.EspDisplayStyle);
    }

    [Fact]
    public async Task Ok_WhenTheSaveFails_ShowsTheErrorAndDoesNotClose()
    {
        // F3: a failed save shows "Could not save: <message>", clears IsSaving and keeps the window open.
        var (session, store) = CreateSession(Initial(), autoRelease: false);
        store.FailOnSave = new IOException("disk full");
        var vm = new EspDisplayViewModel(session);
        bool? closed = null;
        vm.RequestClose += result => closed = result;

        var save = vm.OkAsync();
        await store.SaveStarted.Task;
        store.ReleaseSource.TrySetResult();
        await save;

        Assert.Equal("Could not save: disk full", vm.SaveError);
        Assert.False(vm.IsSaving);
        Assert.Null(closed);
    }

    [Fact]
    public async Task WhileSaving_IsSavingIsTrue()
    {
        // F3: IsSaving is true until the save completes (the buttons are disabled on it in the window test).
        var (session, store) = CreateSession(Initial(), autoRelease: false);
        var vm = new EspDisplayViewModel(session);

        var save = vm.ApplyAsync();
        await store.SaveStarted.Task;

        Assert.True(vm.IsSaving);

        store.ReleaseSource.TrySetResult();
        await save;
        Assert.False(vm.IsSaving);
    }

    // ---- realized window (P5, F2, F3, F6) ----

    [Fact]
    public void Window_HasTheSizeAndStartupOfF6()
    {
        // F6: SizeToContent WidthAndHeight, NoResize, MinWidth 380, centred on the owner.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(Initial());
            var window = new EspDisplayWindow(new EspDisplayViewModel(session));

            Assert.Equal(SizeToContent.WidthAndHeight, window.SizeToContent);
            Assert.Equal(ResizeMode.NoResize, window.ResizeMode);
            Assert.Equal(380, window.MinWidth);
            Assert.Equal(WindowStartupLocation.CenterOwner, window.WindowStartupLocation);
        });
    }

    [Fact]
    public void Window_HasSixNamedRadioButtons_WithTheSpecLabels()
    {
        // F2 / P5: six radio buttons (three per group) with the spec labels.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(Initial());
            var window = new EspDisplayWindow(new EspDisplayViewModel(session));
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            Assert.Equal("Keep the board's choice", Assert.IsType<RadioButton>(window.FindName("ViewKeepRadio")).Content as string);
            Assert.Equal("By quota type (Session / Weekly / Other)", Assert.IsType<RadioButton>(window.FindName("ViewQuotaRadio")).Content as string);
            Assert.Equal("By service (one page per service)", Assert.IsType<RadioButton>(window.FindName("ViewServiceRadio")).Content as string);
            Assert.Equal("Keep the board's choice", Assert.IsType<RadioButton>(window.FindName("StyleKeepRadio")).Content as string);
            Assert.Equal("Gauge", Assert.IsType<RadioButton>(window.FindName("StyleGaugeRadio")).Content as string);
            Assert.Equal("Bar", Assert.IsType<RadioButton>(window.FindName("StyleBarRadio")).Content as string);
        });
    }

    [Fact]
    public void Radios_ShowTheStoredChoice_AndWriteTheirChoiceBack()
    {
        // P5/F2: the checked radio follows the view model, and checking a radio changes the view model.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(new AppSettings { EspDisplayView = "service", EspDisplayStyle = "bar" });
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            var viewService = Assert.IsType<RadioButton>(window.FindName("ViewServiceRadio"));
            var styleBar = Assert.IsType<RadioButton>(window.FindName("StyleBarRadio"));
            Assert.True(viewService.IsChecked == true);
            Assert.True(styleBar.IsChecked == true);

            var viewQuota = Assert.IsType<RadioButton>(window.FindName("ViewQuotaRadio"));
            viewQuota.IsChecked = true;
            Assert.Equal("quota", vm.View);

            var styleGauge = Assert.IsType<RadioButton>(window.FindName("StyleGaugeRadio"));
            styleGauge.IsChecked = true;
            Assert.Equal("gauge", vm.Style);

            vm.View = "";
            Assert.True(Assert.IsType<RadioButton>(window.FindName("ViewKeepRadio")).IsChecked == true);
        });
    }

    [Fact]
    public void Radios_KeepServiceStyleKeepAndBar_WriteBackToTheViewModel()
    {
        // F2/P5: the other four radio buttons write their values back too.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(new AppSettings { EspDisplayView = "quota", EspDisplayStyle = "gauge" });
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            Assert.IsType<RadioButton>(window.FindName("ViewKeepRadio")).IsChecked = true;
            Assert.Equal("", vm.View);

            Assert.IsType<RadioButton>(window.FindName("ViewServiceRadio")).IsChecked = true;
            Assert.Equal("service", vm.View);

            Assert.IsType<RadioButton>(window.FindName("StyleKeepRadio")).IsChecked = true;
            Assert.Equal("", vm.Style);

            Assert.IsType<RadioButton>(window.FindName("StyleBarRadio")).IsChecked = true;
            Assert.Equal("bar", vm.Style);
        });
    }

    [Theory]
    [InlineData(false, Visibility.Visible)]
    [InlineData(true, Visibility.Collapsed)]
    public void OffNote_IsShownOnlyWhileTheDisplayIsOff(bool enabled, Visibility expected)
    {
        // F3/P5: the "off" line is visible when EspDisplayEnabled is false and collapsed when it is true.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = enabled });
            var window = new EspDisplayWindow(new EspDisplayViewModel(session));
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            var note = Assert.IsAssignableFrom<UIElement>(window.FindName("EspDisplayOffNote"));
            Assert.Equal(expected, note.Visibility);
        });
    }

    [Fact]
    public void OffNote_HasTheSpecText()
    {
        // P5: the off line text.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = false });
            var window = new EspDisplayWindow(new EspDisplayViewModel(session));
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            Assert.Single(Descendants<TextBlock>(window), t => t.Text == OffNoteText);
        });
    }

    [Theory]
    [InlineData(ViewNoteText)]
    [InlineData(StyleNoteText)]
    public void Notes_ShowTheFirmwareRequirements(string text)
    {
        // P5: the note under View and the note under Style.
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(Initial());
            var window = new EspDisplayWindow(new EspDisplayViewModel(session));
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            Assert.Single(Descendants<TextBlock>(window), t => t.Text == text);
        });
    }

    [Fact]
    public void OkIsTheDefaultButton_AndCancelIsTheEscapeButton()
    {
        // F3: Enter = OK (IsDefault), Esc = Cancel (IsCancel).
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(Initial());
            var window = new EspDisplayWindow(new EspDisplayViewModel(session));
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            var ok = Assert.Single(Descendants<Button>(window), b => b.Content as string == "OK");
            var cancel = Assert.Single(Descendants<Button>(window), b => b.Content as string == "Cancel");
            Assert.True(ok.IsDefault);
            Assert.True(cancel.IsCancel);
        });
    }

    [Fact]
    public void ClosingTheWindow_IsCancel_AndSavesNothing()
    {
        // F3: the title-bar X behaves as Cancel.
        WpfTestHost.Run(() =>
        {
            var (session, store) = CreateSession(Initial());
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);
            vm.View = "service";

            window.Close();

            Assert.Empty(store.SavedSettings);
            Assert.Equal("", session.Current.EspDisplayView);
        });
    }

    [Fact]
    public async Task Buttons_AreDisabled_WhileSaving()
    {
        // F3: while saving, OK, Cancel and Apply are all disabled.
        await WpfTestHost.RunAsync(async () =>
        {
            var (session, store) = CreateSession(Initial(), autoRelease: false);
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            var save = vm.ApplyAsync();
            await store.SaveStarted.Task;

            var buttons = Descendants<Button>(window)
                .Where(b => b.Content as string is "OK" or "Cancel" or "Apply")
                .ToList();
            Assert.Equal(3, buttons.Count);
            Assert.All(buttons, b => Assert.False(b.IsEnabled));

            store.ReleaseSource.TrySetResult();
            await save;
        });
    }

    // ---- where the window opens from (P5, P6, F6) ----

    [Fact]
    public void MainWindowSettingsMenu_HasTheItemRightAfterSettings_WithoutASeparator()
    {
        // F6: "ESP32 _display…" sits directly after "_Settings…" with no separator.
        WpfTestHost.Run(() =>
        {
            var (window, coordinator, session) = CreateMainWindow();
            try
            {
                window.Show();
                WpfTestHost.Realize(window);

                var item = Assert.IsType<MenuItem>(window.FindName("EspDisplayMenuItem"));
                var owner = ItemsControl.ItemsControlFromItemContainer(item);
                var items = owner.Items.Cast<object>().ToList();
                var index = items.IndexOf(item);

                Assert.True(index > 0);
                Assert.Equal("_Settings…", Assert.IsType<MenuItem>(items[index - 1]).Header as string);
                Assert.Equal("ESP32 _display…", item.Header as string);
            }
            finally
            {
                CloseMainWindow(window, coordinator);
            }
        });
    }

    [Fact]
    public void MainWindowSettingsMenuItem_RequestsTheEspDisplayWindow()
    {
        // P5/F6/F10: the menu item raises the view model's RequestOpenEspDisplay exactly once.
        // The owner (main window) is checked by review, not by this test.
        WpfTestHost.Run(() =>
        {
            var (window, coordinator, _) = CreateMainWindow();
            try
            {
                window.Show();
                WpfTestHost.Realize(window);
                var viewModel = Assert.IsType<MainWindowViewModel>(window.DataContext);
                var requests = 0;
                viewModel.RequestOpenEspDisplay += () => requests++;

                Click(Assert.IsType<MenuItem>(window.FindName("EspDisplayMenuItem")));
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);

                Assert.Equal(1, requests);
            }
            finally
            {
                CloseMainWindow(window, coordinator);
            }
        });
    }

    [Fact]
    public void SettingsDialogButton_PassesTheUnsavedEnableTick_SoTheOffNoteFollowsIt()
    {
        // F13: the ESP32 box is ticked in the dialog but not saved (stored setting stays disabled); the window opened
        // from the dialog's button shows no off line (EspDisplayOffNote collapsed).
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(new AppSettings { EspDisplayEnabled = false, EspDisplayPort = "COM5" });
            var viewModel = new SettingsViewModel(session, new NoStartupRegistrar(), serialPortNames: ["COM5"]);
            var dialog = new SettingsDialog(viewModel);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);
            var opened = CaptureAndCloseEspDisplayWindows();

            Assert.IsType<CheckBox>(dialog.FindName("EspDisplayCheckBox")).IsChecked = true;
            Assert.False(session.Current.EspDisplayEnabled);

            Click(Assert.IsType<Button>(dialog.FindName("EspDisplayViewStyleButton")));
            dialog.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);

            var espWindow = Assert.Single(opened);
            var note = Assert.IsAssignableFrom<UIElement>(espWindow.FindName("EspDisplayOffNote"));
            Assert.Equal(Visibility.Collapsed, note.Visibility);
        });
    }

    [Fact]
    public async Task FailedSave_ShowsTheErrorTextInTheWindow_AndStaysOpen()
    {
        // F3/item 6: the realized window shows SaveErrorText with "Could not save: <message>" and stays open.
        await WpfTestHost.RunAsync(async () =>
        {
            var (session, store) = CreateSession(Initial(), autoRelease: false);
            store.FailOnSave = new IOException("disk full");
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            var save = vm.OkAsync();
            await store.SaveStarted.Task;
            store.ReleaseSource.TrySetResult();
            await save;

            var text = Assert.IsType<TextBlock>(window.FindName("SaveErrorText"));
            Assert.Equal(Visibility.Visible, text.Visibility);
            Assert.Equal("Could not save: disk full", text.Text);
            Assert.True(window.IsVisible);
        });
    }

    [Fact]
    public async Task ApplyButton_SavesAndTheWindowStaysOpen()
    {
        // F3/item 4: the realized Apply button saves the choices and keeps the window open.
        await WpfTestHost.RunAsync(async () =>
        {
            var (session, store) = CreateSession(Initial());
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);
            vm.Style = "bar";

            Click(Assert.IsType<Button>(window.FindName("ApplyButton")));
            await WaitUntilAsync(() => store.SavedSettings.Count == 1);

            Assert.Equal("bar", Assert.Single(store.SavedSettings).EspDisplayStyle);
            Assert.True(window.IsVisible);
        });
    }

    [Fact]
    public async Task OkButton_SavesAndClosesTheWindow()
    {
        // F3/item 4: the realized OK button saves the choices and closes the window.
        await WpfTestHost.RunAsync(async () =>
        {
            var (session, store) = CreateSession(Initial());
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);
            vm.View = "quota";

            Click(Assert.IsType<Button>(window.FindName("OkButton")));
            await WaitUntilAsync(() => !window.IsVisible);

            Assert.Equal("quota", Assert.Single(store.SavedSettings).EspDisplayView);
            Assert.False(window.IsVisible);
        });
    }

    [Fact]
    public async Task CancelButton_ClosesTheWindow_AndSavesNothing()
    {
        // F3/item 4: the realized Cancel button closes the window without saving.
        await WpfTestHost.RunAsync(async () =>
        {
            var (session, store) = CreateSession(Initial());
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);
            vm.View = "service";

            Click(Assert.IsType<Button>(window.FindName("CancelButton")));
            await WaitUntilAsync(() => !window.IsVisible);

            Assert.Empty(store.SavedSettings);
            Assert.False(window.IsVisible);
        });
    }

    [Fact]
    public async Task Close_WhileSaving_IsRefused_AndTheWindowStaysOpen()
    {
        // F3/item 5: while a save is in flight, closing the window is cancelled; it closes once the save ends.
        await WpfTestHost.RunAsync(async () =>
        {
            var (session, store) = CreateSession(Initial(), autoRelease: false);
            var vm = new EspDisplayViewModel(session);
            var window = new EspDisplayWindow(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(window);

            var save = vm.ApplyAsync();
            await store.SaveStarted.Task;

            window.Close();
            Assert.True(window.IsVisible);

            store.ReleaseSource.TrySetResult();
            await save;
            Assert.False(vm.IsSaving);
        });
    }

    [Fact]
    public void SettingsDialogButton_IsLabelled_AndOpensAModalWindow()
    {
        // P6/F3/item 8: the button reads "View and style…"; the window opens modally (the click has not returned yet).
        WpfTestHost.Run(() =>
        {
            var (session, _) = CreateSession(Initial());
            var viewModel = new SettingsViewModel(session, new NoStartupRegistrar(), serialPortNames: ["COM5"]);
            var dialog = new SettingsDialog(viewModel);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);

            var button = Assert.IsType<Button>(dialog.FindName("EspDisplayViewStyleButton"));
            Assert.Equal("View and style\u2026", button.Content as string);

            var opened = new List<EspDisplayWindow>();
            var clickReturned = false;
            bool? openedWhileClickPending = null;
            Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
            {
                // Only the window owned by this dialog: other test windows may still be open in the application.
                foreach (var espWindow in System.Windows.Application.Current.Windows.OfType<EspDisplayWindow>().Where(w => w.Owner == dialog).ToList())
                {
                    opened.Add(espWindow);
                    openedWhileClickPending = !clickReturned;
                    espWindow.Close();
                }
            }), DispatcherPriority.Background);

            Click(button);
            clickReturned = true;
            dialog.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);

            Assert.Single(opened);
            Assert.True(openedWhileClickPending);
        });
    }

    /// <summary>Lets the dispatcher run (async continuations included) until the condition holds or 5 s pass.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }
    }

    [Fact]
    public void SettingsDialogButton_OpensTheWindow_OwnedByTheSettingsDialog()
    {
        // P6: the link-style button "View and style…" in the ESP32 group opens the window with the dialog as owner.
        WpfTestHost.Run(() =>
        {
            var initial = Initial();
            var (session, _) = CreateSession(initial);
            var viewModel = new SettingsViewModel(session, new NoStartupRegistrar(), serialPortNames: ["COM5"]);
            var dialog = new SettingsDialog(viewModel);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);
            var opened = CaptureAndCloseEspDisplayWindows();

            Click(Assert.IsType<Button>(dialog.FindName("EspDisplayViewStyleButton")));
            dialog.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);

            var espWindow = Assert.Single(opened);
            Assert.Same(dialog, espWindow.Owner);
        });
    }

    // ---- helpers for the opening tests ----

    /// <summary>
    /// Queues a close for every <see cref="EspDisplayWindow"/> that opens. A modal ShowDialog pumps the queue, so the
    /// window closes and the click returns; the returned list holds the windows that were opened.
    /// </summary>
    private static List<EspDisplayWindow> CaptureAndCloseEspDisplayWindows()
    {
        var opened = new List<EspDisplayWindow>();
        Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
        {
            foreach (var espWindow in System.Windows.Application.Current.Windows.OfType<EspDisplayWindow>().ToList())
            {
                opened.Add(espWindow);
                espWindow.Close();
            }
        }), DispatcherPriority.Background);

        return opened;
    }

    private static (MainWindow Window, LatestRefreshCoordinator Coordinator, SettingsSession Session) CreateMainWindow()
    {
        var coordinator = new LatestRefreshCoordinator(new RefreshProvidersUseCase([]));
        var initial = Initial();
        var store = new BlockingSettingsStore(initial);
        var session = new SettingsSession(store, initial);
        var viewModel = new MainWindowViewModel(coordinator, session);

        var window = new MainWindow(viewModel, session)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -32000,
            Top = -32000,
            ShowInTaskbar = false,
            ShowActivated = false,
        };

        return (window, coordinator, session);
    }

    private static void CloseMainWindow(MainWindow window, LatestRefreshCoordinator coordinator)
    {
        window.Close();
        window.RequestExplicitExit();
        _ = coordinator.DisposeAsync();
    }

    private sealed class NoStartupRegistrar : IStartupRegistrar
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
