using System;
using System.Collections.Generic;
using System.IO;
using GyukiLabs.Launcher.Core.Configuration;
using GyukiLabs.Launcher.Core.Runtime;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Runtime;

public sealed class RuntimeLaunchEnvironmentTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gyuki-env-" + Guid.NewGuid().ToString("N"));

    public RuntimeLaunchEnvironmentTests() => Directory.CreateDirectory(_dir);

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private string Runtime() => Path.Combine(_dir, "victory.exe");

    private void Profile(params string[] lines) => File.WriteAllLines(Path.Combine(_dir, RuntimeLaunchEnvironment.ProfileFileName), lines);

    [Fact]
    public void NoProfile_AutoProfile_OnlyTheLauncherMarker()
    {
        var env = RuntimeLaunchEnvironment.Build(new LauncherConfiguration(), Runtime(), out var used);
        Assert.Null(used);
        Assert.Equal(new[] { "VICTORY_WINDOW_TITLE" }, env.Keys);
    }

    [Fact]
    public void Streamline_BesideRuntime_IsPassed()
    {
        File.WriteAllText(Path.Combine(_dir, RuntimeLaunchEnvironment.StreamlineInterposer), "");
        var env = RuntimeLaunchEnvironment.Build(new LauncherConfiguration(), Runtime(), out _);
        Assert.Equal(_dir, env["VICTORY_STREAMLINE_DIR"]);
    }

    [Fact]
    public void Streamline_InSubfolder_IsPassed_ProfileValueWins()
    {
        var sub = Path.Combine(_dir, "streamline");
        Directory.CreateDirectory(sub);
        File.WriteAllText(Path.Combine(sub, RuntimeLaunchEnvironment.StreamlineInterposer), "");
        Assert.Equal(sub, RuntimeLaunchEnvironment.Build(new LauncherConfiguration(), Runtime(), out _)["VICTORY_STREAMLINE_DIR"]);
        Profile("VICTORY_STREAMLINE_DIR=D:\\sl");
        Assert.Equal("D:\\sl", RuntimeLaunchEnvironment.Build(new LauncherConfiguration(), Runtime(), out _)["VICTORY_STREAMLINE_DIR"]);
    }

    [Fact]
    public void Profile_IsPassedAsWritten_CommentsAndBlanksSkipped()
    {
        Profile("# tested setup", "", "VICTORY_SKIP_PIPELINES=aa,bb", "VICTORY_CACHE_DIR=C:\\cache dir", "VICTORY_DLSS_MODE=balanced");
        var env = RuntimeLaunchEnvironment.Build(new LauncherConfiguration(), Runtime(), out var used);
        Assert.NotNull(used);
        Assert.Equal("aa,bb", env["VICTORY_SKIP_PIPELINES"]);
        Assert.Equal("C:\\cache dir", env["VICTORY_CACHE_DIR"]);
        Assert.Equal("balanced", env["VICTORY_DLSS_MODE"]);
    }

    [Theory]
    [InlineData("PATH=C:\\evil")]
    [InlineData("victory_lower=1")]
    [InlineData("no equals sign")]
    [InlineData("=1")]
    public void Profile_WithAForeignLine_IsRefusedAsAWhole(string line)
    {
        Profile("VICTORY_DLSS=1", line);
        Assert.Throws<FormatException>(() => RuntimeLaunchEnvironment.Build(new LauncherConfiguration(), Runtime(), out _));
    }

    [Fact]
    public void AutoProfile_GraphicsChoicesAreNotApplied()
    {
        Profile("VICTORY_DLSS=1", "VICTORY_DLSS_MODE=balanced");
        var config = new LauncherConfiguration { OptimizationProfileId = "auto", Upscaler = "Native", OutputResolution = "1280x720" };
        var env = RuntimeLaunchEnvironment.Build(config, Runtime(), out _);
        Assert.Equal("1", env["VICTORY_DLSS"]);
        Assert.False(env.ContainsKey("VICTORY_DISPLAY_MODE"));
    }

    [Fact]
    public void CustomProfile_DlssChoiceOverridesTheProfile()
    {
        Profile("VICTORY_DLSS=1", "VICTORY_DLSS_MODE=balanced");
        var config = new LauncherConfiguration { OptimizationProfileId = "custom", Upscaler = "DLSS Performance", OutputResolution = "2560x1440" };
        var env = RuntimeLaunchEnvironment.Build(config, Runtime(), out _);
        Assert.Equal("1", env["VICTORY_DLSS"]);
        Assert.Equal("performance", env["VICTORY_DLSS_MODE"]);
        Assert.Equal("2560x1440", env["VICTORY_DISPLAY_MODE"]);
        Assert.False(env.ContainsKey("VICTORY_RENDER_SCALE"));
    }

    [Theory]
    [InlineData(0.5, "0.5", false)]
    [InlineData(0.75, "0.75", false)]
    [InlineData(0.67, "0.67", true)]
    public void Native_RenderScale_OwnUpscalerOnlyWithoutAnFsrConstant(double scale, string expected, bool own)
    {
        var config = new LauncherConfiguration { OptimizationProfileId = "performance", Upscaler = "Native", RenderScale = scale, OutputResolution = "1920x1080" };
        var env = RuntimeLaunchEnvironment.GraphicsOverrides(config);
        Assert.Equal("0", env["VICTORY_DLSS"]);
        Assert.Equal(expected, env["VICTORY_RENDER_SCALE"]);
        Assert.Equal(own, env.ContainsKey("VICTORY_OWN_UPSCALER"));
    }

    [Theory]
    [InlineData("100x100")]
    [InlineData("9999x9999")]
    [InlineData("1920 × 1080")]
    public void InvalidResolution_IsNotPassed(string resolution)
    {
        var config = new LauncherConfiguration { OptimizationProfileId = "custom", OutputResolution = resolution };
        Assert.False(RuntimeLaunchEnvironment.GraphicsOverrides(config).ContainsKey("VICTORY_DISPLAY_MODE"));
    }
}
