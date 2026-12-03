using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Backups;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Backups;

/// <summary>
/// Backup and restore against synthetic folders under the temp directory only (never real game data).
/// </summary>
public sealed class FileBackupServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "gyuki-backup-tests", Guid.NewGuid().ToString("N"));
    private readonly string _store;
    private readonly string _saves;
    private bool _running;
    private readonly List<string> _protected = new();

    public FileBackupServiceTests()
    {
        _store = Path.Combine(_root, "store");
        _saves = Path.Combine(_root, "data", "saves");
        Directory.CreateDirectory(Path.Combine(_saves, "slot1"));
        File.WriteAllText(Path.Combine(_saves, "slot1", "save.dat"), "original save");
        File.WriteAllText(Path.Combine(_saves, "profile.json"), "{\"a\":1}");
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
    }

    private FileBackupService Service() => new(_store, () => _running, () => _protected);

    private static Dictionary<string, string> Snapshot(string dir) =>
        Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(dir, f), File.ReadAllText, StringComparer.OrdinalIgnoreCase);

    private async Task<BackupInfo> Backup(FileBackupService s)
    {
        var b = await s.CreateAsync(_saves);
        Assert.Equal("Created", b.Status);
        return b;
    }

    private static RestoreRequest Confirmed(string id, string? target = null, bool other = false) =>
        new() { BackupId = id, TargetPath = target, UserConfirmed = true, AllowDifferentTarget = other };

    [Fact]
    public async Task Restore_ReplacesTarget_AndKeepsPreviousData()
    {
        var s = Service();
        var b = await Backup(s);
        var original = Snapshot(_saves);
        File.WriteAllText(Path.Combine(_saves, "slot1", "save.dat"), "changed");
        File.WriteAllText(Path.Combine(_saves, "new.txt"), "added later");

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.True(r.Succeeded, r.Error);
        Assert.Equal(original, Snapshot(_saves));
        Assert.NotNull(r.PreviousDataPath);
        Assert.Equal("changed", File.ReadAllText(Path.Combine(r.PreviousDataPath!, "slot1", "save.dat")));
        Assert.True(File.Exists(Path.Combine(r.PreviousDataPath!, "new.txt")));
        Assert.Empty(Directory.GetFileSystemEntries(Path.GetDirectoryName(_saves)!, "*" + FileBackupService.StagingMarker + "*"));
    }

    [Fact]
    public async Task Restore_WithoutConfirmation_ChangesNothing()
    {
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(Path.Combine(_saves, "profile.json"), "mine");
        var before = Snapshot(_saves);

        var r = await s.RestoreAsync(new RestoreRequest { BackupId = b.Id, UserConfirmed = false });

        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
        Assert.Equal(before, Snapshot(_saves));
    }

    [Fact]
    public async Task Restore_WhileRuntimeRuns_ChangesNothing()
    {
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(Path.Combine(_saves, "profile.json"), "mine");
        var before = Snapshot(_saves);
        _running = true;

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
        Assert.Contains("Stop the game", r.Error);
        Assert.Equal(before, Snapshot(_saves));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("..\\..\\data")]
    [InlineData("../store")]
    [InlineData("20260101-000000-ZZZZZZZZ")]
    [InlineData("20260101-000000-abcd1234\\..\\..")]
    [InlineData("C:\\Windows")]
    public async Task Restore_RejectsUnsafeIds(string id)
    {
        var s = Service();
        await Backup(s);
        var before = Snapshot(_saves);

        var r = await s.RestoreAsync(Confirmed(id));
        var v = await s.VerifyAsync(id);

        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
        Assert.Equal("Failed", v.Status);
        Assert.Equal(before, Snapshot(_saves));
    }

    [Fact]
    public async Task Restore_OfCorruptedBackup_ChangesNothing()
    {
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(Path.Combine(b.BackupPath, "content", "slot1", "save.dat"), "tampered");
        File.WriteAllText(Path.Combine(_saves, "profile.json"), "mine");
        var before = Snapshot(_saves);

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.Equal(RestoreOutcome.VerificationFailed, r.Outcome);
        Assert.Equal(before, Snapshot(_saves));
        Assert.Equal("Corrupt", (await s.VerifyAsync(b.Id)).Status);
    }

    [Fact]
    public async Task Restore_WithInjectedFile_ChangesNothing()
    {
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(Path.Combine(b.BackupPath, "content", "extra.exe"), "not ours");
        var before = Snapshot(_saves);

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.Equal(RestoreOutcome.VerificationFailed, r.Outcome);
        Assert.Contains("Unexpected file", r.Error);
        Assert.Equal(before, Snapshot(_saves));
    }

    [Fact]
    public async Task Restore_ManifestWithTraversal_ChangesNothing()
    {
        var s = Service();
        var b = await Backup(s);
        var manifestPath = Path.Combine(b.BackupPath, "manifest.json");
        var node = JsonNode.Parse(File.ReadAllText(manifestPath))!;
        node["Files"]![0]!["Path"] = "../../evil.txt";
        File.WriteAllText(manifestPath, node.ToJsonString());
        var before = Snapshot(_saves);

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.NotEqual(RestoreOutcome.Restored, r.Outcome);
        Assert.Equal(before, Snapshot(_saves));
        Assert.False(File.Exists(Path.Combine(_root, "evil.txt")));
    }

    [Fact]
    public async Task Restore_ManifestPointingAtOtherSource_IsRefusedWithoutExplicitTarget()
    {
        var s = Service();
        var b = await Backup(s);
        var elsewhere = Path.Combine(_root, "elsewhere");
        Directory.CreateDirectory(elsewhere);
        File.WriteAllText(Path.Combine(elsewhere, "keep.txt"), "keep");

        var refused = await s.RestoreAsync(Confirmed(b.Id, elsewhere));
        Assert.Equal(RestoreOutcome.Refused, refused.Outcome);
        Assert.Equal("keep", File.ReadAllText(Path.Combine(elsewhere, "keep.txt")));

        var done = await s.RestoreAsync(Confirmed(b.Id, elsewhere, other: true));
        Assert.True(done.Succeeded, done.Error);
        Assert.Equal("original save", File.ReadAllText(Path.Combine(elsewhere, "slot1", "save.dat")));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(done.PreviousDataPath!, "keep.txt")));
    }

    [Fact]
    public async Task Restore_IntoBackupStore_IsRefused()
    {
        var s = Service();
        var b = await Backup(s);
        var inside = Path.Combine(_store, "x");

        var r = await s.RestoreAsync(Confirmed(b.Id, inside, other: true));

        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
        Assert.False(Directory.Exists(inside));
    }

    [Fact]
    public async Task Restore_OverProtectedGameFolder_IsRefused()
    {
        var s = Service();
        var b = await Backup(s);
        var game = Path.Combine(_root, "Games", "GTA6");
        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(game, "game.exe"), "binary");
        _protected.Add(game);

        foreach (var target in new[] { game, Path.Combine(_root, "Games") })
        {
            var r = await s.RestoreAsync(Confirmed(b.Id, target, other: true));
            Assert.Equal(RestoreOutcome.Refused, r.Outcome);
        }
        Assert.Equal("binary", File.ReadAllText(Path.Combine(game, "game.exe")));
    }

    [Fact]
    public async Task Restore_DriveRoot_IsRefused()
    {
        var s = Service();
        var b = await Backup(s);
        var root = Path.GetPathRoot(_root)!;

        var r = await s.RestoreAsync(Confirmed(b.Id, root, other: true));

        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
    }

    [Fact]
    public async Task Restore_TakesTheSelectedBackup_NotTheLatest()
    {
        var s = Service();
        var older = await Backup(s);
        File.WriteAllText(Path.Combine(_saves, "slot1", "save.dat"), "second state");
        await Task.Delay(1100);
        var newer = await Backup(s);
        Assert.Equal(newer.Id, (await s.ListAsync()).First().Id);

        var r = await s.RestoreAsync(Confirmed(older.Id));

        Assert.True(r.Succeeded, r.Error);
        Assert.Equal("original save", File.ReadAllText(Path.Combine(_saves, "slot1", "save.dat")));
    }

    [Fact]
    public async Task FileBackup_RoundTrips()
    {
        var s = Service();
        var file = Path.Combine(_saves, "profile.json");
        var b = await s.CreateAsync(file);
        Assert.Equal("Created", b.Status);
        File.WriteAllText(file, "broken");

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.True(r.Succeeded, r.Error);
        Assert.Equal("{\"a\":1}", File.ReadAllText(file));
        Assert.Equal("broken", File.ReadAllText(r.PreviousDataPath!));
    }

    [Fact]
    public async Task Create_RejectsOverlapWithStore()
    {
        var s = Service();
        Assert.Equal("Failed", (await s.CreateAsync(_root)).Status);
        Assert.Equal("Failed", (await s.CreateAsync(_store)).Status);
    }

    [Fact]
    public async Task Create_RejectsJunctionInSource()
    {
        var outside = Path.Combine(_root, "outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "secret.txt"), "x");
        if (!MakeJunction(Path.Combine(_saves, "link"), outside)) return; // mklink unavailable: nothing to test here

        var b = await Service().CreateAsync(_saves);

        Assert.Equal("Failed", b.Status);
        Assert.Contains("junction", b.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(Directory.GetDirectories(_store));
    }

    [Fact]
    public async Task Restore_ThroughJunctionTarget_IsRefused()
    {
        var s = Service();
        var b = await Backup(s);
        var real = Path.Combine(_root, "real");
        Directory.CreateDirectory(real);
        var link = Path.Combine(_root, "linked");
        if (!MakeJunction(link, real)) return;

        var r = await s.RestoreAsync(Confirmed(b.Id, Path.Combine(link, "saves"), other: true));

        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
        Assert.Empty(Directory.GetFileSystemEntries(real));
    }

    [Fact]
    public async Task Restore_Cancelled_ChangesNothing_AndLeavesNoStaging()
    {
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(Path.Combine(_saves, "profile.json"), "mine");
        var before = Snapshot(_saves);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var r = await s.RestoreAsync(Confirmed(b.Id), cts.Token);

        Assert.NotEqual(RestoreOutcome.Restored, r.Outcome);
        Assert.Equal(before, Snapshot(_saves));
        Assert.Empty(Directory.GetFileSystemEntries(Path.GetDirectoryName(_saves)!, "*" + FileBackupService.StagingMarker + "*"));
    }

    [Fact]
    public async Task Restore_WhenTargetIsInUse_KeepsTargetAndCleansStaging()
    {
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(Path.Combine(_saves, "profile.json"), "mine");
        var before = Snapshot(_saves);
        RestoreResult r;
        using (new FileStream(Path.Combine(_saves, "slot1", "save.dat"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            r = await s.RestoreAsync(Confirmed(b.Id));
        }

        Assert.Equal(RestoreOutcome.Failed, r.Outcome);
        Assert.Equal(before, Snapshot(_saves));
        Assert.Empty(Directory.GetFileSystemEntries(Path.GetDirectoryName(_saves)!, "*" + FileBackupService.StagingMarker + "*"));
        Assert.Empty(Directory.GetFileSystemEntries(Path.GetDirectoryName(_saves)!, "*" + FileBackupService.PreviousMarker + "*"));
    }

    [Fact]
    public async Task LegacyBackupWithoutFileList_VerifiesButIsNotRestored()
    {
        var s = Service();
        var b = await Backup(s);
        var manifestPath = Path.Combine(b.BackupPath, "manifest.json");
        var node = JsonNode.Parse(File.ReadAllText(manifestPath))!.AsObject();
        node.Remove("Files");
        node["FormatVersion"] = 1;
        File.WriteAllText(manifestPath, node.ToJsonString());

        Assert.Equal("Verified", (await s.VerifyAsync(b.Id)).Status);
        var r = await s.RestoreAsync(Confirmed(b.Id));
        Assert.Equal(RestoreOutcome.Refused, r.Outcome);
    }

    [Fact]
    public async Task LargeFile_RoundTrips_WithStreamingHash()
    {
        var big = Path.Combine(_saves, "big.bin");
        var bytes = new byte[48 * 1024 * 1024 + 123];
        new Random(7).NextBytes(bytes);
        File.WriteAllBytes(big, bytes);
        var s = Service();
        var b = await Backup(s);
        File.WriteAllText(big, "x");

        var r = await s.RestoreAsync(Confirmed(b.Id));

        Assert.True(r.Succeeded, r.Error);
        Assert.True(File.ReadAllBytes(big).AsSpan().SequenceEqual(bytes));
    }

    [Fact]
    public async Task Verify_FreshBackup_IsVerified()
    {
        var s = Service();
        var b = await Backup(s);
        Assert.Equal("Verified", (await s.VerifyAsync(b.Id)).Status);
    }

    private static bool MakeJunction(string link, string target)
    {
        var p = System.Diagnostics.Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        })!;
        p.WaitForExit(10000);
        return p.ExitCode == 0 && Directory.Exists(link);
    }
}
