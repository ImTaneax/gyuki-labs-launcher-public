namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>
/// Informationen zu einem Backup.
/// </summary>
public sealed class BackupInfo
{
    public string Id { get; set; } = string.Empty;

    public string SourcePath { get; set; } = string.Empty;

    public string BackupPath { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public long SizeBytes { get; set; }

    public string Status { get; set; } = "Unknown";

    public string? Error { get; set; }
}
