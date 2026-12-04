# Mods y herramientas de ejemplo

Todos los ejemplos viven en la raíz del repo para no romper rutas relativas del `.slnf`, del target
`Deploy` ni de esta documentación. Los que se construyen están en **`GTASDK.NET.Managed.slnf`**.

## Mods de ejemplo (se compilan y despliegan)

| Proyecto | Qué demuestra | Teclas |
|---|---|---|
| `VCTest/` | Banco de pruebas interactivo: ejecuta los bloques de clases del SDK y escribe el resultado en el log | **F8** (siguiente bloque) · **F2** (releer `VCTest.json` con `Settings.Reload`) · **F3** (pausar `VCTrainer`/`VCGameDemo`) · **F1** (`Diagnostics.Once`) |
| `VCVehicleSpawner/` | Spawner de vehículos **por nombre** con `Game.SpawnVehicle` (la fachada pide el modelo, crea la clase correcta y pinta) y aviso con `Game.Hud` | **J** anterior · **K** siguiente · **L** spawnear · **O** overlay del log |
| `VCTrainer/` | HUD propio con `CFont`/`CSprite2d` desde `GameEvents.Draw`; menú de 12 acciones (hora, clima, salud, búsqueda, dinero, cámara, explosión, blip, sprint, teleport) | **F12** siguiente · **F4** ejecutar · **H** ocultar HUD |
| `VCGameDemo/` | Ejemplo mínimo escrito solo con la fachada `Game` + `Settings` | **F6** dinero + blip · **Shift+F6** curar |
| `VCGameplayDemo/` | Vertical slice de `GTASDK.Gameplay`: streaming explícito, `Ped.Create`, arma, blip, texto, `Wait`, `Sphere`, `World`, `Player`, `Territory` (área en radar/mapa), `Car`, una misión con `MissionScope` + `Roads`/`Zone`, un tour del catálogo (`MapObject`, `Pickup`, `Stats`, `Hud`, `Fx`, `Camera`, `Audio`), un lote de estado (`Gang`, `Txd`, `Phone`, `Garage`, `Restart`), un lote de vehículos especiales (`Rc`, `Heli`, `Boat`, `Plane`, `Tank`) y el catálogo tipado (`Model.Male01`, `WeaponType.M4`, `ZoneKey.Street3`, `NavZoneKey.Beach2`, `GxtKey.M_PASS`, `Native`) y los wrappers generados del catálogo con clase (Fase 1: `Ped`, `Player`, `Car`, `World`, `Camera`, `Blip`, `Pad`, `GameRules`, `Roads`, `StuckCarCheck`, `TaxiShortcut`, `KillFrenzy`, `CarGenerator`, `MapObject`, …), todo con limpieza automática | Automático al cargar partida · **U** terminar · **T** territorio · **C** crear/borrar coche · **R** misión con `MissionScope` · **G** tour del catálogo · **B** lote de estado · **V** vehículos especiales (la cámara sigue a helicóptero, barco, avión y tanque) · **P** catálogo tipado y `Native` · **F** wrappers generados de `Ped`/`Text` (Fase 1) · **Y** familias tipadas generadas (Player/Car/World/Camera/Blip/Pad/GameRules/Roads/StuckCarCheck/TaxiShortcut/KillFrenzy/CarGenerator) · **X** ratón/UI (`Game.Mouse` + `UiMode`, posición/delta/botones y `CLICK: ...` por botón) · **N** con la UI abierta alterna `Captured` (`ClipCursor`) · **M** segunda UI anidada (profundidad 2) · **Q** estrés de 50 toggles de `Visible`/`Captured` · **S** `UiMode` dentro de un `MissionScope` que debe cerrarlo · **E** extras de la Fase 2 (marchas/motor/luces, `Weapon.GetModel`, `World.Random*InSphere`, clima, `Camera.IsWidescreen`, `Streaming.GetNameOfVehicleModel`, `Ped.PlayAnimation`, `Pad.TestCheat`, `Debugger.Line`) · **A** cutscene de `anim/cuts.img` (también sirve para probar **X** durante una cutscene) · **W** `ObjectPath`/`CardDecks`/`Debugger` |

> `VCTerritory/` se retiró como mod de ejemplo. Su mecánica (límites, dueño, captura por
> permanencia y blip) vive ahora en `GTASDK.Gameplay.Territory` y `TerritoryManager`, y su overlay
> de radar/mapa en `TerritoryVisual`.

## Herramientas

| Proyecto | Qué es |
|---|---|
| `GTASDKNET.Smoke/` | Plugin de verificación en partida. Cuenta eventos por frame, comprueba el overlay, crea un vehículo de cada subtipo, valida `CMessages` y mide asignaciones. Se activa con `GTASDK_SMOKE=1` o **F7** (deja `SMOKE OK`/`SMOKE FAIL`); con `GTASDK_SMOKE=guided` imprime un checklist y registra la evidencia de guardar/cargar, cutscene y Wasted/Busted |
| `GTASDKNET.Tests/` | Tests xUnit fuera del juego (memoria, layouts, SCM, manifiesto, settings, asignaciones). Lo que necesita `gta-vc.exe` se salta si no está |
| `tools/Generator/` | Genera `GTASDKNET/Generated/ViceCity` desde `tools/Generator/spec/*.json`; `--check` en CI |
| `tools/CommandGen/` | Genera el catálogo de `GTASDK.Gameplay` (tabla de 1.436 nativos, enums, modelos, zonas, GXT, docs y `coverage.json`); `--check` y `--self-test` en CI |
| `tools/CrashTest/` | Fuerza una AV nativa para verificar logs, breadcrumbs y minidump. **Solo en una instalación de pruebas** |

## Ejemplos congelados / legacy

| Proyecto | Estado |
|---|---|
| `IIIExample/` | **Congelado.** Ejemplo de GTA III; no entra en `.slnf` ni en CI y no se mantiene |
| `SAExample/` | **Congelado.** Ejemplo de San Andreas; no entra en `.slnf` ni en CI y no se mantiene |
| `VCVBExample/` | **Legacy.** Ejemplo de plugin en VB.NET de las primeras versiones: usa una API que ya cambió (`StreamingFlags.GameRequired`, `E:\MemorySharp\...`) y no compila. Se conserva solo como referencia histórica |

El SDK sigue soportando fuentes `.vb` en caliente (`VBCodeProvider`); lo que no hay es un ejemplo
VB actualizado.
