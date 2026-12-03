namespace GyukiLabs.Launcher.Core.Configuration;

/// <summary>
/// Persistierte Launcher-Konfiguration (Schema Version 1).
/// </summary>
public sealed class LauncherConfiguration
{
    public string SchemaVersion { get; set; } = "1";

    public string GameExecutablePath { get; set; } = string.Empty;

    public string GameFolderPath { get; set; } = string.Empty;

    public string RuntimeIdentifier { get; set; } = "victory";

    public string RuntimeExecutablePath { get; set; } = string.Empty;

    public string RuntimeVersion { get; set; } = string.Empty;

    public string OptimizationProfileId { get; set; } = "auto";

    public string OutputResolution { get; set; } = string.Empty;

    public double? RenderScale { get; set; }

    public string? Upscaler { get; set; }

    public bool ShaderPreparationEnabled { get; set; }

    public bool SaveLogs { get; set; }

    public DateTimeOffset? FirstRunCompletedAtUtc { get; set; }

    public string WindowMode { get; set; } = "Borderless";

    public bool VSync { get; set; }

    public string Quality { get; set; } = "Medium";

    /// <summary>"Off", "FSR3" (AMD FSR 3 frame generation, needs the FidelityFX DLLs) or "DLSS" (DLSS Frame Generation, RTX 40 and newer).</summary>
    public string FrameGeneration { get; set; } = "Off";

    /// <summary>While a game started from the launcher runs: minimize the launcher, give its memory back and lower its priority.</summary>
    public bool GamingMode { get; set; } = true;
}