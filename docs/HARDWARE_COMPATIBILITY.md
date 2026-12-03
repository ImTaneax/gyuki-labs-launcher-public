# Gyuki Labs Launcher — Hardware Compatibility

Status: **Draft / Research**

## Zielplattform

- Windows 10 / 11, x64.

## Referenzhardware (Original-Target)

| Teil | Wert |
|---|---|
| GPU | NVIDIA GeForce RTX 3050 Laptop GPU |
| VRAM | 4 GB |
| CPU | Intel Core i5-12450H |
| RAM | 16 GB |

## Technische Voraussetzungen (aus Runtime-README)

- Windows 10/11 x64.
- AVX2 CPU.
- Direct3D 12 GPU mit Shader Model 6.6 und Mesh Shader Support.
- Pinned Rust Toolchain.
- MSVC C++ Build Tools + Windows SDK (für Builds; Release-`victory.exe` selbst ist vorbereitet).

## Erwartete Kompatibilität

- 4 GB VRAM → Low-End-/Sicherheitsprofile (Render Scale 0.5, Texture Caps, Pool Limits).
- 16 GB RAM → Commit-/Pagefile-Hinweise (32–48 GB Pagefile auf SSD empfohlen).

## Status

- LIVE-COMPATIBILITY-TESTS: noch offen (Eigeneinrichtung).
- Profile müssen als `Verified` / `Experimental` / `Untested` gekennzeichnet werden.
