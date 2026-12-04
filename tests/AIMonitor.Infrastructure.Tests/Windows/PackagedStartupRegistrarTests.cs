using System.Runtime.InteropServices;
using AIMonitor.Application.Windows;
using AIMonitor.Infrastructure.Windows;

namespace AIMonitor.Infrastructure.Tests.Windows;

/// <summary>
/// R-030 S3, G5, G6, G9, G15, G16, G21: Packaged startup registration through an injected IStartupTaskHandle.
/// Expected values come from Docs/SPEC_R030.md only.
/// </summary>
public sealed class PackagedStartupRegistrarTests
{
    private const string BlockedMessage =
        "Windows blocked start-up for AIMonitor. Turn it on in Settings › Apps › Startup.";

    private const string DisableFailedMessage =
        "Windows could not turn off start-up for AIMonitor.";

    private const string DisabledByPolicyMessage =
        "Start-up for AIMonitor is set by your organisation and cannot be turned off here.";

    [Fact]
    public void StartupTaskId_MatchesManifestConstant()
    {
        Assert.Equal("AIMonitorStartup", PackagedStartupRegistrar.StartupTaskId);
    }

    [Fact]
    public void ImplementsIStartupRegistrar()
    {
        IStartupRegistrar registrar = new PackagedStartupRegistrar(new FakeStartupTaskHandle());

        Assert.IsAssignableFrom<IStartupRegistrar>(registrar);
    }

    [Theory]
    [InlineData(PackagedStartupState.Enabled, true)]
    [InlineData(PackagedStartupState.EnabledByPolicy, true)]
    [InlineData(PackagedStartupState.Disabled, false)]
    [InlineData(PackagedStartupState.DisabledByUser, false)]
    [InlineData(PackagedStartupState.DisabledByPolicy, false)]
    public void GetRegistrationState_MapsAllFiveStartupStates(PackagedStartupState state, bool expected)
    {
        var registrar = new PackagedStartupRegistrar(new FakeStartupTaskHandle { State = state });

        Assert.Equal(expected, registrar.GetRegistrationState());
    }

    [Fact]
    public void GetRegistrationState_WhenHandleThrows_ReturnsNull()
    {
        var registrar = new PackagedStartupRegistrar(new FakeStartupTaskHandle
        {
            GetStateException = new COMException("WinRT unavailable"),
        });

        Assert.Null(registrar.GetRegistrationState());
    }

    [Theory]
    [InlineData(PackagedStartupState.Enabled, true)]
    [InlineData(PackagedStartupState.EnabledByPolicy, true)]
    [InlineData(PackagedStartupState.Disabled, false)]
    [InlineData(PackagedStartupState.DisabledByUser, false)]
    [InlineData(PackagedStartupState.DisabledByPolicy, false)]
    public void IsRegistered_MapsAllFiveStartupStates(PackagedStartupState state, bool expected)
    {
        var registrar = new PackagedStartupRegistrar(new FakeStartupTaskHandle { State = state });

        Assert.Equal(expected, registrar.IsRegistered());
    }

    [Fact]
    public void IsRegistered_WhenGetRegistrationStateIsNull_ReturnsFalse()
    {
        var registrar = new PackagedStartupRegistrar(new FakeStartupTaskHandle
        {
            GetStateException = new InvalidOperationException("cannot query startup task"),
        });

        Assert.False(registrar.IsRegistered());
    }

    [Theory]
    [InlineData(PackagedStartupState.Enabled)]
    [InlineData(PackagedStartupState.EnabledByPolicy)]
    public void Register_WhenRequestEnableReturnsEnabledState_SucceedsAndIgnoresPathAndArguments(PackagedStartupState result)
    {
        var handle = new FakeStartupTaskHandle { RequestEnableResult = result };
        var registrar = new PackagedStartupRegistrar(handle);

        registrar.Register("", "--ignored");
        registrar.Register(@"C:\NonExistent\AIUsageMonitor.exe", "--tray");

        Assert.Equal(2, handle.RequestEnableCalls);
    }

    [Theory]
    [InlineData(PackagedStartupState.Disabled)]
    [InlineData(PackagedStartupState.DisabledByUser)]
    [InlineData(PackagedStartupState.DisabledByPolicy)]
    public void Register_WhenRequestEnableReturnsNotEnabled_ThrowsExactInvalidOperationException(PackagedStartupState result)
    {
        var handle = new FakeStartupTaskHandle { RequestEnableResult = result };
        var registrar = new PackagedStartupRegistrar(handle);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            registrar.Register(@"C:\Apps\AIUsageMonitor.exe", "--tray"));

        Assert.Equal(BlockedMessage, ex.Message);
        Assert.Equal(1, handle.RequestEnableCalls);
    }

    [Fact]
    public void Register_WhenHandleThrows_ThrowsInvalidOperationWithBlockedMessageAndInnerException()
    {
        var original = new COMException("WinRT failure");
        var handle = new FakeStartupTaskHandle
        {
            RequestEnableException = original,
        };
        var registrar = new PackagedStartupRegistrar(handle);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            registrar.Register(@"C:\Apps\AIUsageMonitor.exe", "--tray"));

        Assert.Equal(BlockedMessage, ex.Message);
        Assert.Same(original, ex.InnerException);
        Assert.Equal(1, handle.RequestEnableCalls);
    }

    [Fact]
    public void Unregister_CallsDisableOnce()
    {
        var handle = new FakeStartupTaskHandle();
        var registrar = new PackagedStartupRegistrar(handle);

        registrar.Unregister();

        Assert.Equal(1, handle.DisableCalls);
    }

    [Fact]
    public void Unregister_WhenHandleThrows_ThrowsInvalidOperationWithDisableMessageAndInnerException()
    {
        var original = new COMException("WinRT failure");
        var handle = new FakeStartupTaskHandle
        {
            DisableException = original,
        };
        var registrar = new PackagedStartupRegistrar(handle);

        var ex = Assert.Throws<InvalidOperationException>(() => registrar.Unregister());

        Assert.Equal(DisableFailedMessage, ex.Message);
        Assert.Same(original, ex.InnerException);
        Assert.Equal(1, handle.DisableCalls);
    }

    [Theory]
    [InlineData(PackagedStartupState.Enabled)]
    [InlineData(PackagedStartupState.EnabledByPolicy)]
    public void Unregister_WhenStateAfterDisableRemainsEnabled_ThrowsExactInvalidOperationException(
        PackagedStartupState remainingState)
    {
        var handle = new FakeStartupTaskHandle
        {
            State = remainingState,
            StateAfterDisable = remainingState,
        };
        var registrar = new PackagedStartupRegistrar(handle);

        var ex = Assert.Throws<InvalidOperationException>(() => registrar.Unregister());

        Assert.Equal(DisabledByPolicyMessage, ex.Message);
        Assert.Equal(1, handle.DisableCalls);
    }

    [Fact]
    public void AllHandleCalls_RunOffCallingSynchronizationContextViaThreadPool()
    {
        var handle = new FakeStartupTaskHandle
        {
            State = PackagedStartupState.Enabled,
            RequestEnableResult = PackagedStartupState.Enabled,
            YieldInsideAsyncMethods = true,
        };
        var registrar = new PackagedStartupRegistrar(handle);

        Exception? threadError = null;
        var completed = false;
        var thread = new Thread(() =>
        {
            var previous = SynchronizationContext.Current;
            var blockingContext = new RejectingSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(blockingContext);
            try
            {
                _ = registrar.GetRegistrationState();
                Assert.True(handle.LastCallOnThreadPool);
                Assert.Null(handle.LastCallSyncContext);

                registrar.Register(@"C:\Apps\AIUsageMonitor.exe", "--tray");
                Assert.True(handle.LastCallOnThreadPool);
                Assert.Null(handle.LastCallSyncContext);

                registrar.Unregister();
                Assert.True(handle.LastCallOnThreadPool);
                Assert.Null(handle.LastCallSyncContext);

                Assert.Equal(0, blockingContext.PostCount);
                completed = true;
            }
            catch (Exception ex)
            {
                threadError = ex;
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        })
        {
            IsBackground = true,
            Name = "PackagedStartupRegistrar_UiThreadSim",
        };

        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(5)), "Handle call blocked or deadlocked the calling thread.");
        if (threadError is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(threadError).Throw();
        }

        Assert.True(completed);
    }

    private sealed class FakeStartupTaskHandle : IStartupTaskHandle
    {
        public PackagedStartupState State { get; set; } = PackagedStartupState.Disabled;
        public PackagedStartupState? StateAfterDisable { get; set; }
        public PackagedStartupState RequestEnableResult { get; set; } = PackagedStartupState.Enabled;
        public Exception? GetStateException { get; set; }
        public Exception? RequestEnableException { get; set; }
        public Exception? DisableException { get; set; }
        public bool YieldInsideAsyncMethods { get; set; }

        public int RequestEnableCalls { get; private set; }
        public int DisableCalls { get; private set; }
        public bool LastCallOnThreadPool { get; private set; }
        public SynchronizationContext? LastCallSyncContext { get; private set; }

        public async Task<PackagedStartupState> GetStateAsync()
        {
            LastCallOnThreadPool = Thread.CurrentThread.IsThreadPoolThread;
            LastCallSyncContext = SynchronizationContext.Current;
            if (YieldInsideAsyncMethods)
            {
                await Task.Delay(1);
            }

            if (GetStateException is not null)
            {
                throw GetStateException;
            }

            return State;
        }

        public async Task<PackagedStartupState> RequestEnableAsync()
        {
            RequestEnableCalls++;
            LastCallOnThreadPool = Thread.CurrentThread.IsThreadPoolThread;
            LastCallSyncContext = SynchronizationContext.Current;
            if (YieldInsideAsyncMethods)
            {
                await Task.Delay(1);
            }

            if (RequestEnableException is not null)
            {
                throw RequestEnableException;
            }

            return RequestEnableResult;
        }

        public void Disable()
        {
            DisableCalls++;
            LastCallOnThreadPool = Thread.CurrentThread.IsThreadPoolThread;
            LastCallSyncContext = SynchronizationContext.Current;
            if (DisableException is not null)
            {
                throw DisableException;
            }

            if (StateAfterDisable is { } nextState)
            {
                State = nextState;
            }
            else if (State == PackagedStartupState.Enabled)
            {
                State = PackagedStartupState.Disabled;
            }
        }
    }

    private sealed class RejectingSynchronizationContext : SynchronizationContext
    {
        public int PostCount { get; private set; }

        public override void Post(SendOrPostCallback d, object? state)
        {
            PostCount++;
            throw new InvalidOperationException("Should not marshal continuation back to UI SynchronizationContext.");
        }
    }
}
