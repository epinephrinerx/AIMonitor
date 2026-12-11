using AIMonitor.Application.Settings;
using AIMonitor.Infrastructure.Storage;

namespace AIMonitor.Infrastructure.Tests.Storage;

/// <summary>R-031 S1 / R7: the display connection choice survives the real JSON settings store.</summary>
public sealed class JsonSettingsStoreBridgeTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"aimonitor-bridge-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsConnectionAndBridgePort_AndKeepsTheComPort()
    {
        var path = Path.Combine(_directory, "settings.json");
        var store = new JsonSettingsStore(path);

        await store.SaveAsync(new AppSettings
        {
            EspDisplayEnabled = true,
            EspDisplayPort = "COM5",
            EspDisplayConnection = "bridge",
            EspBridgePort = 9001
        });
        var loaded = await new JsonSettingsStore(path).LoadAsync();

        Assert.Equal("bridge", loaded.EspDisplayConnection);
        Assert.Equal(9001, loaded.EspBridgePort);
        Assert.Equal("COM5", loaded.EspDisplayPort);
        Assert.Equal("tcp:9001", loaded.EspDisplayFeedPort());
    }

    [Fact]
    public async Task Save_WritesCamelCaseKeys()
    {
        var path = Path.Combine(_directory, "settings.json");

        await new JsonSettingsStore(path).SaveAsync(new AppSettings { EspDisplayConnection = "bridge", EspBridgePort = 9001 });
        var json = await File.ReadAllTextAsync(path);

        Assert.Contains("\"espDisplayConnection\"", json);
        Assert.Contains("\"bridge\"", json);
        Assert.Contains("\"espBridgePort\"", json);
        Assert.Contains("9001", json);
    }

    [Fact]
    public async Task Load_V1FileWithoutTheNewKeys_LoadsComAnd7782_AndCreatesNoBackup()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(path, "{\"schemaVersion\":1,\"espDisplayPort\":\"COM5\"}");

        var loaded = await new JsonSettingsStore(path).LoadAsync();

        Assert.Equal("COM5", loaded.EspDisplayPort);
        Assert.Equal("com", loaded.EspDisplayConnection);
        Assert.Equal(7782, loaded.EspBridgePort);
        Assert.False(File.Exists(path + ".bak"));
    }

    [Fact]
    public async Task Load_UnknownConnectionValueAndBadPortInTheFile_AreNormalized()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(
            path,
            "{\"schemaVersion\":1,\"espDisplayConnection\":\"Bridge\",\"espBridgePort\":70000}");

        var loaded = await new JsonSettingsStore(path).LoadAsync();

        Assert.Equal("com", loaded.EspDisplayConnection);
        Assert.Equal(7782, loaded.EspBridgePort);
    }
}
