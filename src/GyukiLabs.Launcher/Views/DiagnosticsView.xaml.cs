using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class DiagnosticsView : UserControl
{
    public DiagnosticsView()
    {
        InitializeComponent();
        _ = App.DiagnosticsViewModel.LoadAsync();
        // The console reads the runtime's output only while this page is shown.
        Loaded += (_, _) => App.RuntimeConsoleViewModel.Attach();
        Unloaded += (_, _) => App.RuntimeConsoleViewModel.Detach();
    }
}
