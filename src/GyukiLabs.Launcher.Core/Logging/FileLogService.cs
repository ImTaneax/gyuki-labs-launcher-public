using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace GyukiLabs.Launcher.Core.Logging;

/// <summary>
/// Persistent, bounded log: one file per launcher session (<c>session-yyyyMMdd-HHmmss-pid.log</c>, one JSON
/// object a line), written by a background task so callers never wait on the disk. Entries are cut to
/// <see cref="MaxMessageChars"/>; past its size limit a session file keeps only launcher entries and runtime warnings/errors, and stops at twice the limit (lines say so); at start the
/// oldest session files beyond the count and total size limits are removed (only files of that name pattern).
/// The newest entries of this session are also kept in memory for the UI.
/// </summary>
public sealed class FileLogService : ILogService, IAsyncDisposable, IDisposable
{
    public const int MaxMessageChars = 8 * 1024;
    private const int MaxSourceChars = 128;
    private const int MaxLevelChars = 16;
    private const string Prefix = "session-";

    private readonly string _directory;
    private readonly int _maxEntries;
    private readonly long _maxSessionBytes;
    private readonly ConcurrentQueue<LogEntry> _recent = new();
    private readonly Channel<LogEntry> _queue;
    private readonly Task _writer;
    private readonly string _sessionPath;
    private long _dropped;
    private long _written;
    private long _flushed;
    private readonly FileStream _stream;
    private bool _full;
    private bool _runtimeInfoCut;
    private volatile bool _truncateRequested;

    public string SessionId { get; }

    public FileLogService(string logDirectory, int maxEntries = 2000, long maxSessionBytes = 4 * 1024 * 1024,
        int keepSessions = 20, long keepTotalBytes = 64L * 1024 * 1024, int queueCapacity = 20000)
    {
        _directory = Path.GetFullPath(logDirectory);
        Directory.CreateDirectory(_directory);
        _maxEntries = Math.Max(100, maxEntries);
        _maxSessionBytes = Math.Max(16 * 1024, maxSessionBytes);
        var id = Prefix + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Environment.ProcessId;
        var unique = id;
        for (var n = 2; File.Exists(Path.Combine(_directory, unique + ".log")); n++) unique = id + "-" + n;
        SessionId = unique;
        _sessionPath = Path.Combine(_directory, SessionId + ".log");
        ApplyRetention(Math.Max(1, keepSessions), Math.Max(_maxSessionBytes, keepTotalBytes));
        _queue = Channel.CreateBounded<LogEntry>(new BoundedChannelOptions(Math.Max(100, queueCapacity))
        {
            SingleReader = true,
            // Wait: TryWrite answers false when full (DropWrite would claim success and lose it unseen).
            FullMode = BoundedChannelFullMode.Wait,
        });
        // The file exists from the start, so the session is listed at once.
        _stream = new FileStream(_sessionPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        _writer = Task.Run(WriteLoopAsync);
    }

    public Task WriteAsync(LogEntry entry, CancellationToken cancellationToken = default)
    {
        var e = Normalize(entry);
        _recent.Enqueue(e);
        while (_recent.Count > _maxEntries && _recent.TryDequeue(out _)) { }
        if (!_queue.Writer.TryWrite(e)) Interlocked.Increment(ref _dropped);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LogEntry>> GetRecentAsync(int take = 200, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<LogEntry>>(_recent.Reverse().Take(Math.Max(0, take)).ToList());

    /// <summary>Clears this session's entries (memory and file); earlier sessions stay.</summary>
    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _recent.Clear();
        _truncateRequested = true;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<LogSession>> ListSessionsAsync(CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<LogSession>>(() => SessionFiles()
            .Select(f => new LogSession(Path.GetFileNameWithoutExtension(f.Name), f.CreationTimeUtc, f.Length,
                string.Equals(f.FullName, _sessionPath, StringComparison.OrdinalIgnoreCase)))
            .ToList(), cancellationToken);

    public Task<IReadOnlyList<LogEntry>> ReadSessionAsync(string sessionId, int take = 500, CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<LogEntry>>(() =>
        {
            if (!IsSessionId(sessionId)) return Array.Empty<LogEntry>();
            var path = Path.Combine(_directory, sessionId + ".log");
            if (!File.Exists(path)) return Array.Empty<LogEntry>();
            var tail = new Queue<LogEntry>();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var e = Parse(line);
                if (e is null) continue;
                tail.Enqueue(e);
                if (tail.Count > Math.Max(1, take)) tail.Dequeue();
            }
            return tail.Reverse().ToList();
        }, cancellationToken);

    /// <summary>Writes what is queued and stops the writer (app exit).</summary>
    public async ValueTask DisposeAsync()
    {
        _queue.Writer.TryComplete();
        await _writer.ConfigureAwait(false);
    }

    public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();

    /// <summary>Waits until every entry queued so far is on disk (tests, diagnostics export).</summary>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        var target = Volatile.Read(ref _written) + _queue.Reader.Count;
        while ((Volatile.Read(ref _flushed) < target || Interlocked.Read(ref _dropped) > 0) && !_writer.IsCompleted)
            await Task.Delay(10, cancellationToken).ConfigureAwait(false);
    }

    private async Task WriteLoopAsync()
    {
        var stream = _stream;
        StreamWriter? writer = null;
        try
        {
            writer = new StreamWriter(stream, new UTF8Encoding(false));
            while (await _queue.Reader.WaitToReadAsync().ConfigureAwait(false))
            {
                if (_truncateRequested)
                {
                    _truncateRequested = false;
                    await writer.FlushAsync().ConfigureAwait(false);
                    stream.SetLength(0);
                    _full = false;
                    _runtimeInfoCut = false;
                }
                while (_queue.Reader.TryRead(out var e))
                {
                    WriteLine(writer, stream, e);
                    Interlocked.Increment(ref _written);
                }
                // Reported once the queue has room again, so a burst's losses are on record.
                var dropped = Interlocked.Exchange(ref _dropped, 0);
                if (dropped > 0) WriteLine(writer, stream, Normalize(new LogEntry { Level = "Warning", Source = "Logging", Message = $"{dropped} log entries dropped (queue full)." }));
                await writer.FlushAsync().ConfigureAwait(false);
                Volatile.Write(ref _flushed, Volatile.Read(ref _written));
            }
        }
        catch
        {
            // The log must never take the app down; the in-memory entries remain.
        }
        finally
        {
            try { writer?.Flush(); } catch { }
            writer?.Dispose();
            stream.Dispose();
        }
    }

    private void WriteLine(StreamWriter writer, FileStream stream, LogEntry e)
    {
        // The runtime's own output (Info lines) fills a session in minutes; past the limit only the launcher's
        // entries and the runtime's warnings and errors are written, up to twice the limit, so the end of a play
        // session (exit code, errors) is still on disk for a diagnostics export.
        if (_full) return;
        writer.Flush();
        if (stream.Length >= _maxSessionBytes)
        {
            if (!_runtimeInfoCut)
            {
                _runtimeInfoCut = true;
                writer.WriteLine(Serialize(Normalize(new LogEntry { Level = "Warning", Source = "Logging", Message = "Session log reached its size limit; the runtime's Info lines are kept in memory only from here." })));
            }
            if (stream.Length >= 2 * _maxSessionBytes)
            {
                _full = true;
                writer.WriteLine(Serialize(Normalize(new LogEntry { Level = "Warning", Source = "Logging", Message = "Session log reached its size limit; later entries are kept in memory only." })));
                return;
            }
            if (string.Equals(e.Source, "Runtime", StringComparison.Ordinal) && string.Equals(e.Level, "Info", StringComparison.OrdinalIgnoreCase)) return;
        }
        writer.WriteLine(Serialize(e));
    }

    private void ApplyRetention(int keepSessions, long keepTotalBytes)
    {
        try
        {
            var files = SessionFiles().ToList(); // newest first
            long total = 0;
            for (var i = 0; i < files.Count; i++)
            {
                total += files[i].Length;
                // This session's file does not exist yet, so keep room for it: keepSessions - 1 older ones.
                if (i >= keepSessions - 1 || total > keepTotalBytes)
                {
                    try { files[i].Delete(); } catch { }
                }
            }
        }
        catch
        {
            // Best effort.
        }
    }

    private IEnumerable<FileInfo> SessionFiles() =>
        new DirectoryInfo(_directory).EnumerateFiles(Prefix + "*.log")
            .Where(f => IsSessionId(Path.GetFileNameWithoutExtension(f.Name)) && (f.Attributes & FileAttributes.ReparsePoint) == 0)
            .OrderByDescending(f => f.Name, StringComparer.Ordinal);

    private static bool IsSessionId(string? id) =>
        id is not null && id.StartsWith(Prefix, StringComparison.Ordinal) && id.Length <= 64 &&
        id.Skip(Prefix.Length).All(c => char.IsAsciiDigit(c) || c == '-');

    private static LogEntry Normalize(LogEntry entry) => new()
    {
        TimestampUtc = entry.TimestampUtc == default ? DateTimeOffset.UtcNow : entry.TimestampUtc,
        Level = Cut(string.IsNullOrWhiteSpace(entry.Level) ? "Info" : entry.Level, MaxLevelChars),
        Source = Cut(string.IsNullOrWhiteSpace(entry.Source) ? "Launcher" : entry.Source, MaxSourceChars),
        Message = Cut(entry.Message ?? string.Empty, MaxMessageChars),
    };

    private static string Cut(string s, int max) =>
        s.Length <= max ? s : s[..max] + $"... [{s.Length - max} more characters cut]";

    private static string Serialize(LogEntry e) =>
        JsonSerializer.Serialize(new { t = e.TimestampUtc, l = e.Level, s = e.Source, m = e.Message });

    private static LogEntry? Parse(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var r = doc.RootElement;
            return new LogEntry
            {
                TimestampUtc = r.GetProperty("t").GetDateTimeOffset(),
                Level = r.GetProperty("l").GetString() ?? "Info",
                Source = r.GetProperty("s").GetString() ?? string.Empty,
                Message = r.GetProperty("m").GetString() ?? string.Empty,
            };
        }
        catch
        {
            return null;
        }
    }
}
