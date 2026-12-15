# GTABridge.Gameplay — implementation log

> **Note (2026-12-06):** the names of test mods that appear in this log are the internal harnesses
> with which each phase was validated. They are not part of the release and are not documented as
> examples: the player zip only carries the loader and the runtime.

> **Living document.** Any agent working on `GTABridge.Gameplay` must read it before touching code
> and update it when finishing. The plan and the contract live in [`PLAN.md`](../PLAN.md); here you
> have the real state, the blueprints, the challenges found and what is still to be validated.
>
> **State (2026-12):** **Phase 0 and Phase 1 `Verified` in game.** Phase 0 confirmed the ped with
> M4, the blip, the text and the cleanup. Phase 1 confirmed the territory area in radar/map, the
> capture, the car (`infernus`) and the cleanup of **U** (ped, car and territory blips included).
> **Phase 2 closed in game (2026-12):** `MissionScope` (the taxi, its blip and the model free
> themselves after 6 s), `Roads` (node and heading) and `Zone.At` (`STREET3`, `LEVEL_BEACH`,
> densities 10/12). The **G** tour was closed: `MapObject`, `Pickup`, `Stats`, `Audio`, `Camera`,
> `Fx` and `Hud` are `Verified` (log and visual confirmation). Batch **B** was **closed and
> `Verified`** on 2026-12-03 with demo 0.4.6: `Gang` (9 slots), `Txd` (`intro`), `Phone` (5 presses
> with ring and shake synchronised), `Garage` (`open=True closed=True`) and `Restart`, without AV.
> The only loose end was the cabin ring, which turned out to be the 1880 ms phase of
> `CPhoneInfo::Update` (§5.22), not the reuse. Demo **0.5.3** adds the special vehicle batch with
> **V** (`Rc`, `Heli`, `Boat`, `Plane`, `Tank`) and was **closed and `Verified`** in game on
> 2026-12-03: helicopter, boat, `deaddodo` and tank visible, boat floating after fixing the water
> detection (§5.26) and without AV. Pure tests green (140). **Typed catalogue (Phase 0) closed in
> game** (§5.27, §6.10): `tools/CommandGen`, table of the 1,436 natives, `Native`, 46 enums,
> `Model`/`WeaponModel`/`ObjectModel`/`ZoneKey`/`GxtKey` and the **P** batch of demo 0.6.0,
> validated in game on 2026-12-03 (`gtasdk-2026-12-03_170944.log` and visual revalidation with the
> M4 loaded in `gtasdk-2026-12-03_171725.log`) without AV. The catalogue methods that the demo does
> not exercise remain `Implemented`, not `Verified`.
>
> **Catalogue Phase 2 (cutscenes and remaining classes, PLAN §2.2) closed in game on
> 2026-12-04** (`gtasdk-2026-12-04_113654.log`, demo 0.8.1): §6.14. After that pass,
> `VCGameplayDemo` was reduced to **0.9.0** (minimal example **F9**/**U**) because the tours of
> phases 0–3 clashed with **W**/**A**/**S** and kept old tests mapped on startup.
>
> **F10 cutscene harness (0.9.3) validated in game on 2026-12-04**
> (`gtasdk-2026-12-04_231138.log`): models preloaded, group with 4 hierarchies and all the
> `Cutscene`/`CutsceneObject`/`Debugger` opcodes without AV; the `0525` guard turns an invalid
> name into a `GameplayException` with the component list (§5.33). Only
> `ObjectPath.Start`/`SetSpeed`/`SetPosition` remain `Generated`.
>
> **`dotnet new` template and loose `.cs` example closed in game on 2026-12-05** (§6.16,
> `gtasdk-2026-12-05_120344.log`): the `.cs` is compiled in memory, creates ped + M4 + blip and
> `MissionScope` cleans them after 15 s (`Ped(invalid)`/`Blip(invalid)`). The pass uncovered that
> the game clock goes backwards when loading a save game (§5.34): `GameplayRuntime.NowMilliseconds`
> is now monotonic. `Blip.Remove` accepts the handle `0` (the first of the session).
>
> **Scope:** GTA Vice City **1.0 EN**, net48, x86, C# 7.3. III and SA remain frozen.

---

## 1. Rules for agents

1. **Read first** [`../PLAN.md`](../PLAN.md) and this document.
2. **Do not change L0/L1.** The wrappers (`CPed`, `CVehicle`, `CStreaming`, `Memory`) and the
   `Game` facade keep their signatures. `GTABridge.Gameplay` is additive and lives on top.
3. **A single new namespace:** `GTABridge.Gameplay`.
4. **Do not hide the domain.** `Ped.Create`/`Car.Create` do not ask for models. They check that
   they are loaded and throw an error with the remedy.
5. **No `async`/`Task`** in the game loop. The runtime is `IEnumerator` + `Wait`.
6. **Everything runs on the game thread.** If a new path can be called from another thread, it
   goes through `GameplayRuntime.EnsureGameThread()`.
7. **A native AV is not caught** with `try/catch` in .NET 4: validate pointers, models, pools and
   arguments before calling native.
8. **Every change closes with:**
   `dotnet build GTABridge.Managed.slnf -warnaserror` and
   `dotnet test GTABridge.Tests\GTABridge.Tests.csproj`.
9. **A phase is closed in game**, not just by compiling. If you have not tried it inside
   `gta-vc.exe`, its state is `Implemented`, never `Verified`.
10. **Update this document** with the challenge, the blueprint or the lesson that has appeared.

---

## 2. Current state

| Piece | File | State |
|---|---|---|
| Opcode bridge with typed outputs | `GTABridge/Gameplay/ScriptCall.cs` + `ScriptCommands.cs` | **Verified** (`float`/`int` outputs and conditions) |
| `GameplayException` | `GTABridge/Gameplay/GameplayException.cs` | Implemented |
| Thread guard, clock and pool resolution | `GTABridge/Gameplay/GameplayRuntime.cs` | Implemented (`Ped`, `Car`, `Object`) |
| `Model` / `Streaming` | `Model.cs`, `Streaming.cs` | **Verified** (`male01` already loaded; `infernus` with `Pump` in game) |
| `Script` / `Wait` | `Script.cs`, `Wait.cs` | **Verified** (demo and restart/cleanup) |
| `Ped` | `Ped.cs` | Core and demo subset **Verified**; the rest of the catalogue, `Implemented` |
| `Car` | `Car.cs` | Core and demo subset **Verified**; the rest of the catalogue, `Implemented` |
| `Player` | `Player.cs` | **Verified** (money, health and wanted level read in the demo) |
| `Blip` + `BlipColor` | `Blip.cs` | **Verified** (creation, colour, handle and `Remove`) |
| `MapObject` | `MapObject.cs` | **Verified** in the tour: `barrel1` created with position and cleaned up; the rest of the catalogue, `Implemented` |
| `Sphere` / `Pickup` | `Sphere.cs`, `Pickup.cs` | `Sphere` **Verified**; `Pickup.CreateMoney`, blip and cleanup **Verified** in the tour; collection and the rest of the catalogue, `Implemented` |
| `World` / `Clock` / `Camera` / `Fx` | `World.cs`, `Clock.cs`, `Camera.cs`, `Fx.cs` | `World.GroundZ` and `Clock` **Verified**; `Camera.Shake`/`IsPointOnScreen` and `Fx.Corona` **Verified** visually in the tour |
| `Text` / `Hud` | `Text.cs`, `Hud.cs` | `Text` core **Verified**; `Hud.ShowHelp` **Verified** visually in the tour |
| `Stats` / `Audio` | `Stats.cs`, `Audio.cs` | `Stats` (reads) and `Audio.PlayMissionPassedTune` **Verified** in the tour; writes and the rest of the catalogue, `Implemented` |
| `Territory` / `TerritoryManager` | `Territory.cs`, `TerritoryVisual.cs` | **Verified**: area in radar/map, capture, blips and cleanup |
| `Blip` (handle/index) | `Blip.cs` | **Verified**: packed handle separated from the slot and `Remove` |
| `MissionScope` + `ScriptContext` | `MissionScope.cs`, `ScriptContext.cs` | **Verified** in game: the taxi, its blip and the model disappeared after 6 s without `Delete`; `CleanupMode.MarkAsNoLongerNeeded` and `Keep` per entity verified on 2026-12-04 (§6.15) |
| `Roads` / `Zone` | `Roads.cs`, `Zone.cs` | **Verified**: `Roads` returned a node and heading (107°) and `Zone.At` the real info-zone (`STREET3`, `LEVEL_BEACH`, densities 10/12). The zone `Set*` commands remain `Implemented` |
| `Gang` / `Garage` / `Restart` / `Phone` / `Txd` | `Gang.cs`, `Garage.cs`, `Restart.cs`, `Phone.cs`, `Txd.cs` | **Verified** (batch **B**, demo 0.4.6: 9 `Gang` slots, `Txd intro`, 5 `Phone` presses with ring and shake synchronised, `Garage` type 19 with `open=True closed=True` and `Restart` without AV) |
| `Rc` / `Heli` / `Boat` / `Plane` / `Tank` | `SpecialVehicles.cs` | **Verified** (batch **V**, demo 0.5.3, `gtasdk-2026-12-03_103126.log`: RC 010C/0409/046E/04DB, heli 04A2/0564, boat 02D3/0323/02D4, plane 04D2 and tank 0493, without AV) |
| `Cutscene` / `CutsceneObject` / `Debugger` | `Cutscene.cs`, `CutsceneObject.cs`, `Generated/Commands/*.g.cs` | **Verified** on 2026-12-04 (demo 0.9.3, `gtasdk-2026-12-04_231138.log`): model preload, `Load`/`Start`/`Clear`, `SetAnim`, `AttachToBone`/`Component`/`Vehicle`, heli dust and `Debugger` without AV; `AttachToComponent` validates the name (§5.33). `ObjectPath.Start`/`SetSpeed`/`SetPosition` remain `Generated` |
| Vertical example | *(removed)* | **Verified** up to demo 0.8.1 (phases 0–3 with **U T C R G B V P F Y X N M Q S E A W**); since 0.9.0 it was a minimal example **F9**/**U**, and the `VCGameplayDemo` project was removed from the repo on 2026-12-12 (the logs remain the evidence) |
| Pure tests | `GTABridge.Tests/GameplayTests.cs` | Green (134 total cases, 18 of gameplay) |

**Phase 1 closed in game (2026-12).** The demo confirmed the territory area in radar/map
(fill with alpha and edge), the capture after leaving/entering, the car with explicit streaming and
the complete cleanup with **U**: ped, car, its blips, the area and the territory blip. It also
confirmed that a car created separately by `VCVehicleSpawner` (the red `infernus` in the capture) is
not touched, which is correct: each mod cleans up its own.

What remains for the following phases is to migrate the catalogue to `tools/CommandGen` and to
exercise in game the classes that the demo does not touch (`MapObject`, `Pickup`, `Stats`, `Audio`,
`Fx`, `Camera`, `Hud`, `Gang`, `Garage`, `Restart`, `Phone`, `Txd`, `Rc`...). The signature of each
opcode is contrasted with the Sanny Builder VC library (see §4.9), but the real validation is still
in game (rule 9).

**Phase 2 closed in game (2026-12).** The new batch (`MissionScope`, `Roads`, `Zone`, `Gang`,
`Garage`, `Restart`, `Phone`, `Txd`, `Rc`/`Heli`/`Boat`/`Plane`/`Tank`) compiles and the pure tests
pass. `MissionScope` is the central piece: the entities, blips and models created inside a
`using (MissionScope.Begin(...))` clean themselves up, per script, without `finally`. The **R** pass
confirmed the taxi at the node, the automatic cleanup after 6 s and the real zone (`STREET3`); the
`Zone.At` bug taking a pointer for an index was documented in §5.18. `Gang`, `Garage`,
`Restart`, `Phone` and `Txd` were closed in batch **B**; the special vehicles were closed in
the **V** pass of 0.5.3 (§6.9).

---

## 3. File map

```
GTABridge/Gameplay/
  GameplayException.cs   errors with a remedy (model, stale handle, thread, missing model)
  GameplayRuntime.cs     game thread, clock, ResolvePed/Vehicle/Object, HandleFor
  ScriptCall.cs          Run/Condition/Call + IntAt/FloatAt over the opcode bridge
  Model.cs               name <-> id, type, IsPed/IsVehicle/IsLoaded
  Streaming.cs           RequestModel / HasModelLoaded / LoadModel / ReleaseModel
  Ped.cs                 handle and ped catalogue: health, weapons, tasks, car, conditions
  Car.cs                 handle and vehicle catalogue: health, colours, AI, checks, blip
  Player.cs              player: money, wanted level, control, weapons, skin, warps
  MapObject.cs           dynamic objects: create, move, physics, rotation, delete
  Blip.cs                BlipColor/BlipDisplay + coord, entity, pickup and short-range blips
  Sphere.cs              ADD_SPHERE / REMOVE_SPHERE
  Pickup.cs              CREATE_PICKUP / CREATE_PICKUP_WITH_AMMO / CREATE_MONEY_PICKUP
  World.cs               time, weather, density, ground, line of sight, explosions, area
  Clock.cs               hour, minutes, store/restore, time scale
  Camera.cs              restore, point at, fix, zoom, shake, fade, widescreen
  Text.cs                Print/PrintBig/PrintHelp/Clear + numbers
  Hud.cs                 radar, timers, counters, flash, help
  Stats.cs               persistent counters and progress
  Audio.cs               one-off sounds and loops
  Fx.cs                  explosions, coronas, gun flash, particles
  Territory.cs           Territory + TerritoryManager (capture, owner, blips)
  MissionScope.cs        automatic per-script cleanup of entities, blips and models
  ScriptContext.cs       script in progress (ambient, per thread) to isolate scopes
  Roads.cs               RoadNode/StraightRoad and traffic graph queries (Sanny's Path)
  Zone.cs                DayOrNight, ZoneInfo, queries and zone density
  Gang.cs                GangId and gang relations
  Garage.cs              GarageType, property purchase and garage state
  Restart.cs             hospital/police, override of the next respawn
  Phone.cs               public phones (grab, ring on/off)
  Txd.cs                 HUD texture and sprite dictionaries
  SpecialVehicles.cs     Rc, Heli, Boat, Plane, Tank
  Script.cs              coroutine runtime, watchdog, restart, shutdown
  Wait.cs                Wait.Frames / Ms / Until / While
```

The SDK `.csproj` compiles any `.cs` under `GTABridge\`: there is no `Compile` list to
maintain. The test demos (`VCGameplayDemo`, `VCGameDemo`, `VCGlobalVarDemo`, `VCTest`,
`VCTrainer` and `VCVehicleSpawner`) were removed from the repo and from
`GTABridge.Managed.slnf` on 2026-12-12; `-t:Deploy` now only copies `GTABridge.dll` and
`GTABridge.Smoke.net.dll`.

---
## 4. Blueprints

### 4.1 Opcode bridge: why the diff is no good and how it works now

The old bridge (`Scripting.Invoke`) executed the opcode and detected the outputs by comparing
`ScriptParams` before and after. It had two defects:

1. **It lost the `float`s**: `ReadScriptParams` read `int` and built `ScriptParam(int)`, which sets
   `FloatValue = 0`.
2. **It did not distinguish an output from an argument that changed**, and an output with the same
   value as before was not detected.

The new bridge is explicit. The wrapper puts a `LocalVar` in the argument list, the game
writes there and it is read by index:

```csharp
int[] locals = ScriptCall.Run(
    ScriptCommands.CREATE_CHAR,
    (int)type, model.Id,
    position.X, position.Y, position.Z,
    new LocalVar(0));           // output: slot 0 of the 16 locals

int handle = ScriptCall.IntAt(locals, 0);
```

`Scripting.Invoke(short, object[], out int[] localVars)` does the work:

1. Encode the command with `BuildCommand` (SCM tags 1–6 + 8-byte string).
2. Under `lock (Sync)`, zero the private `CRunningScript` and the command buffer.
3. Execute `ProcessOneCommand`.
4. Return `CondResult` and `script.LocalVars` (16 `int`s).

Bridge rules:

- The locals are zeroed on **every** call: a wrapper cannot assume that a slot keeps the value from
  the previous call.
- Use different slots for different outputs (`0`, `1`, `2`...). There is no automatic assignment.
- `float`s are read with `ScriptCall.FloatAt`, which reinterprets the bits; do not convert them with
  `(float)int`.
- The bridge uses a private script, not a mission: `UseMissionCleanup = false`. The entities
  created are not cleaned up on their own; for that there is `Ped.Delete`/`Car.Delete` or the
  `using` of `MissionScope` (later phase).

### 4.2 Handles: `Ped`, `Car`, `Blip`

Handles are `readonly struct` with three things:

```csharp
private readonly bool _bound;   // was it really constructed? The default is invalid.
public readonly CPed Raw;       // escape hatch to the wrapper
public readonly int Handle;     // SCM handle for the opcodes
```

`_bound` exists because a `default(Ped)` has `Handle == 0`, and slot 0 of the pool can be
a live ped. Without `_bound`, an unassigned handle would look valid. It is the same trap as an
`IntPtr.Zero` that is interpreted as address 0.

`Exists` validates **pointer and pool**:

```csharp
CPool pool = CPools.PedPool;
IntPtr pointer = pool.GetAtRef(Handle);
if (pointer == IntPtr.Zero && Handle < pool.m_nSize)
    pointer = pool.GetAt(Handle);       // in case the handle is an index, not a ref
return pointer != IntPtr.Zero && (Raw == null || pointer == Raw.BaseAddress);
```

- `GetAtRef` uses the layout `(index << 8) | flagByte`.
- `GetAt` is the fallback in case the build delivers only the index.
- Comparing with `Raw.BaseAddress` detects a recycled slot: the handle no longer points to the same
  ped.

`Ped.From(CPed)` computes the handle with `CPools.PedPool.GetRef`; if the pointer is not in the
pool, it leaves `Handle = -1` and `Exists` falls back to `Raw.IsValid`.

### 4.3 Streaming: the rule that is not hidden

The order is always Sanny's:

```csharp
Streaming.RequestModel(Model.Male01);
Streaming.Pump();                      // LOAD_ALL_MODELS_NOW (0x038B)
var ped = Ped.Create(Model.Male01, pos);
```

or, inside a `Script`:

```csharp
yield return Streaming.LoadModel(Model.Male01);
```

`LoadModel` is not magic: it requests the model and returns a `Wait.Until` that, on every frame,
**processes the streaming queue** (`Pump`) until the model is in memory. The game does not load
only the requests made by SCM: if the queue is not pumped, `HasModelLoaded` stays
`false` forever. `Ped.Create` and `Car.Create` do **not** call `RequestModel`; they check
`CStreaming.HasModelLoaded` and throw:

```text
Ped.Create: model male01 is not loaded.
        Inside a Script: yield return Streaming.LoadModel("male01");
        Outside: Streaming.RequestModel("male01");
        Streaming.Pump(); then check Streaming.HasModelLoaded("male01").
```

This is deliberate: the modder sees the domain and learns the pattern, instead of a `Create` taking
30 frames and returning `null` with no explanation.

### 4.4 `Script` runtime: states, `Wait` and cleanup

`Script` derives from `VCPlugin` and implements `IPlugin`, so the loader discovers it without
changes in `GTABridgeLoader/`. The loader calls `OnTick` once per frame on the game thread.

States:

```
_started = false  -> first OnTick: Main() and Push
_started = true   -> Step(): MoveNext until a Wait or until finishing
_finished = true  -> OnTick does nothing
```

`Step` keeps a stack of `IEnumerator` for nested coroutines:

- `yield return null` → `Wait.Frames(1)`, that is, `wait 0`.
- `yield return Wait.Frames(n)` → waits `n` script frames.
- `yield return Wait.Ms(ms)` → waits `ms` of `CTimer.TimeInMilliseconds` (pauses with the game).
- `yield return Wait.Until(pred)` / `Wait.While(pred)` → evaluates the predicate once per frame.
- `yield return otroIEnumerator` → pushes it; when it finishes, the parent continues on the same tick.
- Anything else → `GameplayException` with the list of what is supported.

**Watchdog:** `Step` limits to 256 continuations per frame. It cannot interrupt a synchronous loop
of the user (`while (true) { }` without `yield`), but it does detect a chain of nested coroutines
that does not wait. The rule for the modder: **every long loop carries a `yield`**.

**Cleanup:** on finishing, failing or stopping the coroutine (`Stop`), `ClearRoutine()` does
`Dispose` of each `IEnumerator`. That runs the user's `finally` blocks, which is where peds, cars
and blips are deleted. Without `Dispose`, a normal stop would skip the cleanup. Before
`OnScriptStopped`, `NotifyStopped` closes the `MissionScope`s that script left open
(§4.10): even if the modder forgets the `using` or a `yield break` skips the `finally`, the mission
does not leak entities.

**Restart/load:** `GameEvents.InitGame` (new game) and `GameEvents.RestartGame` (load
save game) invalidate the coroutine: the stack is emptied **without** `Dispose`, `_started = false`
is set and the next tick calls `Main` again. The `finally` blocks are not run because a `finally`
with opcodes during the reinitialisation of pools and script space is an AV risk; the previous
world no longer exists. Cleaning its own state goes in `OnRestart`. The old handles become stale;
`Exists` detects them. `GameEvents.GameGeneration` counts worlds: if a `Script` did not receive the
event (for example because the catalogue was muted), `OnTick` sees that the generation changed and
restarts the coroutine before touching anything.

**ExitGame:** the coroutine is not `Dispose`d either. A `finally` that touches the renderer or the
font during `CGame::Shutdown` is an AV; the shutdown cleanup belongs to `Shutdown`, where the
mod decides. Note: `CGame::Shutdown` is **not** just "closing the game"; it also runs when going
back to the menu. The plugin is not unloaded, so the next session restarts `Main` (§5.35).

### 4.5 Game thread

`GameplayRuntime` learns the thread id on the first `GameEvents.GameProcess` or
`RestartGame`. Afterwards:

- **Debug:** `EnsureGameThread` throws `GameplayException` if called from another thread.
- **Release:** warns once with `Diagnostics.Once` and continues (compatibility with mods that
  already called opcodes from other threads).

Before learning the thread, the first caller is adopted. That keeps the pure tests (which have no
game) working and avoids false positives at startup. **Adoption does not mark the runtime as
attached:** `IsAttached` only becomes `true` when a real `GameProcess`/`RestartGame` arrives. It
is the difference between "I know which thread you are" and "there is a `gta-vc.exe` behind this
with pools and `CTimer`"; without it, a test that called `EnsureGameThread` made the next
`MissionScope.Cleanup` read game addresses (see §5.17).

### 4.6 Creating entities: opcode vs native

- **`Ped.Create`** uses `CREATE_CHAR` (0x9A). It is the game's path: it picks the correct class,
   registers the ped in the pool and returns an SCM handle. We validate the model, the type and the
   load beforehand.
- **`Car.Create`** uses `CVehicle.Create` (the SDK's native factory), which picks the correct
   subclass (`CAutomobile`, `CBike`, `CBoat`, `CHeli`, `CPlane`, `CTrain`) and then `CWorld.Add`.
   It does not imitate `CREATE_CAR`, which sends the `plane`s to `CAutomobile` and blows up (rule 11
   of AGENTS).
- **`MapObject.Create`** uses `CREATE_OBJECT` (0x107); **`Pickup`** and **`Sphere`** use their
   opcodes because there is no equivalent native factory. All of them validate model/load first.

### 4.7 Blips: the creation-frame trap

`Blip.Exists` reads `CRadar::ms_RadarTrace[i].m_bInUse`. The game does not set that byte to 1 until
the next frame, so a freshly created blip looked like `Blip(invalid)` even though the radar was
drawing it. The handle stores `_createdFrame = CTimer.FrameCounter` and `Exists` grants
one frame of grace:

```csharp
if (CTimer.FrameCounter <= _createdFrame + 1)
    return true;
return CRadar.GetTrace(Index).m_bInUse != 0;
```

The `_bound` field is still mandatory: `default(Blip)` must not look valid. The same
rule applies to any new handle that relies on a state the game updates on the
next tick.

### 4.8 `Territory` and `TerritoryManager`

The mechanics of the old `VCTerritory` mod are now a normal class; the drawing lives apart:

- `Territory` stores `Name`, bounds, `Owner`, `CaptureProgress`, `CaptureSeconds`,
  `DecayFactor` and `RequireEntry`. `Update(position, deltaSeconds)` returns
  `Entered/Left/Capturing/Decaying/Captured` and fires `Captured`.
- `Territory.CreateAround` creates a square; `Territory.FromZoneAt` reads the real info-zone with
  `CTheZones.FindInformationZoneForPosition` and the `CZone` (stride 0x38, `float` bounds).
- `TerritoryManager` updates several territories with a single `Update`, forwards `Captured`,
  creates/removes blips and exposes `PlayerOwned`/`EnemyOwned`.
- `RequireEntry` reproduces the mod's behaviour: appearing inside does not capture; you have to
  enter from outside. The first call to `Update` only initialises the state.
- **Overlay (radar/map):** `TerritoryVisual` (internal) subscribes to `GameEvents.DrawHud` and
  `GameEvents.DrawMenuMap` the first time a territory calls `ShowOverlay()`. It draws the
  real area (`MinX..MaxY`) clipped to the radar circle and projected onto the big map, with
  `FillColor`/`EdgeColor` (alpha included) and an optional border. The radar rotates with the
  camera and the map uses the space of `CRadar::InitFrontEndMap`; there is no hook for
  `DrawYouAreHereSprite` and no D3D8 fallback.
- `TerritoryManager.AddAround` enables the overlay by default; `Add` leaves it off unless
  requested. `Dispose`/`Remove` turn off overlay and blip.
- The 3D border with `C3dMarkers` and the capture particles were **not** ported: they are
  presentation extras and do not affect the logic.

### 4.9 Catalogue signatures: the Sanny Builder VC library

The new catalogue was written by hand, but every signature was contrasted with
`library.sannybuilder.com` (`vc/vc.json`): name, id, input and output parameters. The encoding
rule is the bridge's:

1. First the inputs, in the library's order.
2. Then the outputs, each one with a different `LocalVar`.
3. `float` is passed as `float` (tag 6); `bool` as `byte`; enums as `int`.
4. Conditions are executed with `ScriptCall.Condition`, not with `Run`.

The Sanny JSON **is not copied into the repo** (licence); it is only used as a signature reference.
If a signature is not clear, it is not implemented: a method less is preferable to an opcode that
corrupts arguments.

### 4.10 `MissionScope`: per-script cleanup, without `finally`

The classic Sanny pattern is to create cars, peds and blips and delete them by hand at the end. If
the script fails, is cancelled or the modder forgets a line, the session is left with garbage.
`MissionScope` collects what is created inside a block and cleans it up on its own:

```csharp
using (MissionScope.Begin("Taxi"))
{
    yield return Streaming.LoadModel(Model.Taxi);
    Car taxi = Car.Create(Model.Taxi, Roads.GetClosestCarNode(pos).Position);
    taxi.AddBlip(BlipColor.Yellow);
    ...
}   // taxi, blip and model released; there is no finally
```

Pieces:

- **`ScriptContext`** stores the `Script` in progress in a `[ThreadStatic]`. `Script.OnTick` and
  `Script.Shutdown` enter with `using (ScriptContext.Enter(this))`, so any nested `Create`
  knows which script it belongs to. The game is single-threaded: the `ThreadStatic` is not a
  concurrency model, it only prevents a scope from capturing the work of another script running on
  the same tick.
- **Automatic registration.** `Ped.Create`, `Car.Create`, `MapObject.Create`, all the `Blip`
  paths, `Sphere.Create`, `Pickup.Create*` and `World.CreateFire` call `MissionScope.Track`;
  `Streaming.LoadModel` registers the model **only if it was not loaded before** (the scope never
  unloads a model it did not request).
- **Ownership per script.** `ActiveScopes` is a list with a lock; `Begin` stores
  `ScriptContext.Current` as owner and `Current`/`ScopeForCurrentContext` look for the last scope
  of *that* owner. A `Create` made by script B never falls into the scope of script A.
- **Nesting.** Several scopes of the same script close from the inside out:
  `ActiveScopes` is traversed backwards and `Dispose` is idempotent.
- **Cleanup order.** First the `OnCleanup` callbacks (they can still inspect the
  entities), then blips, cars (before their occupants), peds, objects, pickups, spheres,
  fires and finally the models. Every deletion goes in its own `try/catch`: a failure does not
  prevent cleaning the rest.
- **No `finally` in the example.** The automatic close when the script finishes (`CleanupForScript`)
  covers the case where the `using` is inside a coroutine that gets cancelled.
- **Restart/exit.** `MissionScope` subscribes once (static constructor) to
  `RestartGame`/`ExitGame`; in that case it sets `_worldGone`, empties the lists and **does not call
  opcodes**, because the pools and the world are no longer the same. Later `Create`s start
  new scopes.
- **Outside the game.** If `GameplayRuntime.IsAttached` is false (pure tests) or `Game.IsPlaying`
  is false (menu), the scope runs only the callbacks and drops the references: it never touches
  game memory.
- **Two lifecycles, chosen per scope or per entity.** The default is still deleting on the
  spot (`Delete`/`Remove`/`ReleaseModel`): it is deterministic, it is visible on the next frame and
  it does not depend on streaming or traffic. `MissionScope.Begin(name, CleanupMode)` accepts
  `CleanupMode.MarkAsNoLongerNeeded`, which uses `MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED`
  (`01C2`–`01C4`): the entity stays and the game recycles it when the player moves away, as
  a Sanny mission does. `Keep(ped/car/objeto)` chooses that behaviour for a specific entity
  inside a `Delete` scope. Models always use
  `MARK_MODEL_AS_NO_LONGER_NEEDED` because it is the only unload opcode VC exposes; blips,
  spheres, pickups and fires are always deleted because they have no equivalent.

**When not to use it.** `Garage` has no delete opcode in VC; it is session state and is not
registered. The same goes for the global changes of `Zone`, `Gang` and `Restart`: the scope cleans
entities, it does not undo global adjustments.

---
## 5. Challenges and lessons

### 5.1 `float` outputs were lost

- **Symptom:** a command that returns a `float` (coordinates, timer) gave `0` when read with
  `CommandResult.GetOutput<float>`.
- **Cause:** `ReadScriptParams` built `ScriptParam(int)`, which leaves `FloatValue = 0`.
- **Solution:** `ScriptParam.FromRaw(int)` keeps the bits and interprets them as IEEE-754; the
  new bridge reads explicit `LocalVars` and `FloatAt` reinterprets.
- **Rule:** an output is declared with `LocalVar`; it is not guessed by diff.

### 5.2 The SCM handle is not always `(index << 8) | flag`

- **Symptom:** after `CREATE_CHAR`, `CPools.PedPool.GetAtRef(handle)` could return zero.
- **Cause:** there are two possible layouts depending on the build/context: ref with generation or
  flat index.
- **Solution:** `ResolvePed`/`ResolveVehicle` try `GetAtRef` and, if it fails, `GetAt`; `Exists`
  does the same.
- **Rule:** do not hardcode the handle layout; always go through `GameplayRuntime` or
  `Exists`.

### 5.3 A `default(Ped)` looked like a live ped

- **Symptom:** an unassigned handle (`Ped ped = default;`) could return `Exists == true` if
  slot 0 was occupied.
- **Cause:** the default `Handle` is `0`, which is a valid index.
- **Solution:** `_bound` field; the default is invalid and `Exists` cuts before touching the pool.
- **Rule:** any new handle (`Blip`, `Sphere`, `Pickup`...) carries `_bound`.

### 5.4 Stopping the coroutine did not run the `finally` blocks

- **Symptom:** when finishing or cancelling a script, its own ped and blip stayed alive.
- **Cause:** emptying the `IEnumerator` stack does not call `Dispose`; the `finally` blocks do not run.
- **Solution:** `ClearRoutine()` does `Dispose` of each enumerator and logs if a `finally`
  throws. On `RestartGame`/`ExitGame` it is emptied without `Dispose` on purpose (see §4.4).
- **Rule:** to stop hot use `Stop`/`ClearRoutine`; for game restarts, clean your own
  state in `OnRestart` and do not call opcodes from a restart `finally`.

### 5.5 `CREATE_CHAR` needs a coherent `PedType`

- **Symptom:** a ped with the wrong type might not have the expected behaviour (police,
  gang, special).
- **Cause:** the model does not always imply the script type; `CREATE_CHAR` receives both.
- **Solution:** `Ped.Create(model, pos)` infers `PedType` from `CPedModelInfo.PedType`;
  `Ped.Create(PedType, model, pos)` is the literal form to force one.
- **Rule:** if the Sanny script passed an explicit type, use the overload with `PedType`.

### 5.6 The model name is format-sensitive

- **Symptom:** `CModelInfo.GetModelInfo("MALE01")` might not find the model.
- **Cause:** the `.ide` uses lowercase names.
- **Solution:** `Model.Find` does `ToLowerInvariant()` before resolving.
- **Rule:** accept human names, normalise before calling native.

### 5.7 `-warnaserror` and the Release guard

- **Symptom:** a field used only in the `#else` branch of `#if DEBUG` generated CS0169 and broke
  CI.
- **Cause:** the Debug compiler does not see the use.
- **Solution:** in Release `Diagnostics.Once` is used; there is no field shared between branches.
- **Rule:** compile both configurations before considering a diagnostics change closed.

### 5.8 `Script` starts in the menu, not in the session

- **Symptom:** the first version could call `Game.Player` in the menu.
- **Cause:** `OnTick` starts as soon as the plugin loads, and in VC that is the menu.
- **Solution:** the example starts with `yield return Wait.Until(() => Game.IsPlaying)`.
- **Rule:** every `Script` that touches the world waits for `Game.IsPlaying`; the runtime does not
  enforce it so as not to break UI/menu scripts.

### 5.9 Degrees in L2, radians in L0

- **Symptom:** a car created with `heading = 90` faced the wrong way.
- **Cause:** Sanny uses degrees; `CPlaceable.SetHeading` uses radians.
- **Solution:** `Car.Create`, `Car.SetHeading` and `Ped.SetHeading` take degrees and convert.
- **Rule:** the task API speaks degrees; if you go down to `Raw`, they are already radians.

### 5.10 `CVehicle.Create` + `CWorld.Add` is not the same as `CREATE_CAR`

- **Cause:** `CREATE_CAR` creates a `CAutomobile` for everything that is not a boat/bike; a `plane`
  blows up.
- **Solution:** the `CVehicle.Create` factory picks the subclass from the `.ide` type; then it is
  added to the world with `CWorld.Add`.
- **Rule:** do not reimplement `CREATE_CAR`; use the factory and document the `createdBy`.

### 5.11 A freshly created blip looked invalid

- **Symptom:** the log said `blip Blip(invalid) añadido`, but the blip appeared on the radar.
- **Cause:** `m_bInUse` is written on the next frame; `Exists` queried it on the same one.
- **Solution:** `_createdFrame` + one frame of grace in `Blip.Exists` (§4.7).
- **Rule:** do not confuse "the game has not marked it yet" with "it does not exist".

### 5.12 `RequireEntry` and the first update

- **Symptom:** a `Territory` test captured on appearing inside, when the mod's rule was
  to capture only after entering from outside.
- **Cause:** the first call to `Update` set `_entered = true` without distinguishing "first
  frame" from "edge crossing".
- **Solution:** `_initialized`; the first call only records `_wasInside`. The
  outside→inside crossing is what sets `_entered = true`.
- **Rule:** a transition state needs to know whether there was a previous frame.

### 5.13 Opcodes with outputs: order matters

- **Symptom:** reading an output in the wrong slot returned garbage or a `float` 0.
- **Cause:** SCM writes the outputs after the inputs, in signature order; there is no
  automatic assignment.
- **Solution:** `ScriptCall.Run` + explicit `LocalVar`s (`0`, `1`, `2`...) and `FloatAt` for the
  `float`s. The signatures were contrasted with Sanny's `vc.json` before writing them.
- **Rule:** an output is declared; it is never guessed by reading `ScriptParams` by diff.

### 5.14 `LoadModel` kept waiting for the `infernus`

- **Symptom (real session):** `male01` appeared, but when pressing **C** the log said
  `pidiendo infernus...` and the script never advanced; **T** and **U** did not respond either.
- **Cause:** `Streaming.LoadModel` only did `CStreaming.RequestModel` and waited for
  `HasModelLoaded`. The game does not process the SCM request on its own: you have to call
  `LOAD_ALL_MODELS_NOW` (`CStreaming.LoadAllRequestedModels`). `male01` worked because it was
  already loaded when the session started, so the bug stayed hidden in Phase 0.
- **Solution:** `Streaming.Pump()` processes the queue and `LoadModel` pumps it on every frame of
  the `Wait.Until`; after 15 s it throws `GameplayException` with the id and the
  `LoadState` instead of waiting forever. The path was already tested in `Game.SpawnVehicle`
  (request + pumping).
- **Rule:** a request is not a load. If the game has an explicit queue, the helper must
  pump it and the `Wait` needs a timeout with diagnostics.

### 5.15 `Blip.Remove` did not delete: the handle is not the index

- **Symptom (real session):** the territory blips were visible, but **U** did not remove them;
  `Territory.ShowBlip` said it had created them and they never disappeared.
- **Cause:** `CRadar::SetCoordBlip` returns a **packed handle**
  `(counter << 16) | slot`, not the index of `ms_RadarTrace`. The wrapper stored that value in
  `Index` and used it for everything:
  - `GetTrace(Index)` read outside the array (32 entries) → `Exists` lied.
  - `Territory.ShowBlip` did `_hasBlip = _blip.Exists`, which gave `false`, so
    `HideBlip` never called `Remove`.
  - Even calling it, `ClearBlip`/`ChangeBlip*` need the full handle; the slot index
    only works if the packed counter matches.
- **Solution:** `Blip` stores `Handle` (full, for `ClearBlip`/`ChangeBlip*`) and `Index`
  (`Handle & 0xFFFF`, to read the trace). `Exists` validates `Index < 32`; `ShowBlip` uses
  `Handle != 0`. `Equals`/`GetHashCode` use `Handle`.
- **Rule:** an opaque handle is stored as is and kept separate from the internal index; they are not mixed.
### 5.16 The territory had no visible area

- **Symptom (real session):** **T** said "territory created" but there was only a blip; neither
  radar nor map showed the area, and the real size could not be judged.
- **Cause:** Phase 1 ported the logic of `VCTerritory` but left out its renderer. A coordinate blip
  is not an area.
- **Solution:** `TerritoryVisual` recovers the radar and the map from the historical mod: it
  transforms the four corners with `CRadar`, clips to the radar circle (Sutherland-Hodgman),
  projects the map with the space of `InitFrontEndMap` and draws fill/border with `CSprite2d`. The
  colours and alpha are properties of the territory (`FillColor`, `EdgeColor`, `AutoColors`,
  `DrawBorder`).
- **Rule:** a mechanic with a visual representation includes its renderer; if it is separated, the
  logic object must still work without it, but the example has to show the area.

### 5.17 The testhost hung when mixing `Territory` and `MissionScope`

- **Symptom:** each `GameplayTests` test passed on its own, but the whole class hung
  `testhost.net48.x86.exe` (and sometimes another random test of the suite fell). The last test
  "running" changed between passes.
- **Cause:** `GameplayRuntime.EnsureGameThread` adopted the first thread that called and stored it
  in `_gameThreadId`. `IsAttached` was derived from that field, so the first test that touched a
  path with `EnsureGameThread` (`Territory.ShowOverlay`) turned the test process into "game
  attached". Afterwards, `MissionScope.Cleanup` saw `IsAttached == true` and evaluated
  `Game.IsPlaying`, which reads `CPools::Players` at the fixed VC addresses. In the testhost there is
  no `gta-vc.exe` behind: native AV, which .NET 4 does not catch with `try/catch` (rule 13).
- **Solution:** separate "known thread" from "engine attached". `_attached` is only set by
  `CaptureGameThread`, which only runs from `GameEvents.GameProcess`/`RestartGame`;
  `IsAttached` and `GameplayRuntime.NowMilliseconds` use `_attached`, and the adoption of
  `EnsureGameThread` only enables the thread check.
- **Test:** full `dotnet test` green (128), including `GameplayTests` in a single pass.
- **Rule:** an "I am inside the game" flag cannot be inferred from "someone called first";
  only a real engine event proves it. In pure tests, no path must evaluate
  `Game.IsPlaying` or `CTimer`.

### 5.18 `FindInformationZoneForPosition` returns a pointer, not an index

- **Symptom:** on the first **R** pass, the mission started, the taxi appeared at the node and
  cleaned itself up, but the text said `zona (desconocida)` on a normal street (x≈73, y≈-856).
  `Zone.At` returned `ZoneInfo(invalid)`.
- **Cause:** `CTheZones::FindInformationZoneForPosition` (0x4DD160) returns a `CZone*` (for
  example `0x862658 = 0x862508 + 6*0x38`, `&InfoZoneArray[6]`). The new wrapper declared it
  `int` and `Zone.At` treated it as an index: the value `0x86xxxx` always fell outside
  `TotalNumberOfInfoZones` and `default` was returned. The trap **was already documented** in
  `arquitectura.md` §6 and `gotchas.md`; the `Gameplay` wrapper reintroduced it when writing the
  memory signature.
- **Solution:** `FindInformationZoneForPosition` returns `CZone`; `Zone.At` reads
  `zoneinfoDay`/`zoneinfoNight` and picks the `ZoneInfoArray` slot with the same day/night cut-off
  as the game (`8..19` = day). Along the way, `CZone` names that did not match
  the real struct were fixed (`type`, `level`, `zoneinfoDay/Night`, `child/parent/next`), plus
  `FindAudioZone` (returns a `short` index into `AudioZoneArray`, not a `CZone*`) and
  `Territory.FromZoneAt`, which worked around the bug with a `valor > 0x10000` heuristic.
- **Test:** build and tests green; in game, the log went from `zona (desconocida)` /
  `LEVEL_GENERIC` to `zona STREET3` / `LEVEL_BEACH` with densities `10/12` (same position, 18:21 →
  18:35). Detail in §6.6.
- **Rule:** the return type of each native function is confirmed in reVC, not in the plugin-sdk
  header nor in the memory of a previous batch. A pointer treated as an index compiles and is only
  noticed in game.

### 5.19 A raw `string` in `ScriptCall` throws `NotSupportedException`

- **Symptom:** when pressing **H** (the batch key at that time), the script reached
  `Txd.LoadDictionary("fronten1")` and died with
  `System.NotSupportedException: 'System.String' has no script command representation`
  (log 2026-12-02 19:22). The game stayed alive; only the demo stopped.
- **Cause:** script opcodes do not accept .NET `string`: the argument has to be a
  `ScriptString` (8 fixed bytes, no tag). `Txd.LoadDictionary`/`LoadSprite` passed `string`
  directly. Reviewing the same signature revealed the same fault in **all** the `Zone` commands
  with a GXT key (`IsPlayerIn`, `IsPedIn`, `GetRandomChar`, `SetCarInfo`, `SetPedInfo`,
  `SetCivilianCarInfo`, `SetGroup`): they would have thrown the same exception as soon as they
  were used. `Text`/`Hud` already did it right.
- **Solution:** `Txd` and `Zone` wrap the name in `ScriptString` through a helper that validates
  before touching the game: empty or more than 7 characters throws `GameplayException` with the
  reason (SCM strings are 7 characters + terminator; `fronten1` is 8 and would have been truncated
  to `fronten`). The demo now uses `intro`, which fits. Two pure tests were added (130 in total)
  that check that both helpers reject bad names/keys outside the game.
- **Extra:** startup warned that **H** was also declared by `VCTrainer` (show/hide
  its HUD); pressing it ran both things. The batch moves to key **B** to avoid the clash.
- **Test:** build and tests green; the in-game pass with **B** is still missing.
- **Rule:** every argument of type `string` that travels to an opcode must go through `ScriptString`
  and respect the 7-character limit. Model names do not go through there (they resolve to id).

### 5.20 `GrabPhone` with no cabin nearby corrupts the table and crashes in `Update`

- **Symptom:** when pressing **B**, the batch reached `teléfono Phone(0) activado` and the game died
  with a native AV (minidump `crash-20261202-193042`): `0xC0000005` at `0x0043CB2B`, reading
  address `0x5B`. The following steps (garage, restart) did not get to run.
- **Cause:** it is a bug of the game itself. `CPhoneInfo::GrabPhone` (0x43C490) looks for the nearest
  cabin within 100 m and starts with the index at `-1`. If there is **none** in that radius it does
  not stop: it writes `m_aPhones[-1].m_nState = 3` (which lands in `m_nMax`, leaving it at 3), swaps
  a garbage `CPhone` with slot 0 and **returns 0 anyway**. `TURN_PHONE_ON` sets that slot to
  state 9 and, in the next `CPhoneInfo::Update` (0x43C600), the visibility branch does
  `m_pEntity->m_randomSeed`. The dump confirms it: `EIP=0x43CB2B` (`movzx eax, word [ecx+5Ah]`),
  `ECX=1` (the garbage `m_pEntity`), `EBX=0x817CF0` (`gPhoneInfo`) and the faulting address `0x5B`.
  The demo grabbed first at the player's position (Ocean Beach, ~83/-848), where there is no cabin
  within 100 m; the known cabin is at 198/-881.
- **Solution:** `Phone.Grab` replicates the game's search **before** calling the opcode: it
  walks `gPhoneInfo.m_aPhones[m_nScriptPhonesMax..m_nMax)` (base `0x817CF0`), requires
  `m_pEntity` readable and 2D distance < 100 m, and returns `default(Phone)` if there is no
  candidate, without touching the table. Then it validates that the returned handle is inside the
  script range and that its entity is still readable; `TurnOn` checks it again before arming state 9.
  This way the API never reproduces the `-1` path. Along the way `CPhoneInfo.GlobalAddress`
  (`0x817CF0`) was added to the wrapper and the ring sweep was removed from the demo, as it was
  already redundant (a radius smaller than 100 m is covered by the first search).
- **Note 1:** `GRAB_PHONE` **reserves the cabin for the whole session**. The game moves it to the
  script range `m_aPhones[0..m_nScriptPhonesMax)`, which only grows; `TURN_PHONE_OFF` only changes
  the state and does not return it to the pile. That is why pressing **B** several times next to
  three cabins used them up one at a time (`Phone(0)`, `Phone(1)`, `Phone(2)` and then "no cabin").
  The demo reuses the handle while the cabin is within 60 m (the radius where it can be heard);
  when changing zone it grabs a new one. A mod must do the same: `Grab` once per mission or zone,
  not per frame.
- **Note 2:** the cabin is only processed if it is visible to the camera (`m_visibleToCam`, within
  60 m) and the ring, moreover, depends on the 1880 ms phase (§5.22); the state is always
  activated and deactivated. To hear it, press **B** near a cabin and leave time for the next edge.
- **Test:** build and tests green; the in-game pass with **B** is still missing.
- **Rule:** before calling a native function that indexes a table with a search result, check that
  the search found something. The game does not always validate `-1`.

### 5.21 The script garage takes ~2 s per door leaf and `Close` does nothing with type 15

- **Symptom:** in the same pass, the log said `garaje Garage(0) open=False closed=False` and, on
  later presses, `open=True closed=False`. `closed=True` was never seen.
- **Cause:** two things at once. (1) The demo created `GarageType.ForScriptToOpen` (15), and
  `CGarage::Update` for that type only handles `GS_OPENING`: it has no `GS_CLOSING` branch, so
  `CLOSE_GARAGE` leaves the garage stuck in `GS_CLOSING` and `IsClosed` is always false. The type
  that opens and closes is `ForScriptToOpenAndClose` (19). (2) The door is a state machine:
  `m_fDoorPos` advances `0.035 * ms_fTimeStep` per frame (≈2.3 s for a full travel, not
  instantaneous) and the demo only waited 1 s.
- **Solution:** the demo uses type 19 and waits 4 s after `Open` and after `Close`. The log becomes
  `open=True closed=True`. The API does not change: `Open`/`Close` are requests, not immediate
  effects.
- **Test:** build and tests green; the in-game pass with **B** is still missing.
- **Rule:** choose the `GarageType` by its real behaviour (15 only opens; 19 opens and closes) and
  do not query `IsOpen`/`IsClosed` before the animation finishes.

### 5.22 `TURN_PHONE_ON` is not a ring: it is a 1880 ms phase

- **Symptom:** the same cabin turned on and off without AV, but the ring only sounded some
  times and, when it did, it seemed to arrive late relative to the phone shake. In the
  2026-12-03 pass (8 presses of 3 s) most of them did not sound.
- **Diagnosis:** the instrumentation of demo 0.4.5 ruled out the first two hypotheses. In
  `gtasdk-2026-12-03_084903.log` the state is always `3 → 9 → 3`, `pickingUp=False`,
  `callBackPed=0x0`, `displaying=False`, `displayPtr=0x0` and `visible=1`, with the camera between 1 and
  10 m. There is no pickup and no visibility problem.
- **Cause:** `CPhoneInfo::Update` does not turn on a continuous ring. It divides `CTimer` into halves
  of **1880 ms**: in the odd half it shakes the cabin and, **only when entering it**, fires
  `SCRIPT_SOUND_PAYPHONE_RINGING` (`phoneRings` compares with the previous frame's time). The
  `TURN_PHONE_ON` opcode only sets `m_nState = 9`; it does not restart the phase. If it is turned on
  during the odd half, the cabin shakes in silence until the next odd half (up to 3.76 s
  later) and a window of 1.2–3 s can turn it off before the edge. The VC reverse-engineered code
  (`src/control/Phones.cpp`, `CPhoneInfo::Update`) confirms it.
- **Solution:** `Phone.TurnOn` documents the cadence; `CPhone.VisibleToCam` replaces the misleading
  `PlayerIsClose` name from the plugin-sdk header (byte 0x30 is `m_visibleToCam`). Demo
  0.4.6 waits for the silent half before turning it on and leaves it on for 4 s, so that the first
  shake and the sound start together.
- **Test:** confirmed in game on 2026-12-03 with demo 0.4.6
  (`gtasdk-2026-12-03_090205.log`): the 5 presses of **B** reuse `Phone(0)`, the
  turn-on falls in `half=silent` and after 2 s it is already in `half=ring`, without pickup or
  visibility changes. The user confirms that the shake and the sound start together.
- **Rule:** a state 9 does not guarantee immediate sound. To hear a cabin, leave it on for more
  than 3.76 s or turn it on in the even half of the game clock. Do not interpret the shake as
  proof that the ring already sounded.
### 5.23 RC opcodes require the model loaded and the player inside a vehicle

- **Symptom/risk:** `010C` and `046E` do not request the model by themselves. The GTAMods wiki warns
  that the game **may crash** if the RC model is not in memory; `Rc.GiveCar` trusted that the
  caller had loaded it.
- **Cause:** `CRemote::GivePlayerRemoteControlledCar` creates the vehicle directly
  (`new CAutomobile(model, MISSION_VEHICLE)`) and reads its handling, without going through
  `CStreaming::RequestModel`. In addition, `010C` is meant to run with the player inside
  a vehicle: it disables the player's car (`STATUS_PLAYER_DISABLED`) and moves the camera to the RC.
  On foot the player is still controllable while the RC also responds.
- **Solution:** `Rc.GiveCar` resolves `rcbandit` and throws
  `GameplayException.ModelNotLoaded` if it is not loaded, just like `Rc.GiveModel`. Demo 0.5.3
  loads `rcbandit`/`rcgoblin` and puts the player into a disposable `landstal` before calling; when
  it finishes it takes him out with `WarpFromCarTo` and the `MissionScope` cleans the car.
- **Engine detail:** the native handler **glues the RC to the ground**
  (`FindGroundZFor3DCoord`), so the Z that is passed does not help to leave it in the air. `0409` and
  `04DB` are not immediate: `CRemote::TakeRemoteControlledCarFromPlayer` marks the exit and the
  game does the fade on the following frames (the demo waits 3 s).
- **Rule:** before `Rc.GiveCar`/`Rc.GiveModel`, `Streaming.LoadModel` the RC model and, for
  `010C`, the player inside a car. Do not chain two RC sessions without waiting for the exit
  fade.

### 5.24 The AI helicopter needs a rotor and the script camera an explicit mode

- **Symptom:** with demo 0.5.0 the `hunter` was created 50 m high and, after 04A2, it only fell
  30 m without moving horizontally; the user did not see it fly.
- **Cause:** `CCarCtrl::SteerAIHeliTowardsTargetCoors` starts with
  `if (m_aWheelSpeed[1] < 0.15f) return;`. The rotor rises to **0.001 per frame** in
  `CAutomobile::ProcessControl` (and another 0.001 in `SteerAIHeli` itself), so the threshold takes
  ~2.5 s to be reached. Meanwhile the helicopter falls: the demo only waited 3 s and created it
  too high, so only the descent was seen. `SET_HELI_STABILISER` (04DF) only
  sets `bHeliMinimumTilt`; it does not speed up the rotor.
- **Fix in demo 0.5.2:** create the `hunter` at `GroundPoint + 1.5 m`, call 04A2 and leave
  **7 s** of rotor/flight before shooting and crashing. The script camera follows the helicopter,
  the boat, the plane and the tank, so they are seen even when far away; it is restored with
  `Camera.RestoreJumpCut()` (also in the `finally`).
- **Camera trap (demo 0.5.1):** `Camera.PointAt(car, 0, 1)` left the camera fixed behind
  the player and the top half of the screen grey. `POINT_CAMERA_AT_CAR` ends in
  `CCamera::TakeControl`, and in VC the `MODE_NONE` (0) mode resolves against the **previous
  target**, not the new one. Since the previous target is the player (a ped), the game chooses
  `MODE_FOLLOWPED` (4) and then applies it to a vehicle: the pedestrian camera process reads car
  fields and the view is broken. In 0.5.2 the mode is passed explicitly: **18**
  (`MODE_CAM_ON_A_STRING`) for car/heli/plane/tank and **22** (`MODE_BEHINDBOAT`) for the
  boat. Switchstyle **2** is *jump cut* (cut); 1 is interpolation and 0 does nothing.
  `Camera.PointAt(Car)` no longer uses 0 by default and exposes `Camera.ModeCamOnAString`,
  `Camera.ModeBehindBoat`, `Camera.SwitchSmooth` and `Camera.SwitchJumpCut`.
- **Rule:** do not take for granted that an AI helicopter flies in the first second. Count on the
  rotor spin-up and do not create it in the air if you do not want to see it fall. For the script
  camera, always pass mode and switchstyle explicitly; `0` does not mean "you choose" in Vice City.

### 5.25 `deaddodo` is a `CPlane` with a fixed path; 04D2 does not move it

- **Symptom:** the `deaddodo` plane was created in the water at 120 m and, one second after 04D2,
  appeared 2,838 m away (from `797, -1.025` to `-1.199, 991`), with `avance=2838,6m`.
- **Cause:** the `deaddodo` model is not a normal plane. The game instantiates it as `CPlane`, and
  `CPlane::ProcessControl` does not use the *autopilot*: it recalculates the position from
  `data/paths/flight2.dat` (`PlanePath2Position[m_nPlaneId]`) on every frame. The `04D2` is applied,
  but the next physics frame returns the plane to its banner path. The 2.8 km jump is
  the first *snap* to that path, not an ejection.
- **What is not a valid alternative:** in the VC `.ide` the only `plane` model is `deaddodo`
  (and `airtrain`); `skimmer` is declared `boat` and is created as `CBoat`, and `dodo` does not exist
  in the Vice City `.ide` (only the line `DODO` remains in `handling.cfg`). There is, therefore, no
  `CAutomobile` plane with which `TellPlaneToGoToCoors` could really fly.
- **Fix in demo 0.5.2:** create the `deaddodo`, leave **0.5 s** for the first frame to
  stick it to its path, focus the camera and call `Plane.GotoCoords` to verify that 04D2 is
  encoded and executed without AV. The log warns that the `flight2.dat` path rules; the
  displacement is not used as proof of 04D2.
- **Mandatory initialisation:** the native `CPlane` constructor does not write `m_nPlaneId`
  (0x2A0) nor `m_nCurPathNode` (0x2A4), and `CPlane::ProcessControl` indexes
  `PlanePath2Position[m_nPlaneId]` and the node array with them. The pool reuses memory,
  so a garbage value is an out-of-bounds access. `CPlane` now sets them to 0 in the
  constructor and exposes `PlaneId`, `CurrentPathNode` and `IsTempPlane` (0x2B3).
- **Rule:** a plane model does not imply plane physics. If the vehicle follows a pre-recorded
  path (banner, airtrain), `04D2` does not control it. In VC there is no free AI plane with a stock
  model, so `Plane.GotoCoords` is validated as "safe opcode", not as "the plane obeys".

### 5.26 "No ground" is not water: the boat appeared under the map

- **Symptom:** in the 0.5.2 pass the `speeder` was created at `182,1, -1150,0, 6,5` and after 3 s
  it was at `z=-79,9`, under the map, instead of floating and sailing.
- **Cause:** `TryFindWaterNear` considered water any point where
  `CWorld::FindGroundZFor3DCoord` returned `false`. That only means "there is no collision below":
  it is also true off the map, over geometry without loaded *collision* and in holes of the
  city. The chosen point (160 m west of the player) had no water in the game's real table.
  `CBoat` found no surface and fell to the limit.
- **Real table:** Vice City does not decide water with collision, but with
  `data/WATERPRO.DAT` (or `water.dat` if missing): a grid of 128×128 sectors of 32×32 with the level
  of each sector. `CWaterLevel::GetWaterLevelNoWaves` (0x5C2BE0) returns that level and `false` if the
  sector is `NO_WATER` (-128). The table already discards sectors covered by land and isolated
  water pockets.
- **Safety trap:** the VC 1.0 binary **does not check the indices** of the grid (reVC's
  `FIX_BUGS` adds that check). The table covers `x ∈ [-2448, 1648)` and `y ∈ [-2048, 2048)`
  (the X axis is shifted by 400 units). Calling outside that rectangle is an out-of-bounds
  read and can be an AV, not a `false`.
- **Fix in demo 0.5.3:** new `GTABridge/ViceCity/CWaterLevel.cs` with
  `GetWaterLevel` (0x5C2C80) and `GetWaterLevelNoWaves` (0x5C2BE0), validating the point before
  calling. The demo searches for water with the table (no waves), requires that there is no collision above the
  surface (a 32 m sector can contain beach or a pier) and creates the `speeder` at
  `nivel + WATER_Z_OFFSET` (0.5 m). The same point is used for the boat's route and for the plane's
  height.
- **Offline check of the table:** `WATERPRO.DAT` is 21,444 bytes = 4 + 48×4 + 48×16 +
  64×64 + 128×128, exactly the layout the game reads. The sector of `182,1, -1150,0` (where
  the boat fell) is `NO_WATER`; from the player at `336,7, -1108,6` the first sector with water in
  the table is 400 m east (`736,7, -1108,6`, level 6.0), which is where the boat should appear.
- **Rule:** to know whether there is water, ask `CWaterLevel`; do not infer water from the absence of
  collision. And validate the table rectangle before calling: original VC 1.0 does not.

### 5.27 `vc.json` is not a flat list and the GXT is not 8-byte `TKEY`

- **Symptom:** the first generator attempt read `vc.json.commands` (does not exist) and parsed the
  GXT as 8-byte keys with a separate offset (0 keys). It also assumed that `enums.json` always
  carries numbers, but `SeatId`, `KeyCode`, `WaitState`, etc. use `null` for auto-increment.
- **Real shape of `vc.json`:** `{ meta, extensions: [{ name, commands: [...] }] }`. Only
  `extensions[name=default]` are the 1,436 VC natives; `CLEO`, `audio`, `imgui`, `file`, `ini`,
  `clipboard`, `bitwise` and `memory` are extensions (and the `0Axx` opcodes do not exist in the
  vanilla engine). The generator stores only `default`.
- **Real shape of the GXT:** header `TABL` (uint32 size), then `TKEY`/`TDAT` blocks. Each
  `TKEY` entry is **4 bytes of offset + 8 bytes of key** (12 bytes per key); from there come
  the 2,449 keys. The text lives in `TDAT` and is never read.
- **Enums:** a member with `null` is worth `previous + 1` (starting at 0). `KeyCode.LeftButton = 1`,
  `Cancel = 3`, `Back = 8` only fit with that rule. `SfxMission` and `FileMode` are strings and are
  not emitted as C# enums.
- **Names:** `male01 -&gt; Male01`, `infernus -&gt; Infernus`, `wheel_rim -&gt; WheelRim`,
  `M60 -&gt; M60`, `HFYST -&gt; HFYST`; `CONSTRU -&gt; Constru` for zones. If two normalised names
  clash, the generator fails instead of choosing one.
- **Result:** `tools/CommandGen` with `--refresh-data`/`--generate`/`--check`/`--self-test`,
  committed snapshots, `NativeTable.g.cs` with 1,436 entries, 46 generated enums (857 members),
  126 peds + 107 vehicles, 37 weapons, 317 common objects, 44 zones and 2,449 GXT keys.

### 5.28 `GiveWeapon` without streaming: the weapon exists but is not drawn

- **Symptom:** in the **P** pass, the `male01` ped did not seem to carry the M4 even though the log
  said `WeaponType.M4=26`. There was no AV: the weapon was simply invisible.
- **Cause:** the weapon model (`m4`, #280) is a **separate model**. `Ped.Create` requires
  `male01` loaded, but `Ped.GiveWeapon`/`GIVE_WEAPON_TO_CHAR` does not request the weapon model.
  Without `CStreaming` loaded there is nothing to draw in the hand.
- **Solution:** `yield return Streaming.LoadModel(WeaponModel.M4)` before `GiveWeapon`,
  `SetCurrentWeapon(WeaponType.M4)` so that it is the active weapon and `ReleaseModel` in the `finally`.
  The M4 goes in **slot 6** of `weapon.dat` (`WeaponSlot.Slot6`), not in 5.
- **Evidence:** `gtasdk-2026-12-03_171725.log`: `current=WEAPONTYPE_M4`, `m4Loaded=True`;
  visual confirmation of the ped with the M4 in hand.
- **Rule:** a weapon is `WeaponType` (logic) + `WeaponModel` (model). Load the second before
  giving it. Pending for Phase 1: `Ped.GiveWeapon` should validate the model or load it and give an
  error with a remedy, instead of leaving an invisible weapon.

### 5.29 `IS_PLAYER_IN_ZONE` uses `navig.zon`, not `info.zon` (AV 0x004DD75A)

- **Symptom:** when pressing **P** in demo 0.6.1, the typed batch printed up to
  `coche Car(769) ... seatFree=True` and the game fell with `Unhandled Exception: c0000005` at
  `004DD75A` (`crash-20261203-175142`, and before that `crash-20261203-172031`). In the passes of
  2026-12-03 17:10 and 17:20 the **same code** had printed
  `Zone.IsPlayerIn(ZoneKey.Street3)=False` without crashing: the fault was intermittent.
- **Cause:** the handler of opcode `0121` (`0x445C40`) calls
  `CTheZones::FindZoneByLabelAndReturnIndex(label, 0)`, and type `0` is the table of **navigation
  zones** (`0x94B990`, the one that loads `data/navig.zon`), not the informational zones of
  `info.zon`. The comparison copies the label with `strcpy` and compares **exactly 8 bytes**: case
  matters. `ZoneKey.Street3` is `street3` (from `info.zon`), which is not in `navig.zon`
  (`BEACH1`, `BEACH2`, `BEACH3`, `DTOWN`, `A_PORT`, `STARI`, `PORNI`, `GOLFC`, `JUNKY`, `DOCKS`,
  `HAVANA`, `HAITI`), so the search returns `0xFFFF`. The handler checks `si == 0xFFFF`
  but **only** to avoid advancing the script pointer; it still calls
  `CTheZones::GetNavigationZone(0xFFFF)` = `0x94B990 + 0xFFFF * 0x38` = `0xCCB958`, and
  `PointLiesWithinZone` (0x4DD750) does `fcom dword ptr [ecx+8]` at `0x4DD75A` on that
  address. If `0xCCB960` is mapped (heap/.NET/DLL of that session) the read returns garbage and
  the condition is `False`; if not, AV. Hence the intermittency.
- **Solution:** two tables, two types. `NavZoneKey` is generated from `navig.zon` (12 labels,
  `StringComparer.Ordinal`, `internal` constructor) and is what
  `Zone.IsPlayerIn`/`IsPedIn`/`GetRandomChar`/`SetCarInfo`/`SetPedInfo`/`SetCivilianCarInfo`/
  `SetGroup`, the generated wrapper `Ped.IsInZone` and `Native` accept for the `zone_key` arguments.
  `ZoneKey` (`info.zon`) is kept for `Zone.At`. The `string` overloads validate the label
  against `NavZoneKey.KnownKeys` **before** executing the opcode and throw `GameplayException` with
  the valid list; a `ZoneKey` no longer compiles in those calls.
- **Evidence:** disassembly of `gta-vc.exe` 1.0 EN (`0x445C40`–`0x445C87`, `0x4DD5F0`,
  `0x4DD750`) and `data/navig.zon`; `crash-20261203-175142/context.txt` (breadcrumb
  `Car.Create: modelo #141` + AV at `0x004DD75A`).
- **Rule:** if a native indexes a table by a string, the validation goes in the managed layer.
  A `0xFFFF`/`-1` from the game is not "not found": it is usually a pointer `base + index * stride`
  out of range. And a `False` from one session does not prove that the call is correct (here it
  read unmapped memory by luck).
### 5.30 The system cursor is hidden again every frame

A single `ShowCursor(TRUE)` **does not** suffice in VC: the game (or Windowed Mode) hides
the cursor again during the frame, so `Game.Mouse.Visible`'s request is left as "coordinates
yes, cursor no". Measured in game on 2026-12-03: with `UiMode` active, `Game.Mouse.Position` changes
and the look is blocked, but the cursor is not visible.

**Solution:** `Visible` is not a one-off `ShowCursor(TRUE)`. On every `GameProcess` and in
`DrawHud`, while the request is still alive and the window is in the foreground:
- `ShowCursor(TRUE)` until the counter reaches 0; if it was already visible (>= 0), the
  increment is undone so that the counter does not grow.
- `SetCursor(LoadCursor(NULL, IDC_ARROW))` to restore the arrow that the game's `WM_SETCURSOR`
  leaves in `NULL`.

That alone is not enough: VC hides it again **after** the re-assert, so the cursor appears for an
instant and disappears (flicker). That is why `GameMouse` installs, the first time a mod asks for
`Visible`, two detours on `user32!ShowCursor` and `user32!SetCursor`:
- with the UI active and no menu, it ignores the game's `ShowCursor(FALSE)` calls;
- it replaces `SetCursor(NULL)` with `IDC_ARROW`.
With the front-end open (`MenuActive`) the detours let everything through: the menu keeps its cursor.
On release, `ShowCursor(FALSE)` until it goes below 0.

**Fullscreen:** in exclusive D3D8 fullscreen the system cursor is not composited on
the swap chain, so `ShowCursor`/`SetCursor` can return success without anything being seen. For that
case demo 0.7.3 draws a red `+` in `OnDraw` with `Game.Hud` at `Game.Mouse`'s position
(fallback cursor); a mod can draw its own arrow with the D3D8 overlay.

**Evidence:** `gtasdk-2026-12-03_203251.log` (X at 20:33:22, `UiMode: activo`, coordinates
changing, no cursor) and the revalidation pass afterwards. The user confirmed on 2026-12-03 that
with the detours the cursor shows and hides **instantly** (the game's `SetCursor` calls no longer
erase it mid-frame).

### 5.31 Closing with the smoke: the AV is from `gta-vc.exe`, not from the mouse

When closing via the menu after **F7**, `crash-20261203-203357`: AV `0xC0000005` at
`0x006657E8` (`gta-vc.exe` `.text`; `mov esi,[edi+0x10]` with `edi = 0`) and last breadcrumbs
`Game.SpawnVehicle: creando modelo #141/#191`. The **same pattern** was already there on 2026-12-02
(`crash-20261202-140159`, AV at `0x00649BA8`, same breadcrumbs), before Phase 3. It is a fault
closing the session with the vehicles the smoke creates (they are removed from the world but leave the
pool slot until exit), not the mouse hook. It is left as separate debt.

**Resolved on 2026-12-04** (`gtasdk-2026-12-04_214638.log`). The smoke no longer does `CWorld.Remove`
and leaves the slot: each vehicle is deleted with the new **`CVehicle.Delete()`**, which validates that the
pointer is in `CPools.VehiclePool`, computes the SCM handle with `CPool.GetRef` and executes
**`DELETE_CAR` (0x00A6)**, the game's own path (`CWorld::Remove` + destructor + slot back to the
pool). Result: `SMOKE OK`, `238,0 B/frame` and closing via the menu **without a new `crash-*`
folder**; the AV at `0x006657E8` has not returned. The smoke leaves a breadcrumb
`smoke: CVehicle.Delete @0x...` before the deletion in case it reappears.

### 5.32 The mouse buttons: `0x94D788` + merge with `GetAsyncKeyState`

`CPad::UpdateMouse` (0x4AD820) writes the seven buttons to `0x94D788..0x94D78E`
(`Lmb`, `Rmb`, `Mmb`, `WheelUp`, `WheelDown`, `Bmx1`, `Bmx2`) at the end of the frame, from the bytes
returned by `CMousePointerStateHelper::GetMouseSetUp` (`& 0x80`, that is 0/0x80) and the wheel delta.
The disassembly confirms it:

```
0x4AD9B9  A2 88 D7 94 00   mov [0x94D788], al   ; Lmb
0x4AD9C8  88 15 89 D7 94 00 mov [0x94D789], dl  ; Rmb
...
0x4ADA01  A2 8E D7 94 00   mov [0x94D78E], al   ; Bmx2
```

The detour copies that state **after** calling the original, so `Game.Mouse` sees it even if
it is then zeroed so that the game does not rotate the camera.

But the same `CPad::UpdateMouse` has early exits (`[0x813D3C]`, `GetMouseSetUp < 0`) that
can skip the copy on a frame; with the pad state at zero, that frame would be read as "everything
released". So that a click is not lost, `Poll` **merges** the game state with
`GetAsyncKeyState(VK_LBUTTON/VK_RBUTTON/VK_MBUTTON/VK_XBUTTON1/2)`, and only if the game is
in a session and its window is in the foreground (a click in another window does not count). The wheel still
comes from the game state (it is not a key).

**Demo 0.7.3:** each `JustPressed`/`JustReleased` edge leaves a line
`GTABridge.Gameplay: CLICK: izquierdo pulsado/soltado` in the log and a green label for 2 s next to the `+`;
the held state (`L/R/M/W+/W-/X1/X2`) is drawn every frame next to the cursor. The 500 ms state
line alone missed normal clicks (a click lasts less than the sampling).

**Validated in game (2026-12-03 21:20, `gtasdk-2026-12-03_212024.log`):** `CLICK: izquierdo`,
`derecho`, `central`, `rueda arriba` and `rueda abajo` with their pressed/released edges; the cursor
appears and hides instantly (`GameMouse: cursor visible` / `cursor oculto`) and the close is
clean (without F7). X1/X2 were not tested (the session's mouse does not have them).

### 5.33 `ATTACH_CUTSCENE_OBJECT_TO_COMPONENT` blows up if the name does not exist

The `0525` opcode calls `0x406580(obj, char, nombre)`, which resolves the frame with
`0x407BB0(clump, nombre)` on the **char**'s clump (`[char+0x4C]`, second argument) and does
`mov eax,[eax+0x10]` without checking the result. If the name is not there, the AV is at `0x00406599`
and `try/catch` does not see it. The name has to be a node of the `.dff` or a bone of the id table:
`0x407BB0` walks the clump's `AnimBlendFrameData` (`CAnimBlendClumpData`: `NumFrames` +8,
frames +0x10, stride 0x18) and compares the node name (`GetFrameNodeName`, 0x580600) or the
bone name (`0x405E70`, table `0x685DC0`, ids 0–0x35), case-insensitively.

- `"torso"` is neither a node of `CSplay.dff` nor a bone: AV. `"R Hand"`, `"Head"` or `"Spine"` are.
- The frame found is stored in `obj+0x198`, and `+0x19C` (attached object) is set to 0.
- The four models of the scene must be loaded **before** `Cutscene.Load`
  (`LoadSpecialCharacter` 1..4 → models 109–112) and the animations decompressed before
  `Load`; otherwise the group comes out with null hierarchies and `SetAnim`/`Start` fail or crash.

**Guard (demo 0.9.3).** `CutsceneObject.AttachToComponent` is now a curated wrapper
(`CoveredBy` in `tools/CommandGen`): it resolves the object with `CPools.GetObject`, requires
`RpAnimBlendClumpData` and does the same lookup (`CAnimManager.FindFrame`, 0x407BB0) before
calling the opcode. If the name does not exist it throws `GameplayException` with the real list of
the model's components. Verified in game on 2026-12-04
(`gtasdk-2026-12-04_231138.log`): `"torso"` came out as
`GameplayException: ... Componentes del modelo: Root, Pelvis, Spine, ... R Hand, ...` and
`"R Hand"` attached without AV.

### 5.34 The game clock goes backwards when loading a save game and leaves `Wait.Ms` hanging

- **Symptom:** the loose example created the ped with M4 and the blip, `MissionScope` registered them
  (`MissionScope('Ejemplo suelto', 2 entidades, 0 modelos)`) and **nothing was ever cleaned up**; the
  log did not show `espera terminada` nor the scope close. It looked like `Ped.Delete` or
  `Blip.Remove` were failing, but the cleanup was not even running: the `yield return Wait.Ms(15000)`
  did not finish.
- **Cause:** `Game.IsPlaying` becomes `true` **during loading**, before the game finishes
  initialising the world. On that frame `GameplayRuntime` had not yet seen any game event and
  `NowMilliseconds` returned `Environment.TickCount` (e.g. `5.277.343`); the ped was
  created and `Wait.Ms` started with that anchor. One frame later the first `GameProcess` arrived,
  the runtime switched to `_attached = true` and read `CTimer.TimeInMilliseconds`, which loading had just
  set to **0** (`CTimer::Initialise`). The delta came out as **−5.275.245 ms**: the wait would have
  needed ~88 minutes. The probe heartbeats made it visible:
  `latido frames #1: ticks+2219 gameMs+-5275245`.
- **Solution:** `GameplayRuntime.NowMilliseconds` goes through a `MonotonicClock` that remembers how much
  the source has gone backwards and adds that offset from then on. It does not matter whether the jump
  comes from loading (`CTimer` to 0) or from the source change `TickCount` → `CTimer`: the clock that `Wait`,
  `Streaming.LoadModel` and `World.GameTimeMs` see never goes backwards. Pure test
  `TheRuntimeClockNeverGoesBackwards` (**160/160**).
- **In-game verification:** `gtasdk-2026-12-05_120344.log`. The probe wrote the negative
  jump, the ped kept existing for the duration of the wait and after 15 real seconds:
  `espera terminada`, `MissionScope('Ejemplo suelto') cerrado: 2 entidades, 0 modelos` and
  `limpieza automatica hecha; ped Ped(invalid); blip Blip(invalid)`. Without AV. The same pass
  confirmed that `GameProcess` and `GameTicking` advance together (`process≈tick`, 30 fps) and that
  `CTimer.FrameCounter` is indeed monotonic: the problem was only the millisecond clock.

### 5.35 `Script` (and the HUD) stayed dead when returning to the menu and starting another session

- **Symptom:** the plugin and its missions worked in the first session. After `Esc` →
  back to the menu → *start session*, the `Script` stopped running `Main` and `Game.Hud.Print` did not
  paint anything, even though the per-frame logic kept ticking. It sounded like "the plugin is unloaded".
- **Cause 1: `ExitGame` does not mean "close the process".** The `ExitGame` hook is
  `CGame::Shutdown` (0x4A49E0), and the binary calls it in the frontend state machine
  (`call 0x4A49E0` at 0x60057D and 0x6005C9, inside `CGame::Process`) when the
  session is abandoned. `Script.OnExitGame` stopped the coroutine and `PluginsLoader.DispatchShutdown` called
  `Shutdown`, which in the base class did `Unsubscribe()`: the `Script` was left without the
  `RestartGame` handler forever. In addition, the *new session* flow only fires `InitGame`
  (`InitialiseGame` 0x4A5C40, called at 0x600411 when `CMenuManager.m_bWantToLoad`
  —0x86966C— is set), while `RestartGame` (`CGame::ReInitGameObjectVariables`
  0x4A4850) only fires from `CGame::InitialiseWhenRestarting` (0x4A4670), which is the
  *load save game* path. The `Script` only listened to `RestartGame`, so a new session
  did not revive it.
- **Cause 2: `Game.IsShuttingDown` was a latch.** `Game.OnExitGame` set it to `true` and nothing
  brought it back down. From then on `Game.Hud.Print`, `Game.SpawnVehicle`, `GameMouse` and `UiMode`
  refused to touch the game for the rest of the process.
- **Solution:** `Script` listens to `InitGame` **and** `RestartGame`, and its `Shutdown` **no longer**
  unsubscribes (an assembly is not unloaded; the plugin is still alive). As a safety net,
  `GameEvents.GameGeneration` increments with each world (`InitGame`/`RestartGame`) and `OnTick`
  restarts the coroutine if the generation does not match, even if it missed the event.
  `Game` lowers `_shuttingDown` in `InitGame`/`RestartGame`. Tests:
  `ScriptStartsMainAgainAfterQuittingToTheFrontend`, `ScriptStartsMainAgainWhenASaveIsLoaded`
  (**162/162**).
- **What is NOT touched:** going back to the menu still stops the coroutine (`OnExitGame`) and still
  calls `Shutdown` on each plugin; what changes is that this is no longer final. If a mod
  opens files/handles in the constructor, closing them in `Shutdown` and not rebuilding them in
  `GameEvents.InitGame` is still its responsibility.
- **In-game verification:** `gtabridge-2026-12-06_202926.log` (`version 1.0.3 | fingerprint:
  exact`, `hooks: 11`, plugins `DosPlugins.Teclas`/`DosPlugins.Misiones`). In that session the
  `MissionScope` closed three times (`MissionScope('Ve al punto') cerrado: 1 entidades,
  0 modelos` at 20:29:54, 20:30:16 and 20:30:24), with the mission launched again after
  `Esc` → menu → new session; the author confirmed that the mission and the `Teclas` HUD work
  again. Without AV. (1.0.2 was tested at 20:02–20:04 with the same mod and there the `Script`
  stayed dead on restart.)

### 5.36 `ScriptGlobals`: `$n` globals with range, names and claiming

- **Problem:** `$n` lives at offset `n * 4` of `ScriptSpace`, but the real limit is not 16383
  but `varSpace / 4 - 1` (8583 in the original `main.scm`, 12800 in the 51,204-byte one of the
  tests). `CTheScripts.Globals` only validates the 260,512 bytes of `ScriptSpace`, so a slot
  outside the variable space wrote into the bytecode. In addition, each mod repeated the `* 4`, the
  limit calculation and there was no way for two plugins to detect that they share a slot.
- **Solution:** `GTABridge.Gameplay.ScriptGlobals` reads the header on each access and validates
  `$2..LastSlot`; `GetInt`/`SetInt`/`GetFloat`/`SetFloat` throw `GameplayException` with the valid
  range and `Try*` return `false`. `VariableSpace`/`LastSlot`/`IsValidSlot`/`IsSafeSlot`
  expose the calculation (the `$8584+` zone is the one the original script cannot reference).
  `Claim(owner, name, slot)` registers the slot in a static process dictionary and
  `Bind(owner).Add(...)` returns `ScriptBindings`, the equivalent of CLEO Redux's `SCM.bind`.
- **Lifecycle detail:** `GameplayRuntime` listens to `InitGame` and subscribes in
  `Main.Init` (`Attach`), because `InitGame`/`RestartGame` arrive before the first tick and
  `GameProcess` runs after the tick. Without that, the first `Main` saw `VariableSpace == 0` and the
  helper disabled the variable.
- **Limit it does not cover:** the registry is per process, it does not know the game script's
  variables. For a new slot: `$8584+` or declare it in `main.scm`. The `VCGlobalVarDemo` demo
  adds the magic (`0x47564200 | valor`) to distinguish "mine" from a foreign variable and detect
  whether the game overwrites it; the helper does not impose that format.
- **Tests:** `ScriptGlobalsTests` (ranges with 34,336/51,204/260,512 bytes, arena, claims,
  bindings and access outside the game) — **187/187**. **Verified in game**
  (`gtabridge-2026-12-06_225648.log`): `$8584` created and retrieved with value 3, `varSpace=51204`.

### 5.37 `Ped.SetModel`: the generated `this` and the lifecycle of a skin

- **Problem:** the first Phase 9 harness (`PedPopTest`, **NUM5**) closed the game when changing the
  model of the ambient peds. The log stopped right after `ped handle=... model=...`, without the
  next line: there was no managed exception.
- **Main cause (already studied):** `SetModel` called the generated methods
  `Raw.DeleteRwObject()` and `Raw.SetModelIndex((uint)model.Id)`. `tools/Generator` emitted the
  vtable delegates with `CEntity thisArg` (`public delegate void CEntity__SetModelIndex(CEntity
  thisArg, uint modelIndex)`) and invoked them with `this`. A class parameter is marshaled as the
  **address of the managed object**, not `BaseAddress`; the game read the wrapper fields as if they
  were the native ped and faulted on the first call. It is exactly the same bug already documented
  for `CEntity.UpdateRwFrame` (Eip=0x489360, Ecx=managed address) in the pickup batch; `SetModel`
  reused those methods without remembering the rule.
- **Secondary cause:** even with the right `this`, `CPed::SetModelIndex` is written for a ped
  **being created**: no clump, no weapon in hand, no task and still outside `CWorld`. A live ped
  has `m_pCurWeaponAtomic` (0x1F0) pointing inside the clump that is destroyed and is in the
  sector/audio/renderer lists; destroying the clump leaves the weapon and the task references
  dangling. `Ped.KillPlayer` (0x01CA) was not the culprit: its handler reads the char handle and
  the player index and calls `CPed::SetObjective` (0x521F10).
- **Generator fix:** `EmitVtable` and `EmitNative` emit `IntPtr thisArg` and pass
  `(IntPtr)BaseAddress` for every `vtable`/`ThisCall` member; `CEntity.Methods.cs` was regenerated
  (36 delegates). `GeneratedDelegatesTests` fails if a nested delegate takes a wrapper class as its
  first parameter again. The `CEntity.SetModelIndex(short)` overload now delegates to the virtual
  `uint` one (calling 0x4898B0 directly is `CEntity::SetModelIndex` and skips the
  `CPed`/`CVehicle` override).
- **`SetModel` fix:** it reproduces `CPed::Undress` (0x4EF030) + `CPed::Dress` (0x4EEFD0) without
  their destructive `RequestSpecialModel`: `RemoveWeaponModel(-1)` (0x4FFD80) to release the
  weapon, `CWorld.Remove` (0x4DB310) to unlink it, `DeleteRwObject`, `SetModelIndex` (creates the
  new clump), `CWorld.Add` (0x4DB3F0) and the `Dress` task reset (`PedState = IDLE`,
  `LastAction = 0`, `Objective/PreviousObjective = 0`, `WaitState = 0`). It throws
  `GameplayException` for the player (use `CPlayerInfo.SetPlayerSkin`) and for a ped inside a
  vehicle. **The visible weapon is lost**: give it again.
- **What not to use for ambient peds:** `UNDRESS_CHAR` (0x0352) calls
  `CStreaming::RequestSpecialModel` (0x40AA60) with the ped's current model index; that function
  **deletes the other peds using that model** and replaces the slot's model. It is the player-skin
  path (dedicated slot), not a per-ped change.
- **Verified in game (2026-12-13, `gtabridge-2026-12-13_115707.log`):** **NUM5** changed 10, 5,
  9, 10 and 7 peds over five presses (including cops with models 1, 97 and 98), with
  `model OK`/`objective OK` for each and `failed=0`; **NUM6** restored 5, 9, 6 and 7 (the ones
  still alive; the first pass reported `stale=10` because the ambient population had already
  despawned). **NUM8** returned all nine checks `OK` and **NUM9** rejected `infernus` with
  `GameplayException`. No AV and no close.

---

### 5.38 `Population`: switching the population off without touching peds

- **Problem:** the easy layer could enumerate and classify peds but not control what the game
  generates. `Density = 0` only lowers the target of `AddToPopulation` (and the wanted level can
  still ask for cops); `MaxPeds = 0` is sticky but does not remove the peds already on the street,
  and there was no clean way to empty the city.
- **Solution:** `GTABridge.Gameplay.Population` groups density, caps, forced type, suppression and
  cleanup with `PopulationStats` in a single scan. `Spawning = false` installs a lazy detour on
  `CPopulation::AddToPopulation` (0x53BA80) that keeps the trampoline and calls it while enabled;
  `CPopulation::Update` and `GeneratePedsAtStartOfGame` go through it, so the street stops spawning
  on-foot peds without touching the clock or `CPopulation::ManagePopulation` (which also removes
  distant peds and corpses).
- **Cleanup:** `ClearAmbient` takes a pool snapshot and removes only `IsAmbient` peds on foot,
  with `CPopulation::RemovePed` (0x53B160), which is exactly
  `CWorld::Remove` + `delete` (the same path `CWorld::ClearPedsFromArea` uses). Corpses included.
  **Peds inside a vehicle are skipped**: the vehicle keeps the seat pointer, so removing them would
  leave a dangling `m_pDriver`/`pPassengers`; they leave with the car.
- **Persistence:** `CPopulation::Initialise` resets `PedDensityMultiplier` and
  `AllRandomPedsThisType` on a load or a new game, and `CMissionCleanup::Process` does the same at
  the end of a mission; `MaxNumberOfPedsInUse` is not reset. `ApplyPersistent()` subscribes once to
  `InitGame`, `RestartGame` and `MissionEnd` and re-applies what was configured; every assignment
  remembers its value, so the engine defaults never overwrite something the mod did not touch.
- **Trap:** `AddToPopulation` only creates on-foot ambient peds. Traffic drivers and passengers are
  created by `CCarCtrl` through `AddPedInCar` and do not go through the hook; to empty the traffic
  too, lower `World.SetCarDensity` or remove the cars yourself. It is documented in §5.18 of
  `docs/en/comandos-gameplay.md`.
- **Trap confirmed by two AVs (2026-12-13): the types that switch the model cannot be forced.**
  `AllRandomPedsThisType` replaces the **type** that `AddToPopulation` hands to `AddPed`, but not the
  **model** the zone already picked. With `Cop` (6), `CPopulation::AddPed` (0x53B600) hands the model
  (WMORI, 56) to `CCopPed`'s constructor, which expects a subtype 0..5 and only calls `SetModelIndex`
  inside that range; the ped keeps `m_nModelIndex = -1` and the `CWorld::Add` inside `AddPed` faults
  in `CEntity::GetBoundRect` (0x4BB5C0 -> 0x4893D0, `ms_modelInfoPtrs[-1]`; dump
  `crash-20261213-124013`). With `Emergency`/`Fireman` the constructor switches to model 5/6, which
  the population never requested from streaming, and `CPed::SetModelIndex` (0x50D900 -> 0x407890)
  builds the clump from a null pointer (`0x640D0B` reading `[0+8]`; dump `crash-20261213-131942`).
  Opcode 03DF would do the same. `ForcedType` therefore only accepts `CivMale`, `CivFemale`,
  `Gang1..9`, `Criminal` and `Prostitute`: they go through `CPed(type, model)` and keep the model, so
  the only ways to change the skin are the pre-spawn hook (9.4) or `Ped.SetModel` with the model
  loaded.
- **Trap (2026-12-13, seen in game): `IsPlayerFriend` is not a "do not touch" test.** It is
  `bScriptPedIsPlayerAlly` (`bfFlagsK`, 0x156, bit 4; opcode 04F5 sets and clears exactly that
  bit), and in a session with scripts or mods it can be set on **every** ped, including the player.
  `mimenu` used it in *Zombies* and in *No pedestrians* and both were a no-op (`near=12` and
  `removed 0` with a full street). Neither `Zombies` nor `ClearAmbient` checks it any more; the
  right filter is `IsAmbient` + on foot + not inside a vehicle.
- **Spawn hook (9.4):** `ForcedType` and `ModelOverride` no longer write
  `AllRandomPedsThisType`; the `CPopulation::AddPed` detour (0x53B600) rewrites `(pedType,
  modelIndex)` only while `AddToPopulation` runs (a static bool marks the window). That fixes three
  things: **gangs spawn again** (the engine's group branch depended on `AllRandomPedsThisType` and
  stopped creating normal peds), **model 0 (PLAYER1)** that the zone table can hand out is replaced
  with a loaded civilian (before, `Criminal` produced **clones of the player**) and the
  `Cop`/`Emergency`/`Fireman` types coming from the engine variable are turned into civilians
  instead of crashing. `mimenu` *Zombies* now sets `ModelOverride = Male01` (persistent mode: new
  spawns are zombies) and *Restore models* clears it.
- **Forced type skin (9.4):** `ForcedType` only changed the class, so the street still looked like
  ordinary pedestrians and the setting was invisible. The setter now reads the models
  `data/default.ide` declares for each type (`CBa`/`CBb` = `Gang1`, `HNa`/`HNb` = `Gang2`,
  `SGa`/`SGb` = `Gang3`, `CLa`/`CLb` = `Gang4`, `GDa`/`GDb` = `Gang5`, `BKa`/`BKb` = `Gang6`,
  `PGa`/`PGb` = `Gang7`, `BMYCR`/`WMYCR`/`WMYPI` = `Criminal`, `HFYPR`/`BFYPR`/`WFYPR` =
  `Prostitute`), resolves them **by name** (`Model.Find`, never by id, so a total conversion keeps
  working) and keeps them with `Streaming.KeepLoaded`. The detour alternates between them and, when
  a model is not streamed yet, that spawn keeps the zone model. `Gang8`/`Gang9` have no model in
  this `default.ide` and the civilians are dozens of models, so those types only change the class.
  `ModelOverride` wins over the type skin. Evidence: `Population: ForcedType Gang1 spawns with
  model(s) CBa (83), CBb (84) ...` when applied, `Population: ambient spawns with ForcedType Gang1
  use the model 83 ...` on the first replacement, and `mimenu` showing the ids in *Live*
  (`new peds: models 83/84`) and in its log (`forced GANG1, skin 83/84`). **Verified in game on
  2026-12-13** (`gtabridge-2026-12-13_150314.log`): `GANG1` (83/84), `GANG4` (89/90) and
  `Criminal` (30/48/73) applied from `mimenu`, with `ambient spawns ... use the model 83/89/30`,
  no AV; the user confirmed the street changes.
- **Spawn events (9.4):** `PedSpawning` (`PedSpawn` with `Type`, `Model`, `Position`),
  `PedSpawned` (`Ped`) and `PedRemoved` (`Ped` before the removal). They install their detours
  **lazily** on the first subscription (`EnsureAddPedHook`/`EnsureRemovePedHook`, 0x53B600 and
  0x53B160) and require the game thread in the `add`. `PedSpawning` runs **after** `ForcedType`/
  `ModelOverride`, so the handler sees what will be used and may change it; the type must be
  forceable and the model a loaded ped, and anything else is ignored with a warning (a `Cop` or an
  unstreamed model crashes the engine). **There is no cancellation**: `AddToPopulation` uses the
  pointer `AddPed` returns, so `null` would be an AV; use `Spawning = false` to stop spawns.
  `PedSpawned` runs **inside** the `AddToPopulation` call stack, so a handler must not do heavy or
  reentrant work: `mimenu` queues the handle and calls `KillPlayer` on the next tick (clearing the
  queue in `OnRestart`, because a new world invalidates handles). `PedRemoved` is raised before the
  original so the ped can still be read. The hooks are not uninstalled on `ExitGame`: that event is
  `CGame::Shutdown`, also raised when returning to the menu, and removing them would break the next
  session (a .NET plugin cannot unload either). **`PedSpawned` verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_152735.log`): 1500 spawns queued (`zombie spawn N handle=... model=7 ->
  attack`) and the user confirmed the new zombies attack. `mimenu` now also logs the first 3
  `PedSpawning` (`PedSpawning N type=... model=... pos=...`) and `PedRemoved` (`ped removed N
  handle=... ambient=...`) of each session, so the next pass leaves the evidence for the other two.
- **Pending evidence:** the detour does install in game (`Population: AddToPopulation detour
  installed`, `gtabridge-2026-12-13_124027.log`) and both AVs above are analysed; the empty city for
  5 minutes, after a save load and a mission end, and a zombies/restore pass through the menu
  (`mimenu` *Population*) are still missing. In `gtabridge-2026-12-13_152735.log` the suppression
  only lasted 50 s (15:37:04-15:37:54), so it does not count as the 5 minutes.

### 5.39 Ped readable state: the flags have no opcode back

- **Problem:** Vice City has no `IS_CHAR_FROZEN`, `IS_CHAR_VISIBLE` or equivalents for almost every
  flag the `SET_CHAR_*` commands write. The setter stored a bit and the mod could not ask it back;
  the only alternative was to mirror the state in a mod variable, which desynchronises as soon as
  the engine or another mod changes it.
- **Solution:** `Ped` reads the native field directly (`Memory.ReadBit` for bits,
  `Memory.ReadByte`/`ReadInt16` for values). It calls no opcode, allocates nothing and returns
  `false`/`0` on a stale handle. The offsets are verified against the Vice City decompilation:
  `FREEZE_CHAR_POSITION` (04D7) writes `CPhysical::bIsFrozen` (0x11B bit 0), `SET_CHAR_VISIBLE`
  (0337) `CEntity::bIsVisible` (0x52 bit 2), `SET_CHAR_PROOFS` (02AB) the five `CEntity::b*Proof`
  bits (0x52-0x53) and `SET_CHAR_ONLY_DAMAGED_BY_PLAYER` (02B8)
  `CEntity::bOnlyDamagedByPlayer` (0x53 bit 5).
- **Ped bit map:** `CPed::bfFlagsA` (0x14C) to `bfFlagsM` (0x158), eight bits per byte, in the
  decompiled order. Some plugin-sdk names do not match the real use (`bIsBeingJacked` is
  `bGonnaKillTheCarJacker`; `bFiringWeapon` is `bIsShooting`), so the layer exposes the ones with a
  `SET_CHAR_*` writer or a clear meaning. **Trap:** the order is linear by bit, not by "thematic"
  byte: `bPedIsBleeding` is `bfFlagsD` 0x14F **bit 2**, not 0x14E; one byte off shifts every getter
  after it. `IsBleeding` was fixed in the first compile.
- **Threat masks:** `SET_CHAR_THREAT_SEARCH` (011A) does `m_fearFlags |= pedThreat`, it does not
  replace. Bits 0..19 are ped types (`PED_FLAG_CIVMALE`, `PED_FLAG_GANG1`, ...) and bits 20..25 the
  special sources (`PED_FLAG_GUN`, `COP_CAR`, `FAST_CAR`, `EXPLOSION`, `FIREMAN`, `DEADPEDS`).
  `PedThreat` names them; `ClearThreatSearch` (01ED) sets `m_fearFlags = 0`.
- **Weapons:** `GET_CHAR_WEAPON_IN_SLOT` (04B8) subtracts one from the slot, so it is **1-based**;
  `WeaponSlot.Slot1..Slot10` already carries that number and `Ped.GetWeapon(int)` documents it.
  `SET_CHAR_SAY` does not exist in Vice City (the opcode table marks it *unsupported*), and the
  internal `CPed::Say` (0x5226B0) takes ids from the private sound table, so `Ped.Say` is not
  exposed.
- **Verified in game on 2026-12-13** (`gtabridge-2026-12-13_203522.log`): `mimenu`'s *Ped state*
  button read the player and the nearest ambient ped (`model=56 money=400 accuracy=60 anim=Man
  personality=SensibleGuy threat=Gun, Explosion, DeadPeds`) and the cycle `frozen False->True`,
  `visible True->False`, `proofs None->All`, `money 400->1234`, `accuracy 60->77`,
  `threats Gun, Explosion, DeadPeds->Gun, Explosion` returned `OK`; it then restored the values.
  No AV and no SDK warnings.

### 5.40 Vehicles: the police flag, the doors and the height of the car

- **`IsLawEnforcement` is not the `bIsLawEnforcementVeh` flag.** plugin-sdk VC gives that name to
  bit 0 of 0x1FC, but the decompilation (`reVC`, `CVehicle.h`) shows that the bit is
  `bIsLawEnforcer` ("chasing the player right now") and that
  `CVehicle::IsLawEnforcementVehicle` (VC 1.0 EN: **0x5B7D60**) is a **model switch**
  (`MI_POLICE`, `MI_ENFORCER`, `MI_PREDATOR`, `MI_RHINO`, `MI_BARRACKS`, `MI_FBIRANCH`,
  `MI_VICECHEE`). The layer calls the native: a police car created by a script is law enforcement
  with no driver, and a civilian car painted like one is not.
- **`CDoor::nState` is not "is it open".** It is the swing state
  (`DOORST_SWINGING/OPEN/CLOSED`) and only `CDoor::Process` writes it, which runs when the door
  damage status is `DOOR_STATUS_SWINGING`. `POP_CAR_BOOT` (0x04E1) sets the door **angle** to its
  open position and rotates the node without touching `nState`; `CLOSE_ALL_CAR_DOORS` (0x0508)
  calls `CAutomobile::CloseAllDoors`, which only closes the four side doors (not the boot or the
  bonnet). `Car.IsDoorOpen` therefore compares the angle with the closed one, like
  `CDoor::IsClosed`, and the test opens the front-left door with a ped's enter animation (visible)
  and checks that `CloseDoors` leaves it closed.
- **`PlaceOnGround` has to add the height of the car.** The first version put the **origin** (the
  middle of the chassis) on the ground Z and the car ended half buried (seen in game on
  2026-12-13). The engine adds `-CColModel.m_boundBox.min.z` (`CVehicle::GetHeightAboveRoad`) in
  `CAutomobile::PlaceOnRoadProperly`; `PlaceOnGround` now does the same (`height above the
  road=0.99` in the log). It does not tilt the car to a slope and, when there is no ground below
  (water, out of the map), it leaves it alone.
- **`Car.SetModel` is not exposed.** Swapping a car for a model of another appearance
  (car→boat) can crash the game; it is documented as unsupported and `Car.Create` keeps picking
  the correct class from the `.ide`.
- **Verified in game on 2026-12-13** (`gtabridge-2026-12-13_235104.log`): `mimenu test
  10.3-vehicles: PASS` with the six models, `police` as law enforcement, the door opened by the
  ped and closed by `CloseDoors`, `PopBoot`, health 1000→600→1000, the height of 0.99 and the
  wreck after `Explode`.

### 5.41 Objects and world: damage without health, pickup handles and global tables

- **`CObject::ObjectDamage` is not "subtract health".** Vice City keeps no object health: the
  function (VC 1.0 EN, **0x4E0990**) returns early when `m_nCollisionDamageEffect == 0` or
  `!bUsesCollision`, and only applies the `data/object.dat` effect when
  `amount * m_fCollisionDamageMultiplier > 150`. The `60` effect of `woodenbox` (multiplier 1.5)
  needs more than 100 damage: `Damage(50)` does nothing and `Break()` (1000) destroys it. It does
  not delete it: it clears `bIsVisible` and `bUsesCollision` and the object stays in the pool, so
  `MapObject.Exists` is still `true` and the check is `HasCollision`. That is why the in-game test
  uses `woodenbox` and not any crate: without an `object.dat` entry the hit is ignored silently.
- **A pickup handle encodes slot and counter.** In VC it is
  `slot | (m_nIndex << 16)` (`CPickups::GetNewUniquePickupIndex`), and `GetActualPickupIndex`
  (0x43D360) checks that the handle's counter matches the slot's before returning the low index.
  The wrapper field at `0x24` that plugin-sdk calls `wUniqueId` is that `m_nIndex`.
  `Pickup.TryGetAt(slot)` rebuilds the handle so that `Remove` (which validates the counter again)
  works on a pickup found by walking `aPickUps`; returning the slot alone would make the removal
  fail silently.
- **`CTheCarGenerators` does have verified addresses.** The `aCarGenerators` array is at
  **0xA0DC94** (stride 0x2C) and `NumOfCarGenerators` at **0x975360**; `Create` returns the index,
  which is the handle. A negative model means "choose a car from the zone". There is no opcode to
  delete a generator: switch it off with `Switch(0)`.
- **`CZoneInfo::pedGroup` (0x42) is the `pedgrp.dat` group.** `CTheZones::SetPedGroup` confirms it
  by writing that field in the day or night slot. `CPopulation::ms_pPedGroups` has no verified
  address, so the layer reads the group from the zone and uses the `SET_ZONE_PED_GROUP` opcode
  (`Zone.SetGroup`) to change it, not a private copy.
- **What is not exposed, and why.** Blips are not enumerated because `ClearBlip`/`ChangeBlip*` need
  the full handle with its counter and `CRadar` only stores the slot; `Stats` has no
  `GetStatValue(index)` because VC keeps individual globals; and `MapObject` has no `Health` or
  object-to-object `AttachTo` (to follow another object, offset + `SetPosition` every frame).
- **Verified in game on 2026-12-14** (`gtabridge-2026-12-14_092603.log`): `mimenu test
  10.4-objects-world: PASS` with `woodenbox` (static, collision, `Damage(50)` with no effect,
  `Break()` clearing the collision), the player's zone with its `PedGroup`, the weather forced and
  restored (`ExtraSunny`, `forced=None` after `ReleaseWeather`), a $100 pickup created and found in
  the table (`handle=131072 slot=0 actual=0`) and a generator created with `admiral` (`model=#175`,
  appended at 0, `Switch(0)` and `enabled=False`). No car appears because the generator is born
  disabled; also `COMMAND_CREATE_CAR_GENERATOR` adds **0.015** to Z (`Script2.cpp`), which is why
  the position reads back `10.828` when `10.813` was requested and the check allows 0.05.

### 5.42 Player, mission and camera: what Vice City stores and what it does not

- **A mission is a flag, not an object.** `CTheScripts::IsPlayerOnAMission` (0x44FE30) returns
  `OnAMissionFlag != 0 && ScriptSpace[OnAMissionFlag] == 1`; the flag index lives at **0x978748**
  and the engine sets it when it launches a mission. The layer exposes that native as
  `GameEvents.IsPlayerOnAMission` and `Mission.IsActive` (and `Player.IsOnMission`), so the in-game
  test raises the flag by hand to check the round trip without launching a mission.
- **`MISSION_HAS_FINISHED` only does something inside a mission thread.** The handler checks
  `CRunningScript::m_bIsMissionScript` and returns when it is false (reVC `Script.cpp`), so
  `Mission.Finish`/`End` from a plugin thread is a no-op; a mod's real cleanup is `MissionScope`.
  `Fail` does write `FailCurrentMission`, which the mission script processes.
- **VC stores no mission names.** The `main.scm` header only carries sizes and offsets
  (`ReadMultiScriptFileOffsetsFromScript` fills `MultiScriptArray`), and `CRunningScript::Init`
  writes `"noname"` into every thread, so `Mission.Name` is empty for the stock missions; a thread
  a mod names with `CRunningScript.Name` reads back while it is the active mission.
- **There is no objective field.** `Mission.SetObjective`/`ClearObjective` are the `Text` help box
  (`CHud.SetHelpMessage` with the permanent flag, and `CLEAR_HELP`), not engine state.
- **`Player.CurrentWeapon` reads the real weapon table.** `CPed::m_aWeapons` is at **0x408**
  (`CWeapon[10]`, stride `0x18`, the type at `CWeapon::m_eWeaponType` +0) and the slot in hand is
  `m_currentWeapon` at **0x504**; the value matches the `GET_CURRENT_PLAYER_WEAPON` opcode.
  `MaxHealth`/`MaxArmour` are the `CPlayerInfo` bytes at **0x143/0x144** (100 in a normal game);
  they rise with `IncreaseMaxHealth`/`IncreaseMaxArmor` (`055E`/`055F`) or by writing
  `CPlayerInfo.MaxHealth`/`MaxArmour`. `Zone` is `Zone.At(Position)` and `Vehicle` the alias of
  `CurrentCar`.
- **The camera does have a readable mode and target.** `CCam::m_nCamMode` is at **0xC** and
  `m_pCamTargetEntity` at **0x1B0**. `Camera.Mode` reads and writes that `short` (the setter does
  not set up a target or position: `PointAt*`/`SetFixedPosition` do), and `Camera.Target` turns the
  pointer into an `Entity` by looking at the 3 bits of `CEntity::m_nType` at **0x50** (`2` vehicle,
  `3` ped, `4` object) and the pool's `GetRef`.
- **Verified in game on 2026-12-14** (`gtabridge-2026-12-14_094600.log`): `mimenu test
  10.6-player-mission-camera: PASS` with `money=0 wanted=0 health=100/100 armour=0/100
  zone='STREET3' weapon=Unarmed`, the admiral as `Vehicle` (handle 769),
  `Camera.Mode=CamOnAString` with `Camera.Target=Car#769`, the mission flag installed at `$8585`
  and raised by the test (`IsActive=true`, `Name=''`), the objective help box and the flag cleared
  again (`IsActive=false`).

### 5.43 Audio, FX, text and HUD: typed tables and two engine traps

- **Menu sounds are not opcodes.** VC has no `PLAY_FRONTEND_SOUND`; the real path is
  `cDMAudio::PlayFrontEndSound` (**0x5F9960**), which calls `PlayOneShot` on
  `m_nFrontEndEntity`. `FrontEndSound` pins the `eSound` ids: `MenuStarting=169`, radio
  `176/177`, `Hud=179`, `HighlightOption=195`, `EnterOrAdjust=196`, `Back=197`, `Fail=198`,
  `AudioTest=199`. `ProcessFrontEnd` always uses `FRONTEND_VOLUME` and only reads the event volume
  for the `BULLETTRACE` sounds, so the native's `volume` changes nothing for these ids. The layer
  calls the native directly (not through SCM): outside the game it throws `GameplayException`
  instead of touching 0x5F9960.
- **There are two particle tables and they are not interchangeable.**
  `CREATE_SINGLE_PARTICLE` indexes `tParticleType` (`Spark=0`, `Smoke=20`, `ExplosionMedium=42`, …
  up to `HeatHazeInDist=82`) and `ADD_MOVING_PARTICLE_EFFECT` indexes `eParticleObjectType`
  (`PavementSteam=0`, `DarkSmoke=4`, `ExplosionOnce=19`, …). The first typed overload used
  `ParticleObject` for `Fx.Particle`, which is the wrong table; it was replaced by the
  `ParticleType` enum (83 values from `src/renderer/ParticleType.h`) and `Fx.MovingParticle` keeps
  `ParticleObject`.
- **`LOAD_MISSION_TEXT` can hang the game.** `CText::LoadMissionText` looks the name up in the
  offset table declared by `main.scm` and walks chunks until it finds TKEY+TDAT; when the offset
  does not point at a valid GXT table the loop never advances (`m_ChunkHeader.size == 0`) and the
  game thread stays inside forever (not an AV: a hang, and Windows marks the window "Not
  responding"). It happened on the first 10.7 pass (`gtabridge-2026-12-14_100140.log`, last line
  `Fx: player health=100`): the test called `LoadMissionText("MAIN")`. The test no longer uses it;
  the curated method checks `CText::HasMissionTextOffsets` (0x21) and documents that it only works
  with a table the loaded `main.scm` declares.
- **`FLASH_HUD_OBJECT` only marks the element.** The handler writes `CHud::m_ItemToFlash` and the
  HUD paints it for a few frames. The radar (`8`) is clearly visible because it is redrawn whole,
  while health (`4`) and armour (`3`) are a tint over the bars and at full values are almost
  imperceptible; the call is checked from the log, not from the flash.
- **Verified in game on 2026-12-14** (`gtabridge-2026-12-14_101345.log`): `mimenu test
  10.7-audio-fx-hud: PASS` with the one-off sound and the loop (`Sound(257)`), the four menu
  beeps, the empty mission slots (`slot1 loaded=False finished=False`), the GXT keys (`M_PASS`
  centre and bottom-right, the `HELP1` box), two explosions (grenade plus a silent mine, with the
  player protected at 100 health), the `Smoke` particle and the 1500 ms `PavementSteam`, the
  coronas and gun flash, and the HUD (radar hidden and restored, two timers, three counters,
  widescreen bars and `Flash(Health/Armor/Radar)`). Audio and text were confirmed by eye and ear
  during the pass.

### 5.44 Layer quality: world generation, allocations and guards

- **Loading a save rebuilds the pools and can reuse the address.** The engine destroys the
  entities and recreates the ones in the save; a ped's slot and memory address can be the same as
  before. Comparing the pointer with the pool, which `Ped.Exists`/`Car.Exists` did, is not enough:
  the old handle would control the new entity. `CGame::ReInitGameObjectVariables` (`RestartGame`)
  and `CGame::InitialiseGame` (`InitGame`) bump `GameEvents.GameGeneration` **before** raising the
  event, and every handle wrapper remembers the generation it was built in. `Exists` compares it
  with `GameplayRuntime.IsCurrentWorld` and returns `false` when it does not match. The wrappers
  are `Ped`, `Car`, `MapObject`, `Entity`, `Pickup`, `CarGenerator`, `Blip`, `ScriptFire` and
  `Sound`. `Ensure` throws `GameplayException.Stale`, which already says the fix: **do not keep
  handles across saves**, re-resolve them with `World.TryGetPed/Car/Object` or `TryFromHandle`.
  Pure tests (runtime not attached) skip the check, since there is no world to load.
- **No closures or LINQ in the per-frame queries.** `World.NearestPed/Car/Object` captured
  `best`/`chosen` in an anonymous delegate, so every call allocated a closure and a delegate. They
  now scan the pool inline, like `RandomCharInSphere`/`RandomCarInSphere`, and allocate nothing of
  their own. `ForEach` is still the no-array shape; `All()`/`InSphere()` allocate an array (by
  design) and are meant for one-off queries.
- **Allocation audit.** `10.8-quality` measures `GC.GetAllocatedBytesForCurrentThread` over 20
  complete sweeps (the three `ForEach`, `Count`, `Nearest*`, `Random*InSphere`, the
  ped/car/object state and `Entity`) after 3 warm-up sweeps, and requires less than 64 KB per
  sweep, the same gate as the smoke (reference 3176 B/frame with 6 plugins). The result goes to the
  log; those paths use no LINQ and no `Span<T>`.
- **Table and argument guards.** The new wrappers validate before calling the native:
  `Fx.Particle` accepts `tParticleType` 0..82 and `Fx.MovingParticle` `eParticleObjectType` 0..21
  (crossing the two tables was the first 10.7 bug); `Text.LoadMissionText` requires a 1..7
  character name and the `main.scm` table; `Mission.LoadAndLaunch` rejects negative indexes;
  `Hud.Flash(HudObject)` only accepts `Armor=3`, `Health=4` and `Radar=8`; and
  `Audio.PlayFrontEndSound` only the `FrontEndSound` ids. They are mod errors, so they are
  validated **before** the thread/game check and the message says what to use.
- **Tests.** Outside the game, `GTABridge.Tests/QualityTests.cs` pins the tables, the messages and
  the generation (with `TestSupport.SetGameplayAttached` and a fake generation on the same handle).
  In game, `10.8-quality` is the "kitchen sink" demo (entities, state, world, player/mission/camera,
  audio/HUD), the 8 guards and the audit; `10.8-staleness-save` creates a ped (frozen), a car, an
  object, a pickup and an `Entity` before a manual load and requires the old values to be stale
  afterwards; generator 0 is checked when the save has one (this `main.scm` declares none and VC
  cannot remove one, so the test does not create it).
- **Verified in game on 2026-12-14.** `10.8-quality`: PASS in
  `gtabridge-2026-12-14_103842.log` with handles 257/769/6146, the state read (`proofs=None
  threat=Gun, Explosion, DeadPeds money=10 accuracy=60 animGroup=Man personality=SensibleGuy
  slot1=UNARMED`), the car (`origin=Permanent appearance=Automobile law=False occupants=0
  health=1000 door=Swinging`), the object (`static=True collision=True`), `World.Count=2/4/28`,
  `zone='STREET3'`, the pickup in slot 0, the `FollowPed` camera and the 8 guards; the audit gave
  **10,088 B/sweep** (20 sweeps, gate 65,536) and the delete/replacements were `old=257 new=3585`,
  `old=769 new=1025`, `old=6146 new=8193`. `10.8-staleness-save`: PASS in
  `gtabridge-2026-12-14_105222.log` (`RestartGame=1`) with ped 257, car 769, object 7425 and pickup
  131072 rejected (`old=False`), the three `Entity` values and the car `Entity` as well, and the
  player present in the loaded world. On that pass the reloaded save did not reuse the numbers
  (`new=False`); the "same handle, new world" case is pinned by
  `QualityTests.HandlesFromThePreviousWorldAreStale` with a fake generation, and the log keeps
  `new=False` explicit. **Phase 10 closed.**

### 5.45 Console, camera and save title (Phase 11, 11.1-11.3)

- **Console (11.1).** `ConsolePresentation` (internal, `Base/ConsolePresentation.cs`) only touches
  the console window created by `Main.EnsureConsole`: title `GTABridge <version> - GTA Vice City`,
  a 2000-row scrollback buffer, an ASCII banner at startup and ANSI/VT colours for the timestamp,
  level and `[Id]` plugin prefix. The file log stays plain text (the tests prove there is no
  `\x1b` in the log or in `RecentLines`). Colour is disabled with `NO_COLOR`,
  `GTABRIDGE_CONSOLE_STYLE=plain`, redirected output or when the console host rejects
  `ENABLE_VIRTUAL_TERMINAL_PROCESSING`; `=color` forces the attempt. The pure tests
  (`ConsolePresentationTests`) pin the plain format, colour stripping, switch policy and the
  banner. **Verified in game on 2026-12-14** (`gtabridge-2026-12-14_180654.log`,
  `mimenu test 11.1-console: PASS`): title `GTABridge 1.5.0 - GTA Vice City`, banner at the top of
  the console buffer, console mode `0x7` (VT enabled) and a session log without ANSI sequences.
- **Camera: FOV, aim point and weapon mode (11.2).** `CCamera::Process` (inside `CGame::Process`)
  copies the active camera's FOV to `CDraw::SetFOV` every frame, so `Camera.FieldOfView` does not
  only write `CCam.FOV`: it keeps a persistent override (20..150) that
  `Gameplay.CameraFovOverride` applies to `CDraw.FOV` (0x696658) in the `GameEvents.GameProcess`
  event, after `CGame::Process` and before rendering. The override is cleared with
  `Camera.ResetFieldOfView()` or when `GameEvents.GameGeneration` changes (new game/load).
  `Camera.AimPoint` reads/writes `CCamera::m_f3rdPersonCHairMultX/Y` (0xA0D91C/0xA0D924, 0..1,
  defaults 0.53/0.40) and `ResetAimPoint()` restores them; `Camera.AimTarget` uses
  `CCamera::UpdateAimingCoors` (0x467A8C) on `m_vecAimingTargetCoors` (+0x724).
  `Camera.SetWeaponMode(CameraMode, minZoom, maxZoom)` / `ClearWeaponMode()` /
  `IsFirstPersonWeaponMode` validate the weapon modes (Sniper, RocketLauncher, FirstPerson,
  M16FirstPerson, HelicannonFirstPerson, Camera) and call `SetNewPlayerWeaponMode` (0x46B90D),
  `ClearPlayerWeaponMode` (0x46FE51) and `Using1stPersonWeaponMode` (0x46B8E2). `CCamera` adds the
  wrappers `AimingTargetCoors`, `PlayerWeaponMode/MinZoom/MaxZoom` (0x700/0x708/0x70A),
  `Find3rdPersonQuickAimPitch` (0x46F7C6) and the methods above. Every out-of-range value throws
  `GameplayException` with the fix before touching the game. **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_180654.log`, `mimenu test 11.2-camera-fov-aim: PASS`): base FOV 91.91,
  overrides 95 and 55 applied to `CDraw.FOV`, reset to 91.91, `AimPoint` 0.60/0.45 and reset
  0.53/0.40, `AimTarget` round-trip and mode 34 with min 3/max 12 cleared to 0.
- **Save-slot title (11.3).** VC saves (`GTAVCsf*.b`) are a chain of `[uint32 size][data]` blocks
  with a 4-byte additive checksum at the end; block 0 starts with a 0x30-byte UTF-16LE description
  (24 wchar, zero padded) and the `SYSTEMTIME`. The game always writes the last mission name or
  the GXT key `ITBEG` ("Al principio..."). `SaveFileFormat` (internal) validates the block chain
  and checksum, reads the description and rewrites it zero-padded with a recomputed checksum.
  `SaveGame` exposes `Title` (lazily installs a detour on `C_PcSave::SaveSlot` 0x61D8B0: after the
  original save it patches the file with the title, recomputes the checksum and calls
  `C_PcSave::PopulateSlotInfo` 0x61D4A0 to refresh the slot table), `SetSlotTitle(slot, title)`
  (patches an existing save and refreshes the table), `SlotTitle`/`TryGetSlotTitle` and
  `GetSlotPath`; slots are 0..7 and titles 1..22 printable characters. Errors (slot, empty/long/
  control-character title, missing or corrupt file) are `GameplayException` before touching the
  game or the disk. Pure tests (`SaveGameTests`) use synthetic saves and temp files. **Verified in
  game on 2026-12-14** (`gtabridge-2026-12-14_180654.log`, `mimenu test 11.3-save-title: PASS`):
  `SaveSlot` with `Title='GTABridge test'` patches the file and table, `SetSlotTitle` goes from
  `Patched existing` to `Año Nuevo` with a valid checksum and an updated `PopulateSlotInfo`, and
  clearing `Title` makes the game write `Al principio...` again; the throwaway slot is deleted in
  `Cleanup`. **SDK 1.5.0, 346 tests.**

### 5.46 Combat, bullets, projectiles and crosshair (Phase 11, 11.4-11.5)

- **CWeapon (11.4).** `GTABridge/ViceCity/CWeapon.cs` adds the VC 1.0 EN binary fire methods with
  their plugin-sdk signatures: `Fire` (0x5D45E0), `FireFromCar` (0x5D44E0), `FireMelee` (0x5D2CE0),
  `FireInstantHit` (0x5D1140), `FireShotgun` (0x5CD340), `FireProjectile` (0x5CCF90),
  `FireAreaEffect` (0x5CCBB0), `FireSniper` (0x5CC730), `TakePhotograph` (0x5CC450),
  `FireM16_1stPerson` (0x5CBFF0), `FireInstantHitFromCar` (0x5CB0A0), `LaserScopeDot` (0x5CC9E0),
  `AddGunshell` (0x5D0560), `DoBulletImpact` (0x5CEE60), `Update` (0x5CA0B0),
  `Initialise`/`Shutdown`, the static helpers (`InitialiseWeapons`, `ShutdownWeapons`,
  `UpdateWeapons`, `AddGunFlashBigGuns`, `DoDoomAiming`, `DoTankDoomAiming`,
  `DoDriveByAutoAiming`, `MakePedsJumpAtShot`, `BlowUpExplosiveThings`,
  `CheckForShootingVehicleOccupant`) and `PhotographHasBeenTaken`. **Native trap:** the player path
  of `FireProjectile` (0x5CCF90) only launches while the active camera is in an aiming mode
  (`RocketLauncher` 8, `Sniper` 7, `M16_1stPerson` 34 or the runabout variants 39/40/42); with the
  normal camera it returns `false` without creating the projectile. The test arms
  `Camera.Mode = CameraMode.RocketLauncher` for the call and restores it; a non-player ped does not
  need that camera. `CProjectileInfo` exposes `MaxProjectiles = 32` and `CBulletInfo` adds
  `TryAddBullet` (returns the native bool) while `AddBullet` stays `void`.
- **Easy layer (11.4).** `Combat.Fire(Ped)`/`Fire(Ped, CVector)` and
  `Combat.FireFromCar(Ped, lookLeft, lookRight)` use the weapon in hand (active slot of
  `CPed::m_aWeapons`), validate the game thread, handle, slot, weapon and that the ped is inside a
  vehicle, and throw `GameplayException` with the fix before touching native code. `Crosshair`
  wraps `CWeaponEffects` (`gCrossHair`, 0x9786EC): `Visible`, `Position`, `Color`, `Size` (finite
  and positive only), `Rotation`, `Show(CVector, CRGBA, float = 1f)`, `Show(CVector, float = 1f)`
  and `Clear()`. `Show` stores `Global.Color` first because the binary's `MarkTarget` (0x5D5060)
  only updates active/position/size and ignores the colour arguments. `Bullet` (100 slots of
  `CBulletInfo::aBulletInfos`) and `Projectile` (32 slots of `CProjectileInfo::ms_apProjectile`)
  are live views of a slot with `Exists`, `Weapon`, `Position`, `Creator`/`Source`,
  `Velocity`/`Damage`/`DestroyTime` or `Timer`, `Count`, `All()`, `ForEach`, `At`, `TryGetAt`,
  `Spawn` (validating arguments and calling `CBulletInfo.TryAddBullet`/`CProjectileInfo.AddProjectile`),
  `Projectile.RemoveAll()` and `RemoveDetonators()`. `GameplayRuntime.EntityFromPointer` resolves
  `m_pCreator`/`m_pSource` through the ped, vehicle and object pools, so `Projectile.Spawn`
  accepts any live `Entity` (including `Entity.FromCar(car)`).
- **Pure tests and evidence (11.4).** `GTABridge.Tests/CombatTests.cs` pins the table sizes
  (100/32, `CWeapon` 0x18, `CWeaponEffects` 0x1C), inert `default` values, guards of
  `Combat`/`Bullet`/`Projectile` and `Crosshair.Size` validation; the total is **351 tests**.
  **Verified in game on 2026-12-14** (`gtabridge-2026-12-14_185835.log`, `mimenu test
  11.4-combat: PASS`): models `mp5=284 rocketlauncher=287 rocket=273`; crosshair
  `Show`/read-back/`Clear` with colour and size 1.5; `Bullet.Spawn`/`ForEach`/`TryGetAt` with
  velocity, damage 25, `DestroyTime` and expiry; `Projectile.Spawn`/`ForEach`/`TryGetAt` with
  `source=Ped`, timer and `RemoveAll`; MP5 `Combat.Fire` (clip 100->99, `WEAPONSTATE_FIRING`);
  `FireInstantHit`; rocket launcher `FireProjectile` with the camera armed as `RocketLauncher`
  and restored to `FollowPed` (`projectiles=1`, clip stays 10 because the native launch manages
  it, then `RemoveAll`). Two first-pass lessons are documented: `GiveWeapon`/`SetCurrentWeapon`
  do not update the active slot until the next frame, so wait one tick, and `FireProjectile`
  returns `false` while the camera is `FollowPed`.
- **Drive-by/CarTurret probe (11.5).** The SDK adds **no** CarTurret mechanic: it only exports the
  generic helpers above. The experimental probe lives outside the repository in
  `C:\Users\ete\Documents\GTABridge\CarTurretProbe` (net48/x86 project, `CarTurretProbe.net.dll`,
  local `GTABridge.VC` 1.6.0 package, not packed in NuGet or the release zip). It is a `Script`
  plugin with F8 to arm/disarm and F9 for a report: when armed inside a car with a gun in hand it
  picks the nearest live ped within 45 m, marks its position with `Crosshair.Show`, chooses the
  left/right side from the target relative to the car and calls `Combat.FireFromCar` every 6
  frames; without a target it alternates sides and marks a point 8 m away. It does not give
  weapons, create cars or move the player; on foot it warns and waits, and the report shows
  `armed/place/shots/missed/bullets/projectiles`. `mimenu test 11.5-driveby-turret` creates an
  admiral, loads the Uzi (model 282), checks the on-foot guard, `Player.InCar`,
  `SetCanDoDriveBy(true)`, the crosshair inside the car, two `Combat.FireFromCar` shots right and
  left (clip 50->49->48, `WEAPONSTATE_FIRING`), and a
  `Projectile.Spawn(Entity.FromCar(car), WeaponType.Rocket, ...)` whose `Source` resolves to
  `Car#769`, then `RemoveAll`, leaves the car and cleans up. **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_190715.log`): `mimenu test 11.5-driveby-turret: PASS` and the loaded
  plugin logging `[CarTurretProbe] shot=1 side=right target=Ped#513 weapon=Uzi clip=30->29
  bullets=0 projectiles=0` and `off (shots=3 missed=0)`; F8/F9 on foot were also verified
  (`armed ... on foot`, `report armed=True place=on foot`, `off`). **SDK 1.6.0, 351 tests. Phase 11
  closed.**

### 5.47 Third-person aiming ray and crosshair drawing

- **Wrappers (ViceCity).** `CCamera.Find3rdPersonCamTargetVector` (0x46F890) mirrors the plugin-sdk
  signature: `bool Find3rdPersonCamTargetVector(float distance, CVector weaponPos, ref CVector
  vecSource, ref CVector vecTarget)`. It uses the active camera and the
  `CCamera::m_f3rdPersonCHairMultX/Y` aim point; it fills `vecSource` with the origin projected onto
  `weaponPos` and `vecTarget` with the point at `distance` along the aim direction. It returns
  `true` on the normal third-person path and `false` while look-behind is held
  (`CPad::GetLookBehindForPed`); in that case it still fills the pair with the fallback ray from
  `weaponPos` along the active camera front. `CSprite2d.Draw(CRect, CRGBA, u1..v4)` (0x5786A0) is
  the texture-coordinate overload used by the HUD crosshair routine. `GameInfoTests` checks both
  prologues when `gta-vc.exe` is present.
- **Easy layer.** `Camera.GetAimRay(distance, weaponPos, out source, out target)` wraps
  `Find3rdPersonCamTargetVector`: it checks the game thread, requires a finite `distance` > 0 and a
  finite `weaponPos` (otherwise `GameplayException` with the fix before touching the game) and
  returns the same native boolean while keeping `source` and `target` on both paths.
  `PlayerMissionCameraTests` covers the pure guards. The UV overload of `CSprite2d.Draw` stays in
  the ViceCity layer like the rest of the drawing primitives (`ref-dibujo`): the easy layer draws
  the HUD through the script slots of `Txd`/`Hud.DrawSprite`, with no `CSprite2d` object or UVs of
  its own.

### 5.48 P1/P2 coverage and documentation cleanup (W4-W7, E7, D1)

- **Complete `CHud` (W4).** `CHud.cs` covers the 15 methods of `CHud.cpp` (10EN): `Draw` 0x557320,
  `DrawAfterFade` 0x5566E0, `DrawFadeState` 0x55BD20, `GetRidOfAllHudMessages` 0x55C200,
  `Initialise` 0x55C8A0, `IsHelpMessageBeingDisplayed` 0x55BFB0, `ReInitialise` 0x55C440,
  `ResetWastedText` 0x556570, `SetBigMessage` 0x5565B0, `SetHelpMessage` 0x55BFC0,
  `SetMessage` 0x5566A0, `SetPagerMessage` 0x5565A0, `SetVehicleName` 0x55BFA0,
  `SetZoneName` 0x55C1F0 and `Shutdown` 0x55C7F0, plus the state fields
  (0x78C5F8..0xA10B45). **Rule 10:** `SetZoneName` and `SetVehicleName` store the pointer
  (`0x97537C` and `0xA0FC98`), so the wrapper copies into persistent UTF-16 buffers; booleans
  use `MarshalAs(U1)`. The easy layer exposes `Hud.IsHelpMessageDisplayed`,
  `SetZoneName`/`ZoneName`, `SetVehicleName`/`VehicleName` and `GetRidOfAllHudMessages`.
  Verified in game with `p1-w4-hud`.
- **`CTheScripts.StartNewScript(string)` (W5).** It throws `NotSupportedException`: Vice City's
  `main.scm` entry points are byte offsets (`MultiScriptArray`) and `CRunningScript::Init`
  writes `"noname"`, with no name table. Use `StartNewScript(int)` (0x450270) with a known offset
  inside `ScriptSpace` (0x821280, 260512 bytes) or `StartTestScript()` (0x44FE60);
  `ReadMultiScriptFileOffsetsFromScript` (0x45E530) fills the offset table. Verified in game with
  `p1-w5-scripts`.
- **W7 and E7.** The new wrappers live in `GTABridge/ViceCity` and `GTABridge/Gameplay`; their
  addresses and ABI notes are in `docs/cobertura-vc.md` (§ P1/P2 additions) and in the XML.
  **W7:** `CCamera`, `CAnimManager`, `CRadar`, `CPlaceable`, `CFileLoader`, `CClumpModelInfo`,
  `CBox`/`CSphere`/`CColSphere`/`CColBox`, `CQuaternion` (real convention
  `angle = 2*acos(real)`), `CKeyboardState.Clear`, `CPad`, `CWeapon`. **E7:** forces/impulses on
  `Ped`/`Car`/`MapObject`, `Ped.AttachTo`/`Detach`, `CPathFind.DoPathSearch` 0x439070,
  `World.FindPath`, `Zone.AudioZone*` and `Audio.*` over `cDMAudio`. Native delegates are lazy or
  bound after `Memory.IsViceCityImage()`; outside `gta-vc.exe` the paths are inert or throw
  `GameplayException`. Evidence: `p2-w7-wrappers` and `p2-e7-physics-path-audio`.
- **D1 (this cleanup).** `Player.MaxHealth`/`MaxArmour` reconciled with
  `CPlayerInfo.MaxHealth`/`MaxArmour` (0x143/0x144) and the opcodes `INCREASE_PLAYER_MAX_HEALTH`
  0x055E / `INCREASE_PLAYER_MAX_ARMOUR` 0x055F; `SET_FREE_HEALTH_CARE` is 0x0414.
  `docs/comandos-gameplay.md` (ES/EN) fixes `IncreaseMaxArmor` and the opcodes, and
  `Ped.ClearFollowPath` (0x0549) is listed as generated. Consistency is pinned by
  `GTABridge.Tests/DocsConsistencyD1Tests.cs` and in game by `mimenu test
  p2-d1-docs-consistency`.

---
## 6. Validation

### 6.1 Outside the game

```powershell
dotnet build GTABridge.Managed.slnf -warnaserror
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
```

The build must give **0 warnings** and the tests must pass (134 in the last cut; 18 are from
`GTABridge.Gameplay`). If you add a pure piece (Wait, Model, Territory, MissionScope, encoding),
add its test in `GTABridge.Tests/GameplayTests.cs`.

### 6.2 In game: `VCGameplayDemo` (removed; historical record)

> The `VCGameplayDemo` project was removed from the repo on 2026-12-12. The steps below describe
> the original pass and are kept as a record; the cited logs are still the evidence. For a new
> verification use `GTABridge.Smoke` (**F7**) or create a separate mod project.

1. Compile and deploy:
   ```powershell
   dotnet build GTABridge.Managed.slnf -t:Deploy
   ```
   Check that `VCGameplayDemo.net.dll` is in the plugins folder
   (`<juego>\GTABridge`), next to `GTABridge.dll`.
2. Start VC 1.0 EN and **load a save game** (the menu does not count).
3. After a few seconds the message
   `GTABridge.Gameplay: cargando male01...` should appear and then
   `Ped con M4. T = territorio, C = coche, R = misión, G = catálogo, B = estado, U = salir.`
4. There should be a ped near the player, with an M4, and a red blip on the radar.
5. Press **T**: a 60×60 territory appears with a translucent purple area and border on the
   radar and on the map (open the map with **Esc**), plus a red blip. Leave the square and
   enter again; after 6 s inside it should be captured (the area turns cyan, the blip green,
   message and log line).
6. Press **C**: it requests `infernus` (explicit streaming), creates it next to him and puts a cyan blip on it.
   Press **C** again: it deletes it. The model must not remain loaded on exit.
7. Press **R**: it starts a 6 s mission with `MissionScope.Begin("Demo")`. It should request `taxi`,
   create it at the closest road node (with the node's heading), put a yellow blip on it
   and show the **real name of the zone** (for example `Little Havana`, never `(sin zona)`) with
   its level and densities. After 6 s the taxi, its blip and the model must disappear **without** the
   demo deleting them by hand; the log must not keep any `Delete`/`Remove` of the mission.
8. Press **G**: catalogue tour inside `MissionScope.Begin("Tour")`. It should request an object
   (`crate` or the first valid candidate), create the object with a green blip and a money pickup
   with a blue blip, show a HUD help, shake the camera and draw a corona for 2 s, and
   finish with the mission passed tune. After a few seconds the object, the pickup, its
   blips and the model must disappear on their own; the help and the corona are game effects.
9. Press **B**: state batch. It reads the nine `Gang` slots, rewrites the Cuban with the same
   values, loads and removes the `intro` dictionary, looks for a public phone within 100 m of the
   player (or uses the known Ocean Beach cabin), turns it on for 1.2 s and turns it off, creates a script garage
   outside the map (only once per session, because VC has no command to destroy it) and
   opens/closes it, and applies and cancels a `Restart.OverrideNext`. Nothing visible must change and no garage
   must be left inside the city.
10. Press **U**: territory, car, ped and blips disappear and
    `GTABridge.Gameplay: demo terminada.` is printed.
11. Open the log (`<plugins>\logs\...` or the console) and look for:
    - `[VCGameplayDemo] GTABridge.Gameplay: partida detectada; pidiendo male01...`
    - `[VCGameplayDemo] GTABridge.Gameplay: ped Ped(n) creado con M4 en ...`
    - `[VCGameplayDemo] GTABridge.Gameplay: blip Blip(n) añadido`
    - `[VCGameplayDemo] GTABridge.Gameplay: sphere Sphere(n) creada`
    - `[VCGameplayDemo] GTABridge.Gameplay: territorio 'DEMO' creado...`
    - `[VCGameplayDemo] GTABridge.Gameplay: territorio capturado 'DEMO'`
    - `[VCGameplayDemo] GTABridge.Gameplay: coche Car(n) creado; blip Blip(n)`
    - `[VCGameplayDemo] GTABridge.Gameplay: misión en RoadNode(...) (nivel ..., zona ...)`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour con MissionScope; stats asesinatos=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour objeto MapObject(n) (...)`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour pickup Pickup(n) de 100`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour HUD y cámara onScreen=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour audio (melodía de misión superada)`
    - `[VCGameplayDemo] GTABridge.Gameplay: gang Cuban coche=... peds=... armas=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: txd intro con sprite 1 enviado` / `retirado`
    - `[VCGameplayDemo] GTABridge.Gameplay: teléfono Phone(n) activado...` / `apagado`
    - `[VCGameplayDemo] GTABridge.Gameplay: garaje Garage(n) ... open=... closed=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: restart override aplicado y cancelado`
    - `[VCGameplayDemo] GTABridge.Gameplay: limpieza (blips, ped, coche, territorios, modelo)`
    - Any `GTABridge.Gameplay` with `not loaded`, `handle` or `thread`.
    - `Unhandled exception` or a minidump.
12. Also test:
    - Pressing **U** while the **R** mission (or the **G** tour) is running: the open scope
      closes when the script stops and no taxi, object or pickup remains.
    - Loading another save game with the ped/car/territory alive: the script must restart and no
      garbage must remain (the open scopes are discarded without calling opcodes).
    - Going out to the menu and back in: `Game.IsPlaying` activates the flow again.

### 6.3 What each failure means

| Log / symptom | Probable cause | What to look at |
|---|---|---|
| `Ped.Create: model ... is not loaded` | Missing `Streaming.LoadModel` or created before waiting | The streaming `yield return` |
| `Ped.Create: ... is not a ped model` | Car/object name | The `peds` block of the `.ide` |
| `... there is no CPed in the pool` | `CREATE_CHAR` failed (pool full, odd model) | Ped pool, model id |
| `handle ... no longer exists` | Handle stored between sessions | `Exists` before using |
| `called from a thread that is not the game thread` | Command on its own thread | Move to `OnTick`/`Script` |
| AV as soon as creating | Unexpected model/type/handle | Minidump + `Ped.Create`/`Car.Create` breadcrumb |
| The text does not appear | `CMessages` not initialised or font not ready | Test in game, not in the menu |
| The blip does not appear | `CRadar` not initialised | Test in game; `Blip.Exists` |
| `Car.Create: ... is not loaded` | Missing wait for `Streaming.LoadModel(Model.Infernus)` | The demo's `C` key |
| `LoadModel` does not finish and the script stops responding | The model was requested without pumping the queue (`Pump`) | `Streaming.LoadModel` already does it; do not use `RequestModel` + `Wait` by hand |
| `Territory` does not capture on appearing inside | `RequireEntry` is active | Leave and enter again |
| `Sphere`/`Pickup` always `Exists` | The game does not expose an "does it exist?" for them | Use `HasBeenCollected`/`IsExtinguished` or the object's own state |

For a native fault, attach the `.dmp` from `logs` and the last breadcrumb line
(`GTABridge.Gameplay Ped.Create: modelo #...`). See [`depuracion.md`](depuracion.md).

### 6.4 Phase 0 closing criterion — **closed**

- [x] `VCGameplayDemo` creates the ped, gives it the M4, sets the blip and shows the text.
- [x] `U` cleans ped and blip; no garbage remains when loading again.
- [x] There is no AV, no unexpected `GameplayException` and no thread warning.
- [x] The log confirms the cycle `RequestModel -> HasModelLoaded -> Create` (`male01` was already
      loaded; the real request was not exercised until `infernus`, see §5.14).
- [x] Tests and `-warnaserror` build remain green.
- [x] This document reflects the result and moves the piece to `Verified`.

**Evidence:** the user ran the demo in VC 1.0 EN and confirmed the ped with M4, the blip, the
text and the cleanup; the log showed `Ped(257)` and `limpieza (blip, ped, modelo)`. The only
anomaly was the `Blip(invalid)` of the creation frame, fixed in §5.11. The first Phase 1 test
with `infernus` uncovered that `LoadModel` was not pumping the streaming queue (§5.14).

### 6.5 Phase 1 closing criterion — **closed**

- [x] **T**: territory created, **area visible on radar and map** (fill/border, alpha), blip,
      capture after leaving/entering and green blip.
- [x] **U** also deletes the territory blips and its overlay (no remains).
- [x] **C**: `infernus` requested, **loaded with `Streaming.Pump`** (non-blocking), created, cyan blip
      and deleted with the second press.
- [x] While **C** loads the car, **T** and **U** keep responding (or the 15 s timeout
      cuts with a clear error).
- [x] The cleanup of **U** deletes car, ped, blips, territory and releases both models.
- [x] `Player`, `World`, `Clock`, `Sphere` and `Stats` do not throw exceptions or AV.
- [x] `-warnaserror` build, tests and `docs/web/api.json` up to date.
- [x] If everything passes, change the batch state to `Verified` in §2 and in the plan.

**Evidence:** the user ran `VCGameplayDemo` in VC 1.0 EN and confirmed with screenshots the purple
translucent area (radar and map), its change to cyan with a green blip after the capture, the
`infernus` with explicit streaming and the complete cleanup with **U**. The red car that remains on
screen is the one from `VCVehicleSpawner` (another mod), which has no blip and this demo must not
delete it. The three faults uncovered by this pass (`LoadModel` without `Pump`, the packed `Blip`
handle and the territory without a visible area) are fixed and recorded in §5.14–§5.16.
### 6.6 Phase 2 closing criterion — **closed**

- [x] **R** creates taxi + blip + model inside `MissionScope` without AV.
- [x] When the 6 s finish, taxi, blip and model disappear on their own (without `Delete` in the demo).
- [x] `Zone.At` returns a real zone (name and densities, not `(sin zona)`).
- [x] The rest of the demo (**T** and **U**) keeps working: territory, capture and cleanup.
- [x] `-warnaserror` build, tests (128) and `docs/web/api.json` up to date.
- [x] `MissionScope`/`Roads`/`Zone` moved to `Verified` in §2 and in the plan.

**Evidence (2026-12, VC 1.0 EN):** the log of 18:21, before the fix, showed
`nivel LEVEL_GENERIC, zona (desconocida)`. The one of 18:35, already with the fix, shows:

```
misión en RoadNode(72,9, -855,8, 9,3; 107°) (nivel LEVEL_BEACH, zona STREET3, densidad coches 10/peds 12)
```

The capture of the first pass shows the taxi with a yellow blip and, after 6 s, the message
`Fin de la misión: taxi, blip y modelo se liberan solos` with the taxi already out of the scene. The
same session continued with **T** (three territories and capture) and **U**
(`limpieza (blips, ped, coche, territorios, modelo)`), without handle, thread or AV errors.

**Extra checks (they do not block closing):** aborting with **U** halfway through the mission and loading
another save game with an open scope are covered by the pure tests of `MissionScope`; it is worth
repeating them in game the next time that path is touched.

**Exercised in game:** `Rc`/`Heli`/`Boat`/`Plane`/`Tank` were validated with **V** in demo
0.5.3 (§6.9); the boat needed the water detection fix of §5.26.

### 6.7 Catalogue tour closing criterion — **closed**

- [x] **G** creates a `MapObject` (`barrel1`, handle 7425) with a green blip and a money `Pickup`
      (handle 131072) with a blue blip, without AV.
- [x] `Stats` (`0/0/0,0%`) and `Camera` are read without exception; `Hud.ShowHelp` shows the help.
- [x] `Audio` plays the mission passed tune.
- [x] At the end, object, pickup, blips and model disappear on their own (confirmed on screen).
- [x] `Fx.Corona` (continuous flash), `Camera.Shake` (shake) and `Hud.ShowHelp` (help box)
      confirmed visually by the user.
- [ ] Pressing **U** during **G** cuts the tour and leaves no remains (not tested in this pass).
- [x] The log collects `tour objeto`, `tour pickup`, `tour HUD y cámara` and `tour audio`.

**Evidence (2026-12, 18:57):** the tour started at 18:57:19 and finished at 18:57:22. The log
shows `stats asesinatos=0 coches=0 progreso=0,0%`, `tour objeto MapObject(7425) (barrel1) en
149,5, -840,9`, `tour pickup Pickup(131072) de 100`, `tour HUD y cámara onScreen=True` and `tour
audio (melodía de misión superada)`. The user confirms that, without pressing **U**, the object, the
pickup and its blips disappeared on their own when the scope closed, that the tune played and that
he saw the help box, the corona and the camera shake. The object's position (about 65 m east of the
spawn) corresponds to a player who had moved before pressing **G**, not to an offset error. Cutting
with **U** halfway through the tour remains an optional check.

### 6.8 State batch closing criterion — **closed**

- [x] **B** reads the nine `Gang` slots without AV and writes the Cuban with the same values.
- [x] `Txd.LoadDictionary("intro")` + `Txd.LoadSprite` + `Txd.Remove` run without AV and without
      breaking the HUD or the radar.
- [x] `Phone.Grab` finds a cabin within 100 m (or returns an invalid phone without
      calling the opcode); `TurnOn` turns it on and `TurnOff` turns it off without AV, even if the cabin is far
      from the camera (in that case it is not heard). Pressing **B** several times reuses the same
      `Phone(n)` and does not consume the neighbouring cabins.
- [x] Reactivating the same cabin sounds again on every press. **Confirmed in 0.4.6:** the
      state is activated and deactivated, and the ring sounds on every press. The cause was the phase of
      1880 ms of `CPhoneInfo::Update` (§5.22), not the reuse; the demo aligns the turn-on
      with the silent half and leaves it on for 4 s.
- [x] `Garage.Create` returns a handle, `Open`/`Close` do not throw and, with the
      `ForScriptToOpenAndClose` type and 4 s of waiting, `IsOpen`/`IsClosed` give `True`. The garage is created
      only once per session and far from the city.
- [x] `Restart.OverrideNext` + `CancelOverride` do not throw and do not change the current respawn.
- [x] The log collects `gang`, `txd`, `teléfono`, `garaje` and `restart`; there is no AV or exceptions.
- [x] If everything passes, move `Gang` (reads and write), `Txd`, `Phone`, `Garage` and `Restart` to
      `Verified` in §2 and in the plan.

**Evidence (2026-12-02, 19:43–19:56, demo 0.4.2/0.4.3, `gtasdk-2026-12-02_194303.log` and
`gtasdk-2026-12-02_195418.log`):** the batch ran several times without AV or exceptions. The nine
`Gang` were read (Cuban car 164, peds 83/84) and the Cuban was rewritten with its values; `Txd`
loaded `intro`, sent sprite 1 and removed it; `Restart` applied and cancelled the override; the
`Garage(0)` was created once and, with type 19 and 4 s, gave `open=True closed=True`; `Phone(0)` was
reused in the five presses of 0.4.3.

**Closing (2026-12-03, demo 0.4.6, `gtasdk-2026-12-03_090205.log`):** five presses of **B**
reuse `Phone(0)`. On each one, `TurnOn` falls in `half=silent` (with `visible=True`), the state
goes `3 → 9 → 3` and after 2 s the log already shows `half=ring`; there is no `pickingUp`, `callBackPed` or
`displaying`. The garage gives `open=True closed=True` and `Restart` applies and cancels the override. The
user confirms that the cabin shake and the sound start together on all five. Without AV or
exceptions.

### 6.9 Special vehicle batch closing criterion — **closed**

- [x] **V** on foot loads `landstal`/`rcbandit`/`rcgoblin`, puts the player in the temporary car and
      runs `Rc.GiveCar` (010C) without AV; `Rc.GetCar` returns a valid `Car` with model
      `rcbandit` and `GetVehicleAppearance() == AUTOMOBILE`.
- [x] `Rc.SetDetonate`/`SetDetonateOnContact` and `Rc.BlowUpBuggy` (0409) run without AV; the
      fade returns the camera and the RC car ceases to exist (`mismo=False`).
- [x] `Rc.GiveModel("rcgoblin")` (046E) changes the RC model and `Rc.RemoveBuggy` (04DB) exits without
      explosion; the second fade also finishes.
- [x] `Heli.SetStabiliser`/`SetOrientation`/`ClearOrientation`/`GotoCoords`/`FireHunterGun`/
      `MakeComeCrashingDown` run on a `hunter` without AV and the log shows movement after 04A2
      (the helicopter flies and crashes far away).
- [x] `Boat.SetCruiseSpeed`/`Goto`/`Anchor`/`Stop` run on a `speeder` in water detected
      by the demo; the log shows movement after 02D3.
- [x] `Plane.GotoCoords` (04D2) runs on a `deaddodo` without AV; the log warns that the
      `flight2.dat` path rules (in VC there is no free AI plane with a stock model, §5.25).
- [x] `Tank.SetDetonateCars` (0493) runs on a `rhino` without AV.
- [x] At the end, the `MissionScope` leaves the scene without cars or models from the batch, the player
      is back on foot and the wanted level is the one before pressing **V**.
- [x] If everything passes, move `Rc`/`Heli`/`Boat`/`Plane`/`Tank` to `Verified` in §2 and in the plan.

**Notes from demo 0.5.3:** the boat needs water within 640 m; the search uses
`CWaterLevel.GetWaterLevelNoWaves` (real table, not "lack of ground") and requires that there is no collision
above the surface. It is created at `nivel + 0.5 m`, so it floats from the first frame
(§5.26). If it does not find water, it is skipped with a warning and **V** can be repeated on the coast. The RC
Bandit is detonated at 30 m so that the explosion does not reach the player. The helicopter appears 35 m
ahead, 1.5 m above the ground, and it is given 7 s of rotor before crashing it. The camera follows
helicopter, boat, plane and tank with an explicit mode (`ModeCamOnAString` 18 / `ModeBehindBoat` 22)
and `SwitchJumpCut` 2; it is restored with `RestoreJumpCut`. The tank appears 14 m ahead and is kept
for 4 s. The plane is a `deaddodo` over the water (or at 120 m over the player); after 0.5 s it sticks to
`flight2.dat`, the camera follows it and 04D2 is called, which runs but does not rule over the path
(§5.25). Each `PointAt` is followed by a line
`cámara <vehículo>: cam=... vehículo=... distancia=...m`; if the camera did not move, that distance
gives it away even if the vehicle log is correct.

**Evidence:** the **V** pass of demo 0.5.1 was recorded in
`gtasdk-2026-12-03_095851.log`: clean RC (010C/046E/0409/04DB), helicopter with `estado=3` and 25 m
of movement, boat with 31 m of movement and tank without AV. The user confirmed that the camera stayed
fixed behind the player with a grey sky when following helicopter, boat, plane and tank; the log
also showed the 2,838 m jump of the `deaddodo`. In the 0.5.2 pass
(`gtasdk-2026-12-03_101918.log`) the user confirmed that **helicopter, `deaddodo` and tank are already
seen properly** (camera at 17.5 m, 13.7 m and 11.3 m respectively), but the boat was still under the map
(`182,1, -1150,0, 6,5` → `z=-79,9`), which is the fault of §5.26 fixed in 0.5.3. The right
turn of the helicopter after shooting is the fall of `0564` (`MakeComeCrashingDown`), not a fault.

**Closing (2026-12-03, demo 0.5.3, `gtasdk-2026-12-03_103126.log`):** complete **V** pass without
AV or exceptions. RC: `010C` with valid `bandit`, `0409` leaves `mismo=False`, `046E` changes to
`goblin` and `04DB` exits clean. Helicopter: camera at 17.5 m, 1.2 m and 24.7 m of movement and `0564` at
69.8 m of height. Boat: real water at `814,5, -1020,9` (level 6.0, at 400 m), camera at 19.4 m,
`z=6,0` and **30.5 m of movement** after 02D3. Plane: camera at 13.2 m and 75.7 m travelled along
`flight2.dat`. Tank: camera at 11.3 m and 0493 `contacto=true/false`. The user confirms
visually that the boat floats and sails, and that helicopter, plane and tank are seen properly. The
`MissionScope` closes with `limpieza (blips, ped, coche, territorios, modelo)`. Batch **closed**;
`Rc`, `Heli`, `Boat`, `Plane` and `Tank` move to `Verified`.

### 6.10 Typed catalogue closing criterion (Phase 0) — **closed in game**

- [x] `tools/CommandGen` (net8) with `--refresh-data`, `--generate`, `--check` and `--self-test`.
- [x] Committed snapshots: `natives.json`, `enums.json`, `models.json`, `zones.json`,
      `gxt-keys.json`; `--check` needs neither the game nor the network.
- [x] `NativeTable.g.cs` with the 1,436 natives and `Native.Call/Check/Run/Get<T>` with validation of
      name, arity, type, `Enum.IsDefined` and model type.
- [x] 46 generated enums (857 members) and aliases in `PedType`/`Weather`/`PickupType`/`GarageType`.
- [x] `Model` (126 peds + 107 vehicles), `WeaponModel` (37), `ObjectModel` (317 common),
      `ZoneKey` (44) and `NavZoneKey` (12) and `GxtKey` (2,449), resolved by name and cached.
- [x] Typed overloads in `Text`, `Ped`, `Player`, `Car`, `Camera`, `Zone`, `Gang`, `World` and
      `Pad` (keys and buttons).
- [x] `docs/comandos-vc.md`, `docs/catalogos-vc.md` and `docs/coverage.json` generated; CI with
      `--self-test` and `--check`; `docs/web/api.json` regenerated.
- [x] `-warnaserror` build, 144 tests and `--check` clean.
- [x] In-game pass with **P** (demo 0.6.0): `TextFont`, `TextStyle`, `Model.Male01`,
      `WeaponType.M4`, `Native.Call`/`Check`/`Run`. Validated on 2026-12-03
      (`gtasdk-2026-12-03_170944.log`, 17:10:22): ped `Ped(513)` with `WeaponType.M4=26`,
      car `Car(769)` with `AvoidCars` and `seatFree=True`, `Native.Check`/`Run`/`Call` correct and
      cleanup after 2.5 s. The `$-1` shown by `M_PASS` is the GXT money placeholder:
      `PRINT_BIG` does not pass a number (it is cosmetic, not a fault).
- [x] **Fix of 2026-12-03:** the batch's `Zone.IsPlayerIn(ZoneKey.Street3)` was not a
      valid `False`: the label did not exist in `navig.zon` and the game read
      `0x94B990 + 0xFFFF * 0x38`; depending on the session it returned garbage or fell at `0x4DD75A` (§5.29).
      Now the demo uses `NavZoneKey.Beach2` (the player is in `BEACH2`) and the API does not accept a
      `ZoneKey` in the zone opcodes.
- [x] Visual revalidation of the weapon (2026-12-03, `gtasdk-2026-12-03_171725.log`): the first pass
      gave the M4 but did not load `WeaponModel.M4`, so the weapon was not drawn (§5.28). The
      batch now loads the model, calls `SetCurrentWeapon` and the ped is seen with the M4 in hand;
      `current=WEAPONTYPE_M4`, `m4Loaded=True`, `slot6` (the M4 goes in slot 6 of `weapon.dat`).
### 6.11 Phase 1, `Ped`/`Text` pilot (closed in game)

Phase 1 starts with the two classes that best test the emitter without creating a huge API.
`tools/CommandGen` now emits `GTABridge/Gameplay/Generated/Commands/Ped.g.cs` and
`Text.g.cs` from `natives.json`:

- **189 wrappers**: 158 from `Ped` (Sanny class `Char`) and 31 from `Text`.
- **42 `CoveredBy`**: 40 `Char` commands and 2 `Text` commands already have a curated member with the
  same signature (for example `Ped.Delete`, `Ped.IsDead`, `Text.ClearHelp`); they are marked in
  `CuratedCommandCoverage` and are not duplicated.
- **Types**: `gxt_key` → `GxtKey`, `zone_key` → `NavZoneKey`, `model_*` → `Model`, `Char` → `Ped`,
  `Car` → `Car`, `Object` → `MapObject`, Sanny enums → Gameplay enum (or `PedType`/`MoveState`
  of the SDK); `string` → `ScriptString`.
- **Outputs**: one typed output; three `float`s are returned as `CVector`; the constructors
  (`CREATE_CHAR`, `CREATE_CHAR_AS_PASSENGER`, ...) return the handle already wrapped in `Ped`.
- **Conditions**: `bool`; instance ones without arguments are emitted as a property
  (`ped.IsInAnyCar`). Conditions with outputs and commands with non-representable types are
  left out until an override exists.
- The instance wrappers call the private `Ensure` of the partial `Ped` and pass `Handle` to the
  opcode bridge; the static ones do not touch the receiver's handle.
- `coverage.json` gains `typed.generated` (189) and `typed.coveredBy` (42); `docs/comandos-vc.md`
  adds the table by class.

Demo **0.6.1** adds key **F**: it creates a ped with the generated `CREATE_CHAR`, reads
`GetCoordinates`/`GetOffsetInWorldCoords`/`GetHealth`, checks `DoesExist`, `IsInCar` and
`IsInZone(NavZoneKey.Beach2)`, runs `SetIdle` and `Text.Display`/`DisplayWithNumber`/`ClearPrints`,
and deletes the ped **after 2.5 s** (it is a test ped: the disappearance is the cleanup of the
`finally`, not a fault).

**In-game validation (2026-12-03, `gtasdk-2026-12-03_181903.log`):** three **F** passes
without AV; `Ped.Create=Ped(769/1025/1281)`, `GetCoordinates=84,0, -848,8, 11,8`,
`offset=85,0, -848,8, 11,8`, `GetHealth=100`, `DoesExist=True`, `IsInCar=False`,
`IsInZone(BEACH2)=True`, `Text` commands executed and `Fase 1: ped liberado` after 2.5 s. The
same session revalidated **P** with `Zone.IsPlayerIn(NavZoneKey.Beach2)=True` and
`Native.Check(IS_PLAYER_IN_ZONE, BEACH2)=True`. What the demo exercises becomes `Verified` (the
constructor, reads, condition, action and the four `Text` commands); the rest of the wrappers
remain `Generated` until they are exercised.

The same demo records a key trace (`GameEvents.Keyboard`) for its shortcuts
(**U T C R G B V P F**): every press leaves `GTABridge.Gameplay: tecla <nombre> recibida (VK <código>)`
in the log. It serves to separate the three possible cases when a shortcut does not respond: the key
does not reach the game (window without focus), it arrives but the loop does not see it (`GameTicking`
is not emitted while the game is paused; the `IsKeyJustPressed` edge is lost) or the shortcut ran and
failed (the error line remains). Without that trace, a `P` that does nothing and a `P` that never
arrived are indistinguishable in the log.

---

### 6.12 Phase 1, full catalogue with class (**closed in game**)

The pilot proved the emitter; the next step was to scale it **until closing the Sanny catalogue**.
`TypedCommandTypes` goes from 2 to **38 Sanny classes → 36 C# types** (`Audio`+`Sound` → `Audio`,
`Weather` → `World`, `Path` → `Roads`, `Shortcut` → `TaxiShortcut`) and
`CuratedCommandCoverage` from 42 to **172** entries. Result in `coverage.json`:

| | Commands | |
|---|---:|---|
| Generated (`Generated/Commands/*.g.cs`, 39 files) | **612** | |
| `CoveredBy` (curated catalogue) | **172** | |
| Out of scope, documented | **44** | 7 classes |
| **With class in Sanny** | **828** | |
| Total natives | 1,436 | 608 without class in Sanny: only with `Native` |

That is: **784/828 (95%)** of the commands with class have a typed wrapper, **55%** of the
1,436 natives. The only thing left out is the 7 classes excluded on purpose (table at the end). The
historical goal of "881" is reconciled: Sanny only classifies 828 natives.

What had to be solved in the emitter (all covered by `--self-test`):

- **Multiple outputs as `out`** in Sanny order, not just one: `Car.GetColors(out color1,
  out color2)`, `Player.GetWheelieStats` (6), `Pad.GetPositionOfAnalogueSticks` (4). One output is
  still the return value and three `float`s are still a `CVector`.
- **Constructors without a special case**: a static `Create` returns the handle, checks beforehand that the
  `model_*` is loaded (`GameplayException.ModelNotLoaded`: the emitter does not request the model) and
  registers the handle in the active `MissionScope` (`MissionScope.Track`) for `Ped`, `Car`,
  `MapObject`, `Blip`, `Pickup`, `ScriptFire` and `Sphere`.
- **Implicit receiver per class**: `Player` uses `Index`, the rest `Handle`; a static command (or one of
  a static host such as `World`) does not touch the receiver.
- **`SfxMission`** has no enum table (Sanny declares it as text): `ScriptString` is emitted, never
  a raw `string` (rule 7). That is how `Audio.LoadMissionAudio` goes in.
- **`WeatherType`** is in `SkipEnums` because the SDK already exposes `CWeather.Weather`; the emitter's
  alias avoids a second enum with the same values.
- **Special vehicle, sound and weather classes**: `Rc`, `Heli`, `Boat`, `Plane`, `Tank` and
  `Sound` remain only as `CoveredBy`; `Weather` maps to `World` because `World.SetWeather`,
  `SetWeatherNow` and `ReleaseWeather` already cover 3 of its 4 commands. Without its own commands no file is
  emitted (an empty partial would break the curated type).
- **Clashing names**: `Game` → `GameRules` (the SDK facade is already `GTABridge.Game`) and
  `Shortcut` → `TaxiShortcut` (`System.Windows.Forms.Shortcut`, which the demos use for the keys).
- **`CarGenerator`** needs its own handle: new curated struct (`Handle`, `Exists`,
  `FromHandle`, `Ensure`) for the output of `CREATE_CAR_GENERATOR` and the receiver of `Switch`.
- **`Roads`** (Sanny class `Path`) keeps what the curated catalogue does not cover:
  `AddRoutePoint` and `RemoveRoute`; the other 9 commands are `CoveredBy`.

**Demo 0.7.x, key Y** (`TypedFamiliesTour`): with the demo car if it exists, it exercises the
generated wrappers of `Player` (coordinates, heading, weapon, `IsInZone`, `IsInAnyCar` and the 6-output
signature), `Car` (`GetCoordinates`, `GetOffsetInWorldCoords`, `GetColors`, `GetModel`, `GetDriver`,
`GetSpeed`, passengers), `World` (`GetGroundZFor3DCoord`, `IsAnyPickupAtCoords`), `Camera`
(`IsPointOnScreen`, `GetDebugCoordinates`), `Blip.AddForCoord`, `Pad` (`GetPositionOfAnalogueSticks`,
`GetControllerMode`, `IsInCarFireButtonPressed`), `GameRules` (7 reads), `Roads.AddRoutePoint` /
`RemoveRoute`, `StuckCarCheck` (`Add`/`IsCarStuck`/`Remove`), `TaxiShortcut` (the 4 commands, with
`ClearTaxi` at the end), `KillFrenzy.ReadStatus`, `CarGenerator.Create` + `Switch(0)` (turned off on the
spot with `CCarGenerator.SwitchOff`, because VC has no command to delete a generator) and
`MapObject.Create` inside a `MissionScope` that deletes it on close (§6.10). Keys:
**U T C R G B V P F Y**.

**In-game validation (2026-12-03)** — two sessions, without AV and without errors in the log:

1. **On foot** (`gtasdk-2026-12-03_194603.log`, demo 0.7.0, key **L**): `Player`, `World`, `Camera`,
   `Blip`, `Pad`, `GameRules`, `Roads`, `TaxiShortcut`, `KillFrenzy` and `MapObject.Create=barrel1`
   (the `MissionScope` deleted it). That log left two things: key **L** clashed with
   `VCVehicleSpawner` (the `infernus` that appeared was not from the tour) and `HasSaveGameFinished=True`.
2. **With car** (`gtasdk-2026-12-03_195516.log`, demo 0.7.1, **C** and then **Y**):
   `Car.GetCoordinates=81,3, -848,9`, `GetColors=1/1`, `GetModel=#141`, `GetSpeed=0,0`,
   `pasajeros=0`, `driver=Ped(invalid)`; `StuckCarCheck.Add/IsCarStuck=False/Remove`;
   `CarGenerator.Create=CarGenerator(0)`, `NumCarGenerators 0->1`, `Switch(0)` leaves
   `Enabled=False` (confirms that **0 turns off** the generator) and `SwitchOff` likewise.

`Verified` covers what was exercised in those two passes (the 14 groups of the demo list, plus
`Ped`/`Text` of §6.11). The rest of the 612 wrappers remains `Generated`: it will be marked when it is
exercised, not before. `GameRules.HasSaveGameFinished` (opcode `03D9`) returns `True` in a new
session; it remains `Generated` until it is confirmed against the binary which global it reads
(suspicion: "there is no unfinished save game", not "I finished the story").

**Out of scope (decision, not oversight)** — `coverage.json` publishes them in `typed.excluded`:

| Class | Commands | Reason |
|---|---:|---|
| `Math` | 15 | they are macros over script variables (`ABS_VAR_INT`, …): a C# `out` does not reproduce their semantics |
| `Cutscene` | 11 | it needs the `.cut` of the original script; Phase 2 |
| `CutsceneObject` | 5 | it only exists inside a loaded cutscene; Phase 2 |
| `ObjectPath` | 5 | cutscene object paths; Phase 2 |
| `Debugger` | 3 | debug line drawing; the SDK already has `LogOverlay` |
| `Credits` | 3 | it plays the credits and leaves the script blocked |
| `CardDecks` | 2 | card minigame; it is not a mod API |

**Also closed in this phase:**

- ~~Breadcrumbs per opcode~~: `ScriptCall` leaves a breadcrumb with the opcode number before
  executing it when `GTABRIDGE_TRACE_OPCODES=1` is enabled (or `ScriptCall.TraceOpcodes = true`);
  off by default so as not to pay for a string per call.
- ~~Streaming guard in `Ped.GiveWeapon`~~: it queries `CWeaponInfo.ModelId` and throws
  `ModelNotLoaded` with the streaming calls if the weapon model is not loaded. The main demo
  loads `WeaponModel.M4` before giving the weapon.

**What remains open (does not block the phase):** `HasSaveGameFinished` (above) and the wrappers that
are only `Generated` until a mod or the smoke exercises them.
## 6.13 Phase 3 - mouse / UI (closed in game on 2026-12-04)

**Implemented** (compiles, 153 tests and `CommandGen --check` clean; the in-game pass is missing):

- `Game.Mouse` (`Base/GameMouse.cs`): `Position` (`GetCursorPos` + `ScreenToClient`), `Delta`
  (this frame's position minus the previous one), `IsDown`/`JustPressed`/`JustReleased`, `Visible`,
  `Captured` and `ResetDelta`.
- `CPad.NewMouseControllerState`/`OldMouseControllerState` (0x94D788/0x936908) as the source of
  buttons and wheel. `GetMouseSetUp` is **not** called again: the game has already consumed the
  frame's movement.
- `Visible` with its own `ShowCursor` counter and `Captured` with `ClipCursor` to the client rect
  + `SetCursorPos` to the centre. The clip is released if the window loses focus and the
  front-end cursor (`CMenuManager.MenuActive`) is not touched.
- Look gate: hook in `CPad::UpdateMouse` 0x4AD820 (prologue `53 83 EC 20 89`). It calls the
  original, copies `NewMouseControllerState` for `Game.Mouse` and zeroes `PCTempMouseState` of
  both pads and the mouse state the game consumes. If the prologue does not match, `UiMode`
  uses `MouseAssociated = false` as plan B and restores it.
- `UiMode` (`Gameplay/UiMode.cs`): nestable, `Depth`/`IsActive`, idempotent `Dispose`, inert
  outside a session, cleanup with `MissionScope` and `RestartGame`/`ExitGame`/`Wasted`/`Busted`.
- **`VCGameplayDemo`** 0.7.6, keys **X** and **N**: **X** toggles `UiMode` with position/delta/
  buttons on screen, `CLICK: ...` for each edge and a fallback crosshair for fullscreen; with the
  UI open, **N** toggles `Captured` (`ClipCursor` to the client + release on losing focus).
  Matrix aids: **M** second nested UI, **Q** 50 `Visible`/`Captured` toggles and **S**
  `UiMode` inside `MissionScope` (the scope closes it). The demo **survives Wasted/Busted**: the
  loop waits for the respawn, closes the UI and the keys come back without restarting the script.
- Smoke with `CheckMouse` (position, `Visible` round trip, `UiMode` open/closed).
- Offline tests of the pure part (`MouseTests`: delta, reset, edges, wheel, buttons and the mapping of
  the seven `MouseButton`s).

**First in-game pass (2026-12-03 20:32, `gtasdk-2026-12-03_203251.log`):**

- Gate OK: `hooks: 11` (the previous 10 + `UpdateMouse`); **X** opens and closes `UiMode` and moving the
  mouse **does not** rotate the camera or shoot. `Game.Mouse.Position` changes and the smoke gives
  `Game.Mouse.Position no NaN` and `UiMode` open/closed.
- The cursor flickered with the per-frame re-assert → fixed with the `ShowCursor`/`SetCursor`
  detours (§5.30); the user confirmed that it now appears and hides instantly.
- The UI opens centred: `UiMode.Begin` calls `GameMouse.CenterCursor()` (hiding the cursor does not
  freeze it). Confirmed in game.
- Closing via the menu after the smoke produced an AV in `gta-vc.exe` (`0x006657E8`) with the
  `SpawnVehicle` breadcrumbs: it is a **pre-existing** fault of closing with the smoke's
  vehicles, not the mouse (§5.31).

**Second in-game pass (2026-12-03 21:20, `gtasdk-2026-12-03_212024.log`):**

- **X** → `GameMouse: detour de ShowCursor instalado`, `detour de SetCursor instalado`,
  `cursor visible; ventana (1366,38)-(2806,885) pantalla 1366x768`; closing with X →
  `cursor oculto` instantly.
- Clicks with the UI open: `CLICK: izquierdo pulsado/soltado`, `derecho`, `central` and
  `rueda arriba/abajo` (the first three with both edges). Confirms that the game state and
  the merge with `GetAsyncKeyState` reach `IsDown`/`JustPressed`/`JustReleased`.
- Clean close without F7 (the close AV only happens with the smoke, §5.31).

**Third in-game pass (2026-12-04 08:56, `gtasdk-2026-12-04_085631.log`, demo 0.7.4):**

- **N** with the UI open → `GameMouse: clip activo (1366,38)-(2806,885); cursor al centro` and
  `Captured = True` (three times in the session). The cursor is tied to the window.
- **Pause menu** with `Captured=True`: `GameMouse.Visible: menu del juego activo; el cursor lo
  gestiona el juego` + `clip liberado`; on closing the menu, `clip activo` again. The front-end
  keeps its cursor.
- **Alt+Tab** repeated (~60 s with six cycles): `clip liberado` on losing focus and `clip activo`
  on returning, without AV. The rect went from `(1366,0)-(2806,900)` to `(1366,38)-(2806,885)` depending on the window
  mode and the clip followed the correct rect.
- **X** closed the UI with `Captured=True` → `cursor oculto` + `clip liberado` + `UiMode: cerrado`.
- L/R/M clicks and wheel down, without errors or `crash-*`; final cleanup with **U**.

**Demo 0.7.6 (2026-12-04): the demo survives Wasted/Busted.** Dying closed the loop
(`while (Game.IsPlaying …)`), so the `finally` cleaned up and the script ended: on respawning there was no
**X**/**N** anymore and steps 6 and 7 of the matrix could not be repeated. Now the loop stays alive with
`while (!_stopRequested && !U)` and a guard `if (!Game.IsPlaying) { …; yield return null;
continue; }` that does not touch `Player` or opcodes while the player is not playable. `Wasted`/`Busted`
(new handlers, subscribed in `OnScriptStarted`) close the `UiMode`s with the world still alive, and on
returning to `PLAYING` the demo prints `partida reanudada` and the keys come back without restarting the script.
The **X** button discards an obsolete scope (`_uiMode != null && !UiMode.IsActive`) instead of spending
the press on an inert `Dispose`, and the `finally` skips the entity cleanup if there is no playable
session (rule 13: do not call opcodes with the world dead).

**Fourth in-game pass (2026-12-04 09:06 and 09:16, `gtasdk-2026-12-04_090606.log` with 0.7.5 and
`gtasdk-2026-12-04_091608.log` with 0.7.6):**

- **M nested**: `UiMode anidado abierto, profundidad 2` → `cerrado, profundidad 1` → **X** closes to
  0 without leaving a stuck depth.
- **Q stress**: 50/50 with `Visibilidad`/`Captured` alternating on each cycle and closing
  `estrés UI completado; Visible=True Captured=False`; the `ShowCursor` counter does not overflow.
- **S close via `MissionScope`**: four cycles, always `MissionScope terminado; UiMode cerrado |
  Captured=False Visible=False` and the look returns on its own.
- **N** in both directions (True and False) and pause menu with `Captured=True` (clip released on opening,
  reactivated on closing) plus several `Alt+Tab` cycles.
- **Wasted**: with 0.7.6 the script survives (`Wasted; UI cerrada`, `partida no jugable`, and 4 s
  later `partida reanudada`); **C** (create demo car), **F** and **X**/**N** respond again
  after respawning.
- **Load save game**: `partida detectada` again, demo restarted and UI closed; no ghost
  cursor.
- **In car**: **X** + **N** with the mouse in the demo car and another `infernus` from the spawner; look
  blocked and clicks correct.
- The game window was on the second monitor `(1366,23)-(2806,870)`, so the clip uses the
  correct rect on multi-monitor.

**Parked observation (2026-12-04): the pause menu accumulates lights.** In session `_091608.log`
(with **X**/**N** unused) the user saw that when pausing at night the world's glows (street lamps,
car headlights) grew per frame and the FPS sank. It is not from the mouse or the demo: in the build
`gta-vc.exe` 1.0 EN, the master frame (`0x4A5D80`) resets `CPointLights::NumLights` on every frame
(`0x4A5D96`), and with `CMenuManager::MenuActive` (`0x869668`) it **skips the 3D render** (`0x4A5E20` →
`0x4A6098`) and **does not call** `Render2dStuff` (`0x4A6190`, where the SDK fires `Draw`) nor
`CHud::Draw` (`0x557320`); `CGame::Process` (`0x4A4410`) returns before `CCoronas::Update`
(`0x4A44CC`). That is: neither the SDK nor the plugins draw or touch lights with the menu open, so
the accumulation comes from the engine itself at high FPS or from another layer (CLEO Redux/Windowed Mode ASI, or the
widescreen/window that in other installations paints a background layer in the textboxes and in the menu).
Decision of 2026-12-04: **it is parked**, it does not block Phase 3 and it is not investigated further; if it
bothers again, the first step is *Frame Limiter* ON and then renaming `GTABridgeLoader.asi` to confirm
that it is not the SDK.

**Missing (closing criterion, rule 12):**

- [x] `Visible`/`Captured` instantly: cursor visible/hidden without flicker and recentred on opening
      (`gtasdk-2026-12-03_212024.log`).
- [x] `Alt+Tab`: the clip is released on losing focus and reapplied on returning
      (`gtasdk-2026-12-04_085631.log`, six cycles).
- [x] Real `Captured`: **N** applies `ClipCursor` to the client and centres; the pause menu and the close
      of `UiMode` release it (`gtasdk-2026-12-04_085631.log`, and both directions in
      `gtasdk-2026-12-04_090606.log`).
- [x] Stress of 50 consecutive toggles: 50/50 in `gtasdk-2026-12-04_090606.log` with
      `Visible=True Captured=False` at the end and the cursor stable.
- [x] `UiMode` active: the mouse does not rotate the camera or shoot; on exit the look returns without a jump
      (seen on 2026-12-03).
- [x] Left/right/middle clicks and wheel with `IsDown`/`JustPressed`/`JustReleased`
      (`gtasdk-2026-12-03_212024.log`: `CLICK: ...` for each button; L/R again on 2026-12-04).
      X1/X2 untested (the session's mouse does not have them).
- [x] Pause menu: does not step on the front-end cursor and releases the clip
      (`gtasdk-2026-12-04_085631.log` and `_090606.log`).
- [x] Nested `UiMode` (**M**), close via `MissionScope` (**S**) and Wasted with resumption in
      demo 0.7.6 (`gtasdk-2026-12-04_090606.log` and `_091608.log`).
- [x] Fullscreen: confirmed in real use on 2026-12-04 (window on the second monitor and
      fullscreen), with the fallback `+` and the clip following the window rect.
- [x] **X** during a cutscene (2026-12-04): demo **0.9.1** with non-blocking **F10** +
      **X**; `gtasdk-2026-12-04_204914.log` leaves `UiMode: activo (cutscene=si, running=True,
      time=833 ms)` and close `Visible=False Captured=False`. The AV on closing **with F7** is the
      pre-existing one of `SpawnVehicle` (§5.31).
- [x] Evidence in the log and `api.json` regenerated.

**Phase 3 closed in game on 2026-12-04** (core on 2026-12-03), with no pending items. The decision
on the cursor in exclusive fullscreen is to keep the fallback `+`
(`OnDraw`), without its own cursor through `D3D8Overlay`: the system one is not composited in exclusive and the `+`
already serves as a visual anchor, which is what the mod needs to know.

**Open risk:** if in fullscreen the game recentres the cursor every frame, `Position` could
get stuck and the raw game delta would have to be accumulated. The camera emitter was confirmed:
the gate on `CPad::UpdateMouse` is enough (the look does not respond with the UI open), so that first
risk is closed.
## 6.14 Phase 2 — cutscenes, remaining classes and extras (closed in game on 2026-12-04)

**What came in.** The 5 Sanny classes that were left: `Cutscene`, `CutsceneObject`, `ObjectPath`,
`CardDecks` and `Debugger`. The catalogue goes to **638 wrappers** (+26) and **172 `CoveredBy`**;
`coverage.json` only leaves out `Credits` and `Math` with a reason. `CarGenerator`, `StuckCarCheck`,
`KillFrenzy` and `Shortcut` were already there since Phase 1.

- **`CutsceneObject` and `ObjectPath`** are partial script handles: `FromHandle`, `Handle`,
  `Exists`, equality and `ToString`; the catalogue methods (`Create`, `SetAnim`, `Start`, ...)
  are the generated opcodes. `Cutscene` adds `string` overloads (they wrap `ScriptString`),
  `Running` (`CCutsceneMgr` global) and `TimeMilliseconds` (`0x405F60`).
- **Native extras** (not CLEO opcodes; the SDK does not depend on CLEO being installed):
  - `Car.NumberOfGears`/`CurrentGear`/`EngineOn`/`LightsOn`: `m_pHandlingData` @ `0x120` and the
    flags block `0x1F9` (`bEngineOn` bit 4, `bLightsOn` bit 6).
  - `Weapon.GetModel`/`GetTypeForModel`/`GetSlot`: `aWeaponInfo[37]` and `CWeaponInfo`.
  - `World.RandomCharInSphere`/`RandomCarInSphere`/`RandomObjectInSphere`: uniform reservoir
    over `CPools` (without auxiliary lists); `World.CurrentWeather` = `CWeather::NewWeather`.
  - `Streaming.GetNameOfVehicleModel`: `CVehicleModelInfo::m_szGameName` (0x32).
  - `Camera.IsWidescreen`: `TheCamera` (`0x7E4688`) + `0x6D`.
  - `Ped.PlayAnimation`: `CAnimManager::BlendAnimation` on `m_pRwObject` (0x4C), checking
    the clump first, its `RpAnimBlendClumpData` (initialised with `RpAnimBlendClumpInit`, 0x407520)
    and that the `animationId` falls inside the group (`GetAnimation` does not check bounds).
  - `Pad.TestCheat`/`ResetCheats`: `CPad::AddToPCCheatString` character by character.
- **`CPools.ObjectPool`** uses the real stride `0x1A0` (`CPool<CObject, CCutsceneObject>`); before
  it was 0 and `GetAt` could not iterate objects.
- **`--objects=all`** in `tools/CommandGen`: emits the 4,142 objects from the `.ide`s in
  `ObjectModels.g.cs`. By default the 317 common ones (default.ide + generic.ide) remain so as not to
  inflate the catalogue.
- **Out of scope:** `Fx.DrawShadow`. VC does not expose `CShadows` in plugin-sdk; no
  address is guessed and the CLEO `016F` opcode is not used. `Sfx` is covered with `Audio`/`Sound`.

**In-game test script (demo 0.8.1, historical).** The smoke (`F7`) adds `CheckPhase2`, which
only reads:
`Cutscene.Running`/`GetTime`/`HasFinished`/`WasSkipped`, `Camera.IsWidescreen`, weather,
`Streaming.GetNameOfVehicleModel(Model.Infernus)`, model and type of `WeaponType.M4`, and a
`World.Random*InSphere(40)` of each pool. The tours with **E**/**W**/**A** were removed in
demo 0.9.0; they remain here as a record of what was validated and in the git history.

1. **E — extras** (on foot and repeat with **C** for the car):
   - Expected log: `Weather.CurrentWeather=...`, `Camera.IsWidescreen=...`,
     `Streaming.GetNameOfVehicleModel(infernus)='INFERNS'`, `Weapon.GetModel(M4)=#280`,
     `GetTypeForModel=#26`, `slot=6`, `Random*InSphere(40) ped=... car=... object=...`.
   - With car: `gears=5/6`, `gear=...`, `engine=True`, `lights=...`, toggle and **restore**
     (`coche restaurado engine=... lights=...`).
   - `Ped.PlayAnimation grupo=... animación 0 válida=...` and then `Ped.PlayAnimation(0)=ok`
     (or `sin asociación`, without AV) and `Debugger.Line dibujada`.
   - `Pad.TestCheat(inválido) + ResetCheats`; the world does not change.
2. **W — CardDecks/ObjectPath/Debugger**: `ObjectPath.Initialise(0, 1)` (and `Clear` if the handle
   is valid), `CardDecks.Shuffle(0) + FetchNextCard=...` and another `Debugger.Line`; nothing must remain
   on screen or in the world.
3. **A — cutscene**: `Cutscene.Load(tax_1)`, `CutsceneObject ...`, `START_CUTSCENE`, wait with
   timeout (5 s for it to start, 15 s for it to finish) and `Cutscene.Clear()`.
   - Expected log: `cutscene running=... time=... ms`, `cutscene fin ... finished=... skipped=...`,
     `Cutscene.Clear()`.
   - **Phase 3 pending test:** with the cutscene running, press **X** and check that the
     cursor appears, the look does not respond, **X** closes and no cursor or clip remains on exit. It is the
     only case missing from §6.13.
   - If `anim/cuts.img` does not exist, the demo says so and skips the test (it is not an SDK fault).
4. **C + E** (car) and **C + W** to repeat the extras with a vehicle; **U** exits.
5. Repeating **A** after a `Wasted`/loading a save game must not leave `Cutscene.Running=true` or
   a captured cursor.

**Faults of the first in-game pass (2026-12-04, `gtasdk-2026-12-04_102318.log`).** The smoke
passed, but **E** crashed with AV `0xC0000005` at `0x405704`, right after `Random*InSphere(40)`
and before printing `Ped.PlayAnimation`. Three things, all fixed:

- **`CEntity.RwObject` returned the address of the field, not the pointer.** The generator emitted
  `get => (IntPtr)(BaseAddress + 0x4C)` for the `kind: pointer` fields (placeholder). `0x4C` is
  the `RwObject`/`RwAtomic`/`RwClump` union, so `PlayAnimation` passed `&ped->m_pRwObject` to
  `BlendAnimation`: the `add edi,[0x978798]; mov edi,[edi]` read inside the `CPed` and `mov esi,[edi]`
  at `0x405704` blew up. The getter now does `Memory.ReadInt32(BaseAddress + offset)`; **the
  vtable still returns the address of the field** because that is what
  `Memory.CallVirtualFunction` expects (it reads `*(void***)object`). `CEntity.Fields.cs` regenerated; the rest
  of the SDK's `pointer` fields are those four.
- **`CWeaponInfo.GetByIndex` read a pointer that does not exist.** `0x782A14` **is** the array
  `CWeaponInfo[37]` (confirmed by `GetWeaponInfo` at `0x5D5710`: `lea eax,[tipo*0x64+0x782A14]`);
  the old code did `Memory.ReadInt32(0x782A14)` and then indexed from there, so
  `GetTypeForModel(M4)` returned `#0` (Unarmed). It now indexes directly into `0x782A14`.
- **The smoke passed `ZoneKey.Street3` to `IS_PLAYER_IN_ZONE`**, which requires `NavZoneKey`
  (`navig.zon`); it threw `GameplayException` (not AV). It now uses `NavZoneKey.Beach1`.

In addition, `PlayAnimation` no longer trusts that the `animationId` exists: `CAnimManager.HasAnimation`
reads `m_nNumAnimations`/`m_nIdOffset` from the group (stride `0x14`) and discards the out-of-range ids
before calling, because `CAnimBlendAssocGroup::GetAnimation` (`0x401180`) only does
`m_pAssociations + (id - idOffset) * 0x3C`, without checking anything.

**Result of the closing pass (2026-12-04, `gtasdk-2026-12-04_113654.log`, demo 0.8.1).**
Without AV or exceptions. On foot and with the `infernus` of **C**:

- **E (extras):** `Weather.CurrentWeather=Sunnier`, `Camera.IsWidescreen=False`,
  `Streaming.GetNameOfVehicleModel(infernus)='INFERNS'`, `Weapon.GetModel(M4)=#280`,
  `GetTypeForModel=#26`, `slot=6`; `Random*InSphere(40)` returned ped, object and the car.
  `Ped.PlayAnimation grupo=0 animación 0 válida=True` → `Ped.PlayAnimation(0)=ok`.
  `Pad.TestCheat(inválido) + ResetCheats` and `Debugger.Line dibujada`. With car:
  `gears=5 gear=1 engine=True lights=False`, toggle `engine=False lights=True` and restore
  `engine=True lights=False`.
- **W (classes):** `ObjectPath(0)` with `Exists=true` and `Clear()`, `CardDecks.Shuffle(0) +
  FetchNextCard=0`, `Debugger.Line ejecutada`. `ObjectPath.Start`/`SetSpeed`/`SetPosition` were not
  exercised: they need a path recorded by a mission.
- **A (cutscene):** `Cutscene.Load(tax_1)` from `anim/cuts.img`, `CutsceneObject(7425)` and
  `running=True time=0 ms`. `tax_1` lasts about **89.8 s**: the passes that left 15 s gave
  `finished=False` (demo timeout, not SDK); the one that skipped it gave
  `finished=True skipped=True time=89762 ms` and `Cutscene.Clear()`, without AV.
- **X during the cutscene (closed on 2026-12-04):** the first design did not work because the tour was
  a coroutine that blocked the loop and `X` only arrived as an event. Demo **0.9.1** makes it
  **non-blocking**: **F10** loads `tax_1` and the loop keeps polling keys; **X** opens
  `UiMode` with `running=True` (`time=833 ms`) and closes it with `Visible=False Captured=False`
  (`gtasdk-2026-12-04_204914.log`).
- **Full F10 harness, demo 0.9.3 (2026-12-04, `gtasdk-2026-12-04_231138.log`).** The demo
  preloads the four models of the scene (`LoadSpecialCharacter` 1–4) and `LoadUncompressedAnim`
  before `Cutscene.Load("tax_1")`; the group came out with 4 associations (`cdrivra`, `cdrivrb`,
  `CSdoris`, `CSplay`) and without AV. `DisableShadows`, `SetOffset`, `SetAnimToLoop`,
  `CutsceneObject.Create` (char 112, prop 109, heli), `SetAnim`, `AttachToBone` (`R Hand`),
  `AttachToComponent`, `AttachToVehicle`, `Start`, `CreateDustEffectForHeli`,
  `Debugger.Enable`/`Line`, **X** inside the cutscene (several times) and the close with
  `Debugger.Disable` + `Cutscene.Clear()` were exercised.
  - The first `AttachToComponent` deliberately used `"torso"` (a name the model does not have) and
    came out as `GameplayException` with the real component list; the second, `"R Hand"`,
    attached without AV (§5.33). The user saw the real taxi purchase cutscene with
    Tommy's animations.
  - Only `ObjectPath.Start`/`SetSpeed`/`SetPosition` remain `Generated` (they need a path
    recorded by a mission).

**Demo close and cleanup.** The tours of phases 0–3 were removed from `VCGameplayDemo`
in **0.9.0** (minimal example **F9**/**U**): **A**/**W**/**S** were the player's movement
keys and started cutscene/UI/tour when walking, and startup kept announcing
`P = Fase 0`, `F = Fase 1` as if they were the priority. The minimal example keeps what does not
clash: explicit streaming, `Ped.Create` with M4, blip, `infernus`, sphere, `GroundZ` and cleanup.
`ObjectPath.Start`/`SetSpeed`/`SetPosition` remain `Generated` (they need a recorded path); the
rest of what was exercised remains `Verified`.

**0.9.0 was verified in game** the same day (`gtasdk-2026-12-04_115417.log`): startup
only left `ejemplo listo`, **F9** created `Ped(257)` with M4, `Car(769)` and `ground Z=9,27`, and **U**
cleaned everything, without AV or tours firing when walking. The new commands that were left unexercised
are listed as pending in `PLAN.md` §2.6.
## 6.15 Phase 4 — explicit lifecycle (`CleanupMode`/`Keep`) (closed in game on 2026-12-04)

**What came in.** `MissionScope` no longer always deletes: `MissionScope.Begin(name, CleanupMode)`
accepts `Delete` (default, historical behaviour) or `MarkAsNoLongerNeeded`, and
`Keep(ped/car/objeto)` forces the second for a specific entity inside a `Delete` scope.
The policy can be changed while the scope is open with the `CleanupMode` property.
Models are still released with `MARK_MODEL_AS_NO_LONGER_NEEDED`; blips, spheres, pickups and
fires are always deleted because they have no "not needed" opcode in VC. Pure API tests:
`MissionScopeCleanupModeIsExplicitAndPerEntity` and `MissionScopeBeginTakesTheCleanupMode`
(**157/157** green).

**In-game script (demo 0.9.4–0.9.5).** **K** in 0.9.4 and **Y** in 0.9.5 requested `male01`,
`taxi` and `barrel1` and opened three scopes in a row, each with a car, a ped and an object:

1. `CleanupMode.Delete` → the three disappear on close.
2. `CleanupMode.MarkAsNoLongerNeeded` → the three stay alive on close.
3. `CleanupMode.Delete` + `scope.Keep(...)` per entity → the three stay alive on close.

Right after each `Dispose`, `Exists` is read for each entity; the demo cleans the six
survivors and releases the models. The first pass used **K**, which was already declared by
`VCVehicleSpawner` (`J K L O`): the framework warned
`hotkey K declared by VCGameplayDemo and VCVehicleSpawner` and the key also advanced the
spawner. Demo **0.9.5** moves the test to **Y**, which is free; the lifecycle code did not
change.

**Result (2026-12-04, `gtasdk-2026-12-04_232221.log` with K and
`gtasdk-2026-12-04_233349.log` with Y, demo 0.9.5).** Five passes per key, all exactly:

```
ciclo de vida delete=False/False/False; mark=True/True/True; keep=True/True/True
```

Without AV, without `crash-*` and without cleanup exceptions. In the pass with demo 0.9.5 startup
does not show the warning `hotkey K declared by VCGameplayDemo and VCVehicleSpawner` either, and **Y** does not
fire the spawner. The user did not see the entities because they are created in front of the player in a straight
line and the camera was not focusing them; the `Exists` are the deterministic proof that the deletion and the
marking happened on the correct frame. The closing criterion of §2.7.2 ("marked stays alive on
close, `Delete` disappears on the next frame") is met; despawn by distance is
managed by the game itself and cannot be forced from the SDK. `MissionScope` moves to **Verified**
in this mode as well.

## 6.16 Phase 4 — `dotnet new` template + loose `.cs` example (closed in game on 2026-12-05)

**What came in.** `pack.ps1 -Version 1.3.0` publishes `GTABridge.VC` and
`GTABridge.VC.Templates`; `dotnet new gtabridge-plugin -n Prueba` generates a plugin that converts
the `.json` name with `Model.TryFind`, calls `Game.SpawnVehicle(Model)` and writes the vehicle
to the log. `examples/EjemploSuelto.cs` is the path without a project: it is copied to the plugins folder,
the loader compiles it **in memory** with Roslyn and it uses `Script`/`Wait`, explicit streaming,
`Ped.Create(Model.Male01)` with M4, `Blip`, `Text` and automatic cleanup with `MissionScope`.

**Real hot-load fault.** The first pass (11:25) did not load the source:
`ReflectionTypeLoadException` with `FileNotFoundException: GTABridge, Version=1.0.0.0`, because the
assembly compiled from bytes does not have a directory where the CLR can resolve the SDK. `SourceCompiler`
registers an `AssemblyResolve` that returns `GTABridge` already loaded and `PluginsLoader` writes the
`LoaderExceptions` and keeps the partial types. Tests: `CompilesTheSingleFileExample` and
`SourceCompilerTests`.

**Local cycle.** `dotnet new` → `dotnet build` → `dotnet build -t:Deploy` against a temporary
folder copies `Prueba.net.dll`, the runtime and `EasyHook`/`System.*`. In the game (`Prueba.net.dll`,
key **G**) the Infernus is created in front of the player
(`gtasdk-2026-12-05_113301.log`: `[Prueba] vehiculo infernus creado delante del jugador`).

**Loose example in game.** `gtasdk-2026-12-05_120344.log` (probe `Latido` + instrumented
example): `loaded EjemploSuelto`, `ped Ped(257) con WEAPONTYPE_M4; blip Blip(0);
MissionScope('Ejemplo suelto', 2 entidades, 0 modelos)`; when the wait finished (21 s in that
pass, because the diagnostic heartbeats lengthened the sequence),
`MissionScope('Ejemplo suelto') cerrado: 2 entidades, 0 modelos` and
`limpieza automatica hecha; ped Ped(invalid); blip Blip(invalid)`. Without AV. It is the first test in
game of `Wait.Ms` and of the automatic cleanup with a `.cs` without a project.

**Confirmation with the clean example.** `gtasdk-2026-12-05_121400.log`, now without probes (a single
`Wait.Ms(15000)`): ped and blip created at 12:14:07, `espera terminada` /
`MissionScope('Ejemplo suelto') cerrado` / `limpieza automatica hecha; ped Ped(invalid);
blip Blip(invalid)` at 12:14:22. **15.2 real seconds**, without AV. It was exactly the case that
got stuck before the `MonotonicClock`, so this log is the definitive proof of §5.34.

**Bug uncovered by the pass.** The game clock goes backwards when loading a save game (§5.34): the ped was not
cleaned up because `Wait.Ms` was anchored 5.277.245 ms in the future. `Blip.Remove` also ignored
the handle `0` (the first of the session), which was a second real fault. Both are fixed:
`GameplayRuntime.MonotonicClock` (test `TheRuntimeClockNeverGoesBackwards`) and
`if (!_bound) return;` in `Blip.Remove`.

**Reading the log to diagnose.** The example leaves `espera terminada`, `MissionScope cerrado`
and `limpieza automatica hecha`; if they do not appear, the fault is in the `Wait` (clock) and not in the
cleanup. That was exactly the case of the first pass.

## 6.17 Phase 4 — `Verified` state per command and smoke per family (closed in game on 2026-12-05)

**What was closed (offline, checkable):**

- **`tools/CommandGen/spec/verified.json`** is the single source of the `Verified` state: one entry
  per Sanny name (`CREATE_CHAR`) with `date`, `evidence` (the log) and `how`. `Verified.Index` validates
  that the command exists in `vc.json`, has a class, is not from an excluded class and brings date and
  evidence; a misspelled name breaks `--check` instead of publishing a false `Verified`.
- **`docs/coverage.json` gains state per command** (`typed.commands`): `Total` (810), `ByStatus`
  (`Verified`/`Ported`/`Generated`), `ByClass` and `VerifiedCommands` (C# command, Sanny, opcode,
  date, log and how it was exercised). The state is not invented: `Generated` is only the generator's wrapper,
  `Ported` is covered by a curated member and `Verified` requires the entry in `verified.json`. The initial
  seed is **84 commands** documented in the logs of phases 0–2; the smoke pass
  (below) left it at **90**.
- **`docs/comandos-vc.md`** gains the `Verified` column in the table by class and `Estado` in each
  opcode (`Generated`/`Ported`/`Verified`/`-`), generated from the same registry.
- **`GTABridge.Smoke.CheckFamilies`** does create / read / modify / delete with the families that
  have an entity: `Ped`, `Car`, `MapObject`, `Blip`, `Sphere`, `Pickup`, `ScriptFire`, plus
  `Text`, `Hud` and `Clock`. Everything lives inside a `MissionScope`, reading and
  modification are checked, and on closing the scope it requires that ped/car/object have disappeared (the blip
  is removed by the scope, but `Exists` gives one frame of grace). Each
  command exercised leaves a line `verified-candidate: OPCODE (Tipo.Miembro)` in the log.
- **Real fault uncovered by the per-command state:** `World.g.cs` was emitted twice (Sanny classes
  `World` and `Weather` share the C# type) and the second overwrote the first. The command
  `SET_ALLOW_HURRICANES` was counted as generated but did not exist. Now one file is emitted per
  C# type (39 commands in `World`) and `--self-test` covers it.
- Tests: `-warnaserror` build, `--check`, `--self-test` and **160/160** xUnit green.

**In-game pass (2026-12-05, `gtasdk-2026-12-05_133726.log`).** The smoke was launched with
`GTABRIDGE_SMOKE=1` when loading a save game and finished in `=== SMOKE OK ===` without AV. The new block left
`familias: crear / leer / modificar / borrar (MissionScope)`, the seven families with their `ok`
(`Ped.Create/GetCoordinates/GetHealth/GetOffsetInWorldCoords`, `Car.Create/GetCoordinates/
GetHealth/GetColors`, `MapObject.Create/GetCoordinates/GetHeading/SetHeading/DoesExist`,
`Blip.AddForCoord/ChangeColor`, `Sphere.Create`, `Pickup.CreateMoney/HasBeenCollected`, `World.
CreateFire/IsExtinguished`), `MissionScope registra las familias (7)` and
`MissionScope('smoke families') cerrado: 7 entidades, 0 modelos`, followed by the checks that
ped, car and object disappeared. The maintainer's first attempt used an old
`GTABridge.Smoke.net.dll` (it had not been deployed); the log is distinguishable because it does not bring
any `familias:` line. With the deployed build, the six new candidates entered
`verified.json`: `SET_CHAR_HEALTH` (150 read back), `GET_OBJECT_HEADING`/`SET_OBJECT_HEADING`
(heading+90 read back), `PRINT` (`Text.Print` with `UseCommands` active),
`DISPLAY_ONSCREEN_TIMER` and `CLEAR_ONSCREEN_TIMER` (`Hud.ShowTimer`/`HideTimer`). Total:
**90 `Verified`** / 147 `Ported` / 573 `Generated` of 810.

**Closing of §6.2:** the **in-game** pass was done and the log's `verified-candidate` entries are
in `verified.json` with their log; the catalogue was regenerated and `--check`/`--self-test` remain clean
(rule 12: nothing is marked without a log).

## 6.18 Phase 4 — web review and performance budget (offline, 2026-12-05)

**What was fixed on the web.** The review was done against the current code, not against the committed
copy of `api.json`:

- `api.json` was outdated (376 types and without `World.SetAllowHurricanes`, the command that uncovered the
  `World`/`Weather` clash). Regenerated: **446 types**.
- **Quickstart and template** still showed VS MSBuild, `ToolsVersion`/`AssemblyInfo` and
  `AnyCPU`. They now reflect the real build: `dotnet build GTABridge.Managed.slnf`,
  `-t:Deploy` with `GTABRIDGE_GAME_FOLDER` and `dotnet new gtabridge-plugin`.
- **Tutorial** moves to the `Game`/`IPlugin` facade and adds the 30-line `Script` with
  `MissionScope`, which is the phase's closing criterion.
- **API errors:** the class is `Common` (not `common`); `FindPlayerSpeed` returns a pointer to
  `CVector`, not a `CVector`; `CStats.PedsKilledOfThisType` does not exist as an array (use
  `Get/SetPedsKilledOfThisType`); `CWorld.Players` is `CWorld.GetPlayer(i)`/`PlayersAddress`;
  `Scripting` only accepts `ScriptString` (a raw `string` throws `NotSupportedException`, as the
  migration guide already said); `CSprite2d.DrawRect` needs `ref CRect`; `ref new CRGBA(...)` does not
  compile (you have to declare the variable and pass `ref`); `CKeyEntry` is a type of the namespace, not
  `CText.CKeyEntry`.
- **Examples:** VCVehicleSpawner (J/K/L/O and `Game.SpawnVehicle`), VCTrainer (F12/F4/H),
  VCTest (F1/F2/F3/F8) and `VCGameplayDemo`/`VCGameDemo` instead of the retired `VCTerritory`.

**Performance budget.** The smoke already measured 120 frames and failed above 64 KB/frame.
It now prints the budget next to the measurement (`presupuesto: 64 KB/frame (baseline historico: 3176
B/frame con 6 plugins)`) and it can be tightened with `GTABRIDGE_SMOKE_MAX_ALLOC_KB`. The check is
repeatable: `GTABRIDGE_SMOKE=1` (or **F7**) and read `asignaciones en juego`/`SMOKE OK`. The existing
in-game evidence is `gtasdk-2026-12-05_133726.log` (238 B/frame); the change is of budget and
log, not of the measured path.

**Offline check:** `node --check` of the 33 pages, loading all of them with a stub
(`33 páginas, 33 ids únicos, 0 errores`), `api.json` regenerated, `-warnaserror` build, **160/160**
tests and compilation of the complete examples (tutorial `IPlugin`, `Script` with `MissionScope`,
template and native API) against `GTABridge.csproj` outside the game.

**Sanny/CLEO coverage audited.** `tools/CommandGen/verify-coverage.ps1` does not trust the
generator: it cross-checks `natives.json`, the published table, the `[Sanny]` of `Generated/Commands` and the
curated signatures by reflection on `GTABridge.dll`. Result: **810/810** commands in scope with
wrapper or `CoveredBy`, **608 without class** out (they are the ones C# already covers: `if`, `while`, variables and
`Math`), the **18 excluded** with a reason (`Credits` 3 + `Math` 15) and **0 opcodes `>= 0A00`** (the
CLEO Redux extensions are not imported; the SDK does not depend on CLEO). Without gaps.

**Offline onboarding closed.** The template adds `artifacts\` as an additional source only if the
folder exists (`Artifacts` parameter, default `..\artifacts`, without `nuget.config`) and the flow is documented in
`docs/build.md` §7–§8, quickstart, template, tutorial, `README` and the package READMEs.
Validated with an empty NuGet cache and an isolated template hive, inside and outside the repo, with 0
restore/build errors; the tutorial already creates the ped at `Player.Local.Position`.

**Next:** the **closing criterion** (a junior writes the 30-line script with the
documentation in < 15 minutes). Offline onboarding no longer blocks it.
## 6.19 Custom pickups (`CustomPickup`) - implemented and closed in game 2026-12-12

**What was done.** `GTABridge.Gameplay.CustomPickup` + `PickupOptions`: position, model, aura colour
and size, collection radius, effect (`Weapon`, `Money`, `Health`, `Armour`, `Collectable`, `None`),
blip, `TextKey`, respawn (`TimeSpan?`; `null` = never), `Persistent`, `OnCollected` and
`OnCollectedRoutine` (a coroutine with `Wait`, like a `Script`). `PickupManager` is a singleton
subscribed to `GameTicking`; it performs the 3D distance check, the aura, the effect, the callbacks
and the timers. There is no thread or timer per pickup. `CustomPickup.Create` registers `Remove` in
the current `MissionScope`.

**What the binary already had (and what it did not).** The object is created with
`CPickups::GenerateNewOne` (0x4418C0), so a weapon keeps its extra object and the flags from
`GiveUsAPickUpObject`. It is then detached from the native table: `CPickup.DetachObjects` clears
`pObject`/`pExtraObject` and `PickupType` becomes `NONE`, so `CPickups::Update`, the save and the
native cleanup never touch the object again; the manager owns its life. The native aura **cannot**
be customised: `DoPickUpEffects` chooses it from `aPickupColors[WeaponForModel(model)]`, and
`tPickupMessage` is only the floating label drawn by `RenderPickUpText` (screen position/scale,
colour, out-of-stock/quantity and money), not a pickup field. `AuraColor` is therefore drawn with
`DRAW_CORONA` (0x024F) every tick and `CEntity::bHasPreRenderEffects` is cleared so the model's
fixed aura is not added on top.

**Addresses and offsets checked against `gta-vc.exe`.** `CPickups::Init` (0x441D30) writes
`[ecx+0x945D5E]` (type, +0x2E) and `[ecx+0x945D40/44]` (objects, +0x10/+0x14) with `ecx += 8*0x34`,
which confirms that `aPickUps` is **inline** at 0x945D30 and the 0x34 size (plugin-sdk's `*(int*)`
is a converter artifact). `CEntity::SetModelIndex` (0x4898B0) sets bit 6 of `[entity+0x55]`; the
`bHasPreRenderEffects` flag is at **0x55**, not 0x54. `CPickup` had two bits at 0x30
(`WasAmmoCollected`/`WasControlMessageShown`), not a `bool Effects`; the property and the
documentation were corrected.

**Tests.** 243/243 net48/x86 tests; 13 new in `CustomPickupTests` (option validation, radius,
respawn, never, idempotent `Remove`, `RespawnNow`, coroutine, persistent/transient, live
position/radius and the `CPickups.TryGet` bounds). `tPickupMessage` is covered by `LayoutTests` at
0x1C. `api.json` regenerated (4 new types) and `check-i18n --strict` green.

**Demo.** `VCGameplayDemo` 0.9.6, key **P**: health (respawns after 20 s), armour, M4 with ammo,
money and a collectable package with a coroutine callback, each with its own aura and radius; **P**
again or **U** cleans up. The demo loads `health`, `bodyarmour`, `Money`, `package1` and the M4
before creating the pickups.

**First in-game pass.** `gtabridge-2026-12-12_125049.log`: the five pickups were created with their
models (366 health, 368 armour, 280 M4, 337 money, 410 package) and radii (2 / 2.5 / 3 / 4 / 6);
the player collected all five, with the callback and the package coroutine (`coroutine started` →
`coroutine finished`) and no AV. Health stayed `Collected` with `respawn=00:00:20`. The pass found
that the models did not spin: clearing `bHasPreRenderEffects` to draw the custom aura also removes
the native spin. The manager now reproduces the `DoPickUpEffects` spin/scale every tick with the
object matrix and `CEntity::UpdateRwFrame` (0x489360), and clears the flag on the weapon's extra
object too. The first version called the generated `CEntity.UpdateRwFrame()`, which declares
`CEntity thisArg`; the marshaler passes the **managed object address**, not `BaseAddress`. The crash
minidump showed it (`Eip=0x489360`, `Ecx=0x0F0BFFEC`); the backend now calls 0x489360 with
`(IntPtr)BaseAddress`.

**Second pass: the spin was still invisible.** Calling `UpdateRwFrame` is not enough and it is not
the step that moves the model: the renderer draws the frame's `RwMatrix`, and the game copies it
from the `CPlaceable`'s `CMatrix` in `CMatrix::UpdateRW` (0x4DF8F0), right before `UpdateRwFrame`,
inside `CEntity::PreRender`. Writing `right`/`at`/`up` into the `CMatrix` without `UpdateRW` leaves
the frame with the previous matrix (visible, but static). `CMatrix` now has `UpdateRW()` and binds
the delegate lazily: a static field would call `Marshal.GetDelegateForFunctionPointer` outside the
game and `MathTests` crashes with 0xC0000005, as that test already documents. The aura was rewritten
too: instead of one fixed `DRAW_CORONA`, it registers with `CCoronas::RegisterCorona` the **two
rings** that `DoPickUpEffects` alternates every 512 ms (`(CTimer & 0x200) >> 9`) and the **four
stars** that climb the model axis (ids `object`, `+1` and `+8+i`, like the native code), using
`AuraColor` and `AuraSize`. The phase comes from `CTimer::TimeInMilliseconds`, so the spin (2048 ms
per turn) and the flicker pause with the game. `ModelMetrics` computes the scale and the largest
`CColModel` dimension once; the spin and the stars share them.

**Collection condition (`CanCollect`).** `PickupOptions.CanCollect` is a `Func<CustomPickup,bool>`
evaluated every tick **while the player is inside the radius**; returning `false` leaves the pickup
in the world (and keeps drawing the aura). If it throws, the error is logged with
`Diagnostics.Error` and treated as `false`, so a mod bug never consumes the pickup. Without a
condition the native rule applies: `Health` only below `CPlayerInfo.MaxHealth`, `Armour` only below
`MaxArmour`, and every other kind always; that is why a health pickup is no longer taken at full
health. `PickupOptions.Clone` copies the condition. The backend exposes `EffectIsUseful` so the
manager stays testable outside the game with a fake backend. The demo radii dropped to
1.5 / 1.75 / 2 / 2.5 / 3.

**Second in-game pass.** `gtabridge-2026-12-12_134205.log`: the five pickups again (radii 2 / 2.5 /
3 / 4 / 6, the values before the tuning), five collections, health collected three more times
(`13:44:22`, `13:44:56`, `13:46:43`) after respawning, and at `13:46:57` a save load
(`new game/load; example restarted`) with no AV and without recreating the collected transient
pickups. The session lasts 4 min 52 s without an AV and confirms the new spin and aura (screenshot
of the pass). **Closure in game.** `gtabridge-2026-12-12_135902.log`: the five pickups with the tuned radii
(1.5 / 1.75 / 2 / 2.5 / 3), five collections, health taken after the full-health check and its 20 s
respawn, and at `14:00:39` `P pickups cleaned` (the in-game `Remove` plus the `MissionScope`
`Dispose`), all without an AV. The full-health rule and `CanCollect` were confirmed in that
session. The custom pickups block is **closed** (see `TASKS.md` and `CHANGELOG.md`).

## 7. Next steps

1. **Phase 0 closed in game** (§6.10) and **Phase 1 closed in game** (§6.11 and §6.12):
   full catalogue with class (637 generated + 173 `CoveredBy` + 18 excluded = 828/828) and
   real exercise of the demo's 14 families in two sessions (on foot and with car). **Phase 3**
   (`Mouse`/`UiMode`) **closed in game on 2026-12-04** (§6.13): core, `Captured`, pause
   menu, `Alt+Tab`, nesting, 50 toggles, close via `MissionScope`, Wasted with resumption,
   loading a save game, car and fullscreen; only the cutscene remains as a non-blocking pending item.
   **Phase 2** of the catalogue **closed in game on 2026-12-04** (§6.14, log
   `gtasdk-2026-12-04_113654.log`, demo 0.8.1 with **E**/**A**/**W**); afterwards the demo was reduced
   to 0.9.0 (minimal example **F9**/**U**).
2. **Catalogue tour closed** (§6.7): `MapObject`, `Pickup`, `Stats`, `Hud`, `Fx`, `Camera` and
   `Audio` marked `Verified` after the log and the visual confirmation.
3. **Catalogue with state** (§6.17): `spec/verified.json` + `typed.commands` in `coverage.json`
   with `Generated`/`Ported`/`Verified`, validated by `--check` and `--self-test`. Done and extended in
   game on 2026-12-05 (`gtasdk-2026-12-05_133726.log`): 90 commands with a log.
4. **Command documentation** (`docs/comandos-vc.md`) generated from the same catalogue, with
   `Estado` per opcode and `Verified` per class. Done in §6.17.
5. **Smoke per family** (§6.17): `CheckFamilies` creates/reads/modifies/deletes Ped, Car, MapObject,
   Blip, Sphere, Pickup, ScriptFire, Text, Hud and Clock inside a `MissionScope`. **Closed in
   game on 2026-12-05** (`gtasdk-2026-12-05_133726.log`, 7 entities and 0 models, without AV) and its
   candidates are in `verified.json`. The pool check before/after loading the same save game twice is still pending.
6. **Optional 3D border for territories:** radar/map is already in `TerritoryVisual`; it remains
   to recover from the historical `VCTerritory` the `C3dMarkers` of the corners as a presentation
   extra, without putting it in the logic class.
7. **Pre-existing AV when closing with the smoke** (§5.31): the vehicles of `GTABridge.Smoke` are removed
   from the world but leave their slot in the pool and closing blows up in `gta-vc.exe` (`0x006657E8`). It is
   older than Phase 3; isolate it (fully releasing the smoke's vehicles before exiting) and
   leave it without AV.

Phase 1 is no longer blocked by Phase 0: the bridge and the core batch are validated. What cannot
be skipped is the validation of each new opcode before marking it `Verified`.

---

## 8. Decisions taken (record)

| Date | Decision | Reason |
|---|---|---|
| 2026-12 | `Char` → `Ped`, `Object` → `MapObject`, `Path` → `Roads`, `Stat` → `Stats` | Collision with the BCL; the `Clase.Create` pattern is kept |
| 2026-12 | `readonly struct` handles with `.Raw` | Friendly by default, escape hatch to the engine |
| 2026-12 | `_bound` in all handles | A `default` cannot look valid |
| 2026-12 | Explicit streaming; `Create` does not load | It teaches the domain and avoids silent `null`s |
| 2026-12 | `Streaming.LoadModel` pumps the queue and has a timeout | The game does not load the SCM requests by itself; without `Pump` the script hangs |
| 2026-12 | The bridge returns `LocalVars`, not a diff | `float` outputs and repeated values stop being lost |
| 2026-12 | `Script : VCPlugin, IPlugin` | The loader discovers it without touching `GTABridgeLoader/` |
| 2026-12 | `yield return null` = 1 frame | Equivalent to Sanny/CLEO's `wait 0` |
| 2026-12 | Stop with `Dispose`; restart/exit without `Dispose` | `finally` blocks clean a normal stop, but opcodes are not run during reinitialisation or shutdown |
| 2026-12 | Degrees in the task API | Same as Sanny; radians only in L0 |
| 2026-12 | `Ped.Create` through `CREATE_CHAR` | It is the game's path and returns an SCM handle |
| 2026-12 | `Car.Create` through `CVehicle.Create` + `CWorld.Add` | Avoids the `CREATE_CAR` bug with `plane` |
| 2026-12 | `Blip.Exists` with a frame of grace | The game sets `m_bInUse` on the next frame |
| 2026-12 | `VCTerritory` leaves the build; the mechanics move to `Territory` | The user wants a reusable class, not another mod |
| 2026-12 | `Territory` (logic) + `TerritoryVisual` (radar/map) | The logic is tested without the game; the render subscribes only when there are visible areas |
| 2026-12 | `Blip.Handle` (full) separate from `Blip.Index` (slot) | The game packs counter and slot; `ClearBlip`/`ChangeBlip*` want the handle |
| 2026-12 | Catalogue by hand, signatures contrasted with `vc.json` | The generator will come later; the contract is validated first |
| 2026-12 | `Sphere`/`Pickup`/`Sound` `Exists` means "created by this API" | The game does not expose a "is it still there?" for those handles |
| 2026-12 | `MissionScope` per script via `ScriptContext` (`[ThreadStatic]`) | Two scripts can have a mission open without capturing foreign entities |
| 2026-12 | `Streaming.LoadModel` registers the model in the scope only if it was not loaded | The cleanup does not unload resources the mod did not request |
| 2026-12 | `MissionScope` does not register `Garage`/`Gang`/`Zone`/`Restart` | There is no delete opcode or they are global session adjustments |
| 2026-12 | `IsAttached` is only enabled by a real game event | Adopting the thread in `EnsureGameThread` cannot enable native reads in tests (§5.17) |
| 2026-12 | `MissionScope` deletes on close; it does not imitate Sanny's "mark as not needed" | Immediate deletion is deterministic and visible on the next frame; natural despawn depends on traffic and streaming. **Under review (PLAN §2.7.2):** the aim is to be able to choose `Delete` vs `MarkAsNoLongerNeeded` per entity so as not to break immersion |

---
## 9. Known limitations

- **The bridge uses a private script**, not a mission. To clean up there is `MissionScope` or the
  explicit `Delete`/`Remove`; the bridge does not enable the game's mission cleanup.
- **One command at a time**, under lock. There is no asynchronous queue or parallelism; it is deliberate.
- **The watchdog cannot kill a synchronous loop** of the user. It only detects chains of
  coroutines; a `while (true)` without `yield` freezes the game.
- **There is no real hot reload** of assemblies in .NET Framework. `dev.ps1` recompiles and relaunches;
  the loose `.cs` is compiled on startup.
- **Handles do not survive a save/load.** `Exists` detects it, but the mod must
  recreate them.
- **Only VC 1.0 EN.** The addresses are fixed; another build crashes on purpose.
- **`Text.Print` uses `CMessages`**, not GXT. For texts with `american.gxt` keys a
  separate API will be needed.
- **`Car.Create` uses `PERMANENT_VEHICLE`** (`createdBy = 4`) and `CWorld.Add`; it does not replicate the
  full `CREATE_CAR` (colours, doors, mission). It is enough for Phase 0.
- **The new catalogue is mostly `Implemented`, not `Verified`.** Phase 0 and the subset
  of Phase 1 that `VCGameplayDemo` exercises are indeed `Verified`; the rest of the methods
  (`MapObject`, `Pickup`, `Stats`, `Audio`, `Fx`, `Camera`, `Hud`...) need their own pass
  in game before changing state.
- **`Sphere`, `Pickup` and `Sound` have no native existence query.** Their `Exists` only says
  "this API created it"; `Pickup` adds `HasBeenCollected` and `ScriptFire` adds `IsExtinguished`.
- **`Territory` draws radar and map, not a 3D border.** `TerritoryVisual` covers 2D fill/border with
  colour and alpha; the `C3dMarkers` of the corners and the capture particles are still pending.
- **The map overlay does not use the `DrawYouAreHereSprite` anchor.** It relies on the calibrated
  transformation of `InitFrontEndMap`; if an offset of a few pixels appeared, the anchor is the
  optional correction.
- **`Player` is player 0.** There is no multiplayer or player selection in the task API.
- **`World` does not expose gravity** because VC has no gravity opcode; use `CPhysical` if
  it is really needed. `World` covers time, weather, density, ground, line of sight and area.
- **Opcode signatures were contrasted with Sanny Builder VC, but its JSON is not copied.**
  If a signature is not clear, the method is not implemented.

---

## 10. Template for new entries

Copy this when adding a piece or solving a fault:

```markdown
### Date — Short title

- **Symptom:** what was seen (log, AV, behaviour).
- **Cause:** why it happened.
- **Solution:** what was changed (file and signature).
- **Test:** build/tests and, if applicable, in-game steps.
- **Rule:** what the next agent should remember.
```

And update the table in §2 and, if the contract changes, [`PLAN.md`](../PLAN.md).

---

## 11. Current catalogue (summary)

The complete, navigable reference is regenerated with `node docs/web/tools/gen-api.js` and lands in
`docs/web/api.json` / `docs/web/content/api-data.js`. This summary serves to see at a glance
what there is and what is missing; it does not replace the signatures.

### `Ped`

- **Handle/state:** `Raw`, `Handle`, `Exists`, `Model`, `IsAlive`, `IsDead`, `Health`, `Armour`,
  `Position`, `Heading`, `Velocity`, `Speed`, `CurrentCar`, `CurrentWeapon`.
- **Location/state:** `IsInCar`, `IsOnFoot`, `IsSittingInAnyCar`, `IsInWater`, `IsShooting`,
  `IsMale`, `IsDucking`, `IsStopped`, `IsOnScreen`, `IsInBoat`, `IsInHeli`, `IsInPlane`,
  `IsInFlyingVehicle`, `IsInPoliceVehicle`, `IsInCarWith`, `HasObjectivePassed`.
- **Health/weapons:** `SetHealth`, `AddHealth`, `SetArmour`, `AddArmour`, `GiveWeapon`,
  `AddAmmo`, `SetAmmo` (via `AddAmmo`), `SetCurrentWeapon`, `RemoveWeapon`,
  `RemoveAllWeapons`, `GetWeapon`, `SetAccuracy`.
- **Flags:** `SetInvincible`, `SetProofs`, `Freeze`, `SetVisible`, `SetBleeding`, `SetCrouch`,
  `SetRunning`, `SetStayInSamePlace`, `SetNeverTargeted`, `SetOnlyDamagedByPlayer`,
  `SetCanBeShotInVehicle`, `SetDrownsInWater`, `SetCantBeDraggedOut`,
  `SetStayInCarWhenJacked`, `SetMoney`, `SetThreatSearch`, `ClearThreatSearch`.
- **Physics/attachments (E7):** `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`,
  `ApplyTurnImpulse`, `TurnSpeed`, `AttachTo`, `Detach`, `IsAttached`.
- **Tasks:** `GoTo`, `RunTo`, `SprintTo`, `WalkTo`, `Kill`, `KillPlayer`, `Flee`,
  `GuardSpot`, `WaitOnFoot`, `WaitInCar`, `Idle`, `Wander`, `ClearObjective`,
  `ClearWaitState`, `ClearFollowPath` (`0549`, generated), `EnterCarAsDriver`,
  `EnterCarAsPassenger`, `LeaveCar`, `LeaveAnyCar`, `DestroyCar`, `DestroyObject`,
  `AimGunAt`, `LookAt`, `LookAtPlayer`, `StopLooking`, `TurnToFace`, `WarpIntoCar`,
  `WarpIntoCarAsPassenger`, `WarpFromCarTo`, `SetLeader`, `SetAsPlayerFriend`.
- **Lifecycle:** `Create`, `FromHandle`, `From`, `Delete`, `MarkAsNoLongerNeeded`.

### `Car`

- **Handle/state:** `Raw`, `Handle`, `Exists`, `Model`, `Health`, `IsDead`, `Position`,
  `Heading`, `Velocity`, `Forward`, `Speed`, `PrimaryColor`, `SecondaryColor`, `Driver`,
  `Passenger`, `PassengerCount`, `MaxPassengers`, `IsEmpty`.
- **Conditions:** `IsOnFire`, `IsInWater`, `IsUpsideDown`, `IsUpright`, `IsStopped`,
  `IsInAir`, `IsOnScreen`, `IsSeatFree`.
- **Damage/flags:** `SetHealth`, `SetProofs`, `LockDoors`, `UnlockDoors`,
  `SetCanBeDamaged`, `SetVisible`, `Freeze`, `SetHeavy`, `SetStrong`, `SetWatertight`,
  `SetOnlyDamagedByPlayer`, `SetCanBurstTyres`, `SetTaxiLights`, `SetSiren`.
- **Colours/state:** `SetColors`, `Explode`, `PopBoot`, `CloseDoors`, `BurstTyre`,
  `SetForwardSpeed`, `SetCruiseSpeed`, `SetDrivingStyle`, `SetMission`, `GotoCoordinates`,
  `GotoCoordinatesAccurate`, `WanderRandomly`, `SetIdle`, `TurnToFace`, `SetTempAction`,
  `SetTraction`, `SetRandomRouteSeed`, `AddBlip`.
- **Physics (E7):** `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`, `ApplyTurnImpulse`,
  `TurnSpeed`.
- **Lifecycle:** `Create`, `FromHandle`, `From`, `Delete`, `MarkAsNoLongerNeeded`, `WarpPedIn`.

### `Player`

- `Local`, `From`, `Index`, `Exists`, `Ped`, `Position`, `Heading`, `Health`, `Armour`,
  `MaxHealth`, `MaxArmour`, `Money`, `WantedLevel`, `IsPlaying`, `IsDead`, `CurrentCar`,
  `InCar`, `IsOnFoot`, `SkinName`.
- `SetSkin`, `AddMoney`, `SetWantedLevel`, `ClearWantedLevel`, `AlterWantedLevel`,
  `SetMaxWantedLevel`, `IncreaseMaxHealth` (`055E`), `IncreaseMaxArmor` (`055F`),
  `GiveWeapon`, `SetAmmo`, `SetCurrentWeapon`, `RemoveAllWeapons`,
  `SetControl`, `SetInvincible`, `SetVisible`, `SetNeverGetsTired`, `SetFastReload`,
  `SetCanDoDriveBy`, `SetAutoAim`, `SetFireProof`, `AddArmour`, `WarpIntoCar`,
  `WarpFromCarTo`, `SetPosition`, `SetHeading`.

### `MapObject`

`Create`, `FromHandle`, `From`, `Exists`, `Raw`, `Handle`, `Position`, `Heading`,
`IsInWater`, `IsOnScreen`, `HasBeenDamaged`, `HasCollided`, `SetPosition`, `SetRotation`,
`SetVelocity`, `AddVelocity`, `SetCollision`, `SetDynamic`, `Freeze`, `SetDrawLast`,
`AddBlip`, `MarkAsNoLongerNeeded`, `Delete`; physics (E7): `Velocity`, `TurnSpeed`,
`ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`, `ApplyTurnImpulse`.

### `Blip` / `BlipColor` / `BlipDisplay`

`AddForCoord`, `AddShortRangeForCoord`, `AddForPed`, `AddForCar`, `AddForObject`,
`AddForPickup`, `AddForContactPoint`, `Handle` (the game's packed handle), `Index` (slot of
`ms_RadarTrace`), `Exists`, `Position`, `Color`, `Scale`, `Display`, `Bright`, `ShortRange`,
`Remove`, `SetColor`, `SetDisplay`.

### `Sphere` / `Pickup` / `ScriptFire` / `Sound`

- `Sphere.Create`, `Exists`, `Remove`.
- `Pickup.Create`, `CreateWeapon`, `CreateMoney`, `Create`/`FromHandle`, `Exists`,
  `HasBeenCollected`, `AddBlip`, `Remove`; `PickupType`.
- `World.CreateFire` → `ScriptFire` with `Exists`, `IsExtinguished`, `Remove`.
- `Audio.PlayLoop` → `Sound` with `Exists`, `Stop`; `Audio.PlaySfx`, `PlayMissionPassedTune`,
  `SetRadioChannel`, `PoliceRadio`.

### `World` / `Clock` / `Camera`

- `World`: `GameTimeMs`, `SetTimeScale`, `SetCarDensity`, `SetPedDensity`, `SetWeather`,
  `SetWeatherNow`, `ReleaseWeather`, `GroundZ`, `HasLineOfSight`, `Explosion`,
  `ExplosionNoSound`, `CreateFire`, `RemoveAllFires`, `ClearArea`, `ClearCars`, `ClearPeds`,
  `DrawSphere`, `IsAreaOccupied`, `RandomCar`; `FindPath` (E7, pedestrian or car).
- `Clock`: `Hours`, `Minutes`, `GameTimeMs`, `Set`, `Store`, `Restore`, `MinutesUntil`,
  `IsBetween`, `SetTimeScale`.
- `Camera`: `Restore`, `RestoreJumpCut`, `BehindPlayer`, `InFrontOfPlayer`, `SetZoom`,
  `Shake`, `Fade`, `SetFadeColour`, `IsFading`, `IsPointOnScreen`, `PointAt` (point, ped,
  car, player), `SetFixedPosition`, `SetNearClip`, `SetWidescreen`, `Position`, `Mode`,
  `Target`, `FieldOfView`/`ResetFieldOfView`, `AimPoint`/`ResetAimPoint`, `AimTarget`,
  `GetAimRay`, `GetScreenRect`/`ScreenRect`, `SetWeaponMode`/`ClearWeaponMode`, `IsWeaponMode`,
  `IsFirstPersonWeaponMode`.
- `SaveGame`: `Title`, `SetSlotTitle(slot, title)`, `SlotTitle`, `TryGetSlotTitle`,
  `GetSlotPath`, `SlotCount`, `MaxTitleLength`; slots 0..7, titles 1..22 characters, 0x30-byte
  UTF-16LE description with additive checksum and refreshed `PopulateSlotInfo`.

### `Text` / `Hud` / `Stats` / `Audio` / `Fx`

- `Text`: `Print`, `PrintBig`, `PrintNow`, `PrintSoon`, `PrintWithNumber`,
  `PrintBigWithNumber`, `PrintHelp`, `PrintHelpForever`, `Clear`, `ClearHelp`, `ClearSmall`,
  `ClearThis`, `MeasureWidth`/`Measure`.
- `Hud`: `SetRadarVisible`, `ShowTimer`, `HideTimer`, `ShowCounter`, `HideCounter`,
  `FreezeTimer`, `Flash`, `ShowHelp`, `ClearHelp`, `IsHelpMessageDisplayed`,
  `SetZoneName`/`ClearZoneName`/`ZoneName`, `SetVehicleName`/`ClearVehicleName`/`VehicleName`,
  `GetRidOfAllHudMessages`.
- `Stats`: persistent counters (`PeopleKilledByPlayer`, `CarsExploded`, `MissionsPassed`,
  `TimesDied`, `ProgressMade`, `Percentage`, ...), `AddProgress`, `SetProgressTotal`,
  `SetTotalMissions`, `SetUniqueJumpsTotal`.
- `Audio`: `PlaySfx`, `PlayLoop`, `PlayMissionPassedTune`, `SetRadioChannel`, `PoliceRadio`;
  E7: `SetEffectsMasterVolume`, `SetMusicMasterVolume`, `SetEffectsFadeVolume`,
  `SetMusicFadeVolume`, `SetRadioInCar`, `PlayFrontEndTrack`, `StopFrontEndTrack`,
  `IsMp3RadioAvailable`.
- `Fx`: `Explosion`, `ExplosionNoSound`, `Corona`, `BigGunFlash`, `Particle`,
  `RemoveParticles`.

### `Territory` / `TerritoryManager`

- `Territory`: `CreateAround`, `FromZoneAt`, `TryFromZoneAt`, `Name`, bounds, `Center`,
  `Width`, `Height`, `Area`, `Owner`, `CaptureProgress`, `CaptureSeconds`, `DecayFactor`,
  `RequireEntry`, `FillColor`, `EdgeColor`, `AutoColors`, `DrawBorder`, `BorderThickness`,
  `OverlayVisible`, `ShowOverlay`, `HideOverlay`, `Contains`, `Update`, `Reset`, `GiveToPlayer`,
  `GiveToEnemy`, `ShowBlip`, `UpdateBlip`, `HideBlip`, `Captured`, `HasBlip`, `Dispose`; enums
  `TerritoryOwner`, `TerritoryUpdate`.
- `TerritoryManager`: `All`, `Add`, `AddAround`, `AddZoneAt`, `Remove`, `At`, `PlayerOwned`,
  `EnemyOwned`, `ShowBlips`, `HideBlips`, `Update`, `Captured`, `Dispose`.

### `MissionScope` / `ScriptContext`

- `MissionScope.Begin(name)`, `Current`, `Name`, `IsActive`, `EntityCount`, `ModelCount`,
  `OnCleanup`, `Cleanup`, `Dispose`; `ScriptContext` is internal.
- Automatic registration from `Ped.Create`, `Car.Create`, `MapObject.Create`, `Blip.*`,
  `Sphere.Create`, `Pickup.Create*`, `World.CreateFire` and `Streaming.LoadModel`.

### `Roads` / `Zone`

- `Roads`: `SwitchOn`, `SwitchOff`, `SwitchPedOn`, `SwitchPedOff`, `GetClosestCarNode`,
  `GetClosestPedNode`, `GetClosestCarNodeWithHeading`, `GetNthClosestCarNode`,
  `GetClosestStraightRoad`; values `RoadNode` (position, heading in degrees) and `StraightRoad`.
- `Zone`: `At`, `NameAt`, `LevelAt`, `IsPlayerIn`, `IsPedIn`, `GetRandomChar`, `SetCarInfo`,
  `SetPedInfo`, `SetCivilianCarInfo`, `SetGroup`; E7: `AudioZoneAt`, `AudioZoneNameAt`,
  `AudioZoneIndexAt`, `AudioZoneByIndex`, `AudioZoneCount`; `DayOrNight`, `ZoneInfo`,
  `ZoneAudioInfo`.

### `Gang` / `Garage` / `Restart` / `Phone` / `Txd`

- `Gang`: `GangId`, `SetPedModels`, `SetCarModel`, `SetWeapons`, `SetAttackPlayerWithCops`,
  `GetCarModelId`, `GetPedModelIds`, `GetWeaponIds`.
- `Garage`: `GarageType`, `Garage.Create`, `FromHandle`, `Exists`, `SetTargetCarForMission`,
  `IsCarInMission`, `ChangeType`, `HasResprayHappened`, `Open`, `Close`, `IsOpen`, `IsClosed`,
  `SetRotatingDoor`, `HasSlotBeenFilled`, `NoSpecialCamera`, `SetMaximumNumberOfCars`.
- `Restart`: `AddHospital`, `AddPolice`, `OverrideNext`, `CancelOverride`.
- `Phone`: `Grab`, `FromHandle`, `Exists`, `TurnOn`, `TurnOff`.
- `Txd`: `LoadDictionary`, `LoadSprite`, `Remove`.

### `Rc` / `Heli` / `Boat` / `Plane` / `Tank`

- `Rc`: `GiveCar`, `GiveModel`, `GetCar`, `BlowUpBuggy`, `RemoveBuggy`, `SetDetonate`,
  `SetDetonateOnContact`.
- `Heli`: `GotoCoords`, `SetOrientation`, `ClearOrientation`, `SetStabiliser`, `FireHunterGun`,
  `MakeComeCrashingDown`.
- `Boat`: `Goto`, `Stop`, `SetCruiseSpeed`, `Anchor`.
- `Plane`: `GotoCoords`.
- `Tank`: `SetDetonateCars`.

### `Mission`

- `Mission.Finish`, `Mission.Fail`, `Mission.LoadAndLaunch`; the entity cleanup belongs to
  `MissionScope`.

### Phase 1 generated

`tools/CommandGen` writes them in `GTABridge/Gameplay/Generated/Commands/*.g.cs`; they are not edited
by hand and each one carries `[Sanny("OPCODE", 0xNNNN, ClassName = "Clase")]`. They add to the curated classes
what did not exist yet or was not covered:

- `Player`: coordinates, heading, current weapon, money, `GetWheelieStats` (6 outputs) and the
  instance conditions without arguments as properties.
- `Car`: reads (`GetCoordinates`, `GetModel`, `GetDriver`, `GetColors`, `GetSpeed`, …), door/wheel
  actions and `Create(Model, x, y, z)` with a streaming guard and `Track`.
- `Ped`, `MapObject`, `Blip`, `Pickup`, `ScriptFire`, `Sphere`: the rest of the commands of the Sanny
  class that the curated catalogue does not cover.
- `World`, `Camera`, `Clock`, `Fx`, `Hud`, `Audio`, `Stats`, `Streaming`, `Text`, `Txd`, `Zone`,
  `Gang`, `Garage`, `Mission`, `Phone`, `Restart`, `Pad`: static and instance commands of each
  family.
- `GameRules` (Sanny class `Game`: wanted, police, collectables, riot, language), `Roads`
  (`Path`: `AddRoutePoint`/`RemoveRoute`), `TaxiShortcut` (`Shortcut`: taxi race
  pickup/dropoff), `StuckCarCheck`, `KillFrenzy`, `CarGenerator` (new handle with
  `Handle`/`Exists`/`FromHandle`/`Ensure`).

### Pending for later phases

`Cutscene`, `CutsceneObject` and `ObjectPath` (Phase 2), `Math` (macros over script variables),
`Debugger`, `Credits` and `CardDecks` (out of scope, with the reason in `coverage.json`).
