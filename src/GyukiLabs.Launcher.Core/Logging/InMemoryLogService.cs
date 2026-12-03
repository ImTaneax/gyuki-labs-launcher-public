using System.Collections.Concurrent;

namespace GyukiLabs.Launcher.Core.Logging;

/// <summary>
/// In-Memory-Log-Service fuer Tests und UI-States.
/// </summary>
public sealed class InMemoryLogService : ILogService
{
    private readonly ConcurrentQueue<LogEntry> _entries = new();
    private const int MaxEntries = 2000;

    public Task WriteAsync(LogEntry entry, CancellationToken cancellationToken = default)
    {
        _entries.Enqueue(new LogEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            Level = entry.Level,
            Source = entry.Source,
            Message = entry.Message,
        });

        while (_entries.Count > MaxEntries && _entries.TryDequeue(out _))
        {
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LogEntry>> GetRecentAsync(int take = 200, CancellationToken cancellationToken = default)
    {
        var result = _entries
            .Reverse()
            .Take(Math.Max(0, take))
            .Select(e => e)
            .ToList();
        return Task.FromResult<IReadOnlyList<LogEntry>>(result);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _entries.Clear();
        return Task.CompletedTask;
    }
}
