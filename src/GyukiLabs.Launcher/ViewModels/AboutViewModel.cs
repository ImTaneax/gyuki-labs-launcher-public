using System;
using System.Diagnostics;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GyukiLabs.Launcher;

public sealed partial class AboutViewModel : ObservableObject
{
    public const string RepositoryUrl = "https://github.com/ImTaneax/gyuki-labs-launcher-public";

    public string Version { get; set; } = "0.1.0";

    public string Channel { get; set; } = "Experimental";

    public string Tagline { get; set; } = "Research. Develop. Optimize.";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public AboutViewModel()
    {
        OpenRepositoryCommand = new RelayCommand(OpenRepository);
    }

    public ICommand OpenRepositoryCommand { get; }

    private void OpenRepository()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = RepositoryUrl,
                UseShellExecute = true,
            });
            StatusMessage = "Opened repository in browser.";
        }
        catch (Exception ex)
        {
            StatusMessage = "Failed to open repository: " + ex.Message;
        }
    }
}
