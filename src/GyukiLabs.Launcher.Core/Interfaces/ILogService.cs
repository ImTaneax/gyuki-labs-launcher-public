namespace GyukiLabs.Launcher.Core.Logging;

/// <summary>
/// Schreibt und liest Launcher-seitige Logeinträge.
/// </summary>
public interface ILogService
{
    /// <summary>Queues the entry; never blocks on disk.</summary>
    Task WriteAsync(LogEntry entry, CancellationToken cancellationToken = default);

    /// <summary>The newest entries of this session, newest first.</summary>
    Task<IReadOnlyList<LogEntry>> GetRecentAsync(int take = 200, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>The sessions kept on disk, newest first (the current one included).</summary>
    Task<IReadOnlyList<LogSession>> ListSessionsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LogSession>>(Array.Empty<LogSession>());

    /// <summary>The last <paramref name="take"/> entries of a kept session, newest first.</summary>
    Task<IReadOnlyList<LogEntry>> ReadSessionAsync(string sessionId, int take = 500, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LogEntry>>(Array.Empty<LogEntry>());
}

/// <summary>One launcher session's log on disk.</summary>
public sealed record LogSession(string Id, DateTimeOffset StartedUtc, long SizeBytes, bool IsCurrent);
