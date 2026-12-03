# Gyuki Labs Launcher — Test Results

Status: **Active (evidence-based)**  
Last updated: 2026-12-03 (commit `b1fb8fe`)

## Latest verified runs

| Date | Command / Check | Result |
|---|---|---|
| 2026-12-03 | `dotnet build gyuki-labs-launcher.sln -c RELEASE` (b1fb8fe) | **PASS** — 0 errors, 0 warnings |
| 2026-12-03 | `dotnet test tests/GyukiLabs.Launcher.Tests/GyukiLabs.Launcher.Tests.csproj -c RELEASE` (b1fb8fe) | **PASS** — 95/95 passed |

## New regression coverage (this session)

- `Win32GameProcessManager.StartAsync`: startinfo builder exception clears reserved start and does not block subsequent start.
- Stderr WARN classified as Warning (not Error); ERROR/FATAL remain Error; unknown stderr defaults to Info.
- Default process startinfo sets explicit WorkingDirectory to runtime exe directory when not provided.
- Runtime output severity classifier tests.

## Previously verified (7a06242)

- Installer silent install/launch/uninstall smoke: PASS.
- Screenshots captured 1366x820/1024x700/1920x1080: PASS (capture).
- Draft release artifacts uploaded: https://github.com/ImTaneax/gyuki-labs-launcher-public/releases/tag/untagged-fc92741cf8d37d5a8c44

## Blocked / not yet verified

- **Phase 0 unmodified 7a06242 live A/B baseline**: BLOCKED (no authorized VIctory runtime/save; C: ~10.6GB free; coordination constraints).
- **LIVE_TESTED with authorized VIctory runtime**: BLOCKED.
- **Visual parity sign-off against HTML reference**: NOT DONE.
- **Formal perf/security/clean-clone gates**: NOT DONE.
- **Twitter/X confirmed URL**: BLOCKED (owner confirmation required).

## b630ad7 (2026-12-03) - UI fidelity follow-up

- `dotnet test -c Release`: 95/95 PASS.
- `scripts/check-interactions.ps1` (UI Automation, isolated data root): 19/19 PASS - all 12 nav pages open, drop-downs
  show labels (screen-reader names were the record text before b630ad7), selection applies, Basic/Advanced tabs
  switch via UI Automation (did not before b630ad7), Save writes `OutputResolution=2560x1440`, value survives restart.
- Screenshots 1366x820 / 1024x700 / 1920x1080, all 12 pages + start: captured and reviewed against
  `docs/design-references/gyuki-launcher-preview.html`. Fixed: brand tagline and version clipped at 1024x700 (sidebar now
  follows the reference's 900 px breakpoint, 230 px at every supported size); 1920x1080 capture cut off (script placed the
  window at y=40).
- DPI 125 % / 150 %: verified, see "DPI check b630ad7" below.
- Installer `GyukiLabs.Launcher-setup-win-x64-b630ad7.exe` (sha256 fbc72fdd...cb8d): silent per-user install to a temp
  folder (470 files), app window opens with test data, silent uninstall removes the exe: PASS.
- Portable `GyukiLabs.Launcher-portable-win-x64-b630ad7.zip` (sha256 64b262f6...d3a7): extracted, window opens: PASS.
- Resource measurement: see `docs/PERFORMANCE.md` (b630ad7).

### DPI check b630ad7 (2026-12-03, owner approved the display-scale change)
- Windows display scale set via the logical-DPI override, launcher captured, scale restored to 100 % (monitor 96 DPI, verified).
- 125 % (window DPI 120): 1366x820 and 1024x700, 12 pages + start each (26 images). 150 % (window DPI 144): 1024x700 and
  1280x720 (the largest that fits a 1920x1080 panel at 150 %), 26 images. All crisp and scaled, nothing clipped or overlapping.
- Note: in a round that follows another, the sidebar's nav list keeps its scroll offset (the "WORKSPACE" label can be scrolled
  out of view at 1280x720 / 150 %). Not a layout error; visible only in short windows.
## Phase 0b: fixed launcher vs direct start (2026-12-03 05:00–05:10)
Same runtime, game and seed save, same walk (40 × W 10 s / A 1.5 s), title sampled every second, the first 6 walk samples skipped.

| Start | Samples | Median frame time | fps | Draws | µs per draw | Picture |
|---|---|---|---|---|---|---|
| direct (start-fg2.ps1) | 34 | 102.1 ms | 9.8 | 5056 | 20.2 | normal |
| launcher 7a06242 (before the fix) | – | 312.7 ms | 3.2 | 4104 | 73.3 | almost black |
| launcher HEAD + start profile `victory-launch.env`, profile "auto" | 34 | 110.4 ms | 9.1 | 6378 | 17.3 | normal (night scene) |

The fixed launcher is on par with the direct start: per draw it is no slower (17.3 vs 20.2 µs); the higher frame time comes from more draws on screen along the walk. Free space on C stayed level (7.62 GB), so the warm cache was used. The saves were restored from the backup afterwards. The script's exit code 1 is robocopy's code for "files copied", not a failure.

## Graphics settings reach the runtime (2026-12-03 05:52–05:56)
Launcher HEAD with the start profile, isolated `GYUKI_LAUNCHER_TEST_ROOT`, profile `custom`, Resolution 1280x720, Upscaler "DLSS Performance". The start profile itself says 1920x1080 and DLSS balanced, so any change must come from the Graphics page.

| Setting | Start profile | Graphics page | Runtime log |
|---|---|---|---|
| Resolution | 1920x1080 | 1280x720 | `display mode reported to the title width=1280 height=720` |
| DLSS mode | balanced | Performance | `upscaling DLSS on, frame generation off, scene at the performance scale (0.5)` |

Launcher log: "Launching with start profile …victory-launch.env; 77 settings passed", including `VICTORY_DISPLAY_MODE` and `VICTORY_DLSS_MODE`. The game reached the world after 81 s (1907 draws); the saves were restored from the backup afterwards; C: 7.46 GB free.
Quality, window mode and VSync have no runtime switch and are only saved (see the mapping in RuntimeLaunchEnvironment).
