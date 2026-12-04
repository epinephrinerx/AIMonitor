using System.Text.Json;
using AIMonitor.Application.Settings;

namespace AIMonitor.Application.Tests.Settings;

/// <summary>
/// R-030 S5, G5, G8, G13: Store channel AppData folder isolation and fresh-profile initialization without legacy
/// registry migration. Expected values come from Docs/SPEC_R030.md only.
/// </summary>
public sealed class StoreChannelSettingsTests
{
    [Theory]
    [InlineData(false, "AIUsageMonitor")]
    [InlineData(true, "AIUsageMonitor.Store")]
    public void AppDataLocation_FolderName_SeparatesChannels(bool isStorePackage, string expectedFolderName)
    {
        Assert.Equal(expectedFolderName, AppDataLocation.FolderName(isStorePackage));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AppDataLocation_RunsLegacyMigration_SkipsStoreChannel(bool isStorePackage, bool expectedRunsMigration)
    {
        Assert.Equal(expectedRunsMigration, AppDataLocation.RunsLegacyMigration(isStorePackage));
    }

    [Fact]
    public async Task StoreProfileInitializer_WhenStoreDoesNotExist_SavesDefaultSettingsOnceAndReturnsTrue()
    {
        var store = new RecordingSettingsStore { Exists = false };
        using var cts = new CancellationTokenSource();

        var firstLaunch = await StoreProfileInitializer.InitializeAsync(store, cts.Token);

        Assert.True(firstLaunch);
        Assert.Equal(0, store.LoadCount);
        var saved = Assert.Single(store.SavedSettings);
        Assert.Equal(cts.Token, Assert.Single(store.SaveTokens));
        Assert.Equal(
            JsonSerializer.Serialize(new AppSettings()),
            JsonSerializer.Serialize(saved));
    }

    [Fact]
    public async Task StoreProfileInitializer_WhenStoreExists_SavesNothingAndReturnsFalse()
    {
        var store = new RecordingSettingsStore { Exists = true };

        var firstLaunch = await StoreProfileInitializer.InitializeAsync(store);

        Assert.False(firstLaunch);
        Assert.Equal(0, store.LoadCount);
        Assert.Empty(store.SavedSettings);
    }

    [Fact]
    public async Task StoreProfileInitializer_WhenSaveThrows_PropagatesException()
    {
        var store = new RecordingSettingsStore
        {
            Exists = false,
            SaveException = new IOException("disk full"),
        };

        var ex = await Assert.ThrowsAsync<IOException>(() => StoreProfileInitializer.InitializeAsync(store));

        Assert.Equal("disk full", ex.Message);
    }

    private sealed class RecordingSettingsStore : ISettingsStore
    {
        public bool Exists { get; set; }
        public int LoadCount { get; private set; }
        public List<AppSettings> SavedSettings { get; } = [];
        public List<CancellationToken> SaveTokens { get; } = [];
        public Exception? SaveException { get; set; }

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            LoadCount++;
            return Task.FromResult(new AppSettings());
        }

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            SaveTokens.Add(cancellationToken);
            if (SaveException is not null)
            {
                return Task.FromException(SaveException);
            }

            SavedSettings.Add(settings);
            Exists = true;
            return Task.CompletedTask;
        }
    }
}
