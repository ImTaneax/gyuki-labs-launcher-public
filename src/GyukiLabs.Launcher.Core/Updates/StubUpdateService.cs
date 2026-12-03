namespace GyukiLabs.Launcher.Core.Updates;

/// <summary>
/// Honest, safe update status MVP: no remote endpoint configured, no auto-download.
/// Reports current state and points users to the official release page.
/// </summary>
public sealed class StubUpdateService : IUpdateService
{
    private readonly string _releasePageUrl;
    private readonly string _currentVersion;

    public StubUpdateService(string currentVersion = "0.1.0", string releasePageUrl = "https://github.com/ImTaneax/gyuki-labs-launcher-public/releases")
    {
        _currentVersion = currentVersion;
        _releasePageUrl = releasePageUrl;
    }

    public Task<UpdateStatus> CheckAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new UpdateStatus
        {
            UpdateAvailable = false,
            LatestVersion = _currentVersion,
            ReleaseChannel = "public preview",
            ReleasePageUrl = _releasePageUrl,
            CheckSupported = false,
            Message = "Automatic update checks are not configured in this build. No remote update endpoint is set. Check the official releases page manually."
        });
}
