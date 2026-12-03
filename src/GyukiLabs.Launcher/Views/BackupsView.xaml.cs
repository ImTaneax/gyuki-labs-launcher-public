using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class BackupsView : UserControl
{
    public BackupsView()
    {
        InitializeComponent();
        // The sources and backups are listed when the page opens, not only on Refresh.
        Loaded += async (_, _) =>
        {
            if (DataContext is BackupsViewModel vm) await vm.RefreshAsync();
        };
    }
}
