using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace GyukiLabs.Launcher.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        _ = App.SettingsViewModel.LoadAsync();
    }

    private void OnBrowseFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select the game folder" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) App.SettingsViewModel.GameFolderPath = dialog.FolderName;
    }

    private void OnBrowseExe(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Select the game executable", Filter = "Programs (*.exe)|*.exe" };
        if (!string.IsNullOrWhiteSpace(App.SettingsViewModel.GameFolderPath) && System.IO.Directory.Exists(App.SettingsViewModel.GameFolderPath))
            dialog.InitialDirectory = App.SettingsViewModel.GameFolderPath;
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) App.SettingsViewModel.GameExecutablePath = dialog.FileName;
    }


}
