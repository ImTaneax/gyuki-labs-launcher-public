using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Configuration;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher;

public sealed partial class RuntimeViewModel : ObservableObject
{
    private readonly IRuntimeAdapter _runtimeAdapter;
    private readonly IConfigurationStore? _configurationStore;

    public RuntimeViewModel(IRuntimeAdapter runtimeAdapter, IConfigurationStore? configurationStore = null)
    {
        _runtimeAdapter = runtimeAdapter;
        _configurationStore = configurationStore;
        RefreshCommand = new AsyncRelayCommand(() => LoadAsync());
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Version))]
    private RuntimeDescriptor? _runtime;

    public string Version => Runtime?.DisplayVersion ?? "Unknown";

    [ObservableProperty]
    private string _statusText = "Unknown";

    [ObservableProperty]
    private string _actionStatus = string.Empty;

    public ICommand RefreshCommand { get; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_configurationStore is not null)
        {
            var config = await _configurationStore.LoadAsync(cancellationToken);
            var configured = config?.RuntimeExecutablePath;
            var path = !string.IsNullOrWhiteSpace(configured) ? configured : App.DefaultRuntimePath();
            if (!string.Equals(App.VictoryRuntime.ExecutablePath, path, StringComparison.OrdinalIgnoreCase))
                App.VictoryRuntime.SetExecutablePath(path);
        }

        Runtime = await _runtimeAdapter.GetInstalledAsync(cancellationToken);
        StatusText = Runtime is null
            ? "Runtime not installed"
            : $"VIctory {Runtime.DisplayVersion} ({Runtime.Channel})";
    }

    public async Task SetRuntimePathAsync(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            ActionStatus = "No runtime executable selected.";
            return;
        }

        if (!System.IO.File.Exists(executablePath))
        {
            ActionStatus = "Selected file does not exist: " + executablePath;
            return;
        }

        try
        {
            App.VictoryRuntime.SetExecutablePath(executablePath);
            var installed = await _runtimeAdapter.GetInstalledAsync();
            if (installed is null)
            {
                ActionStatus = "The selected file was not accepted as a valid VIctory runtime executable. Please select a valid victory.exe.";
                return;
            }

            if (_configurationStore is not null)
            {
                await _configurationStore.UpdateAsync(c =>
                {
                    c.RuntimeExecutablePath = executablePath;
                    c.RuntimeVersion = installed.Version;
                });
            }

            Runtime = installed;
            StatusText = $"VIctory {Runtime.DisplayVersion} ({Runtime.Channel})";
            ActionStatus = "Runtime selected: " + executablePath;
        }
        catch (Exception ex)
        {
            ActionStatus = "Failed to set runtime: " + ex.Message;
        }
    }
}
