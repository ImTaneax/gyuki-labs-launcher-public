using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Logging;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Diagnostics;

public sealed class DiagnosticsExportTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gyuki-diag-tests", Guid.NewGuid().ToString("N"));
    private static readonly DiagnosticsSanitizer Sanitizer = new(@"C:\Users\Jane Doe", "Jane Doe", "JANES-LAPTOP");

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private sealed class FakeHardware : IHardwareProvider
    {
        public Task<HardwareSnapshot> DetectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new HardwareSnapshot
            {
                Cpu = new CpuInformation { Model = "Test CPU" },
                Gpu = new GpuInformation { Name = "Test GPU" },
                Memory = new MemoryInformation { PhysicalMemoryBytes = 16UL << 30 },
            });
    }

    [Theory]
    [InlineData(@"C:\Users\Jane Doe\AppData\Local\game.log", "%USERPROFILE%\\AppData\\Local\\game.log")]
    [InlineData("C:/Users/Jane Doe/x", "%USERPROFILE%/x")]
    [InlineData("owner Jane Doe on JANES-LAPTOP", "owner <user> on <computer>")]
    [InlineData("mail me: jane.doe+test@example.com", "mail me: <email>")]
    [InlineData("token ghp_abcdefghijklmnopqrstuvwxyz0123456789", "token <secret>")]
    [InlineData("Authorization: Bearer abc.def.ghi-123456", "Authorization: Bearer <secret>")]
    [InlineData("password=hunter2 next", "password=<secret> next")]
    [InlineData("api_key: \"sk-live-1234567890abcdefghij\"", "api_key: <secret>")]
    public void Sanitize_ReplacesIdentifyingText(string input, string expected)
    {
        Assert.Equal(expected, Sanitizer.Sanitize(input));
    }

    [Theory]
    [InlineData("shader user_data=2 samplers", "shader user_data=2 samplers")]
    [InlineData(@"path=%USERPROFILE%\App", @"path=%USERPROFILE%\App")]
    [InlineData(@"C:\Users\User\x and User and Users", @"%USERPROFILE%\x and <user> and Users")]
    public void Sanitize_ReplacesAUserNamedUser_OnlyAsAWholeWord(string input, string expected) =>
        Assert.Equal(expected, new DiagnosticsSanitizer(@"C:\Users\User", "User", "PC-1234").Sanitize(input));

    [Fact]
    public void Sanitize_LeavesOrdinaryTextAlone()
    {
        const string text = "Runtime started: 30 fps target, VRAM budget 3367 MB";
        Assert.Equal(text, Sanitizer.Sanitize(text));
    }

    [Fact]
    public async Task Export_ContainsSummaryLogsAndSettings_WithNothingIdentifying()
    {
        var logDir = Path.Combine(_dir, "logs");
        await using (var old = new FileLogService(logDir))
        {
            await old.WriteAsync(new LogEntry { Level = "Error", Message = @"crash reading C:\Users\Jane Doe\saves\slot1 for jane@example.com" });
        }
        await using var log = new FileLogService(logDir);
        await log.WriteAsync(new LogEntry { Message = "token=abcdef1234567890 started on JANES-LAPTOP" });
        await log.FlushAsync();
        var config = Path.Combine(_dir, "launcher.json");
        File.WriteAllText(config, "{\"GameFolderPath\":\"C:\\\\Users\\\\Jane Doe\\\\Games\\\\GTA6\"}");

        var exporter = new DiagnosticsExporter(new FakeHardware(), log, Sanitizer, config, "0.1.0");
        var zipPath = await exporter.ExportAsync(Path.Combine(_dir, "out"));

        using var zip = ZipFile.OpenRead(zipPath);
        var names = zip.Entries.Select(e => e.FullName).ToList();
        Assert.Contains("summary.json", names);
        Assert.Contains("launcher-settings.json", names);
        Assert.Equal(2, names.Count(n => n.StartsWith("logs/")));
        var all = string.Join("\n", zip.Entries.Select(e => new StreamReader(e.Open()).ReadToEnd()));
        Assert.Contains("Test GPU", all);
        Assert.Contains("crash reading", all);
        foreach (var leak in new[] { "Jane Doe", "Jane%20Doe", "JANES-LAPTOP", "jane@example.com", "abcdef1234567890" })
            Assert.DoesNotContain(leak, all, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(Directory.GetFiles(Path.Combine(_dir, "out"), "*.partial"));
    }
}
