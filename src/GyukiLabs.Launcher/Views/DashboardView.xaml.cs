using System.Windows;
using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class DashboardView : UserControl
{
    private bool _loaded;

    public DashboardView()
    {
        InitializeComponent();
        _ = App.DashboardViewModel.LoadAsync();
        Loaded += (_, _) => _loaded = true;
        // Two columns as in the reference; one under the other when narrow (the reference's 900 px rule).
        SizeChanged += (_, e) => Stack(e.NewSize.Width < 760);
    }

    private void Stack(bool narrow)
    {
        Grid.SetColumn(QuickPanel, narrow ? 0 : 2);
        Grid.SetRow(QuickPanel, narrow ? 1 : 0);
        Grid.SetColumnSpan(SystemPanel, narrow ? 3 : 1);
        Grid.SetColumnSpan(QuickPanel, narrow ? 3 : 1);
    }

    // Quick settings are saved as soon as one changes (the same store as the Graphics page).
    private async void OnQuickChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loaded && e.RemovedItems.Count > 0) await App.GraphicsViewModel.ApplyAsync();
    }

    private void OnViewProjects(object sender, RoutedEventArgs e) => App.Navigate("projects");
    private void OnRuntime(object sender, RoutedEventArgs e) => App.Navigate("runtime");
    private void OnShaders(object sender, RoutedEventArgs e) => App.Navigate("shaders");
    private void OnDiagnostics(object sender, RoutedEventArgs e) => App.Navigate("diagnostics");
    private void OnGraphics(object sender, RoutedEventArgs e) => App.Navigate("graphics");
}
