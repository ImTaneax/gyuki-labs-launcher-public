namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Beschreibung einer Runtime-Version und ihres Status.
/// </summary>
public sealed class RuntimeDescriptor
{
    public string Identifier { get; set; } = "victory";

    public string DisplayName { get; set; } = "VIctory";

    public string Version { get; set; } = "0.1.0";

    /// <summary>The version for display: victory.exe builds without a version resource report "0.0.0".</summary>
    public string DisplayVersion => string.IsNullOrWhiteSpace(Version) || Version == "0.0.0" ? "not stated in victory.exe" : Version;

    public string Channel { get; set; } = "stable";

    public bool IsInstalled { get; set; }

    public string? ExecutablePath { get; set; }

    public IReadOnlyList<string> Capabilities { get; set; } =
        new List<string> { "run", "shaders", "warm", "preload", "config" };
}
