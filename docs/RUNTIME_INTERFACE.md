# Gyuki Labs Launcher — Runtime Interface (VIctory)

Status: **Verified against current VIctory-RTX3050-4gb source**

## CLI-Signaturen (Quelle: `apps/victory/src/main.rs` des aktuellen VIctory-Forks)

| Befehl | Bedeutung | Argumente |
|---|---|---|
| `victory run <exe>` | Binds + (mit `--execute`) startet den Titel | `--execute`, `--console <series-x\|series-s>`, `--unimplemented <trap\|zero>`, `--strict`, `-- <title args>` |
| `victory shaders <paths...>` | Übersetzt Shader nach Cache | `--jobs <n>` |
| `victory warm <paths...> [--jobs] [--limit] [--again] [--used]` | Warm-up Shader-Cache | `--jobs`, `--limit`, `--again`, `--used`, `-- <these>` |
| `victory preload <paths...> [--jobs] [--used] [--all]` | Preload (shaders + warm) | `--jobs`, `--used`, `--all` |
| `victory config` | Zeigt aufgelöste Konfiguration | – |

## Launch-Konvention (Launcher → Runtime)

```text
victory.exe run --execute --console <console> "<gameExe>"
```

Optionale `VICTORY_*`-Umgebungsvariablen (Launcher kann setzen; Werte vor Runtime-Start):

- `VICTORY_GAME_DIR`, `VICTORY_CACHE_DIR`, `VICTORY_DATA_DIR`, `VICTORY_CONFIG`, `VICTORY_TEST_TITLES`
- `VICTORY_DEFAULTS` (`0` schaltet die gemessenen Default-Settings aus)
- `VICTORY_HOST_WAVE`, `VICTORY_VIEW_LIMIT`
- `VICTORY_DISPLAY_MODE`, `VICTORY_RENDER_SCALE`, `VICTORY_DLSS`, `VICTORY_OWN_UPSCALER`, `VICTORY_UPSCALER`, `VICTORY_TEXTURE_MAX`, `VICTORY_TEXTURE_MAX_DIM`, `VICTORY_L0_MAX_MB`, `VICTORY_POOL_*`, `VICTORY_TEXTURE_*`, `VICTORY_BAKE_TEXTURES_MS`, `VICTORY_OUTPUT`
- `VICTORY_AMBIENT`, `VICTORY_LEVELS_ON_DEMAND`, `VICTORY_PROCESS_PRIORITY`, `VICTORY_PANEL`, `VICTORY_THIN`, `VICTORY_THIN_THREADS`, `VICTORY_LAND_THREADS`, `VICTORY_JOIN_PARTS`, `VICTORY_CARD_*`, `VICTORY_INDIRECT_*`, `VICTORY_RELAY*`, `VICTORY_STREAMLINE_*`, `VICTORY_SKIP_PIPELINES`, `VICTORY_FSR*`, `VICTORY_FRAMEGEN*`, `VICTORY_D3D12_*`, `VICTORY_FSR_PATH`, `VICTORY_FSR_FRAMEGEN`, `VICTORY_FRAMEGEN_X`, `VICTORY_FRAME_INTERVAL_MS`, `VICTORY_TITLE_PRIORITIES`, `VICTORY_TITLE_BOOST`, `VICTORY_DSTORAGE_PRIORITY`, `VICTORY_LIST_BELOW`, `VICTORY_OWN_UPSCALER`, `VICTORY_STREAMLINE_PRESENT`, `VICTORY_WIDE_THREADS`, `VICTORY_WIDE_BACK`, `VICTORY_CARD_REHASH_RUNS`, `VICTORY_JOIN_COPIES`, `VICTORY_INDIRECT_WINDOW`, `VICTORY_RELAY_COPY`, `VICTORY_CARD_STEPS`, `VICTORY_PLACED_ORDER`, `VICTORY_INDIRECT_BATCH`, `VICTORY_MAP_THREADS`, `VICTORY_CARD_AWAKE`, `VICTORY_CARD_BUFFERS_MIN_MB`, `VICTORY_CARD_BUFFERS_MB`, `VICTORY_CARD_ROOM_FOR_TARGETS_MB`, `VICTORY_CARD_ROOM_FOR_BUFFERS`, `VICTORY_TEXTURE_NO_WAIT`, `VICTORY_TEXTURE_WAIT_US`, `VICTORY_TEXTURE_IDLE_FLOOR`, `VICTORY_PIPELINE_WAIT_MS`, `VICTORY_PIPELINE_BOOK`, `VICTORY_TEXTURE_ROOM_PERCENT`, `VICTORY_MAX_STEP_MS`, `VICTORY_TEXTURE_STAGE_*`, `VICTORY_TEXTURE_EARLY_TEXTURES_MS`, `VICTORY_TEXTURE_STAGE_MS`, `VICTORY_TEXTURE_IDLE_FLOOR`, `VICTORY_TEXTURE_OVERFLOW_L0`, `VICTORY_TEXTURE_KEEP`, `VICTORY_BVH_MISS`, `VICTORY_NAN_SCRUB`, `VICTORY_DYNAMIC_SLOTS`, `VICTORY_INDIRECT_BATCH`, `VICTORY_SUBMIT_FRAMES`, `VICTORY_FRAMEGEN_X`, `VICTORY_FRAMEGEN_FRAME_INTERVAL_MS` …

## Anmerkungen

- Eine Launcher-Integration ohne Skript (`victory run <exe> --execute`) erhält automatisch die gemessenen
  Default-Settings des Forks (soweit `VICTORY_DEFAULTS` nicht auf `0` gesetzt ist).
- Der erste Start baut den Shader-Index selbst (precompiled programs); danach wird übersetzt, falls nötig.

## Quellen

- https://github.com/ImTaneax/VIctory-RTX3050-4gb
- https://github.com/bymsec/victory-rx580
