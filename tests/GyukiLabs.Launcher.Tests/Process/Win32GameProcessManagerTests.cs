using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Process;
using GyukiLabs.Launcher.Core.Runtime;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Process;

public sealed class Win32GameProcessManagerTests
{
    [Fact]
    public async Task Process_RunningLongerThan5Seconds_IsNotKilled()
    {
        var log = new InMemoryLogService();
        var manager = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("ping -n 7 127.0.0.1 > nul"));

        var started = await manager.StartAsync(CreateOptions());
        Assert.NotNull(started);
        Assert.True(started!.IsRunning);

        await Task.Delay(TimeSpan.FromSeconds(6));

        // Process should still be running (ping -n 7 takes ~6s)
        var current = manager.Current;
        Assert.NotNull(current);
        Assert.True(current!.IsRunning);

        // Wait for natural exit
        await WaitForExitAsync(manager, TimeSpan.FromSeconds(15));
        Assert.False(manager.Current?.IsRunning ?? false);
    }

    [Fact]
    public async Task DuplicateLaunch_IsPrevented_WhileProcessRunning()
    {
        var log = new InMemoryLogService();
        var manager = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("ping -n 6 127.0.0.1 > nul"));

        var first = await manager.StartAsync(CreateOptions());
        Assert.NotNull(first);

        var second = await manager.StartAsync(CreateOptions());
        Assert.Null(second);

        await manager.StopAsync();
    }

    [Fact]
    public async Task StopAsync_KillsTrackedProcess_AndClearsState()
    {
        var log = new InMemoryLogService();
        var manager = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("ping -n 30 127.0.0.1 > nul"));

        var started = await manager.StartAsync(CreateOptions());
        Assert.NotNull(started);

        await manager.StopAsync();
        await Task.Delay(500);

        Assert.Null(manager.Current);
    }

    [Fact]
    public async Task StartAsync_AfterPreviousExit_Succeeds()
    {
        var log = new InMemoryLogService();
        var manager = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("cmd /c exit 0"));

        var first = await manager.StartAsync(CreateOptions());
        Assert.NotNull(first);
        await WaitForExitAsync(manager, TimeSpan.FromSeconds(10));

        // Reconfigure for a longer second run to ensure we can start again
        var manager2 = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("ping -n 3 127.0.0.1 > nul"));
        var second = await manager2.StartAsync(CreateOptions());
        Assert.NotNull(second);
        await manager2.StopAsync();
    }

    [Fact]
    public async Task MonitorCancellation_DoesNotKillRunningProcess()
    {
        var log = new InMemoryLogService();
        var cts = new CancellationTokenSource();
        var manager = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("ping -n 8 127.0.0.1 > nul"));

        var started = await manager.StartAsync(CreateOptions(), cts.Token);
        Assert.NotNull(started);

        // Cancel monitoring token only
        cts.Cancel();
        await Task.Delay(1000);

        // Process should still be running; monitoring cancellation must not kill gameplay
        Assert.NotNull(manager.Current);
        Assert.True(manager.Current!.IsRunning);

        await manager.StopAsync();
    }

    private static RuntimeLaunchOptions CreateOptions() => new()
    {
        RuntimeExecutablePath = "fake.exe",
        GameExecutablePath = @"C:\Games\game.exe",
        Console = "series-s",
        EnvironmentVariables = new Dictionary<string, string>(),
    };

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

    [Fact]
    public async Task ConcurrentStart_OnlyOneProcessStarts()
    {
        var log = new InMemoryLogService();
        int buildCount = 0;
        var manager = new Win32GameProcessManager(log, _ =>
        {
            Interlocked.Increment(ref buildCount);
            return CreateCmdStartInfo("ping -n 6 127.0.0.1 > nul");
        });

        var t1 = manager.StartAsync(CreateOptions());
        var t2 = manager.StartAsync(CreateOptions());
        var results = await Task.WhenAll(t1, t2);

        Assert.True(results[0] is not null ^ results[1] is not null, "Exactly one concurrent start should succeed.");
        await manager.StopAsync();
    }

    [Fact]
    public async Task StartAsync_BuilderException_DoesNotBlockSubsequentStart()
    {
        var log = new InMemoryLogService();
        int calls = 0;
        var manager = new Win32GameProcessManager(log, _ =>
        {
            calls++;
            if (calls == 1) throw new InvalidOperationException("boom");
            return CreateCmdStartInfo("cmd /c exit 0");
        });

        var first = await manager.StartAsync(CreateOptions());
        Assert.Null(first);
        Assert.Null(manager.Current);

        var second = await manager.StartAsync(CreateOptions());
        Assert.NotNull(second);
        await WaitForExitAsync(manager, TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task StderrWarn_IsClassifiedAsWarning_NotError()
    {
        var log = new InMemoryLogService();
        var manager = new Win32GameProcessManager(log, _ => CreateCmdStartInfo("echo WARN something 1>&2"));

        var started = await manager.StartAsync(CreateOptions());
        Assert.NotNull(started);
        await WaitForExitAsync(manager, TimeSpan.FromSeconds(10));
        await Task.Delay(300);

        var entries = await log.GetRecentAsync(50);
        Assert.Contains(entries, e => e.Level == "Warning" && e.Message.Contains("WARN something", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(entries, e => e.Level == "Error" && e.Message.Contains("WARN something", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BuildDefaultStartInfo_SetsExplicitWorkingDirectory()
    {
        var options = new RuntimeLaunchOptions
        {
            RuntimeExecutablePath = @"C:\Runtimes\victory\victory.exe",
            GameExecutablePath = @"C:\Games\game.exe",
            Console = "series-s",
            WorkingDirectory = null,
        };

        var psi = Win32GameProcessManager.BuildDefaultStartInfo(options);
        Assert.Equal(@"C:\Runtimes\victory", psi.WorkingDirectory);
    }

    [Fact]
    public void ClassifyRuntimeOutputLevel_ClassifiesWarnAndError()
    {
        Assert.Equal("Warning", Win32GameProcessManager.ClassifyRuntimeOutputLevel("WARN: something"));
        Assert.Equal("Error", Win32GameProcessManager.ClassifyRuntimeOutputLevel("ERROR: bad"));
        Assert.Equal("Error", Win32GameProcessManager.ClassifyRuntimeOutputLevel("FATAL: bad"));
        Assert.Equal("Info", Win32GameProcessManager.ClassifyRuntimeOutputLevel("just stderr text"));
    }

    private static async Task WaitForExitAsync(Win32GameProcessManager manager, TimeSpan timeout)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            if (manager.Current is null || !manager.Current.IsRunning)
                return;
            await Task.Delay(200);
        }
    }
}
