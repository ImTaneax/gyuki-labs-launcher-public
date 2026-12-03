# Gyuki Labs Launcher — Decisions

Status: **Draft (Phase 1, aktualisiert Phase 2/3)**

| Nr. | Entscheidung | Status | Begründung |
|---|---|---|---|
| 1 | Framework: **C# / WPF auf .NET 8** | **FINAL** | Bestätigte Referenz (Old Wolf: WPF/.NET 8), tiefste Native-Integration, geringster Overhead. Details: `docs/ARCHITECTURE.md`. |
| 2 | Runtime-Adapter-CLI: `victory run --execute --console <c> "<exe>"` | **FINAL** | Aus aktueller VIctory-Quelltextanalyse (`apps/victory/src/main.rs`). |
| 3 | Shader-Preparation: `victory shaders "<gameFolder>"` / `warm` / `preload` | **FINAL** | Aus aktueller VIctory-Quelltextanalyse. |
| 4 | Lizenz Launcher | offen | Eigene Implementierung; Runtime bleibt GPL-3.0. |
| 5 | Design-Tokens: inline in App.xaml (Styles.xaml-Loosefile) | **FINAL** | MC6002 bei Loose ResourceDictionary → Dictionary inline in App.xaml eingebettet; Datei entfernt. |

## Offene Entscheidungen

- Offizielle Markenassets.
- Installer-Format (MSI vs. EXE) Phase 6.
- Internationalisierung (EN primär, DE später).
- First-Run Wizard-Inhalte final.
