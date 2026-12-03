using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GyukiLabs.Launcher;

/// <summary>
/// Controls ViewModel - Input handling for game launcher.
/// F4 is strictly excluded - no mod menu, cheats, or trainers.
/// F3/F8/F9/F11 are disabled until actual runtime integration exists.
/// </summary>
public sealed partial class ControlsViewModel : ObservableObject
{
    // F3 - FPS Counter: Disabled until runtime integration.
    // TODO: Enable when runtime supports FPS counter overlay display.
    private bool _fpsCounterEnabled = false;
    public bool FpsCounterEnabled
    {
        get => _fpsCounterEnabled;
        set
        {
            _fpsCounterEnabled = value;
            OnPropertyChanged();
            // F3 functionality disabled until runtime integration.
        }
    }

    // F8 - Settings Menu: Disabled until runtime integration.
    // TODO: Enable when runtime supports opening in-game settings menu.
    private bool _f8SettingsEnabled = false;
    public bool F8SettingsEnabled
    {
        get => _f8SettingsEnabled;
        set
        {
            _f8SettingsEnabled = value;
            OnPropertyChanged();
            // F8 functionality disabled until runtime integration.
        }
    }

    // F9 - Mouse Lock: Disabled until runtime integration.
    // TODO: Enable when runtime supports locking/unlocking mouse input.
    private bool _f9MouseLockEnabled = false;
    public bool F9MouseLockEnabled
    {
        get => _f9MouseLockEnabled;
        set
        {
            _f9MouseLockEnabled = value;
            OnPropertyChanged();
            // F9 functionality disabled until runtime integration.
        }
    }

    // F11 - Fullscreen: Disabled until runtime integration.
    // TODO: Enable when runtime supports toggling fullscreen mode.
    private bool _f11FullscreenEnabled = false;
    public bool F11FullscreenEnabled
    {
        get => _f11FullscreenEnabled;
        set
        {
            _f11FullscreenEnabled = value;
            OnPropertyChanged();
            // F11 functionality disabled until runtime integration.
        }
    }

    // F4 is strictly excluded - no mod menu, cheats, or trainers.

    // Overlay Enable/Disable: Optional performance overlay (supported).
    private bool _overlayEnabled = false;
    public bool OverlayEnabled
    {
        get => _overlayEnabled;
        set
        {
            _overlayEnabled = value;
            OnPropertyChanged();
        }
    }

    // Commands - F3/F8/F9/F11 commands are created but intentionally
    // do not perform actions until runtime integration exists.
    // F4 commands are not created.

    public ICommand ToggleFpsCommand { get; }

    public ICommand ToggleF8Command { get; }

    public ICommand ToggleF9Command { get; }

    public ICommand ToggleF11Command { get; }

    public ICommand ToggleOverlayCommand { get; }

    public ControlsViewModel()
    {
        // Commands created but intentionally no-ops until runtime integration.
        // F4 remains excluded per policy.
        ToggleFpsCommand = new RelayCommand(() =>
        {
            // F3: FPS Counter toggling disabled until runtime integration.
            // Current behavior: property changes but has no effect.
            FpsCounterEnabled = !FpsCounterEnabled;
        });

        ToggleF8Command = new RelayCommand(() =>
        {
            // F8: Settings Menu toggling disabled until runtime integration.
            // Current behavior: property changes but has no effect.
            F8SettingsEnabled = !F8SettingsEnabled;
        });

        ToggleF9Command = new RelayCommand(() =>
        {
            // F9: Mouse Lock toggling disabled until runtime integration.
            // Current behavior: property changes but has no effect.
            F9MouseLockEnabled = !F9MouseLockEnabled;
        });

        ToggleF11Command = new RelayCommand(() =>
        {
            // F11: Fullscreen toggling disabled until runtime integration.
            // Current behavior: property changes but has no effect.
            F11FullscreenEnabled = !F11FullscreenEnabled;
        });

        ToggleOverlayCommand = new RelayCommand(() => OverlayEnabled = !OverlayEnabled);
    }
}