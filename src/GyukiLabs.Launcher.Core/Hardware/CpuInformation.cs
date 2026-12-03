namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// CPU-Erkennung (Modell, Kerne, AVX2-Faehigkeiten).
/// </summary>
public sealed class CpuInformation
{
    public string? Manufacturer { get; set; }

    public string? Model { get; set; }

    public int PhysicalCores { get; set; }

    public int LogicalCores { get; set; }

    public IReadOnlyList<string> FeatureFlags { get; set; } = Array.Empty<string>();

    public bool SupportsAvx2 => FeatureFlags.Any(
        flag => flag.Contains("AVX2", StringComparison.OrdinalIgnoreCase));
}
