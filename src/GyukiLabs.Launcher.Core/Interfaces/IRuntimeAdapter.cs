namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// Ermöglicht die Verwaltung und Steuerung der Game Runtime (z. B. VIctory).
/// </summary>
public interface IRuntimeAdapter
{
    RuntimeDescriptor? Installed { get; }

    Task<RuntimeDescriptor?> GetInstalledAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RuntimeDescriptor>> GetAvailableAsync(CancellationToken cancellationToken = default);

    RuntimeLaunchResult Launch(RuntimeLaunchOptions options);

    Task<RuntimePreparationResult> PrepareShadersAsync(
        RuntimePreparationOptions options,
        CancellationToken cancellationToken = default);
}
