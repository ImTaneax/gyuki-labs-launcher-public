namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// Disk-Informationen (frei verfügbare Kapazität).
/// </summary>
public sealed class DiskInformation
{
    public string? DriveLetter { get; set; }

    public ulong TotalBytes { get; set; }

    public ulong AvailableBytes { get; set; }
}
