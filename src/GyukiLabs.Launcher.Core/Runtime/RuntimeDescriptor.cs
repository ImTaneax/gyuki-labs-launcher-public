namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Beschreibung einer Runtime-Version und ihres Status.
/// </summary>
public sealed class RuntimeDescriptor
{
    public string Identifier { get; set; } = "victory";

    public string DisplayName { get; set; } = "VIctory";

    public string Version { get; set; } = "0.1.0";

    public string Channel { get; set; } = "stable";

    public bool IsInstalled { get; set; }

    public string? ExecutablePath { get; set; }

    public IReadOnlyList<string> Capabilities { get; set; } =
        new List<string> { "run", "shaders", "warm", "preload", "config" };
}
