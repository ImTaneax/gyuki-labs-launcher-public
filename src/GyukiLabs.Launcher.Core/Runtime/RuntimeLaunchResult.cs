namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Ergebnis eines Runtime-Startes.
/// </summary>
public sealed class RuntimeLaunchResult
{
    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }

    public int? ProcessId { get; set; }
}
