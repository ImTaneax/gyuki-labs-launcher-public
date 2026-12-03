# Gyuki Labs Launcher — Architecture

Status: **Draft (Phase 1/2 — in Arbeit)**

## Framework-Entscheidung

**Entscheidung (vorbereitend): C# / Windows Presentation Foundation (WPF) auf .NET 8
(Windows Desktop Runtime).**

Bewertung der Alternativen:

| Kriterium | Tauri v2 | C# WPF | C# Avalonia | Qt |
|---|---|---|---|---|
| RAM (Idle) | ~80-150 MB | ~50-80 MB | ~50-80 MB | ~100+ MB |
| CPU (Idle) | niedrig | niedrig | niedrig | niedrig |
| GPU | WebView2 | WPF/DirectX | Skia | OpenGL |
| Windows-Native-Integration | gut (WebView2 + IPC) | **sehr gut** | gut | gut |
| Installationsgröße | ~5-8 MB | ~70-90 MB | ~60 MB | ~50 MB |
| Startup | ~200-400 ms | ~400-700 ms | ~400-700 ms | ~300-500 ms |
| Designfreiheit | hoch (Web) | hoch (XAML) | hoch (Skia) | mittel |
| Build-Komplexität | hoch (Rust + Node) | **niedrig** | mittel | mittel |
| Lizenz | MIT | MIT | MIT | verschiedene |

Begründung: Die bestätigte Referenz (Old Wolf, WPF + .NET 8) beweist die Machbarkeit und den
benutzerfreundlichen Workflow mit diesem Stack. WPF liefert die tiefste native Windows-Integration
(WMI/CIM-Hardwareerkennung, Performance Counter, Prozess- und Environment-Handling, DirectX-Rendering
für Overlays) bei minimalem Overhead und ohne zusätzliches Runtime für Endnutzer. Für ein
Gaming-Launcher mit Performance-Overlay und Low-End-Zielhardware ist WPF die pragmatischste,
professionell hochwertigeste Lösung.

## Modulstruktur (Backend)

```text
Core/
├── Architecture/
├── Hardware/        (IHardwareProvider, CPU/GPU/RAM/OS Detection)
├── Configuration/  (IConfigurationStore, LauncherConfiguration, Migrations)
├── Runtime/         (IRuntimeAdapter, RuntimeDescriptor, VictoryRuntimeAdapter)
├── Process/         (IGameProcessManager, ProcessLog)
├── Diagnostics/     (IDiagnosticsProvider, LogSanitizer)
├── Updates/         (IUpdateService, ReleaseChannel)
├── Storage/         (IGyukiStorage, lokale Verzeichnisse)
└── Security/        (Pfadvalidierung, Env-Handling)
```

## Modulstruktur (Frontend)

```text
App (WPF Shell)
├── Views/
├── ViewModels/
├── Controls/
├── Themes/          (Design Tokens, Styles, Animations)
├── Converters/
└── Navigation/
```

## Ablauf Launch

1. First-Run Wizard / Config anlegen.
2. Hardware-Detection.
3. Runtime-Adapter wählen.
4. Game Folder validieren.
5. Profile Engine → Empfehlung.
6. Shader Status prüfen/bereitstellen.
7. Launch: `victory run --execute --console <c> "<gameExe>"` + `VICTORY_*` Env.
8. Logs überwachen, Overlay/Pollings reduzieren.

## Sicherheitsmodell

- Least Privilege (keine Admin-Rechte Standard).
- Keine eingebauten Zugangsdaten.
- Keine Shell-Injection (Argument-Array über ProzessStartInfo).
- Sichere Pfadvalidierung (Canonicalisierung, allow-listed Verzeichnisse).
- Keine Remote-Skripte, CSP bei WebView (nicht relevant bei WPF, dokumentiert).

## Konfigurationsschema

- Versionierung, Migrationen, atomare Schreibvorgänge.

## Teststrategie

Unit + Integration mit Mock-Runtime; E2E nur mit echter Runtime auf Testmaschine.

Nächste Schritte: Projekt-Skelett anlegen, Design Tokens finalisieren, Dashboard implementieren.
