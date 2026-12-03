namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// Ermöglicht die zuverlässige Erkennung der lokalen Hardware.
/// </summary>
public interface IHardwareProvider
{
    Task<HardwareSnapshot> DetectAsync(CancellationToken cancellationToken = default);
}
