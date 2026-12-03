namespace GyukiLabs.Launcher.Core.Process;

/// <summary>
/// Laufende Game-Prozess-Informationen der Launcher-Session.
/// </summary>
public sealed class GameProcessInfo
{
    public int ProcessId { get; set; }

    public string? ExecutablePath { get; set; }

    public DateTimeOffset StartedAtUtc { get; set; }

    public bool IsRunning { get; set; }
}
