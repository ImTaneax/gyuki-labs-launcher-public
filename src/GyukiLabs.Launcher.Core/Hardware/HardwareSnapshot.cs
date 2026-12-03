namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// Schnapshot der erkannten Hardware.
/// </summary>
public sealed class HardwareSnapshot
{
    public CpuInformation? Cpu { get; set; }

    public GpuInformation? Gpu { get; set; }

    public MemoryInformation? Memory { get; set; }

    public OperatingSystemInformation? OperatingSystem { get; set; }

    public DiskInformation? Disk { get; set; }

    public DateTimeOffset CapturedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
