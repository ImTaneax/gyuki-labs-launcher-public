using System.IO;

namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>A folder or file worth backing up, with a name for the UI.</summary>
public sealed record BackupLocation(string Name, string Path);

/// <summary>
/// The documented places of saves and settings (not the game installation, which is large, can be
/// downloaded again and must never be replaced by a restore):
/// the VIctory runtime keeps each title's data under <c>%LOCALAPPDATA%\VIctory\data\&lt;title id&gt;</c>
/// with the game's saves in <c>saves</c> and its settings in <c>storage</c>; the launcher keeps its own
/// settings under <c>%LOCALAPPDATA%\GyukiLabs\Launcher</c>.
/// </summary>
public static class BackupLocations
{
    public static IReadOnlyList<BackupLocation> Discover(string? localAppData = null, string? launcherConfigDirectory = null)
    {
        var root = localAppData ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var found = new List<BackupLocation>();
        var data = Path.Combine(root, "VIctory", "data");
        if (Directory.Exists(data))
        {
            foreach (var title in Directory.GetDirectories(data).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                var id = Path.GetFileName(title);
                foreach (var (sub, label) in new[] { ("saves", "Game saves"), ("storage", "Game settings") })
                {
                    var path = Path.Combine(title, sub);
                    if (Directory.Exists(path) && !BackupPathGuard.HasReparsePointOnPath(path))
                        found.Add(new BackupLocation($"{label} (Title {id})", path));
                }
            }
        }
        if (!string.IsNullOrWhiteSpace(launcherConfigDirectory) && Directory.Exists(launcherConfigDirectory))
            found.Add(new BackupLocation("Launcher settings (Gyuki Labs Launcher)", launcherConfigDirectory));
        return found;
    }
}
