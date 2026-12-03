using System;
using System.IO;
using GyukiLabs.Launcher.Core.Configuration;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Configuration;

public sealed class JsonConfigurationStoreTests : IDisposable
{
    private readonly string _path;

    public void Dispose()
    {
        try { Directory.Delete(Path.GetDirectoryName(_path)!, recursive: true); } catch { }
    }

    public JsonConfigurationStoreTests()
    {
        _path = Path.Combine(Path.GetTempPath(), "gyuki-labs-tests-" + Guid.NewGuid().ToString("N"), "launcher.json");
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    [Fact]
    public async Task LoadAsync_ReturnsNull_WhenFileDoesNotExist()
    {
        var store = new JsonConfigurationStore(_path);
        var result = await store.LoadAsync();
        Assert.Null(result);
    }

    [Fact]
    public async Task SaveAsync_Then_LoadAsync_RoundTripsConfiguration()
    {
        var store = new JsonConfigurationStore(_path);
        var configuration = new LauncherConfiguration { GameExecutablePath = @"C:\Games\GTA6\game_scarlett_master.exe" };
        await store.SaveAsync(configuration);
        var loaded = await store.LoadAsync();
        Assert.NotNull(loaded);
        Assert.Equal(@"C:\Games\GTA6\game_scarlett_master.exe", loaded.GameExecutablePath);
        Assert.Equal("1", loaded.SchemaVersion);
    }

    [Fact]
    public async Task LoadAsync_ReturnsNull_WhenConfigurationIsCorrupt()
    {
        await File.WriteAllTextAsync(_path, "{ not valid json !!!");
        var store = new JsonConfigurationStore(_path);
        var result = await store.LoadAsync();
        Assert.Null(result);
    }
}
