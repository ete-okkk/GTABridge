# GTABridge — Plan

> **Norte:** que escribir un mod de Vice City se sienta como **CLEO Redux**, pero en C# tipado y
> con los nombres, clases y opcodes de **Sanny Builder**.
>
> **Ámbito:** GTA Vice City **1.0 EN** · .NET Framework **4.8 / x86** · C# **7.3**. GTA III y San
> Andreas siguen congelados.
>
> **Regla:** una fase se cierra **en partida**, no solo compilando (regla 12 de `AGENTS.md`).
>
> **Estado (2026-12-05):** el SDK y su entorno están **cerrados** (modernización fases 0–8 y
> cobertura de VC 1.0 EN completa, ambas validadas en partida). `GTABridge.Gameplay` tiene las fases
> **0–2 cerradas en partida** y la **Fase 3** también. Del **catálogo tipado**, la **Fase 0 y la
> Fase 1 están cerradas en partida** (`gtasdk-2026-12-03_194603.log` y
> `gtasdk-2026-12-03_195516.log`, demo 0.7.1): 38 clases Sanny → 36 tipos, **810/828**
> comandos (637 wrappers + 173 `CoveredBy`) y 18 excluidos con motivo, con las 14 familias
> ejercitadas a pie y con coche.
>
> **Siguiente:** **Fase 4 (cierre y experiencia de modder)**. El backlog detallado, con lo hecho
> tachado y la fase actual entre las cerradas y las futuras, está en [`TASKS.md`](TASKS.md). La
> **guía de migración Sanny → GTABridge** quedó publicada el 2026-12-05
> (`docs/web/content/guia-migracion.js`, `#/guia-migracion`). El **estado `Verified` por comando**
> y el **smoke por familia** quedaron **cerrados en partida el 2026-12-05**
> (`gtasdk-2026-12-05_133726.log`): **90 comandos** con log en `spec/verified.json`,
> `typed.commands` en `coverage.json` y `CheckFamilies` creando/leyendo/modificando/borrando las
> familias con entidad dentro de un `MissionScope`. La
> **Fase 2 (CLEO + cutscenes)**
> cerró en partida el 2026-12-04 (`gtasdk-2026-12-04_113654.log`, demo 0.8.1, teclas
> **E**/**A**/**W**); después `VCGameplayDemo` se redujo a un **ejemplo mínimo** (0.9.0,
> **F9**/**U**, verificado en partida con `gtasdk-2026-12-04_115417.log`). El 2026-12-04 se
> cerraron también **X durante una cutscene** y el **smoke `CheckPhase2`** (demo 0.9.1,
> `gtasdk-2026-12-04_204914.log` y `_204602.log`). La demo 0.9.3 cerró el resto de la Fase 2
> que seguía sin ejercitar (`gtasdk-2026-12-04_231138.log`): precarga de modelos, `Load/Start/
> Clear`, `SetAnim`, `AttachToBone/Component/Vehicle`, polvo del heli y `Debugger`, sin AV; un
> nombre de componente inválido ahora lanza `GameplayException` con la lista real (§5.33 de
> `docs/gameplay-implementacion.md`) en vez de la AV de `0x00406599`. Lo que queda —decisión
> sobre los otros mods de ejemplo y `HasSaveGameFinished`— está en **§2.6**.

---

## 1. Qué está hecho

### 1.1 SDK, build y entorno (modernización fases 0–8, cerrada)

| Bloque | Estado |
|---|---|
| Runtime del SDK | Loader C++/CLI (`DllMain` → hilo → `GTABridge.Main.Init`), `PluginsLoader` (`*.net.dll`, `*.cs`, `*.vb`), hooks, `GameTicking`, `GameEvents`, `Diagnostics` con log a fichero, breadcrumbs y minidump |
| Build | SDK-style (`Microsoft.NET.Sdk`), net48/x86/C# 7.3, `GTABridge.Managed.slnf`, target `Deploy` con una sola variable (`GameFolder`), CI con `-warnaserror`, tests, `Generated/` y catálogo al día, paquetes NuGet |
| Distribución | Paquete `GTABridge.VC` + plantilla `dotnet new gtabridge-plugin`, `pack.ps1` / `release.ps1` (tests + zip + tag + borrador de release) |
| Experiencia de modder (Fase 8) | `dev.ps1` (vigila, compila, despliega y relanza), prefijo `[Id]` en el log, `Diagnostics.Once`, apagado real de `IPlugin`, `Hotkeys` declaradas con aviso de conflictos, smoke guiado con guardado/carga, `Game.SpawnVehicle`, `Game.Hud`, `LogOverlay` y plantilla nueva |
| Tests | 160 casos xUnit fuera del juego; build `-warnaserror` y `dotnet run --project tools\CommandGen -- --check` limpios |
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

### 1.3 `GTABridge.Gameplay` (capa de comandos y scripts)

Fases **0, 1 y 2 cerradas en partida**:

- Runtime: `ScriptCall`, `Script`/`Wait`/scheduler, handles con `Exists`, `GameplayException`,
  guard de hilo, `MissionScope` con limpieza automática por script.
- Catálogo curado: `Streaming`, `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`, `Pickup`,
  `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Pad`, `Mission`, `Roads`,
  `Zone`, `Gang`, `Garage`, `Phone`, `Txd`, `Restart` y vehículos especiales
  (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`).
- Validado con `VCGameplayDemo` (teclas **T/G/R/B/V/U** y las del catálogo tipado; ese fue el
  arnés hasta la demo 0.8.1, hoy reducida a un ejemplo mínimo **F9**/**U**); el barco se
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

**Fase 1 — catálogo con clase completo (cerrada en partida, 2026-12-03)** — detalle en §6.12 de
`docs/gameplay-implementacion.md`:

- **38 clases Sanny → 36 tipos C#** en `TypedCommandTypes` (`Audio`+`Sound` → `Audio`,
  `Weather` → `World`, `Path` → `Roads`, `Shortcut` → `TaxiShortcut`, `Game` → `GameRules`).
  `CuratedCommandCoverage` pasa de 42 a **172** entradas (colisiones reales de firma con el
  catálogo curado, no duplicados a ojo).
- **637 wrappers generados** + **173 `CoveredBy` = 810/828** comandos con clase (98 %);
  **56 %** de los 1.436 nativos. Quedan **18** comandos **excluidos a propósito** y publicados en
  `coverage.json` (`typed.excluded`) con su motivo: `Math` (15, son macros sobre variables de
  script) y `Credits` (3, reproducen los créditos y dejan el script bloqueado). Las clases de
  cutscene y `ObjectPath` ya tienen wrappers (Fase 2). Los 608 nativos restantes no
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
| **1** | **Catálogo Sanny completo** | **828/828** nativos con clase (637 generados + 173 `CoveredBy` + 18 excluidos con motivo) con firma C#, docs y smoke | 3–4 semanas | ✅ Cerrada en partida (2026-12-03) |
| **2** | **Paridad CLEO Redux + clases restantes** | `638` wrappers tipados, extras nativos y `--objects=all`; sin huecos salvo `Credits`/`Math` | 2–3 semanas | ✅ Cerrada en partida (2026-12-04) |
| **3** | **Ratón / UI** | Cursor y look gestionados por el mod sin pelear con el juego (**brief en §2.3**) | 1–2 semanas | ✅ Cerrada en partida (2026-12-04); cutscene como pendiente sin bloquear |
| **4** | **Cierre y experiencia de modder** | Smoke por clase, `Verified`, web "Empezar", guía Sanny → GTABridge, plantilla y ejemplo | 4–8 semanas (continuo) | 🟡 Parcial |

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
cargado) y el **trace opt-in de opcodes** (`GTABRIDGE_TRACE_OPCODES=1` deja el número de opcode en el
breadcrumb antes de ejecutarlo).

**Criterio de cierre:**

- [x] 828/828 comandos con clase generados, `CoveredBy` o excluidos con motivo (810+18); **ningún
      enum queda como `int`** (`ControllerMode`, sin tabla, es la excepción documentada).
- [x] Build `-warnaserror`, tests y `--check` limpios.
- [x] Smoke por clase: crear, leer, modificar y borrar con cada familia.
- [x] Pasada en partida de una muestra por familia (`Ped`, `Car`, `Player`, `World`, `Text`,
      `Camera`, `Blip`, `Pad`, `MapObject`, …), sin AV.
- [x] `coverage.json` al día y `docs/comandos-vc.md` generado desde el mismo catálogo.

### 2.2 Fase 2 — paridad CLEO Redux y clases restantes

> **Estado (2026-12-04): cerrada en partida** (`gtasdk-2026-12-04_113654.log`, demo **0.8.1**).
> Las 5 clases Sanny que quedaban (`Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`,
> `Debugger`) generan wrappers tipados (`638` en total, `172` `CoveredBy`); `CarGenerator`,
> `StuckCarCheck`, `KillFrenzy` y `Shortcut` ya estaban desde la Fase 1. `Credits` (3) y `Math`
> (15) siguen excluidas con motivo. Los extras se implementaron como **C# nativo**, no como
> opcodes de CLEO: marchas/motor/luces (`Car`), `Weapon.GetModel`/`GetTypeForModel`,
> `World.Random*InSphere` y `CurrentWeather`, `Streaming.GetNameOfVehicleModel`,
> `Camera.IsWidescreen`, `Ped.PlayAnimation`, `Pad.TestCheat` y `Debugger.Line`. `Fx.DrawShadow`
> queda fuera: VC no expone `CShadows` en plugin-sdk y el SDK no adivina direcciones.
> `--objects=all` emite los 4.142 objetos de los `.ide`. La demo **0.8.1** usó **E** (extras),
> **A** (cutscene real de `cuts.img`) y **W** (ObjectPath/CardDecks/Debugger); después se redujo
> a la **0.9.0** (ejemplo mínimo **F9**/**U**) porque **A**/**W**/**S** chocaban con el
> movimiento del jugador y mantenían mapeadas pruebas viejas en cada arranque.
>
> `tax_1` dura unos **89,8 s**; el timeout de 15 s de la demo cortó tres pasadas, pero la que se
> dejó saltar dio `finished=True skipped=True` y `Cutscene.Clear()` sin AV. **X** durante la
> cutscene se cerró el 2026-12-04 con un arnés **no bloqueante** (demo 0.9.1,
> `gtasdk-2026-12-04_204914.log`): `UiMode: activo (cutscene=si, running=True, time=833 ms)` y
> cierre con `Visible=False Captured=False` tras `Cutscene.Clear()`.

**Clases que faltaban:** `Cutscene`, `CarGenerator`, `ObjectPath`, `CutsceneObject`,
`StuckCarCheck`, `KillFrenzy`, `CardDecks`, `Shortcut`, `Debugger`.

**Extras de clases existentes (implementados como C# nativo):**

- `Car`: `NumberOfGears`, `CurrentGear`, `EngineOn`/`LightsOn` (lectura y escritura).
- `Weapon`: `GetModel` (`GetWeaponTypeModel`) y `GetTypeForModel` (`GetWeaponTypeForModel`).
- `World`: `RandomCharInSphere`, `RandomCarInSphere`, `RandomObjectInSphere` y
  `CurrentWeather` (algoritmo de reservorio sobre las pools).
- `Streaming`: `GetNameOfVehicleModel`. `Camera`: `IsWidescreen`.
  `Ped` (Sanny `Char`): `PlayAnimation`. `Pad`: `TestCheat` y `ResetCheats`.
- `Cutscene` (strings cómodos), `CutsceneObject` y `ObjectPath` (handles parciales), `CardDecks`
  y `Debugger.Line` en el catálogo generado.
- `--objects=all` como opción del generador (4.142 objetos de los `.ide`); por defecto siguen
  los 317 comunes para no inflar `ObjectModel`.
- `Sfx` se cubre con el catálogo existente de `Audio`/`Sound`; no hay una tabla `Sfx` aparte.
- **Fuera de alcance:** `Fx.DrawShadow`. VC no expone `CShadows` en plugin-sdk; no se inventa una
  dirección ni se depende del opcode `016F` de CLEO (el SDK no depende de CLEO instalado).

**Criterio de cierre:** `coverage.json` sin huecos del catálogo elegido (solo `Credits` y `Math`
excluidas con motivo), smoke por clase y pasada en partida de cada clase nueva. **Cumplido** el
2026-12-04 con el log de arriba. `ObjectPath.Start`/`SetSpeed`/`SetPosition` siguen `Generated`:
necesitan una ruta grabada por una misión; `Initialise` y `Clear` sí se ejercitaron.

Se puede adelantar por clases si un mod concreto necesita `Cutscene` o `CarGenerator` antes.

### 2.3 Fase 3 — ratón / UI (cerrada en partida el 2026-12-04)

**Objetivo.** Que un mod pueda enseñar el cursor del sistema y leer el ratón para su propia UI
(menús, mapas, inventarios) **sin** que el juego siga moviendo la cámara o disparando, y sin
pelearse con el front-end ni con el modo ventana. Es la pieza que hoy obliga a los mods a
"hackear" `ShowCursor` a mano y acaba con el cursor duplicado, pegado o con la cámara girando.

> **Estado: cerrada en partida el 2026-12-04** (núcleo validado el 2026-12-03,
> `gtasdk-2026-12-03_212024.log`, demo 0.7.3; matriz con las demos 0.7.4–0.7.6 en
> `gtasdk-2026-12-04_085631.log`, `_090606.log` y `_091608.log`). En el árbol: `Game.Mouse`,
> `Visible`/`Captured` con detours de `ShowCursor`/`SetCursor`, `UiMode` anidable con gate en
> `CPad::UpdateMouse` y el resto de la fachada. Confirmado en partida: cursor al instante y
> recentrado, look/disparo bloqueados, clics L/R/M y rueda, `ClipCursor` + liberación al perder
> foco y en el menú de pausa, anidado (**M**), 50 toggles (**Q**), cierre por `MissionScope`
> (**S**), Wasted/Busted con la demo reanudada (0.7.6), cargar partida, en coche y pantalla
> completa, incluida **X** durante una cutscene (arnés **F10** no bloqueante el 2026-12-04,
> `gtasdk-2026-12-04_204914.log`): no queda ningún pendiente abierto.

**Pendiente para retomar la Fase 3 (solo la matriz; el código ya está):**

1. **Ventana vs pantalla completa**: ✅ **validado en uso real el 2026-12-04**: con el modo ventana
   en el segundo monitor y en pantalla completa el cursor, el `+` de respaldo y el clip se
   comportan; `Alt+Tab` sigue liberando el clip.
2. **Menú de pausa** (`CMenuManager.MenuActive`) con `UiMode` abierto: ✅ **validado el 2026-12-04**
   (`gtasdk-2026-12-04_085631.log` y `_090606.log`): no pisa el cursor del front-end y el clip se
   libera y se reaplica al cerrar el menú.
3. **Anidado y ciclo de vida**: ✅ **validado el 2026-12-04** (`_090606.log`, `_091608.log`): dos
   scopes a la vez (profundidad 2 y vuelta a 0), `UiMode` cerrado por `MissionScope` y
   `Wasted`/`Busted` con reanudación de la demo.
4. **Guardar/cargar y salir**: ✅ cargar validado (`_090606.log`, 09:08:52) sin cursor fantasma;
   el AV al cerrar **con F7** era el de `SpawnVehicle` (§5.31), resuelto el 2026-12-04 con
   `CVehicle.Delete()` (`gtasdk-2026-12-04_214638.log`, cierre sin `crash-*`).
5. **Contextos**: ✅ a pie, en coche (look con ratón) y **durante una cutscene** (2026-12-04,
   `gtasdk-2026-12-04_204914.log`). El primer intento (`_113654.log`) no valía porque el tour
   bloqueaba el bucle y la X solo llegaba como evento; la demo **0.9.1** trae **F10** (cutscene
   no bloqueante) y **X** (`UiMode`): `UiMode: activo (cutscene=si, running=True, time=833 ms)`,
   cierre `Visible=False Captured=False` y `Cutscene.Clear()` sin AV.
6. **Estrés**: 50 toggles de `Visible`/`Captured` seguidos (contador de `ShowCursor` equilibrado) y
   `Alt+Tab`. El demo **0.7.4** trae **N** (con la UI abierta) para `Captured`; ✅ `Alt+Tab`,
   `ClipCursor` y la ráfaga de 50 (**Q**, `gtasdk-2026-12-04_090606.log`) validados el 2026-12-04.
7. **Botones X1/X2**: solo si el ratón de prueba los tiene; el estado sale de
   `CMouseControllerState.Bmx1/Bmx2` y del `GetAsyncKeyState` de `VK_XBUTTON1/2`.
8. **Delta en fullscreen exclusivo**: si el juego recentra el cursor cada frame, `Position` puede
   quedarse clavada; medir y, si pasa, acumular el delta crudo de `CPad::UpdateMouse`.

**Ayudas de la demo 0.7.6 para esta matriz (histórico):** **M** abría una segunda `UiMode`
anidada (profundidad 2), **Q** ejecutaba 50 toggles seguidos de `Visible`/`Captured` (cada
transición deja su línea en el log) y **S** abría una `UiMode` dentro de un `MissionScope` y
dejaba que el scope la cerrara. La demo seguía con **N** para `Captured` y **X** para el modo UI
normal, y desde 0.7.6 **sobrevivía a Wasted/Busted** (el bucle esperaba al respawn) para poder
repetir los pasos de coche y fullscreen sin reiniciar el juego. Esos tours se retiraron de
`VCGameplayDemo` en la 0.9.0: quedan en el historial de git y en §6.14 de
`docs/gameplay-implementacion.md`.

**Punto de partida (ya existe, no hay que envolver nada nuevo):**

| Pieza | Dónde | Datos |
|---|---|---|
| `CPad.GetPad(0)` | `ViceCity/CPad.cs` | 0x4AB060; `NewState`/`OldState` (CControllerState 0x2A) |
| `CPad.UpdatePads()` | idem | cdecl 0x4AB6C0 (una vez por frame) |
| `CPad.UpdateMouse()` | idem | cdecl 0x4AD820; escribe `PCTempMouseState` (CPad+0xC0) |
| `CPad.ClearMouseHistory()` | idem | cdecl 0x4ADB30 (evita el salto de cámara al entrar/salir) |
| `CPad.StopPadsShaking()` | idem | cdecl 0x4AB080 |
| Snapshots de teclado | idem | `TempKeyState` 0x864A00, `NewKeyState` 0x7D15A8, `OldKeyState` 0x7DDB88 |
| `CMouseControllerState` | `ViceCity/CMouseControllerState.cs` | 0x10: lmb/rmb/mmb/ruedas/bmx1/bmx2 + `X`/`Y` float (0x8/0xC) |
| `CMousePointerStateHelper` | `ViceCity/CMousePointerStateHelper.cs` | singleton **0xA10A4C**, `InvertV`/`InvertH`, `GetMouseSetUp` 0x4ADA20 |
| `CControllerConfigManager` | `ViceCity/CControllerConfigManager.cs` | singleton **0x9B491C** (0x158C), `MouseAssociated` 0x1588, `m_OldState` 0x4 / `m_NewState` 0x114 |
| `CMenuManager` | `ViceCity/CMenuManager.cs` | singleton 0x869630: `MenuActive`, `ShowMouse` (0x140), `MousePosX/Y` (0x12C/0x130) |
| Hooks | `Base/GameEvents.cs` | `Memory.HookEx` + trampoline y `HookSpec` con verificación de bytes; **nunca** llamar a la dirección enganchada desde el handler |
| Entrada de teclado del SDK | `Base/GameInput.cs` (`Game.Input`) | solo teclado: el ratón es lo nuevo |
| Overlay para dibujar cursor | `ViceCity/D3DOverlay.cs` (`D3D8Overlay.EndScene`) | opcional, si se quiere un cursor propio |
| Eventos | `GameEvents.GameProcess/Draw/DrawHud/RestartGame/ExitGame` | para refrescar estado y limpiar |

**Entregable de API (implementado; `GameMouse` es una instancia única como `GameInput`, así que se usa como `Game.Mouse`):**

```csharp
namespace GTABridge
{
    public enum MouseButton { Left, Right, Middle, WheelUp, WheelDown, X1, X2 }

    /// <summary>Ratón del sistema y del juego. Todo en el hilo del juego.</summary>
    public sealed class GameMouse      // instancia única: Game.Mouse
    {
        public bool Visible { get; set; }      // ShowCursor balanceado (contador propio)
        public bool Captured { get; set; }     // ClipCursor a la ventana + recentrado
        public CVector2D Position { get; }     // píxeles de ventana, no de mundo
        public CVector2D Delta { get; }        // movimiento de ESTE frame, sin escalar
        public bool IsDown(MouseButton button);
        public bool JustPressed(MouseButton button);
        public bool JustReleased(MouseButton button);
        public void ResetDelta();              // = CPad.ClearMouseHistory + delta 0
    }
}

namespace GTABridge.Gameplay
{
    /// <summary>Modo UI: suspende look/disparo y enseña el cursor mientras viva el scope.</summary>
    public sealed class UiMode : IDisposable
    {
        public static bool IsActive { get; }
        public static int Depth { get; }              // anidable
        public static UiMode Begin();
        public void Dispose();                        // restaura en orden inverso
    }
}
```

`Game.Mouse` va en `Base/` (como `Game.Input`: sirve sin `GTABridge.Gameplay`); `UiMode` en
`Gameplay/` porque es azúcar de ciclo de vida (y debe encajar con `MissionScope`, que también
necesita restaurar al cargar partida).

**Cómo suspender el look (el núcleo de la fase).** El juego recalcula el ratón una vez por frame en
`CPad::UpdateMouse` (0x4AD820), que escribe `PCTempMouseState` (CPad+0xC0) y de ahí sale el look y
el disparo. Opciones, en orden de preferencia (mídelas, no las mezcles):

1. **Hook en `CPad::UpdateMouse`** que, en modo UI, **no llama al original** y deja
   `PCTempMouseState` a cero (y `ClearMouseHistory` al entrar). El trampolín permite llamar al
   original cuando no hay UI. Ventaja: el juego no ve movimiento alguno. Riesgo: es un hook nuevo
   fuera de `GameEvents`; hay que añadir su `HookSpec` con bytes del prólogo y el mismo trato
   (fallo = se reporta y la función queda como "no disponible", nunca a medias).
2. **Hook en `CPad::UpdatePads`** (0x4AB6C0) y limpiar `NewState`/`PCTempMouseState` después del
   original. Más simple y un solo punto, pero se paga el cálculo del original y hay que acordarse de
   limpiar el estado *después* de la llamada, no antes.
3. **Sin hook**: poner `ControlsManager.MouseAssociated` a `false` mientras dura el modo UI.
   Barato y reversible, pero hay que verificar en partida si VC lo respeta con ratón real (puede
   afectar a los menús del juego). Si funciona, úsalo y deja el hook como plan B; si no, el hook.

**Cursor del sistema.** `ShowCursor` es un **contador por hilo**: nunca lo llames con `true`/`false`
a pelo. Lleva un contador estático (`_showCursorCount`) y una función pública única
(`Visible`) que lo mantenga ≥ 1 mientras el mod lo pida, y 0 al salir. Al entrar: `ClipCursor` a
la ventana (rect de cliente, vía `GetClientRect` + `ClientToScreen`), `SetCursorPos` al centro solo
si `Captured`, `ShowCursor(TRUE)` hasta que devuelva ≥ 0. Al salir: `ShowCursor(FALSE)` hasta que
devuelva < 0 (o restaurar el contador original), `ClipCursor(NULL)`, y **nunca** dejar el cursor
capturado si el juego se cierra o se carga partida (`ExitGame`/`RestartGame`). Todo con `Dispose`
idempotente: dos `Dispose()` no deben desbalancear el contador.

**Casos límite que hay que probar sí o sí (matriz de la Fase 3):**

- Ventana y pantalla completa; con y sin `III.VC.SA.WindowedMode.asi` (está en la carpeta del
  juego: es el caso realista y el que más se rompe).
- Menú de pausa del juego abierto (`CMenuManager.MenuActive`): el mod **no** debe pisar el cursor
  del front-end ni el `ShowMouse` del juego.
- `UiMode` anidado (dos mods a la vez, o un menú dentro de otro) y `UiMode` abierto cuando el
  script/misión termina: el `Dispose` de `MissionScope` debe restaurar.
- Wasted/Busted, guardar y cargar partida, salir del juego: sin cursor fantasma, sin cámara
  bloqueada, sin AV.
- En coche (look con ratón) y a pie; y durante una cutscene.
- Alternar `Visible`/`Captured` muy rápido (50 veces seguidas) y con `Alt+Tab`: el contador no se
  desbalancea.

**Plan por pasos (cada uno compila y se prueba antes del siguiente):**

1. `Base/GameMouse.cs`: estado de botones/posición/delta leyendo `CMousePointerStateHelper.GetMouseSetUp`
   (0x4ADA20) y `CPad.GetPad(0)`. Solo lectura, sin hooks. Test offline de la parte pura
   (normalización de delta, botones) y `Report` en el smoke.
2. `Visible`/`Captured` con el contador de `ShowCursor`, `ClipCursor` y `SetCursorPos`. Restauración
   en `ExitGame`/`RestartGame`. Probar el cursor parpadeando y en ventana/pantalla completa.
3. `UiMode` anidable + el gate del look (hook `UpdateMouse` o la opción 3, con la que valides).
   `ResetDelta`/`ClearMouseHistory` al entrar y salir.
4. Integración: `MissionScope` desactiva `UiMode` al limpiar; `UiMode` no hace nada si el juego no
   está en partida (`Game.IsPlaying`), igual que el resto de la fachada.
5. Demo y smoke: tecla libre **X** en `VCGameplayDemo` (las ocupadas están abajo) → alterna
   `UiMode`, pinta con `Text.Print` la posición, los botones pulsados y el delta; con el cursor
   visible, mover el ratón **no** debe girar la cámara ni disparar. En `GTABridge.Smoke` añade un
   `Check` de solo lectura (`Mouse.Position` dentro de la pantalla, `Visible` ida y vuelta).
6. Docs: `docs/fachada-game.md` (sección `Game.Mouse`), `docs/arquitectura.md` (el hook nuevo),
   `docs/gameplay-implementacion.md` (bitácora de la fase), `CHANGELOG`, `PLAN.md` §2.3 y
   `docs/web/api.json` regenerado.

**Criterio de cierre (regla 12: en partida, no solo compilando):**

- [x] `Mouse.Visible`/`Captured` conmutan al instante, sin el retardo de `ShowCursor` y sin
      desbalancear el contador (50 toggles + `Alt+Tab`). ✅ 2026-12-04: `Alt+Tab` y la ráfaga de 50
      (**Q**, `gtasdk-2026-12-04_090606.log`, termina en `Visible=True Captured=False`).
- [x] Con `UiMode` activo, mover el ratón no mueve la cámara ni dispara; al salir, el look vuelve
      sin salto (gracias a `ClearMouseHistory`). Validado el 2026-12-03.
- [x] Matriz de la lista anterior sin AV, sin cursor fantasma y sin cursor capturado al salir.
      ✅ `Captured`, menú de pausa, `Alt+Tab`, anidado (**M**), cierre por `MissionScope` (**S**),
      Wasted con reanudación, cargar partida, en coche y pantalla completa (2026-12-04,
      `_090606.log` y `_091608.log`; fullscreen confirmado en uso real; **X en cutscene** el
      2026-12-04 con `gtasdk-2026-12-04_204914.log`). *(Aparte, aparcado: con el menú de
      pausa el motor acumula brillos a FPS alto; el render 2D/3D y las luces del SDK no se ejecutan
      en pausa, ver §6.13 de `docs/gameplay-implementacion.md`. No es de `Game.Mouse`/`UiMode`.)*
- [x] Build `-warnaserror`, tests y `--check` limpios; `--check` **no** se toca (el ratón no entra
      en el catálogo Sanny).
- [x] Demo (teclas **X**/**N**) y smoke con evidencia en el log; documentación y `api.json` al día.

**Trampas que ya conocemos y aplican aquí:** hooks en campo estático (EasyHook los suelta desde el
finalizer) y trampolín para no recursar; nada de `Span<T>`; nada de hilos propios; nada de
`Marshal` de `string` que el juego guarde; validar punteros antes de tocar memoria del juego; y si
el prólogo de la función no coincide con el build, **no** instalar el hook y reportarlo
(`PluginEventsManager.Report`), como ya hace `GameEvents`.

**Teclas ocupadas hoy** (para no repetir el lío de la `L`): `F9 F10 Y X U`
(GameplayDemo, ejemplo mínimo **F9**, cutscene **F10**, ciclo de vida **Y**, UI **X**, salir **U**),
`J K L O` (VehicleSpawner), `F1 F2 F3 F8 Insert Delete` (VCTest), `F4 F12 H`
(Trainer), `F6` y `Shift+F6` (GameDemo), `F7` (Smoke). **A/W/S son movimiento**, y `C`
(agacharse), `V` (cámara), `F`/`Enter` (vehículo) y `H` (bocina) también son del juego: para
pruebas nuevas usa **F5/F9/F10/F11** o **E/I/Z**, nunca WASD. Los tours **X**/**N**/**M**/**Q**/**S**
de la Fase 3 y **E**/**A**/**W** de la Fase 2 se retiraron de la demo en la 0.9.0; el histórico
está en §6.14 de `docs/gameplay-implementacion.md` y en git.

### 2.4 Fase 4 — cierre y experiencia de modder

- **Smoke por familia y estado `Verified` por comando: ✅ cerrado en partida el 2026-12-05**
  (`gtasdk-2026-12-05_133726.log`, `SMOKE OK` sin AV). `spec/verified.json` guarda la evidencia
  (**90 comandos** con log); `coverage.json` publica `typed.commands`
  (`Generated`/`Ported`/`Verified`, por clase y con la lista `VerifiedCommands`);
  `docs/comandos-vc.md` añade `Estado` por opcode. `GTABridge.Smoke.CheckFamilies`
  crea/lee/modifica/borra las familias con entidad dentro de un `MissionScope` y cierra con 7
  entidades y 0 modelos. Los seis candidatos nuevos (`SET_CHAR_HEALTH`, `PRINT`,
  `GET_OBJECT_HEADING`, `SET_OBJECT_HEADING`, `DISPLAY_ONSCREEN_TIMER`, `CLEAR_ONSCREEN_TIMER`)
  ya están en el registro. Detalle en §6.17 de la bitácora.
- Web "Empezar" con `Script`/`Ped.Create`/`Streaming`; página de comandos buscable; guía de
  migración **Sanny → GTABridge**; plantilla `dotnet new` actualizada; ejemplo `.cs` suelto.
- **Plantilla `dotnet new` + ejemplo `.cs` suelto: ✅ cerrado en partida el 2026-12-05**
  (`gtasdk-2026-12-05_120344.log`, §6.16 de la bitácora). La pasada destapó y cerró dos fallos
  reales (carga en caliente y reloj de juego que retrocede al cargar partida, §5.34).
- **Guía de migración Sanny → GTABridge: ✅ cerrada el 2026-12-05.** Página
  `docs/web/content/guia-migracion.js` (`#/guia-migracion`): tabla de equivalencias, ejemplos
  Sanny/C# lado a lado y las trampas de zonas (`NavZoneKey`), `ScriptString`, streaming
  explícito y reloj de `Wait.Ms` al cargar partida. Los ejemplos C# compilan contra el SDK fuera
  del juego. La **pasada en partida** del smoke por familia cerró el estado `Verified` por comando
  el 2026-12-05 (`gtasdk-2026-12-05_133726.log`, §6.17 de la bitácora).
- **Modelos tipados en todo lo público**: `Ped.Create(Model.Male01, pos)`, no `"male01"` (§2.7.1).
- **Ciclo de vida explícito por entidad**: `Delete` inmediato vs `MarkAsNoLongerNeeded` (§2.7.2). ✅
  **Cerrado en partida el 2026-12-04** (`CleanupMode` + `Keep`, demo 0.9.5, tecla **Y**).
- **Web y presupuesto de rendimiento: ✅ cerrados offline el 2026-12-05.** `api.json` regenerado
  (446 tipos), quickstart/plantilla alineados con `dotnet` y la plantilla `dotnet new`, tutorial y
  ejemplos con `Game`/`Gameplay`/`MissionScope` y las teclas vivas. El smoke imprime el presupuesto
  de **64 KB/frame** (configurable con `GTABRIDGE_SMOKE_MAX_ALLOC_KB`) junto a la medida y documenta la
  referencia de **3.176 B/frame**; se mantiene la evidencia en partida
  `gtasdk-2026-12-05_133726.log` (238 B/frame).
- **Cobertura Sanny verificada de forma independiente: ✅ 2026-12-05.**
  `tools/CommandGen/verify-coverage.ps1` cruza `natives.json` (1.436), la tabla publicada, los 637
  `[Sanny]` y las 173 firmas curadas por reflexión: **810/810** en alcance, **608 sin clase** fuera
  (redundantes con C#), **18 excluidos** (`Credits`/`Math`) y **0 opcodes `>= 0A00`** (las
  extensiones de CLEO Redux no se importan). Sin huecos.
- **Onboarding offline: ✅ cerrado el 2026-12-05.** La plantilla añade `artifacts\` como fuente
  adicional solo si la carpeta existe (parámetro `Artifacts`, por defecto `..\artifacts`, sin
  `nuget.config`) y el flujo completo está en
  `docs/build.md` §7–§8, quickstart, plantilla, tutorial, `README` y los README de los paquetes.
  Validado con caché NuGet vacía y hive de plantillas aislado, dentro y fuera del repo, con 0 errores
  de restore/build. El tutorial ya crea el ped en `Player.Local.Position`.
- **Identidad y renombre: ✅ cerrado el 2026-12-05.** El proyecto pasa de GTASDK.NET a **GTABridge**
  con namespace, assembly, paquetes, plantilla, carpeta, loader y variables propios; LICENSE con
  copyright compartido, `THIRD-PARTY.md`, README y banner locales, créditos y metadatos de NuGet.
  Rompe los mods pre-1.0 (decisión consciente antes de publicar).
- **Criterio:** un junior escribe, solo con la documentación, un script de 30 líneas que crea un ped
  con arma, un blip y un texto, y lo limpia, en **< 15 minutos**. **Se hará desde el paquete
  publicado en nuget.org**, para que la prueba se pueda hacer en cualquier ordenador y no solo en
  este repo; el onboarding offline ya no bloquea (§6.2 de [`TASKS.md`](TASKS.md)).

Parte de la documentación de la Fase 4 puede hacerse en paralelo con la Fase 2.

### 2.5 Orden de ejecución

```
Fase 0 (catálogo) ✅
  └─► Fase 1 (828/828 comandos con clase) ✅
        ├─► Fase 3 (Mouse/UI) ✅ 2026-12-04 ─┐
        └─► Fase 2 (CLEO + cutscenes) ✅ 2026-12-04 ┴─► Fase 4 (cierre y experiencia de modder)
```

- La Fase 1 era el salto grande y ya está: el SDK pasó de un catálogo curado de ~300 comandos a
  Sanny Builder tipado (828/828 comandos con clase).
- La **Fase 3 (ratón/UI) cerró en partida el 2026-12-04** (§2.3) con un único pendiente sin
  bloquear (cutscene), y la **Fase 2 (CLEO + cutscenes)** cerró también el 2026-12-04 (§2.2).
  Queda la **Fase 4**.
- La verificación no es una fase al final: cada comando se marca `Verified` en su propia pasada.

### 2.6 Pendientes abiertos (2026-12-04)

> **Prioridad (2026-12-04):** los puntos **1–3** ya están **cerrados en partida**, igual que el
> ciclo de vida explícito de §2.7.2 (`CleanupMode`/`Keep`, demo 0.9.5), así que el gate de §2.7
> queda abierto. Solo `ObjectPath.Start`/`SetSpeed`/`SetPosition` siguen sin
> ejercitar (necesitan una ruta grabada por una misión); no bloquean nada. Los puntos 4–5 son
> una decisión y una investigación de binario, y pueden ir en paralelo. Nada se marca `Verified`
> sin el log que lo demuestre (regla 12).

Cerradas la Fase 2 y la demo 0.9.0 en partida (`gtasdk-2026-12-04_115417.log`). Lo que queda,
sin bloquear:

1. ✅ **Fase 3 — X durante una cutscene** (cerrado el 2026-12-04). Demo **0.9.1**: **F10** carga
   `tax_1` sin bloquear el bucle y **X** abre `UiMode`. Evidencia en
   `gtasdk-2026-12-04_204914.log`: `UiMode: activo (cutscene=si, running=True, time=833 ms)`,
   cierre `Visible=False Captured=False` y `Cutscene.Clear()` sin AV.
2. ✅ **Fase 2 — comandos nuevos sin ejercitar** (cerrado el 2026-12-04 con la demo 0.9.3).
   `gtasdk-2026-12-04_231138.log`: precarga de los 4 modelos de la escena y
   `LoadUncompressedAnim` antes de `Cutscene.Load(tax_1)`; grupo con 4 jerarquías
   (`cdrivra`/`cdrivrb`/`CSdoris`/`CSplay`); `DisableShadows`, `SetOffset`, `SetAnimToLoop`,
   `CutsceneObject.Create/SetAnim`, `AttachToBone`, `AttachToComponent`, `AttachToVehicle`,
   `Start`, `CreateDustEffectForHeli` y `Debugger.Enable/Line/Disable` sin AV; **X** dentro de
   la cutscene y `Cutscene.Clear()`. El primer `AttachToComponent` usó `"torso"` a propósito:
   salió como `GameplayException` con la lista real de componentes (guard de §5.33) en vez de la
   AV de `0x00406599`; `"R Hand"` adjuntó sin error. Quedan `Generated` solo
   `ObjectPath.Start`/`SetSpeed`/`SetPosition` (necesitan una ruta grabada por una misión).
3. ✅ **Smoke `CheckPhase2`** (cerrado el 2026-12-04). Pasadas con **F7**: demo 0.9.0 en
   `gtasdk-2026-12-04_204602.log` (`SMOKE OK`, `214.2 B/frame`) y demo 0.9.1 en
   `gtasdk-2026-12-04_205439.log` (`SMOKE OK`, `238.0 B/frame`, 0 fallos). Lecturas de
   `Cutscene`, `Camera.IsWidescreen`, `Streaming.GetNameOfVehicleModel`,
   `Weapon.GetModel/GetTypeForModel`, `World.CurrentWeather` y `World.Random*InSphere` sin AV.
   El AV al cerrar después era el de `Game.SpawnVehicle` (§5.31), resuelto con
   `CVehicle.Delete()` el 2026-12-04 (`gtasdk-2026-12-04_214638.log`, sin `crash-*`).
4. **Despliegue de los otros ejemplos.** `VCGameplayDemo` ya no molesta, pero el juego sigue
   cargando `VCTest`, `VCTrainer`, `VCGameDemo` y `VCVehicleSpawner`. Decidir si se quedan en
   el `Deploy` por defecto o se sacan a `_disabled_plugins_`/un perfil de pruebas; sus teclas
   (`F8`, `F12`/`F4`/`H`, `F6`, `J/K/L/O`) no chocan con WASD, pero **H** es la bocina.
5. **`GameRules.HasSaveGameFinished`** (`03D9`): sigue devolviendo `True` en partida nueva;
   confirmar qué global lee antes de documentarlo (§2.1).
6. **Fase 4** (cierre y experiencia de modder): es el siguiente bloque de trabajo, no un bug.

### 2.7 Dos ideas clave para la paridad de comandos (2026-12-04)

> **Gate:** no se empieza esta sección hasta cerrar en partida §2.6.1–§2.6.3. Primero se confirma
> lo que ya existe; después se construye encima.

Acordadas al cerrar la Fase 2. No son bugs: son requisitos de **ergonomía** e **inmersión** que
deben entrar en la Fase 4 (y en la guía de migración) antes de darla por cerrada.

**2.7.1 Enums de modelo como parámetro de primera clase.** ✅ **Cerrado en partida el 2026-12-05**
(`gtasdk-2026-12-05_102635.log`, demo 0.9.5). La forma natural es
`Ped.Create(Model.Male01, pos)`, no `Ped.Create("male01", pos)`.

- Ya existe la base: `Model` es un `readonly struct` con conversión implícita desde `string`/`int`,
  propiedades generadas desde el `.ide` (`Model.Male01`, `Model.Infernus`, …) y los wrappers
  generados aceptan `Model` (`Ped.Create(PedType, Model, …)`, `create_car`, …). Además, el
  generador ya normaliza a **PascalCase** (`male01` → `Male01`); un `Model.MALE01` literal
  requeriría un alias generado en mayúsculas para quien viene de Sanny (`#MALE01`), decisión
  aparte.
- Quedó hecho: **la documentación, la plantilla, la demo y la guía usan siempre la forma
  tipada**, y ningún ejemplo público enseña un modelo como `string` suelto. La demo pasó a
  `Model.*`, el smoke llama a `Game.SpawnVehicle(Model.Infernus)` y la plantilla convierte el
  nombre del `.json` con `Model.TryFind`.
- Criterio de cierre: `grep` de ejemplos y docs sin `Create("nombre"`; la demo usa `Model.*`; la
  guía abre con la comparación `#MALE01` → `Model.Male01`. La correspondencia con Sanny se
  resolverá en la guía de migración de §2.7.1; **no** se generan alias `Model.MALE01`.

**2.7.2 Ciclo de vida explícito por entidad.** ✅ **Cerrado en partida el 2026-12-04**
(`gtasdk-2026-12-04_232221.log` con **K** y `gtasdk-2026-12-04_233349.log` con **Y**, demo 0.9.5).
`MissionScope` ya no borra
siempre: `MissionScope.Begin(name, CleanupMode)` acepta `Delete` (defecto) o
`MarkAsNoLongerNeeded` (`MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED`, `01C2`–`01C4`), y
`Keep(ped/car/objeto)` fuerza el segundo para una entidad concreta. Los modelos ya usaban
`MARK_MODEL_AS_NO_LONGER_NEEDED` (`0249`); blips, esferas, pickups y fuegos se borran siempre
porque no tienen opcode de «no necesario».

- La prueba en partida abrió tres scopes con coche, ped y objeto cada uno (`Delete`, `Mark` y
  `Delete` + `Keep`) y leyó `Exists` justo al cerrar. Cinco pasadas dieron siempre
  `delete=False/False/False; mark=True/True/True; keep=True/True/True`, sin AV. La demo limpia
  después los supervivientes. Detalle en §6.15 de `docs/gameplay-implementacion.md`.
- La primera pasada usó **K**, que chocaba con `VCVehicleSpawner`; la demo **0.9.5** movió la
  prueba a **Y**. La pasada final (`gtasdk-2026-12-04_233349.log`) ya no muestra el aviso de
  conflicto y las cinco pulsaciones dieron el mismo resultado.
- Criterio de cierre cumplido: lo marcado sigue vivo al cerrar el scope, lo `Delete` desaparece en
  el frame siguiente y no queda handle colgante. El despawn por distancia lo gestiona el juego.

### 2.8 Fase 5 — GTABridge Studio (2026-12-05)

**Objetivo:** que un modder pueda crear, listar, compilar, desplegar y lanzar sus plugins sin
escribir comandos, eligiendo la **versión del paquete**, sin perder el camino CLI. Plan completo,
arquitectura y flujos en [`docs/studio.md`](docs/studio.md); checklist en [`TASKS.md`](TASKS.md)
§7.3.

- **Qué es:** aplicación WinForms (`net8.0-windows`, framework-dependent con
  `RollForward=LatestMajor`) en `tools/Studio/`, con `Core` net8 testeable, UI fina y tests xUnit.
  Fuera de `GTABridge.Managed.slnf`, como `tools/Generator`.
- **Decisiones cerradas:** GTA III y San Andreas **deshabilitados** en el combo (siguen congelados);
  distribución **solo zip en el release**; la GUI **parchea** la versión del `.csproj` (la plantilla
  no cambia); versionado **independiente** (`0.1.0` en P0, `0.2.0` en P1 y `0.2.1` para el arreglo
  de *Añadir existente*); UI en español.
- **P0:** asistente (nombre, autor, carpeta, juego, versión), lista de proyectos con
  compilar/desplegar/jugar, panel de salida, elevación UAC con reanudación, cierre del juego antes de
  desplegar, verificación de la versión resuelta y limpieza de la caché HTTP de NuGet si no coincide.
- **Criterio de cierre:** desde un juego sin artefactos del SDK, plantilla desinstalada y caché vacía,
  Studio crea y despliega `MiPlugin` con 1.0.1 y el juego arranca con `hooks: 11` y `loaded MiPlugin`;
  al reabrir Studio el proyecto sigue en la lista; la creación por CLI no cambia.
- **P1 (0.2.0):** pestaña «Juego» (plugins `*.net.dll` y activar/desactivar con `.disabled`),
  tail del log con `ERROR`/AV y resumen de la última partida, *Dev loop* (`dev.ps1` en consola) y
  *Cambiar versión* de un proyecto (parcheo + restore + verificación + rollback).
- **Fuera de P1:** página web `#/studio`, comprobación de actualizaciones y galería de ejemplos
  (P2).
- **Estado (2026-12-05):** **P0 y P1 implementados**. P0 verificado en partida desde una instalación
  limpia (`version 1.0.1`, `hooks: 11`, `loaded Demo`/`MiPlugin`, ped/blip y limpieza de
  `MissionScope`); P1 verificado en la GUI con un proyecto temporal (toggle de `test.net.dll`,
  línea `ERROR`/`0xC0000005` en el tail, marcador de `dev.ps1` y `1.0.1 -> 1.* -> 1.0.1`). La
  **0.2.1** corrige el `ObjectDisposedException` de *Añadir existente* (menú liberado en `Closed`) y
  se verificó añadiendo un `.csproj` real desde el diálogo. 118 tests y
  `GTABridge.Studio-0.2.1.zip`; CI verde (P0 `47577504123`, P1 `47582504934`, 0.2.1 `47584302861`).
  Queda P2.
- **Documentación de la capa fácil (2026-12-06):** `docs/comandos-gameplay.md` y `#/ref-comandos`
  explican `Ped`/`Car`/`Player`/`World`/`Text`/`Hud`/`Streaming` y el resto (modelo, reglas y
  comandos de uso real), con una introducción de tres o cuatro frases por clase.
  `tools/CommandGen/data/descriptions.json` añade resumen/parámetros/retorno en español a **los 637**
  wrappers generados, con **tres o cuatro frases** por comando, así que IntelliSense y la API dejan
  de mostrar solo «Sanny X». La web estrena portada de presentación (`#/home`, la URL sin hash ya no
  cae en una clase) y un tema propio de «manual de taller»: pizarra azul-verdosa, texto hueso, acento
  ámbar, cajas planas y títulos en Newsreader con texto en IBM Plex Sans y código en IBM Plex Mono
  (las tres autoalojadas para seguir funcionando offline).
  `examples/PluginModular/` (tres `.cs`, `Newtonsoft.Json` y menú con `UiMode`) sigue en CI como
  ejemplo interno, sin página propia en la web. CI verde: run `47658046414`.
- **Composición del release (2026-12-06):** `release.ps1` adjunta siempre Studio, `GTABridgeLoader.asi`
  suelto y el zip `GTABridge.VC-<versión>.zip` con `GTABridgeLoader.asi` + `GTABridge/` (runtime,
  README y licencias). **Cero mods de fábrica.** `-Update -Publish` reemplaza los assets de un
  release ya publicado; v1.0.1 corregido en sitio. Los mods de prueba y `examples/` salieron de la
  web y de las guías públicas.
- **No cambia el alcance del SDK:** VC 1.0 EN; III/SA congelados; el loader no se toca.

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
- No se integra ImGui ni un toolkit de UI: la Fase 3 da **cursor y ratón**; el mod dibuja lo suyo
  con `Text`/`Game.Hud` o el overlay D3D8 (ver §2.3).
- No enums de IDs de modelo (`Model` resuelve por nombre) ni enum de `SfxMission` (son strings).
- No duplicar `PedType`, `Weather`, `PickupType`, `GarageType` ni `BlipColor`.
- No copiar el texto del GXT (solo las claves).
- No fallback silencioso a `0`.
- No se portan los **608** comandos SCM sin clase: C# ya tiene `if`, `while`, variables y `Math`.

---

## 5. Publicación, versionado y soporte

- **Repo público** (decisión 2026-12-05): el código se publica con licencia MIT, como el proyecto
  original, para que la gente lo lea, lo use y le dé estrellas. La puerta de calidad se mantiene
  antes de **cada release**: build desde clon limpio, cero rutas de máquina, tests + CI verdes,
  release instalable, documentación de usuario, `CHANGELOG`, canal de reporte, compatibilidad
  declarada y estado de soporte explícito. El proyecto sigue **cerrado a contribuciones** (sin
  `CONTRIBUTING.md` ni PRs): Issues, Discussions y el Discord propio son el canal de bugs y dudas.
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
| Bitácora de `GTABridge.Gameplay` (retos, planos y validaciones) | [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) |
| Los 1.436 nativos con opcode, Sanny, clase y argumentos | [`docs/comandos-vc.md`](docs/comandos-vc.md) |
| Enums, armas, zonas y claves GXT | [`docs/catalogos-vc.md`](docs/catalogos-vc.md) |
| Estado del catálogo tipado y del catalogo curado | [`docs/coverage.json`](docs/coverage.json) |
| Método de verificación contra `gta-vc.exe` | [`docs/verificacion.md`](docs/verificacion.md) |
| Compatibilidad (builds, Windows, ASI, Windowed Mode, .NET) | [`docs/compatibilidad.md`](docs/compatibilidad.md) |
| Instalar y compilar (incluido el loader C++/CLI) | [`docs/instalacion.md`](docs/instalacion.md), [`docs/build.md`](docs/build.md) |
| Fachada `Game` para mods nuevos | [`docs/fachada-game.md`](docs/fachada-game.md) |
| Herramientas de desarrollo internas (tests, smoke, generadores) | [`docs/herramientas.md`](docs/herramientas.md) |
| Depurar un plugin (attach, breakpoints, AV nativa, minidump) | [`docs/depuracion.md`](docs/depuracion.md) |
| Overlay Direct3D 8 | [`docs/D3D8Overlay.md`](docs/D3D8Overlay.md) |
| Qué adjuntar al reportar un bug | [`docs/reportar-bug.md`](docs/reportar-bug.md) |
| Referencia API navegable (GitHub Pages) | [`docs/web/`](docs/web/) |
| Historial de cambios | [`CHANGELOG.md`](CHANGELOG.md) |
