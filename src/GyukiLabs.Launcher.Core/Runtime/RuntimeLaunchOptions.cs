using System.Diagnostics;

namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Optionen fuer den Runtime-Start.
/// </summary>
public sealed class RuntimeLaunchOptions
{
    public required string RuntimeExecutablePath { get; set; }

    public required string GameExecutablePath { get; set; }

    public required string Console { get; set; } = "series-s";

    public bool Execute { get; set; } = true;

    public IDictionary<string, string> EnvironmentVariables { get; set; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Explicit working directory. If empty, the runtime executable directory is used.</summary>
    public string? WorkingDirectory { get; set; }
}
