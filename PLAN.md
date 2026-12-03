# GTASDK.NET — Plan

> **Norte:** que escribir un mod de Vice City se sienta como **CLEO Redux**, pero en C# tipado y
> con los nombres, clases y opcodes de **Sanny Builder**.
>
> **Ámbito:** GTA Vice City **1.0 EN** · .NET Framework **4.8 / x86** · C# **7.3**. GTA III y San
> Andreas siguen congelados.
>
> **Regla:** una fase se cierra **en partida**, no solo compilando (regla 12 de `AGENTS.md`).
>
> **Estado (2026-12-03):** el SDK y su entorno están **cerrados** (modernización fases 0–8 y
> cobertura de VC 1.0 EN completa, ambas validadas en partida). `GTASDK.Gameplay` tiene las fases
> **0–2 cerradas en partida**. Del **catálogo tipado**, la **Fase 0 y la Fase 1 están cerradas en partida**
> (`gtasdk-2026-12-03_194603.log` y `gtasdk-2026-12-03_195516.log`, demo 0.7.1): 38 clases Sanny
> → 36 tipos, **784/828** comandos (612 wrappers + 172 `CoveredBy`) y 44 excluidos con motivo,
> con las 14 familias ejercitadas a pie y con coche.

---

## 1. Qué está hecho

### 1.1 SDK, build y entorno (modernización fases 0–8, cerrada)

| Bloque | Estado |
|---|---|
| Runtime del SDK | Loader C++/CLI (`DllMain` → hilo → `GTASDK.Main.Init`), `PluginsLoader` (`*.net.dll`, `*.cs`, `*.vb`), hooks, `GameTicking`, `GameEvents`, `Diagnostics` con log a fichero, breadcrumbs y minidump |
| Build | SDK-style (`Microsoft.NET.Sdk`), net48/x86/C# 7.3, `GTASDK.NET.Managed.slnf`, target `Deploy` con una sola variable (`GameFolder`), CI con `-warnaserror`, tests, `Generated/` y catálogo al día, paquetes NuGet |
| Distribución | Paquete `GTASDK.NET.VC` + plantilla `dotnet new gtasdk-vc-plugin`, `pack.ps1` / `release.ps1` (tests + zip + tag + borrador de release) |
| Experiencia de modder (Fase 8) | `dev.ps1` (vigila, compila, despliega y relanza), prefijo `[Id]` en el log, `Diagnostics.Once`, apagado real de `IPlugin`, `Hotkeys` declaradas con aviso de conflictos, smoke guiado con guardado/carga, `Game.SpawnVehicle`, `Game.Hud`, `LogOverlay` y plantilla nueva |
| Tests | 144 casos xUnit fuera del juego; build `-warnaserror` y `dotnet run --project tools\CommandGen -- --check` limpios |
| Rendimiento | **3.176 B/frame** con 6 plugins cargados (puerta: < 64 KB/frame) |

Descartado por decisión, con motivo documentado: hot-reload real de assemblies (sin `AppDomain`
aislado no se puede descargar un assembly; se usa `dev.ps1`), desenganchar hooks en `ExitGame`
(el proceso ya está terminando) y sustituir `EasyHook` (sin fallo medido).

### 1.2 Cobertura de Vice City

- **199 headers de plugin-sdk**, bloques 1–18, con layout real y métodos que llaman al binario.
  Verificado en partida con el smoke y los mods de ejemplo.
- Tablas de offsets, tamaños y direcciones (ground truth) en
  [`docs/cobertura-vc.md`](docs/cobertura-vc.md).
- Solo el build VC 1.0 EN (`3 088 896` bytes, PE checksum `0x2F4042`); otro ejecutable no instala
  hooks ni plugins.

### 1.3 `GTASDK.Gameplay` (capa de comandos y scripts)

Fases **0, 1 y 2 cerradas en partida**:

- Runtime: `ScriptCall`, `Script`/`Wait`/scheduler, handles con `Exists`, `GameplayException`,
  guard de hilo, `MissionScope` con limpieza automática por script.
- Catálogo curado: `Streaming`, `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`, `Pickup`,
  `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Pad`, `Mission`, `Roads`,
  `Zone`, `Gang`, `Garage`, `Phone`, `Txd`, `Restart` y vehículos especiales
  (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`).
- Validado con `VCGameplayDemo` (teclas **T/G/R/B/V/U** y las del catálogo tipado); el barco se
  corrigió al detectar el agua con la tabla real (`CWaterLevel`).
- Bitácora, planos y trampas: [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md).

### 1.4 Catálogo tipado (Sanny Builder)

**Fase 0 — cerrada en partida** (`gtasdk-2026-12-03_170944.log`, demo 0.6.0, tecla **P**):

- `tools/CommandGen` (net8, fuera del `.slnf`): `--refresh-data`, `--generate`, `--check`,
  `--self-test`; snapshots de modelos, zonas y claves GXT.
- `NativeTable.g.cs` con los **1.436** nativos y `Native.Call/Check/Run/Get<T>` como escape hatch
  (rechaza `Unsupported`/`Branch`/`Segment`/`Nop` antes de tocar el motor).
- **46 enums** generados (857 miembros) + alias en los existentes; `Model`, `WeaponModel`,
  `ObjectModel`, `ZoneKey`, `NavZoneKey`, `GxtKey`.
- Catálogos de datos: **126** peds + **107** vehículos + **37** armas + **317** objetos comunes,
  **44** zonas de `info.zon` + **12** de `navig.zon`, **2.449** claves GXT.
- `docs/comandos-vc.md`, `docs/catalogos-vc.md` y `docs/coverage.json` generados.

**Fase 1 — piloto `Ped`/`Text` `Verified` en partida** (`gtasdk-2026-12-03_181903.log`, demo 0.6.1,
tecla **F**, tres pasadas sin AV):

- **189 wrappers** (`Ped`/clase Sanny `Char`: 158; `Text`: 31) con `[Sanny]`, `ClassName`, tipos,
  nombres de parámetro, condiciones como `bool`/propiedad, `CVector` para tres floats y
  constructores que devuelven el handle.
- **42 `CoveredBy`** (40 de `Char`, 2 de `Text`): el generador no duplica lo que ya cubre el
  catálogo curado.
- `Verified` lo que ejercita la demo (`Ped.Create`, `GetCoordinates`, `GetOffsetInWorldCoords`,
  `GetHealth`, `DoesExist`, `IsInCar`, `IsInZone`, `SetIdle`,
  `Text.UseCommands`/`Display`/`DisplayWithNumber`/`ClearPrints`); el resto sigue `Generated`.
- Cobertura del piloto: **305/1.436** opcodes (21,2 %), **293/828** con clase (35,4 %),
  **35/279** condiciones (12,5 %).

**Fase 1 — catálogo con clase completo (generado, pendiente de partida)** — detalle en §6.12 de
`docs/gameplay-implementacion.md`:

- **38 clases Sanny → 36 tipos C#** en `TypedCommandTypes` (`Audio`+`Sound` → `Audio`,
  `Weather` → `World`, `Path` → `Roads`, `Shortcut` → `TaxiShortcut`, `Game` → `GameRules`).
  `CuratedCommandCoverage` pasa de 42 a **172** entradas (colisiones reales de firma con el
  catálogo curado, no duplicados a ojo).
- **612 wrappers generados** + **172 `CoveredBy` = 784/828** comandos con clase (95 %);
  **55 %** de los 1.436 nativos. **44** comandos de 7 clases quedan **excluidos a propósito** y
  publicados en `coverage.json` (`typed.excluded`) con su motivo: `Math` (15, son macros sobre
  variables de script), `Cutscene` (11), `CutsceneObject` (5), `ObjectPath` (5), `Debugger` (3),
  `Credits` (3), `CardDecks` (2); las cuatro de cutscene son Fase 2. Los 608 nativos restantes no
  tienen clase en Sanny (451 `unsupported`, 3 `branch`, 154 sin clase) y solo se alcanzan con
  `Native`.
- Emisor: salidas múltiples como `out` (`Car.GetColors` 2, `Player.GetWheelieStats` 6,
  `Pad.GetPositionOfAnalogueSticks` 4), `Create` con guard `ModelNotLoaded` y
  `MissionScope.Track`, `SfxMission` → `ScriptString`, receptor `Index`/`Handle` por clase,
  handle nuevo `CarGenerator` (`Handle`/`Exists`/`FromHandle`/`Ensure`).
- Las clases cuyos comandos ya cubre el catálogo curado (`Rc`, `Heli`, `Boat`, `Plane`, `Tank`,
  `Sound`) no emiten fichero; `Roads` solo recibe `AddRoutePoint`/`RemoveRoute`.
- **Demo 0.7.1, tecla Y** (`TypedFamiliesTour`): `Player`, `Car`, `World`, `Camera`, `Blip`,
  `Pad`, `GameRules`, `Roads`, `StuckCarCheck`, `TaxiShortcut`, `KillFrenzy.ReadStatus`,
  `CarGenerator` y `MapObject` dentro de un `MissionScope`. Teclas **U T C R G B V P F Y**
  (`L` chocaba con `VCVehicleSpawner`).
- **Validada en partida** en dos sesiones sin AV: a pie y con coche (`Car.GetColors=1/1`,
  `GetModel=#141`, `driver=Ped(invalid)`, `StuckCarCheck` completo, `CarGenerator.Create` con
  `NumCarGenerators 0->1` y `Switch(0)` dejando `Enabled=False`). `Verified` lo ejercitado; el
  resto de los 612 wrappers sigue `Generated`. Abierto: `HasSaveGameFinished` (`03D9`) devuelve
  `True` en partida nueva y hay que confirmar qué global lee.

**Corregido:** `IS_PLAYER_IN_ZONE` y los demás opcodes de zona buscan en `navig.zon`, no en
`info.zon`. Pasar `ZoneKey.Street3` producía un AV `0xC0000005` en `0x004DD75A`
(`0x94B990 + 0xFFFF * 0x38`). Ahora existe `NavZoneKey` (12 etiquetas, comparación ordinal) para
`Zone.*`, `Ped.IsInZone` y los argumentos `zone_key` de `Native`; las sobrecargas de `string`
validan antes de llamar. `ZoneKey` se queda solo para `Zone.At`. Detalle en §5.29 de
`docs/gameplay-implementacion.md`.

---

## 2. Qué sigue

| Fase | Nombre | Entregable | Esfuerzo | Estado |
|---|---|---|---|---|
| **1** | **Catálogo Sanny completo** | **828/828** nativos con clase (612 generados + 172 `CoveredBy` + 44 excluidos con motivo) con firma C#, docs y smoke | 3–4 semanas | ✅ Cerrada en partida (2026-12-03) |
| **2** | **Paridad CLEO Redux + clases restantes** | ~900 comandos, sin huecos del catálogo elegido | 2–3 semanas | ⬜ No empezada |
| **3** | **Ratón / UI** | Cursor y look gestionados por el mod sin pelear con el juego | 1–2 semanas | ⬜ No empezada |
| **4** | **Cierre y experiencia de modder** | Smoke por clase, `Verified`, web "Empezar", guía Sanny → GTASDK, plantilla y ejemplo | 4–8 semanas (continuo) | 🟡 Parcial |

Total realista: **~8–12 semanas para `Ported`** y **3–4 meses para un `Verified` amplio**.

### 2.1 Fase 1 — cerrada en partida (2026-12-03)

El catálogo con clase está completo: 828/828 entre generados, `CoveredBy` y excluidos con motivo,
con las 14 familias de la demo ejercitadas en dos sesiones (a pie y con coche) sin AV.

Lo que queda **abierto pero no bloquea** la fase:

1. **`GameRules.HasSaveGameFinished`** (`03D9`): devuelve `True` en partida nueva; hay que
   confirmar contra el binario qué global lee antes de documentarlo.
2. **Wrappers que siguen `Generated`**: el resto de los 612 se marca `Verified` cuando un mod o el
   smoke los ejercite, no antes.
3. **Overrides manuales** para los comandos que no encajan en el mapa de tipos y los flags de
   dominio (`CarProofs`, `WeaponSlot`, …). Las salidas múltiples ya están resueltas como `out`.

Ya hecho de la Fase 1: `--check` **está activo en CI** (`.github/workflows/ci.yml`), el
**guard de streaming de `Ped.GiveWeapon`** (error con remedio si el `WeaponModel` no está
cargado) y el **trace opt-in de opcodes** (`GTASDK_TRACE_OPCODES=1` deja el número de opcode en el
breadcrumb antes de ejecutarlo).

**Criterio de cierre:**

- [x] 828/828 comandos con clase generados, `CoveredBy` o excluidos con motivo (784+44); **ningún
      enum queda como `int`** (`ControllerMode`, sin tabla, es la excepción documentada).
- [x] Build `-warnaserror`, tests y `--check` limpios.
- [x] Smoke por clase: crear, leer, modificar y borrar con cada familia.
- [x] Pasada en partida de una muestra por familia (`Ped`, `Car`, `Player`, `World`, `Text`,
      `Camera`, `Blip`, `Pad`, `MapObject`, …), sin AV.
- [x] `coverage.json` al día y `docs/comandos-vc.md` generado desde el mismo catálogo.

### 2.2 Fase 2 — paridad CLEO Redux y clases restantes

**Clases que faltan:** `Cutscene`, `CarGenerator`, `ObjectPath`, `CutsceneObject`,
`StuckCarCheck`, `KillFrenzy`, `CardDecks`, `Shortcut`, `Debugger`.

**Extras de clases existentes:**

- `Car`: `GetNumberOfGears`, `GetCurrentGear`, `IsEngineOn`, `SetEngineOn`.
- `Weapon`: `GetWeaponTypeModel`, `GetWeaponTypeForModel`.
- `World`: `GetRandomCharInSphere`, `GetRandomCarInSphere`, `GetRandomObjectInSphere`.
- `Streaming`: `GetNameOfVehicleModel`. `Weather`: `GetCurrentWeather`.
  `Camera`: `IsWidescreen`. `Char`: `PlayAnimation`. `Fx`: `DrawShadow`.
- `Pad`: `TestCheat` y lo que falte de teclas/botones. `Sfx` y catálogo completo de objetos
  (`--objects=all` como opción).
- ~25–30 comandos de CLEO útil.

**Criterio de cierre:** ~900 comandos, `coverage.json` sin huecos del catálogo elegido, smoke por
clase y pasada en partida de cada clase nueva.

Se puede adelantar por clases si un mod concreto necesita `Cutscene` o `CarGenerator` antes.

### 2.3 Fase 3 — ratón / UI

- `Mouse.Visible`, `Captured`, `Position`, `ResetDelta`, `UiMode()`.
- `ShowCursor` balanceado, `CMenuManager.ShowMouse`, `CPad.ClearMouseHistory`, `ClipCursor`,
  `SetCursorPos`.
- **Criterio:** el cursor aparece/desaparece al instante, sin el retardo de `ShowCursor`; el look
  se suspende y se recupera sin pelearse con el juego.

### 2.4 Fase 4 — cierre y experiencia de modder

- Smoke por clase y estados `Verified` en `coverage.json`.
- Web "Empezar" con `Script`/`Ped.Create`/`Streaming`; página de comandos buscable; guía de
  migración **Sanny → GTASDK**; plantilla `dotnet new` actualizada; ejemplo `.cs` suelto.
- `docs/web/api.json` al día, presupuesto de rendimiento y `AGENTS.md` actualizado.
- **Criterio:** un junior escribe, solo con la documentación, un script de 30 líneas que crea un ped
  con arma, un blip y un texto, y lo limpia, en **< 15 minutos**.

Parte de la documentación de la Fase 4 puede hacerse en paralelo con la Fase 2.

### 2.5 Orden de ejecución

```
Fase 0 (cerrada)
  └─► Fase 1 (881) ──► Fase 2 (CLEO + clases) ──► Fase 3 (Mouse/UI) ──► Fase 4 (cierre)
                        └────── la parte de docs/web de la Fase 4 puede empezar aquí ──────┘
```

- La Fase 1 es el salto grande: sin ella el SDK es un catálogo curado de ~300 comandos; con ella,
  es Sanny Builder tipado.
- La verificación no es una fase al final: cada comando se marca `Verified` en su propia pasada.

---

## 3. Qué significa "hecho" (para todas las fases)

1. **En partida**: la ruta nueva se ejercita end-to-end, sin AV y con limpieza. "Compila" no
   cuenta.
2. **Tipado**: ningún enum ni parámetro del catálogo queda como `int` genérico.
3. **Con estado**: `docs/coverage.json` actualizado (`Generated` → `Ported` → `Verified`).
4. **Con docs**: `docs/comandos-vc.md`, `docs/catalogos-vc.md` y `docs/web/api.json` al día.
5. **Con tests**: build `-warnaserror`, `dotnet test` y `CommandGen --check` limpios.
6. **Con error útil**: nombre mal escrito, modelo del tipo equivocado o valor fuera de enum dan un
   `GameplayException` con remedio, nunca un `0` silencioso.

---

## 4. Lo que no se hace (por decisión)

- No intérprete SCM, no transpilador, no ejecutar `.cs`/`.cleo` ajenos.
- No ABI de CLEO: el SDK no depende de CLEO instalado.
- No ImGui, file, ini, clipboard, bitwise ni memory como comandos: ya están en .NET, `Memory` o el
  overlay.
- No enums de IDs de modelo (`Model` resuelve por nombre) ni enum de `SfxMission` (son strings).
- No duplicar `PedType`, `Weather`, `PickupType`, `GarageType` ni `BlipColor`.
- No copiar el texto del GXT (solo las claves).
- No fallback silencioso a `0`.
- No se portan los **608** comandos SCM sin clase: C# ya tiene `if`, `while`, variables y `Math`.

---

## 5. Publicación, versionado y soporte

- **Repo privado** hasta cumplir la puerta de calidad: build desde clon limpio, cero rutas de
  máquina, tests + CI verdes, release instalable, documentación de usuario, `CHANGELOG`, canal de
  reporte, compatibilidad declarada, licencia resuelta y estado de soporte explícito. Beta cerrada
  con 2–3 modders reales antes de abrir. Sin `CONTRIBUTING.md`: el proyecto es cerrado y solo VC.
- **SemVer 2.0** — `AssemblyVersion` fija en `major.0.0.0`; `AssemblyFileVersion` visible en el
  log; fuente única `<Version>` en `Directory.Build.props`.
  - **MAJOR:** eliminar/renombrar miembro público, cambiar semántica o los hooks por defecto.
  - **MINOR:** clases, miembros, eventos, `Game.*` y soporte de otra build.
  - **PATCH:** fixes de offset, wrapper, layout, dispatch o log.
  - Ventana de deprecación: `[Obsolete]` en el minor N y eliminación en el MAJOR siguiente.
- **Ciclo de soporte**: reportar con log + `crash-*/` ([`docs/reportar-bug.md`](docs/reportar-bug.md))
  → triage → corrección (una AV se arregla validando punteros, nunca con `try/catch`) → release con
  `.\release.ps1` ([`docs/build.md`](docs/build.md) §10) → notas para el modder ("qué tienes que
  hacer / qué se arregla / qué se rompe").
- **Nunca en el repo público**: `gta-vc.exe`, assets de Rockstar, partidas, logs, minidumps,
  `local.props`, `packages/` ni binarios de terceros sin licencia compatible.

---

## 6. Documentación

| Tema | Documento |
|---|---|
| Mapa del repo, arranque, build, convenciones y reglas duras | [`AGENTS.md`](AGENTS.md) |
| Arquitectura, despliegue y estado de las fases de modernización | [`docs/arquitectura.md`](docs/arquitectura.md) |
| Cobertura clase por clase con offsets y direcciones (ground truth) | [`docs/cobertura-vc.md`](docs/cobertura-vc.md) |
| Las 14 reglas y las trampas confirmadas | [`docs/gotchas.md`](docs/gotchas.md) |
| Bitácora de `GTASDK.Gameplay` (retos, planos y validaciones) | [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) |
| Los 1.436 nativos con opcode, Sanny, clase y argumentos | [`docs/comandos-vc.md`](docs/comandos-vc.md) |
| Enums, armas, zonas y claves GXT | [`docs/catalogos-vc.md`](docs/catalogos-vc.md) |
| Estado del catálogo tipado y del catalogo curado | [`docs/coverage.json`](docs/coverage.json) |
| Método de verificación contra `gta-vc.exe` | [`docs/verificacion.md`](docs/verificacion.md) |
| Compatibilidad (builds, Windows, ASI, Windowed Mode, .NET) | [`docs/compatibilidad.md`](docs/compatibilidad.md) |
| Instalar y compilar (incluido el loader C++/CLI) | [`docs/instalacion.md`](docs/instalacion.md), [`docs/build.md`](docs/build.md) |
| Fachada `Game` para mods nuevos | [`docs/fachada-game.md`](docs/fachada-game.md) |
| Mods y herramientas de ejemplo (teclas y qué demuestra cada uno) | [`docs/ejemplos.md`](docs/ejemplos.md) |
| Depurar un plugin (attach, breakpoints, AV nativa, minidump) | [`docs/depuracion.md`](docs/depuracion.md) |
| Overlay Direct3D 8 | [`docs/D3D8Overlay.md`](docs/D3D8Overlay.md) |
| Qué adjuntar al reportar un bug | [`docs/reportar-bug.md`](docs/reportar-bug.md) |
| Referencia API navegable (GitHub Pages) | [`docs/web/`](docs/web/) |
| Historial de cambios | [`CHANGELOG.md`](CHANGELOG.md) |
