using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher.Core.Diagnostics;

/// <summary>
/// Implementierung der Diagnose-Engine: sammelt Hardware-Stand und liefert Logs.
/// </summary>
public sealed class DiagnosticsService : IDiagnosticsService
{
    private readonly IHardwareProvider _hardwareProvider;
    private readonly ILogService _logService;
    private readonly IRuntimeAdapter _runtimeAdapter;

    public DiagnosticsService(
        IHardwareProvider hardwareProvider,
        ILogService logService,
        IRuntimeAdapter runtimeAdapter)
    {
        _hardwareProvider = hardwareProvider;
        _logService = logService;
        _runtimeAdapter = runtimeAdapter;
    }

    public Task<DiagnosticSummary> CollectAsync(CancellationToken cancellationToken = default)
    {
        return CollectCoreAsync(cancellationToken);
    }

    private async Task<DiagnosticSummary> CollectCoreAsync(CancellationToken cancellationToken)
    {
        var hardware = await _hardwareProvider.DetectAsync(cancellationToken);
        var logs = await _logService.GetRecentAsync(50, cancellationToken);

        string? lastError = null;
        foreach (var entry in logs)
        {
            if (string.Equals(entry.Level, "Error", StringComparison.OrdinalIgnoreCase))
            {
                lastError = entry.Message;
                break;
            }
        }

        return new DiagnosticSummary
        {
            RuntimeVersion = _runtimeAdapter.Installed?.DisplayVersion,
            OperatingSystem = hardware.OperatingSystem?.Name,
            Cpu = hardware.Cpu?.Model,
            Gpu = hardware.Gpu?.Name,
            Error = lastError,
        };
    }

    public Task<IReadOnlyList<Logging.LogEntry>> GetLogsAsync(
        LogQuery? query = null,
        CancellationToken cancellationToken = default)
        => _logService.GetRecentAsync(query?.Take ?? 200, cancellationToken);
}
