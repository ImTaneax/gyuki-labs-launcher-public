namespace GyukiLabs.Launcher.Core.Updates;

/// <summary>
/// Prueft und verwaltet Launcher-Updates.
/// </summary>
public interface IUpdateService
{
    Task<UpdateStatus> CheckAsync(CancellationToken cancellationToken = default);
}
