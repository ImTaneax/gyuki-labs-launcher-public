namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// GPU-Erkennung inkl. dedizierter/Shared VRAM.
/// </summary>
public sealed class GpuInformation
{
    public string? Name { get; set; }

    public string? Vendor { get; set; }

    public bool IsIntegrated { get; set; }

    public bool IsDiscrete { get; set; }

    public ulong DedicatedMemoryBytes { get; set; }

    public ulong SharedMemoryBytes { get; set; }

    public string? DriverVersion { get; set; }
}
