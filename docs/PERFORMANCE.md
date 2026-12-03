# Gyuki Labs Launcher — Performance

Status: **Draft (Phase 1)**

## Entwicklungsziele (Launcher selbst)

```text
Startup:      < 3 s (Ziel)
Idle CPU:     < 1 % (Ziel)
Idle RAM:     < 100 MB (Ziel)
```

## Messverfahren (Erforderlich)

- Hardware, Messverfahren, Anwendungsversion, Testbedingungen dokumentieren.
- Gaming Mode während Runtime-Start.

## Geplante Messungen

- Idle-Verbrauch nach First-Run.
- Startup-Messung.
- Shader-Vorbereitung (Latenz, Fortschritt).

## Status

- Keine Messungen durchgeführt.


## Messung b630ad7 (2026-12-03)

- Build: Release, net8.0-windows, framework-dependent (`src/GyukiLabs.Launcher/bin/Release`).
- Hardware: Intel Core i5-12450H (12 logische Kerne), 15.7 GB RAM, RTX 3050 Laptop, Windows 11 Home, 1920x1080 @ 100 %.
- Verfahren: 3 Läufe, je eigener leerer Datenordner (`GYUKI_LAUNCHER_TEST_ROOT`, First-Run abgeschlossen, keine Runtime).
  Startzeit = Prozessstart bis Hauptfenster-Handle; Speicher nach 10 s; Idle-CPU = CPU-Zeit über weitere 30 s / 12 Kerne.

| Lauf | Fenster nach | Working Set | Private | Idle-CPU (30 s) |
|---|---|---|---|---|
| 1 | 2706 ms | 200.7 MB | 137.6 MB | 0.009 % |
| 2 | 2756 ms | 200.4 MB | 137.0 MB | 0.009 % |
| 3 | 2685 ms | 200.9 MB | 137.7 MB | 0.017 % |

- Beobachtung (nicht reproduziert): In einem Screenshot-Lauf hatte der Launcher ~360 s CPU-Zeit verbraucht, ohne dass
  Aufnahmen entstanden. Mit demselben Build danach: Leerlauf 0.03 s CPU in 5 s, Verschieben/Größenänderung auf alle
  drei Testgrößen 0 s CPU in 3 s, zwei weitere vollständige Aufnahme-Läufe normal. Ursache offen (Verdacht: UI-Automation-
  Abfragen des Aufnahme-Skripts), weiter beobachten.
- Offen: Startzeit 2.7 s ist hoch für einen Launcher; nicht untersucht, welcher Teil (Hardware-Abfrage, WPF-Start) sie kostet.
