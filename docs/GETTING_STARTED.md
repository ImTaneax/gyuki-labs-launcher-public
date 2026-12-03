# Getting started with Gyuki Labs Launcher

[Back to README](../README.md) · [Graphics guide](GRAPHICS_SETTINGS.md) · [Troubleshooting](TROUBLESHOOTING.md)

This guide describes the Windows x64 launcher workflow. Public release availability is controlled by the published release page; private drafts cannot be downloaded by ordinary visitors. The launcher, runtime and game files are three separate things.

## 1. Download the launcher

Use the [official launcher Releases page](https://github.com/ImTaneax/gyuki-labs-launcher-public/releases) when a public version is available. Read the selected release's notes and compatibility limitations.

| Release asset | Purpose |
|---|---|
| GyukiLabs.Launcher-setup-win-x64-REV.exe | Recommended per-user Windows installer |
| GyukiLabs.Launcher-portable-win-x64-REV.zip | Portable application package; extract all files |
| checksums-REV.txt | SHA-256 hashes for that build |

REV denotes the actual revision shown in the release; it is not a literal part of the filename. The automatically generated Source code archives are for developers, not the ready-to-use launcher.

### Verify downloads

Open PowerShell in your download folder. For example, select the exact downloaded filename with Tab completion:

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\GyukiLabs.Launcher-setup-win-x64-REV.exe'
```

Replace REV with the actual filename suffix. For the portable package, use its actual ZIP filename instead. Compare every character of the returned hash with the corresponding entry in the release checksum file. Stop if it does not match; download again from the official release page.

A matching checksum checks file integrity against the published hash; it is not by itself a publisher signature. Do not disable Defender or SmartScreen to run an untrusted executable. If Windows reports a warning, verify the source, signature status and checksum before deciding whether to proceed.

## 2. Install or extract

**Installer (recommended):** close running launcher/runtime processes first, run the verified setup, choose your installation options and finish. The installer is configured for per-user installation without administrator privileges. It creates a Start menu entry and offers an optional desktop shortcut.

**Portable:** extract the entire ZIP into a fresh user-writable folder on an SSD. Open GyukiLabs.Launcher.exe inside the extracted folder; do not run it directly from the ZIP or move just the EXE away from its companion files. The portable package still stores launcher user data in the normal local application-data directory.

Both are self-contained Windows x64 packages. The .NET SDK, Rust and MSVC build tools are not required merely to run the published launcher.

## 3. Obtain the separate runtime

Use the [official VIctory-RTX3050-4gb Releases page](https://github.com/ImTaneax/VIctory-RTX3050-4gb/releases). Read the chosen runtime's notes and verify its checksum where supplied. Select a compatible published build, not a random renamed executable or a third-party repack.

The runtime has its own hardware and software requirements (Windows x64, AVX2, compatible Direct3D 12 GPU with Shader Model 6.6 and mesh shader support, according to the runtime README). Windows 10 and other GPUs are not independently validated by the launcher release evidence. NVIDIA DLSS and other optional components may have separate runtime-specific prerequisites; follow the runtime's official instructions. The launcher does not install these dependencies for you.

**DLSS on NVIDIA RTX cards:** the runtime release is a single `victory.exe`; DLSS additionally needs NVIDIA's Streamline files. Download the official NVIDIA Streamline SDK release from NVIDIA's GitHub (github.com/NVIDIA-RTX/Streamline, Releases), and copy the contents of its `bind` folder (`sl.interposer.dll`, `sl.*.dll`, `nvngx_dlss*.dll`) either directly next to `victory.exe` or into a folder named `streamline` next to it. The runtime finds files next to itself; the launcher also finds the `streamline` folder and passes it on. Without it the game runs without DLSS (noticeably lower frame rate on low-end cards); the runtime console then shows a DLSS-files hint. AMD FSR 3 frame generation likewise needs AMD's `amd_fidelityfx_*.dll` in a `fidelityfx` folder next to `victory.exe`.

Keep the runtime in its own directory, with any required SDK files and a trusted matching start profile if supplied. Keep it separate from the launcher and game files. A clean runtime folder is preferable to overwriting an unrelated existing fork.

## 4. First-run setup

1. Open Gyuki Labs Launcher. On Welcome, select **Next**.
2. On System Check, review detected processor, graphics and memory. Detection may take a moment.
3. On Game Folder, use **Browse** to select the directory containing your own authorized compatible game files. Select the corresponding game executable using the separate **Browse** control. The executable is optional for finishing setup but necessary for Play. Do not select the runtime EXE here.
4. Continue through the Runtime check and select **Finish** to save. The wizard checks for a runtime; it does not download one.
5. Open **Runtime → Select runtime...** and select the trusted downloaded victory.exe. Check the displayed Location and Status. If necessary use **Refresh**.
6. Go to **Settings** to correct the Game folder or Game executable and select **Save preferences**. Return to **Overview**.
7. Open **Graphics**, choose **Auto Recommended**, and select **Save preferences**. Read the [graphics guide](GRAPHICS_SETTINGS.md) before choosing Custom.
8. Close other resource-heavy programs. Open **Shaders → Prepare shaders**. Wait for successful completion. The launcher currently invokes shader translation for the selected game folder; additional warm/preload behavior belongs to the runtime and is not guaranteed by this action. The first run may still require cache/index creation.
9. Return to **Overview → Play**. Play needs a configured existing game executable and a detected runtime. Do not start a second instance.

The runtime itself is responsible for compatibility with the chosen game files. The launcher does not provide game acquisition, extraction or copy-protection workarounds.

## 5. Settings and saved data

- **Graphics:** saved preferences take effect at the next Play. Read Requested and Applied to distinguish intent from runtime evidence.
- **Settings:** Gaming Mode is enabled by default in the current implementation; it minimizes the launcher and attempts to reduce its footprint and priority during play. Exit the runtime normally and restore the launcher from the taskbar if it remains minimized.
- **Diagnostics:** runtime messages, recent sessions and manual exports.
- **Backups:** see the [backup safety guidance](TROUBLESHOOTING.md#backups-and-restoring-data).

Default launcher user-data root: %LOCALAPPDATA%\GyukiLabs\Launcher. Configuration: config\launcher.json; logs: logs; backups: backups. The default runtime location is runtimes\victory\victory.exe below that root, but selecting a separate existing runtime is supported.

## 6. Updating and uninstalling

The current Updates screen is a manual workflow. **Open releases page** opens GitHub; **Check for updates** does not imply a functioning automatic download service.

Before updating, close the launcher and game, create and verify relevant backups and keep the last known working runtime. Download the new release and verify its exact checksum. For an installed launcher use the verified new installer; for portable, extract into a fresh folder. Recheck runtime selection and settings after updating. Do not overwrite or delete your game or saves. The launcher installer is designed to preserve local user data on uninstall; back up important data first regardless.

Uninstall the installed launcher through Windows Settings → Apps → Installed apps, or its Start menu uninstall entry. For portable, remove only the extracted application folder once it is closed. Do not remove the separate user-data folder unless you intentionally want to lose its settings/logs/backups and have secured anything important.

## 7. Get help

Read [Troubleshooting](TROUBLESHOOTING.md) and use the [official Discord](https://discord.gg/Yzxr2bhp4z). Include the launcher revision, runtime build, hardware, settings, steps to reproduce and a reviewed diagnostic excerpt. Do not upload game files, keys, personal information or unreviewed full logs.
