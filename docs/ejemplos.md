# Mods y herramientas de ejemplo

Los proyectos de ejemplo viven en la raíz del repo para no romper rutas relativas del `.slnf`, del
target `Deploy` ni de esta documentación; los que se construyen están en
**`GTABridge.Managed.slnf`** (y `examples/PluginModular/` se compila aparte en CI). El ejemplo de un
solo fichero vive en `examples/` porque no es un proyecto ni entra en el build.

## Mods de ejemplo (se compilan y despliegan)

| Proyecto | Qué demuestra | Teclas |
|---|---|---|
| `VCTest/` | Banco de pruebas interactivo: ejecuta los bloques de clases del SDK y escribe el resultado en el log | **F8** (siguiente bloque) · **F2** (releer `VCTest.json` con `Settings.Reload`) · **F3** (pausar `VCTrainer`/`VCGameDemo`) · **F1** (`Diagnostics.Once`) |
| `VCVehicleSpawner/` | Spawner de vehículos **por nombre** con `Game.SpawnVehicle` (la fachada pide el modelo, crea la clase correcta y pinta) y aviso con `Game.Hud` | **J** anterior · **K** siguiente · **L** spawnear · **O** overlay del log |
| `VCTrainer/` | HUD propio con `CFont`/`CSprite2d` desde `GameEvents.Draw`; menú de 12 acciones (hora, clima, salud, búsqueda, dinero, cámara, explosión, blip, sprint, teleport) | **F12** siguiente · **F4** ejecutar · **H** ocultar HUD |
| `VCGameDemo/` | Ejemplo mínimo escrito solo con la fachada `Game` + `Settings` | **F6** dinero + blip · **Shift+F6** curar |
| `VCGameplayDemo/` | Ejemplo mínimo de `GTABridge.Gameplay`: streaming explícito, `Ped.Create` con arma, `Blip`, `Car.Create`, `Text`, `Sphere`, `World.GroundZ` y limpieza completa. Los tours de validación de las fases 0-3 se retiraron después de cerrar la Fase 2: **A**/**W**/**S** chocaban con el movimiento del jugador. El histórico (teclas y logs) está en `docs/gameplay-implementacion.md` §6.14. **F10** es el arnés de cutscene (`tax_1`, `CutsceneObject`, `AttachTo*`, `Debugger`) y **X** alterna `UiMode`; **Y** prueba el ciclo de vida de `MissionScope` (`CleanupMode.Delete`/`MarkAsNoLongerNeeded` y `Keep` por entidad) | **F9** monta/limpia el ejemplo · **F10** cutscene · **Y** ciclo de vida · **X** UiMode · **U** termina |

> `VCTerritory/` se retiró como mod de ejemplo. Su mecánica (límites, dueño, captura por
> permanencia y blip) vive ahora en `GTABridge.Gameplay.Territory` y `TerritoryManager`, y su overlay
> de radar/mapa en `TerritoryVisual`. La demo lo ejercitó con **T** hasta la 0.8.1; desde la 0.9.0
> la demo es mínima y ya no incluye ese tour.

## Plugin modular con dependencia NuGet

| Proyecto | Qué demuestra | Teclas |
|---|---|---|
| `examples/PluginModular/` | Plugin repartido en **tres `.cs`** (`Plugin.cs`, `Logica/Contador.cs`, `UI/Menu.cs`), una **dependencia NuGet de terceros** (`Newtonsoft.Json`) y un **menú propio** con `UiMode` + `Game.Mouse` que persiste un contador en JSON | **B** abre/cierra · **clic** elige opción |

Compila y despliega como cualquier mod (`copy local.props.example local.props` y
`dotnet build -t:Deploy`). El `Deploy` del paquete copia también `Newtonsoft.Json.dll`; el
`Directory.Build.targets` que trae la carpeta evita que dentro del repo mande el `Deploy` interno
(que solo copia el plugin y `GTABridge.dll`). Se compila en CI con `-warnaserror`.

## Ejemplo suelto (sin proyecto)

| Fichero | Qué demuestra | Cómo se usa |
|---|---|---|
| `examples/EjemploSuelto.cs` | Un único `.cs` compilado **en memoria** por el loader: `Script`/`Wait`, streaming explícito, `Ped.Create` con arma, `Blip`, `Text` y limpieza automática con `MissionScope` | Copiarlo a la carpeta de plugins (`...\Grand Theft Auto Vice City\GTABridge`), arrancar el juego y cargar partida. No hay que compilar nada |

El log debe decir `in-memory C# compiler: Roslyn …`, cargar `EjemploSuelto` y escribir
`ped Ped(...) con WEAPONTYPE_M4; blip Blip(...); MissionScope('Ejemplo suelto', 2 entidades…)`.
A los 15 s aparecen `espera terminada`, `MissionScope('Ejemplo suelto') cerrado: 2 entidades,
0 modelos` y `limpieza automatica hecha; ped Ped(invalid); blip Blip(invalid)`: los borra el scope
al salir del `using`, sin `Delete`/`Remove`. Validado en partida el 2026-12-05
(`gtasdk-2026-12-05_121400.log`: creación a las 12:14:07 y limpieza a las 12:14:22, 15,2 s
reales). Para desactivarlo, borra el `.cs` y reinicia.

## Herramientas

| Proyecto | Qué es |
|---|---|
| `GTABridge.Smoke/` | Plugin de verificación en partida. Cuenta eventos por frame, comprueba el overlay, crea un vehículo de cada subtipo, valida `CMessages`, mide asignaciones y **crea/lee/modifica/borra las familias con entidad** (`Ped`, `Car`, `MapObject`, `Blip`, `Sphere`, `Pickup`, `ScriptFire`, más `Text`, `Hud` y `Clock`) dentro de un `MissionScope`, dejando `verified-candidate` para el registro `spec/verified.json`. Se activa con `GTABRIDGE_SMOKE=1` o **F7** (deja `SMOKE OK`/`SMOKE FAIL`); con `GTABRIDGE_SMOKE=guided` imprime un checklist y registra la evidencia de guardar/cargar, cutscene y Wasted/Busted |
| `GTABridge.Tests/` | Tests xUnit fuera del juego (memoria, layouts, SCM, manifiesto, settings, asignaciones). Lo que necesita `gta-vc.exe` se salta si no está |
| `tools/Generator/` | Genera `GTABridge/Generated/ViceCity` desde `tools/Generator/spec/*.json`; `--check` en CI |
| `tools/CommandGen/` | Genera el catálogo de `GTABridge.Gameplay` (tabla de 1.436 nativos, enums, modelos, zonas, GXT, docs y `coverage.json`); `--check` y `--self-test` en CI |
| `tools/CrashTest/` | Fuerza una AV nativa para verificar logs, breadcrumbs y minidump. **Solo en una instalación de pruebas** |

## Ejemplos congelados / legacy

| Proyecto | Estado |
|---|---|
| `IIIExample/` | **Congelado.** Ejemplo de GTA III; no entra en `.slnf` ni en CI y no se mantiene |
| `SAExample/` | **Congelado.** Ejemplo de San Andreas; no entra en `.slnf` ni en CI y no se mantiene |
| `VCVBExample/` | **Legacy.** Ejemplo de plugin en VB.NET de las primeras versiones: usa una API que ya cambió (`StreamingFlags.GameRequired`, `E:\MemorySharp\...`) y no compila. Se conserva solo como referencia histórica |

El SDK sigue soportando fuentes `.vb` en caliente (`VBCodeProvider`); lo que no hay es un ejemplo
VB actualizado.
