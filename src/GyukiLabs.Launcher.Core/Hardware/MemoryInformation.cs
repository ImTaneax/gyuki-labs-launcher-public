namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// Arbeitsspeicher- und Commit-Status.
/// </summary>
public sealed class MemoryInformation
{
    public ulong PhysicalMemoryBytes { get; set; }

    public ulong AvailableMemoryBytes { get; set; }

    public ulong CommitLimitBytes { get; set; }

    public ulong CommitUsedBytes { get; set; }
}
