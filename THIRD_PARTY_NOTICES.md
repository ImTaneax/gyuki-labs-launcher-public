# Third-Party Notices

## VIctory / VIctory-RTX3050-4gb

- Lizenz: GPL-3.0-or-later.
- Inhalt: Eigenständige Runtime-Integration; Launcher-Code ist nicht Kopie des Runtime-Codes.
- Credits: VIctory (Marvisak und Contributors), Simo/Nharzallah (Fork), Biskwit/VIctory-reloaded,
  ToLIManl/VIctory-Hydra, Dathinel/victory-4gb, vix0e0e/VIctory-LITE, snre-fluar (RTX3050-Fork).

## Referenzen

- Old Wolf (GPL-3.0): Simo/Victory, Marvisak/Victory, Biskwit/VIctory-reloaded, ToLIManl/VIctory-Hydra,
  Dathinel/victory-4gb, vix0e0e/VIctory-LITE — Inspiration, keine direkte Kopie.

## Im Launcher-Paket enthaltene Komponenten (Stand 03.12.2026)

Installer und portable Version sind *self-contained* (net8.0-windows, win-x64): die .NET-Laufzeit wird mitgeliefert.

| Komponente | Version | Lizenz | Quelle |
|---|---|---|---|
| .NET 8 Runtime, WPF, Windows Desktop Runtime (inkl. mitgelieferter nativer Teile wie `vcruntime140_cor3.dll`, `D3DCompiler_47_cor3.dll`, `PenImc_cor3.dll`, `wpfgfx_cor3.dll`) | 8.0.x | MIT; Drittanbieter-Hinweise der .NET-Laufzeit gelten mit | https://github.com/dotnet/runtime, https://github.com/dotnet/wpf (THIRD-PARTY-NOTICES.TXT) |
| CommunityToolkit.Mvvm | 8.4.0 | MIT | https://github.com/CommunityToolkit/dotnet |
| System.Text.Json | 8.0.5 | MIT | https://github.com/dotnet/runtime |
| System.Management | 8.0.0 | MIT | https://github.com/dotnet/runtime |

Nur zum Bauen/Testen, nicht im Paket: xunit 2.9.2 (Apache-2.0), xunit.runner.visualstudio 2.8.2 (Apache-2.0),
Microsoft.NET.Test.Sdk 17.11.1 (MIT). Installer erzeugt mit Inno Setup (Inno-Setup-Lizenz; das erzeugte
Setup-Programm darf frei weitergegeben werden).

Die MIT-Lizenztexte der enthaltenen Komponenten müssen bei der Weitergabe mitgeliefert bzw. verlinkt werden.

## Lizenz-Hinweis

Der Gyuki Labs Launcher selbst wird eigenständig implementiert. Die GPL-3.0-Runtime bleibt eigenständig und
wird nicht mit dem Launcher ausgeliefert.

**Launcher-Lizenz:** MIT (siehe `LICENSE`). Geprüft am 03.12.2026: alle im Paket enthaltenen Komponenten
(.NET 8/WPF, CommunityToolkit.Mvvm, System.Text.Json, System.Management) stehen unter MIT; xunit (Apache-2.0)
wird nur zum Testen genutzt und nicht ausgeliefert; Inno Setup erlaubt die freie Weitergabe erzeugter Setups.
Der Launcher enthält keinen Code der GPL-Runtime und liefert sie nicht mit, daher keine GPL-Pflichten für den
Launcher. Die MIT-Lizenz gilt nicht für Runtime, Spieldateien oder die genannten Fremdkomponenten.
