using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Presentation.Wpf;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>R-031 S5 / R1 / R3 / R6: the ESP32 group of the settings dialog has the Bridge controls and bindings.</summary>
[Collection("Wpf")]
public sealed class SettingsDialogBridgeXamlTests
{
    private const string BridgeHintText =
        "AIMonitor connects only to 127.0.0.1 (this PC). Start CenterMonitor Bridge first; AIMonitor retries every 3 seconds.";

    private static void WithDialog(AppSettings initial, Action<SettingsDialog, SettingsViewModel> check)
    {
        WpfTestHost.Run(() =>
        {
            var store = new StoreFake(initial);
            using var session = new SettingsSession(store, initial);
            var vm = new SettingsViewModel(session, new RegistrarFake(), _ => { }, serialPortNames: ["COM3"]);
            var dialog = new SettingsDialog(vm);
            using var offscreen = WpfTestHost.ShowOffscreen(dialog);
            check(dialog, vm);
        });
    }

    private static T Find<T>(SettingsDialog dialog, string name) where T : class
    {
        var element = dialog.FindName(name) as T;
        Assert.NotNull(element);
        return element!;
    }

    private static string? BindingPath(DependencyObject target, DependencyProperty property) =>
        BindingOperations.GetBinding(target, property)?.Path.Path;

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var nested in Descendants(child))
            {
                yield return nested;
            }
        }
    }

    [Fact]
    public void Checkbox_TextSaysEspDisplayWithoutUsb()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
            Assert.Equal("Send quota to an ESP32 display", Find<CheckBox>(dialog, "EspDisplayCheckBox").Content));
    }

    [Fact]
    public void Radios_HaveTheTextsGroupAndBindings()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
        {
            var com = Find<RadioButton>(dialog, "EspConnectionComRadio");
            var bridge = Find<RadioButton>(dialog, "EspConnectionBridgeRadio");

            Assert.Equal("USB serial port", com.Content);
            Assert.Equal("CenterMonitor Bridge (TCP on this PC)", bridge.Content);
            Assert.True(string.IsNullOrEmpty(com.GroupName));
            Assert.True(string.IsNullOrEmpty(bridge.GroupName));
            Assert.NotNull(com.Parent);
            Assert.Same(com.Parent, bridge.Parent);
            Assert.Equal("EspDisplayUsesCom", BindingPath(com, ToggleButton.IsCheckedProperty));
            Assert.Equal("EspDisplayUsesBridge", BindingPath(bridge, ToggleButton.IsCheckedProperty));
            Assert.Equal("EspDisplayEnabled", BindingPath(com, UIElement.IsEnabledProperty));
            Assert.Equal("EspDisplayEnabled", BindingPath(bridge, UIElement.IsEnabledProperty));
            Assert.Null(BindingOperations.GetBinding(com, ToggleButton.IsCheckedProperty)?.Converter);
            Assert.Null(BindingOperations.GetBinding(bridge, ToggleButton.IsCheckedProperty)?.Converter);
        });
    }

    [Fact]
    public void PortComboBox_IsEnabledByIsComPortEnabled()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
            Assert.Equal("IsComPortEnabled", BindingPath(Find<ComboBox>(dialog, "EspDisplayPortComboBox"), UIElement.IsEnabledProperty)));
    }

    [Fact]
    public void BridgePortTextBox_HasMaxLengthWidthAndBindings()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
        {
            var box = Find<TextBox>(dialog, "EspBridgePortTextBox");

            Assert.Equal(5, box.MaxLength);
            Assert.Equal(90, box.Width);
            var text = BindingOperations.GetBinding(box, TextBox.TextProperty)!;
            Assert.Equal("EspBridgePortText", text.Path.Path);
            Assert.Equal(UpdateSourceTrigger.PropertyChanged, text.UpdateSourceTrigger);
            Assert.Equal("IsBridgePortEnabled", BindingPath(box, UIElement.IsEnabledProperty));
        });
    }

    [Fact]
    public void BridgePortError_IsBoundToTheErrorText()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
            Assert.Equal("EspBridgePortError", BindingPath(Find<TextBlock>(dialog, "EspBridgePortError"), TextBlock.TextProperty)));
    }

    [Fact]
    public void BridgePortError_IsVisibleOnlyWhileHasBridgePortError()
    {
        WithDialog(new AppSettings { EspDisplayEnabled = true }, (dialog, vm) =>
        {
            var error = Find<TextBlock>(dialog, "EspBridgePortError");
            Assert.Equal(Visibility.Collapsed, error.Visibility);

            vm.EspDisplayUsesBridge = true;
            vm.EspBridgePortText = "abc";
            Assert.Equal(Visibility.Visible, error.Visibility);
            Assert.Equal("Enter a number from 1 to 65535.", error.Text);

            vm.EspBridgePortText = "7782";
            Assert.Equal(Visibility.Collapsed, error.Visibility);

            vm.EspBridgePortText = "abc";
            vm.EspDisplayUsesBridge = false;
            Assert.Equal(Visibility.Collapsed, error.Visibility);
        });
    }

    [Fact]
    public void BridgePortError_TogglesWithTheCheckBox_InBridgeModeWithInvalidText()
    {
        WithDialog(
            new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "bridge" },
            (dialog, vm) =>
            {
                var error = Find<TextBlock>(dialog, "EspBridgePortError");
                vm.EspBridgePortText = "abc";
                Assert.Equal(Visibility.Visible, error.Visibility);

                vm.EspDisplayEnabled = false;
                Assert.Equal(Visibility.Collapsed, error.Visibility);

                vm.EspDisplayEnabled = true;
                Assert.Equal(Visibility.Visible, error.Visibility);
            });
    }

    [Fact]
    public void BridgeHint_HasTheTextAndIsVisibleExactlyWhenTheBridgeIsChosen()
    {
        WithDialog(new AppSettings(), (dialog, vm) =>
        {
            var hint = Find<TextBlock>(dialog, "EspBridgeHint");
            Assert.Equal(BridgeHintText, hint.Text);
            Assert.Equal(Visibility.Collapsed, hint.Visibility);

            vm.EspDisplayUsesBridge = true;
            Assert.Equal(Visibility.Visible, hint.Visibility);

            vm.EspDisplayUsesBridge = false;
            Assert.Equal(Visibility.Collapsed, hint.Visibility);
        });
    }

    [Fact]
    public void ConnectionAndBridgePortLabels_AreFieldLabelTextBlocks()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
        {
            var group = Find<Border>(dialog, "EspDisplayGroup");
            var fieldLabel = dialog.FindResource("FieldLabel");
            var texts = Descendants(group).OfType<TextBlock>().ToList();

            foreach (var label in new[] { "Connection", "Bridge port" })
            {
                var block = Assert.Single(texts, t => t.Text == label);
                Assert.Same(fieldLabel, block.Style);
            }
        });
    }

    [Fact]
    public void EspGroup_ControlsAreInTheSpecifiedOrder()
    {
        WithDialog(new AppSettings(), (dialog, _) =>
        {
            var group = Find<Border>(dialog, "EspDisplayGroup");
            var wanted = new HashSet<string>
            {
                "EspDisplayCheckBox", "Connection", "EspConnectionComRadio", "EspConnectionBridgeRadio", "Port",
                "EspDisplayPortComboBox", "Bridge port", "EspBridgePortTextBox", "EspBridgePortError",
                "EspDisplayViewStyleButton", "EspBridgeHint"
            };
            var order = Descendants(group)
                .Select(d => d is TextBlock { Name: "" } tb ? tb.Text : (d as FrameworkElement)?.Name)
                .Where(n => n is not null && wanted.Contains(n))
                .ToList();

            Assert.Equal(
                [
                    "EspDisplayCheckBox", "Connection", "EspConnectionComRadio", "EspConnectionBridgeRadio", "Port",
                    "EspDisplayPortComboBox", "Bridge port", "EspBridgePortTextBox", "EspBridgePortError",
                    "EspDisplayViewStyleButton", "EspBridgeHint"
                ],
                order);
        });
    }

    [Fact]
    public void RadiosAndTextBox_FollowTheViewModel()
    {
        WithDialog(new AppSettings { EspDisplayEnabled = true }, (dialog, vm) =>
        {
            var com = Find<RadioButton>(dialog, "EspConnectionComRadio");
            var bridge = Find<RadioButton>(dialog, "EspConnectionBridgeRadio");
            var combo = Find<ComboBox>(dialog, "EspDisplayPortComboBox");
            var box = Find<TextBox>(dialog, "EspBridgePortTextBox");

            Assert.True(com.IsChecked);
            Assert.False(bridge.IsChecked);
            Assert.True(combo.IsEnabled);
            Assert.False(box.IsEnabled);

            vm.EspDisplayUsesBridge = true;

            Assert.False(com.IsChecked);
            Assert.True(bridge.IsChecked);
            Assert.False(combo.IsEnabled);
            Assert.True(box.IsEnabled);

            com.IsChecked = true;
            Assert.False(vm.EspDisplayUsesBridge);
        });
    }

    [Fact]
    public void SecondDialog_InComMode_IsNotAffectedByAClosedDialogInBridgeMode()
    {
        // R11: no GroupName, so a closed (not yet collected) dialog cannot uncheck radios in the next dialog.
        // The race needs a layout request still pending when dialog 1 closes: dialog 2's Show then runs that layout pass
        // (and dialog 2's bindings) while its window exists but has no root visual yet, the same moment at which the
        // closed dialog 1 also has no root, so GroupName treats both as one group.
        WpfTestHost.Run(() =>
        {
            var firstSettings = new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "bridge" };
            using var firstSession = new SettingsSession(new StoreFake(firstSettings), firstSettings);
            var firstVm = new SettingsViewModel(firstSession, new RegistrarFake(), _ => { }, serialPortNames: ["COM3"]);
            var first = new SettingsDialog(firstVm);
            using (WpfTestHost.ShowOffscreen(first))
            {
                Assert.True(firstVm.EspDisplayUsesBridge);
                first.InvalidateMeasure();
            }

            var secondSettings = new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "com" };
            using var secondSession = new SettingsSession(new StoreFake(secondSettings), secondSettings);
            var secondVm = new SettingsViewModel(secondSession, new RegistrarFake(), _ => { }, serialPortNames: ["COM3"]);
            var second = new SettingsDialog(secondVm);
            try
            {
                using (WpfTestHost.ShowOffscreen(second))
                {
                    Assert.True(Find<RadioButton>(second, "EspConnectionComRadio").IsChecked);
                    Assert.False(Find<RadioButton>(second, "EspConnectionBridgeRadio").IsChecked);
                    Assert.False(secondVm.EspDisplayUsesBridge);
                    Assert.True(secondVm.EspDisplayUsesCom);
                    Assert.True(Find<RadioButton>(first, "EspConnectionBridgeRadio").IsChecked);
                    Assert.False(Find<RadioButton>(first, "EspConnectionComRadio").IsChecked);
                }
            }
            finally
            {
                second.Close();
            }

            Assert.True(firstVm.EspDisplayUsesBridge);
            Assert.False(secondVm.EspDisplayUsesBridge);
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
