namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>
/// Fallback-Backup-Service wenn keine echte Backup-Integration konfiguriert ist.
/// </summary>
public sealed class StubBackupService : IBackupService
{
    public Task<BackupInfo> CreateAsync(string sourcePath, CancellationToken cancellationToken = default)
        => Task.FromResult(new BackupInfo { SourcePath = sourcePath, Status = "NotConfigured", Error = "Backup service not configured." });

    public Task<IReadOnlyList<BackupInfo>> ListAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<BackupInfo>>(Array.Empty<BackupInfo>());

    public Task<BackupInfo> VerifyAsync(string backupId, CancellationToken cancellationToken = default)
        => Task.FromResult(new BackupInfo { Id = backupId, Status = "NotConfigured", Error = "Backup service not configured." });

    public Task<RestoreResult> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(new RestoreResult { Outcome = RestoreOutcome.Refused, BackupId = request.BackupId, TargetPath = request.TargetPath ?? string.Empty, Error = "Backup service not configured." });
}
