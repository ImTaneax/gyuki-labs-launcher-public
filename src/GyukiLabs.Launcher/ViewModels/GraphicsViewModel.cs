using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GyukiLabs.Launcher.Core.Configuration;
using GyukiLabs.Launcher.Core.Logging;
using GyukiLabs.Launcher.Core.Runtime;

namespace GyukiLabs.Launcher;

public sealed partial class GraphicsViewModel : ObservableObject
{
    private readonly IRuntimeAdapter _runtimeAdapter;
    private readonly IConfigurationStore _configurationStore;
    private readonly ILogService _logService;

    [ObservableProperty] private string _optimizationProfileId = "auto";
    [ObservableProperty] private string _outputResolution = "1920x1080";
    [ObservableProperty] private string _upscaler = "Native";
    [ObservableProperty] private string _quality = "Medium";
    [ObservableProperty] private string _frameGeneration = "Off";
    [ObservableProperty] private string _requestedSummary = string.Empty;
    [ObservableProperty] private string _appliedSummary = RuntimeAppliedSettings.Current.Summary();

    public string Scale
    {
        get => _scale;
        set
        {
            _scale = value;
            OnPropertyChanged();
            // Validate on change if possible
        }
    }
    private string _scale = "67%";

    [ObservableProperty] private string _windowMode = "Borderless";
    [ObservableProperty] private bool _vsync;
    [ObservableProperty] private bool _advanced;
    [ObservableProperty] private bool _basicSelected = true;
    [ObservableProperty] private bool _advancedSelected;

    public ObservableCollection<string> AvailableUpscalers { get; } = new()
    {
        "Native",
        "DLSS Balanced",
        "DLSS Performance",
        "DLSS Quality",
        "DLSS DLAA",
        "DLSS Ultra Performance"
    };

    // What the drop-downs show (Label) and what is stored (Value): the pages bind
    // ItemsSource to these, SelectedValuePath="Value", SelectedValue to the property.
    public static IReadOnlyList<Option> ProfileOptions { get; } = new Option[]
    {
        new("auto", "Auto Recommended"), new("low-end", "Low-End"), new("performance", "Performance"),
        new("balanced", "Balanced"), new("quality", "Quality"), new("custom", "Custom"),
    };

    public static IReadOnlyList<Option> ResolutionOptions { get; } = new Option[]
    {
        new("1280x720", "1280 × 720"), new("1600x900", "1600 × 900"), new("1920x1080", "1920 × 1080"), new("2560x1440", "2560 × 1440"),
    };

    // The runtime's DLSS modes (streamline.rs: dlaa, quality, balanced, performance, ultraperformance); "Native" is the
    // title's own FidelityFX upscaling at the render scale below.
    public static IReadOnlyList<Option> UpscalerOptions { get; } = new Option[]
    {
        new("Native", "Native (FidelityFX, render scale)"), new("DLSS DLAA", "DLSS DLAA"), new("DLSS Quality", "DLSS Quality"),
        new("DLSS Balanced", "DLSS Balanced"), new("DLSS Performance", "DLSS Performance"), new("DLSS Ultra Performance", "DLSS Ultra Performance"),
    };

    public static IReadOnlyList<Option> FrameGenerationOptions { get; } = new Option[]
    {
        new("Off", "Off"), new("FSR3", "AMD FSR 3 (needs FidelityFX DLLs)"), new("DLSS", "DLSS Frame Generation (RTX 40 and newer)"),
    };

    public static IReadOnlyList<Option> QualityOptions { get; } = new Option[] { new("Low", "Low"), new("Medium", "Medium"), new("High", "High") };

    public static IReadOnlyList<Option> ScaleOptions { get; } = new Option[] { new("50%", "50%"), new("67%", "67%"), new("75%", "75%"), new("100%", "100%") };

    public static IReadOnlyList<Option> WindowModeOptions { get; } = new Option[] { new("Windowed", "Windowed"), new("Borderless", "Borderless"), new("Fullscreen", "Fullscreen") };

    [ObservableProperty] private string _statusMessage = "Not saved yet in this session.";

    /// <summary>Unsupported by the runtime (no switch in its source): shown, saved, never sent.</summary>
    public const string UnsupportedNote = "Not supported by the VIctory runtime (no setting for it); saved only, not applied.";

    /// <summary>A stored value as one of the options' values: an earlier build stored labels ("Auto Recommended").</summary>
    public static string Normalize(IReadOnlyList<Option> options, string? stored, string fallback)
    {
        if (string.IsNullOrWhiteSpace(stored)) return fallback;
        var match = options.FirstOrDefault(o => string.Equals(o.Value, stored, StringComparison.OrdinalIgnoreCase)
            || string.Equals(o.Label, stored, StringComparison.OrdinalIgnoreCase)
            || string.Equals(o.Label.Replace(" × ", "x"), stored, StringComparison.OrdinalIgnoreCase));
        return match?.Value ?? fallback;
    }

    public GraphicsViewModel(IRuntimeAdapter runtimeAdapter, IConfigurationStore configurationStore, ILogService logService)
    {
        _runtimeAdapter = runtimeAdapter;
        _configurationStore = configurationStore;
        _logService = logService;
        ApplyCommand = new RelayCommand(async () => await ApplyAsync());
        BasicCommand = new RelayCommand(() => SetBasic());
        AdvancedCommand = new RelayCommand(() => SetAdvanced());

        // What the runtime reported after the last start (its own output lines).
        RuntimeAppliedSettings.Current.Changed += (_, _) =>
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => AppliedSummary = RuntimeAppliedSettings.Current.Summary());
        PropertyChanged += (_, e) => { if (e.PropertyName is not (nameof(RequestedSummary) or nameof(AppliedSummary) or nameof(StatusMessage))) UpdateRequested(); };

        // Initialize from saved configuration if available
        _ = LoadSavedConfigurationAsync();
    }

    public ICommand ApplyCommand { get; }

    public ICommand BasicCommand { get; }

    public ICommand AdvancedCommand { get; }

    private async Task LoadSavedConfigurationAsync()
    {
        try
        {
            var config = await _configurationStore.LoadAsync();
            if (config is not null)
            {
                OptimizationProfileId = Normalize(ProfileOptions, config.OptimizationProfileId, "auto");
                OutputResolution = Normalize(ResolutionOptions, config.OutputResolution, "1920x1080");
                Upscaler = Normalize(UpscalerOptions, config.Upscaler, "Native");
                Quality = Normalize(QualityOptions, config.Quality, "Medium");
                Scale = Normalize(ScaleOptions, config.RenderScale.HasValue ? PercentageFromFraction(config.RenderScale.Value) : null, "67%");
                WindowMode = Normalize(WindowModeOptions, config.WindowMode, "Borderless");
                Vsync = config.VSync;
                FrameGeneration = Normalize(FrameGenerationOptions, config.FrameGeneration, "Off");
                // Log what was loaded
                _ = _logService.WriteAsync(new LogEntry
                {
                    Level = "Info",
                    Source = "GraphicsViewModel",
                    Message = $"Loaded saved configuration: Scale={Scale}, Resolution={OutputResolution}, Upscaler={Upscaler}"
                });
            }
            else
            {
                // Log that no config exists yet
                _ = _logService.WriteAsync(new LogEntry
                {
                    Level = "Info",
                    Source = "GraphicsViewModel",
                    Message = "No saved configuration found - using defaults"
                });
            }
        }
        catch (Exception ex)
        {
            // Log the error but use defaults
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Error",
                Source = "GraphicsViewModel",
                Message = $"Failed to load saved configuration: {ex.Message}"
            });
        }
    }

    public static string PercentageFromFraction(double fraction)
    {
        // Convert 0.0-1.0 fraction to percentage string "0-100%"
        // Culture-invariant: use invariant culture formatting
        int percent = (int)Math.Round(fraction * 100.0);
        return percent.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%";
    }

    public static double FractionFromPercentage(string percentage)
    {
        // Parse percentage string "0-100%" to 0.0-1.0 fraction, culture-independent
        if (double.TryParse(percentage.Replace("%", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value))
        {
            return value / 100.0;
        }
        return 0.67; // default
    }

    // The tabs bind IsChecked two-way, so a click, the keyboard and UI Automation all switch the same way.
    partial void OnBasicSelectedChanged(bool value) { if (value) SetBasic(); }

    partial void OnAdvancedSelectedChanged(bool value) { if (value) SetAdvanced(); }

    private void SetBasic()
    {
        Advanced = false;
        BasicSelected = true;
        AdvancedSelected = false;
    }

    private void SetAdvanced()
    {
        Advanced = true;
        BasicSelected = false;
        AdvancedSelected = true;
    }

    public async Task ApplyAsync()
    {
        // Validate configuration values
        if (!ValidateConfiguration())
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Warning",
                Source = "GraphicsViewModel",
                Message = "Invalid configuration values detected."
            });
            return;
        }

        try
        {
            await _configurationStore.UpdateAsync(configuration =>
            {
                configuration.OptimizationProfileId = OptimizationProfileId;
                configuration.OutputResolution = OutputResolution;
                configuration.Upscaler = Upscaler;
                configuration.Quality = Quality;
                configuration.RenderScale = FractionFromPercentage(Scale);
                configuration.WindowMode = WindowMode;
                configuration.VSync = Vsync;
                configuration.FrameGeneration = FrameGeneration;
            });
            StatusMessage = $"Saved at {DateTime.Now:HH:mm:ss}. Takes effect at the next Play (the runtime reads its settings when it starts).";
            UpdateRequested();
            _ = _logService.WriteAsync(new LogEntry { Level = "Info", Source = "GraphicsViewModel", Message = "Graphics preferences saved. " + RequestedSummary });
        }
        catch (Exception ex)
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Error",
                Source = "GraphicsViewModel",
                Message = $"Failed to apply configuration: {ex.Message}"
            });
        }
    }

    /// <summary>What the next Play will ask the runtime for, from the page's current choices.</summary>
    private void UpdateRequested()
    {
        var config = new LauncherConfiguration
        {
            OptimizationProfileId = OptimizationProfileId, OutputResolution = OutputResolution, Upscaler = Upscaler,
            RenderScale = FractionFromPercentage(Scale), FrameGeneration = FrameGeneration,
        };
        var overrides = RuntimeLaunchEnvironment.GraphicsOverrides(config);
        RequestedSummary = overrides.Count == 0
            ? "Requested at next Play: nothing from this page (\"Auto Recommended\": the runtime's tested defaults, or the start profile next to victory.exe). Choose another profile to send these choices."
            : "Requested at next Play: " + string.Join(", ", overrides.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value}"))
              + (Upscaler.StartsWith("DLSS", StringComparison.OrdinalIgnoreCase) ? " (render scale is set by the DLSS mode)." : ".");
    }

    private bool ValidateConfiguration()
    {
        // Validate resolution format (WIDTHxHEIGHT)
        if (!Regex.IsMatch(OutputResolution, @"^\d+x\d+$"))
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Warning",
                Source = "GraphicsViewModel",
                Message = $"Invalid resolution format: {OutputResolution}. Expected WIDTHxHEIGHT."
            });
            return false;
        }

        // Validate scale percentage (10-200%)
        if (!int.TryParse(Scale.Replace("%", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out int scaleValue) || scaleValue < 10 || scaleValue > 200)
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Warning",
                Source = "GraphicsViewModel",
                Message = $"Invalid scale value: {Scale}. Expected 10-200%."
            });
            return false;
        }

        // Validate upscaler is not empty
        if (string.IsNullOrWhiteSpace(Upscaler))
        {
            _ = _logService.WriteAsync(new LogEntry
            {
                Level = "Warning",
                Source = "GraphicsViewModel",
                Message = "Upscaler setting is empty."
            });
            return false;
        }

        return true;
    }
}
/// <summary>A drop-down entry: the stored value and the text shown.</summary>
public sealed record Option(string Value, string Label)
{
    /// <summary>The label: what screen readers (UI Automation item names) and any plain text display show.</summary>
    public override string ToString() => Label;
}

