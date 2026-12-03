using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Backups;

namespace GyukiLabs.Launcher;

/// <summary>
/// Backups of the documented save and settings folders (never the game installation). A restore takes the
/// backup selected in the list, asks the user first, and keeps whatever was at the target.
/// </summary>
public sealed partial class BackupsViewModel : ObservableObject
{
    private readonly IBackupService _backupService;
    private readonly Func<IReadOnlyList<BackupLocation>> _discoverLocations;
    private readonly Func<string, bool> _confirm;
    private CancellationTokenSource? _running;

    public ObservableCollection<BackupLocation> Locations { get; } = new();

    public ObservableCollection<BackupInfo> Backups { get; } = new();

    [ObservableProperty] private string _statusMessage = "No backups yet.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateBackupCommand))]
    private BackupLocation? _selectedLocation;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(VerifyBackupCommand), nameof(RestoreBackupCommand))]
    private BackupInfo? _selectedBackup;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateBackupCommand), nameof(VerifyBackupCommand), nameof(RestoreBackupCommand), nameof(CancelCommand))]
    private bool _isBusy;

    /// <param name="confirm">Asks the user (a dialog in the app; tests answer it). Restores never run without it.</param>
    public BackupsViewModel(IBackupService backupService, Func<IReadOnlyList<BackupLocation>> discoverLocations, Func<string, bool>? confirm = null)
    {
        _backupService = backupService;
        _discoverLocations = discoverLocations;
        _confirm = confirm ?? AskWithDialog;
        CreateBackupCommand = new AsyncRelayCommand(CreateBackupAsync, () => !IsBusy && SelectedLocation is not null);
        VerifyBackupCommand = new AsyncRelayCommand(VerifyBackupAsync, () => !IsBusy && SelectedBackup is not null);
        RestoreBackupCommand = new AsyncRelayCommand(RestoreBackupAsync, () => !IsBusy && SelectedBackup is not null);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        CancelCommand = new RelayCommand(() => _running?.Cancel(), () => IsBusy);
    }

    public IAsyncRelayCommand CreateBackupCommand { get; }
    public IAsyncRelayCommand VerifyBackupCommand { get; }
    public IAsyncRelayCommand RestoreBackupCommand { get; }
    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand CancelCommand { get; }

    public async Task RefreshAsync()
    {
        var keepLocation = SelectedLocation?.Path;
        var keepBackup = SelectedBackup?.Id;
        Locations.Clear();
        foreach (var l in await Task.Run(_discoverLocations)) Locations.Add(l);
        SelectedLocation = Locations.FirstOrDefault(l => l.Path == keepLocation) ?? Locations.FirstOrDefault();

        Backups.Clear();
        foreach (var b in await _backupService.ListAsync()) Backups.Add(b);
        SelectedBackup = Backups.FirstOrDefault(b => b.Id == keepBackup);
        if (!IsBusy)
        {
            StatusMessage = Locations.Count == 0
                ? "No save or settings folders found yet (start the game once)."
                : Backups.Count == 0 ? "No backups yet." : $"{Backups.Count} backup(s). Select one to verify or restore.";
        }
    }

    private async Task CreateBackupAsync()
    {
        var location = SelectedLocation;
        if (location is null) return;
        await Busy($"Backing up {location.Name}…", async token =>
        {
            var result = await _backupService.CreateAsync(location.Path, token);
            return result.Status == "Created" ? $"Backup created: {result.Id}" : $"Backup failed: {result.Error}";
        });
    }

    private async Task VerifyBackupAsync()
    {
        var backup = SelectedBackup;
        if (backup is null) return;
        await Busy($"Verifying {backup.Id}…", async token =>
        {
            var result = await _backupService.VerifyAsync(backup.Id, token);
            return result.Status == "Verified" ? $"Backup verified: {result.Id}" : $"Verify failed: {result.Error ?? result.Status}";
        });
    }

    private async Task RestoreBackupAsync()
    {
        var backup = SelectedBackup;
        if (backup is null) return;
        var question =
            $"Restore backup {backup.Id} from {backup.CreatedAtUtc.ToLocalTime():g}?\n\n" +
            $"Target: {backup.SourcePath}\n\n" +
            "The game must be closed. What is at the target now is kept beside it (renamed), not deleted.";
        if (!_confirm(question))
        {
            StatusMessage = "Restore cancelled.";
            return;
        }
        await Busy($"Restoring {backup.Id}…", async token =>
        {
            var result = await _backupService.RestoreAsync(new RestoreRequest { BackupId = backup.Id, UserConfirmed = true }, token);
            return result.Outcome switch
            {
                RestoreOutcome.Restored => result.PreviousDataPath is null
                    ? $"Restored {result.BackupId}."
                    : $"Restored {result.BackupId}. The previous data is kept at {result.PreviousDataPath}.",
                RestoreOutcome.Cancelled => "Restore cancelled; nothing was replaced.",
                _ => $"Restore not done ({result.Outcome}): {result.Error}",
            };
        });
    }

    private async Task Busy(string doing, Func<CancellationToken, Task<string>> work)
    {
        using var cts = new CancellationTokenSource();
        _running = cts;
        IsBusy = true;
        StatusMessage = doing;
        string message;
        try
        {
            message = await work(cts.Token);
        }
        catch (Exception ex)
        {
            message = "Failed: " + ex.Message;
        }
        finally
        {
            _running = null;
            IsBusy = false;
        }
        await RefreshAsync();
        StatusMessage = message;
    }

    private static bool AskWithDialog(string question) =>
        System.Windows.MessageBox.Show(question, "Restore backup", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning, System.Windows.MessageBoxResult.No) == System.Windows.MessageBoxResult.Yes;
}
