using System.Runtime.Versioning;
using Windows.ApplicationModel;

namespace AIMonitor.Infrastructure.Windows;

/// <summary>WinRT adapter over the manifest's <c>StartupTask</c>; not unit-tested (needs package identity).</summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class WinRtStartupTaskHandle : IStartupTaskHandle
{
    private readonly string _taskId;

    public WinRtStartupTaskHandle(string taskId = PackagedStartupRegistrar.StartupTaskId)
    {
        _taskId = taskId;
    }

    public async Task<PackagedStartupState> GetStateAsync() =>
        Map((await StartupTask.GetAsync(_taskId)).State);

    public async Task<PackagedStartupState> RequestEnableAsync() =>
        Map(await (await StartupTask.GetAsync(_taskId)).RequestEnableAsync());

    public void Disable() => StartupTask.GetAsync(_taskId).AsTask().GetAwaiter().GetResult().Disable();

    private static PackagedStartupState Map(StartupTaskState state) => state switch
    {
        StartupTaskState.Enabled => PackagedStartupState.Enabled,
        StartupTaskState.EnabledByPolicy => PackagedStartupState.EnabledByPolicy,
        StartupTaskState.DisabledByUser => PackagedStartupState.DisabledByUser,
        StartupTaskState.DisabledByPolicy => PackagedStartupState.DisabledByPolicy,
        _ => PackagedStartupState.Disabled,
    };
}
