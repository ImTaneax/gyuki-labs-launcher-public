using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace GyukiLabs.Launcher.Views;

public partial class FirstRunView : UserControl
{
    public FirstRunView()
    {
        InitializeComponent();
        _ = App.FirstRunViewModel.LoadAsync();
        App.FirstRunViewModel.PropertyChanged += OnStep;
        Unloaded += (_, _) => App.FirstRunViewModel.PropertyChanged -= OnStep;
        Loaded += (_, _) => ShowProgress();
    }

    private void OnStep(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FirstRunViewModel.StepNumber)) ShowProgress();
    }

    private void ShowProgress()
    {
        var n = App.FirstRunViewModel.StepNumber;
        var on = (Brush)FindResource("B.Red");
        var off = (Brush)FindResource("B.Line");
        P2.Background = n >= 2 ? on : off;
        P3.Background = n >= 3 ? on : off;
        P4.Background = n >= 4 ? on : off;
        P5.Background = n >= 5 ? on : off;
    }

    private void OnBrowseFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select the game folder" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) App.FirstRunViewModel.GameFolderPath = dialog.FolderName;
    }

    private void OnBrowseExe(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Select the game executable", Filter = "Programs (*.exe)|*.exe" };
        if (System.IO.Directory.Exists(App.FirstRunViewModel.GameFolderPath)) dialog.InitialDirectory = App.FirstRunViewModel.GameFolderPath;
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) App.FirstRunViewModel.GameExecutablePath = dialog.FileName;
    }
}
