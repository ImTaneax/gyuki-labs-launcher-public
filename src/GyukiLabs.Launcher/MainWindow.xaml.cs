using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GyukiLabs.Launcher.Views;

namespace GyukiLabs.Launcher;

public partial class MainWindow : Window
{
    private static readonly (string Name, string Icon)[] Workspace =
    {
        ("Overview", "Icon.Home"), ("Projects", "Icon.Projects"), ("Graphics", "Icon.Graphics"),
        ("Runtime", "Icon.Runtime"), ("Shaders", "Icon.Shaders"), ("Controls", "Icon.Controls"),
        ("Diagnostics", "Icon.Diagnostics"), ("Backups", "Icon.Backups"), ("Updates", "Icon.Updates"),
    };

    private static readonly (string Name, string Icon)[] Labs =
    {
        ("Community", "Icon.Community"), ("Settings", "Icon.Settings"), ("About", "Icon.About"),
    };

    private readonly Dictionary<string, RadioButton> _nav = new();
    private readonly Dictionary<string, object> _views = new(StringComparer.OrdinalIgnoreCase);
    private bool _switching;

    public MainWindow()
    {
        InitializeComponent();
        AddNav(NavMain, Workspace);
        AddNav(NavLabs, Labs);
        App.Navigate = key => Dispatcher.Invoke(() => ShowView(key));
        SizeChanged += (_, e) => ApplyWidth(e.NewSize.Width);
        // A dark title bar like the app: on Windows' light one the mark's white part was invisible.
        SourceInitialized += (_, _) => UseDarkTitleBar();
        ShowView("overview");
        Loaded += async (_, _) =>
        {
            var configuration = await App.ConfigurationStore.LoadAsync();
            if (configuration?.FirstRunCompletedAtUtc is null) ShowView("firstrun");
            await App.DashboardViewModel.LoadAsync();
            UpdateRuntimeStatus();
        };
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>DWMWA_USE_IMMERSIVE_DARK_MODE (20; Windows 10 20H1 and newer). Ignored where unsupported.</summary>
    private void UseDarkTitleBar()
    {
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            var on = 1;
            DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int));
        }
        catch { }
    }

    /// <summary>Narrow windows: the reference's small-screen sidebar (narrower, smaller brand text).</summary>
    private void ApplyWidth(double width)
    {
        // The reference's breakpoint: @media (max-width: 900px) → 180 px sidebar, 12/7 px brand text.
        var narrow = width <= 900;
        SideColumn.Width = new GridLength(narrow ? 180 : 230);
        BrandName.FontSize = narrow ? 12 : 15;
        BrandTagline.FontSize = narrow ? 7 : 9;
        BrandCopy.Margin = new Thickness(narrow ? 8 : 12, 0, 0, 0);
        MainContent.Margin = narrow ? new Thickness(20, 24, 20, 24) : new Thickness(32, 32, 32, 28);
    }

    private void AddNav(Panel host, (string Name, string Icon)[] items)
    {
        foreach (var (name, icon) in items)
        {
            var item = new RadioButton
            {
                Content = name,
                Tag = (Geometry)FindResource(icon),
                Style = (Style)FindResource("S.Nav"),
                ToolTip = name,
            };
            System.Windows.Automation.AutomationProperties.SetName(item, name);
            item.Checked += (_, _) => { if (!_switching) ShowView(name.ToLowerInvariant()); };
            host.Children.Add(item);
            _nav[name.ToLowerInvariant()] = item;
        }
    }

    private void RefreshViewData(string key)
    {
        // Cached views keep UI state, but data can become stale. Refresh lightweight VM data on navigation.
        switch (key)
        {
            case "runtime":
                _ = App.RuntimeViewModel.LoadAsync();
                break;
            case "diagnostics":
                _ = App.DiagnosticsViewModel.LoadAsync();
                break;
            case "shaders":
                _ = App.ShadersViewModel.LoadAsync(App.DashboardViewModel.GameFolderPath);
                break;
            case "settings":
                _ = App.SettingsViewModel.LoadAsync();
                break;
            case "updates":
                _ = App.UpdatesViewModel.LoadAsync();
                break;
            case "overview":
            case "projects":
                _ = App.DashboardViewModel.LoadAsync();
                break;
        }
    }

    private void UpdateRuntimeStatus()
    {
        var installed = App.DashboardViewModel.IsRuntimeInstalled;
        TopBarStatus.Text = "Runtime: " + (installed ? App.DashboardViewModel.Runtime?.DisplayVersion ?? "connected" : "not connected");
        SideStatus.Text = installed ? App.DashboardViewModel.RuntimeStatusText : "Runtime not connected";
        StatusDot.Fill = installed ? new SolidColorBrush(Color.FromRgb(0x4C, 0xC2, 0x7A)) : (Brush)FindResource("B.Warning");
    }

    private void ShowView(string key)
    {
        if (!_views.TryGetValue(key, out var content))
        {
            content = key switch
            {
                "runtime" => new RuntimeView { DataContext = App.RuntimeViewModel },
                "shaders" => new ShadersView { DataContext = App.ShadersViewModel },
                "diagnostics" => new DiagnosticsView { DataContext = App.DiagnosticsViewModel },
                "settings" => new SettingsView { DataContext = App.SettingsViewModel },
                "firstrun" => new FirstRunView { DataContext = App.FirstRunViewModel },
                "projects" => new ProjectsView { DataContext = App.DashboardViewModel },
                "graphics" => new GraphicsView { DataContext = App.GraphicsViewModel },
                "controls" => new ControlsView { DataContext = App.ControlsViewModel },
                "backups" => new BackupsView { DataContext = App.BackupsViewModel },
                "updates" => new UpdatesView { DataContext = App.UpdatesViewModel },
                "community" => new CommunityView { DataContext = App.CommunityViewModel },
                "about" => new AboutView { DataContext = App.AboutViewModel },
                _ => new DashboardView { DataContext = App.DashboardViewModel },
            };
            _views[key] = content;
        }
        MainContent.Content = content;
        ContentScroll.ScrollToTop();
        TopBarTitle.Text = key == "firstrun" ? "Setup" : char.ToUpperInvariant(key[0]) + key[1..];
        _switching = true;
        foreach (var (name, item) in _nav) item.IsChecked = name == key;
        _switching = false;
        if (key == "overview") UpdateRuntimeStatus();
        RefreshViewData(key);
    }
}
