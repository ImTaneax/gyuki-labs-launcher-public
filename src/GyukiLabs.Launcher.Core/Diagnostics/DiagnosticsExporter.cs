using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Logging;

namespace GyukiLabs.Launcher.Core.Diagnostics;

/// <summary>
/// A support export: one zip with the system summary, the launcher settings and the logs of this and the
/// last sessions, every text through <see cref="DiagnosticsSanitizer"/>. No saves, no game files, nothing
/// from the game folder. Written to a temporary file and moved into place when complete.
/// </summary>
public sealed class DiagnosticsExporter
{
    private readonly IHardwareProvider _hardware;
    private readonly ILogService _logs;
    private readonly DiagnosticsSanitizer _sanitizer;
    private readonly string? _configPath;
    private readonly string _launcherVersion;

    public DiagnosticsExporter(IHardwareProvider hardware, ILogService logs, DiagnosticsSanitizer sanitizer, string? configPath, string launcherVersion)
    {
        _hardware = hardware;
        _logs = logs;
        _sanitizer = sanitizer;
        _configPath = configPath;
        _launcherVersion = launcherVersion;
    }

    /// <summary>Writes the export into <paramref name="outputDirectory"/>; returns the zip's path.</summary>
    public async Task<string> ExportAsync(string outputDirectory, int sessions = 3, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputDirectory);
        var name = $"GyukiLabs-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.zip";
        var final = Path.Combine(outputDirectory, name);
        var temp = final + ".partial";
        var hardware = await _hardware.DetectAsync(cancellationToken).ConfigureAwait(false);
        var sessionList = await _logs.ListSessionsAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                var summary = new
                {
                    exportedAtUtc = DateTimeOffset.UtcNow,
                    launcherVersion = _launcherVersion,
                    os = _sanitizer.Sanitize(hardware.OperatingSystem?.Name),
                    cpu = hardware.Cpu?.Model,
                    cpuCores = hardware.Cpu?.PhysicalCores,
                    cpuThreads = hardware.Cpu?.LogicalCores,
                    gpu = hardware.Gpu?.Name,
                    gpuDriver = hardware.Gpu?.DriverVersion,
                    memoryBytes = hardware.Memory?.PhysicalMemoryBytes,
                    memoryAvailableBytes = hardware.Memory?.AvailableMemoryBytes,
                    note = "Sanitized: profile path, user and computer names, e-mail addresses and secrets are replaced.",
                };
                Write(zip, "summary.json", JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }));

                if (!string.IsNullOrWhiteSpace(_configPath) && File.Exists(_configPath))
                    Write(zip, "launcher-settings.json", _sanitizer.Sanitize(await File.ReadAllTextAsync(_configPath, cancellationToken).ConfigureAwait(false)));

                foreach (var session in sessionList.Take(Math.Max(1, sessions)))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var entries = await _logs.ReadSessionAsync(session.Id, 5000, cancellationToken).ConfigureAwait(false);
                    var text = new StringBuilder();
                    foreach (var e in entries.Reverse())
                        text.Append(e.TimestampUtc.ToString("o")).Append('\t').Append(e.Level).Append('\t')
                            .Append(_sanitizer.Sanitize(e.Source)).Append('\t').Append(_sanitizer.Sanitize(e.Message)).Append('\n');
                    Write(zip, $"logs/{session.Id}.log", text.ToString());
                }
            }
            File.Move(temp, final);
            return final;
        }
        catch
        {
            try { File.Delete(temp); } catch { }
            throw;
        }
    }

    private static void Write(ZipArchive zip, string entryName, string content)
    {
        var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }
}
