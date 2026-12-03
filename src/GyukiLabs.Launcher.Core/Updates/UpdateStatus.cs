namespace GyukiLabs.Launcher.Core.Updates;

/// <summary>
/// Statusinformationen zum Update.
/// </summary>
public sealed class UpdateStatus
{
    public bool UpdateAvailable { get; set; }

    public string? LatestVersion { get; set; }

    public string? ReleaseChannel { get; set; }

    public string? ReleasePageUrl { get; set; }

    public string? Message { get; set; }

    public bool CheckSupported { get; set; }
}
