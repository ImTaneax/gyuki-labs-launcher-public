# Gyuki Labs Launcher — Test Plan

Status: **Draft (Phase 1/7)**

## Testarten

- Unit Tests (Core): Hardware-Detection-Logik mit gemockten Daten, Config-Validierung/Migration, Runtime-Adapter-Mocks, Prozess-Argument-Building, Log-Sanitization.
- Integration Tests: Runtime-Adapter gegen synthetische Mocks; Game-Folder-Validierung mit synthetischen Ordnern.
- UI Tests: (geplant) headless-sachlich nicht möglich ohne Test-Host; Fokus auf ViewModel-Tests.
- E2E: realer Runtime auf Testmaschine (MVP erst nach Live-Test).

## Kritische Testflächen

- Hardware Detection.
- Konfigurationsvalidierung.
- Profil-Auswahl.
- Runtime-Adapter.
- Startargumente.
- Prozessmanagement.
- Ungültige Spielpfade.
- Fehlende Runtime-Dateien.
- Beschädigte Konfigurationen.
- Backup-Erstellung/Wiederherstellung.
- Log-Sanitization.

## Out of Scope

- Geschützte Spieldateien.
- Echte Saves.

## Status

- Automatisierte Tests: **noch nicht implementiert**.
