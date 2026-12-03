# Test Results — v0.1.0 Public Preview

Date: 2026-12-03 · Source commit: `3808829` (repository ImTaneax/gyuki-labs-launcher-public) · Windows 11 Home x64
(build 26300), RTX 3050 Laptop 4 GB, i5-12450H, 16 GB RAM.

## Executed for this release

| Test | Command / method | Result |
|---|---|---|
| Automated tests | `dotnet test gyuki-labs-launcher.sln -c Release` | **129/129 passed**, 0 failed, 0 skipped |
| Portable build | `dotnet publish src/GyukiLabs.Launcher -c Release -r win-x64 --self-contained true` | OK, 470 files, ZIP 70.4 MB |
| Installer build | Inno Setup 6, `installer/GyukiLabs.Launcher.iss`, `/DRev=3808829` | OK, setup EXE 51.3 MB |
| Checksums | SHA-256 of both files → `SHA256SUMS-3808829.txt` | written; verify again after upload |
| Silent install | `setup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` (per user) | exit code 0; file version 0.1.0.0; LICENSE installed |
| First start after install | start installed EXE | window "Gyuki Labs Launcher" open after 6 s, 187 MB working set |
| Repository links in build | text search in installed DLLs | only `ImTaneax/gyuki-labs-launcher-public` and the runtime repo |
| Package contents | ZIP listing | launcher, .NET runtime, LICENSE, THIRD_PARTY_NOTICES, debug symbols (.pdb); no logs, configs, game or runtime files |

## UI scaling (100 / 125 / 150 %)

- 100 %: normal use on the reference PC, all pages.
- 125 % and 150 %: checked on 2026-12-03 for the same UI code (dark title bar build) by sizing the window to the
  logical space Windows gives at those scales (≈1536×830 and ≈1280×690). Setup wizard and Overview: no clipped text,
  buttons fully visible; at 150 % the sidebar scrolls to reach Settings/About. The Windows scale setting itself was
  not switched, so crispness of text/icons at real 125/150 % was not checked.
- Earlier full DPI run (52 captures at real 125/150 %) exists for an older revision only.

## Not tested for this release

- Launching the game through the launcher with the public runtime release (runtime/game not part of this test).
- Windows 10, other GPUs.
- Upgrade over an older launcher version other than the previous private build.
- Code signing: the files are **not signed**.
