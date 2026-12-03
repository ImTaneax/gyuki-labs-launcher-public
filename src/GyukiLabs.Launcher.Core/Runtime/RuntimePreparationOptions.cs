namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Optionen für die Shader-Vorbereitung.
/// </summary>
public sealed class RuntimePreparationOptions
{
    public required string GameFolderPath { get; set; }

    /// <summary>Explicit working directory. If empty, the runtime executable directory is used.</summary>
    public string? WorkingDirectory { get; set; }
}
