using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Backups;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Backups;

public sealed class BackupsViewModelTests
{
    private sealed class FakeBackups : IBackupService
    {
        public List<RestoreRequest> Restores { get; } = new();
        public List<string> Created { get; } = new();

        public IReadOnlyList<BackupInfo> Items { get; set; } = new[]
        {
            new BackupInfo { Id = "20261202-120000-bbbbbbbb", CreatedAtUtc = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero), SourcePath = @"C:\s" },
            new BackupInfo { Id = "20261201-120000-aaaaaaaa", CreatedAtUtc = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero), SourcePath = @"C:\s" },
        };

        public Task<BackupInfo> CreateAsync(string sourcePath, CancellationToken cancellationToken = default)
        {
            Created.Add(sourcePath);
            return Task.FromResult(new BackupInfo { Id = "x", Status = "Created" });
        }

        public Task<IReadOnlyList<BackupInfo>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult(Items);

        public Task<BackupInfo> VerifyAsync(string backupId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new BackupInfo { Id = backupId, Status = "Verified" });

        public Task<RestoreResult> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken = default)
        {
            Restores.Add(request);
            return Task.FromResult(new RestoreResult { Outcome = RestoreOutcome.Restored, BackupId = request.BackupId });
        }
    }

    private static IReadOnlyList<BackupLocation> Locations() => new[] { new BackupLocation("Title 1: saves", @"C:\data\saves") };

    [Fact]
    public async Task Restore_DeclinedByUser_DoesNotCallService()
    {
        var fake = new FakeBackups();
        var vm = new BackupsViewModel(fake, Locations, _ => false);
        await vm.RefreshAsync();
        vm.SelectedBackup = vm.Backups.Last();

        await vm.RestoreBackupCommand.ExecuteAsync(null);

        Assert.Empty(fake.Restores);
        Assert.Equal("Restore cancelled.", vm.StatusMessage);
    }

    [Fact]
    public async Task Restore_UsesSelectedBackup_WithConfirmation()
    {
        var fake = new FakeBackups();
        var vm = new BackupsViewModel(fake, Locations, _ => true);
        await vm.RefreshAsync();
        vm.SelectedBackup = vm.Backups.Single(b => b.Id == "20261201-120000-aaaaaaaa");

        await vm.RestoreBackupCommand.ExecuteAsync(null);

        var r = Assert.Single(fake.Restores);
        Assert.Equal("20261201-120000-aaaaaaaa", r.BackupId);
        Assert.True(r.UserConfirmed);
        Assert.False(r.AllowDifferentTarget);
    }

    [Fact]
    public async Task Restore_IsUnavailable_WithoutSelection()
    {
        var vm = new BackupsViewModel(new FakeBackups(), Locations, _ => true);
        await vm.RefreshAsync();
        vm.SelectedBackup = null;

        Assert.False(vm.RestoreBackupCommand.CanExecute(null));
    }

    [Fact]
    public async Task Create_BacksUpTheSelectedDocumentedLocation()
    {
        var fake = new FakeBackups();
        var vm = new BackupsViewModel(fake, Locations, _ => true);
        await vm.RefreshAsync();

        await vm.CreateBackupCommand.ExecuteAsync(null);

        Assert.Equal(@"C:\data\saves", Assert.Single(fake.Created));
    }

    [Fact]
    public void Discover_FindsSavesAndSettings_NotTheGame()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gyuki-loc-tests", Guid.NewGuid().ToString("N"));
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "VIctory", "data", "7952987A", "saves"));
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "VIctory", "data", "7952987A", "storage"));
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "VIctory", "data", "7952987A", "temp"));

            var found = BackupLocations.Discover(root);

            Assert.Equal(2, found.Count);
            Assert.All(found, l => Assert.Contains("7952987A", l.Path));
            Assert.DoesNotContain(found, l => l.Path.EndsWith("temp", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            try { System.IO.Directory.Delete(root, true); } catch { }
        }
    }
}
