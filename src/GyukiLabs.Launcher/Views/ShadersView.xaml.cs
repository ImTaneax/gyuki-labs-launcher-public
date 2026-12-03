using System.Windows;
using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class ShadersView : UserControl
{
    public ShadersView()
    {
        InitializeComponent();
        _ = App.ShadersViewModel.LoadAsync(App.DashboardViewModel.GameFolderPath);
    }

    private void OnRuntime(object sender, RoutedEventArgs e) => App.Navigate("runtime");
}
