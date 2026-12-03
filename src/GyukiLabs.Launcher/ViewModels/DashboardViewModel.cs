using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Process;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher;

public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly IHardwareProvider _hardwareProvider;
    private readonly IRuntimeAdapter _runtimeAdapter;
    private readonly IGameProcessManager _processManager;
    private readonly IDiagnosticsService _diagnosticsService;
    private readonly ILogService _logService;

    public DashboardViewModel(
        IHardwareProvider hardwareProvider,
        IRuntimeAdapter runtimeAdapter,
        IGameProcessManager processManager,
        IDiagnosticsService diagnosticsService,
        ILogService logService)
    {
        _hardwareProvider = hardwareProvider;
        _runtimeAdapter = runtimeAdapter;
        _processManager = processManager;
        _diagnosticsService = diagnosticsService;
        _logService = logService;

        PlayCommand = new AsyncRelayCommand(PlayAsync, () => CanPlay);
        PrepareShadersCommand = new AsyncRelayCommand(PrepareShadersAsync);
        OpenGameFolderCommand = new RelayCommand(OpenGameFolder, () => !string.IsNullOrWhiteSpace(GameFolderPath) && System.IO.Directory.Exists(GameFolderPath));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CpuName))]
    [NotifyPropertyChangedFor(nameof(GpuName))]
    [NotifyPropertyChangedFor(nameof(MemoryText))]
    private HardwareSnapshot _hardware = new();

    [ObservableProperty]
    private RuntimeDescriptor? _runtime;

    [ObservableProperty]
    private string _gameExecutablePath = string.Empty;

    [ObservableProperty]
    private string _gameFolderPath = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanPlay))]
    private bool _isGameConfigured;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanPlay))]
    private bool _isRuntimeInstalled;

    [ObservableProperty]
    private string _runtimeStatusText = "Unknown";

    public string CpuName => Hardware.Cpu?.Model ?? "Unknown";

    public string GpuName => Hardware.Gpu?.Name ?? "Unknown";

    public string MemoryText =>
        Hardware.Memory is null
            ? "Unknown"
            : $"{FormatBytes(Hardware.Memory.AvailableMemoryBytes)} available of {FormatBytes(Hardware.Memory.PhysicalMemoryBytes)}";

    public IAsyncRelayCommand PlayCommand { get; }

    public IAsyncRelayCommand PrepareShadersCommand { get; }

    public ICommand OpenGameFolderCommand { get; }

    public bool CanPlay => IsGameConfigured && IsRuntimeInstalled;

    partial void OnIsGameConfiguredChanged(bool value) => PlayCommand.NotifyCanExecuteChanged();
    partial void OnIsRuntimeInstalledChanged(bool value) => PlayCommand.NotifyCanExecuteChanged();
    partial void OnGameFolderPathChanged(string value) => (OpenGameFolderCommand as RelayCommand)?.NotifyCanExecuteChanged();

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var hardware = await _hardwareProvider.DetectAsync(cancellationToken);
        Hardware = hardware;

        var configuration = await App.ConfigurationStore.LoadAsync(cancellationToken);
        if (configuration is not null)
        {
            GameExecutablePath = configuration.GameExecutablePath;
            GameFolderPath = configuration.GameFolderPath;
            IsGameConfigured = !string.IsNullOrWhiteSpace(GameExecutablePath) && System.IO.File.Exists(GameExecutablePath);
            ApplyConfiguredRuntimePath(configuration.RuntimeExecutablePath);
        }

        Runtime = await _runtimeAdapter.GetInstalledAsync(cancellationToken);
        IsRuntimeInstalled = Runtime?.IsInstalled ?? false;
        RuntimeStatusText = IsRuntimeInstalled ? $"VIctory {Runtime?.DisplayVersion}" : "Runtime not installed";
    }

    private static void ApplyConfiguredRuntimePath(string? configuredPath)
    {
        var path = !string.IsNullOrWhiteSpace(configuredPath) ? configuredPath : App.DefaultRuntimePath();
        if (!string.Equals(App.VictoryRuntime.ExecutablePath, path, StringComparison.OrdinalIgnoreCase))
            App.VictoryRuntime.SetExecutablePath(path);
    }

    private async Task PlayAsync()
    {
        if (_processManager.Current is not null)
        {
            await _logService.WriteAsync(new LogEntry
            {
                Level = "Warning",
                Source = "Dashboard",
                Message = "Play blocked: a game process is already running.",
            });
            return;
        }

        if (!CanPlay)
        {
            await _logService.WriteAsync(new LogEntry
            {
                Level = "Error",
                Source = "Dashboard",
                Message = "Play blocked: runtime not installed or game not configured.",
            });
            return;
        }

        var runtimePath = Runtime?.ExecutablePath ?? App.DefaultRuntimePath();
        Dictionary<string, string> environment;
        string? profileUsed;
        GyukiLabs.Launcher.Core.Configuration.LauncherConfiguration configuration;
        try
        {
            configuration = await App.ConfigurationStore.LoadAsync() ?? new GyukiLabs.Launcher.Core.Configuration.LauncherConfiguration();
            environment = RuntimeLaunchEnvironment.Build(configuration, runtimePath, out profileUsed);
        }
        catch (Exception ex)
        {
            await _logService.WriteAsync(new LogEntry { Level = "Error", Source = "Dashboard", Message = "Play blocked: runtime start profile invalid: " + ex.Message });
            return;
        }
        await _logService.WriteAsync(new LogEntry
        {
            Level = "Info",
            Source = "Dashboard",
            Message = profileUsed is null
                ? $"Launching with the runtime's own defaults (no {RuntimeLaunchEnvironment.ProfileFileName} next to the runtime); {environment.Count} settings passed: {string.Join(", ", environment.Keys.OrderBy(k => k))}"
                : $"Launching with start profile {profileUsed}; {environment.Count} settings passed: {string.Join(", ", environment.Keys.OrderBy(k => k))}",
        });

        var options = new RuntimeLaunchOptions
        {
            RuntimeExecutablePath = runtimePath,
            GameExecutablePath = GameExecutablePath,
            Console = "series-s",
            EnvironmentVariables = environment,
        };

        var started = await _processManager.StartAsync(options);
        if (started is null)
        {
            await _logService.WriteAsync(new LogEntry
            {
                Level = "Error",
                Source = "Dashboard",
                Message = "Runtime launch failed.",
            });
            return;
        }

        if (configuration.GamingMode)
        {
            App.EnterGamingMode();
            await _logService.WriteAsync(new LogEntry { Level = "Info", Source = "Dashboard", Message = "Gaming mode: launcher minimized, memory released, priority lowered until the game exits." });
        }
    }

    private async Task PrepareShadersAsync()
    {
        if (string.IsNullOrWhiteSpace(GameFolderPath))
        {
            await _logService.WriteAsync(new LogEntry
            {
                Level = "Error",
                Source = "Dashboard",
                Message = "Shader preparation blocked: no game folder configured.",
            });
            return;
        }

        await _logService.WriteAsync(new LogEntry
        {
            Level = "Info",
            Source = "Dashboard",
            Message = "Shader preparation started.",
        });

        var result = await _runtimeAdapter.PrepareShadersAsync(
            new RuntimePreparationOptions { GameFolderPath = GameFolderPath });

        await _logService.WriteAsync(new LogEntry
        {
            Level = result.Success ? "Info" : "Error",
            Source = "Dashboard",
            Message = result.Success
                ? "Shader preparation completed."
                : "Shader preparation failed: " + (result.ErrorMessage ?? "unknown error"),
        });
    }

    private void OpenGameFolder()
    {
        if (string.IsNullOrWhiteSpace(GameFolderPath) || !System.IO.Directory.Exists(GameFolderPath))
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Warning",
                Source = "Dashboard",
                Message = "Open game folder blocked: no valid game folder configured.",
            });
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = GameFolderPath,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Error",
                Source = "Dashboard",
                Message = "Failed to open game folder: " + ex.Message,
            });
        }
    }

    private static string FormatBytes(ulong bytes)
    {
        if (bytes >= 1024 * 1024 * 1024)
        {
            return (bytes / (1024 * 1024 * 1024)).ToString("0") + " GB";
        }

        if (bytes >= 1024 * 1024)
        {
            return (bytes / (1024 * 1024)).ToString("0") + " MB";
        }

        return (bytes / 1024).ToString("0") + " KB";
    }
}
