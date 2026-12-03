# Troubleshooting and support

[Back to README](../README.md) · [Getting started](GETTING_STARTED.md) · [Graphics settings](GRAPHICS_SETTINGS.md)

Start by checking the exact launcher revision and runtime build in use. The launcher and runtime are updated separately. Do not delete game files or disable Windows security tools to troubleshoot.

| Symptom | What to check |
|---|---|
| Release download unavailable | A public release must exist. Private drafts are inaccessible to ordinary visitors. Use the official Releases page. |
| Launcher does not open | Verify Windows x64 compatibility, checksum and complete extraction/installation; do not run an EXE from inside a ZIP. Review any Windows security warning instead of bypassing it blindly. |
| Play is disabled | Select an existing game executable in Settings, save, then select the compatible trusted victory.exe in Runtime and refresh. Return to Overview. |
| Runtime not installed / not accepted | Select the actual compatible runtime executable, not the launcher or game EXE. The local runtime check is basic file validation, not a trust or cryptographic check. Verify the release separately. |
| Play does not start | Check Diagnostics for invalid start profile, missing files or runtime launch failure. Close an already running game first. |
| Shader preparation fails | Select the game folder (not the game EXE) and compatible runtime. Check free disk space and runtime output. |
| Slow first start or black screen | Complete shader preparation; runtime shader compilation and cache initialization can take time. If the problem persists, verify runtime version, reported graphics settings and logs. A black screen is not an acceptable permanent result. |
| Textures missing or heavy stutter | Use Auto Recommended, check RAM/VRAM pressure, free disk space and pagefile, test lower resolution with a matching runtime. Report reproducible rendering defects. Do not assume that deleting the shader cache fixes them. |
| Settings appear ignored | Auto Recommended intentionally does not send graphics-page overrides. Choose Custom, save, restart and inspect runtime-reported Applied values. Unsupported controls are disabled. |
| Launcher minimizes on Play | Gaming Mode is enabled by default. Change it in Settings and save if you prefer the window to stay open. |
| High memory or disk pressure | Close unnecessary applications, preserve necessary caches and backups, keep the pagefile system-managed, and check both runtime and launcher storage. Never delete saves or random folders. |
| Wrong or generic taskbar icon | Use the current verified release. Close older running builds, remove only outdated pinned shortcuts and pin the new installed launcher if needed. |
| UI clipped at high DPI | Record Windows display scaling, display resolution, launcher revision and affected page. Resize or temporarily use a scale that fits; report persistent clipping. Do not assume an earlier build's DPI result applies to every version. |
| Update check says unavailable | Updates are manual in the current launcher. Open Releases and verify the download for the new version. |

## Diagnostics and reporting

Open **Diagnostics**. Runtime console filters include Info, Warnings, Errors, Pause and Search. The console retains up to 5,000 recent lines and is not a complete benchmark archive. Use **Export (.txt)** for console output or **Export diagnostics (.zip)** for a support report; **Open export folder** shows the generated file. Recent sessions can also be inspected.

Exports are designed to sanitize diagnostic data, but review the resulting text/ZIP yourself before sharing. Remove private paths, usernames, credentials, IDs and other personal data. Do not upload game files, keys, entire game folders or raw crash dumps to public channels.

A useful report includes:
- Launcher revision (release asset suffix) and runtime release/build.
- Windows version, GPU/VRAM, CPU, RAM, driver and available disk space.
- Graphics profile, resolution, upscaler, and whether frame generation was actually active.
- Reproduction steps, observed behavior and expected behavior.
- Relevant reviewed log excerpt or diagnostic export and optional non-sensitive screenshot.
- Whether the issue also occurs when using the same runtime directly.

Use the [official Discord](https://discord.gg/Yzxr2bhp4z) or the repository's Issues tab if it is enabled. Runtime bugs should be reported to the [runtime project](https://github.com/ImTaneax/VIctory-RTX3050-4gb) with the appropriate evidence.

## Backups and restoring data

The Backups page discovers recognized VIctory save/settings directories under %LOCALAPPDATA%\VIctory\data and the launcher configuration directory. Custom runtime data locations may not be discovered; check the displayed source path. Keep a separate copy of important saves before any update or restore.

Close the game/runtime before creating or restoring a backup. Select the correct source, choose **Create backup**, and use **Verify selected** on the resulting backup. **Restore selected…** asks for confirmation, validates the selected backup, and is designed to keep the previous data beside the target instead of deleting it. Review target and free space before confirming; stop if anything is unexpected. Never use restore to replace the game installation. A local backup is not protection against disk failure; keep an independent copy where feasible.

The launcher data directory is %LOCALAPPDATA%\GyukiLabs\Launcher. Uninstalling the launcher is designed to leave these data intact. Do not delete the whole directory merely to clear logs.
