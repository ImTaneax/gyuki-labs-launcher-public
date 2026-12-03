using System.Text;
using System.Text.RegularExpressions;
using GyukiLabs.Launcher.Core.Diagnostics;

namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>One line of the runtime's output as the console keeps it.</summary>
public sealed record ConsoleLine(long Number, DateTimeOffset Time, string Level, string Text, string? Hint);

/// <summary>
/// The runtime's live output for the Diagnostics page: a bounded ring (oldest lines dropped first), so a long
/// session cannot grow the launcher's memory; levels read from the runtime's own tracing tag; known failure
/// lines carry a hint what to do. Thread-safe: lines arrive on the process' output threads.
/// </summary>
public sealed class RuntimeConsole
{
    public const int DefaultCapacity = 5000;
    public const int MaxLineLength = 2000;

    private static readonly Regex Ansi = new(@"\x1B\[[0-9;]*[A-Za-z]", RegexOptions.CultureInvariant);
    private static readonly Regex Tag = new(@"^\S+\s+(TRACE|DEBUG|INFO|WARN|ERROR)\s", RegexOptions.CultureInvariant);

    /// <summary>Known failure lines and what the user can do about them.</summary>
    private static readonly (Regex Pattern, string Hint)[] Hints =
    {
        (new(@"DEVICE_REMOVED|device removed|device was removed", RegexOptions.IgnoreCase),
            "The graphics driver reset the GPU. Update the NVIDIA/AMD driver, close overlays and lower the resolution or DLSS mode."),
        (new(@"commit left|pagefile", RegexOptions.IgnoreCase),
            "Too little virtual memory. Set the Windows pagefile to \"System managed\" on an SSD (the game and runtime need about 20 GB of RAM + pagefile)."),
        (new(@"E_OUTOFMEMORY|out of memory|OUTOFMEMORY", RegexOptions.IgnoreCase),
            "Memory ran out. Close other programs, lower the output resolution and check the pagefile."),
        (new(@"shader does not translate", RegexOptions.IgnoreCase),
            "A game shader could not be translated; the affected objects are not drawn. Report it with an exported diagnostics file."),
        (new(@"sl\.interposer|streamline.*(not found|missing|failed)", RegexOptions.IgnoreCase),
            "NVIDIA DLSS files were not found. Put the files of NVIDIA Streamline (sl.interposer.dll and its plugins, from the bin\x64 folder of the official Streamline SDK) into a 'streamline' folder beside victory.exe, or choose Native upscaling."),
        (new(@"fidelityfx.*(not found|missing|failed|no )|FIDELITYFX_DIR", RegexOptions.IgnoreCase),
            "FSR 3 frame generation needs AMD's amd_fidelityfx_*.dll in a 'fidelityfx' folder beside victory.exe. Without them it stays off."),
        (new(@"access is denied|permission denied", RegexOptions.IgnoreCase),
            "Windows denied access to a file. Do not install the game or runtime under Program Files, or start the launcher once as administrator."),
        (new(@"panicked at|FATAL", RegexOptions.IgnoreCase),
            "The runtime stopped with an internal error. Export diagnostics and report it with the runtime version."),
    };

    private readonly object _gate = new();
    private readonly ConsoleLine[] _ring;
    private long _next;

    public RuntimeConsole(int capacity = DefaultCapacity) => _ring = new ConsoleLine[Math.Max(16, capacity)];

    public static RuntimeConsole Current { get; } = new();

    /// <summary>Raised after lines were added; handlers must not block (output threads).</summary>
    public event EventHandler? LinesAdded;

    public int Capacity => _ring.Length;

    /// <summary>Lines ever added (the ring keeps the last <see cref="Capacity"/>).</summary>
    public long Total { get { lock (_gate) return _next; } }

    public int Warnings { get; private set; }
    public int Errors { get; private set; }

    /// <summary>The level from the runtime's tracing tag; untagged lines (Streamline, the runtime's own report) are Info
    /// unless they say FATAL or panicked.</summary>
    public static string LevelOf(string text, string fallback = "Info")
    {
        var m = Tag.Match(text);
        if (m.Success)
            return m.Groups[1].Value switch { "ERROR" => "Error", "WARN" => "Warning", _ => "Info" };
        if (text.Contains("panicked at", StringComparison.Ordinal) || text.Contains("FATAL", StringComparison.Ordinal)) return "Error";
        return fallback == "Error" || fallback == "Warning" ? fallback : "Info";
    }

    public static string? HintFor(string text)
    {
        foreach (var (pattern, hint) in Hints)
            if (pattern.IsMatch(text)) return hint;
        return null;
    }

    public void Add(string level, string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        var text = Ansi.Replace(raw, string.Empty).TrimEnd();
        if (text.Length > MaxLineLength) text = text[..MaxLineLength] + " …";
        var lvl = LevelOf(text, level);
        var hint = lvl == "Info" ? null : HintFor(text);
        lock (_gate)
        {
            _ring[_next % _ring.Length] = new ConsoleLine(_next, DateTimeOffset.Now, lvl, text, hint);
            _next++;
            if (lvl == "Warning") Warnings++;
            else if (lvl == "Error") Errors++;
        }
        LinesAdded?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        lock (_gate)
        {
            Array.Clear(_ring);
            _next = 0;
            Warnings = Errors = 0;
        }
        LinesAdded?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The kept lines after <paramref name="afterNumber"/>, oldest first.</summary>
    public IReadOnlyList<ConsoleLine> Since(long afterNumber)
    {
        lock (_gate)
        {
            var first = Math.Max(Math.Max(0, _next - _ring.Length), afterNumber + 1);
            var list = new List<ConsoleLine>((int)Math.Max(0, _next - first));
            for (var n = first; n < _next; n++) list.Add(_ring[n % _ring.Length]);
            return list;
        }
    }

    public static bool Matches(ConsoleLine line, bool info, bool warning, bool error, string? search)
    {
        var levelOk = line.Level switch { "Error" => error, "Warning" => warning, _ => info };
        return levelOk && (string.IsNullOrWhiteSpace(search) || line.Text.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The lines as text with personal data and secrets replaced (<see cref="DiagnosticsSanitizer"/>).</summary>
    public static string Export(IEnumerable<ConsoleLine> lines, DiagnosticsSanitizer sanitizer)
    {
        var sb = new StringBuilder();
        foreach (var l in lines)
        {
            sb.Append(l.Time.ToString("HH:mm:ss.fff")).Append(' ').Append(l.Level.ToUpperInvariant().PadRight(7)).Append(' ')
              .AppendLine(sanitizer.Sanitize(l.Text));
            if (l.Hint is not null) sb.Append("        hint: ").AppendLine(l.Hint);
        }
        return sb.ToString();
    }
}
