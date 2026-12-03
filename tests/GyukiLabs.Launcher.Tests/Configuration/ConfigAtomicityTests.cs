using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Configuration;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Configuration;

public sealed class ConfigAtomicityTests : IDisposable
{
    private readonly System.Collections.Generic.List<string> _dirs = new();

    public void Dispose()
    {
        foreach (var d in _dirs) { try { Directory.Delete(d, recursive: true); } catch { } }
    }

    [Fact]
    public async Task SaveAsync_WritesValidJson_AndLoadRoundTrips()
    {
        var path = CreateTempConfigPath();
        var store = new JsonConfigurationStore(path);

        var config = new LauncherConfiguration
        {
            GameExecutablePath = @"C:\Games\GTA6\game.exe",
            GameFolderPath = @"C:\Games\GTA6",
            OptimizationProfileId = "performance",
            OutputResolution = "2560x1440",
            RenderScale = 0.75,
            Upscaler = "DLSS Balanced",
            WindowMode = "Fullscreen",
            VSync = true,
            Quality = "High",
            SaveLogs = true,
        };

        await store.SaveAsync(config);
        var loaded = await store.LoadAsync();

        Assert.NotNull(loaded);
        Assert.Equal(config.GameExecutablePath, loaded!.GameExecutablePath);
        Assert.Equal(config.GameFolderPath, loaded.GameFolderPath);
        Assert.Equal(config.OptimizationProfileId, loaded.OptimizationProfileId);
        Assert.Equal(config.OutputResolution, loaded.OutputResolution);
        Assert.Equal(config.RenderScale, loaded.RenderScale);
        Assert.Equal(config.Upscaler, loaded.Upscaler);
        Assert.Equal(config.WindowMode, loaded.WindowMode);
        Assert.Equal(config.VSync, loaded.VSync);
        Assert.Equal(config.Quality, loaded.Quality);
        Assert.Equal(config.SaveLogs, loaded.SaveLogs);
    }

    [Fact]
    public async Task SaveAsync_IsAtomic_NoTempFilesLeftBehind()
    {
        var path = CreateTempConfigPath();
        var store = new JsonConfigurationStore(path);

        await store.SaveAsync(new LauncherConfiguration { GameExecutablePath = "first" });
        await store.SaveAsync(new LauncherConfiguration { GameExecutablePath = "second" });

        var dir = Path.GetDirectoryName(path)!;
        var files = Directory.GetFiles(dir);
        Assert.Single(files);
        Assert.Equal(path, files[0]);

        var loaded = await store.LoadAsync();
        Assert.NotNull(loaded);
        Assert.Equal("second", loaded!.GameExecutablePath);
    }

    [Fact]
    public async Task SaveAsync_CreatesDirectoryIfMissing()
    {
        var path = CreateTempConfigPath();
        var dir = Path.GetDirectoryName(path)!;
        if (Directory.Exists(dir)) Directory.Delete(dir, true);

        var store = new JsonConfigurationStore(path);
        await store.SaveAsync(new LauncherConfiguration { GameExecutablePath = "x" });

        Assert.True(File.Exists(path));
        var loaded = await store.LoadAsync();
        Assert.Equal("x", loaded!.GameExecutablePath);
    }

    [Fact]
    public async Task ConcurrentSaves_DoNotCorruptConfiguration()
    {
        var path = CreateTempConfigPath();
        var store = new JsonConfigurationStore(path);

        var tasks = Enumerable.Range(0, 20).Select(i => Task.Run(async () =>
        {
            var cfg = new LauncherConfiguration
            {
                GameExecutablePath = "game-" + i,
                OptimizationProfileId = "profile-" + i,
                OutputResolution = "1920x1080",
            };
            await store.SaveAsync(cfg);
        })).ToArray();

        await Task.WhenAll(tasks);

        var loaded = await store.LoadAsync();
        Assert.NotNull(loaded);
        Assert.StartsWith("game-", loaded!.GameExecutablePath);
        Assert.Equal("1", loaded.SchemaVersion);
        Assert.False(string.IsNullOrWhiteSpace(loaded.OptimizationProfileId));
    }

    [Fact]
    public async Task UpdateAsync_PreservesIndependentConcurrentChanges()
    {
        var path = CreateTempConfigPath();
        var store = new JsonConfigurationStore(path);
        await store.SaveAsync(new LauncherConfiguration());

        // Simulate concurrent read-modify-write updates touching different fields.
        var tasks = new[]
        {
            Task.Run(() => store.UpdateAsync(c => c.GameExecutablePath = @"C:\Games\game.exe")),
            Task.Run(() => store.UpdateAsync(c => c.OutputResolution = "2560x1440")),
            Task.Run(() => store.UpdateAsync(c => c.Upscaler = "DLSS Balanced")),
            Task.Run(() => store.UpdateAsync(c => c.WindowMode = "Fullscreen")),
            Task.Run(() => store.UpdateAsync(c => c.VSync = true)),
        };

        await Task.WhenAll(tasks);

        var loaded = await store.LoadAsync();
        Assert.NotNull(loaded);
        Assert.Equal(@"C:\Games\game.exe", loaded!.GameExecutablePath);
        Assert.Equal("2560x1440", loaded.OutputResolution);
        Assert.Equal("DLSS Balanced", loaded.Upscaler);
        Assert.Equal("Fullscreen", loaded.WindowMode);
        Assert.True(loaded.VSync);
    }

    [Fact]
    public async Task UpdateAsync_CreatesConfigurationWhenMissing()
    {
        var path = CreateTempConfigPath();
        var store = new JsonConfigurationStore(path);

        var result = await store.UpdateAsync(c => c.GameFolderPath = @"C:\Games\GTA6");

        Assert.Equal(@"C:\Games\GTA6", result.GameFolderPath);
        var loaded = await store.LoadAsync();
        Assert.NotNull(loaded);
        Assert.Equal(@"C:\Games\GTA6", loaded!.GameFolderPath);
    }

    private string CreateTempConfigPath()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gyuki-labs-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        _dirs.Add(dir);
        return Path.Combine(dir, "launcher.json");
    }
}
