# Gyuki Labs Launcher

[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/stevenkalkk)

**Research. Develop. Optimize.**

A Windows desktop launcher for managing an existing VIctory runtime, graphics preferences, shader preparation, diagnostics and local backups. Developed independently by Gyuki Labs.

> **Release status: pre-release preparation.** Public downloads will become available when an approved release is published. An internal build is not a public release. The launcher does not include game files, and it does not guarantee a particular frame rate.

**[Launcher downloads / Releases](https://github.com/ImTaneax/gyuki-labs-launcher-public/releases)** · **[VIctory runtime releases](https://github.com/ImTaneax/VIctory-RTX3050-4gb/releases)** · **[Community Discord](https://discord.gg/Yzxr2bhp4z)**

## Download and install

After a public release is available:

1. Open **Releases** above and select the intended version. Under **Assets**, download either the Windows x64 setup EXE (recommended) or the portable Windows x64 ZIP. Do not download the automatically generated Source code ZIP as an installer.
2. Compare the SHA-256 hash of your download with the checksum file for that exact release.
3. Run the verified setup EXE, or extract the entire portable ZIP into a new folder and open `GyukiLabs.Launcher.exe`.
4. Download the compatible VIctory runtime separately from its official repository. Keep its required files together.
5. Start the launcher and follow the setup wizard. Select your own lawfully obtained, compatible game files and select the trusted runtime through **Runtime → Select runtime...**.
6. Begin with **Graphics → Auto Recommended**, then **Save preferences**. Prepare shaders on the **Shaders** page before playing. Open **Overview → Play**.

**Read the [complete setup guide](docs/GETTING_STARTED.md)** for exact steps, checksum verification and the distinction between the launcher, runtime and game executable.

## Guides

| Guide | What it covers |
|---|---|
| [Getting started](docs/GETTING_STARTED.md) | Download, installation, first run, selecting the runtime and game, updating and uninstalling |
| [Graphics and performance](docs/GRAPHICS_SETTINGS.md) | Auto vs Custom, DLSS, frame generation, low-memory systems and verifying applied settings |
| [Troubleshooting and support](docs/TROUBLESHOOTING.md) | Disabled Play button, shaders, black screen, crashes, logs, storage and backups |

## Unsigned installer

The v0.1.0 setup EXE and launcher EXE are **not digitally signed**. Windows SmartScreen may therefore show an "unknown publisher" warning. Before running a download, verify its SHA-256 hash against the checksum file published with the same release (see the [setup guide](docs/GETTING_STARTED.md)). Do not turn off Defender or SmartScreen; if you are unsure about a file, do not run it.

## Requirements and compatibility

- Target: Windows 10/11 x64; Windows 11 is the documented development/test platform. The runtime has additional requirements; consult its own release notes.
- The self-contained win-x64 launcher package does not require a separate .NET SDK or developer tools.
- An independently obtained compatible VIctory runtime and authorized game files are required for gameplay. This launcher does not supply or download the game.
- The reference PC has an RTX 3050 Laptop GPU (4 GB VRAM), Intel Core i5-12450H and 16 GB RAM. This is a tested development configuration, not a recommended minimum or a 30 FPS guarantee.
- Use an SSD with ample free space for the runtime, game, shader cache, pagefile and backups.

## Features and current boundaries

- Hardware detection and first-run configuration; select an existing runtime.
- Graphics preferences with separate saved, requested and runtime-reported states.
- Shader translation, runtime launch and local diagnostic console with search/filter/export.
- Gaming mode, local backups and verified restore flow.
- Manual update workflow: opens the official release page; no automatic download or installation.
- Runtime-dependent graphics options and compatibility remain limited by the selected runtime. Unsupported controls are intentionally disabled.

## Support the project

Support is entirely voluntary. It is not required for access to public projects, releases or community support.

[Buy Me a Coffee — Gyuki Labs](https://buymeacoffee.com/stevenkalkk)

## Development

The launcher is built with C# / WPF on .NET 8. For source builds on Windows with the .NET 8 SDK:

```powershell
dotnet build gyuki-labs-launcher.sln -c Release
dotnet test gyuki-labs-launcher.sln -c Release
```

Source layout: `src/` (Core and WPF application), `tests/`, `installer/`, `scripts/`, `docs/`.

See [architecture](docs/ARCHITECTURE.md), [runtime interface](docs/RUNTIME_INTERFACE.md) and [third-party notices](THIRD_PARTY_NOTICES.md).

## Credits and independence

VIctory is a separate GPL-3.0-or-later project. Credits remain with its original authors and contributors; see the [runtime repository](https://github.com/ImTaneax/VIctory-RTX3050-4gb) and [Third-Party Notices](THIRD_PARTY_NOTICES.md). The Gyuki Labs Launcher itself is released under the [MIT License](LICENSE). The MIT license covers only the launcher; it does not cover the runtime, game files or the third-party components listed in the notices.

Independent project; not affiliated with or endorsed by Rockstar Games, Take-Two Interactive, Microsoft, NVIDIA or AMD. No game files or keys are supplied by this launcher.
