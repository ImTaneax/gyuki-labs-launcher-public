using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher.Core.Process;

/// <summary>
/// Laufende Game-Prozess-Informationen der Launcher-Sitzung.
/// Beendet ausschliesslich Prozesse, die von dieser Launcher-Sitzung gestartet wurden.
/// Bietet asynchrones Prozess-Lifecycle-Management, Exit-Code Tracking
/// und zuverlässiges neustarten bei Abbruch.
/// </summary>
public sealed class Win32GameProcessManager : IGameProcessManager
{
    private readonly ILogService _logService;
    private readonly Func<RuntimeLaunchOptions, ProcessStartInfo>? _startInfoBuilder;
    private System.Diagnostics.Process? _process;
    private GameProcessInfo? _current;
    private bool _startInProgress;
    private readonly object _processLock = new object();

    public Win32GameProcessManager(ILogService logService, Func<RuntimeLaunchOptions, ProcessStartInfo>? startInfoBuilder = null)
    {
        _logService = logService;
        _startInfoBuilder = startInfoBuilder;
    }

    public event EventHandler? Exited;

    public GameProcessInfo? Current
    {
        get
        {
            lock (_processLock)
            {
                return _current;
            }
        }
    }

    public Task<GameProcessInfo?> StartAsync(RuntimeLaunchOptions options, CancellationToken cancellationToken = default)
    {
        GameProcessInfo info;
        lock (_processLock)
        {
            if (_startInProgress || (_current is not null && _current.IsRunning))
            {
                _ = LogAsync("Warning", "ProcessManager", "Launch blocked: a game process is already running or starting.");
                return Task.FromResult<GameProcessInfo?>(null);
            }

            // Reserve ownership before starting the process to prevent concurrent double-start.
            _startInProgress = true;
            info = new GameProcessInfo
            {
                ProcessId = 0,
                ExecutablePath = options.GameExecutablePath,
                StartedAtUtc = DateTimeOffset.UtcNow,
                IsRunning = false,
            };
            _current = info;
        }

        ProcessStartInfo startInfo;
        try
        {
            startInfo = _startInfoBuilder?.Invoke(options) ?? BuildDefaultStartInfo(options);
        }
        catch (Exception ex)
        {
            ClearReservedStart(info);
            _ = LogAsync("Error", "ProcessManager", "Failed to build runtime start info: " + ex.Message);
            return Task.FromResult<GameProcessInfo?>(null);
        }

        try
        {
            var process = System.Diagnostics.Process.Start(startInfo);
            if (process is null)
            {
                ClearReservedStart(info);
                _ = LogAsync("Error", "ProcessManager", "Runtime process could not be started.");
                return Task.FromResult<GameProcessInfo?>(null);
            }

            lock (_processLock)
            {
                // Ownership was reserved; only this start should occupy it.
                if (!ReferenceEquals(_current, info))
                {
                    // Defensive: ownership was taken by unexpected state. Do not leave orphan.
                    try { process.Kill(false); } catch { }
                    try { process.Dispose(); } catch { }
                    _startInProgress = false;
                    _ = LogAsync("Warning", "ProcessManager", "Launch aborted due to unexpected ownership state.");
                    return Task.FromResult<GameProcessInfo?>(null);
                }

                _process = process;
                info.ProcessId = process.Id;
                info.IsRunning = true;
                _startInProgress = false;
            }

            _ = LogAsync("Info", "ProcessManager", "Started runtime process " + process.Id + " for " + options.GameExecutablePath);

            // Start monitoring asynchronously without blocking
            _ = MonitorGameProcessAsync(process, info, cancellationToken);

            return Task.FromResult<GameProcessInfo?>(info);
        }
        catch (Exception ex)
        {
            ClearReservedStart(info);
            _ = LogAsync("Error", "ProcessManager", "Failed to start runtime process: " + ex.Message);
            return Task.FromResult<GameProcessInfo?>(null);
        }
    }

    public async Task<GameProcessInfo?> StopAsync(CancellationToken cancellationToken = default)
    {
        System.Diagnostics.Process? processToStop;
        GameProcessInfo? current;
        lock (_processLock)
        {
            processToStop = _process;
            current = _current;
        }

        if (processToStop is null)
        {
            return current;
        }

        bool confirmedExited = false;
        try
        {
            if (processToStop.HasExited)
            {
                confirmedExited = true;
            }
            else
            {
                try
                {
                    processToStop.Kill(false);
                }
                catch
                {
                    // Ignore kill errors; we'll check exit state below.
                }

                using var stopCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                stopCts.CancelAfter(TimeSpan.FromSeconds(5));
                try
                {
                    await processToStop.WaitForExitAsync(stopCts.Token).ConfigureAwait(false);
                    confirmedExited = true;
                }
                catch (OperationCanceledException)
                {
                    // Timeout/cancel - check actual state below.
                }
                catch
                {
                    // Ignore and check actual state below.
                }

                try { confirmedExited = confirmedExited || processToStop.HasExited; } catch { /* best effort */ }
            }
        }
        catch
        {
            try { confirmedExited = processToStop.HasExited; } catch { /* best effort */ }
        }

        if (!confirmedExited)
        {
            _ = LogAsync("Warning", "ProcessManager", "Stop requested but process termination was not confirmed; ownership retained.");
            return current;
        }

        int exitCode = -1;
        try { exitCode = processToStop.ExitCode; } catch { /* best effort */ }

        lock (_processLock)
        {
            if (ReferenceEquals(_process, processToStop) && ReferenceEquals(_current, current))
            {
                if (_current is not null)
                {
                    _current.IsRunning = false;
                }
                _process = null;
                _current = null;
            }
        }

        try { processToStop.Dispose(); } catch { /* best effort */ }
        _ = LogAsync("Info", "ProcessManager", "Runtime process stopped/exited with code " + exitCode + ".");
        return current;
    }

    /// <summary>
    /// Asynchronously monitors the game process and waits for exit.
    /// Does not block the calling thread. Uses cancellation token for cooperative shutdown.
    /// No arbitrary gameplay time limit - the process runs until it exits or cancellation is requested.
    /// </summary>
    private async Task MonitorGameProcessAsync(System.Diagnostics.Process process, GameProcessInfo info, CancellationToken cancellationToken)
    {
        bool disposeProcess = false;
        try
        {
            RuntimeAppliedSettings.Current.Reset();
            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    RuntimeAppliedSettings.Current.Observe(e.Data);
                    RuntimeConsole.Current.Add(ClassifyRuntimeOutputLevel(e.Data), e.Data);
                    _ = LogAsync("Info", "Runtime", e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    RuntimeAppliedSettings.Current.Observe(e.Data);
                    RuntimeConsole.Current.Add(ClassifyRuntimeOutputLevel(e.Data), e.Data);
                    _ = LogAsync(ClassifyRuntimeOutputLevel(e.Data), "Runtime", e.Data);
                }
            };

            try { process.BeginOutputReadLine(); } catch { /* best effort */ }
            try { process.BeginErrorReadLine(); } catch { /* best effort */ }

            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

            int exitCode = -1;
            try { exitCode = process.ExitCode; } catch { /* best effort */ }

            lock (_processLock)
            {
                info.IsRunning = false;
                if (ReferenceEquals(_current, info) && ReferenceEquals(_process, process))
                {
                    _process = null;
                    _current = null;
                    disposeProcess = true;
                }
            }

            _ = LogAsync("Info", "ProcessManager", "Runtime process " + process.Id + " exited with code " + exitCode + ".");
            Exited?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (process.HasExited)
                {
                    int exitCode = -1;
                    try { exitCode = process.ExitCode; } catch { }
                    lock (_processLock)
                    {
                        info.IsRunning = false;
                        if (ReferenceEquals(_current, info) && ReferenceEquals(_process, process))
                        {
                            _process = null;
                            _current = null;
                            disposeProcess = true;
                        }
                    }
                    _ = LogAsync("Info", "ProcessManager", "Runtime process " + process.Id + " exited with code " + exitCode + ".");
                }
                else
                {
                    // Monitoring cancelled but process still running - retain ownership for StopAsync.
                    disposeProcess = false;
                    _ = LogAsync("Warning", "ProcessManager", "Process monitoring cancelled; process " + process.Id + " is still running.");
                }
            }
            catch (Exception ex)
            {
                _ = LogAsync("Warning", "ProcessManager", "Process monitoring cancellation handling failed: " + ex.Message);
            }
        }
        catch (Exception ex)
        {
            bool exited = false;
            try { exited = process.HasExited; } catch { }
            if (exited)
            {
                lock (_processLock)
                {
                    info.IsRunning = false;
                    if (ReferenceEquals(_current, info) && ReferenceEquals(_process, process))
                    {
                        _process = null;
                        _current = null;
                        disposeProcess = true;
                    }
                }
            }
            _ = LogAsync("Error", "ProcessManager", "Runtime process monitoring failed: " + ex.Message);
        }
        finally
        {
            if (disposeProcess)
            {
                try { process.Dispose(); } catch { /* best effort */ }
            }
        }
    }

    private void ClearReservedStart(GameProcessInfo info)
    {
        lock (_processLock)
        {
            if (ReferenceEquals(_current, info))
            {
                _current = null;
            }
            _startInProgress = false;
        }
    }

    internal static ProcessStartInfo BuildDefaultStartInfo(RuntimeLaunchOptions options)
    {
        var workingDirectory = !string.IsNullOrWhiteSpace(options.WorkingDirectory)
            ? options.WorkingDirectory
            : Path.GetDirectoryName(options.RuntimeExecutablePath) ?? string.Empty;

        var startInfo = new ProcessStartInfo
        {
            FileName = options.RuntimeExecutablePath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory,
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--execute");
        startInfo.ArgumentList.Add("--console");
        startInfo.ArgumentList.Add(options.Console);
        startInfo.ArgumentList.Add(options.GameExecutablePath);
        // As play-nvidia.ps1: VICTORY_ settings inherited from the launcher's own environment would change the
        // runtime unseen; only the path settings a user sets on purpose are kept, the rest come from the options.
        foreach (var name in startInfo.EnvironmentVariables.Keys.Cast<string>().ToList())
        {
            if (name.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase) &&
                !Runtime.RuntimeLaunchEnvironment.InheritedPathVariables.Contains(name, StringComparer.OrdinalIgnoreCase))
                startInfo.EnvironmentVariables.Remove(name);
        }
        foreach (var kvp in options.EnvironmentVariables)
        {
            startInfo.EnvironmentVariables[kvp.Key] = kvp.Value;
        }
        return startInfo;
    }

    internal static string ClassifyRuntimeOutputLevel(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return "Info";
        if (line.Contains("FATAL", StringComparison.OrdinalIgnoreCase) ||
            line.Contains(" EXCEPTION", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("ERROR", StringComparison.OrdinalIgnoreCase))
            return "Error";
        if (line.Contains("WARN", StringComparison.OrdinalIgnoreCase))
            return "Warning";
        // stderr is not necessarily an error; default to Info unless clearly severe.
        return "Info";
    }

    private Task LogAsync(string level, string source, string message)
    {
        return _logService.WriteAsync(new LogEntry
        {
            Level = level,
            Source = source,
            Message = message,
        });
    }
}
