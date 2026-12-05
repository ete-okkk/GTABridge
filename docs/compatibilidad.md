# Compatibilidad

> Matriz de lo que GTABridge soporta y de lo que se ha probado. **El único build soportado es
> GTA Vice City 1.0 EN**: las direcciones son absolutas y no hay tabla multi-versión.

## Juego

| | |
|---|---|
| Juego | **GTA Vice City 1.0 EN** (el `gta-vc.exe` de 3 088 896 bytes, PE CheckSum `0x2F4042`) |
| Otros builds de VC (1.1, Steam, Trilogy, ES/DE…) | **No**. `GameInfo` no los reconoce y no se instalan hooks |
| `.exe` parcheado (no-CD, widescreen) | Conserva las direcciones: se permite con `GTABRIDGE_ALLOWPATCHEDEXE=1`, avisando en el log |
| GTA III / San Andreas | **Congelados**. No soportados |

Si `GameInfo.Version == ViceCity10en` pero `!IsFingerprintExact`, el SDK **no instala hooks ni carga
plugins** y lo deja escrito en el log. `hooks: 0` en la consola significa exactamente eso.

## Plataforma

| | |
|---|---|
| Sistema | Windows 10/11 x86 y x64 (el juego corre en 32 bits; el SDK es x86) |
| Runtime | .NET Framework **4.8** (incluido en Windows 10/11) |
| Loader | Ultimate ASI Loader. VC ya trae `vorbisFile.dll`, que busca `*.asi` en la raíz |
| Carga de plugins | `*.net.dll` (precompilados), y fuentes `*.cs` / `*.vb` compiladas en caliente |
| D3D | Direct3D **8** (lo que usa RenderWare en VC) |

## Herramientas de compilación

| | |
|---|---|
| SDK del repo | .NET SDK 8 (los proyectos son `net48`/`x86`; el SDK 8 solo aporta MSBuild) |
| IDE | Visual Studio 2022/2026 con el *targeting pack* de .NET Framework 4.8 |
| Loader (C++/CLI) | MSBuild de Visual Studio; ver [`build.md`](build.md). No se compila en CI |
| Fuentes `.cs` en caliente | Roslyn **fuera de proceso** (VS/MSBuild o `csc.dll` del SDK); sin toolchain, C# 5 |

## Mods de terceros y entorno

| Caso | Estado | Nota |
|---|---|---|
| Varios plugins del SDK a la vez | Soportado | Probado con `VCTest` + `VCVehicleSpawner` + `VCTrainer` + `VCGameplayDemo` |
| Windowed Mode / mods que recrean el device D3D8 | **Riesgo conocido** | El teardown del juego/mod puede AVAR al hacer `Reset`; el overlay D3D8 está **desactivado por defecto** (`GTABRIDGE_D3D8_OVERLAY=1` o `d3d8_overlay.on` para activarlo). Ver [`D3D8Overlay.md`](D3D8Overlay.md) |
| Otros ASI (CLEO, SilentPatch, ASI Loader propio…) | Sin garantía | Se documenta el caso si aparece un fallo reproducible; usa `GTABRIDGE_DISABLE`/`GTABRIDGE_SAFEMODE=1` para bisectar |
| Antivirus / SmartScreen | Falsos positivos posibles | La inyección de un `.asi` y `EasyHook` son técnicas que algunos AV marcan; no es exclusivo de este SDK |
| Reproducir un fallo | `GTABRIDGE_SAFEMODE=1` (sin hooks ni plugins) y `GTABRIDGE_DISABLE=Id1,Id2` | Ver [`reportar-bug.md`](reportar-bug.md) |
| Guardar/cargar, cutscenes, Wasted/Busted | Rutas manuales | No se automatizan en el smoke; con `GTABRIDGE_SMOKE=guided` el log deja evidencia (`RestartGame`, cutscene, estado del jugador) |

## Lo que el SDK no hace

- No modifica `gta-vc.exe` en disco (solo parchea en memoria).
- No incluye ni redistribuye assets de Rockstar.
- No carga Roslyn dentro del proceso del juego (sin binding redirects, `System.*` chocaría).
- No soporta `Span<T>`/`Memory<T>` en el camino caliente (ver regla 3 de [`gotchas.md`](gotchas.md)).
