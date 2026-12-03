using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Logging;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Logging;

public sealed class FileLogServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gyuki-log-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public async Task PreviousSession_CanBeReadBack()
    {
        string firstId;
        await using (var first = new FileLogService(_dir))
        {
            firstId = first.SessionId;
            await first.WriteAsync(new LogEntry { Level = "Error", Source = "Test", Message = "crashed here" });
            await first.WriteAsync(new LogEntry { Message = "second line" });
        }

        await using var second = new FileLogService(_dir);
        var sessions = await second.ListSessionsAsync();
        Assert.Contains(sessions, s => s.Id == firstId && !s.IsCurrent);
        Assert.Contains(sessions, s => s.Id == second.SessionId && s.IsCurrent);

        var entries = await second.ReadSessionAsync(firstId);
        Assert.Equal(2, entries.Count);
        Assert.Equal("second line", entries[0].Message);
        Assert.Equal("crashed here", entries[1].Message);
        Assert.Equal("Error", entries[1].Level);
    }

    [Fact]
    public async Task Retention_KeepsOnlyTheNewestSessions_AndLeavesOtherFiles()
    {
        Directory.CreateDirectory(_dir);
        for (var i = 0; i < 6; i++)
            File.WriteAllText(Path.Combine(_dir, $"session-2026010{i}-000000-1.log"), "{}\n");
        File.WriteAllText(Path.Combine(_dir, "notes.txt"), "not a log");

        await using var log = new FileLogService(_dir, keepSessions: 3);
        await log.WriteAsync(new LogEntry { Message = "x" });
        await log.FlushAsync();

        var sessions = await log.ListSessionsAsync();
        Assert.Equal(3, sessions.Count);
        Assert.Contains(sessions, s => s.IsCurrent);
        Assert.Contains(sessions, s => s.Id == "session-20260105-000000-1");
        Assert.DoesNotContain(sessions, s => s.Id == "session-20260100-000000-1");
        Assert.True(File.Exists(Path.Combine(_dir, "notes.txt")));
    }

    [Fact]
    public async Task LongMessages_AreCut()
    {
        await using var log = new FileLogService(_dir);
        await log.WriteAsync(new LogEntry { Message = new string('a', 100_000), Source = new string('s', 1000) });
        await log.FlushAsync();

        var entry = (await log.ReadSessionAsync(log.SessionId)).Single();
        Assert.True(entry.Message.Length < FileLogService.MaxMessageChars + 100);
        Assert.Contains("more characters cut", entry.Message);
        Assert.True(entry.Source.Length < 200);
    }

    [Fact]
    public async Task SessionFile_StopsAtItsSizeLimit()
    {
        await using var log = new FileLogService(_dir, maxSessionBytes: 32 * 1024);
        for (var i = 0; i < 2000; i++) await log.WriteAsync(new LogEntry { Message = "line " + i + new string('x', 100) });
        await log.FlushAsync();

        var size = new FileInfo(Path.Combine(_dir, log.SessionId + ".log")).Length;
        Assert.InRange(size, 64 * 1024, 72 * 1024);
        Assert.Equal(2000, (await log.GetRecentAsync(5000)).Count);
    }

    [Fact]
    public async Task PastTheLimit_RuntimeInfoIsDropped_LauncherEntriesAndRuntimeErrorsKept()
    {
        await using var log = new FileLogService(_dir, maxSessionBytes: 32 * 1024);
        for (var i = 0; i < 1000; i++) await log.WriteAsync(new LogEntry { Source = "Runtime", Message = "info " + i + new string('x', 100) });
        await log.WriteAsync(new LogEntry { Source = "Runtime", Level = "Error", Message = "runtime error" });
        await log.WriteAsync(new LogEntry { Source = "Launcher", Message = "runtime exited with code 0" });
        await log.FlushAsync();

        var kept = await log.ReadSessionAsync(log.SessionId, 100_000);
        Assert.Contains(kept, e => e.Message == "runtime error");
        Assert.Contains(kept, e => e.Message == "runtime exited with code 0");
        Assert.True(new FileInfo(Path.Combine(_dir, log.SessionId + ".log")).Length < 40 * 1024);
    }

    [Fact]
    public async Task HeavyLogging_DoesNotBlockTheCaller()
    {
        await using var log = new FileLogService(_dir);
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 50_000; i++) await log.WriteAsync(new LogEntry { Message = "burst " + i });
        watch.Stop();

        // Queueing 50,000 entries takes well under the time writing them would.
        Assert.True(watch.ElapsedMilliseconds < 2000, $"{watch.ElapsedMilliseconds} ms");
        await log.FlushAsync();
        var kept = await log.ReadSessionAsync(log.SessionId, 100_000);
        Assert.NotEmpty(kept);
        // What the bounded queue could not take is reported, not lost silently.
        if (kept.Count < 50_000) Assert.Contains(kept, e => e.Message.Contains("dropped"));
    }

    [Fact]
    public async Task UnsafeSessionIds_ReadNothing()
    {
        await using var log = new FileLogService(_dir);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(_dir)!, "outside.log"), "{\"t\":\"2026-01-01T00:00:00Z\",\"l\":\"Info\",\"s\":\"x\",\"m\":\"leak\"}");
        foreach (var id in new[] { "..\\outside", "../outside", "session-..\\..\\outside", "C:\\Windows\\win", "" })
            Assert.Empty(await log.ReadSessionAsync(id));
    }

    [Fact]
    public async Task Clear_EmptiesThisSessionOnly()
    {
        string firstId;
        await using (var first = new FileLogService(_dir))
        {
            firstId = first.SessionId;
            await first.WriteAsync(new LogEntry { Message = "old" });
        }
        await using var log = new FileLogService(_dir);
        await log.WriteAsync(new LogEntry { Message = "now" });
        await log.FlushAsync();
        await log.ClearAsync();
        await log.WriteAsync(new LogEntry { Message = "after clear" });
        await log.FlushAsync();

        Assert.Single(await log.GetRecentAsync());
        Assert.Equal("after clear", (await log.ReadSessionAsync(log.SessionId)).Single().Message);
        Assert.Single(await log.ReadSessionAsync(firstId));
    }
}
