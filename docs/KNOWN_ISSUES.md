# Gyuki Labs Launcher — Known Issues (v0.1.0 Public Preview)

Last updated: 2026-12-03

1. **Not digitally signed.** Setup and launcher EXE carry no publisher signature; Windows SmartScreen may warn.
   Verify the SHA-256 checksum from the same release before running.
2. **No automatic updates.** The Updates page links to the official releases page; updates are manual.
3. **Graphics settings depend on the runtime.** The launcher shows which preferences were saved, requested and
   applied; a setting the installed runtime does not support is shown as unverified rather than assumed.
4. **Some in-game controls are unavailable.** Controls whose runtime capability cannot be confirmed are disabled
   with a status message.
5. **Performance depends on runtime, game and hardware.** The launcher does not guarantee a frame rate.
6. **Twitter/X link not included** until an official brand account is confirmed.
7. **Tested on one reference PC** (Windows 11, RTX 3050 Laptop 4 GB, i5-12450H, 16 GB RAM). Other hardware and
   Windows 10 are untested.
