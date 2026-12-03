using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher.Core.Process;

/// <summary>
/// Verwaltet den Game-Prozess, den diese Launcher-Session gestartet hat.
/// </summary>
public interface IGameProcessManager
{
    GameProcessInfo? Current { get; }

    Task<GameProcessInfo?> StartAsync(RuntimeLaunchOptions options, CancellationToken cancellationToken = default);

    Task<GameProcessInfo?> StopAsync(CancellationToken cancellationToken = default);

    /// <summary>The game process this session started has exited (raised on a pool thread).</summary>
    event EventHandler? Exited;
}
