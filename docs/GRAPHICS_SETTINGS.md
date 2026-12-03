# Graphics settings and performance

[Back to README](../README.md) · [Getting started](GETTING_STARTED.md) · [Troubleshooting](TROUBLESHOOTING.md)

The launcher is a configuration and launch interface, not a new renderer. Actual performance and supported options depend on the selected runtime, scene, hardware and cache state. Settings are applied on the next launch, not live.

## Start with Auto Recommended

In **Graphics**, choose **Auto Recommended** and **Save preferences**. This mode does not send the Graphics page's overrides. It uses the runtime's own defaults or a valid trusted victory-launch.env file beside victory.exe, if present. The requested summary explains this. A profile file is optional, not part of the launcher installation requirement.

The other profile labels (Low-End, Performance, Balanced, Quality and Custom) currently allow the saved graphics choices to be sent. Do not assume that choosing a label alone automatically creates a complete optimized preset. Select each intended option explicitly.

## Supported settings

| Control | Meaning |
|---|---|
| Output resolution | Requests 1280 × 720, 1600 × 900, 1920 × 1080 or 2560 × 1440 |
| Upscaler | Native (FidelityFX/render scale), DLSS DLAA, Quality, Balanced, Performance or Ultra Performance |
| Render scale | 50%, 67%, 75% or 100% in the UI; the chosen DLSS mode controls internal scale when DLSS is active |
| Frame Generation | Off, AMD FSR 3 or DLSS Frame Generation |
| Graphics quality, Window mode, VSync | Not supported by the current runtime mapping; disabled, not applied |
| Ray tracing | Shown as off in this runtime-oriented UI; not a selectable verified launcher control |

DLSS upscaling and DLSS Frame Generation are different. The current launcher labels DLSS Frame Generation for RTX 40 and newer; an RTX 3050 supports DLSS upscaling, not official DLSS Frame Generation. AMD FSR 3 frame generation needs the matching FidelityFX DLLs and runtime support. The current mapper requests 2x for FSR 3 and DLSS FG. Do not assume it works on every runtime or GPU; check the runtime log.

Native uses the title/FidelityFX upscaling path; it does not necessarily mean full-resolution rendering. Unsupported options are not evidence of applied settings.

## Conservative test starting points

These are suggestions for experimenting, not certified presets or promised FPS. Start with Auto Recommended first and change one variable at a time.

| Hardware / goal | Suggested Custom starting choices |
|---|---|
| RTX 3050 Laptop, 4 GB VRAM, 16 GB RAM | 1280 × 720, DLSS Performance, Frame Generation Off |
| RTX with more VRAM, comparison baseline | 1920 × 1080, DLSS Balanced, Frame Generation Off |
| Non-DLSS GPU | Use only a compatible runtime; try Native, lower output resolution and 50% render scale if supported. Compatibility is not established by this guide. |

The 720p / DLSS Performance request was observed in runtime output in an earlier launcher test. This does not establish a performance result for a clean install or a later release. The development hardware remains limited; stable 30 FPS in open-world gameplay has not been demonstrated by the available release evidence.

For low-memory machines: use an SSD, keep Windows' pagefile system-managed with enough free disk space, close competing programs and keep working shader caches. Avoid indiscriminately removing caches or reducing the pagefile. Gaming Mode can reduce launcher overhead but is not a guarantee of higher game FPS.

## Verify the actual settings

1. Select Custom (or another non-Auto profile), set the desired options and choose **Save preferences**.
2. Review **Saved, requested and applied**. Requested describes the values to be sent; it is not confirmation from the renderer.
3. Start the runtime through **Overview → Play**.
4. Review its output using **Diagnostics**. Verify the reported display mode, upscaling and frame-generation state. If a value is not reported, treat it as unverified, not applied.
5. Restart the runtime before comparing changed graphics settings.

For performance comparisons, use the same runtime revision, resolution, upscaling mode, game scene/route, cache and background workload. Disable frame generation and distinguish rendered FPS from displayed/generated FPS. A short peak or median does not prove sustained performance.

## Advanced start profiles (optional)

A trusted victory-launch.env beside the selected runtime executable can supply runtime-specific settings. Its syntax is plain VICTORY_NAME=value lines, with blank lines and # comments allowed. It is not a PowerShell script. Auto uses the profile without graphics-page overrides; non-Auto graphics choices override matching keys. The launcher adds its own window-title setting. An invalid profile blocks Play and is reported in Diagnostics.

Use only a profile provided for the exact trusted runtime/build and reviewed for local paths and settings. Do not copy another machine's profile blindly, import unknown variables, or share profiles containing personal paths or secrets. Without a profile, the launcher relies on the selected runtime's own defaults. The tested developer profile is not assumed to be available on a clean user installation.
