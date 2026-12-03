using System.Windows;
using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class ProjectsView : UserControl
{
    public ProjectsView()
    {
        InitializeComponent();
    }

    private void OnOpen(object sender, RoutedEventArgs e) => App.Navigate("overview");
}
