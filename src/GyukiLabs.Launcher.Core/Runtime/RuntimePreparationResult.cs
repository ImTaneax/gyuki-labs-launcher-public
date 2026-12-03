namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Ergebnis der Shader-Vorbereitung.
/// </summary>
public sealed class RuntimePreparationResult
{
    public bool Success { get; set; }

    public string? ErrorMessage { get; set; }
}
