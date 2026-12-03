using System.Windows;
using GyukiLabs.Launcher.Core.Backups;
using GyukiLabs.Launcher.Core.Configuration;
using GyukiLabs.Launcher.Core.Diagnostics;
using GyukiLabs.Launcher.Core.Hardware;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Process;
using GyukiLabs.Launcher.Core.Runtime;
using GyukiLabs.Launcher.Core.Updates;

namespace GyukiLabs.Launcher;

public partial class App : Application
{
    public static CachedHardwareProvider HardwareProvider { get; } = new CachedHardwareProvider(new WindowsHardwareProvider());

    public static ILogService LogService { get; } = new FileLogService(DefaultLogDirectory());

    public static IGameProcessManager ProcessManager { get; } = new Win32GameProcessManager(LogService);

    public static VictoryRuntimeAdapter VictoryRuntime { get; } = new VictoryRuntimeAdapter(DefaultRuntimePath(), LogService);
    public static IRuntimeAdapter RuntimeAdapter => VictoryRuntime;

    public static IDiagnosticsService DiagnosticsService { get; } = new DiagnosticsService(HardwareProvider, LogService, RuntimeAdapter);

    public static IConfigurationStore ConfigurationStore { get; } = new JsonConfigurationStore(DefaultConfigPath());

    public static IUpdateService UpdateService { get; } = new StubUpdateService();

    public static IBackupService BackupService { get; } = new FileBackupService(
        DefaultBackupDirectory(),
        isRuntimeRunning: IsGameRuntimeRunning,
        protectedPaths: () => new[] { ConfigurationStore.LoadAsync().GetAwaiter().GetResult()?.GameFolderPath ?? string.Empty });

    /// <summary>
    /// The game started by this launcher, or any VIctory runtime process (one started outside the launcher
    /// holds the saves open too).
    /// </summary>
    public static bool IsGameRuntimeRunning()
    {
        if (ProcessManager.Current is { IsRunning: true }) return true;
        foreach (var name in new[] { "victory", "victory_sm" })
        {
            var found = System.Diagnostics.Process.GetProcessesByName(name);
            try { if (found.Length > 0) return true; }
            finally { foreach (var p in found) p.Dispose(); }
        }
        return false;
    }

    public static DashboardViewModel DashboardViewModel { get; } = new DashboardViewModel(
        HardwareProvider,
        RuntimeAdapter,
        ProcessManager,
        DiagnosticsService,
        LogService);

    public static RuntimeViewModel RuntimeViewModel { get; } = new RuntimeViewModel(RuntimeAdapter, ConfigurationStore);

    public static ShadersViewModel ShadersViewModel { get; } = new ShadersViewModel(RuntimeAdapter);

    public static DiagnosticsViewModel DiagnosticsViewModel { get; } = new DiagnosticsViewModel(
        DiagnosticsService,
        LogService,
        new DiagnosticsExporter(HardwareProvider, LogService, new DiagnosticsSanitizer(), DefaultConfigPath(), "0.1.0"));

    public static RuntimeConsoleViewModel RuntimeConsoleViewModel { get; } = new RuntimeConsoleViewModel();

    public static SettingsViewModel SettingsViewModel { get; } = new SettingsViewModel(ConfigurationStore);

    public static FirstRunViewModel FirstRunViewModel { get; } = new FirstRunViewModel(HardwareProvider, RuntimeAdapter);

    public static GraphicsViewModel GraphicsViewModel { get; } = new GraphicsViewModel(RuntimeAdapter, ConfigurationStore, LogService);

    public static ControlsViewModel ControlsViewModel { get; } = new ControlsViewModel();

    public static BackupsViewModel BackupsViewModel { get; } = new BackupsViewModel(BackupService, () => BackupLocations.Discover(launcherConfigDirectory: System.IO.Path.GetDirectoryName(DefaultConfigPath())));

    public static UpdatesViewModel UpdatesViewModel { get; } = new UpdatesViewModel(UpdateService, RuntimeAdapter);

    public static CommunityViewModel CommunityViewModel { get; } = new CommunityViewModel();

    public static AboutViewModel AboutViewModel { get; } = new AboutViewModel();

    public App()
    {
        InitializeComponent();
    }

    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    /// <summary>Same ID as the installer's shortcuts: the window groups with its pinned/Start shortcut.</summary>
    public const string AppUserModelId = "GyukiLabs.Launcher";

    private static System.Threading.Mutex? _singleInstance;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    /// <summary>
    /// One launcher per data folder: a second start (double click, Start menu while it is minimized) brings the
    /// running window back instead of opening a second one that would write the same settings and logs.
    /// </summary>
    private static bool IsAnotherInstanceRunning()
    {
        var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(LauncherDataRoot().ToUpperInvariant())))[..16];
        _singleInstance = new System.Threading.Mutex(true, @"Local\GyukiLabs.Launcher." + key, out var created);
        if (created) return false;
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var other in System.Diagnostics.Process.GetProcessesByName(self.ProcessName))
        {
            using (other)
            {
                if (other.Id == self.Id || other.MainWindowHandle == IntPtr.Zero) continue;
                ShowWindow(other.MainWindowHandle, 9); // SW_RESTORE
                SetForegroundWindow(other.MainWindowHandle);
            }
        }
        return true;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        if (IsAnotherInstanceRunning())
        {
            Shutdown();
            return;
        }
        try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); } catch { }
        base.OnStartup(e);
        // WMI hardware queries run once, on a pool thread, while the window is being built.
        HardwareProvider.Prefetch();
        var mainWindow = new MainWindow();
        mainWindow.Show();

        // When the game ends, the launcher gets its normal priority back (Gaming mode lowered it).
        ProcessManager.Exited += (_, _) => Current?.Dispatcher.BeginInvoke(() => LauncherFootprint.Background(false));

        // Once the first page has settled, give the start-up garbage back to Windows.
        var idleTrim = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(8) };
        idleTrim.Tick += (_, _) => { idleTrim.Stop(); LauncherFootprint.Trim(); };
        idleTrim.Start();
    }

    /// <summary>Gaming mode: minimize the launcher, lower its priority and release its memory while the game runs.</summary>
    public static void EnterGamingMode()
    {
        if (Current?.MainWindow is { } window) window.WindowState = WindowState.Minimized;
        LauncherFootprint.Background(true);
        LauncherFootprint.Trim();
    }

    /// <summary>Shows a page by key ("overview", "runtime", ...); set by the main window.</summary>
    public static Action<string> Navigate { get; set; } = _ => { };

    protected override void OnExit(ExitEventArgs e)
    {
        // The log is written by a background task: let it write what is queued before the process ends.
        if (LogService is IDisposable disposable)
        {
            try { disposable.Dispose(); } catch { }
        }
        base.OnExit(e);
    }

    // Explicit isolated root for controlled local integration tests. Normal installations use per-user directory.
    private static string LauncherDataRoot()
    {
        var testRoot = Environment.GetEnvironmentVariable("GYUKI_LAUNCHER_TEST_ROOT");
        if (!string.IsNullOrWhiteSpace(testRoot))
            return System.IO.Path.GetFullPath(testRoot);
        return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GyukiLabs", "Launcher");
    }

    public static string DefaultRuntimePath()
    {
        return System.IO.Path.Combine(
            LauncherDataRoot(),
            "runtimes",
            "victory",
            "victory.exe");
    }

    public static string DefaultConfigPath()
    {
        return System.IO.Path.Combine(
            LauncherDataRoot(),
            "config",
            "launcher.json");
    }

    public static string DefaultLogDirectory()
    {
        return System.IO.Path.Combine(
            LauncherDataRoot(),
            "logs");
    }

    public static string DefaultBackupDirectory()
    {
        return System.IO.Path.Combine(
            LauncherDataRoot(),
            "backups");
    }
}
