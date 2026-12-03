namespace GyukiLabs.Launcher.Core.Logging;

/// <summary>
/// Log-Abfrage (z. B. Anzahl der Einträge / Zeitfenster).
/// </summary>
public sealed class LogQuery
{
    public int? Take { get; set; } = 200;
}
