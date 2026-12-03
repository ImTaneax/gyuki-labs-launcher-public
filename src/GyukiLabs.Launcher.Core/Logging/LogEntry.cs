namespace GyukiLabs.Launcher.Core.Logging;

/// <summary>
/// Ein loggter Eintrag der Launcher- und Session-Log-Verwaltung.
/// </summary>
public sealed record LogEntry
{
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;

    public string Level { get; set; } = "Info";

    public string Source { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
