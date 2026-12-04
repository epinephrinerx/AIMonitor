using AIMonitor.Application.Windows;
using AIMonitor.Infrastructure.Windows;

namespace AIMonitor.Infrastructure.Tests.Windows;

/// <summary>
/// R-030 S1, G5: Runtime Store package detection and StartupTask activation check via injected probes.
/// Expected values come from Docs/SPEC_R030.md only.
/// </summary>
public sealed class PackageAppChannelTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(122, true)]
    [InlineData(15700, false)]
    [InlineData(5, false)]
    [InlineData(87, false)]
    [InlineData(-1, false)]
    public void IsStorePackage_MapsNativePackageStatus(int nativeStatus, bool expectedPackaged)
    {
        IAppChannel channel = new PackageAppChannel(() => nativeStatus, () => false);

        Assert.Equal(expectedPackaged, channel.IsStorePackage);
    }

    [Fact]
    public void IsStorePackage_IsComputedOnceAtStartup()
    {
        var calls = 0;
        var channel = new PackageAppChannel(
            () =>
            {
                calls++;
                return 0;
            },
            () => false);

        Assert.True(channel.IsStorePackage);
        Assert.True(channel.IsStorePackage);
        Assert.False(channel.LaunchedByStartupTask);
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData(15700, true, false)]
    [InlineData(5, true, false)]
    [InlineData(0, false, false)]
    [InlineData(0, true, true)]
    [InlineData(122, false, false)]
    [InlineData(122, true, true)]
    public void LaunchedByStartupTask_RequiresBothPackagedStatusAndStartupActivation(
        int nativeStatus,
        bool startupActivationResult,
        bool expectedLaunchedByStartupTask)
    {
        IAppChannel channel = new PackageAppChannel(
            () => nativeStatus,
            () => startupActivationResult);

        Assert.Equal(expectedLaunchedByStartupTask, channel.LaunchedByStartupTask);
    }

    [Fact]
    public void DefaultChannel_DoesNotThrowAndWhenUnpackagedIsNotLaunchedByStartupTask()
    {
        var channel = new PackageAppChannel();

        if (!channel.IsStorePackage)
        {
            Assert.False(channel.LaunchedByStartupTask);
        }
    }
}
