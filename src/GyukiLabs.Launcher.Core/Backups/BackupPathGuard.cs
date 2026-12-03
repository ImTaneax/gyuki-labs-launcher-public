using System.IO;
using System.Text.RegularExpressions;

namespace GyukiLabs.Launcher.Core.Backups;

/// <summary>
/// Path rules for backups and restores: canonical paths, no reparse points, no overlap between the backup
/// store and the data, no system or profile roots, backup ids of one fixed shape.
/// </summary>
public static partial class BackupPathGuard
{
    [GeneratedRegex("^[0-9]{8}-[0-9]{6}-[0-9a-f]{8}$", RegexOptions.CultureInvariant)]
    private static partial Regex IdShape();

    /// <summary>The only shape a backup id has (yyyyMMdd-HHmmss-8 hex digits): no separators, no dots.</summary>
    public static bool IsValidBackupId(string? id) => id is not null && IdShape().IsMatch(id);

    /// <summary>The full path without a trailing separator (a drive root keeps its own).</summary>
    public static string Canonical(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full) ?? string.Empty;
        return full.Length > root.Length ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : full;
    }

    public static bool SamePath(string a, string b) =>
        string.Equals(Canonical(a), Canonical(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether <paramref name="path"/> is <paramref name="parent"/> or lies inside it.</summary>
    public static bool IsSameOrInside(string path, string parent)
    {
        var p = Canonical(path);
        var q = Canonical(parent);
        if (string.Equals(p, q, StringComparison.OrdinalIgnoreCase)) return true;
        var prefix = q.EndsWith(Path.DirectorySeparatorChar) ? q : q + Path.DirectorySeparatorChar;
        return p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Overlap(string a, string b) => IsSameOrInside(a, b) || IsSameOrInside(b, a);

    /// <summary>
    /// Roots nothing may be backed up as a whole or restored over: drive roots, the Windows and program
    /// folders, the user profile and its main folders themselves (folders inside them are fine).
    /// </summary>
    public static bool IsForbiddenRoot(string path)
    {
        var p = Canonical(path);
        if (string.Equals(p, Path.GetPathRoot(p), StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var folder in new[]
                 {
                     Environment.SpecialFolder.Windows, Environment.SpecialFolder.System,
                     Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86,
                     Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.LocalApplicationData,
                     Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.MyDocuments,
                     Environment.SpecialFolder.Desktop, Environment.SpecialFolder.CommonApplicationData,
                 })
        {
            var f = Environment.GetFolderPath(folder);
            if (!string.IsNullOrEmpty(f) && SamePath(p, f)) return true;
        }
        return false;
    }

    /// <summary>Whether the path or an existing folder above it is a reparse point (junction, symlink).</summary>
    public static bool HasReparsePointOnPath(string path)
    {
        var current = Canonical(path);
        while (!string.IsNullOrEmpty(current))
        {
            if (File.Exists(current) || Directory.Exists(current))
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return true;
            }
            var parent = Path.GetDirectoryName(current);
            if (parent is null || string.Equals(parent, current, StringComparison.OrdinalIgnoreCase)) break;
            current = parent;
        }
        return false;
    }
}
