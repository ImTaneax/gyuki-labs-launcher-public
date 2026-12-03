namespace GyukiLabs.Launcher.Core.Hardware;

/// <summary>
/// Detects the hardware once, on a pool thread, and hands every caller the same result. The WMI queries
/// behind <see cref="WindowsHardwareProvider"/> are synchronous and took most of the launcher's start when
/// they ran on the UI thread before the window showed (twice: the dashboard and the main window both asked).
/// The hardware of a running PC does not change during a launcher session.
/// </summary>
public sealed class CachedHardwareProvider : IHardwareProvider
{
    private readonly IHardwareProvider _inner;
    private readonly object _gate = new();
    private Task<HardwareSnapshot>? _detection;

    public CachedHardwareProvider(IHardwareProvider inner) => _inner = inner;

    /// <summary>Starts the detection in the background (e.g. at application start) without waiting for it.</summary>
    public void Prefetch() => _ = Detection();

    public Task<HardwareSnapshot> DetectAsync(CancellationToken cancellationToken = default) =>
        cancellationToken.CanBeCanceled ? Detection().WaitAsync(cancellationToken) : Detection();

    private Task<HardwareSnapshot> Detection()
    {
        lock (_gate)
        {
            if (_detection is null || _detection.IsFaulted || _detection.IsCanceled)
                _detection = Task.Run(() => _inner.DetectAsync(CancellationToken.None));
            return _detection;
        }
    }
}
