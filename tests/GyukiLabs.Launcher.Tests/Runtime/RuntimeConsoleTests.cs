using System.Linq;
using GyukiLabs.Launcher.Core.Configuration;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Runtime;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Runtime;

public sealed class RuntimeConsoleTests
{
    [Fact]
    public void Ring_KeepsOnlyTheLastLines()
    {
        var c = new RuntimeConsole(capacity: 16);
        for (var i = 0; i < 100; i++) c.Add("Info", $"line {i}");
        var kept = c.Since(-1);
        Assert.Equal(16, kept.Count);
        Assert.Equal("line 84", kept[0].Text);
        Assert.Equal("line 99", kept[^1].Text);
        Assert.Equal(100, c.Total);
    }

    [Fact]
    public void Since_ReturnsOnlyNewerLines()
    {
        var c = new RuntimeConsole(capacity: 64);
        for (var i = 0; i < 10; i++) c.Add("Info", $"l{i}");
        var fresh = c.Since(6);
        Assert.Equal(new[] { "l7", "l8", "l9" }, fresh.Select(l => l.Text));
    }

    [Fact]
    public void LongLines_AreCut()
    {
        var c = new RuntimeConsole(capacity: 16);
        c.Add("Info", new string('x', 10_000));
        Assert.True(c.Since(-1)[0].Text.Length <= RuntimeConsole.MaxLineLength + 2);
    }

    [Theory]
    [InlineData("\u001B[2m2026-12-03T04:52:59Z\u001B[0m \u001B[33m WARN\u001B[0m streamline: x", "Warning")]
    [InlineData("2026-12-03T04:52:59Z ERROR victory_gpu: failed", "Error")]
    [InlineData("2026-12-03T04:52:59Z  INFO victory_gpu: no error here", "Info")]
    [InlineData("upscaling      DLSS on", "Info")]
    [InlineData("thread 'main' panicked at src/x.rs", "Error")]
    public void Level_ComesFromTheRuntimesTag(string line, string level)
    {
        var c = new RuntimeConsole(capacity: 16);
        c.Add("Info", line);
        Assert.Equal(level, c.Since(-1)[0].Level);
    }

    [Fact]
    public void KnownFailures_CarryAHint_InfoLinesDoNot()
    {
        var c = new RuntimeConsole(capacity: 16);
        c.Add("Info", "2026-12-03T00:00:00Z  WARN victory: memory WARNING: only 3.1 GB of commit left (RAM + pagefile)");
        c.Add("Info", "2026-12-03T00:00:00Z  INFO victory: pagefile is fine");
        var lines = c.Since(-1);
        Assert.Contains("pagefile", lines[0].Hint);
        Assert.Null(lines[1].Hint);
    }

    [Fact]
    public void Filter_ByLevelAndSearch()
    {
        var info = new ConsoleLine(0, default, "Info", "upscaling DLSS on", null);
        var warn = new ConsoleLine(1, default, "Warning", "streamline warn", null);
        Assert.True(RuntimeConsole.Matches(info, true, false, false, "dlss"));
        Assert.False(RuntimeConsole.Matches(info, false, true, true, null));
        Assert.False(RuntimeConsole.Matches(warn, true, true, true, "dlss"));
    }

    [Fact]
    public void Export_RemovesPersonalData()
    {
        var lines = new[] { new ConsoleLine(0, default, "Info", @"loaded C:\Users\alice\game\x.exe for alice@example.com token=abcdef123456", null) };
        var text = RuntimeConsole.Export(lines, new DiagnosticsSanitizer(@"C:\Users\alice", "alice", "PC-ALICE"));
        Assert.DoesNotContain("alice", text);
        Assert.DoesNotContain("abcdef123456", text);
        Assert.Contains("%USERPROFILE%", text);
    }
}

public sealed class RuntimeAppliedSettingsTests
{
    [Fact]
    public void ReadsWhatTheRuntimeReported()
    {
        var a = new RuntimeAppliedSettings();
        a.Reset();
        Assert.Contains("not reported", a.Summary());
        Assert.True(a.Observe("\u001B[2m2026-12-03T04:53:02Z\u001B[0m  INFO victory_gpu::dxgi: display mode reported to the title width=1280 height=720"));
        Assert.True(a.Observe("upscaling      DLSS on, frame generation off, scene at the performance scale (0.5)"));
        Assert.True(a.Observe("settings       71 of the measured defaults applied (x)"));
        Assert.False(a.Observe("image mapped base=0x7f"));
        Assert.Equal("1280x720", a.Resolution);
        Assert.StartsWith("DLSS on", a.Upscaler);
        Assert.Equal(71, a.DefaultsApplied);
        Assert.Contains("1280x720", a.Summary());
    }

    [Fact]
    public void BeforeAnyStart_SaysSo()
    {
        Assert.Contains("no game started", new RuntimeAppliedSettings().Summary());
    }
}

public sealed class GraphicsMappingTests
{
    [Theory]
    [InlineData("DLSS DLAA", "dlaa")]
    [InlineData("DLSS Ultra Performance", "ultraperformance")]
    [InlineData("DLSS Balanced", "balanced")]
    public void AllDlssModes(string upscaler, string mode)
    {
        var env = RuntimeLaunchEnvironment.GraphicsOverrides(new LauncherConfiguration { OptimizationProfileId = "custom", Upscaler = upscaler });
        Assert.Equal("1", env["VICTORY_DLSS"]);
        Assert.Equal(mode, env["VICTORY_DLSS_MODE"]);
    }

    [Theory]
    [InlineData("Off", "0", "0")]
    [InlineData("FSR3", "0", "1")]
    [InlineData("DLSS", "1", "0")]
    public void FrameGeneration(string choice, string dlssFg, string fsrFg)
    {
        var env = RuntimeLaunchEnvironment.GraphicsOverrides(new LauncherConfiguration { OptimizationProfileId = "custom", FrameGeneration = choice });
        Assert.Equal(dlssFg, env["VICTORY_FRAMEGEN"]);
        Assert.Equal(fsrFg, env["VICTORY_FSR_FRAMEGEN"]);
    }

    [Fact]
    public void Auto_SendsNoFrameGeneration()
    {
        var env = RuntimeLaunchEnvironment.GraphicsOverrides(new LauncherConfiguration { OptimizationProfileId = "auto", FrameGeneration = "FSR3" });
        Assert.Empty(env);
    }
}
