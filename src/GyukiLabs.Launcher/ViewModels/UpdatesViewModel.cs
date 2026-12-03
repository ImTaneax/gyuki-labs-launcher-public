using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Runtime;
using GyukiLabs.Launcher.Core.Updates;

namespace GyukiLabs.Launcher;

public sealed partial class UpdatesViewModel : ObservableObject
{
    private readonly IUpdateService _updateService;
    private readonly IRuntimeAdapter _runtimeAdapter;

    [ObservableProperty] private string _launcherVersion = "0.1.0";
    [ObservableProperty] private string _latestLauncherVersion = "Not checked";
    [ObservableProperty] private bool _updateAvailable;
    [ObservableProperty] private string _runtimeVersion = "Unknown";
    [ObservableProperty] private string _latestRuntimeVersion = "Not checked";
    [ObservableProperty] private bool _runtimeUpdateAvailable;
    [ObservableProperty] private string _statusMessage = "Automatic update checks are not configured in this build. No remote update endpoint is set.";
    [ObservableProperty] private string _releasePageUrl = "https://github.com/ImTaneax/gyuki-labs-launcher-public/releases";

    public UpdatesViewModel(IUpdateService updateService, IRuntimeAdapter runtimeAdapter)
    {
        _updateService = updateService;
        _runtimeAdapter = runtimeAdapter;
        CheckUpdateCommand = new AsyncRelayCommand(CheckForUpdatesAsync);
        OpenReleasePageCommand = new RelayCommand(OpenReleasePage);
    }

    public ICommand CheckUpdateCommand { get; }
    public ICommand OpenReleasePageCommand { get; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var runtime = await _runtimeAdapter.GetInstalledAsync(cancellationToken);
        RuntimeVersion = runtime?.IsInstalled == true ? runtime.DisplayVersion : "Not connected";
    }

    private async Task CheckForUpdatesAsync()
    {
        var status = await _updateService.CheckAsync();
        UpdateAvailable = status.UpdateAvailable;
        RuntimeUpdateAvailable = false;
        LatestLauncherVersion = status.LatestVersion ?? "Unknown";
        LatestRuntimeVersion = "Manual check required";
        ReleasePageUrl = status.ReleasePageUrl ?? ReleasePageUrl;
        StatusMessage = status.Message ?? StatusMessage;

        var runtime = await _runtimeAdapter.GetInstalledAsync();
        RuntimeVersion = runtime?.IsInstalled == true ? runtime.DisplayVersion : "Not connected";
    }

    private void OpenReleasePage()
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = ReleasePageUrl, UseShellExecute = true });
            StatusMessage = "Opened the official releases page. Verify downloads before installing.";
        }
        catch (Exception ex)
        {
            StatusMessage = "Could not open releases page: " + ex.Message;
        }
    }
}
