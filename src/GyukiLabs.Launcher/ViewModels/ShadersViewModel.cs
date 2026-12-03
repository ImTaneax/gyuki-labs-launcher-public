using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher;

public sealed partial class ShadersViewModel : ObservableObject
{
    private readonly IRuntimeAdapter _runtimeAdapter;

    public ShadersViewModel(IRuntimeAdapter runtimeAdapter)
    {
        _runtimeAdapter = runtimeAdapter;
        PrepareCommand = new AsyncRelayCommand(Prepare);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrepared))]
    private string _state = "Not Prepared";

    [ObservableProperty]
    private string _message = string.Empty;

    public bool IsPrepared => string.Equals(State, "Ready", StringComparison.OrdinalIgnoreCase);

    public IAsyncRelayCommand PrepareCommand { get; }

    public Task LoadAsync(string? gameFolderPath, CancellationToken cancellationToken = default)
    {
        State = "Not Prepared";
        Message = string.Empty;
        return Task.CompletedTask;
    }

    private async Task Prepare()
    {
        if (string.IsNullOrWhiteSpace(App.DashboardViewModel.GameFolderPath) || !System.IO.Directory.Exists(App.DashboardViewModel.GameFolderPath))
        {
            State = "Failed";
            Message = "Select a valid game folder before preparing shaders.";
            return;
        }

        var runtime = await _runtimeAdapter.GetInstalledAsync();
        if (runtime is null)
        {
            State = "Failed";
            Message = "No valid VIctory runtime selected. Use Runtime > Select runtime... to choose an existing victory.exe, then try again.";
            return;
        }

        State = "Preparing";
        Message = "Shader preparation started.";
        var result = await _runtimeAdapter.PrepareShadersAsync(
            new RuntimePreparationOptions { GameFolderPath = App.DashboardViewModel.GameFolderPath },
            CancellationToken.None);
        State = result.Success ? "Ready" : "Failed";
        Message = result.ErrorMessage ?? (result.Success ? "Shader preparation finished." : "Shader preparation failed.");
    }
}
