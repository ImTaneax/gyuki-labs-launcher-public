using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using GyukiLabs.Launcher.Core.Configuration;

namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// The VICTORY_* settings a launcher start passes to the runtime.
///
/// Phase 0 (2026-12-03) showed that a start with only the runtime's own defaults is not the tested setup: the
/// direct start (start-fg2.ps1 / play-nvidia.ps1) adds ray-tracing pipelines to skip, the warm shader cache and
/// more; without them the picture was almost black at 3.2 fps where the direct start ran 9.7 fps. The tested
/// setup is therefore read from a start profile next to the runtime (<see cref="ProfileFileName"/>, lines
/// <c>VICTORY_NAME=value</c>), and the Graphics page's choices go on top of it when a profile other than
/// "auto" is selected. The mapping follows the runtime's source (victory-gpu dxgi.rs, streamline.rs,
/// victory-loader hooks.rs).
/// </summary>
public static class RuntimeLaunchEnvironment
{
    public const string ProfileFileName = "victory-launch.env";

    /// <summary>Paths the runtime reads from the environment that a user may set on purpose; kept when inherited.</summary>
    public static readonly IReadOnlyList<string> InheritedPathVariables = new[] { "VICTORY_CONFIG", "VICTORY_GAME_DIR", "VICTORY_CACHE_DIR", "VICTORY_DATA_DIR" };

    /// <summary>Graphics preferences with no runtime switch: saved only.</summary>
    public static readonly IReadOnlyList<string> UnsupportedPreferences = new[] { "Quality", "WindowMode", "VSync" };

    private static readonly Regex KeyPattern = new("^VICTORY_[A-Z0-9_]{1,64}$", RegexOptions.CultureInvariant);
    private static readonly Regex ResolutionPattern = new(@"^(\d{3,4})x(\d{3,4})$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Reads a start profile. Comments (#) and blank lines are skipped; any other line must be
    /// <c>VICTORY_NAME=value</c> with no control characters, else the profile is refused as a whole.
    /// </summary>
    public static IReadOnlyDictionary<string, string> LoadProfile(string path)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return result;
        var number = 0;
        foreach (var raw in File.ReadAllLines(path))
        {
            number++;
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var eq = line.IndexOf('=');
            if (eq <= 0) throw new FormatException($"{path}:{number}: expected VICTORY_NAME=value");
            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim();
            if (!KeyPattern.IsMatch(key)) throw new FormatException($"{path}:{number}: '{key}' is not a VICTORY_ setting name");
            if (value.Length > 30000 || value.Any(char.IsControl)) throw new FormatException($"{path}:{number}: value of {key} is too long or has control characters");
            result[key] = value;
        }
        return result;
    }

    /// <summary>The profile next to <paramref name="runtimeExecutablePath"/>, if any.</summary>
    public static string ProfilePathFor(string runtimeExecutablePath) =>
        Path.Combine(Path.GetDirectoryName(runtimeExecutablePath) ?? string.Empty, ProfileFileName);

    /// <summary>The Graphics page's choices as runtime settings (empty for the "auto" profile).</summary>
    public static IReadOnlyDictionary<string, string> GraphicsOverrides(LauncherConfiguration configuration)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(configuration.OptimizationProfileId) ||
            string.Equals(configuration.OptimizationProfileId, "auto", StringComparison.OrdinalIgnoreCase))
            return result;

        // dxgi.rs display_size(): WxH, 640..=7680 x 360..=4320; the size reported to the title.
        var resolution = ResolutionPattern.Match(configuration.OutputResolution ?? string.Empty);
        if (resolution.Success)
        {
            var w = int.Parse(resolution.Groups[1].Value, CultureInfo.InvariantCulture);
            var h = int.Parse(resolution.Groups[2].Value, CultureInfo.InvariantCulture);
            if (w is >= 640 and <= 7680 && h is >= 360 and <= 4320)
                result["VICTORY_DISPLAY_MODE"] = $"{w}x{h}";
        }

        // streamline.rs Asked::from_env(): VICTORY_DLSS=1 and VICTORY_DLSS_MODE (dlaa, quality, balanced, performance, ultraperformance).
        var upscaler = configuration.Upscaler?.Trim() ?? string.Empty;
        var dlssMode = upscaler.StartsWith("DLSS ", StringComparison.OrdinalIgnoreCase) ? upscaler[5..].Replace(" ", "").Trim().ToLowerInvariant() : null;
        if (dlssMode is "dlaa" or "quality" or "balanced" or "performance" or "ultraperformance")
        {
            result["VICTORY_DLSS"] = "1";
            result["VICTORY_DLSS_MODE"] = dlssMode;
        }
        else if (string.Equals(upscaler, "Native", StringComparison.OrdinalIgnoreCase))
        {
            result["VICTORY_DLSS"] = "0";
            // hooks.rs: VICTORY_RENDER_SCALE 0.2..=1.0; FSR has constants only for 0.5, 0.4, 1/3 and 0.75, any other
            // scale needs the title's own upscaler (VICTORY_OWN_UPSCALER=1). With DLSS the DLSS mode sets the scale.
            if (configuration.RenderScale is { } scale && scale is >= 0.2 and <= 1.0)
            {
                result["VICTORY_RENDER_SCALE"] = scale.ToString("0.###", CultureInfo.InvariantCulture);
                var fsrConstant = new[] { 0.5, 0.4, 1.0 / 3.0, 0.75 }.Any(s => Math.Abs(s - scale) < 0.005);
                if (!fsrConstant) result["VICTORY_OWN_UPSCALER"] = "1";
            }
        }

        // streamline.rs / streamline/fsr.rs: VICTORY_FRAMEGEN=1 is DLSS Frame Generation (RTX 40 and newer),
        // VICTORY_FSR_FRAMEGEN=1 AMD FSR 3 frame generation (needs amd_fidelityfx_*.dll in VICTORY_FIDELITYFX_DIR or a
        // fidelityfx folder beside victory.exe). Both need the line of submissions (VICTORY_THIN=1, a runtime default).
        switch (configuration.FrameGeneration?.Trim().ToUpperInvariant())
        {
            case "OFF":
                result["VICTORY_FRAMEGEN"] = "0";
                result["VICTORY_FSR_FRAMEGEN"] = "0";
                break;
            case "FSR3":
                result["VICTORY_FRAMEGEN"] = "0";
                result["VICTORY_FSR_FRAMEGEN"] = "1";
                result["VICTORY_FRAMEGEN_X"] = "2";
                break;
            case "DLSS":
                result["VICTORY_FRAMEGEN"] = "1";
                result["VICTORY_FSR_FRAMEGEN"] = "0";
                result["VICTORY_FRAMEGEN_X"] = "2";
                break;
        }
        return result;
    }

    /// <summary>Profile, then the Graphics page's choices, then the launcher's own marker.</summary>
    public static Dictionary<string, string> Build(LauncherConfiguration configuration, string runtimeExecutablePath, out string? profileUsed)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var profilePath = ProfilePathFor(runtimeExecutablePath);
        profileUsed = File.Exists(profilePath) ? profilePath : null;
        foreach (var kv in LoadProfile(profilePath)) result[kv.Key] = kv.Value;
        foreach (var kv in GraphicsOverrides(configuration)) result[kv.Key] = kv.Value;
        // Without VICTORY_STREAMLINE_DIR the runtime looks for NVIDIA's DLSS files in a developer SDK path
        // (streamline.rs DEFAULT_DIR) that a user's PC does not have, and plays without DLSS.
        if (!result.ContainsKey("VICTORY_STREAMLINE_DIR") && StreamlineDirFor(runtimeExecutablePath) is { } sl)
            result["VICTORY_STREAMLINE_DIR"] = sl;
        result["VICTORY_WINDOW_TITLE"] = "GyukiLabs";
        return result;
    }

    /// <summary>NVIDIA Streamline file the runtime needs for DLSS.</summary>
    public const string StreamlineInterposer = "sl.interposer.dll";

    /// <summary>
    /// The folder with NVIDIA's DLSS files (sl.interposer.dll and its plugins) for this runtime: beside
    /// victory.exe, or in a "streamline" folder there. Null when none is found (the runtime then plays without DLSS).
    /// </summary>
    public static string? StreamlineDirFor(string runtimeExecutablePath)
    {
        var dir = Path.GetDirectoryName(runtimeExecutablePath);
        if (string.IsNullOrEmpty(dir)) return null;
        foreach (var candidate in new[] { dir, Path.Combine(dir, "streamline") })
            if (File.Exists(Path.Combine(candidate, StreamlineInterposer))) return candidate;
        return null;
    }
}
