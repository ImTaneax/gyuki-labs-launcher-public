using System.Text.RegularExpressions;

namespace GyukiLabs.Launcher.Core.Diagnostics;

/// <summary>
/// Removes what identifies the user or grants access from text that leaves the machine in a support
/// export: the profile path and user name, the computer name, e-mail addresses and token-like secrets.
/// </summary>
public sealed partial class DiagnosticsSanitizer
{
    private readonly (string Value, string Replacement, bool Word)[] _literals;

    public DiagnosticsSanitizer(string? userProfile = null, string? userName = null, string? machineName = null)
    {
        var profile = userProfile ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var user = userName ?? Environment.UserName;
        var machine = machineName ?? Environment.MachineName;
        var list = new List<(string, string, bool)>();
        if (!string.IsNullOrWhiteSpace(profile))
        {
            list.Add((profile, "%USERPROFILE%", false));
            list.Add((profile.Replace('\\', '/'), "%USERPROFILE%", false));
        }
        // Names of 3+ characters, and only as a whole word: a user named "User" must not turn the runtime's
        // "user_data" or "%USERPROFILE%" into "<user>_data".
        if (!string.IsNullOrWhiteSpace(user) && user.Length >= 3) list.Add((user, "<user>", true));
        if (!string.IsNullOrWhiteSpace(machine) && machine.Length >= 3) list.Add((machine, "<computer>", true));
        _literals = list.OrderByDescending(l => l.Item1.Length).ToArray();
    }

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(@"\b(gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|sk-[A-Za-z0-9_-]{20,}|xox[abpr]-[A-Za-z0-9-]{10,}|AKIA[0-9A-Z]{16})\b", RegexOptions.CultureInvariant)]
    private static partial Regex KnownToken();

    [GeneratedRegex(@"(?i)\b(bearer)\s+[A-Za-z0-9._~+/=-]{8,}")]
    private static partial Regex Bearer();

    [GeneratedRegex(@"(?i)\b(password|passwd|pwd|token|secret|api[_-]?key|access[_-]?key|auth)\b(\s*[=:]\s*)(""[^""]*""|'[^']*'|[^\s,;]+)")]
    private static partial Regex KeyValue();

    public string Sanitize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
        var s = text;
        foreach (var (value, replacement, word) in _literals)
        {
            var pattern = word ? @"(?<![A-Za-z0-9_])" + Regex.Escape(value) + @"(?![A-Za-z0-9_])" : Regex.Escape(value);
            s = Regex.Replace(s, pattern, replacement.Replace("$", "$$"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        s = KnownToken().Replace(s, "<secret>");
        s = Bearer().Replace(s, "$1 <secret>");
        s = KeyValue().Replace(s, "$1$2<secret>");
        s = Email().Replace(s, "<email>");
        return s;
    }
}
