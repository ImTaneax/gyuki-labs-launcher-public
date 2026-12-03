using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GyukiLabs.Launcher;

public sealed partial class ProjectsViewModel : ObservableObject
{
    public ObservableCollection<ProjectInfo> Projects { get; } = new();

    public ProjectsViewModel()
    {
        Projects.Add(new ProjectInfo("VIctory", "Experimental PC Runtime", "Performance & compatibility research"));
        OpenCommand = new RelayCommand(Open);
    }

    public ICommand OpenCommand { get; }

    private void Open()
    {
        // TODO: Navigation zu bestehendem Projekt/Runtime (Phase 4 MVP).
    }
}

public sealed record ProjectInfo(string Name, string Subtitle, string Description);
