using System.Windows.Controls;

namespace GyukiLabs.Launcher.Views;

public partial class UpdatesView : UserControl
{
    public UpdatesView()
    {
        InitializeComponent();
        _ = App.UpdatesViewModel.LoadAsync();
    }
}
