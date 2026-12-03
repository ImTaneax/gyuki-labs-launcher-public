namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>
/// A restore the user asked for: one explicitly selected backup and where it goes.
/// </summary>
public sealed class RestoreRequest
{
    /// <summary>The selected backup (never "the latest" implicitly).</summary>
    public string BackupId { get; init; } = string.Empty;

    /// <summary>
    /// Where to restore. Empty: the path the backup was created from (its manifest's source).
    /// </summary>
    public string? TargetPath { get; init; }

    /// <summary>The user confirmed this restore in the UI. Without it nothing is done.</summary>
    public bool UserConfirmed { get; init; }

    /// <summary>
    /// Allows a target other than the backup's own source path (an explicit second confirmation in the UI).
    /// </summary>
    public bool AllowDifferentTarget { get; init; }
}

public enum RestoreOutcome
{
    Restored,
    Refused,
    VerificationFailed,
    Failed,
    Cancelled,
}

/// <summary>
/// What a restore did. <see cref="PreviousDataPath"/> names where the data that was at the target before now
/// is (it is kept, never deleted by the launcher).
/// </summary>
public sealed class RestoreResult
{
    public RestoreOutcome Outcome { get; init; }

    public string BackupId { get; init; } = string.Empty;

    public string TargetPath { get; init; } = string.Empty;

    public string? PreviousDataPath { get; init; }

    public string? Error { get; init; }

    public bool Succeeded => Outcome == RestoreOutcome.Restored;

    internal static RestoreResult Refuse(string id, string target, string why) =>
        new() { Outcome = RestoreOutcome.Refused, BackupId = id, TargetPath = target, Error = why };
}
