using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class RuntimeView : UserControl
{
    public RuntimeView()
    {
        InitializeComponent();
        _ = App.RuntimeViewModel.LoadAsync();
    }

    /// <summary>Opens the folder of the actually selected runtime (or the default runtime folder).</summary>
    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        var selected = App.VictoryRuntime.ExecutablePath;
        var folder = !string.IsNullOrWhiteSpace(selected)
            ? Path.GetDirectoryName(selected)
            : Path.GetDirectoryName(App.DefaultRuntimePath());
        if (string.IsNullOrWhiteSpace(folder)) folder = Path.GetDirectoryName(App.DefaultRuntimePath())!;
        try
        {
            Directory.CreateDirectory(folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = folder, UseShellExecute = true });
            FolderNote.Text = "Runtime folder: " + folder;
        }
        catch (System.Exception ex)
        {
            FolderNote.Text = "Could not open the runtime folder: " + ex.Message;
        }
    }

    private async void OnBrowseRuntime(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select VIctory runtime executable",
            Filter = "VIctory runtime (victory*.exe)|victory*.exe|Executables (*.exe)|*.exe",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            await App.RuntimeViewModel.SetRuntimePathAsync(dialog.FileName);
            await App.DashboardViewModel.LoadAsync();
        }
    }
}
