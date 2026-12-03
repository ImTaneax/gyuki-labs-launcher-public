using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Logging;

namespace GyukiLabs.Launcher;

public sealed partial class DiagnosticsViewModel : ObservableObject
{
    private readonly IDiagnosticsService _diagnosticsService;
    private readonly ILogService _logService;
    private readonly DiagnosticsExporter? _exporter;
    private readonly Func<string> _exportDirectory;

    public DiagnosticsViewModel(IDiagnosticsService diagnosticsService, ILogService logService,
        DiagnosticsExporter? exporter = null, Func<string>? exportDirectory = null)
    {
        _diagnosticsService = diagnosticsService;
        _logService = logService;
        _exporter = exporter;
        _exportDirectory = exportDirectory ?? (() => System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        RefreshCommand = new AsyncRelayCommand(() => LoadAsync());
        ExportCommand = new AsyncRelayCommand(ExportAsync, () => _exporter is not null);
        ShowSessionCommand = new AsyncRelayCommand(ShowSessionAsync);
        OpenExportFolderCommand = new RelayCommand(OpenExportFolder, () => HasExport && !string.IsNullOrWhiteSpace(LastExportPath));
    }

    [ObservableProperty]
    private DiagnosticSummary _summary = new();

    [ObservableProperty]
    private IReadOnlyList<LogEntry> _logs = new List<LogEntry>();

    [ObservableProperty]
    private string _exportStatus = "Exports are sanitized: profile path, user and computer names, e-mail addresses and secrets are replaced. No saves or game files are included.";

    [ObservableProperty]
    private string? _lastExportPath;

    [ObservableProperty]
    private bool _hasExport;

    partial void OnHasExportChanged(bool value) => OpenExportFolderCommand.NotifyCanExecuteChanged();
    partial void OnLastExportPathChanged(string? value) => OpenExportFolderCommand.NotifyCanExecuteChanged();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ShowSessionCommand))]
    private LogSession? _selectedSession;

    [ObservableProperty] private string _launcherMemoryText = "Unknown";
    [ObservableProperty] private string _launcherCpuText = "Not measured";

    public ObservableCollection<LogSession> Sessions { get; } = new();

    public ICommand RefreshCommand { get; }

    public IAsyncRelayCommand ExportCommand { get; }

    public IAsyncRelayCommand ShowSessionCommand { get; }

    public IRelayCommand OpenExportFolderCommand { get; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Summary = await _diagnosticsService.CollectAsync(cancellationToken);
        Logs = await _logService.GetRecentAsync(100, cancellationToken);
        var keep = SelectedSession?.Id;
        Sessions.Clear();
        foreach (var s in await _logService.ListSessionsAsync(cancellationToken)) Sessions.Add(s);
        SelectedSession = Sessions.FirstOrDefault(s => s.Id == keep) ?? Sessions.FirstOrDefault();
        RefreshProcessMetrics();
    }

    private void RefreshProcessMetrics()
    {
        try
        {
            using var p = System.Diagnostics.Process.GetCurrentProcess();
            p.Refresh();
            var ws = p.WorkingSet64;
            var priv = p.PrivateMemorySize64;
            LauncherMemoryText = $"{FormatBytes((ulong)Math.Max(0, ws))} working set, {FormatBytes((ulong)Math.Max(0, priv))} private";
        }
        catch
        {
            LauncherMemoryText = "Unavailable";
        }
    }

    private static string FormatBytes(ulong bytes)
    {
        if (bytes >= 1024UL * 1024 * 1024) return (bytes / (1024d * 1024 * 1024)).ToString("0.0") + " GB";
        if (bytes >= 1024UL * 1024) return (bytes / (1024d * 1024)).ToString("0") + " MB";
        if (bytes >= 1024UL) return (bytes / 1024d).ToString("0") + " KB";
        return bytes + " B";
    }

    /// <summary>Shows the selected session's log (an earlier session's too) in the log list.</summary>
    private async Task ShowSessionAsync()
    {
        if (SelectedSession is null) return;
        Logs = await _logService.ReadSessionAsync(SelectedSession.Id, 300);
    }

    private async Task ExportAsync()
    {
        if (_exporter is null) return;
        try
        {
            ExportStatus = "Exporting diagnostics...";
            var path = await Task.Run(() => _exporter.ExportAsync(_exportDirectory()));
            LastExportPath = path;
            HasExport = true;
            ExportStatus = "Export created: " + path;
        }
        catch (Exception ex)
        {
            LastExportPath = null;
            HasExport = false;
            ExportStatus = "Export failed: " + ex.Message;
        }
    }

    private void OpenExportFolder()
    {
        if (string.IsNullOrWhiteSpace(LastExportPath)) return;
        try
        {
            var folder = System.IO.Path.GetDirectoryName(LastExportPath);
            if (string.IsNullOrWhiteSpace(folder) || !System.IO.Directory.Exists(folder))
            {
                ExportStatus = "Export folder not found: " + (folder ?? LastExportPath);
                return;
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = folder, UseShellExecute = true });
            ExportStatus = "Opened folder: " + folder;
        }
        catch (Exception ex)
        {
            ExportStatus = "Could not open export folder: " + ex.Message;
        }
    }
}
