using System.Runtime;
using System.Runtime.InteropServices;

namespace GyukiLabs.Launcher.Core.Diagnostics;

/// <summary>
/// Keeps the launcher's own footprint small next to the game: hands memory back to Windows and lowers the
/// process priority while a game runs (Gaming mode).
/// </summary>
public static class LauncherFootprint
{
    [DllImport("psapi.dll", EntryPoint = "EmptyWorkingSet", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr process);

    /// <summary>Compacts the managed heap and returns the process' unused pages to Windows (they come back on
    /// use). Takes a few milliseconds; call it when idle, not in a hot path.</summary>
    public static void Trim()
    {
        try
        {
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            EmptyWorkingSet(self.Handle);
        }
        catch
        {
            // Best effort: a failed trim leaves the launcher as it was.
        }
    }

    /// <summary>Below-normal priority while a game runs, normal otherwise.</summary>
    public static void Background(bool on)
    {
        try
        {
            using var self = System.Diagnostics.Process.GetCurrentProcess();
            self.PriorityClass = on ? System.Diagnostics.ProcessPriorityClass.BelowNormal : System.Diagnostics.ProcessPriorityClass.Normal;
        }
        catch
        {
        }
    }
}
