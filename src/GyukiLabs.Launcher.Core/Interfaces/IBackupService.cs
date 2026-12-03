namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>
/// Verwaltet Backup- und Restore-Funktionen.
/// </summary>
public interface IBackupService
{
    Task<BackupInfo> CreateAsync(string sourcePath, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BackupInfo>> ListAsync(CancellationToken cancellationToken = default);

    Task<BackupInfo> VerifyAsync(string backupId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores exactly the backup named in <paramref name="request"/>. Nothing is changed unless the
    /// request is confirmed, the runtime is stopped, all paths pass validation and the backup verifies.
    /// An existing target is never deleted: it is kept beside the target and named in the result.
    /// </summary>
    Task<RestoreResult> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken = default);
}
