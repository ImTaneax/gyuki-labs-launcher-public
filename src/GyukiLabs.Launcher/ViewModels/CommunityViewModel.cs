using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GyukiLabs.Launcher;

public sealed partial class CommunityViewModel : ObservableObject
{
    public const string DiscordUrl = "https://discord.gg/Yzxr2bhp4z";
    public const string RuntimeRepositoryUrl = "https://github.com/ImTaneax/VIctory-RTX3050-4gb";

    public ObservableCollection<CommunityLink> Links { get; } = new();

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public CommunityViewModel()
    {
        // Public places only: the launcher repository is private during development (its links would
        // show a 404 to everyone else), and docs/TROUBLESHOOTING.md does not exist.
        Links.Add(new CommunityLink("Discord", "Community, help and test reports", DiscordUrl));
        Links.Add(new CommunityLink("VIctory runtime", "The runtime project: releases, known issues and measurements", RuntimeRepositoryUrl));
        OpenLinkCommand = new RelayCommand<CommunityLink>(OpenLink);
    }

    public IRelayCommand<CommunityLink> OpenLinkCommand { get; }

    private void OpenLink(CommunityLink? link)
    {
        if (link is null || string.IsNullOrWhiteSpace(link.Url))
        {
            StatusMessage = "No link available.";
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = link.Url,
                UseShellExecute = true,
            });
            StatusMessage = "Opened " + link.Title + ".";
        }
        catch (Exception ex)
        {
            StatusMessage = "Failed to open " + link.Title + ": " + ex.Message;
        }
    }
}

public sealed record CommunityLink(string Title, string Description, string Url);
