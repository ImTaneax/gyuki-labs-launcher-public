namespace GyukiLabs.Launcher.Core.Configuration;

/// <summary>
/// Zugriff auf die lokale Launcher-Konfiguration.
/// </summary>
public interface IConfigurationStore
{
    Task<LauncherConfiguration?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(LauncherConfiguration configuration, CancellationToken cancellationToken = default);

    Task<LauncherConfiguration> UpdateAsync(Action<LauncherConfiguration> update, CancellationToken cancellationToken = default);
}
