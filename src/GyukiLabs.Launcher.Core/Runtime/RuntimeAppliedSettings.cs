using System.Text.RegularExpressions;

namespace GyukiLabs.Launcher.Core.Runtime;

/// <summary>
/// What the runtime reported it actually uses, read from its own start-up lines (victory-gpu dxgi.rs,
/// streamline.rs, apps/victory defaults.rs). Only what the runtime printed counts as applied: nothing here is
/// inferred from what the launcher asked for.
/// </summary>
public sealed class RuntimeAppliedSettings
{
    private static readonly Regex Ansi = new(@"\x1B\[[0-9;]*[A-Za-z]", RegexOptions.CultureInvariant);
    private static readonly Regex DisplayMode = new(@"display mode reported to the title\s+width=(\d+)\s+height=(\d+)", RegexOptions.CultureInvariant);
    private static readonly Regex Upscaling = new(@"^\s*upscaling\s{2,}(.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex DisplayLine = new(@"^\s*display\s{2,}(.+)$", RegexOptions.CultureInvariant);
    private static readonly Regex Defaults = new(@"^\s*settings\s{2,}(\d+) of the measured defaults applied", RegexOptions.CultureInvariant);

    private readonly object _gate = new();

    public static RuntimeAppliedSettings Current { get; } = new();

    public event EventHandler? Changed;

    public DateTimeOffset? StartedAt { get; private set; }
    public string? Resolution { get; private set; }
    public string? Upscaler { get; private set; }
    public string? Display { get; private set; }
    public int? DefaultsApplied { get; private set; }

    /// <summary>Forgets the last start's report (a new runtime process starts).</summary>
    public void Reset()
    {
        lock (_gate)
        {
            StartedAt = DateTimeOffset.Now;
            Resolution = Upscaler = Display = null;
            DefaultsApplied = null;
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>One line of the runtime's output; returns whether it reported a setting.</summary>
    public bool Observe(string line)
    {
        if (string.IsNullOrEmpty(line) || line.Length > 4000) return false;
        var text = Ansi.Replace(line, string.Empty);
        bool changed = false;
        lock (_gate)
        {
            Match m;
            if ((m = DisplayMode.Match(text)).Success)
            {
                Resolution = $"{m.Groups[1].Value}x{m.Groups[2].Value}";
                changed = true;
            }
            else if ((m = Upscaling.Match(text)).Success)
            {
                Upscaler = m.Groups[1].Value.Trim();
                changed = true;
            }
            else if ((m = DisplayLine.Match(text)).Success)
            {
                Display = m.Groups[1].Value.Trim();
                changed = true;
            }
            else if ((m = Defaults.Match(text)).Success && int.TryParse(m.Groups[1].Value, out var n))
            {
                DefaultsApplied = n;
                changed = true;
            }
        }
        if (changed) Changed?.Invoke(this, EventArgs.Empty);
        return changed;
    }

    /// <summary>One line for the Graphics page.</summary>
    public string Summary()
    {
        lock (_gate)
        {
            if (StartedAt is null) return "Applied: no game started from the launcher in this session yet.";
            if (Resolution is null && Upscaler is null && Display is null)
                return $"Applied: the game started at {StartedAt:HH:mm:ss}; the runtime has not reported its settings yet.";
            var parts = new List<string>();
            if (Resolution is not null) parts.Add($"output {Resolution}");
            if (Upscaler is not null) parts.Add(Upscaler);
            else if (Display is not null) parts.Add(Display);
            if (DefaultsApplied is not null) parts.Add($"{DefaultsApplied} runtime defaults");
            return $"Applied (reported by the runtime, start at {StartedAt:HH:mm:ss}): {string.Join("; ", parts)}.";
        }
    }
}
