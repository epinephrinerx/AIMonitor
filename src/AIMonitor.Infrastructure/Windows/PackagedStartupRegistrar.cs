using System.Runtime.Versioning;
using AIMonitor.Application.Windows;

namespace AIMonitor.Infrastructure.Windows;

/// <summary>Mirror of the WinRT <c>StartupTaskState</c> so the mapping can be tested without WinRT.</summary>
public enum PackagedStartupState
{
    Disabled,
    DisabledByUser,
    Enabled,
    DisabledByPolicy,
    EnabledByPolicy,
}

/// <summary>The three calls the registrar needs from the manifest's start-up task.</summary>
public interface IStartupTaskHandle
{
    Task<PackagedStartupState> GetStateAsync();

    Task<PackagedStartupState> RequestEnableAsync();

    void Disable();
}

/// <summary>
/// Start with Windows for the Microsoft Store (MSIX) copy (R-030, S3): the manifest's start-up task
/// <see cref="StartupTaskId"/> instead of the HKCU Run value. The manifest owns the command, so the path and
/// arguments passed to <see cref="Register"/> are ignored.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class PackagedStartupRegistrar : IStartupRegistrar
{
    public const string StartupTaskId = "AIMonitorStartup";

    private const string BlockedMessage = "Windows blocked start-up for AIMonitor. Turn it on in Settings › Apps › Startup.";

    private readonly IStartupTaskHandle _task;

    public PackagedStartupRegistrar(IStartupTaskHandle task)
    {
        _task = task ?? throw new ArgumentNullException(nameof(task));
    }

    public bool IsRegistered() => GetRegistrationState() ?? false;

    public bool? GetRegistrationState()
    {
        try
        {
            return IsEnabled(Run(() => _task.GetStateAsync()));
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Register(string executablePath, string arguments = "")
    {
        PackagedStartupState state;
        try
        {
            state = Run(() => _task.RequestEnableAsync());
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(BlockedMessage, ex);
        }

        if (!IsEnabled(state))
        {
            throw new InvalidOperationException(BlockedMessage);
        }
    }

    public void Unregister()
    {
        PackagedStartupState state;
        try
        {
            state = Run(async () =>
            {
                _task.Disable();
                return await _task.GetStateAsync().ConfigureAwait(false);
            });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Windows could not turn off start-up for AIMonitor.", ex);
        }

        if (IsEnabled(state))
        {
            throw new InvalidOperationException("Start-up for AIMonitor is set by your organisation and cannot be turned off here.");
        }
    }

    private static bool IsEnabled(PackagedStartupState state) =>
        state is PackagedStartupState.Enabled or PackagedStartupState.EnabledByPolicy;

    // Every WinRT call runs on a pool thread so the UI thread never waits on the operation itself.
    private static T Run<T>(Func<Task<T>> call) => Task.Run(call).GetAwaiter().GetResult();
}
