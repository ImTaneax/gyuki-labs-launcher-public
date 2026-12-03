namespace GyukiLabs.Launcher.Core.Diagnostics;

/// <summary>
/// Zusammenfassung der Diagnose eines Systems bzw. einer Session.
/// </summary>
public sealed class DiagnosticSummary
{
    public DateTimeOffset CollectedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string? RuntimeVersion { get; set; }

    public string? LauncherVersion { get; set; }

    public string? OperatingSystem { get; set; }

    public string? Cpu { get; set; }

    public string? Gpu { get; set; }

    public string? Error { get; set; }
}
