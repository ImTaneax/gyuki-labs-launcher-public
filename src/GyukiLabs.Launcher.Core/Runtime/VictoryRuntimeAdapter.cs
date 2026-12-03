using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Logging;

namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Adapter fuer die VIctory Runtime.
/// Startbefehl (aus der aktuellen VIctory-Quelltextanalyse abgeleitet):
/// <c>victory run --execute --console &lt;console&gt; "&lt;gameExe&gt;"</c>
/// Shader-Befehl:
/// <c>victory shaders "&lt;gameFolder&gt;"</c>
/// </summary>
public sealed class VictoryRuntimeAdapter : IRuntimeAdapter
{
    private string _executablePath;
    private readonly ILogService? _logService;
    private readonly Func<string, IReadOnlyList<string>, ProcessStartInfo>? _startInfoBuilder;

    public VictoryRuntimeAdapter(string executablePath, ILogService? logService = null, Func<string, IReadOnlyList<string>, ProcessStartInfo>? startInfoBuilder = null)
    {
        _executablePath = executablePath;
        _logService = logService;
        _startInfoBuilder = startInfoBuilder;
    }

    public string ExecutablePath => _executablePath;

    public void SetExecutablePath(string executablePath)
    {
        _executablePath = executablePath ?? string.Empty;
        Installed = null;
    }

    public RuntimeDescriptor? Installed { get; private set; }

    public Task<RuntimeDescriptor?> GetInstalledAsync(CancellationToken cancellationToken = default)
    {
        if (Installed is not null)
        {
            return Task.FromResult<RuntimeDescriptor?>(Installed);
        }

        if (!IsPlausibleRuntimeExecutable(_executablePath))
        {
            return Task.FromResult<RuntimeDescriptor?>(null);
        }

        var version = DetectVersion();
        var capabilities = DetectCapabilities(version);

        Installed = new RuntimeDescriptor
        {
            Identifier = "victory",
            DisplayName = "VIctory",
            Version = version,
            Channel = DetectChannel(version),
            IsInstalled = true,
            ExecutablePath = _executablePath,
            Capabilities = capabilities,
        };

        return Task.FromResult<RuntimeDescriptor?>(Installed);
    }

    public Task<IReadOnlyList<RuntimeDescriptor>> GetAvailableAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RuntimeDescriptor> available = Installed is null
            ? Array.Empty<RuntimeDescriptor>()
            : new[] { Installed };
        return Task.FromResult(available);
    }

    public RuntimeLaunchResult Launch(RuntimeLaunchOptions options)
    {
        var result = new RuntimeLaunchResult();
        try
        {
            var args = new List<string> { "run", "--execute", "--console", options.Console, options.GameExecutablePath };
            var startInfo = _startInfoBuilder?.Invoke(options.RuntimeExecutablePath, args) ?? BuildStartInfo(options.RuntimeExecutablePath, args, options.WorkingDirectory);
            startInfo.RedirectStandardOutput = false;
            startInfo.RedirectStandardError = false;
            if (string.IsNullOrWhiteSpace(startInfo.WorkingDirectory))
                startInfo.WorkingDirectory = Path.GetDirectoryName(options.RuntimeExecutablePath) ?? string.Empty;
            foreach (var kvp in options.EnvironmentVariables)
            {
                startInfo.EnvironmentVariables[kvp.Key] = kvp.Value;
            }

            using var process = System.Diagnostics.Process.Start(startInfo);
            result.Success = process is not null;
            result.ProcessId = process?.Id;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    public async Task<RuntimePreparationResult> PrepareShadersAsync(
        RuntimePreparationOptions options,
        CancellationToken cancellationToken = default)
    {
        var result = new RuntimePreparationResult();
        System.Diagnostics.Process? process = null;
        try
        {
            var args = new List<string> { "shaders", options.GameFolderPath };
            var startInfo = _startInfoBuilder?.Invoke(_executablePath, args) ?? BuildStartInfo(_executablePath, args, options.WorkingDirectory);

            process = System.Diagnostics.Process.Start(startInfo);
            if (process is null)
            {
                result.Success = false;
                result.ErrorMessage = "Shader preparation could not start the runtime process.";
                return result;
            }

            var stdoutBuilder = new StringBuilder();
            var stderrBuilder = new StringBuilder();

            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    stdoutBuilder.AppendLine(e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    stderrBuilder.AppendLine(e.Data);
                }
            };

            try { process.BeginOutputReadLine(); } catch { /* best effort */ }
            try { process.BeginErrorReadLine(); } catch { /* best effort */ }

            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

            int exitCode = process.ExitCode;
            result.Success = exitCode == 0;
            result.ErrorMessage = result.Success ? null : "Shader preparation exited with code " + exitCode + ".";

            if (stdoutBuilder.Length > 0)
            {
                await LogAsync("Info", "Runtime", "Shader output: " + stdoutBuilder.ToString().TrimEnd()).ConfigureAwait(false);
            }
            if (stderrBuilder.Length > 0)
            {
                await LogAsync(result.Success ? "Info" : "Warning", "Runtime", "Shader stderr: " + stderrBuilder.ToString().TrimEnd()).ConfigureAwait(false);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            if (process is not null)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: false);
                    }
                }
                catch { /* best effort */ }
            }

            result.Success = false;
            result.ErrorMessage = "Shader preparation cancelled.";
            await LogAsync("Warning", "Runtime", "Shader preparation cancelled.").ConfigureAwait(false);
            return result;
        }
        catch (Exception ex)
        {
            if (process is not null)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: false);
                    }
                }
                catch { /* best effort */ }
            }

            result.Success = false;
            result.ErrorMessage = "Shader preparation failed: " + ex.Message;
            await LogAsync("Error", "Runtime", result.ErrorMessage).ConfigureAwait(false);
            return result;
        }
        finally
        {
            try { process?.Dispose(); } catch { /* best effort */ }
        }
    }

    private string DetectVersion()
    {
        try
        {
            var version = FileVersionInfo.GetVersionInfo(_executablePath).FileVersion;
            if (string.IsNullOrWhiteSpace(version))
            {
                return "0.0.0";
            }

            return version;
        }
        catch
        {
            return "0.0.0";
        }
    }

    private IReadOnlyList<string> DetectCapabilities(string version)
    {
        var baseCapabilities = new[] { "run", "shaders" };

        try
        {
            if (version.StartsWith("RC", StringComparison.OrdinalIgnoreCase))
            {
                return new[] { "run", "shaders", "config" };
            }

            if (version != "0.0.0")
            {
                var versionNum = ParseVersionNumber(version);
                if (versionNum >= 100)
                {
                    return new[] { "run", "shaders", "warm", "preload", "config" };
                }
            }
        }
        catch
        {
            // If version parsing fails, use safe defaults
        }

        return baseCapabilities;
    }

    private static int ParseVersionNumber(string version)
    {
        var numericPart = "";
        foreach (var c in version)
        {
            if (char.IsDigit(c))
                numericPart += c;
            else if (!string.IsNullOrEmpty(numericPart))
                break;
        }

        if (int.TryParse(numericPart, out int result))
            return result;

        return 0;
    }

    private static string DetectChannel(string version)
    {
        if (string.IsNullOrWhiteSpace(version) || version == "0.0.0")
        {
            return "Unknown";
        }

        if (version.StartsWith("RC", StringComparison.OrdinalIgnoreCase) ||
            version.StartsWith("dev", StringComparison.OrdinalIgnoreCase) ||
            version.StartsWith("beta", StringComparison.OrdinalIgnoreCase))
        {
            return "Experimental";
        }

        return "stable";
    }

    private static bool IsPlausibleRuntimeExecutable(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            if (!File.Exists(path)) return false;
            if (!string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase)) return false;

            var fileInfo = new FileInfo(path);
            if (fileInfo.Length < 1024) return false; // too small to be a real runtime

            var name = Path.GetFileNameWithoutExtension(path);
            if (!name.Contains("victory", StringComparison.OrdinalIgnoreCase)) return false;

            using var stream = File.OpenRead(path);
            Span<byte> header = stackalloc byte[2];
            if (stream.Read(header) != 2) return false;
            if (header[0] != (byte)'M' || header[1] != (byte)'Z') return false;

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static ProcessStartInfo BuildStartInfo(string fileName, IReadOnlyList<string> args, string? workingDirectory = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = !string.IsNullOrWhiteSpace(workingDirectory)
                ? workingDirectory
                : (Path.GetDirectoryName(fileName) ?? string.Empty),
        };
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }
        return startInfo;
    }

    private Task LogAsync(string level, string source, string message)
    {
        if (_logService is null)
        {
            return Task.CompletedTask;
        }

        return _logService.WriteAsync(new LogEntry
        {
            Level = level,
            Source = source,
            Message = message,
        });
    }
}
