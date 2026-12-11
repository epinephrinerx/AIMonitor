using System.ComponentModel;
using AIMonitor.Application.Settings;
using AIMonitor.Application.Windows;
using AIMonitor.Presentation.Wpf.ViewModels;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>R-031 S5 / R1 / R3 / R6: the connection choice and the bridge port in the settings dialog's view model.</summary>
[Collection("Wpf")]
public sealed class SettingsViewModelBridgeTests
{
    private const string PortError = "Enter a number from 1 to 65535.";

    private static (SettingsViewModel Vm, SettingsSession Session, StoreFake Store, List<AppSettings> Previews) Create(
        AppSettings? initial = null)
    {
        initial ??= new AppSettings();
        var store = new StoreFake(initial);
        var session = new SettingsSession(store, initial);
        var previews = new List<AppSettings>();
        var vm = new SettingsViewModel(session, new RegistrarFake(), previews.Add, serialPortNames: ["COM3", "COM5"]);
        return (vm, session, store, previews);
    }

    private static List<string> Watch(SettingsViewModel vm)
    {
        var raised = new List<string>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName!);
        return raised;
    }

    [Fact]
    public void Initial_DefaultsAreComAnd7782_WithoutError()
    {
        var (vm, _, _, _) = Create();

        Assert.False(vm.EspDisplayUsesBridge);
        Assert.True(vm.EspDisplayUsesCom);
        Assert.Equal("7782", vm.EspBridgePortText);
        Assert.Equal("", vm.EspBridgePortError);
        Assert.False(vm.HasBridgePortError);
        Assert.False(vm.IsComPortEnabled);
        Assert.False(vm.IsBridgePortEnabled);
        Assert.True(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void Initial_ValuesComeFromTheEntrySettings()
    {
        var (vm, _, _, _) = Create(new AppSettings
        {
            EspDisplayEnabled = true,
            EspDisplayConnection = "bridge",
            EspBridgePort = 9001
        });

        Assert.True(vm.EspDisplayUsesBridge);
        Assert.False(vm.EspDisplayUsesCom);
        Assert.Equal("9001", vm.EspBridgePortText);
        Assert.False(vm.IsComPortEnabled);
        Assert.True(vm.IsBridgePortEnabled);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, true)]
    public void EnableRules_FollowTheCheckBoxAndTheRadio(bool enabled, bool bridge, bool comEnabled, bool bridgeEnabled)
    {
        var (vm, _, _, _) = Create();

        vm.EspDisplayEnabled = enabled;
        vm.EspDisplayUsesBridge = bridge;

        Assert.Equal(comEnabled, vm.IsComPortEnabled);
        Assert.Equal(bridgeEnabled, vm.IsBridgePortEnabled);
    }

    [Fact]
    public void EspDisplayUsesCom_MirrorsUsesBridge_AndRaisesBothNames()
    {
        var (vm, _, _, _) = Create();
        var raised = Watch(vm);

        vm.EspDisplayUsesCom = false;

        Assert.True(vm.EspDisplayUsesBridge);
        Assert.False(vm.EspDisplayUsesCom);
        Assert.Contains(nameof(SettingsViewModel.EspDisplayUsesBridge), raised);
        Assert.Contains(nameof(SettingsViewModel.EspDisplayUsesCom), raised);

        raised.Clear();
        vm.EspDisplayUsesCom = true;

        Assert.False(vm.EspDisplayUsesBridge);
        Assert.Contains(nameof(SettingsViewModel.EspDisplayUsesBridge), raised);
        Assert.Contains(nameof(SettingsViewModel.EspDisplayUsesCom), raised);
    }

    [Fact]
    public void ChangingTheRadio_RaisesEveryDependentProperty_WhenItsValueChanges()
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayEnabled = true });
        var raised = Watch(vm);

        vm.EspDisplayUsesBridge = true;

        Assert.Contains(nameof(SettingsViewModel.EspDisplayUsesBridge), raised);
        Assert.Contains(nameof(SettingsViewModel.EspDisplayUsesCom), raised);
        Assert.Contains(nameof(SettingsViewModel.IsComPortEnabled), raised);
        Assert.Contains(nameof(SettingsViewModel.IsBridgePortEnabled), raised);
    }

    [Fact]
    public void ChangingTheCheckBox_InComMode_RaisesIsComPortEnabled()
    {
        var (vm, _, _, _) = Create();
        var raised = Watch(vm);

        vm.EspDisplayEnabled = true;

        Assert.Contains(nameof(SettingsViewModel.IsComPortEnabled), raised);
    }

    [Fact]
    public void ChangingTheCheckBox_InBridgeMode_RaisesIsBridgePortEnabled()
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayConnection = "bridge" });
        var raised = Watch(vm);

        vm.EspDisplayEnabled = true;

        Assert.Contains(nameof(SettingsViewModel.IsBridgePortEnabled), raised);
    }

    [Fact]
    public void TogglingTheCheckBox_InBridgeModeWithInvalidText_RaisesHasBridgePortError()
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayConnection = "bridge" });
        vm.EspBridgePortText = "abc";
        Assert.False(vm.HasBridgePortError);
        var raised = Watch(vm);

        vm.EspDisplayEnabled = true;
        Assert.True(vm.HasBridgePortError);
        Assert.Contains(nameof(SettingsViewModel.HasBridgePortError), raised);

        raised.Clear();
        vm.EspDisplayEnabled = false;
        Assert.False(vm.HasBridgePortError);
        Assert.Contains(nameof(SettingsViewModel.HasBridgePortError), raised);
    }

    [Fact]
    public void ChangingThePortText_RaisesTextErrorAndHasError()
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "bridge" });
        var raised = Watch(vm);

        vm.EspBridgePortText = "abc";

        Assert.Contains(nameof(SettingsViewModel.EspBridgePortText), raised);
        Assert.Contains(nameof(SettingsViewModel.EspBridgePortError), raised);
        Assert.Contains(nameof(SettingsViewModel.HasBridgePortError), raised);
    }

    [Fact]
    public void ChangingTheRadioWithAnInvalidText_RaisesHasBridgePortError()
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayEnabled = true });
        vm.EspBridgePortText = "abc";
        Assert.False(vm.HasBridgePortError);
        var raised = Watch(vm);

        vm.EspDisplayUsesBridge = true;

        Assert.True(vm.HasBridgePortError);
        Assert.Contains(nameof(SettingsViewModel.HasBridgePortError), raised);
    }

    [Theory]
    [InlineData("7782", "")]
    [InlineData("07782", "")]
    [InlineData(" 80 ", "")]
    [InlineData("1", "")]
    [InlineData("65535", "")]
    [InlineData("", PortError)]
    [InlineData("   ", PortError)]
    [InlineData("0", PortError)]
    [InlineData("65536", PortError)]
    [InlineData("+80", PortError)]
    [InlineData("80a", PortError)]
    [InlineData("8 0", PortError)]
    [InlineData("123456", PortError)]
    public void PortText_IsValidatedOnEveryChange(string text, string expectedError)
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "bridge" });

        vm.EspBridgePortText = text;

        Assert.Equal(expectedError, vm.EspBridgePortError);
        Assert.Equal(expectedError.Length > 0, vm.HasBridgePortError);
        Assert.Equal(expectedError.Length == 0, vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void NullPortText_IsTreatedAsEmpty()
    {
        var (vm, _, _, _) = Create(new AppSettings { EspDisplayEnabled = true, EspDisplayConnection = "bridge" });

        vm.EspBridgePortText = null!;

        Assert.Equal("", vm.EspBridgePortText);
        Assert.Equal(PortError, vm.EspBridgePortError);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void InvalidText_KeepsTheErrorText_ButNeitherHasErrorNorBlocksSave_WhileTheBoxIsDisabled(bool enabled, bool bridge)
    {
        var (vm, _, _, _) = Create();
        vm.EspDisplayEnabled = enabled;
        vm.EspDisplayUsesBridge = bridge;

        vm.EspBridgePortText = "abc";

        Assert.Equal(PortError, vm.EspBridgePortError);
        Assert.False(vm.HasBridgePortError);
        Assert.True(vm.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void InvalidText_BlocksSaveOnlyWhileTheBridgeBoxIsEnabled_AndRaisesCanExecuteChanged()
    {
        var (vm, _, _, _) = Create();
        var changed = 0;
        vm.SaveCommand.CanExecuteChanged += (_, _) => changed++;
        vm.EspBridgePortText = "abc";
        Assert.True(vm.SaveCommand.CanExecute(null));

        vm.EspDisplayEnabled = true; // COM mode: still not blocked
        Assert.True(vm.SaveCommand.CanExecute(null));

        var before = changed;
        vm.EspDisplayUsesBridge = true;
        Assert.False(vm.SaveCommand.CanExecute(null));
        Assert.True(changed > before);

        before = changed;
        vm.EspBridgePortText = "7782";
        Assert.True(vm.SaveCommand.CanExecute(null));
        Assert.True(changed > before);

        before = changed;
        vm.EspBridgePortText = "x";
        Assert.False(vm.SaveCommand.CanExecute(null));
        Assert.True(changed > before);

        before = changed;
        vm.EspDisplayUsesBridge = false;
        Assert.True(vm.SaveCommand.CanExecute(null));
        Assert.True(changed > before);

        before = changed;
        vm.EspDisplayUsesBridge = true;
        Assert.False(vm.SaveCommand.CanExecute(null));
        Assert.True(changed > before);

        before = changed;
        vm.EspDisplayEnabled = false;
        Assert.True(vm.SaveCommand.CanExecute(null));
        Assert.True(changed > before);
    }

    [Fact]
    public void EspProperties_DoNotCallTheLivePreview()
    {
        var (vm, _, _, previews) = Create();
        var before = previews.Count;

        vm.EspDisplayEnabled = true;
        vm.EspDisplayUsesBridge = true;
        vm.EspDisplayUsesCom = true;
        vm.EspBridgePortText = "9000";

        Assert.Equal(before, previews.Count);
    }

    [Fact]
    public async Task Save_InBridgeMode_WritesConnectionAndParsedPort()
    {
        var (vm, session, store, _) = Create(new AppSettings { EspDisplayEnabled = true });
        vm.EspDisplayUsesBridge = true;
        vm.EspBridgePortText = " 09001 ";

        await vm.SaveAsync();

        Assert.Equal("bridge", store.SavedSettings!.EspDisplayConnection);
        Assert.Equal(9001, store.SavedSettings.EspBridgePort);
        Assert.Equal("bridge", session.Current.EspDisplayConnection);
        Assert.Equal(9001, session.Current.EspBridgePort);
    }

    [Fact]
    public async Task Save_InComMode_WritesCom_AndKeepsTheEntryBridgePortWhenTheTextIsInvalid()
    {
        var (vm, _, store, _) = Create(new AppSettings
        {
            EspDisplayEnabled = true,
            EspDisplayConnection = "bridge",
            EspBridgePort = 9001
        });
        vm.EspBridgePortText = "abc";
        vm.EspDisplayUsesBridge = false;

        await vm.SaveAsync();

        Assert.Equal("com", store.SavedSettings!.EspDisplayConnection);
        Assert.Equal(9001, store.SavedSettings.EspBridgePort);
    }

    [Fact]
    public async Task Save_WhileTheDisplayIsOffWithBridgeChosen_KeepsTheEntryPortOnInvalidText()
    {
        var (vm, _, store, _) = Create(new AppSettings
        {
            EspDisplayEnabled = false,
            EspDisplayConnection = "bridge",
            EspBridgePort = 8123
        });
        vm.EspBridgePortText = "99999";

        await vm.SaveAsync();

        Assert.Equal("bridge", store.SavedSettings!.EspDisplayConnection);
        Assert.Equal(8123, store.SavedSettings.EspBridgePort);
    }

    [Fact]
    public async Task Save_BridgeChoice_LeavesTheSavedComPortUnchanged()
    {
        var (vm, _, store, _) = Create(new AppSettings { EspDisplayEnabled = true, EspDisplayPort = "COM5" });

        vm.EspDisplayUsesBridge = true;
        vm.EspBridgePortText = "9000";
        await vm.SaveAsync();

        Assert.Equal("COM5", store.SavedSettings!.EspDisplayPort);
        Assert.Equal("tcp:9000", store.SavedSettings.EspDisplayFeedPort());
    }

    [Fact]
    public async Task Save_ComChoice_StillSavesTheSelectedComPort()
    {
        var (vm, _, store, _) = Create(new AppSettings { EspDisplayEnabled = true });

        vm.SelectedDisplayPort = vm.DisplayPortOptions.Single(o => o.Value == "COM3");
        await vm.SaveAsync();

        Assert.Equal("COM3", store.SavedSettings!.EspDisplayPort);
        Assert.Equal("com", store.SavedSettings.EspDisplayConnection);
    }

    [Fact]
    public async Task Cancel_RestoresNothingNew_AndSavesNothing()
    {
        var (vm, session, store, _) = Create(new AppSettings { EspDisplayEnabled = true });

        vm.EspDisplayUsesBridge = true;
        vm.EspBridgePortText = "9000";
        vm.Cancel();
        await session.FlushAsync();

        Assert.Null(store.SavedSettings);
        Assert.Equal("com", session.Current.EspDisplayConnection);
        Assert.Equal(7782, session.Current.EspBridgePort);
    }

    private sealed class StoreFake(AppSettings initial) : ISettingsStore
    {
        public bool Exists => true;

        public AppSettings? SavedSettings { get; private set; }

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(initial);

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            SavedSettings = settings;
            return Task.CompletedTask;
        }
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
