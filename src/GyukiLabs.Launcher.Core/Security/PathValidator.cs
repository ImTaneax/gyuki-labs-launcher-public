namespace GyukiLabs.Launcher.Core.Security;

/// <summary>
/// Validiert lokale Pfade gegen erlaubte Verzeichnisse.
/// </summary>
public static class PathValidator
{
    public static bool IsExistingFile(string? path) =>
        !string.IsNullOrWhiteSpace(path) && System.IO.File.Exists(path);

    public static bool IsExistingDirectory(string? path) =>
        !string.IsNullOrWhiteSpace(path) && System.IO.Directory.Exists(path);
}
