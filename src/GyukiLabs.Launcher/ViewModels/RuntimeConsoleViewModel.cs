using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher;

/// <summary>
/// The Diagnostics page's live runtime console. It reads <see cref="RuntimeConsole.Current"/> twice a second
/// while the page is shown and not paused (no work while the page is closed or during play with the page away),
/// and shows at most <see cref="Shown"/> lines of the filter.
/// </summary>
public sealed partial class RuntimeConsoleViewModel : ObservableObject
{
    public const int Shown = 1000;

    private readonly RuntimeConsole _console;
    private readonly DispatcherTimer _timer;
    private readonly Func<string> _exportDirectory;
    private long _last = -1;

    public RuntimeConsoleViewModel(RuntimeConsole? console = null, Func<string>? exportDirectory = null)
    {
        _console = console ?? RuntimeConsole.Current;
        _exportDirectory = exportDirectory ?? (() => System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => Pull();
        CopyCommand = new RelayCommand(Copy);
        ExportCommand = new RelayCommand(Export);
        ClearCommand = new RelayCommand(Clear);
        UpdateCounts();
    }

    public ObservableCollection<ConsoleLine> Lines { get; } = new();

    [ObservableProperty] private bool _showInfo = true;
    [ObservableProperty] private bool _showWarnings = true;
    [ObservableProperty] private bool _showErrors = true;
    [ObservableProperty] private string _search = string.Empty;
    [ObservableProperty] private bool _paused;
    [ObservableProperty] private string _counts = string.Empty;
    [ObservableProperty] private string _status = "Runtime output appears here while a game started from the launcher runs.";
    [ObservableProperty] private string? _lastHint;
    [ObservableProperty] private bool _hasHint;

    partial void OnLastHintChanged(string? value) => HasHint = value is not null;

    public IRelayCommand CopyCommand { get; }
    public IRelayCommand ExportCommand { get; }
    public IRelayCommand ClearCommand { get; }

    partial void OnShowInfoChanged(bool value) => Rebuild();
    partial void OnShowWarningsChanged(bool value) => Rebuild();
    partial void OnShowErrorsChanged(bool value) => Rebuild();
    partial void OnSearchChanged(string value) => Rebuild();
    partial void OnPausedChanged(bool value)
    {
        Status = value ? "Paused: new lines are kept (up to the last 5,000) and shown when you resume." : "Live.";
        if (!value) Pull();
    }

    /// <summary>The page is shown: start reading.</summary>
    public void Attach()
    {
        Rebuild();
        _timer.Start();
    }

    /// <summary>The page is closed: stop reading.</summary>
    public void Detach() => _timer.Stop();

    private bool Keep(ConsoleLine l) => RuntimeConsole.Matches(l, ShowInfo, ShowWarnings, ShowErrors, Search);

    private void Rebuild()
    {
        Lines.Clear();
        var all = _console.Since(-1);
        foreach (var l in all.Where(Keep).TakeLast(Shown)) Lines.Add(l);
        _last = all.Count > 0 ? all[^1].Number : _last;
        UpdateCounts();
    }

    private void Pull()
    {
        if (Paused) return;
        var fresh = _console.Since(_last);
        if (fresh.Count == 0)
        {
            if (_console.Total <= _last) { _last = _console.Total - 1; Rebuild(); }
            return;
        }
        _last = fresh[^1].Number;
        foreach (var l in fresh)
        {
            if (l.Hint is not null) LastHint = $"{l.Level}: {l.Hint}";
            if (Keep(l)) Lines.Add(l);
        }
        while (Lines.Count > Shown) Lines.RemoveAt(0);
        UpdateCounts();
    }

    private void UpdateCounts() =>
        Counts = $"{_console.Total:N0} lines this session (last {_console.Capacity:N0} kept) · {_console.Warnings:N0} warnings · {_console.Errors:N0} errors · {Lines.Count:N0} shown";

    private string Text() => RuntimeConsole.Export(Lines, new DiagnosticsSanitizer());

    private void Copy()
    {
        try
        {
            System.Windows.Clipboard.SetText(Text());
            Status = $"Copied {Lines.Count:N0} lines (personal paths, names and secrets removed).";
        }
        catch (Exception ex)
        {
            Status = "Could not copy: " + ex.Message;
        }
    }

    private void Export()
    {
        try
        {
            var dir = _exportDirectory();
            System.IO.Directory.CreateDirectory(dir);
            var path = System.IO.Path.Combine(dir, $"gyuki-runtime-console-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            System.IO.File.WriteAllText(path, Text());
            Status = $"Exported {Lines.Count:N0} lines to {path} (personal paths, names and secrets removed).";
        }
        catch (Exception ex)
        {
            Status = "Export failed: " + ex.Message;
        }
    }

    private void Clear()
    {
        _console.Clear();
        _last = -1;
        LastHint = null;
        Rebuild();
        Status = "Cleared.";
    }
}
