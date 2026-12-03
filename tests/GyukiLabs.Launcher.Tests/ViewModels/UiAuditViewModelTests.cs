using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Process;
using GyukiLabs.Launcher.Core.Runtime;
using GyukiLabs.Launcher.Core.Updates;
using Xunit;

namespace GyukiLabs.Launcher.Tests.ViewModels;

public sealed class UiAuditViewModelTests
{
    [Fact]
    public async Task Updates_Check_SetsHonestStatus()
    {
        var vm = new UpdatesViewModel(new FakeUpdateService(), new FakeRuntimeAdapter());

        await ((CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)vm.CheckUpdateCommand).ExecuteAsync(null);

        Assert.False(vm.UpdateAvailable);
        Assert.False(vm.RuntimeUpdateAvailable);
        Assert.Equal("0.1.0", vm.LatestLauncherVersion);
        Assert.Equal("Manual check required", vm.LatestRuntimeVersion);
        Assert.Contains("not configured", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Community_OpenLink_Null_SetsStatus()
    {
        var vm = new CommunityViewModel();

        vm.OpenLinkCommand.Execute(null);

        Assert.Equal("No link available.", vm.StatusMessage);
    }

    [Fact]
    public void Community_Links_IncludeUrls()
    {
        var vm = new CommunityViewModel();

        Assert.All(vm.Links, link => Assert.False(string.IsNullOrWhiteSpace(link.Url)));
        Assert.Contains(vm.Links, link => link.Url == CommunityViewModel.DiscordUrl);
        // The launcher repository is private: no community link may point there.
        Assert.DoesNotContain(vm.Links, link => link.Url.Contains("gyuki-labs-launcher", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void About_HasRepositoryUrl_AndDefaultStatus()
    {
        var vm = new AboutViewModel();

        Assert.Equal("https://github.com/ImTaneax/gyuki-labs-launcher-public", AboutViewModel.RepositoryUrl);
        Assert.Equal(string.Empty, vm.StatusMessage);
        Assert.True(vm.OpenRepositoryCommand.CanExecute(null));
    }

    [Fact]
    public void Dashboard_OpenGameFolderCommand_DisabledWithoutFolder()
    {
        var vm = CreateDashboard();

        vm.GameFolderPath = string.Empty;

        Assert.False(vm.OpenGameFolderCommand.CanExecute(null));
    }

    [Fact]
    public void Dashboard_OpenGameFolderCommand_EnabledForExistingFolder()
    {
        var dir = Path.Combine(Path.GetTempPath(), "gyuki-ui-audit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var vm = CreateDashboard();
            vm.GameFolderPath = dir;

            Assert.True(vm.OpenGameFolderCommand.CanExecute(null));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static DashboardViewModel CreateDashboard()
    {
        return new DashboardViewModel(
            new FakeHardwareProvider(),
            new FakeRuntimeAdapter(),
            new FakeProcessManager(),
            new FakeDiagnosticsService(),
            new FakeLogService());
    }

    private sealed class FakeHardwareProvider : IHardwareProvider
    {
        public Task<HardwareSnapshot> DetectAsync(CancellationToken cancellationToken = default) => Task.FromResult(new HardwareSnapshot());
    }

    private sealed class FakeRuntimeAdapter : IRuntimeAdapter
    {
        public RuntimeDescriptor? Installed => null;
        public Task<RuntimeDescriptor?> GetInstalledAsync(CancellationToken cancellationToken = default) => Task.FromResult<RuntimeDescriptor?>(null);
        public Task<IReadOnlyList<RuntimeDescriptor>> GetAvailableAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RuntimeDescriptor>>(Array.Empty<RuntimeDescriptor>());
        public RuntimeLaunchResult Launch(RuntimeLaunchOptions options) => new();
        public Task<RuntimePreparationResult> PrepareShadersAsync(RuntimePreparationOptions options, CancellationToken cancellationToken = default) => Task.FromResult(new RuntimePreparationResult());
    }

    private sealed class FakeProcessManager : IGameProcessManager
    {
        public GameProcessInfo? Current => null;
        public Task<GameProcessInfo?> StartAsync(RuntimeLaunchOptions options, CancellationToken cancellationToken = default) => Task.FromResult<GameProcessInfo?>(null);
        public Task<GameProcessInfo?> StopAsync(CancellationToken cancellationToken = default) => Task.FromResult<GameProcessInfo?>(null);
        public event EventHandler? Exited { add { } remove { } }
    }

    private sealed class FakeDiagnosticsService : IDiagnosticsService
    {
        public Task<DiagnosticSummary> CollectAsync(CancellationToken cancellationToken = default) => Task.FromResult(new DiagnosticSummary());
        public Task<IReadOnlyList<LogEntry>> GetLogsAsync(LogQuery? query = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LogEntry>>(Array.Empty<LogEntry>());
    }

    private sealed class FakeLogService : ILogService
    {
        public Task WriteAsync(LogEntry entry, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<LogEntry>> GetRecentAsync(int take = 200, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LogEntry>>(Array.Empty<LogEntry>());
        public Task ClearAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeUpdateService : IUpdateService
    {
        public Task<UpdateStatus> CheckAsync(CancellationToken cancellationToken = default) => Task.FromResult(new UpdateStatus
        {
            UpdateAvailable = false,
            LatestVersion = "0.1.0",
            ReleaseChannel = "alpha",
            ReleasePageUrl = "https://github.com/ImTaneax/gyuki-labs-launcher-public/releases",
            CheckSupported = false,
            Message = "Automatic update checks are not configured in this build. No remote update endpoint is set. Check the official releases page manually."
        });
    }
}
