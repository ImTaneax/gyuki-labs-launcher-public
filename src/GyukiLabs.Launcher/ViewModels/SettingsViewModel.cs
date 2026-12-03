using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Configuration;

namespace GyukiLabs.Launcher;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IConfigurationStore _configurationStore;

    public SettingsViewModel(IConfigurationStore configurationStore)
    {
        _configurationStore = configurationStore;
        SaveCommand = new AsyncRelayCommand(SaveAsync);
    }

    [ObservableProperty] private string _gameExecutablePath = string.Empty;
    [ObservableProperty] private string _gameFolderPath = string.Empty;
    [ObservableProperty] private string _runtimeIdentifier = "victory";
    [ObservableProperty] private string _optimizationProfileId = "auto";
    [ObservableProperty] private string? _outputResolution;
    [ObservableProperty] private double? _renderScale;
    [ObservableProperty] private string? _upscaler;
    [ObservableProperty] private bool _shaderPreparationEnabled;
    [ObservableProperty] private bool _saveLogs;
    [ObservableProperty] private bool _gamingMode = true;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public IAsyncRelayCommand SaveCommand { get; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await _configurationStore.LoadAsync(cancellationToken);
        if (configuration is null)
        {
            return;
        }

        GameExecutablePath = configuration.GameExecutablePath;
        GameFolderPath = configuration.GameFolderPath;
        RuntimeIdentifier = configuration.RuntimeIdentifier;
        OptimizationProfileId = configuration.OptimizationProfileId;
        OutputResolution = configuration.OutputResolution;
        RenderScale = configuration.RenderScale;
        Upscaler = configuration.Upscaler;
        ShaderPreparationEnabled = configuration.ShaderPreparationEnabled;
        SaveLogs = configuration.SaveLogs;
        GamingMode = configuration.GamingMode;
    }

    private async Task SaveAsync()
    {
        try
        {
            await _configurationStore.UpdateAsync(configuration =>
            {
                configuration.GameExecutablePath = GameExecutablePath;
                configuration.GameFolderPath = GameFolderPath;
                configuration.RuntimeIdentifier = RuntimeIdentifier;
                configuration.OptimizationProfileId = OptimizationProfileId;
                configuration.OutputResolution = OutputResolution ?? string.Empty;
                configuration.RenderScale = RenderScale;
                configuration.Upscaler = Upscaler;
                configuration.ShaderPreparationEnabled = ShaderPreparationEnabled;
                configuration.SaveLogs = SaveLogs;
                configuration.GamingMode = GamingMode;
            });
            StatusMessage = $"Saved at {DateTime.Now:HH:mm:ss}.";
        }
        catch (Exception ex)
        {
            StatusMessage = "Save failed: " + ex.Message;
        }
    }
}
