using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>
/// Backups as folders under one root: <c>&lt;root&gt;/&lt;id&gt;/content</c> plus <c>manifest.json</c> with
/// every file's size and SHA-256. Work runs off the caller's thread, one operation at a time.
///
/// Restore rules (none of them can be skipped):
/// the selected backup only; the user's confirmation; the runtime stopped; canonical paths without reparse
/// points, outside the backup store and not a system or profile root, not the game installation; the
/// backup verified file by file before anything is touched; the data staged beside the target and verified
/// again; then the existing target is renamed (kept, never deleted) and the staged data renamed into place,
/// with the old data moved back if that fails.
/// </summary>
public sealed class FileBackupService : IBackupService
{
    private const int FormatVersion = 2;
    private const int BufferSize = 1 << 20;
    public const string StagingMarker = ".gyuki-restore-";
    public const string PartialSuffix = ".partial";
    public const string PreviousMarker = ".pre-restore-";

    private readonly string _backupRoot;
    private readonly Func<bool> _isRuntimeRunning;
    private readonly Func<IEnumerable<string>> _protectedPaths;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <param name="backupRoot">Where backups are kept.</param>
    /// <param name="isRuntimeRunning">Whether the game runtime runs now (restores are refused then).</param>
    /// <param name="protectedPaths">Asked at each restore: folders a restore must never replace, nor any folder holding them (the
    /// game installation).</param>
    public FileBackupService(string backupRoot, Func<bool>? isRuntimeRunning = null, Func<IEnumerable<string>>? protectedPaths = null)
    {
        if (string.IsNullOrWhiteSpace(backupRoot)) throw new ArgumentException("Backup root missing.", nameof(backupRoot));
        _backupRoot = BackupPathGuard.Canonical(backupRoot);
        _isRuntimeRunning = isRuntimeRunning ?? (() => false);
        _protectedPaths = protectedPaths ?? (() => Array.Empty<string>());
        Directory.CreateDirectory(_backupRoot);
    }

    public string BackupRoot => _backupRoot;

    public Task<BackupInfo> CreateAsync(string sourcePath, CancellationToken cancellationToken = default) =>
        Run(() => Create(sourcePath, cancellationToken), cancellationToken,
            e => new BackupInfo { SourcePath = sourcePath ?? string.Empty, Status = "Failed", Error = e });

    public Task<IReadOnlyList<BackupInfo>> ListAsync(CancellationToken cancellationToken = default) =>
        Run<IReadOnlyList<BackupInfo>>(List, cancellationToken, _ => Array.Empty<BackupInfo>());

    public Task<BackupInfo> VerifyAsync(string backupId, CancellationToken cancellationToken = default) =>
        Run(() => Verify(backupId, cancellationToken), cancellationToken,
            e => new BackupInfo { Id = backupId ?? string.Empty, Status = "Failed", Error = e });

    public Task<RestoreResult> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken = default) =>
        Run(() => Restore(request, cancellationToken), cancellationToken,
            e => new RestoreResult { Outcome = RestoreOutcome.Failed, BackupId = request?.BackupId ?? string.Empty, Error = e });

    private async Task<T> Run<T>(Func<T> work, CancellationToken token, Func<string, T> failed)
    {
        try
        {
            await _gate.WaitAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return failed("Cancelled.");
        }
        try
        {
            return await Task.Run(work, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return failed(ex.Message);
        }
        finally
        {
            _gate.Release();
        }
    }

    // ---------------------------------------------------------------- create

    private BackupInfo Create(string sourcePath, CancellationToken token)
    {
        BackupInfo Fail(string why) => new() { SourcePath = sourcePath ?? string.Empty, Status = "Failed", Error = why };
        if (string.IsNullOrWhiteSpace(sourcePath)) return Fail("Source path missing.");
        var source = BackupPathGuard.Canonical(sourcePath);
        var isFile = File.Exists(source);
        if (!isFile && !Directory.Exists(source)) return Fail("Source path does not exist.");
        if (BackupPathGuard.IsForbiddenRoot(source)) return Fail("Refusing to back up a drive, system or profile root.");
        if (BackupPathGuard.Overlap(source, _backupRoot)) return Fail("Source and backup store overlap.");
        if (BackupPathGuard.HasReparsePointOnPath(source)) return Fail("Source path contains a junction or symbolic link.");

        var files = isFile ? new List<string> { source } : EnumerateFilesRejectingLinks(source);
        if (files is null) return Fail("Source contains a junction or symbolic link.");
        var baseDir = isFile ? Path.GetDirectoryName(source)! : source;

        var id = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8];
        var finalDir = Path.Combine(_backupRoot, id);
        var partialDir = finalDir + PartialSuffix;
        try
        {
            var contentDir = Path.Combine(partialDir, "content");
            Directory.CreateDirectory(contentDir);
            var entries = new List<ManifestFile>();
            long total = 0;
            foreach (var file in files.OrderBy(f => Path.GetRelativePath(baseDir, f).Replace('\\', '/'), StringComparer.OrdinalIgnoreCase))
            {
                token.ThrowIfCancellationRequested();
                var rel = Path.GetRelativePath(baseDir, file).Replace('\\', '/');
                var dest = Path.Combine(contentDir, rel.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                var (size, hash) = CopyHashing(file, dest, token);
                entries.Add(new ManifestFile { Path = rel, Size = size, Sha256 = hash });
                total += size;
            }

            var manifest = new Manifest
            {
                FormatVersion = FormatVersion,
                Id = id,
                SourcePath = source,
                SourceKind = isFile ? "File" : "Directory",
                CreatedAtUtc = DateTimeOffset.UtcNow,
                SizeBytes = total,
                Hash = AggregateHash(contentDir, entries.Select(e => e.Path), token),
                Files = entries,
            };
            // The copy read back once: what is kept is what was read.
            var check = CheckContent(contentDir, manifest, token);
            if (check is not null) throw new IOException("Backup copy does not verify: " + check);
            File.WriteAllText(Path.Combine(partialDir, "manifest.json"), JsonSerializer.Serialize(manifest, JsonOptions));
            Directory.Move(partialDir, finalDir);
            return ToInfo(manifest, finalDir, "Created");
        }
        catch (OperationCanceledException)
        {
            DeleteOwned(partialDir, PartialSuffix);
            return Fail("Cancelled.");
        }
        catch (Exception ex)
        {
            DeleteOwned(partialDir, PartialSuffix);
            return Fail(ex.Message);
        }
    }

    // ---------------------------------------------------------------- list / verify

    private IReadOnlyList<BackupInfo> List()
    {
        var list = new List<BackupInfo>();
        foreach (var dir in Directory.GetDirectories(_backupRoot))
        {
            var id = Path.GetFileName(dir);
            if (!BackupPathGuard.IsValidBackupId(id)) continue;
            var manifest = ReadManifest(dir);
            if (manifest is not null) list.Add(ToInfo(manifest, dir, manifest.Status ?? "Created"));
        }
        return list.OrderByDescending(b => b.CreatedAtUtc).ThenByDescending(b => b.Id, StringComparer.Ordinal).ToList();
    }

    private BackupInfo Verify(string backupId, CancellationToken token)
    {
        if (!TryOpen(backupId, out var dir, out var manifest, out var why))
            return new BackupInfo { Id = backupId ?? string.Empty, Status = "Failed", Error = why };
        var problem = CheckContent(Path.Combine(dir, "content"), manifest!, token);
        var info = ToInfo(manifest!, dir, problem is null ? "Verified" : "Corrupt");
        info.Error = problem;
        return info;
    }

    // ---------------------------------------------------------------- restore

    private RestoreResult Restore(RestoreRequest request, CancellationToken token)
    {
        if (request is null) return RestoreResult.Refuse(string.Empty, string.Empty, "No restore request.");
        var id = request.BackupId;
        if (!request.UserConfirmed) return RestoreResult.Refuse(id, request.TargetPath ?? string.Empty, "Restore needs the user's confirmation.");
        if (!TryOpen(id, out var dir, out var manifest, out var why)) return RestoreResult.Refuse(id, request.TargetPath ?? string.Empty, why!);
        if (_isRuntimeRunning()) return RestoreResult.Refuse(id, request.TargetPath ?? string.Empty, "Stop the game before restoring.");

        if (manifest!.FormatVersion < FormatVersion || manifest.Files.Count == 0 && manifest.SizeBytes > 0)
            return RestoreResult.Refuse(id, request.TargetPath ?? string.Empty, "Backup was made by an older launcher (no file list): it can be verified, not restored. Create a new backup.");
        if (string.IsNullOrWhiteSpace(manifest.SourcePath)) return RestoreResult.Refuse(id, string.Empty, "Backup names no source path.");
        var target = BackupPathGuard.Canonical(string.IsNullOrWhiteSpace(request.TargetPath) ? manifest.SourcePath : request.TargetPath!);
        if (!BackupPathGuard.SamePath(target, manifest.SourcePath) && !request.AllowDifferentTarget)
            return RestoreResult.Refuse(id, target, "Target differs from the backup's source; confirm a different target explicitly.");
        var refusal = CheckTarget(target, manifest);
        if (refusal is not null) return RestoreResult.Refuse(id, target, refusal);

        // Nothing is touched before the backup verifies.
        var contentDir = Path.Combine(dir, "content");
        var problem = CheckContent(contentDir, manifest, token);
        if (problem is not null)
            return new RestoreResult { Outcome = RestoreOutcome.VerificationFailed, BackupId = id, TargetPath = target, Error = problem };

        var parent = Path.GetDirectoryName(target)!;
        var name = Path.GetFileName(target);
        Directory.CreateDirectory(parent);
        var staging = Path.Combine(parent, "." + name + StagingMarker + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            Stage(contentDir, manifest, staging, token);
            token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            DeleteOwned(staging, StagingMarker);
            return new RestoreResult { Outcome = RestoreOutcome.Cancelled, BackupId = id, TargetPath = target, Error = "Cancelled before anything was replaced." };
        }
        catch (Exception ex)
        {
            DeleteOwned(staging, StagingMarker);
            return new RestoreResult { Outcome = RestoreOutcome.Failed, BackupId = id, TargetPath = target, Error = "Staging failed, nothing was replaced: " + ex.Message };
        }

        // The swap: two renames on one volume. The old data is kept.
        string? previous = null;
        var existed = File.Exists(target) || Directory.Exists(target);
        if (existed)
        {
            previous = Path.Combine(parent, name + PreviousMarker + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..4]);
            try
            {
                MovePath(target, previous);
            }
            catch (Exception ex)
            {
                DeleteOwned(staging, StagingMarker);
                return new RestoreResult { Outcome = RestoreOutcome.Failed, BackupId = id, TargetPath = target, Error = "The current data could not be moved aside (in use?); nothing was replaced: " + ex.Message };
            }
        }
        try
        {
            MovePath(staging, target);
        }
        catch (Exception ex)
        {
            var rollback = "";
            if (previous is not null)
            {
                try { MovePath(previous, target); }
                catch (Exception back) { rollback = $" Rolling back failed too: the previous data is intact at {previous} ({back.Message})."; }
            }
            DeleteOwned(staging, StagingMarker);
            return new RestoreResult
            {
                Outcome = RestoreOutcome.Failed, BackupId = id, TargetPath = target,
                PreviousDataPath = string.IsNullOrEmpty(rollback) ? null : previous,
                Error = "Putting the restored data in place failed: " + ex.Message + (string.IsNullOrEmpty(rollback) ? " The previous data was put back." : rollback),
            };
        }
        return new RestoreResult { Outcome = RestoreOutcome.Restored, BackupId = id, TargetPath = target, PreviousDataPath = previous };
    }

    private string? CheckTarget(string target, Manifest manifest)
    {
        if (BackupPathGuard.IsForbiddenRoot(target)) return "Refusing to restore over a drive, system or profile root.";
        if (BackupPathGuard.Overlap(target, _backupRoot)) return "Target and backup store overlap.";
        if (BackupPathGuard.HasReparsePointOnPath(target)) return "Target path contains a junction or symbolic link.";
        foreach (var p in _protectedPaths().Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            if (BackupPathGuard.IsSameOrInside(p, target)) return "Refusing to replace the game installation or a folder holding it.";
        }
        var name = Path.GetFileName(target);
        if (string.IsNullOrEmpty(name)) return "Target has no name.";
        if (manifest.SourceKind == "File" && Directory.Exists(target)) return "Backup is of a file, the target is a folder.";
        if (manifest.SourceKind != "File" && File.Exists(target)) return "Backup is of a folder, the target is a file.";
        return null;
    }

    private static void Stage(string contentDir, Manifest manifest, string staging, CancellationToken token)
    {
        if (manifest.SourceKind == "File")
        {
            var only = manifest.Files.Single();
            CopyHashing(Path.Combine(contentDir, only.Path.Replace('/', Path.DirectorySeparatorChar)), staging, token);
            var (size, hash) = HashFile(staging, token);
            if (size != only.Size || !string.Equals(hash, only.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Staged file does not verify.");
            return;
        }
        Directory.CreateDirectory(staging);
        foreach (var f in manifest.Files)
        {
            token.ThrowIfCancellationRequested();
            var dest = Path.Combine(staging, f.Path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            CopyHashing(Path.Combine(contentDir, f.Path.Replace('/', Path.DirectorySeparatorChar)), dest, token);
        }
        var problem = CheckContent(staging, manifest, token);
        if (problem is not null) throw new IOException("Staged data does not verify: " + problem);
    }

    // ---------------------------------------------------------------- helpers

    private bool TryOpen(string backupId, out string dir, out Manifest? manifest, out string? why)
    {
        dir = string.Empty;
        manifest = null;
        why = null;
        if (!BackupPathGuard.IsValidBackupId(backupId)) { why = "Invalid backup id."; return false; }
        dir = Path.Combine(_backupRoot, backupId);
        if (!BackupPathGuard.IsSameOrInside(dir, _backupRoot) || !Directory.Exists(dir)) { why = "Backup not found."; return false; }
        if (BackupPathGuard.HasReparsePointOnPath(dir)) { why = "Backup folder is a junction or symbolic link."; return false; }
        manifest = ReadManifest(dir);
        if (manifest is null) { why = "Backup manifest missing or unreadable."; return false; }
        if (!string.Equals(manifest.Id, backupId, StringComparison.Ordinal)) { why = "Backup manifest names another id."; return false; }
        return true;
    }

    /// <summary>Null when the folder holds exactly the manifest's files with their sizes and hashes.</summary>
    private static string? CheckContent(string contentDir, Manifest manifest, CancellationToken token)
    {
        if (!Directory.Exists(contentDir)) return "Backup content missing.";
        if (manifest.Files is null || manifest.Files.Count == 0)
        {
            // Format 1 (no file list): the aggregate hash only.
            if (string.IsNullOrEmpty(manifest.Hash)) return "Backup has no hash to verify against.";
            var rels = Directory.GetFiles(contentDir, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(contentDir, f).Replace('\\', '/'));
            return string.Equals(AggregateHash(contentDir, rels, token), manifest.Hash, StringComparison.OrdinalIgnoreCase) ? null : "Hash mismatch.";
        }
        var onDisk = EnumerateFilesRejectingLinks(contentDir);
        if (onDisk is null) return "Backup content contains a junction or symbolic link.";
        var expected = new HashSet<string>(manifest.Files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
        foreach (var f in onDisk)
        {
            var rel = Path.GetRelativePath(contentDir, f).Replace('\\', '/');
            if (!expected.Contains(rel)) return "Unexpected file: " + rel;
        }
        foreach (var f in manifest.Files)
        {
            token.ThrowIfCancellationRequested();
            if (f.Path.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(f.Path)) return "Unsafe path in manifest: " + f.Path;
            var path = Path.Combine(contentDir, f.Path.Replace('/', Path.DirectorySeparatorChar));
            if (!BackupPathGuard.IsSameOrInside(path, contentDir)) return "Unsafe path in manifest: " + f.Path;
            if (!File.Exists(path)) return "Missing file: " + f.Path;
            var (size, hash) = HashFile(path, token);
            if (size != f.Size) return "Size mismatch: " + f.Path;
            if (!string.Equals(hash, f.Sha256, StringComparison.OrdinalIgnoreCase)) return "Hash mismatch: " + f.Path;
        }
        if (!string.IsNullOrEmpty(manifest.Hash)
            && !string.Equals(AggregateHash(contentDir, manifest.Files.Select(f => f.Path), token), manifest.Hash, StringComparison.OrdinalIgnoreCase))
            return "Hash mismatch.";
        return null;
    }

    /// <summary>
    /// Every file below <paramref name="root"/>; null if a junction or symbolic link is met (they are never
    /// followed or copied).
    /// </summary>
    private static List<string>? EnumerateFilesRejectingLinks(string root)
    {
        var result = new List<string>();
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(root));
        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            foreach (var entry in dir.EnumerateFileSystemInfos())
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) return null;
                if (entry is DirectoryInfo sub) pending.Push(sub);
                else result.Add(entry.FullName);
            }
        }
        return result;
    }

    /// <summary>
    /// The hash over the files in this order: each file's relative path (UTF-8) then its bytes, read in
    /// chunks. (Same value as format 1, which read whole files into memory.)
    /// </summary>
    private static string AggregateHash(string contentDir, IEnumerable<string> relativePaths, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        foreach (var rel in relativePaths.OrderBy(r => r, StringComparer.OrdinalIgnoreCase))
        {
            token.ThrowIfCancellationRequested();
            hash.AppendData(Encoding.UTF8.GetBytes(rel));
            using var stream = new FileStream(Path.Combine(contentDir, rel.Replace('/', Path.DirectorySeparatorChar)), FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan);
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0) hash.AppendData(buffer, 0, read);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static (long Size, string Hash) HashFile(string path, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        long size = 0;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan);
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            token.ThrowIfCancellationRequested();
            hash.AppendData(buffer, 0, read);
            size += read;
        }
        return (size, Convert.ToHexString(hash.GetHashAndReset()));
    }

    /// <summary>Copies in chunks, hashing what was read; never overwrites (destinations are new).</summary>
    private static (long Size, string Hash) CopyHashing(string from, string to, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BufferSize];
        long size = 0;
        using (var input = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan))
        using (var output = new FileStream(to, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize))
        {
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                token.ThrowIfCancellationRequested();
                hash.AppendData(buffer, 0, read);
                output.Write(buffer, 0, read);
                size += read;
            }
            output.Flush(flushToDisk: true);
        }
        File.SetLastWriteTimeUtc(to, File.GetLastWriteTimeUtc(from));
        return (size, Convert.ToHexString(hash.GetHashAndReset()));
    }

    private static void MovePath(string from, string to)
    {
        if (Directory.Exists(from)) Directory.Move(from, to);
        else File.Move(from, to);
    }

    /// <summary>
    /// Removes a staging or partial path this service made (its name carries the marker); anything else is
    /// left alone.
    /// </summary>
    private static void DeleteOwned(string path, string marker)
    {
        try
        {
            if (!Path.GetFileName(path).Contains(marker, StringComparison.Ordinal)) return;
            if (Directory.Exists(path))
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return;
                Directory.Delete(path, recursive: true);
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Left behind: a marked leftover, never user data.
        }
    }

    private static Manifest? ReadManifest(string backupDir)
    {
        var path = Path.Combine(backupDir, "manifest.json");
        if (!File.Exists(path)) return null;
        try
        {
            var m = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path));
            if (m is null || string.IsNullOrEmpty(m.Id)) return null;
            m.Files ??= new List<ManifestFile>();
            if (string.IsNullOrEmpty(m.SourceKind)) m.SourceKind = "Directory";
            return m;
        }
        catch
        {
            return null;
        }
    }

    private static BackupInfo ToInfo(Manifest m, string dir, string status) => new()
    {
        Id = m.Id,
        SourcePath = m.SourcePath ?? string.Empty,
        BackupPath = dir,
        CreatedAtUtc = m.CreatedAtUtc,
        SizeBytes = m.SizeBytes,
        Status = status,
    };

    internal sealed class Manifest
    {
        public int FormatVersion { get; set; } = 1;
        public string Id { get; set; } = string.Empty;
        public string? SourcePath { get; set; }
        public string? SourceKind { get; set; }
        public string? BackupPath { get; set; }
        public DateTimeOffset CreatedAtUtc { get; set; }
        public long SizeBytes { get; set; }
        public string? Status { get; set; }
        public string? Hash { get; set; }
        [JsonPropertyName("Files")] public List<ManifestFile> Files { get; set; } = new();
    }

    internal sealed class ManifestFile
    {
        public string Path { get; set; } = string.Empty;
        public long Size { get; set; }
        public string Sha256 { get; set; } = string.Empty;
    }
}
