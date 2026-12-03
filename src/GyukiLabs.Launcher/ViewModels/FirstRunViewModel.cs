using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Configuration;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Runtime;
using GyukiLabs.Launcher.Core.Security;

namespace GyukiLabs.Launcher;

public enum FirstRunStep
{
    Welcome = 0,
    System = 1,
    GameFolder = 2,
    Runtime = 3,
    Ready = 4,
}

public sealed partial class FirstRunViewModel : ObservableObject
{
    private readonly IHardwareProvider _hardwareProvider;
    private readonly IRuntimeAdapter _runtimeAdapter;

    public FirstRunViewModel(IHardwareProvider hardwareProvider, IRuntimeAdapter runtimeAdapter)
    {
        _hardwareProvider = hardwareProvider;
        _runtimeAdapter = runtimeAdapter;
        BackCommand = new RelayCommand(GoBack, () => CurrentStep > FirstRunStep.Welcome);
        NextCommand = new RelayCommand(GoNext, () => CanGoNext);
        FinishCommand = new RelayCommand(async () => await FinishAsync());
    }

    [ObservableProperty]
    private FirstRunStep _currentStep;

    [ObservableProperty]
    private string _heading = "Welcome to Gyuki Labs";

    [ObservableProperty]
    private string _body = "Research. Develop. Optimize.";

    [ObservableProperty]
    private HardwareSnapshot _hardware = new();

    [ObservableProperty]
    private bool _hasGameFolder;

    [ObservableProperty]
    private string _gameFolderPath = string.Empty;

    [ObservableProperty]
    private string _gameExecutablePath = string.Empty;

    [ObservableProperty]
    private bool _isRuntimeInstalled;

    public bool CanGoNext => CurrentStep switch
    {
        FirstRunStep.Welcome => true,
        FirstRunStep.System => true,
        FirstRunStep.GameFolder => !string.IsNullOrWhiteSpace(GameFolderPath) && PathValidator.IsExistingDirectory(GameFolderPath),
        FirstRunStep.Runtime => true,
        FirstRunStep.Ready => true,
        _ => false,
    };

    public ICommand BackCommand { get; }

    public ICommand NextCommand { get; }

    public ICommand FinishCommand { get; }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var hardware = await _hardwareProvider.DetectAsync(cancellationToken);
        Hardware = hardware;

        var runtime = await _runtimeAdapter.GetInstalledAsync(cancellationToken);
        IsRuntimeInstalled = runtime?.IsInstalled ?? false;
    }

    /// <summary>1-based step number and count, for "Step 2 of 5".</summary>
    public int StepNumber => (int)CurrentStep + 1;

    public int StepCount => 5;

    public bool IsWelcome => CurrentStep == FirstRunStep.Welcome;
    public bool IsSystem => CurrentStep == FirstRunStep.System;
    public bool IsGameFolder => CurrentStep == FirstRunStep.GameFolder;
    public bool IsRuntime => CurrentStep == FirstRunStep.Runtime;
    public bool IsReady => CurrentStep == FirstRunStep.Ready;

    // Step changes re-evaluate the buttons and the step's text (Back did not before, and the folder
    // step stayed locked when the path was typed after entering it).
    partial void OnCurrentStepChanged(FirstRunStep value)
    {
        UpdateStepContent();
        OnPropertyChanged(nameof(StepNumber));
        OnPropertyChanged(nameof(IsWelcome));
        OnPropertyChanged(nameof(IsSystem));
        OnPropertyChanged(nameof(IsGameFolder));
        OnPropertyChanged(nameof(IsRuntime));
        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(CanGoNext));
        (BackCommand as RelayCommand)?.NotifyCanExecuteChanged();
        (NextCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    partial void OnGameFolderPathChanged(string value)
    {
        HasGameFolder = !string.IsNullOrWhiteSpace(value) && PathValidator.IsExistingDirectory(value);
        OnPropertyChanged(nameof(CanGoNext));
        (NextCommand as RelayCommand)?.NotifyCanExecuteChanged();
    }

    private void GoBack()
    {
        if (CurrentStep > FirstRunStep.Welcome)
        {
            CurrentStep--;
        }
    }

    private void GoNext()
    {
        if (CurrentStep == FirstRunStep.GameFolder && !HasGameFolder)
        {
            return;
        }

        if (CurrentStep < FirstRunStep.Ready)
        {
            CurrentStep++;
        }
    }

    private async Task FinishAsync()
    {
        await App.ConfigurationStore.UpdateAsync(configuration =>
        {
            configuration.GameExecutablePath = GameExecutablePath;
            configuration.GameFolderPath = GameFolderPath;
            configuration.RuntimeIdentifier = "victory";
            configuration.ShaderPreparationEnabled = true;
            configuration.SaveLogs = true;
            configuration.FirstRunCompletedAtUtc = DateTimeOffset.UtcNow;
        });

        App.DashboardViewModel.GameFolderPath = GameFolderPath;
        App.DashboardViewModel.IsGameConfigured = !string.IsNullOrWhiteSpace(GameExecutablePath)
            && System.IO.File.Exists(GameExecutablePath);
        App.Navigate("overview");
    }

    private void UpdateStepContent()
    {
        switch (CurrentStep)
        {
            case FirstRunStep.Welcome:
                Heading = "Welcome to Gyuki Labs";
                Body = "Research. Develop. Optimize.";
                break;
            case FirstRunStep.System:
                Heading = "System Check";
                Body = "We detected your hardware. Continue to configure your game.";
                break;
            case FirstRunStep.GameFolder:
                Heading = "Game Folder";
                Body = "Select the folder that contains the VIctory game executable.";
                HasGameFolder = !string.IsNullOrWhiteSpace(GameFolderPath) && PathValidator.IsExistingDirectory(GameFolderPath);
                break;
            case FirstRunStep.Runtime:
                Heading = "Runtime";
                Body = "The VIctory runtime is required to start games.";
                break;
            case FirstRunStep.Ready:
                Heading = "Setup Complete";
                Body = "You can start the launcher now.";
                break;
        }
    }
}
