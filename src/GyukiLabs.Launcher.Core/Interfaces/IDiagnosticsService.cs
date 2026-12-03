using GyukiLabs.Launcher.Core.Logging;

namespace GyukiLabs.Launcher.Core.Diagnostics;

/// <summary>
/// Liefert Diagnose-Informationen und Session-Logs.
/// </summary>
public interface IDiagnosticsService
{
    Task<DiagnosticSummary> CollectAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LogEntry>> GetLogsAsync(LogQuery? query = null, CancellationToken cancellationToken = default);
}
