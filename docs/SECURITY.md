# Gyuki Labs Launcher — Security

Status: **Draft (Phase 1)**

## Grundprinzipien

- Least Privilege (keine Admin-Rechte als Standard).
- Keine eingebauten Zugangsdaten / API-Keys.
- Keine Shell-Injection (Argumente via `ProcessStartInfo.ArgumentList`).
- Sichere Pfadvalidierung (Canonicalisierung, allow-listed Verzeichnisse).
- Minimale Abhängigkeiten.
- Offene Fehlerbehandlung ohne Stack-Trace-Leak an UI.

## Launcher-spezifische Regeln

- Keine Skriptausführung aus Frontend.
- Keine unsicheren Downloads (HTTPS, feste Domains, Checksums, Signatur sobald verfügbar).
- Update-Integrität: Path Traversal verhindern, ZIP-Sicherheit, keine Teilupdates.
- Keine ungefragten Systemänderungen.
- Kein automatischer Download ohne nachvollziehbare Quelle.

## Runtime-Interaktion

- Externe Inhalte/Parameter nur über dokumentierte, autorisierte `VICTORY_*`-Keys und CLI-Args.
- Keine Runtime-Änderungen ohne dokumentierte Schnittstelle.
