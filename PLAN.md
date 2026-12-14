# GTABridge — Plan

> **North star:** writing a Vice City mod should feel like **CLEO Redux**, but in typed C# and
> with the names, classes and opcodes of **Sanny Builder**.
>
> **Scope:** GTA Vice City **1.0 EN** · .NET Framework **4.8 / x86** · C# **7.3**. GTA III and San
> Andreas remain frozen.
>
> **Rule:** a phase is closed **in-game**, not just by compiling (rule 12 of `AGENTS.md`).
>
> **Status (2026-12-05):** the SDK and its environment are **closed** (modernization phases 0–8 and
> full VC 1.0 EN coverage, both validated in-game). `GTABridge.Gameplay` has phases
> **0–2 closed in-game** and **Phase 3** as well. Of the **typed catalog**, **Phase 0 and
> Phase 1 are closed in-game** (`gtasdk-2026-12-03_194603.log` and
> `gtasdk-2026-12-03_195516.log`, demo 0.7.1): 38 Sanny classes → 36 types, **810/828**
> commands (637 wrappers + 173 `CoveredBy`) and 18 excluded with a reason, with the 14 families
> exercised on foot and with a car.
>
> **Next (2026-12-14):** **Phases 9, 10 and 11 are closed in game**; Phase 11 includes 11.1
> console, 11.2 camera FOV/aim, 11.3 save title, 11.4 generic combat helpers and 11.5 the
> experimental drive-by/CarTurret probe (`mimenu test 11.1-console`, `11.2-camera-fov-aim`,
> `11.3-save-title`, `11.4-combat` and `11.5-driveby-turret: PASS`). The 11.5 probe plugin lives
> outside the SDK repository and release; only the generic helpers ship (SDK 1.6.0, 351 tests).
> The remaining backlog is publication and maintenance (`TASKS.md` §5). The detailed backlog,
> with completed work struck through and the current phase between the closed and the future
> ones, is in [`TASKS.md`](TASKS.md).
> The **Sanny → GTABridge migration guide** was published on 2026-12-05
> (`docs/web/content/guia-migracion.js`, `#/guia-migracion`). The **per-command `Verified` status**
> and the **per-family smoke** were **closed in-game on 2026-12-05**
> (`gtasdk-2026-12-05_133726.log`): **90 commands** with a log in `spec/verified.json`,
> `typed.commands` in `coverage.json` and `CheckFamilies` creating/reading/modifying/deleting the
> families with an entity inside a `MissionScope`. **Phase 2 (CLEO + cutscenes)**
> closed in-game on 2026-12-04 (`gtasdk-2026-12-04_113654.log`, demo 0.8.1, keys
> **E**/**A**/**W**); afterwards `VCGameplayDemo` was reduced to a **minimal example** (0.9.0,
> **F9**/**U**, validated in-game with `gtasdk-2026-12-04_115417.log`). On 2026-12-04
> **X during a cutscene** and the **`CheckPhase2` smoke** were also closed (demo 0.9.1,
> `gtasdk-2026-12-04_204914.log` and `_204602.log`). Demo 0.9.3 closed the rest of Phase 2
> that was still unexercised (`gtasdk-2026-12-04_231138.log`): model preloading, `Load/Start/
> Clear`, `SetAnim`, `AttachToBone/Component/Vehicle`, heli dust and `Debugger`, without an AV; an
> invalid component name now throws `GameplayException` with the real list (§5.33 of
> `docs/gameplay-implementacion.md`) instead of the AV at `0x00406599`. What remains —the decision
> on the other example mods and `HasSaveGameFinished`— is in **§2.6**.

---

## 1. What is done

### 1.1 SDK, build and environment (modernization phases 0–8, closed)

| Block | Status |
|---|---|
| SDK runtime | C++/CLI loader (`DllMain` → thread → `GTABridge.Main.Init`), `PluginsLoader` (`*.net.dll`, `*.cs`, `*.vb`), hooks, `GameTicking`, `GameEvents`, `Diagnostics` with file logging, breadcrumbs and minidump |
| Build | SDK-style (`Microsoft.NET.Sdk`), net48/x86/C# 7.3, `GTABridge.Managed.slnf`, `Deploy` target with a single variable (`GameFolder`), CI with `-warnaserror`, tests, `Generated/` and catalog up to date, NuGet packages |
| Distribution | `GTABridge.VC` package + `dotnet new gtabridge-plugin` template, `pack.ps1` / `release.ps1` (tests + zip + tag + release draft) |
| Modder experience (Phase 8) | `dev.ps1` (watch, build, deploy and relaunch), `[Id]` prefix in the log, `Diagnostics.Once`, real shutdown of `IPlugin`, declared `Hotkeys` with conflict warnings, guided smoke with save/load, `Game.SpawnVehicle`, `Game.Hud`, `LogOverlay` and the new template |
| Tests | 160 xUnit cases outside the game; `-warnaserror` build and `dotnet run --project tools\CommandGen -- --check` clean |
| Performance | **3,176 B/frame** with 6 plugins loaded (gate: < 64 KB/frame) |

Rejected by decision, with a documented reason: real assembly hot-reload (without an isolated
`AppDomain` an assembly cannot be unloaded; `dev.ps1` is used instead), unhooking hooks in `ExitGame`
(the process is already terminating) and replacing `EasyHook` (no measured failure).

### 1.2 Vice City coverage

- **199 plugin-sdk headers**, blocks 1–18, with the real layout and methods that call the binary.
  Validated in-game with the smoke and the example mods.
- Offset, size and address tables (ground truth) in
  [`docs/cobertura-vc.md`](docs/cobertura-vc.md).
- Only the VC 1.0 EN build (`3,088,896` bytes, PE checksum `0x2F4042`); any other executable installs
  neither hooks nor plugins.

### 1.3 `GTABridge.Gameplay` (command and script layer)

Phases **0, 1 and 2 closed in-game**:

- Runtime: `ScriptCall`, `Script`/`Wait`/scheduler, handles with `Exists`, `GameplayException`,
  thread guard, `MissionScope` with automatic per-script cleanup.
- Curated catalog: `Streaming`, `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`, `Pickup`,
  `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Pad`, `Mission`, `Roads`,
  `Zone`, `Gang`, `Garage`, `Phone`, `Txd`, `Restart` and special vehicles
  (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`).
- Validated with `VCGameplayDemo` (keys **T/G/R/B/V/U** and those of the typed catalog; that was the
  harness until demo 0.8.1, today reduced to a minimal **F9**/**U** example); the boat was
  fixed by detecting water with the real table (`CWaterLevel`).
- Logbook, blueprints and pitfalls: [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md).
- **Closed (2026-12-14):** **Phase 9** (world query and population) and **Phase 10** (easy-layer
  completeness) closed the gap between "I have a handle" and "give me the population":
  enumeration, identity, spawn control, persistence, readable state and typed values. Details in
  §2.9 and §2.10.

### 1.4 Typed catalog (Sanny Builder)

**Phase 0 — closed in-game** (`gtasdk-2026-12-03_170944.log`, demo 0.6.0, key **P**):

- `tools/CommandGen` (net8, outside the `.slnf`): `--refresh-data`, `--generate`, `--check`,
  `--self-test`; snapshots of models, zones and GXT keys.
- `NativeTable.g.cs` with the **1,436** natives and `Native.Call/Check/Run/Get<T>` as an escape hatch
  (it rejects `Unsupported`/`Branch`/`Segment`/`Nop` before touching the engine).
- **46 enums** generated (857 members) + aliases in the existing ones; `Model`, `WeaponModel`,
  `ObjectModel`, `ZoneKey`, `NavZoneKey`, `GxtKey`.
- Data catalogs: **126** peds + **107** vehicles + **37** weapons + **317** common objects,
  **44** zones from `info.zon` + **12** from `navig.zon`, **2,449** GXT keys.
- `docs/comandos-vc.md`, `docs/catalogos-vc.md` and `docs/coverage.json` generated.

**Phase 1 — `Ped`/`Text` pilot `Verified` in-game** (`gtasdk-2026-12-03_181903.log`, demo 0.6.1,
key **F**, three passes without an AV):

- **189 wrappers** (`Ped`/Sanny class `Char`: 158; `Text`: 31) with `[Sanny]`, `ClassName`, types,
  parameter names, conditions as `bool`/property, `CVector` for three floats and
  constructors that return the handle.
- **42 `CoveredBy`** (40 from `Char`, 2 from `Text`): the generator does not duplicate what the
  curated catalog already covers.
- `Verified` for what the demo exercises (`Ped.Create`, `GetCoordinates`, `GetOffsetInWorldCoords`,
  `GetHealth`, `DoesExist`, `IsInCar`, `IsInZone`, `SetIdle`,
  `Text.UseCommands`/`Display`/`DisplayWithNumber`/`ClearPrints`); the rest remain `Generated`.
- Pilot coverage: **305/1,436** opcodes (21.2%), **293/828** with a class (35.4%),
  **35/279** conditions (12.5%).

**Phase 1 — full class catalog (closed in-game, 2026-12-03)** — details in §6.12 of
`docs/gameplay-implementacion.md`:

- **38 Sanny classes → 36 C# types** in `TypedCommandTypes` (`Audio`+`Sound` → `Audio`,
  `Weather` → `World`, `Path` → `Roads`, `Shortcut` → `TaxiShortcut`, `Game` → `GameRules`).
  `CuratedCommandCoverage` goes from 42 to **172** entries (real signature collisions with the
  curated catalog, not eyeballed duplicates).
- **637 generated wrappers** + **173 `CoveredBy` = 810/828** commands with a class (98%);
  **56%** of the 1,436 natives. **18** commands remain **deliberately excluded** and published in
  `coverage.json` (`typed.excluded`) with their reason: `Math` (15, they are macros over script
  variables) and `Credits` (3, they play the credits and leave the script blocked). The cutscene
  classes and `ObjectPath` already have wrappers (Phase 2). The remaining 608 natives do not
  have a class in Sanny (451 `unsupported`, 3 `branch`, 154 without a class) and are only reachable
  through `Native`.
- Emitter: multiple outputs as `out` (`Car.GetColors` 2, `Player.GetWheelieStats` 6,
  `Pad.GetPositionOfAnalogueSticks` 4), `Create` with a `ModelNotLoaded` guard and
  `MissionScope.Track`, `SfxMission` → `ScriptString`, `Index`/`Handle` receiver per class,
  new `CarGenerator` handle (`Handle`/`Exists`/`FromHandle`/`Ensure`).
- Classes whose commands the curated catalog already covers (`Rc`, `Heli`, `Boat`, `Plane`, `Tank`,
  `Sound`) emit no file; `Roads` only receives `AddRoutePoint`/`RemoveRoute`.
- **Demo 0.7.1, key Y** (`TypedFamiliesTour`): `Player`, `Car`, `World`, `Camera`, `Blip`,
  `Pad`, `GameRules`, `Roads`, `StuckCarCheck`, `TaxiShortcut`, `KillFrenzy.ReadStatus`,
  `CarGenerator` and `MapObject` inside a `MissionScope`. Keys **U T C R G B V P F Y**
  (`L` clashed with `VCVehicleSpawner`).
- **Validated in-game** in two sessions without an AV: on foot and with a car (`Car.GetColors=1/1`,
  `GetModel=#141`, `driver=Ped(invalid)`, full `StuckCarCheck`, `CarGenerator.Create` with
  `NumCarGenerators 0->1` and `Switch(0)` leaving `Enabled=False`). `Verified` for what was
  exercised; the rest of the 612 wrappers remain `Generated`. Open: `HasSaveGameFinished` (`03D9`)
  returns `True` in a new game and it must be confirmed which global it reads.

**Fixed:** `IS_PLAYER_IN_ZONE` and the other zone opcodes look in `navig.zon`, not in
`info.zon`. Passing `ZoneKey.Street3` produced an AV `0xC0000005` at `0x004DD75A`
(`0x94B990 + 0xFFFF * 0x38`). `NavZoneKey` now exists (12 labels, ordinal comparison) for
`Zone.*`, `Ped.IsInZone` and the `zone_key` arguments of `Native`; the `string` overloads
validate before calling. `ZoneKey` is kept only for `Zone.At`. Details in §5.29 of
`docs/gameplay-implementacion.md`.

---

## 2. What is next

| Phase | Name | Deliverable | Effort | Status |
|---|---|---|---|---|
| **1** | **Full Sanny catalog** | **828/828** natives with a class (637 generated + 173 `CoveredBy` + 18 excluded with a reason) with a C# signature, docs and smoke | 3–4 weeks | ✅ Closed in-game (2026-12-03) |
| **2** | **CLEO Redux parity + remaining classes** | `638` typed wrappers, native extras and `--objects=all`; no gaps except `Credits`/`Math` | 2–3 weeks | ✅ Closed in-game (2026-12-04) |
| **3** | **Mouse / UI** | Cursor and look managed by the mod without fighting the game (**brief in §2.3**) | 1–2 weeks | ✅ Closed in-game (2026-12-04); cutscene as a non-blocking pending item |
| **4** | **Closure and modder experience** | Per-class smoke, `Verified`, web "Getting started", Sanny → GTABridge guide, template and example | 4–8 weeks (continuous) | 🟡 Partial |
| **9** | **Gameplay world query and population** | `Ped.All/ForEach/InSphere`, `Ped.Type/Origin/Is*`, `Population` (density, caps, forced type, spawn suppression, persistence), `Ped.SetModel`, spawn events and the zombie/empty-city demos | 2–3 weeks | ✅ Closed in-game (2026-12-13) |
| **10** | **Easy-layer completeness** | Queries and readable state for `Ped`/`Car`/`MapObject`, a common entity model, typed enums, player/mission/camera/audio/HUD completion, allocation and staleness tests | 4–8 weeks (continuous) | 🟡 In progress (10.1, 10.2 and 10.3 verified in game, 2026-12-13) |

Realistic total: **~8–12 weeks to `Ported`** and **3–4 months for a broad `Verified`**.

### 2.1 Phase 1 — closed in-game (2026-12-03)

The class catalog is complete: 828/828 across generated, `CoveredBy` and excluded-with-reason,
with the 14 demo families exercised in two sessions (on foot and with a car) without an AV.

What remains **open but does not block** the phase:

1. **`GameRules.HasSaveGameFinished`** (`03D9`): it returns `True` in a new game; it must be
   confirmed against the binary which global it reads before documenting it.
2. **Wrappers that remain `Generated`**: the remaining 612 are marked `Verified` when a mod or the
   smoke exercises them, not before.
3. **Manual overrides** for the commands that do not fit the type map and the domain flags
   (`CarProofs`, `WeaponSlot`, …). Multiple outputs are already resolved as `out`.

Already done for Phase 1: `--check` **is active in CI** (`.github/workflows/ci.yml`), the
**streaming guard of `Ped.GiveWeapon`** (an error with a fix if the `WeaponModel` is not
loaded) and the **opt-in opcode trace** (`GTABRIDGE_TRACE_OPCODES=1` leaves the opcode number in the
breadcrumb before executing it).

**Closure criteria:**

- [x] 828/828 commands with a class generated, `CoveredBy` or excluded with a reason (810+18); **no
      enum is left as `int`** (`ControllerMode`, with no table, is the documented exception).
- [x] `-warnaserror` build, tests and `--check` clean.
- [x] Per-class smoke: create, read, modify and delete with each family.
- [x] In-game pass of one sample per family (`Ped`, `Car`, `Player`, `World`, `Text`,
      `Camera`, `Blip`, `Pad`, `MapObject`, …), without an AV.
- [x] `coverage.json` up to date and `docs/comandos-vc.md` generated from the same catalog.

### 2.2 Phase 2 — CLEO Redux parity and remaining classes

> **Status (2026-12-04): closed in-game** (`gtasdk-2026-12-04_113654.log`, demo **0.8.1**).
> The 5 Sanny classes that were left (`Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`,
> `Debugger`) generate typed wrappers (`638` in total, `172` `CoveredBy`); `CarGenerator`,
> `StuckCarCheck`, `KillFrenzy` and `Shortcut` were already there since Phase 1. `Credits` (3) and
> `Math` (15) remain excluded with a reason. The extras were implemented as **native C#**, not as
> CLEO opcodes: gears/engine/lights (`Car`), `Weapon.GetModel`/`GetTypeForModel`,
> `World.Random*InSphere` and `CurrentWeather`, `Streaming.GetNameOfVehicleModel`,
> `Camera.IsWidescreen`, `Ped.PlayAnimation`, `Pad.TestCheat` and `Debugger.Line`. `Fx.DrawShadow`
> is out of scope: VC does not expose `CShadows` in plugin-sdk and the SDK does not guess addresses.
> `--objects=all` emits the 4,142 objects of the `.ide` files. Demo **0.8.1** used **E** (extras),
> **A** (real cutscene from `cuts.img`) and **W** (ObjectPath/CardDecks/Debugger); afterwards it was
> reduced to **0.9.0** (minimal **F9**/**U** example) because **A**/**W**/**S** clashed with the
> player's movement and kept old tests mapped on every start.
>
> `tax_1` lasts about **89.8 s**; the demo's 15 s timeout cut three passes, but the one it was
> allowed to skip gave `finished=True skipped=True` and `Cutscene.Clear()` without an AV. **X**
> during the cutscene was closed on 2026-12-04 with a **non-blocking** harness (demo 0.9.1,
> `gtasdk-2026-12-04_204914.log`): `UiMode: activo (cutscene=si, running=True, time=833 ms)` and
> closed with `Visible=False Captured=False` after `Cutscene.Clear()`.

**Classes that were missing:** `Cutscene`, `CarGenerator`, `ObjectPath`, `CutsceneObject`,
`StuckCarCheck`, `KillFrenzy`, `CardDecks`, `Shortcut`, `Debugger`.

**Extras of existing classes (implemented as native C#):**

- `Car`: `NumberOfGears`, `CurrentGear`, `EngineOn`/`LightsOn` (read and write).
- `Weapon`: `GetModel` (`GetWeaponTypeModel`) and `GetTypeForModel` (`GetWeaponTypeForModel`).
- `World`: `RandomCharInSphere`, `RandomCarInSphere`, `RandomObjectInSphere` and
  `CurrentWeather` (reservoir algorithm over the pools).
- `Streaming`: `GetNameOfVehicleModel`. `Camera`: `IsWidescreen`.
  `Ped` (Sanny `Char`): `PlayAnimation`. `Pad`: `TestCheat` and `ResetCheats`.
- `Cutscene` (convenient strings), `CutsceneObject` and `ObjectPath` (partial handles), `CardDecks`
  and `Debugger.Line` in the generated catalog.
- `--objects=all` as a generator option (4,142 objects from the `.ide` files); by default the
  317 common ones remain so as not to bloat `ObjectModel`.
- `Sfx` is covered by the existing `Audio`/`Sound` catalog; there is no separate `Sfx` table.
- **Out of scope:** `Fx.DrawShadow`. VC does not expose `CShadows` in plugin-sdk; an address is not
  invented and the code does not depend on CLEO's `016F` opcode (the SDK does not depend on an
  installed CLEO).

**Closure criteria:** `coverage.json` with no gaps in the chosen catalog (only `Credits` and `Math`
excluded with a reason), per-class smoke and an in-game pass of each new class. **Met** on
2026-12-04 with the log above. `ObjectPath.Start`/`SetSpeed`/`SetPosition` remain `Generated`:
they need a route recorded by a mission; `Initialise` and `Clear` were exercised.

It can be brought forward per class if a specific mod needs `Cutscene` or `CarGenerator` earlier.

### 2.3 Phase 3 — mouse / UI (closed in-game on 2026-12-04)

**Goal.** That a mod can show the system cursor and read the mouse for its own UI
(menus, maps, inventories) **without** the game still moving the camera or firing, and without
fighting the front-end or windowed mode. It is the piece that today forces mods to
"hack" `ShowCursor` by hand and ends with a duplicated or stuck cursor or with the camera spinning.

> **Status: closed in-game on 2026-12-04** (core validated on 2026-12-03,
> `gtasdk-2026-12-03_212024.log`, demo 0.7.3; matrix with demos 0.7.4–0.7.6 in
> `gtasdk-2026-12-04_085631.log`, `_090606.log` and `_091608.log`). In the tree: `Game.Mouse`,
> `Visible`/`Captured` with `ShowCursor`/`SetCursor` detours, nestable `UiMode` with a gate in
> `CPad::UpdateMouse` and the rest of the facade. Confirmed in-game: instant cursor and
> re-centering, look/fire blocked, L/R/M clicks and wheel, `ClipCursor` + release on losing
> focus and in the pause menu, nesting (**M**), 50 toggles (**Q**), closure by `MissionScope`
> (**S**), Wasted/Busted with the demo resumed (0.7.6), loading a save, in a car and fullscreen,
> including **X** during a cutscene (non-blocking **F10** harness on 2026-12-04,
> `gtasdk-2026-12-04_204914.log`): no open pending item remains.

**Pending to resume Phase 3 (only the matrix; the code is already there):**

1. **Windowed vs fullscreen**: ✅ **validated in real use on 2026-12-04**: with windowed mode
   on the second monitor and in fullscreen the cursor, the fallback `+` and the clip
   behave; `Alt+Tab` still releases the clip.
2. **Pause menu** (`CMenuManager.MenuActive`) with `UiMode` open: ✅ **validated on 2026-12-04**
   (`gtasdk-2026-12-04_085631.log` and `_090606.log`): it does not step on the front-end cursor and the clip is
   released and reapplied when the menu closes.
3. **Nesting and lifecycle**: ✅ **validated on 2026-12-04** (`_090606.log`, `_091608.log`): two
   scopes at once (depth 2 and back to 0), `UiMode` closed by `MissionScope` and
   `Wasted`/`Busted` with the demo resumed.
4. **Save/load and exit**: ✅ load validated (`_090606.log`, 09:08:52) without a ghost cursor;
   the AV on closing **with F7** was the one from `SpawnVehicle` (§5.31), fixed on 2026-12-04 with
   `CVehicle.Delete()` (`gtasdk-2026-12-04_214638.log`, closed without `crash-*`).
5. **Contexts**: ✅ on foot, in a car (mouse look) and **during a cutscene** (2026-12-04,
   `gtasdk-2026-12-04_204914.log`). The first attempt (`_113654.log`) was not valid because the tour
   blocked the loop and X only arrived as an event; demo **0.9.1** brings **F10** (non-blocking
   cutscene) and **X** (`UiMode`): `UiMode: activo (cutscene=si, running=True, time=833 ms)`,
   closed with `Visible=False Captured=False` and `Cutscene.Clear()` without an AV.
6. **Stress**: 50 consecutive `Visible`/`Captured` toggles (balanced `ShowCursor` counter) and
   `Alt+Tab`. Demo **0.7.4** brings **N** (with the UI open) for `Captured`; ✅ `Alt+Tab`,
   `ClipCursor` and the burst of 50 (**Q**, `gtasdk-2026-12-04_090606.log`) validated on 2026-12-04.
7. **X1/X2 buttons**: only if the test mouse has them; the state comes from
   `CMouseControllerState.Bmx1/Bmx2` and the `GetAsyncKeyState` of `VK_XBUTTON1/2`.
8. **Delta in exclusive fullscreen**: if the game re-centers the cursor every frame, `Position` may
   stay stuck; measure and, if it happens, accumulate the raw delta from `CPad::UpdateMouse`.

**Demo 0.7.6 helpers for this matrix (historical):** **M** opened a second nested `UiMode`
(depth 2), **Q** ran 50 consecutive `Visible`/`Captured` toggles (each transition leaves its line
in the log) and **S** opened a `UiMode` inside a `MissionScope` and let the scope close it. The demo
kept **N** for `Captured` and **X** for normal UI mode, and from 0.7.6 it **survived Wasted/Busted**
(the loop waited for the respawn) so the car and fullscreen steps could be repeated without
restarting the game. Those tours were removed from `VCGameplayDemo` in 0.9.0: they remain in git
history and in §6.14 of `docs/gameplay-implementacion.md`.

**Starting point (it already exists, nothing new has to be wrapped):**

| Piece | Where | Data |
|---|---|---|
| `CPad.GetPad(0)` | `ViceCity/CPad.cs` | 0x4AB060; `NewState`/`OldState` (CControllerState 0x2A) |
| `CPad.UpdatePads()` | same | cdecl 0x4AB6C0 (once per frame) |
| `CPad.UpdateMouse()` | same | cdecl 0x4AD820; writes `PCTempMouseState` (CPad+0xC0) |
| `CPad.ClearMouseHistory()` | same | cdecl 0x4ADB30 (avoids the camera jump on entry/exit) |
| `CPad.StopPadsShaking()` | same | cdecl 0x4AB080 |
| Keyboard snapshots | same | `TempKeyState` 0x864A00, `NewKeyState` 0x7D15A8, `OldKeyState` 0x7DDB88 |
| `CMouseControllerState` | `ViceCity/CMouseControllerState.cs` | 0x10: lmb/rmb/mmb/wheels/bmx1/bmx2 + `X`/`Y` float (0x8/0xC) |
| `CMousePointerStateHelper` | `ViceCity/CMousePointerStateHelper.cs` | singleton **0xA10A4C**, `InvertV`/`InvertH`, `GetMouseSetUp` 0x4ADA20 |
| `CControllerConfigManager` | `ViceCity/CControllerConfigManager.cs` | singleton **0x9B491C** (0x158C), `MouseAssociated` 0x1588, `m_OldState` 0x4 / `m_NewState` 0x114 |
| `CMenuManager` | `ViceCity/CMenuManager.cs` | singleton 0x869630: `MenuActive`, `ShowMouse` (0x140), `MousePosX/Y` (0x12C/0x130) |
| Hooks | `Base/GameEvents.cs` | `Memory.HookEx` + trampoline and `HookSpec` with byte verification; **never** call the hooked address from the handler |
| SDK keyboard input | `Base/GameInput.cs` (`Game.Input`) | keyboard only: the mouse is the new part |
| Overlay to draw a cursor | `ViceCity/D3DOverlay.cs` (`D3D8Overlay.EndScene`) | optional, if a custom cursor is wanted |
| Events | `GameEvents.GameProcess/Draw/DrawHud/RestartGame/ExitGame` | to refresh state and clean up |

**API deliverable (implemented; `GameMouse` is a single instance like `GameInput`, so it is used as `Game.Mouse`):**

```csharp
namespace GTABridge
{
    public enum MouseButton { Left, Right, Middle, WheelUp, WheelDown, X1, X2 }

    /// <summary>System and game mouse. Everything on the game thread.</summary>
    public sealed class GameMouse      // single instance: Game.Mouse
    {
        public bool Visible { get; set; }      // balanced ShowCursor (own counter)
        public bool Captured { get; set; }     // ClipCursor to the window + recentering
        public CVector2D Position { get; }     // window pixels, not world pixels
        public CVector2D Delta { get; }        // movimiento de ESTE frame, sin escalar
        public bool IsDown(MouseButton button);
        public bool JustPressed(MouseButton button);
        public bool JustReleased(MouseButton button);
        public void ResetDelta();              // = CPad.ClearMouseHistory + delta 0
    }
}

namespace GTABridge.Gameplay
{
    /// <summary>UI mode: suspends look/shooting and shows the cursor while the scope is alive.</summary>
    public sealed class UiMode : IDisposable
    {
        public static bool IsActive { get; }
        public static int Depth { get; }              // anidable
        public static UiMode Begin();
        public void Dispose();                        // restaura en orden inverso
    }
}
```

`Game.Mouse` lives in `Base/` (like `Game.Input`: it works without `GTABridge.Gameplay`); `UiMode` in
`Gameplay/` because it is lifecycle sugar (and it must fit with `MissionScope`, which also
needs to restore when loading a save).

**How to suspend the look (the core of the phase).** The game recalculates the mouse once per frame in
`CPad::UpdateMouse` (0x4AD820), which writes `PCTempMouseState` (CPad+0xC0) and from there come the look and
the fire. Options, in order of preference (measure them, do not mix them):

1. **Hook in `CPad::UpdateMouse`** that, in UI mode, **does not call the original** and leaves
   `PCTempMouseState` at zero (and `ClearMouseHistory` on entry). The trampoline allows calling the
   original when there is no UI. Advantage: the game sees no movement at all. Risk: it is a new hook
   outside `GameEvents`; its `HookSpec` must be added with the prologue bytes and the same treatment
   (failure = it is reported and the function stays as "unavailable", never half-done).
2. **Hook in `CPad::UpdatePads`** (0x4AB6C0) and clear `NewState`/`PCTempMouseState` after the
   original. Simpler and a single point, but you pay for the original computation and you must remember to
   clear the state *after* the call, not before.
3. **No hook**: set `ControlsManager.MouseAssociated` to `false` while UI mode lasts.
   Cheap and reversible, but you must verify in-game whether VC respects it with a real mouse (it may
   affect the game menus). If it works, use it and keep the hook as plan B; if not, the hook.

**System cursor.** `ShowCursor` is a **per-thread counter**: never call it with `true`/`false`
straight. Keep a static counter (`_showCursorCount`) and a single public function
(`Visible`) that keeps it ≥ 1 while the mod asks for it, and 0 on exit. On entry: `ClipCursor` to
the window (client rect, via `GetClientRect` + `ClientToScreen`), `SetCursorPos` to the center only
if `Captured`, `ShowCursor(TRUE)` until it returns ≥ 0. On exit: `ShowCursor(FALSE)` until it
returns < 0 (or restore the original counter), `ClipCursor(NULL)`, and **never** leave the cursor
captured if the game closes or a save is loaded (`ExitGame`/`RestartGame`). All with an idempotent
`Dispose`: two `Dispose()` calls must not unbalance the counter.

**Edge cases that must be tested no matter what (Phase 3 matrix):**

- Windowed and fullscreen; with and without `III.VC.SA.WindowedMode.asi` (it is in the game
  folder: it is the realistic case and the one that breaks the most).
- Game pause menu open (`CMenuManager.MenuActive`): the mod **must not** step on the front-end
  cursor or the game's `ShowMouse`.
- Nested `UiMode` (two mods at once, or a menu inside another) and `UiMode` open when the
  script/mission ends: the `Dispose` of `MissionScope` must restore.
- Wasted/Busted, saving and loading a game, quitting the game: no ghost cursor, no locked
  camera, no AV.
- In a car (mouse look) and on foot; and during a cutscene.
- Toggling `Visible`/`Captured` very fast (50 times in a row) and with `Alt+Tab`: the counter does not
  unbalance.

**Step-by-step plan (each one compiles and is tested before the next):**

1. `Base/GameMouse.cs`: button/position/delta state reading `CMousePointerStateHelper.GetMouseSetUp`
   (0x4ADA20) and `CPad.GetPad(0)`. Read-only, no hooks. Offline test of the pure part
   (delta normalization, buttons) and `Report` in the smoke.
2. `Visible`/`Captured` with the `ShowCursor` counter, `ClipCursor` and `SetCursorPos`. Restoration
   in `ExitGame`/`RestartGame`. Test the cursor blinking and in windowed/fullscreen.
3. Nestable `UiMode` + the look gate (hook `UpdateMouse` or option 3, whichever you validate).
   `ResetDelta`/`ClearMouseHistory` on entry and exit.
4. Integration: `MissionScope` disables `UiMode` on cleanup; `UiMode` does nothing if the game is not
   in a session (`Game.IsPlaying`), like the rest of the facade.
5. Demo and smoke: free key **X** in `VCGameplayDemo` (the busy ones are below) → toggles
   `UiMode`, prints with `Text.Print` the position, the pressed buttons and the delta; with the cursor
   visible, moving the mouse **must not** turn the camera or fire. In `GTABridge.Smoke` add a
   read-only `Check` (`Mouse.Position` within the screen, `Visible` round trip).
6. Docs: `docs/fachada-game.md` (`Game.Mouse` section), `docs/arquitectura.md` (the new hook),
   `docs/gameplay-implementacion.md` (phase logbook), `CHANGELOG`, `PLAN.md` §2.3 and
   `docs/web/api.json` regenerated.

**Closure criteria (rule 12: in-game, not just compiling):**

- [x] `Mouse.Visible`/`Captured` switch instantly, without the `ShowCursor` delay and without
      unbalancing the counter (50 toggles + `Alt+Tab`). ✅ 2026-12-04: `Alt+Tab` and the burst of 50
      (**Q**, `gtasdk-2026-12-04_090606.log`, ends at `Visible=True Captured=False`).
- [x] With `UiMode` active, moving the mouse does not move the camera or fire; on exit, the look comes back
      without a jump (thanks to `ClearMouseHistory`). Validated on 2026-12-03.
- [x] Matrix of the list above without an AV, without a ghost cursor and without a captured cursor on exit.
      ✅ `Captured`, pause menu, `Alt+Tab`, nesting (**M**), closure by `MissionScope` (**S**),
      Wasted with resumption, loading a save, in a car and fullscreen (2026-12-04,
      `_090606.log` and `_091608.log`; fullscreen confirmed in real use; **X in cutscene** on
      2026-12-04 with `gtasdk-2026-12-04_204914.log`). *(Separately, parked: with the pause
      menu the engine accumulates brightness at high FPS; the SDK's 2D/3D render and lights do not run
      while paused, see §6.13 of `docs/gameplay-implementacion.md`. It is not part of `Game.Mouse`/`UiMode`.)*
- [x] `-warnaserror` build, tests and `--check` clean; `--check` is **not** touched (the mouse does not enter
      the Sanny catalog).
- [x] Demo (keys **X**/**N**) and smoke with evidence in the log; documentation and `api.json` up to date.

**Pitfalls we already know and that apply here:** hooks in a static field (EasyHook releases them from
the finalizer) and a trampoline to avoid recursing; no `Span<T>`; no own threads; no
`Marshal` of a `string` that the game stores; validate pointers before touching game memory; and if
the function prologue does not match the build, **do not** install the hook and report it
(`PluginEventsManager.Report`), as `GameEvents` already does.

**Keys busy today** (to avoid repeating the `L` mess): `F9 F10 Y X U`
(GameplayDemo, minimal example **F9**, cutscene **F10**, lifecycle **Y**, UI **X**, exit **U**),
`J K L O` (VehicleSpawner), `F1 F2 F3 F8 Insert Delete` (VCTest), `F4 F12 H`
(Trainer), `F6` and `Shift+F6` (GameDemo), `F7` (Smoke). **A/W/S are movement**, and `C`
(crouch), `V` (camera), `F`/`Enter` (vehicle) and `H` (horn) also belong to the game: for new
tests use **F5/F9/F10/F11** or **E/I/Z**, never WASD. The **X**/**N**/**M**/**Q**/**S**
Phase 3 tours and the **E**/**A**/**W** Phase 2 tours were removed from the demo in 0.9.0; the history
is in §6.14 of `docs/gameplay-implementacion.md` and in git.

### 2.4 Phase 4 — closure and modder experience

- **Per-family smoke and per-command `Verified` status: ✅ closed in-game on 2026-12-05**
  (`gtasdk-2026-12-05_133726.log`, `SMOKE OK` without an AV). `spec/verified.json` stores the evidence
  (**90 commands** with a log); `coverage.json` publishes `typed.commands`
  (`Generated`/`Ported`/`Verified`, per class and with the `VerifiedCommands` list);
  `docs/comandos-vc.md` adds `Estado` per opcode. `GTABridge.Smoke.CheckFamilies`
  creates/reads/modifies/deletes the families with an entity inside a `MissionScope` and closes with 7
  entities and 0 models. The six new candidates (`SET_CHAR_HEALTH`, `PRINT`,
  `GET_OBJECT_HEADING`, `SET_OBJECT_HEADING`, `DISPLAY_ONSCREEN_TIMER`, `CLEAR_ONSCREEN_TIMER`)
  are already in the registry. Details in §6.17 of the logbook.
- Web "Getting started" with `Script`/`Ped.Create`/`Streaming`; searchable commands page; **Sanny →
  GTABridge** migration guide; updated `dotnet new` template; standalone `.cs` example.
- **`dotnet new` template + standalone `.cs` example: ✅ closed in-game on 2026-12-05**
  (`gtasdk-2026-12-05_120344.log`, §6.16 of the logbook). The pass uncovered and closed two real
  bugs (hot loading and the game clock going backwards when loading a save, §5.34).
- **Sanny → GTABridge migration guide: ✅ closed on 2026-12-05.** Page
  `docs/web/content/guia-migracion.js` (`#/guia-migracion`): equivalence table, Sanny/C# examples
  side by side and the zone pitfalls (`NavZoneKey`), `ScriptString`, explicit
  streaming and the `Wait.Ms` clock when loading a save. The C# examples compile against the SDK outside
  the game. The **in-game pass** of the per-family smoke closed the per-command `Verified` status
  on 2026-12-05 (`gtasdk-2026-12-05_133726.log`, §6.17 of the logbook).
- **Typed models everywhere public**: `Ped.Create(Model.Male01, pos)`, not `"male01"` (§2.7.1).
- **Explicit per-entity lifecycle**: immediate `Delete` vs `MarkAsNoLongerNeeded` (§2.7.2). ✅
  **Closed in-game on 2026-12-04** (`CleanupMode` + `Keep`, demo 0.9.5, key **Y**).
- **Web and performance budget: ✅ closed offline on 2026-12-05.** `api.json` regenerated
  (446 types), quickstart/template aligned with `dotnet` and the `dotnet new` template, tutorial and
  examples with `Game`/`Gameplay`/`MissionScope` and the live keys. The smoke prints the
  **64 KB/frame** budget (configurable with `GTABRIDGE_SMOKE_MAX_ALLOC_KB`) next to the measurement and documents the
  **3,176 B/frame** reference; the in-game evidence is kept in
  `gtasdk-2026-12-05_133726.log` (238 B/frame).
- **Sanny coverage verified independently: ✅ 2026-12-05.**
  `tools/CommandGen/verify-coverage.ps1` cross-checks `natives.json` (1,436), the published table, the 637
  `[Sanny]` and the 173 curated signatures by reflection: **810/810** in scope, **608 without a class** left out
  (redundant with C#), **18 excluded** (`Credits`/`Math`) and **0 opcodes `>= 0A00`** (the
  CLEO Redux extensions are not imported). No gaps.
- **Offline onboarding: ✅ closed on 2026-12-05.** The template adds `artifacts\` as an additional
  source only if the folder exists (`Artifacts` parameter, defaults to `..\artifacts`, no
  `nuget.config`) and the full flow is in
  `docs/build.md` §7–§8, quickstart, template, tutorial, `README` and the package READMEs.
  Validated with an empty NuGet cache and an isolated template hive, inside and outside the repo, with 0
  restore/build errors. The tutorial already creates the ped at `Player.Local.Position`.
- **Identity and rename: ✅ closed on 2026-12-05.** The project goes from GTASDK.NET to **GTABridge**
  with its own namespace, assembly, packages, template, folder, loader and variables; LICENSE with
  shared copyright, `THIRD-PARTY.md`, README and local banners, credits and NuGet metadata.
  It breaks pre-1.0 mods (a conscious decision before publishing).
- **Criterion:** a junior writes, using only the documentation, a 30-line script that creates a ped
  with a weapon, a blip and a text, and cleans it up, in **< 15 minutes**. **It will be done from the published
  package on nuget.org**, so the test can be run on any computer and not only in
  this repo; offline onboarding no longer blocks (see [`CHANGELOG.md`](CHANGELOG.md)).

Part of the Phase 4 documentation can be done in parallel with Phase 2.

### 2.5 Execution order

```
Phase 0 (catalog) ✅
  └─► Phase 1 (828/828 commands with a class) ✅
        ├─► Phase 3 (Mouse/UI) ✅ 2026-12-04 ─┐
        └─► Phase 2 (CLEO + cutscenes) ✅ 2026-12-04 ┴─► Phase 4 (closure and modder experience)
```

- Phase 1 was the big jump and it is done: the SDK went from a curated catalog of ~300 commands to
  typed Sanny Builder (828/828 commands with a class).
- **Phase 3 (mouse/UI) closed in-game on 2026-12-04** (§2.3) with a single non-blocking pending item
  (cutscene), and **Phase 2 (CLEO + cutscenes)** also closed on 2026-12-04 (§2.2).
  **Phase 4** remains.
- Verification is not a phase at the end: each command is marked `Verified` in its own pass.

### 2.6 Open pending items (2026-12-04)

> **Priority (2026-12-04):** items **1–3** are already **closed in-game**, as is the
> explicit lifecycle of §2.7.2 (`CleanupMode`/`Keep`, demo 0.9.5), so the §2.7 gate
> is open. Only `ObjectPath.Start`/`SetSpeed`/`SetPosition` remain
> unexercised (they need a route recorded by a mission); they block nothing. Items 4–5 are
> a decision and a binary investigation, and can run in parallel. Nothing is marked `Verified`
> without the log that proves it (rule 12).

Phase 2 and demo 0.9.0 are closed in-game (`gtasdk-2026-12-04_115417.log`). What remains,
without blocking:

1. ✅ **Phase 3 — X during a cutscene** (closed on 2026-12-04). Demo **0.9.1**: **F10** loads
   `tax_1` without blocking the loop and **X** opens `UiMode`. Evidence in
   `gtasdk-2026-12-04_204914.log`: `UiMode: activo (cutscene=si, running=True, time=833 ms)`,
   closed with `Visible=False Captured=False` and `Cutscene.Clear()` without an AV.
2. ✅ **Phase 2 — new unexercised commands** (closed on 2026-12-04 with demo 0.9.3).
   `gtasdk-2026-12-04_231138.log`: preloading of the 4 scene models and
   `LoadUncompressedAnim` before `Cutscene.Load(tax_1)`; group with 4 hierarchies
   (`cdrivra`/`cdrivrb`/`CSdoris`/`CSplay`); `DisableShadows`, `SetOffset`, `SetAnimToLoop`,
   `CutsceneObject.Create/SetAnim`, `AttachToBone`, `AttachToComponent`, `AttachToVehicle`,
   `Start`, `CreateDustEffectForHeli` and `Debugger.Enable/Line/Disable` without an AV; **X** inside
   the cutscene and `Cutscene.Clear()`. The first `AttachToComponent` used `"torso"` on purpose:
   it came out as a `GameplayException` with the real component list (guard of §5.33) instead of the
   AV at `0x00406599`; `"R Hand"` attached without an error. Only
   `ObjectPath.Start`/`SetSpeed`/`SetPosition` remain `Generated` (they need a route recorded by a mission).
3. ✅ **Smoke `CheckPhase2`** (closed on 2026-12-04). Passes with **F7**: demo 0.9.0 in
   `gtasdk-2026-12-04_204602.log` (`SMOKE OK`, `214.2 B/frame`) and demo 0.9.1 in
   `gtasdk-2026-12-04_205439.log` (`SMOKE OK`, `238.0 B/frame`, 0 failures). Reads of
   `Cutscene`, `Camera.IsWidescreen`, `Streaming.GetNameOfVehicleModel`,
   `Weapon.GetModel/GetTypeForModel`, `World.CurrentWeather` and `World.Random*InSphere` without an AV.
   The AV on closing afterwards was the one from `Game.SpawnVehicle` (§5.31), fixed with
   `CVehicle.Delete()` on 2026-12-04 (`gtasdk-2026-12-04_214638.log`, without `crash-*`).
4. ~~**Deployment of the other examples.** `VCGameplayDemo` no longer gets in the way, but the game
   still loads `VCTest`, `VCTrainer`, `VCGameDemo` and `VCVehicleSpawner`. Decide whether they stay
   in the default `Deploy` or are moved to `_disabled_plugins_`/a test profile.~~
   **Resolved 2026-12-12:** the six test/demo plugins (`VCTest`, `VCTrainer`, `VCVehicleSpawner`,
   `VCGameDemo`, `VCGameplayDemo`, `VCGlobalVarDemo`) were removed from the repo and from the game
   folder; `Deploy` now only copies `GTABridge.dll` and `GTABridge.Smoke.net.dll`.
5. **`GameRules.HasSaveGameFinished`** (`03D9`): it still returns `True` in a new game;
   confirm which global it reads before documenting it (§2.1).
6. **Phase 4** (closure and modder experience): it is the next block of work, not a bug.

### 2.7 Two key ideas for command parity (2026-12-04)

> **Gate:** this section is not started until §2.6.1–§2.6.3 are closed in-game. First
> what already exists is confirmed; then it is built on top.

Agreed when closing Phase 2. They are not bugs: they are **ergonomics** and **immersion** requirements that
must enter Phase 4 (and the migration guide) before calling it closed.

**2.7.1 Model enums as a first-class parameter.** ✅ **Closed in-game on 2026-12-05**
(`gtasdk-2026-12-05_102635.log`, demo 0.9.5). The natural form is
`Ped.Create(Model.Male01, pos)`, not `Ped.Create("male01", pos)`.

- The base already exists: `Model` is a `readonly struct` with implicit conversion from `string`/`int`,
  properties generated from the `.ide` (`Model.Male01`, `Model.Infernus`, …) and the wrappers
  generated accept `Model` (`Ped.Create(PedType, Model, …)`, `create_car`, …). In addition, the
  generator already normalizes to **PascalCase** (`male01` → `Male01`); a literal `Model.MALE01`
  would require a generated uppercase alias for those coming from Sanny (`#MALE01`), a separate
  decision.
- What was done: **the documentation, the template, the demo and the guide always use the typed
  form**, and no public example shows a model as a bare `string`. The demo switched to
  `Model.*`, the smoke calls `Game.SpawnVehicle(Model.Infernus)` and the template converts the
  `.json` name with `Model.TryFind`.
- Closure criterion: `grep` of examples and docs without `Create("name"`; the demo uses `Model.*`; the
  guide opens with the `#MALE01` → `Model.Male01` comparison. The mapping to Sanny will be
  resolved in the migration guide of §2.7.1; **no** `Model.MALE01` aliases are generated.

**2.7.2 Explicit per-entity lifecycle.** ✅ **Closed in-game on 2026-12-04**
(`gtasdk-2026-12-04_232221.log` with **K** and `gtasdk-2026-12-04_233349.log` with **Y**, demo 0.9.5).
`MissionScope` no longer always deletes: `MissionScope.Begin(name, CleanupMode)` accepts `Delete` (default) or
`MarkAsNoLongerNeeded` (`MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED`, `01C2`–`01C4`), and
`Keep(ped/car/objeto)` forces the latter for a specific entity. Models already used
`MARK_MODEL_AS_NO_LONGER_NEEDED` (`0249`); blips, spheres, pickups and fires are always deleted
because they have no "no longer needed" opcode.

- The in-game test opened three scopes with a car, a ped and an object each (`Delete`, `Mark` and
  `Delete` + `Keep`) and read `Exists` right at closing. Five passes always gave
  `delete=False/False/False; mark=True/True/True; keep=True/True/True`, without an AV. The demo then cleans
  the survivors. Details in §6.15 of `docs/gameplay-implementacion.md`.
- The first pass used **K**, which clashed with `VCVehicleSpawner`; demo **0.9.5** moved the
  test to **Y**. The final pass (`gtasdk-2026-12-04_233349.log`) no longer shows the conflict
  warning and the five presses gave the same result.
- Closure criterion met: what is marked stays alive when the scope closes, what is `Delete`d disappears on
  the next frame and no dangling handle is left. Distance despawn is handled by the game.

### 2.8 Phase 5 — GTABridge Studio (2026-12-05)

**Goal:** that a modder can create, list, compile, deploy and launch their plugins without
writing commands, choosing the **package version**, without losing the CLI path. Full plan,
architecture and flows in [`docs/studio.md`](docs/studio.md), with the closure summary in
[`TASKS.md`](TASKS.md).

- **What it is:** WinForms application (`net8.0-windows`, framework-dependent with
  `RollForward=LatestMajor`) in `tools/Studio/`, with a testable net8 `Core`, a thin UI and xUnit tests.
  Outside `GTABridge.Managed.slnf`, like `tools/Generator`.
- **Decisions closed:** GTA III and San Andreas **disabled** in the combo (they remain frozen);
  distribution **zip only in the release**; the GUI **patches** the `.csproj` version (the template
  does not change); **independent** versioning (`0.1.0` in P0, `0.2.0` in P1 and `0.2.1` for the
  *Add existing* fix); UI in Spanish.
- **P0:** wizard (name, author, folder, game, version), project list with
  build/deploy/play, output panel, UAC elevation with resumption, closing the game before
  deploying, verification of the resolved version and cleanup of the NuGet HTTP cache if it does not match.
- **Closure criterion:** from a game with no SDK artifacts, template uninstalled and empty cache,
  Studio creates and deploys `MiPlugin` with 1.0.1 and the game starts with `hooks: 11` and `loaded MiPlugin`;
  on reopening Studio the project is still in the list; CLI creation does not change.
- **P1 (0.2.0):** "Game" tab (`*.net.dll` plugins and enable/disable with `.disabled`),
  log tail with `ERROR`/AV and a summary of the last session, *Dev loop* (`dev.ps1` in a console) and
  *Change version* of a project (patching + restore + verification + rollback).
- **Out of P1:** `#/studio` web page, update check and example gallery
  (P2).
- **Status (2026-12-05):** **P0 and P1 implemented**. P0 validated in-game from a clean
  install (`version 1.0.1`, `hooks: 11`, `loaded Demo`/`MiPlugin`, ped/blip and
  `MissionScope` cleanup); P1 validated in the GUI with a temporary project (`test.net.dll` toggle,
  `ERROR`/`0xC0000005` line in the tail, `dev.ps1` marker and `1.0.1 -> 1.* -> 1.0.1`).
  **0.2.1** fixes the `ObjectDisposedException` of *Add existing* (menu released in `Closed`) and
  was validated by adding a real `.csproj` from the dialog. 118 tests and
  `GTABridge.Studio-0.2.1.zip`; CI green (P0 `47577504123`, P1 `47582504934`, 0.2.1 `47584302861`).
  P2 remains.
- **Easy-layer documentation (2026-12-06):** `docs/comandos-gameplay.md` and `#/ref-comandos`
  explain `Ped`/`Car`/`Player`/`World`/`Text`/`Hud`/`Streaming` and the rest (model, rules and
  real-use commands), with a three- or four-sentence introduction per class.
  `tools/CommandGen/data/descriptions.json` adds summary/parameters/return in Spanish to **all 637**
  generated wrappers, with **three or four sentences** per command, so IntelliSense and the API stop
  showing only "Sanny X". The web launches a presentation home page (`#/home`, the URL without a hash no longer
  falls into a class) and its own "workshop manual" theme: blue-green chalkboard, bone text, amber accent,
  flat boxes and headings in Newsreader with text in IBM Plex Sans and code in IBM Plex Mono
  (all three self-hosted to keep working offline).
  `examples/PluginModular/` (three `.cs` files, `Newtonsoft.Json` and a menu with `UiMode`) remains in CI as an
  internal example, without its own page on the web. CI green: run `47658046414`.
- **Release composition (2026-12-06):** `release.ps1` always attaches Studio, a standalone `GTABridgeLoader.asi`
  and the `GTABridge.VC-<version>.zip` zip with `GTABridgeLoader.asi` + `GTABridge/` (runtime,
  README and licenses). **Zero factory mods.** `-Update -Publish` replaces the assets of an
  already published release; v1.0.1 fixed in place. The test mods and `examples/` were removed from the
  web and the public guides.
- **It does not change the SDK scope:** VC 1.0 EN; III/SA frozen; the loader is not touched.

### 2.9 Phase 9 — Gameplay world query and population (planned 2026-12-13)

**Goal:** turn `GTABridge.Gameplay` from an entity-centric layer ("I have a handle, give it an
order") into a world-centric one ("give me the population, classify it, observe it and control what
spawns"). The reference case is a zombie mod: take every ambient ped, change its model, give it an
objective and keep it working after a save is loaded; the inverse case is a city where no pedestrian
ever spawns.

**Why it is needed:** the verbs already exist (`Ped.KillPlayer`, `Kill`, `SetObj*`, `Flee`,
`GoTo`), but there is no way to obtain the list of generated peds, to know whether a ped is ambient,
mission, gang or the player, or to control the population without dropping to `CPools`, raw fields
and opcodes that the engine resets. The engine exposes everything; the easy layer does not. This is
the gap found in the 2026-12-13 review of the easy layer.

**Milestones:**

- **9.0 - generator and wrappers.** Fix the generated `CPed*` returns of `CPopulation.AddPed`,
  `AddPedInCar` and `AddDeadPedInFrontOfCar` (delegate returns `IntPtr`, the public method wraps it):
  a formatted-class return copies the first four bytes of the ped (its vtable pointer) instead of
  wrapping the pointer, so the wrapper and its hook are unusable. Add a one-byte field kind for
  `CPopulation.ZoneChangeHasHappened` (`0xA10B31`, native `bool`), expose
  `MaxNumberOfPedsInUseInterior` (`0x694DCC`, default 40) and add a static test that no generated
  delegate returns a wrapper class.
- **9.1 - pool queries.** `Ped.Count`, `Ped.All()`, `Ped.ForEach(PedVisitor)` and
  `Ped.InSphere(center, radius, skipDead, skipPlayer)`. `All()` is a snapshot and is documented as
  not per-frame; `ForEach` reuses a cached delegate and does not allocate. `World.RandomCharInSphere`
  stops returning the player. The pool iterator is written once, so Phase 10 can expose the same
  shape for `Car` and `MapObject` without a second implementation.
- **9.2 - identity.** `Ped.Type` (`PedType`), `Ped.Origin` (`Random`/`Mission`/`Unknown`, from
  `CharCreatedBy`), `IsPlayer`, `IsAmbient` (`Random && !IsPlayer`), `IsMission`, `IsGang`, `IsCop`,
  `IsEmergency`, `IsSpecial`, `IsPlayerFriend` and `Ped.TryFromHandle`.
- **9.3 - population.** New `Population` class: `Density`, `MaxPeds`, `MaxPedsInterior`,
  `ForcedType`, `Total`/`Stats()`, `Spawning` (a lazy detour on `CPopulation::AddToPopulation`,
  0x53BA80, that keeps the trampoline and forwards while it is on), `ClearAmbient(area?)` through
  `CPopulation::RemovePed` (0x53B160) and `ApplyPersistent()`. `ApplyPersistent` subscribes to
  `InitGame`, `RestartGame` and `MissionEnd` so the settings survive a load and the end of a
  mission; `MaxPeds` is the sticky lever for "no peds" because `Initialise` does not reset it.
  If the detour cannot be installed it falls back to `MaxPeds = 0` + `Density = 0` and logs why.
  `ForcedType` keeps the engine semantics: the gangs/`Criminal`/`Prostitute` only change the type
  and keep the zone model, and `Cop`, `Emergency` and `Fireman` are rejected because
  `CPopulation::AddPed` either hands the model to `CCopPed` (subtype 0..5, ped with model -1 and AV
  in `CWorld::Add`) or switches to model 5/6, which the population did not stream (AV in
  `CPed::SetModelIndex`); both were verified on 2026-12-13. **Verified in game (2026-12-13,
  `gtabridge-2026-12-13_214113.log` and `_220831.log`):** the empty-city runs after a save load and
  after a mission end held for the full 5 minutes (`mimenu test 9.3-empty-city-save: PASS` and
  `9.3-empty-city-mission: PASS`, `AddToPopulation suppressed 9000 times`, no AV).
- **9.4 - spawn hook (started).** `Population.ForcedType` and the new `Population.ModelOverride` are
  applied by a detour on `CPopulation::AddPed` (0x53B600) that only rewrites `(pedType, modelIndex)`
  during `AddToPopulation`: gangs spawn as singles again (the engine's group branch needed
  `AllRandomPedsThisType`), model 0 (PLAYER1) is replaced by a loaded civilian (it produced clones of
  the player with `Criminal`) and the cop/emergency/fireman types coming from the engine variable are
  turned into civilians instead of crashing. `ModelOverride = Model.Male01` is the persistent zombie
  mode. A forced type also brings its skin: the setter reads the models `data/default.ide` declares
  for it (`CBa`/`CBb` = `Gang1`, ..., `BMYCR`/`WMYCR`/`WMYPI` = `Criminal`,
  `HFYPR`/`BFYPR`/`WFYPR` = `Prostitute`), keeps them loaded and the detour alternates them, so
  `Criminal` and the gangs really fill the street; the civilians and `Gang8`/`Gang9` (no model in
  this `default.ide`) keep the zone skin and `ModelOverride` wins. The spawn events are in the next
  bullet.
- **9.4 - spawn lifecycle (verified in game, 2026-12-13).** `Population.PedSpawning` (pre,
  `PedSpawn` with `Type`/`Model`/`Position`, the handler can replace type and skin and the values
  are validated), `Population.PedSpawned` (post, the real `Ped`) and `Population.PedRemoved` (on the
  `RemovePed` detour, before the ped disappears). The events install the detours lazily when the
  first handler subscribes and run on the game thread. Cancellation is `Spawning = false` (the
  `AddToPopulation` hook), not a null from `AddPed`, because the population code dereferences the
  result; `mimenu` uses `PedSpawned` to queue new zombies and call `KillPlayer` on the next tick,
  outside the population stack. `gtabridge-2026-12-13_152735.log` (1500 zombie spawns) and
  `_214113.log` (`mimenu test 9.4-spawn-events: PASS: PedSpawning and PedRemoved fired (1 spawns, 14
  removals)`) close the events; the save/load round-trip of a zombie horde was closed by 9.6 below.
- **9.5 - model and aspect.** `Ped.SetModel(Model)` reproduces `CPed::Undress` + `CPed::Dress`
  without the destructive `RequestSpecialModel` of 0x0352: `RemoveWeaponModel(-1)` (0x4FFD80),
  `CWorld.Remove` (0x4DB310), `DeleteRwObject()`, virtual `SetModelIndex(uint)` (rebuilds the clump
  and the animation data), `CWorld.Add` (0x4DB3F0) and the task reset of `Dress`
  (`PedState`/`LastAction`/objective/`WaitState`). The model must be loaded and `IsPed`; it throws
  for the player and for a ped inside a vehicle; the weapon in hand is released.
  `Streaming.KeepLoaded(Model)` requests it with `KeepInMemory` and releases on demand.
  `Ped.Model` gets a setter. The first in-game pass (2026-12-13) crashed twice over: the generated
  `CEntity` vtable delegates marshaled `this` as the managed wrapper (fixed: `IntPtr thisArg`, 36
  delegates regenerated and a regression test), and the live swap needed the whole
  Undress/Dress lifecycle (see §5.37 of `docs/gameplay-implementacion.md`).
- **9.6 - demos, docs and verification.** `mimenu` entries *Zombies*, *No peds* and *Population*
  (counts by type/origin), the section and recipes in `docs/comandos-gameplay.md` and
  `docs/en/comandos-gameplay.md`, API regeneration and `CHANGELOG`. Two in-game passes with logs:
  zombie horde + save/load, and empty city for 5 minutes + mission end. **Verified in game
  (2026-12-13, `gtabridge-2026-12-13_225917.log`):** `mimenu test 9.6-zombies-save: PASS: zombies
  survive a save/load (loads=1, spawns=15, attacks=15, model=7)`; the horde saved during the test
  was still in the loaded game and the new ambient peds were male01 and attacked (the `PedSpawned`
  handler ordered `KillPlayer` in the new world). The §5.4 opcode table of the guide was corrected
  against `docs/comandos-vc.md`, because it carried the San Andreas opcodes: `SET_PED_DENSITY_MULTIPLIER`
  is `03DE` (not `01EC`), `FORCE_RANDOM_PED_TYPE` `03DF` (not `03E7`), `CREATE_SWAT_ROPE` `0503`
  (not `03F2`), plus `03B7`/`03AD` (processing/rubbish), `04F9`/`04FA` (extra colours),
  `0591`/`04C0`/`04C1` (doors/roadblocks), `0469`/`0327` (random cop/car), `057C` (hurricanes),
  `054D` (radio event), `031A`/`03AE` (fires/particles), `0523`/`048C` (glass/pickup),
  `04F8` (set piece) and `03BA`/`042B`/`0339` (clear/occupied area).

**Status (2026-12-13):** 9.0, 9.1 and 9.2 are implemented and **verified in game**
(`gtabridge-2026-12-13_115707.log`): `Ped.SetModel` on 10 ambient peds including cops,
`NUM6` restore, `NUM8` queries all OK and `NUM9` rejecting a vehicle model, without AV. **9.3
(`Population`) is verified in game** (`gtabridge-2026-12-13_214113.log` and `_220831.log`: empty
city after a save load and after a mission end), **9.4 spawn events are verified**
(`mimenu test 9.4-spawn-events: PASS`) and **9.5 `Ped.SetModel` is verified with 9.0-9.2**. **9.6
is verified in game** (`gtabridge-2026-12-13_225917.log`: the zombie mode survives a save load,
the horde persisted and new ambient peds spawned as male01 and attacked) and its documentation
items are closed, so **Phase 9 is closed**.

**Closure criteria:**

- [x] `Ped.All()` returns exactly the live pool slots; `ForEach` is allocation-free and `All()` is
      not called per frame (9.1 verified in game, `gtabridge-2026-12-13_115707.log`; the unit tests
      cover the snapshot and the visitor).
- [x] Player, ambient, mission, cop, gang and emergency peds are classified correctly in game
      (`mimenu test 9.2-classification: PASS`, `gtabridge-2026-12-13_214113.log`).
- [x] Zombies keep the model and the objective after a save/load, and new ambient peds spawn as
      zombies (`mimenu test 9.6-zombies-save: PASS: zombies survive a save/load (loads=1,
      spawns=15, attacks=15, model=7)`, `gtabridge-2026-12-13_225917.log`).
- [x] No pedestrian spawns for 5 minutes after `MaxPeds = 0` / `Spawning = false`, including after a
      load and after a mission (`mimenu test 9.3-empty-city-save`/`-mission: PASS`,
      `gtabridge-2026-12-13_214113.log` and `_220831.log`).
- [x] No AV, no stale handle, and build/tests/CI/API/i18n green (no AV in the Phase 9 logs).

**Risks and limits:** the `AddPed` hook also sees `CREATE_RANDOM_CHAR_AS_DRIVER/PASSENGER` (they go
through `AddPedInCar`); the model filter must be decided. `SetModel` is safe for peds, not for the
player (use `CPlayerInfo.SetPlayerSkin`). The ped-group table (`ms_pPedGroups`) has no verified
address yet; Phase 9 uses `AddPed`/`SetModel`, and the data route (`pedgrp.dat` + `Zone.SetGroup`) is
documented as an alternative.

### 2.10 Phase 10 — Easy-layer completeness (continuation, planned 2026-12-13)

**Goal:** after Phase 9, finish the easy layer so an ambitious mod never needs `Raw`, `Memory` or a
bare opcode: every entity family has query + readable state + typed values, and the action-only APIs
are the documented exception.

**Milestones:**

- **10.1 - common entity model.** `Entity` (`Kind`, `Handle`, `Exists`, `Position`, `Model`,
  `Heading`, `Delete`, `IsOnScreen`, `AsPed/AsCar/AsObject`), `EntityKind`, `World.TryGetPed/Car/
  Object`, `World.TryGetEntity`, `World.Count`, `World.Nearest*`, `World.*InSphere` and
  `Ped`/`Car`/`MapObject.TryFromHandle`. `IEntity` is deliberately out (casting the structs to an
  interface boxes them; `EntityKind` + `As*` is the allocation-free equivalent). **Verified in game
  (2026-12-13, `gtabridge-2026-12-13_220831.log`):** `mimenu test 10.1-entity: PASS`, with the
  player, a `male01`, an `admiral` and a `briefcase` queried, moved, deleted and their stale handles
  rejected.
- **10.2 - ped state.** Done in the tree: getters that read the native flags directly (`IsFrozen`,
  `IsVisible`, `IsBleeding`, `IsInAir`, `IsLanding`, `IsRunning`, `IsAimingGun`, `IsPointingGunAt`,
  `IsLooking`, `IsTalking`, `IsFiringWeapon`, `HeedsThreats`, `StaysInSamePlace`, `CantBeDraggedOut`,
  `NeverTargeted`, `IsOnlyDamagedByPlayer`, `DrownsInWater`, `CanBeShotInVehicle`,
  `StaysInCarWhenJacked`, `KnockedUpIntoAir`, `HasFallenDown`, `HasMoneyFromScript`, `Proofs`,
  `ThreatSearch`, `Money`, `Accuracy`, `AnimGroup`, `Personality`), typed `PedThreat`, `PedProofs`,
  `GetWeapon(WeaponSlot)` and the `PedThreat` overloads of `SetThreatSearch` and
  `GameRules.Set/ClearThreatForPedType`. `IsCrouched` is the opcode `IsDucking`; `Ped.Say` is not
  possible (no `SET_CHAR_SAY` in VC); `Undress`/`Dress` already existed. **Verified in game on
  2026-12-13** (`gtabridge-2026-12-13_203522.log`).
- **10.3 - vehicles.** `Car.CreatedBy` (`VehicleOrigin`), `Appearance` (`VehicleAppearance`) and
  `IsAutomobile/Bike/Heli/Plane/Boat`, `IsLawEnforcement` through the native
  `CVehicle::IsLawEnforcementVehicle` (0x5B7D60, a **model** switch: `bIsLawEnforcer`, bit 0 of
  0x1FC, only means "chasing the player right now"), `IsWrecked` (`Health <= 0`), `OccupantCount`,
  `IsOccupied`, `Occupants` and `ForEachOccupant(PedVisitor)` (driver first, then the eight seats,
  no array), `Burn()` (returns the `ScriptFire`), `Repair()` (health 1000 +
  `CDamageManager.ResetDamageStatus` + close doors, only for `CAutomobile`: car, heli, plane),
  `Damage(float)` (no visual damage or explosion), `PlaceOnGround()`
  (`GET_GROUND_Z_FOR_3D_COORD` **plus** `-CColModel.boundBox.min.z`, the
  `CVehicle::GetHeightAboveRoad` that the engine's `PlaceOnRoadProperly` adds, so the car sits on
  its wheels; it does not tilt it to a slope) and `DoorState`/`IsDoorOpen`
  (`CAutomobile.m_aDoors`, 0x2BC; `nState` is the swing state and only `CDoor::Process` writes it,
  so `IsDoorOpen` compares the angle with the closed one, like the engine's `CDoor::IsClosed`).
  `Car.SetModel` is not exposed (a swap to another appearance can crash). The `CarDoor` enum
  already existed in the catalog. Queue safety: the test paces every step with a HUD message so
  the pass can be watched. **Verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_235104.log`): `mimenu test 10.3-vehicles: PASS`, with the six families,
  the front-left door seen open while the ped entered and closed by `CloseDoors`, the boot opened
  by `PopBoot`, health 1000→600→1000, `height above the road=0.99` and the wreck after `Explode`.
- **10.4 - objects.** `MapObject.IsStatic` and `HasCollision` (the `CEntity` bits), `Damage(float)`
  and `Break()` through the native `CObject::ObjectDamage` (0x4E0990); `SetCollision` already
  existed. VC has **no object health and no object-to-object `AttachTo`**, so there is no
  `Health`/`SetHealth`: the outcome depends on the model's entry in `data/object.dat`, and a
  follower is `SetPosition` per frame. **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_092603.log`, together with 10.5): a `woodenbox` reports `IsStatic=True`
  and `HasCollision=True`, `Damage(50)` leaves it intact and `Break()` turns its collision off.
- **10.5 - population and world.** Enumeration of the pickup table (`Pickup.Count/All/ForEach/
  TryGetAt`, slot + `m_nIndex` handle) and of the car generators (`CarGenerator.Count/At/All/
  ForEach`, `Model`/`Position`/`IsEnabled`), `ZoneInfo.PedGroup`/`Zone.PedGroupAt`, the typed
  weather getters `World.PreviousWeather`/`ForcedWeather`, and the in-sphere/nearest queries that
  10.1 already shipped. `Population.PedGroup` stays out because `ms_pPedGroups` has no verified
  address (`Zone.SetGroup` is the opcode route), blips are not enumerable (the handle needs its
  counter) and `Stats` has no `GetStatValue(index)` in VC. **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_092603.log`, same test): the player's zone with its `PedGroup`, the
  weather forced and restored (`forced=None` afterwards), a $100 pickup found by slot with the
  rebuilt handle and a generator created with `admiral`, appended at index 0 and disabled.
- **10.6 - player, mission, camera.** `Player.CurrentWeapon` (the active slot of `CPed::m_aWeapons`,
  not the opcode), `Vehicle` (alias of `CurrentCar`), `Zone` (the `ZoneInfo` of the player),
  `IsOnMission`, `MaxHealth`/`MaxArmour` (`CPlayerInfo`); `Mission.IsActive` through the native
  `CTheScripts::IsPlayerOnAMission`, `Mission.Name` (the active mission thread), `Start(index)`/
  `End()` aliases and `SetObjective`/`ClearObjective` as the `Text` help box; `Camera.Mode`
  (`CCam::m_nCamMode`) and `Camera.Target` (`CCam::m_pCamTargetEntity` as `Entity`). Wanted level,
  money and the rest of the state already existed. **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_094600.log`): `mimenu test 10.6-player-mission-camera: PASS`, with the
  player state `money=0 wanted=0 health=100/100 armour=0/100 zone='STREET3' weapon=Unarmed`, the
  admiral as `Vehicle` (handle 769), `Camera.Mode=CamOnAString`/`Camera.Target=Car#769`, the mission
  flag raised at `$8585` (`IsActive=true`, `Name=''`) and cleared again, and the objective HUD.
  VC stores no mission names (the `main.scm` table only has offsets and threads are born `"noname"`)
  and `MISSION_HAS_FINISHED` only acts inside a mission script, so `Finish`/`End` from a plugin are
  documented as no-ops.
- **10.7 - audio, FX, text, HUD.** Typed `FrontEndSound` (the `cDMAudio::PlayFrontEndSound` path,
  since VC has no opcode), `ScriptSound`/mission-audio overloads, typed `ExplosionType`/`Corona`/
  `WeaponshopCorona`/`MovingParticle`, the separate `ParticleType` table for `Fx.Particle` (not
  `ParticleObject`), the GXT helpers already generated plus a guarded `LoadMissionText`, and the
  typed HUD (`Flash(HudObject)`, timers/counters with a `GxtKey` label). **Verified in game on
  2026-12-14** (`gtabridge-2026-12-14_101345.log`): `mimenu test 10.7-audio-fx-hud: PASS`, with the
  one-off sound and loop (`Sound(257)`), the four menu beeps, the mission slots, `M_PASS`/`HELP1`,
  the grenade/mine explosions (player protected, health 100), `ParticleType.Smoke` and
  `PavementSteam`, the coronas/gun flash and the HUD timer/counter/radar/flash. The first pass
  (`gtabridge-2026-12-14_100140.log`) hung in `CText::LoadMissionText("MAIN")`: that opcode only
  accepts a table declared by the loaded `main.scm` and can spin forever otherwise, so the test no
  longer calls it blindly.
- **10.8 - quality and docs.** World-generation stamp on every handle wrapper (`Ped`, `Car`,
  `MapObject`, `Entity`, `Pickup`, `CarGenerator`, `Blip`, `ScriptFire` and `Sound`) so a handle
  from a loaded save is stale even when the pool slot and address were reused; the
  `World.Nearest*` closures removed from the per-frame paths; `Fx.Particle`/`MovingParticle`,
  `Hud.Flash`, `Audio.PlayFrontEndSound`, `Mission.LoadAndLaunch` and `Text.LoadMissionText`
  guarded with a `GameplayException` and a fix; the docs and recipes updated. In game,
  `10.8-quality` is the "kitchen sink" demo plus the 64 KB/frame allocation audit and the guards,
  and `10.8-staleness-save` loads a save with a ped, a car, an object, a pickup and `Entity`
  values alive and rejects every old value. **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_103842.log`: `mimenu test 10.8-quality: PASS`, with 10,088 B/sweep, the
  8 guards and the recycled handles; `gtabridge-2026-12-14_105222.log`:
  `mimenu test 10.8-staleness-save: PASS`, with ped 257, car 769, object 7425 and pickup 131072
  rejected after `RestartGame=1`; the reloaded save did not reuse the numbers, so the same-handle
  case is covered by `QualityTests`). **Phase 10 closed; 330 tests.**

**Status (2026-12-14):** **10.1 is verified in game** (`gtabridge-2026-12-13_220831.log`:
`mimenu test 10.1-entity: PASS`, entity model and all queries). **10.2 is verified in game**
(`gtabridge-2026-12-13_203522.log`: player and nearest ambient ped read, and the
freeze/visible/proofs/money/accuracy/threats round-trip returned `OK`). **10.3 is verified in
game** (`gtabridge-2026-12-13_235104.log`: six vehicle families, occupancy, appearance, law
enforcement, colours, damage/repair, ground, doors, burn and wreck). **10.4 and 10.5 are verified
in game** (`gtabridge-2026-12-14_092603.log`: `mimenu test 10.4-objects-world: PASS`, with the
`woodenbox` flags/damage/break, the zone and its `PedGroup`, the weather round-trip, the pickup
table and a car generator). **10.6 is verified in game** (`gtabridge-2026-12-14_094600.log`:
`mimenu test 10.6-player-mission-camera: PASS`, with the player state and zone, the weapon in hand,
the admiral as `Vehicle`, `Camera.Mode`/`Camera.Target`, and the mission flag raised and cleared
(`Mission.IsActive` true then false, `Mission.Name` empty)). **10.7 is verified in game**
(`gtabridge-2026-12-14_101345.log`: `mimenu test 10.7-audio-fx-hud: PASS`, with the script sounds
and loop, the front-end beeps, the mission slots, the GXT `M_PASS`/`HELP1`, the grenade/mine
explosions, the typed particles/coronas and the HUD timers/counters/radar/flash). **10.8 is verified
in game** (`gtabridge-2026-12-14_103842.log`: `mimenu test 10.8-quality: PASS`, kitchen sink, 8/8
guards and 10,088 B/sweep; `gtabridge-2026-12-14_105222.log`: `mimenu test 10.8-staleness-save:
PASS`, every old handle rejected after a load). **Phase 10 is closed. 330 tests.**

**Acceptance criteria:**

- [ ] Every `SetX` in the easy layer has a matching getter or is documented as action-only.
- [ ] No public API takes a magic `int` where the game has a table or enum; the exceptions are
      documented.
- [ ] The four reference mods (zombie horde, empty city, survivor ally, traffic control) can be
      written without `Raw`, `Memory` or opcodes.
- [ ] Query paths do not allocate per frame (measured against the 64 KB/frame gate).
- [ ] Build, tests, `CommandGen --check`, i18n and API green; in-game pass with logs and no AV.

**Out of scope:** reimplementing AI, pathfinding or physics; third-party assets; GTA III/SA;
exposing raw memory as an easy API. **Effort:** 4–8 weeks continuous, prioritized by the reference
mods; it is a catalog, not a single milestone.

### 2.11 Phase 11 - Console, camera, save title and combat (11.1-11.5 closed 2026-12-14)

All five follow-up tasks are closed in game; 11.4 ships generic combat/projectile/crosshair
helpers and 11.5 stays an experimental drive-by/CarTurret probe outside the SDK release (no
CarTurret API is shipped). The detailed entries are in `TASKS.md` §0 and
`docs/gameplay-implementacion.md` §5.45-§5.46.

- **11.1 Console.** The allocated console has a GTABridge title, taller scrollback, an ASCII
  banner and ANSI/VT colours for timestamp, level and plugin context, with fallback to plain
  (`NO_COLOR`, `GTABRIDGE_CONSOLE_STYLE=plain|color`, redirected output, missing VT); the file log
  stays plain. Verified with `mimenu test 11.1-console: PASS`
  (`gtabridge-2026-12-14_180654.log`: title `GTABridge 1.5.0 - GTA Vice City`, banner at the top
  of the console buffer, console mode `0x7`, no escape sequences in the log).
- **11.2 Camera FOV, aim point and weapon mode.** `Camera.FieldOfView`/`ResetFieldOfView`
  (20..150, applied to `CDraw.FOV` after `CGame::Process`), `Camera.AimPoint`/`ResetAimPoint`
  (`CCamera.ThirdPersonChairMultX/Y`, 0..1, defaults 0.53/0.40), `Camera.AimTarget`
  (`UpdateAimingCoors`) and `Camera.SetWeaponMode`/`ClearWeaponMode`/`IsFirstPersonWeaponMode`,
  plus the `CCamera` wrappers and validation tests. Verified with
  `mimenu test 11.2-camera-fov-aim: PASS` (`gtabridge-2026-12-14_180654.log`: FOV 95/55/reset,
  aim point 0.60,0.45/reset, aim target round-trip and queued mode 34 with min 3/max 12 cleared
  to 0).
- **11.3 Save-slot title.** `SaveGame.Title` (lazy `C_PcSave::SaveSlot` detour that patches the
  saved file title, zero padding and additive checksum and refreshes `PopulateSlotInfo`),
  `SetSlotTitle`, `SlotTitle`/`TryGetSlotTitle`, `GetSlotPath`, and the pure `SaveFileFormat`
  reader/patcher (slots 0..7, 1..22 printable chars, 0x30-byte UTF-16LE description). Verified with
  `mimenu test 11.3-save-title: PASS` (`gtabridge-2026-12-14_180654.log`: SaveSlot override,
  existing-slot patch incl. accents, slot table refreshed and the default "Al principio..."
  restored after clearing `Title`).
- **11.4 Generic combat helpers.** `CWeapon` fire methods (0x5D45E0 `Fire`, 0x5D44E0 `FireFromCar`,
  0x5D1140 `FireInstantHit`, 0x5CCF90 `FireProjectile`, shotgun/melee/area/sniper/camera/1st-person
  and static helpers), `CProjectileInfo.MaxProjectiles`, `CBulletInfo.TryAddBullet`, `Combat`,
  `Crosshair`, `Bullet`, `Projectile` and `GameplayRuntime.EntityFromPointer`. The VC
  `FireProjectile` player path needs an aiming camera mode (`RocketLauncher` etc.) and returns
  false otherwise; the test arms and restores `Camera.Mode`. Verified with `mimenu test
  11.4-combat: PASS` (`gtabridge-2026-12-14_185835.log`: crosshair, bullet/projectile
  spawn-tracking-removal, MP5 `Combat.Fire` clip 100->99, `FireInstantHit`, rocket
  `FireProjectile`).
- **11.5 Experimental drive-by/CarTurret probe.** `mimenu test 11.5-driveby-turret: PASS`
  (`gtabridge-2026-12-14_190715.log`: Uzi drive-by left/right from an admiral clips 50->49->48,
  on-foot guard, car crosshair, rocket from `Entity.FromCar` resolved to `Car#769`). The
  `CarTurretProbe` plugin (F8 arm/disarm, F9 report, logs `shot=1 ... clip=30->29`) lives in
  `C:\Users\ete\Documents\GTABridge\CarTurretProbe`, outside the SDK repo/release; the SDK only
  ships the generic helpers. **351 tests; SDK 1.6.0.**

---

## 3. What "done" means (for all phases)

1. **In-game**: the new path is exercised end-to-end, without an AV and with cleanup. "It compiles" does not
   count.
2. **Typed**: no enum or catalog parameter is left as a generic `int`.
3. **With state**: `docs/coverage.json` updated (`Generated` → `Ported` → `Verified`).
4. **With docs**: `docs/comandos-vc.md`, `docs/catalogos-vc.md` and `docs/web/api.json` up to date.
5. **With tests**: `-warnaserror` build, `dotnet test` and `CommandGen --check` clean.
6. **With a useful error**: a misspelled name, a model of the wrong type or a value outside the enum give a
   `GameplayException` with a fix, never a silent `0`.

---

## 4. What is not done (by decision)

- No SCM interpreter, no transpiler, no running someone else's `.cs`/`.cleo`.
- No CLEO ABI: the SDK does not depend on an installed CLEO.
- No ImGui, file, ini, clipboard, bitwise or memory as commands: they are already in .NET, `Memory` or the
  overlay.
- ImGui or a UI toolkit is not integrated: Phase 3 gives **cursor and mouse**; the mod draws its own
  with `Text`/`Game.Hud` or the D3D8 overlay (see §2.3).
- No model ID enums (`Model` resolves by name) and no `SfxMission` enum (they are strings).
- No duplicating `PedType`, `Weather`, `PickupType`, `GarageType` or `BlipColor`.
- No copying the GXT text (only the keys).
- No silent fallback to `0`.
- The **608** SCM commands without a class are not ported: C# already has `if`, `while`, variables and `Math`.

---

## 5. Publishing, versioning and support

- **Public repo** (decision 2026-12-05): the code is published under the MIT license, like the original
  project, so people can read it, use it and star it. The quality gate is kept
  before **every release**: build from a clean clone, zero machine paths, green tests + CI,
  installable release, user documentation, `CHANGELOG`, reporting channel, declared
  compatibility and explicit support status. The project remains **closed to contributions** (no
  `CONTRIBUTING.md` or PRs): Issues, Discussions and its own Discord are the channel for bugs and
  questions.
- **SemVer 2.0** — `AssemblyVersion` fixed at `major.0.0.0`; `AssemblyFileVersion` visible in the
  log; single `<Version>` source in `Directory.Build.props`.
  - **MAJOR:** removing/renaming a public member, changing semantics or the default hooks.
  - **MINOR:** classes, members, events, `Game.*` and support for another build.
  - **PATCH:** fixes to offsets, wrapper, layout, dispatch or log.
  - Deprecation window: `[Obsolete]` in minor N and removal in the next MAJOR.
- **Support cycle**: report with log + `crash-*/` ([`docs/reportar-bug.md`](docs/reportar-bug.md))
  → triage → fix (an AV is fixed by validating pointers, never with `try/catch`) → release with
  `.\release.ps1` ([`docs/build.md`](docs/build.md) §10) → notes for the modder ("what you have to
  do / what is fixed / what breaks").
- **Never in the public repo**: `gta-vc.exe`, Rockstar assets, saves, logs, minidumps,
  `local.props`, `packages/` or third-party binaries without a compatible license.

---

## 6. Documentation

| Topic | Document |
|---|---|
| Repo map, startup, build, conventions and hard rules | [`AGENTS.md`](AGENTS.md) |
| Architecture, deployment and status of the modernization phases | [`docs/arquitectura.md`](docs/arquitectura.md) |
| Class-by-class coverage with offsets and addresses (ground truth) | [`docs/cobertura-vc.md`](docs/cobertura-vc.md) |
| The 14 rules and the confirmed pitfalls | [`docs/gotchas.md`](docs/gotchas.md) |
| `GTABridge.Gameplay` logbook (challenges, blueprints and validations) | [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) |
| The 1,436 natives with opcode, Sanny, class and arguments | [`docs/comandos-vc.md`](docs/comandos-vc.md) |
| Enums, weapons, zones and GXT keys | [`docs/catalogos-vc.md`](docs/catalogos-vc.md) |
| Status of the typed catalog and of the curated catalog | [`docs/coverage.json`](docs/coverage.json) |
| Verification method against `gta-vc.exe` | [`docs/verificacion.md`](docs/verificacion.md) |
| Compatibility (builds, Windows, ASI, Windowed Mode, .NET) | [`docs/compatibilidad.md`](docs/compatibilidad.md) |
| Installing and building (including the C++/CLI loader) | [`docs/instalacion.md`](docs/instalacion.md), [`docs/build.md`](docs/build.md) |
| `Game` facade for new mods | [`docs/fachada-game.md`](docs/fachada-game.md) |
| Internal development tools (tests, smoke, generators) | [`docs/herramientas.md`](docs/herramientas.md) |
| Debugging a plugin (attach, breakpoints, native AV, minidump) | [`docs/depuracion.md`](docs/depuracion.md) |
| Direct3D 8 overlay | [`docs/D3D8Overlay.md`](docs/D3D8Overlay.md) |
| What to attach when reporting a bug | [`docs/reportar-bug.md`](docs/reportar-bug.md) |
| Browsable API reference (GitHub Pages) | [`docs/web/`](docs/web/) |
| Change history | [`CHANGELOG.md`](CHANGELOG.md) |
