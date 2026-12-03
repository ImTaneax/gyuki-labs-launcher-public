using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Runtime;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Runtime;

public sealed class VictoryRuntimeAdapterTests
{
    [Fact]
    public async Task PrepareShadersAsync_Success_ReturnsSuccess()
    {
        var log = new InMemoryLogService();
        var adapter = new VictoryRuntimeAdapter("fake.exe", log, (_, _) => CreateCmdStartInfo("exit 0"));

        var result = await adapter.PrepareShadersAsync(new RuntimePreparationOptions { GameFolderPath = @"C:\Games\Test" });

        Assert.True(result.Success);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task PrepareShadersAsync_Failure_ReturnsError()
    {
        var log = new InMemoryLogService();
        var adapter = new VictoryRuntimeAdapter("fake.exe", log, (_, _) => CreateCmdStartInfo("exit 2"));

        var result = await adapter.PrepareShadersAsync(new RuntimePreparationOptions { GameFolderPath = @"C:\Games\Test" });

        Assert.False(result.Success);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("2", result.ErrorMessage);
    }

    [Fact]
    public async Task PrepareShadersAsync_Cancellation_ReturnsCancelled()
    {
        var log = new InMemoryLogService();
        var adapter = new VictoryRuntimeAdapter("fake.exe", log, (_, _) => CreateCmdStartInfo("ping -n 30 127.0.0.1 > nul"));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));

        var result = await adapter.PrepareShadersAsync(new RuntimePreparationOptions { GameFolderPath = @"C:\Games\Test" }, cts.Token);

        Assert.False(result.Success);
        Assert.Contains("cancel", result.ErrorMessage!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PrepareShadersAsync_AwaitsCompletion_BeforeReturning()
    {
        var log = new InMemoryLogService();
        var adapter = new VictoryRuntimeAdapter("fake.exe", log, (_, _) => CreateCmdStartInfo("ping -n 3 127.0.0.1 > nul"));

        var sw = Stopwatch.StartNew();
        var result = await adapter.PrepareShadersAsync(new RuntimePreparationOptions { GameFolderPath = @"C:\Games\Test" });
        sw.Stop();

        // Should have waited for the process (ping -n 3 takes ~2s)
        Assert.True(sw.ElapsedMilliseconds >= 1500, "PrepareShadersAsync returned before process completed.");
        Assert.True(result.Success);
    }

    [Fact]
    public async Task GetInstalledAsync_NonExistentPath_ReturnsNull()
    {
        var adapter = new VictoryRuntimeAdapter(@"C:\does-not-exist\victory.exe");
        var result = await adapter.GetInstalledAsync();
        Assert.Null(result);
    }

    [Fact]
    public async Task GetInstalledAsync_TinyMZFile_IsRejected()
    {
        var tempExe = Path.Combine(Path.GetTempPath(), "victory-test-" + Guid.NewGuid().ToString("N") + ".exe");
        await File.WriteAllBytesAsync(tempExe, new byte[] { 0x4D, 0x5A }); // 2-byte MZ, not a valid runtime
        try
        {
            var adapter = new VictoryRuntimeAdapter(tempExe);
            var result = await adapter.GetInstalledAsync();
            Assert.Null(result);
        }
        finally
        {
            try { File.Delete(tempExe); } catch { }
        }
    }

    [Fact]
    public async Task GetInstalledAsync_PlausibleVictoryExe_ReturnsDescriptorWithUnknownChannelWhenVersionUnknown()
    {
        var tempExe = Path.Combine(Path.GetTempPath(), "victory-runtime-" + Guid.NewGuid().ToString("N") + ".exe");
        var bytes = new byte[2048];
        bytes[0] = 0x4D; bytes[1] = 0x5A; // MZ
        await File.WriteAllBytesAsync(tempExe, bytes);
        try
        {
            var adapter = new VictoryRuntimeAdapter(tempExe);
            var result = await adapter.GetInstalledAsync();

            Assert.NotNull(result);
            Assert.Equal("victory", result!.Identifier);
            Assert.True(result.IsInstalled);
            Assert.Contains("run", result.Capabilities);
            Assert.Contains("shaders", result.Capabilities);
            Assert.NotEqual("stable", result.Channel, StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            try { File.Delete(tempExe); } catch { }
        }
    }

    private static ProcessStartInfo CreateCmdStartInfo(string command)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("/c");
        psi.ArgumentList.Add(command);
        return psi;
    }
}
