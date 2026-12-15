# Wrapper commands (easy mode)

> **Who this is for.** You come from Sanny Builder or CLEO Redux, you know what
> `CREATE_CHAR` does and you want the same result without fighting `CPed`, `CStreaming` or pointers.
> `GTABridge.Gameplay` is the layer that translates the Vice City opcode catalogue into C# classes
> (`Ped`, `Car`, `Player`, `World`, `Text`...) with safe handles, enums and `Wait`.
>
> **Status:** Phase 2 closed in game. **828** commands with a class, **810** with a wrapper
> (**637** generated + **173** curated), **90** marked `Verified` with an in-game log and **18**
> excluded with a reason. The numbers come from [`coverage.json`](coverage.json) and are regenerated
> with `tools/CommandGen`.
>
> **Full catalogue:** [`comandos-vc.md`](comandos-vc.md) lists the 1,436 natives with opcode,
> Sanny name, class, C# member, status and arguments. The web **API reference** has the
> exact signature and the documentation of each member. This guide explains the model, the rules and
> the commands that are actually used in a mission.

## 1. What this layer is and what it is not

`GTABridge.Gameplay` **does not interpret `.scm`**. You rewrite the script in C# and call the same
engine opcodes. What it provides:

- **Typed handles**: `Ped`, `Car`, `MapObject`, `Blip`... instead of `0@`, `1@`. They have
  `Exists`, `Delete`, `MarkAsNoLongerNeeded`, `Position`, `Health`, etc.
- **Checks before touching the engine**: a `Create` verifies that the model is loaded and tells you
  how to fix it; a dead handle does not crash the game.
- **Explicit streaming**: `Streaming.LoadModel` is awaited with `yield return`, like CLEO's `wait`.
- **Automatic cleanup**: `MissionScope` deletes what you created inside it, even if the script fails.
- **Typed enums and GXT**: `PedType`, `WeaponType`, `BlipColor`, `GxtKey`, `NavZoneKey`...
- **Escape hatch**: `Native.Call/Check/Run` for any opcode that does not have a wrapper yet.

It does not provide: a Sanny transpiler, hot-reload (it does not exist in .NET Framework), or a
visual editor. Control flow (`if`, `while`, `for`) is written in C#.

## 2. The mental model: a `Script` is a coroutine

```csharp
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Id = "MiMision", Author = "your name", Version = "1.0.0", Game = "VC")]
public sealed class MiMision : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);   // menu, loading, death...
        yield return Streaming.LoadModel(Model.Male01);  // requests and waits

        using (MissionScope.Begin("MiMision"))
        {
            Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
            actor.GiveWeapon(WeaponType.M4, 500);
            Blip.AddForPed(actor, BlipColor.Yellow);

            yield return Wait.Ms(15000);                 // 15 s of game time
            Text.Print("End of the scene", 3000);
        }   // deletes the ped and the blip, even if the script fails
    }
}
```

- `Script.Main` advances **once per frame** on the game thread.
- `yield return Wait.Ms(...)`, `Wait.Frames(...)`, `Wait.Until(cond)` and `Wait.While(cond)`.
- `yield return Streaming.LoadModel(model)` composes a real wait.
- On loading a save game or starting a new one, `Script` restarts `Main` (old handles are no longer valid).
- If the mod is per-frame logic instead of a sequence, use `VCPlugin` + `IPlugin` (`OnTick`,
  `OnDraw`, `Shutdown`). You can have both in the same assembly.

## 3. Rules that apply to every command

1. **Everything runs on the game thread.** `OnTick`, `Main` and the events run there. If you open
   your own thread (a socket, a `FileSystemWatcher`, a WinForms window), **do not call** the API
   from that thread: queue the action and run it in `OnTick`/`Main`.
2. **The model is requested first.** `Ped.Create`, `Car.Create`, `MapObject.Create`... **do not**
   request streaming. Do `yield return Streaming.LoadModel(model)` or `Streaming.RequestModel` +
   `HasModelLoaded`. If it is missing, the wrapper throws `GameplayException.ModelNotLoaded` with
   the call that is missing.
3. **Degrees, not radians.** `SetHeading(90)`, `Create(..., headingDegrees)` and `GetHeading()` use
   degrees (Sanny convention). The `GTABridge.VC` native wrappers use radians.
4. **A handle can die.** Check `Exists` before using an entity stored across frames. `Delete()` is
   immediate; `MarkAsNoLongerNeeded()` lets streaming recycle it.
5. **`MissionScope` for what you create.** `using (MissionScope.Begin("Name")) { ... }` deletes or
   marks the entities and models created inside. It also closes `UiMode` and cleans up when loading.
6. **`out` parameters are Sanny outputs.** `GetColors(out int c1, out int c2)`; `CVector` values are
   returned as the value when Sanny uses three floats.
7. **`Native` only when there is no wrapper.** `Native.Call("NAME", args...)` validates name,
   arity and types; `Native.Check` only accepts conditions and `Native.Run` returns `NativeResult`.
8. **`Ped`, `Car`, `Player`... are structs.** A property returned by `Player.Local` cannot be
   assigned directly (`CS1612`): store the handle in a local variable and assign there
   (`Ped yo = Player.Local.Ped; yo.Health = 200f;`). Methods do work on the temporary.
9. **SCM control commands do not exist here.** `GOTO`, labels, `gosub`... are written with
   `if`/`while`/methods. `Math` and `Credits` are deliberately left out (see §9).

## 4. Class map

| Sanny class | C# type | Commands | Generated | Curated | `Verified` |
|---|---|---:|---:|---:|---:|
| `Char` | `Ped` | 198 | 150 | 37 | 11 |
| `Player` | `Player` | 132 | 113 | 16 | 3 |
| `Car` | `Car` | 89 | 55 | 24 | 10 |
| `Stat` | `Stats` | 36 | 34 | 2 | 0 |
| `World` | `World` | 39 | 35 | 3 | 1 |
| `Object` | `MapObject` | 33 | 20 | 7 | 6 |
| `Text` | `Text` | 33 | 26 | 2 | 5 |
| `Game` | `GameRules` | 23 | 17 | 0 | 6 |
| `Camera` | `Camera` | 22 | 17 | 3 | 2 |
| `Blip` | `Blip` | 18 | 12 | 0 | 6 |
| `Audio` + `Sound` | `Audio` | 17 | 14 | 3 | 0 |
| `Hud` | `Hud` | 16 | 13 | 1 | 2 |
| `Streaming` | `Streaming` | 16 | 13 | 0 | 3 |
| `Garage` | `Garage` | 13 | 2 | 11 | 0 |
| `Cutscene` | `Cutscene` | 11 | 4 | 0 | 7 |
| `Path` | `Roads` | 11 | 2 | 9 | 0 |
| `Pickup` | `Pickup` | 9 | 6 | 1 | 2 |
| `Clock` | `Clock` | 7 | 1 | 3 | 3 |
| `Fx` | `Fx` | 7 | 7 | 0 | 0 |
| `Rc` | `Rc` | 7 | 0 | 3 | 4 |
| `Heli` | `Heli` | 6 | 0 | 4 | 2 |
| `CutsceneObject` | `CutsceneObject` | 5 | 1 | 0 | 4 |
| `ObjectPath` | `ObjectPath` | 5 | 5 | 0 | 0 |
| `Pad` | `Pad` | 5 | 3 | 1 | 1 |
| `ScriptFire` | `ScriptFire` | 5 | 2 | 1 | 2 |
| `Zone` | `Zone` | 5 | 1 | 4 | 0 |
| `Boat` | `Boat` | 4 | 0 | 1 | 3 |
| `Gang` | `Gang` | 4 | 0 | 4 | 0 |
| `Restart` | `Restart` | 4 | 3 | 1 | 0 |
| `Shortcut` | `TaxiShortcut` | 4 | 4 | 0 | 0 |
| `Mission` | `Mission` | 3 | 1 | 2 | 0 |
| `Phone` | `Phone` | 3 | 0 | 3 | 0 |
| `Sphere` | `Sphere` | 3 | 1 | 0 | 2 |
| `StuckCarCheck` | `StuckCarCheck` | 3 | 3 | 0 | 0 |
| `Txd` | `Txd` | 3 | 2 | 1 | 0 |
| `Debugger` | `Debugger` | 3 | 0 | 0 | 3 |
| `CarGenerator` | `CarGenerator` | 2 | 2 | 0 | 0 |
| `CardDecks` | `CardDecks` | 2 | 2 | 0 | 0 |
| `KillFrenzy` | `KillFrenzy` | 2 | 2 | 0 | 0 |
| `Plane` | `Plane` | 1 | 0 | 0 | 1 |
| `Tank` | `Tank` | 1 | 0 | 0 | 1 |

**Receivers.** Some classes are **static** (`World`, `Text`, `Hud`, `Streaming`, `Camera`,
`Clock`, `Stats`, `GameRules`, `Audio`, `Fx`, `Zone`, `Pad`, `Txd`, `Cutscene`, `Debugger`,
`Restart`, `Roads`, `Mission`, `KillFrenzy`, `StuckCarCheck`, `TaxiShortcut`, `Sphere`,
`CarGenerator`): they are called by type. Others are **handles** (`Ped`, `Car`, `Player`, `MapObject`,
`Blip`, `Pickup`, `ScriptFire`, `Garage`, `Phone`, `CutsceneObject`, `ObjectPath`, `Boat`, `Heli`,
`Plane`, `Tank`, `Rc`): they are obtained with `Create`, `FromHandle` or `Player.Local`.

Outside the Sanny catalogue, **`ScriptGlobals`** gives validated access to the `main.scm` global
variables `$n` (see §5.16), **`Population`** controls the ambient population: density, caps,
forced type, spawn suppression and cleanup (see §5.18), and **`Combat`, `Crosshair`, `Bullet` and
`Projectile`** cover generic firing, crosshair, bullets and projectiles (see §5.20).

## 5. Reference by class

The tables in this section are not the full catalogue: they are the commands used in 95% of scripts,
with what each one does. **The entire list** (including those that do not appear here) is in
[`comandos-vc.md`](comandos-vc.md) —*Member* column— and in the API reference, with signature and
arguments. Each generated wrapper also carries a description of **three or four sentences** (what it
does, what it returns, when it is used and what care it takes) in its XML documentation: it appears
in IntelliSense and on the class page on the web, not just in this guide.

### 5.1 `Ped` (Sanny `Char`)

A game character: the player, a pedestrian, a cop, a gang member or a mission actor. It is created
with `Ped.Create` (it needs the model loaded) or obtained from `Player.Local.Ped`, from a
`Car.Driver` or with `Ped.FromHandle`. The handle belongs to the ped pool: if the game recycles it,
`Exists` turns `false` and any later call is ignored or throws. This class covers everything a script
does with a character: AI tasks, health and armour, weapons, animations, relations with the player
and area or state conditions.

```csharp
yield return Streaming.LoadModel(Model.Male01);
Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
actor.GiveWeapon(WeaponType.M4, 300);          // curated: requests the weapon model
actor.SetObjGotoCoordOnFoot(x, y);             // task: returns immediately
```

| Command | Opcode | What it does |
|---|---|---|
| `Create(PedType, Model, x, y, z)` | `009A` | Creates the character; registers the handle in the `MissionScope`. |
| `CreateInsideCar(Car, PedType, Model)` | `009A` | Spawns already sitting in the car. |
| `CreateRandom(x, y, z)` | `009B` | Random character from the zone. |
| `SetCoordinates(x, y, z)` | `00A1` | Teleport without animation. |
| `SetHealth(int)` / `GetHealth()` | `0223` / `0226` | Exact health; 0 kills it. |
| `AddArmor(int)` / `GetArmor()` | `0224` / `0225` | Armour. |
| `SetIdle()` | `009F` | Cancels the task and leaves it idle. |
| `SetWaitState(WaitState, ms)` | `01A7` | Wait state (standing, sitting...). |
| `SetObjGotoCoordOnFoot(x, y)` | `05E2` | Task: walk to the coordinate. |
| `SetObjGotoCharOnFoot(Ped)` | `05E2` | Task: approach another character. |
| `SetObjEnterCarAsDriver(Car)` | `05CF` | Task: get in to drive. |
| `SetObjLeaveCar(Car)` | `05D1` | Task: get out of the car. |
| `SetObjKillCharOnFoot(Ped)` | `05E3` | Task: attack and kill on foot. |
| `SetObjFleePlayerOnFootAlways(Player)` | `05E4` | Flee from the player without giving up. |
| `SetObjNoObj()` / `SetObjWaitOnFoot()` | — | Cancel task / wait on foot. |
| `TurnToFaceCoord(x, y, z)` | `05E1` | Turn the gaze without moving. |
| `WarpFromCarToCoord(x, y, z)` | `05DA` | Take it out of the car and place it. |
| `StoreCarIsIn()` | `03C1` | Car it is in, or an invalid handle. |
| `IsInZone(NavZoneKey)` | `0154` | **Navigation** zone, not an information zone. |
| `IsSittingInCar(Car)` | `00DB` | Sitting in that car. |
| `GetOffsetInWorldCoords(x, y, z)` | `04C4` | Local offset → world. |
| `SetSuffersCriticalHits(bool)` | `0444` | Allows critical hits or not. |
| `SetHeedThreats(bool)` | `04E4` | React to threats. |
| `SetCrouchWhenThreatened(bool)` | `04E5` | Crouch when it feels threatened. |
| `SetAnsweringMobile(bool)` | `05D0` | Talking on the mobile animation. |
| `SetShuffleIntoDriversSeat()` | `05D4` | Move to the driver's seat. |
| `SetUsePednodeSeek(bool)` | `05F0` | Use (or not) pedestrian nodes. |
| `ShutUp(bool)` | `05E9` | Mute its lines. |
| `Undress(string)` | `0352` | Changes the model by **reusing the ped's model slot**: it is the player-skin path and replaces that slot's model. For a live ped use `Ped.SetModel`. |
| `Dress()` | `0353` | Rebuilds the clump after `Undress`; only meaningful with `0352`. |
| `WanderDir(WanderDirection)` | `05F5` | Wander in a direction. |

**Curated** (not generated, same idea): `Ped.Create(Model, CVector, heading)`, `Delete`,
`MarkAsNoLongerNeeded`, `Position`, `Heading`, `Health`, `Armour`, `GiveWeapon`, `SetCurrentWeapon`,
`RemoveAllWeapons`, `IsInCarWith`, `IsDead`, `Freeze`, `SetProofs`, `WarpIntoCar`, `SetAccuracy`,
`PlayAnimation`, `ClearTasks`... The API reference lists them with their real signature.

**Readable state.** Vice City has no `IS_CHAR_*` opcode for almost every flag the `SET_CHAR_*`
commands write: the setter stored a bit and there was no way to ask it back. These getters read the
native field directly (no opcode, no allocation) and return `false`/`0` on a stale handle:

| Member | Field read | What it says |
|---|---|---|
| `IsFrozen` | `CPhysical::bIsFrozen` | `Freeze`/`FreezePosition` is active, set by the mod or the engine. |
| `IsVisible` | `CEntity::bIsVisible` | `SetVisible`. |
| `Proofs` | `CEntity::b*Proof` | The five proofs of `SetProofs`/`SetInvincible` as `PedProofs`. |
| `IsOnlyDamagedByPlayer` | `CEntity::bOnlyDamagedByPlayer` | `SetOnlyDamagedByPlayer`. |
| `IsBleeding`, `IsInAir`, `IsLanding`, `IsRunning`, `IsAimingGun`, `IsPointingGunAt`, `IsLooking`, `IsTalking`, `IsFiringWeapon` | `CPed::b*` | Engine animation and combat state. |
| `HeedsThreats`, `StaysInSamePlace`, `CantBeDraggedOut`, `NeverTargeted` | `CPed::b*` | `SetHeedThreats`, `SetStayInSamePlace`, `SetCantBeDraggedOut` and `SetNeverTargeted`. |
| `DrownsInWater`, `CanBeShotInVehicle`, `StaysInCarWhenJacked` | `CPed::b*` | The three vehicle/water `Set*` commands. |
| `KnockedUpIntoAir`, `HasFallenDown`, `HasMoneyFromScript` | `CPed::b*` | Events the engine remembers. |
| `Money` | `CPed::m_nPedMoney` | `SetMoney` (unsigned 16-bit field). |
| `Accuracy` | `CPed::m_wepAccuracy` | `SetAccuracy` (0..100). |
| `AnimGroup` / `Personality` | `CPed::m_nAnimGroupId` / `m_pPedStats` | Animation group and the `PedStat` of `SetPersonality` (`null` on no match). |
| `ThreatSearch` | `CPed::m_fearFlags` | The `SetThreatSearch`/`ClearThreatSearch` mask. |

`PedThreat` is the named mask: bits 0..19 are ped types (`PedThreat.Gang1`, `CivilianMale`, ...)
and bits 20..25 the special sources the AI scans (`Gun`, `CopCar`, `FastCar`, `Explosion`,
`Fireman`, `DeadPeds`). `SetThreatSearch(PedThreat)` **adds** bits (the opcode does `OR`): call
`ClearThreatSearch` first when you want to replace the mask. `GameRules.SetThreatForPedType(PedType,
PedThreat)` takes the same enum.

`GetWeapon(int)` is **1-based** (the opcode subtracts one): use
`GetWeapon(WeaponSlot.Slot1..Slot10)`. `Undress`/`Dress` already exist as generated commands;
`SET_CHAR_SAY` does not exist in Vice City, so there is no `Ped.Say` in this layer (the internal
`CPed::Say` needs sound ids from the private table).

Verified in game on 2026-12-13 (`gtabridge-2026-12-13_203522.log`): the player and an ambient ped
read (`money=400 accuracy=60 anim=Man personality=SensibleGuy threat=Gun, Explosion, DeadPeds`) and
the cycle `frozen False->True`, `visible True->False`, `proofs None->All`, `money 400->1234`,
`accuracy 60->77`, `threats ...->Gun, Explosion` returned `OK`, then restored.


**Population and queries.** Besides a concrete entity, `Ped` can walk the pool (140 slots) and say
where each character came from. `Ped.All()` returns a snapshot and allocates an array (do not call it
every frame), `Ped.ForEach` visits without allocating and `Ped.InSphere` filters by radius. `Type` is
the engine `PedType`; `Origin` distinguishes `Random` (ambient population), `Mission` (script or
mission) and `Unknown`; `IsAmbient` is the filter a zombie mod wants (it excludes the player and
mission peds) and `IsPlayer/IsMission/IsGang/IsCop/IsEmergency/IsSpecial/IsPlayerFriend` cover the
rest. `SetModel` changes the model of a live ped **on foot** (the model must be a ped and be loaded)
without touching its type or handle: it releases the weapon in hand, takes the ped out of `CWorld`,
rebuilds the clump and adds it back, so the visible weapon is lost and must be given again. It is not
valid for the player (`CPlayerInfo.SetPlayerSkin`) or for a ped inside a vehicle (take it out first).

```csharp
foreach (Ped ped in Ped.All())
{
    if (!ped.IsAmbient || ped.IsDead) continue;
    ped.SetModel(Model.Male01);   // ped model already loaded
    ped.KillPlayer();             // SET_CHAR_OBJ_KILL_PLAYER_ON_FOOT
}
```

**Areas and locations.** `Ped`, `Player` and `Car` share the same family of conditions, and the
difference between `Is*InArea*` and `Locate*` matters:

- `IsInArea2D/3D(...)` takes **two corners** (`leftBottom*` and `rightTop*`) and checks whether the
  entity is inside the rectangle or the box. `IsStoppedInArea*` also requires it to be stopped.
- `Locate*2D/3D(...)` takes a **reference point and half-widths** (`xRadius`, `yRadius`,
  `zRadius`): the box is centred on the reference, it does not use corners. The `...Car...`,
  `...Char...` and `...Object...` variants use that entity as the reference.
- The `2D` suffix ignores height; `3D` adds `Z` and checks a box.
- `InCar` requires the entity to be inside a vehicle and uses the vehicle position; `OnFoot`
  requires it to be on foot; `AnyMeans` does not look at the means of transport.
- The `AngledArea` variants (only `Player`) add `angle` in degrees: the rectangle is rotated.
- `drawSphere` draws the area in the world; use it to debug the bounds and remove it in production.

The **42** variants of `Ped`, the **48** of `Player` and the **8** of `Car` are documented one by one
in the wrapper XML (and therefore in IntelliSense and the API reference), with the meaning of each
parameter.

**Physics and attachments (E7).** `Ped`, `Car` and `MapObject` share `ApplyForce`, `ApplyImpulse`,
`ApplyTurnForce` (six components, force and point of application), `ApplyTurnImpulse` and
`TurnSpeed`. `Ped.AttachTo(Entity, offsetX, offsetY, offsetZ, ...)` wraps
`CPed::AttachPedToEntity` and `Ped.Detach()` wraps `DettachPedFromEntity`; `IsAttached` and
`CPed.AttachedTo` read `m_pAttachedTo` (`0x5A0`). It is not an object attachment: `MapObject` has
no object-to-object `AttachTo`.

### 5.2 `Car` (Sanny `Car`)

A vehicle: car, bike, boat, helicopter, plane, tank or RC. `Car.Create` picks **the correct native
subclass** (car, boat, plane, heli, bike, tank) according to the `.ide`; do not imitate `CREATE_CAR`
with `CAutomobile` or the game crashes. The handle belongs to the vehicle pool and can die if
streaming recycles it or the car explodes. Here are position and heading, health and damage, paint,
driving tasks, occupants, doors, the siren and the model variants.

```csharp
yield return Streaming.LoadModel(Model.Infernus);
Car coche = Car.Create(Model.Infernus, Player.Local.Position + new CVector(0f, 0f, 0f), 90f);
coche.SetColors(1, 1);
coche.GotoCoordinates(new CVector(200f, 300f, 10f));
```

**State and actions (10.3).** `Car` reads the native classification: `CreatedBy` (`VehicleOrigin`),
`Appearance` (`VehicleAppearance`), `IsAutomobile`/`IsBike`/`IsHeli`/`IsPlane`/`IsBoat` and
`IsLawEnforcement` (the **model** switch of `CVehicle::IsLawEnforcementVehicle`, not the
`bIsLawEnforcer` flag, which only says the car is chasing the player right now). `IsWrecked` is
`Health <= 0`. Occupancy is a query: `OccupantCount`, `IsOccupied`, `Occupants` and
`ForEachOccupant(PedVisitor)` (driver first, then the eight seats, no array). The actions are
`Burn()` (returns the `ScriptFire`), `Repair()` (health 1000 + `CDamageManager.ResetDamageStatus` +
close doors, only for car/heli/plane), `Damage(float)` (subtracts health; no visual damage or
explosion) and `PlaceOnGround()` (drops the car to the ground **plus** its height above the road,
so it sits on its wheels; it does not tilt it to a slope). The doors are `DoorState(CarDoor)` (the
swing state) and `IsDoorOpen(CarDoor)` (angle-based, what the engine asks: `POP_CAR_BOOT` moves the
angle without touching `nState`); `CloseDoors()` already existed. `Car.SetModel` is **not** exposed:
swapping to another appearance can crash the game.

| Command | Opcode | What it does |
|---|---|---|
| `Create(Model, x, y, z)` | `00A5` | Creates the vehicle; registers the handle. |
| `SetCoordinates(x, y, z)` / `GetCoordinates()` | `00A1` / `00A0` | Position. |
| `SetHealth(int)` / `GetHealth()` | `0223` / `0227` | Health. |
| `ChangeColor(int, int)` / `GetColors(out, out)` | `0229` / `0227` | Paint. |
| `GotoCoordinates(x, y, z)` | `00A7` | Driving task. |
| `GotoCoordinatesAccurate(x, y, z)` | `02C2` | Accurate arrival. |
| `SetTempAction(TempAction, ms)` | `05D5` | Skid, turn, burst of speed... |
| `TurnToFaceCoord(x, y)` | `05D3` | Turn without moving. |
| `SetRamCar(Car)` | `05D9` | Chase and ram. |
| `FreezePosition(bool)` | `0519` | Freeze in place. |
| `SetStatus(EntityStatus)` | `04BA` | Physical state (normal, wrecked...). |
| `SetCanBurstTires(bool)` / `BurstTire(WheelId)` | `053F` / `04FE` | Punctures. |
| `PopBootUsingPhysics()` | `04C0` | Open the boot with physics. |
| `SwitchSiren(bool)` | `0397` | Police/ambulance siren. |
| `SetModelComponents(Model, int, int)` | `046E` | Visual variants of the model. |
| `GetDriver()` | `03C5` | Driver, or an invalid `Ped`. |
| `GetNumberOfPassengers()` / `GetMaximumNumberOfPassengers()` | `03C6` / `01EA` | Occupants. |
| `IsPassengerSeatFree(SeatId)` | `03C7` | Free seat. |
| `GetSpeed()` | `02DE` | Speed in engine units. |
| `GetModel()` / `IsModel(Model)` | `0441` / `0442` | Model. |
| `SetAllOccupantsLeave()` | `0508` | Make them all get out. |
| `AddUpsidedownCheck()` / `RemoveUpsidedownCheck()` | `0190` / `0191` | Rollover warning. |
| `SetUpsidedownNotDamaged(bool)` | `0192` | Not damaged upside down. |
| `SetCanRespray(bool)` | `0395` | Allow respray. |
| `MarkAsConvoyCar(bool)` | `04D8` | Part of a convoy. |
| `SetChangeLane(bool)` | `04D7` | Change lane. |
| `SetStraightLineDistance(int)` | `04F0` | Distance at which it drives in a straight line. |
| `SetToFadeIn(int)` | `02F0` | Appear with a fade. |
| `ClearLastWeaponDamage()` | `0468` | Forget the last weapon damage. |
| `CloseAllDoors()` / `DisarmBomb()` | `0508` / `059B` | Doors / bomb. |

**Curated**: `Delete`, `MarkAsNoLongerNeeded`, `Position`, `Heading`, `Velocity`, `Health`,
`CreatedBy`, `Appearance`, `IsAutomobile`/`IsBike`/`IsHeli`/`IsPlane`/`IsBoat`, `IsLawEnforcement`,
`IsWrecked`, `OccupantCount`, `IsOccupied`, `Occupants`, `ForEachOccupant`, `Burn`, `Repair`,
`Damage`, `PlaceOnGround`, `IsDoorOpen`, `DoorState`, `SetColors`, `SetProofs`, `LockDoors`,
`UnlockDoors`, `SetCanBeDamaged`, `SetVisible`, `Freeze`, `SetHeavy`, `SetStrong`, `SetWatertight`,
`SetOnlyDamagedByPlayer`, `SetTaxiLights`, `SetSiren`, `Explode`, `PopBoot`, `WarpPedIn`,
`SetForwardSpeed`, `SetCruiseSpeed`, `SetIdle`, `WanderRandomly`, `AddBlip`...

### 5.3 `Player` (Sanny `Player`)

Player 0 is `Player.Local`; `Player.From(index)` for player 1. Most methods check `Game.IsPlaying`
and do nothing in the menu or during death, so you can call them from an `OnTick` without checking
the state every frame. `Player.Ped` turns it into a `Ped` for operations that have no player
equivalent. This class covers money, health, armour, wanted level, weapons, position, current vehicle
and the states the HUD shows for the player.

| Command | Opcode | What it does |
|---|---|---|
| `Create(int, x, y, z)` | `0053` | Creates the player (scripts that set up their own scenario). |
| `SetCoordinates` / `GetCoordinates` | `00A1` / `0054` | Position. |
| `SetHealth(int)` / `GetHealth()` | `0223` / `0225` | Health. |
| `AddScore(int)` / `StoreScore()` | `0109` / `010A` | Money. |
| `AlterWantedLevel(int)` / `AlterWantedLevelNoDrop(int)` | `010D` / `010E` | Wanted level. |
| `StoreWantedLevel()` / `IsWantedLevelGreater(int)` | `010B` / `010C` | Current level / comparison. |
| `GetChar()` | `01F5` | Its `Ped`. |
| `StoreCarIsIn()` | `03C0` | Car it is in. |
| `WarpFromCarToCoord(x, y, z)` | `05DA` | Take it out of the car. |
| `IsInAnyCar()` | `00DF` | It is in some vehicle. |
| `IsInZone(NavZoneKey)` | `0121` | Navigation zone. |
| `SetDrunkenness(int)` | `052C` | Drunkenness. |
| `MakeFireProof(bool)` | `055D` | Immune to fire. |
| `SetFreeHealthCare(bool)` | `0414` | Free hospital. |
| `IncreaseMaxHealth(int)` / `IncreaseMaxArmor(int)` | `055E` / `055F` | Raise the maximums. |
| `GetHeading()` | `0256` | Heading in degrees. |
| `SetMood(PlayerMood, ms)` | `0565` | Mood. |
| `TurnToFaceChar(Ped)` | `05E1` | Look at a character. |
| `IsShooting()` / `IsPressingHorn()` / `IsStopped()` | `02CF` / `02F5` / `02F6` | States. |
| `SetHooker(Ped)` | `0591` | Street behaviour. |
| `MakeSafeForCutscene()` | `02E4` | Prepare it for a cutscene. |
| `StopLooking()` | `05C1` | Stop looking for targets. |

**Curated**: `Local`, `From`, `Ped`, `Exists`, `Position`, `Heading`, `Health`, `Armour`, `Money`,
`WantedLevel`, `AddMoney`, `SetWantedLevel`, `ClearWantedLevel`, `GiveWeapon`, `SetAmmo`,
`SetCurrentWeapon`, `RemoveAllWeapons`, `SetControl`, `SetInvincible`, `SetVisible`,
`SetNeverGetsTired`, `SetFastReload`, `SetCanDoDriveBy`, `SetAutoAim`, `SetFireProof`,
`AddArmour`, `WarpIntoCar`, `WarpFromCarTo`, `SetSkin`...

**Readable state (10.6).** `MaxHealth` and `MaxArmour` read the `CPlayerInfo` ceilings (`0x143` and
`0x144`, 100 in a normal game); they rise with `IncreaseMaxHealth` (`055E`) and
`IncreaseMaxArmor` (`055F`) or by writing `CPlayerInfo.MaxHealth`/`MaxArmour`. `Zone` returns the player's `ZoneInfo`
(`Zone.At(Position)`, with name, level, densities and `PedGroup`). `Vehicle` is the alias of
`CurrentCar` and `IsOnMission` follows `Mission.IsActive`. `CurrentWeapon` reads the active slot of
`CPed::m_aWeapons` (`m_currentWeapon` at `0x504`, weapons at `0x408`), the same value
`GET_CURRENT_PLAYER_WEAPON` returns: `WeaponType.Unarmed` when nothing is in hand.

**Control and invulnerability, separately.** `SetControl(state)` is the `SET_PLAYER_CONTROL`
opcode (`MakePlayerSafe`): it takes the input away **and** makes the player invulnerable. To keep
only one half:

```csharp
Player.Local.SetControl(false, invulnerable: false);  // frozen, but can still be killed
Player.Local.SetControl(false, invulnerable: true);   // same as SetControl(false)
Player.Local.FreezeInput(true);    // input only (pad mask), damageable
Player.Local.SetProtected(true);   // damage only: cannot die, but walks and looks around
Player.Local.IsInputFrozen;        // is the input disabled?
Player.Local.IsProtected;          // is the player invulnerable?
```

`FreezeInput` does not touch the damage flags, and releasing it only clears its own bit, without
re-enabling a `SET_PLAYER_CONTROL 0` a mission set. `SetProtected` writes
`CPlayerPed.CanBeDamaged` (`m_bCanBeDamaged`), the gate `InflictDamage` and `SetDie` check for the
player, so it blocks every damage source (bullets, fire, explosions, collisions, falls, drowning)
without touching the input; turning it off also clears the five proofs and
`bOnlyDamagedByPlayer` that `MakePlayerSafe` leaves. None of this depends on `UiWindow`.
`SetInvincible` does not exist as a VC opcode (`012D` is marked unsupported): it is now an alias of
`SetProtected`, and in `Ped` of `SetProofs`.

### 5.4 `World` (Sanny `World` + `Weather`)

Global commands: they need neither a handle nor an entity. Here are weather, time and traffic
density, ground height, explosions and fires, area cleanup and the rules that affect the whole map.
They are the class you call when the change does not belong to a specific ped or car. Almost all of
them are immediate actions; if you need to wait for something to happen, the condition is queried
separately or `Wait.Until` is used.

| Command | Opcode | What it does |
|---|---|---|
| `GetGroundZFor3DCoord(x, y, z)` | `02CE` | Ground height. |
| `ClearArea(x, y, z, radius, particles)` | `0395` | Clears a sphere of the world. |
| `ClearAreaOfCars(...)` / `ClearAreaOfChars(...)` | `03BA` / `042B` | Clears cars or peds from a box. |
| `IsAreaOccupied(...)` | `0339` | Is there anything in the box? |
| `SetCarDensityMultiplier(float)` | `01EB` | Traffic. |
| `SetPedDensityMultiplier(float)` | `03DE` | Pedestrians. |
| `SetExtraColors(int, bool)` / `ClearExtraColors(bool)` | `04F9` / `04FA` | Global extra colour. |
| `SwitchProcessing(bool)` | `03B7` | Freezes AI/physics. |
| `SwitchRubbish(bool)` | `03AD` | Street rubbish. |
| `UnlockAllCarDoorsInArea(...)` | `0591` | Open cars in an area. |
| `CreateScriptRoadblock(...)` / `ClearAllScriptRoadblocks()` | `04C0` / `04C1` | Police checkpoint. |
| `ForceRandomPedType(PedType)` | `03DF` | Force the pedestrian type. |
| `GetRandomCopInArea(...)` | `0469` | Random cop. |
| `GetRandomCarOfTypeInArea(...)` | `0327` | Random car. |
| `SetAllowHurricanes(bool)` | `057C` | Hurricanes. |
| `SetTonightsEvent(ScrollbarMessage)` | `054D` | Radio event. |
| `RemoveAllScriptFires()` | `031A` | Put out script fires. |
| `RemoveParticleEffectsInArea(...)` | `03AE` | Delete particles. |
| `HasGlassBeenShatteredNearby(x, y, z)` | `0523` | Broken glass nearby. |
| `IsAnyPickupAtCoords(x, y, z)` | `048C` | Pickup at the point. |
| `AddSetPiece(...)` | `04F8` | Chase/ambush. |
| `CreateSwatRope(x, y, z)` | `0503` | SWAT rope. |

**Curated** (more convenient): `SetWeather`, `SetWeatherNow`, `ReleaseWeather`, `CurrentWeather`,
`PreviousWeather`, `ForcedWeather`, `GameTimeMs`, `SetTimeScale`, `SetCarDensity`, `SetPedDensity`,
`GroundZ`, `HasLineOfSight`, `Explosion`, `ExplosionNoSound`, `CreateFire`, `ClearArea`, `ClearCars`,
`ClearPeds`, `DrawSphere`, `IsAreaOccupied`, `RandomCar`, `RandomCharInSphere`,
`RandomCarInSphere`, `RandomObjectInSphere`, `Add/Remove`.

**Routes (E7).** `World.FindPath(start, target, pedestrian = true, maxNodes = 8, ...)` returns a
`CPathNode[]` with the route from `CPathFind::DoPathSearch` (`0x439070`); the `Car` overload uses
the vehicle type and its vtable. `PathTypeCar = 0`, `PathTypePed = 1` and `DefaultDistanceLimit =
100000f`; the result is bounded by `maxNodes` (1..64) and empty outside the game or without a
route.

**Weather state (10.5).** `CurrentWeather` reads `CWeather::NewWeather` (the type the engine is
heading to), `PreviousWeather` reads `OldWeather` (the one it is blending away from) and
`ForcedWeather` the one `SetWeather` pinned (`Weather.None` when nothing is forced); all three are
`Weather`, not a `short`.

### 5.5 `Text` and `Hud`

`Text` is the game's message system: it uses the native font and GXT keys (7 characters) for
translated texts, or `Text.Print(string, ...)` for arbitrary text. Free text goes through a
persistent native buffer in the SDK, so the game never keeps a pointer to a marshaled `string`. `Hud`
is the rest of the interface: radar, timers, counters, help, rectangles, sprites, widescreen bands and
flashes. Both are static: they are called by type, without creating anything, and the HUD is drawn
on top of the scene every frame.

```csharp
Text.Print("Look at the blip", 5000);                   // free text
Text.Print(GxtKey.M_PASS, 5000);                        // GXT key
Hud.ShowTimer(1, true);                                 // countdown
Hud.SetRadarVisible(false);
```

| Command | Opcode | What it does |
|---|---|---|
| `Text.Print(string, ms)` / `PrintNow` / `PrintSoon` | — | Free text through `CMessages` (persistent buffer, no GXT). |
| `Text.Print(GxtKey, ms)` | `00BB` | Centre message with a GXT key. |
| `Text.PrintBig(GxtKey, style, ms)` | `00BA` | Big style (mission passed). |
| `Text.PrintBigQ(GxtKey, ms, style)` | `0217` | Big text at the bottom. |
| `Text.PrintHelp(GxtKey)` | `03E5` | Help box. |
| `Text.PrintHelp(string)` / `PrintHelpForever(string)` | — | `CHud::SetHelpMessage` with the SDK buffer. |
| `Text.PrintHelpForever(GxtKey)` | `0512` | Persistent help box. |
| `Text.PrintWithNumber(GxtKey, int, ms, flag)` | `01E4` | GXT message with a number. |
| `Text.PrintWithNumber(string, int, ms)` | — | Free text with a number (`CMessages`). |
| `Text.Display(x, y, GxtKey)` | `033E` | Text at a screen position. |
| `Text.DisplayWithNumber(x, y, GxtKey, int)` | `045A` | Same with a number. |
| `Text.ClearPrints()` / `ClearSmallPrints()` | `00BE` / `03EB` | Clear messages. |
| `Text.ClearThisPrint(GxtKey)` / `ClearThisBigPrint(GxtKey)` | `03D5` / `03D6` | Clear one message. |
| `Text.SetColor` / `SetScale` / `SetCenter` / `SetWrapX` | `0340` / `033F` / `0342` / `0343` | Text formatting. |
| `Text.UseCommands(bool)` | `03F0` | Enable the text system. |
| `Text.LoadMissionText(string)` | `054C` | Mission GXT table (see the warning below). |
| `Hud.SetRadarVisible(bool)` | `0581` | Radar. |
| `Hud.ShowTimer(int, bool[, label])` | `014E` / `03C3` | Timer, with a `string` or `GxtKey` label. |
| `Hud.ShowCounter(int, display[, label])` | `0150` / `03C4` | Counter, with a `string` or `GxtKey` label. |
| `Hud.ShowNthCounter(int, CounterDisplay, slot, GxtKey)` | `04F7` | Several counters. |
| `Hud.HideTimer(int)` / `HideCounter(int)` | `014F` / `0151` | Remove them. |
| `Hud.FreezeTimer(bool)` | `0396` | Freeze the clock. |
| `Hud.Flash(int)` / `Hud.Flash(HudObject)` | `03E7` | Flash an element. |
| `Hud.AreWantedStarsFlashing()` | `057B` | Are the stars flashing? |
| `Hud.DrawRect(x, y, w, h, r, g, b, a)` | `038E` | Rectangle (bars/panels), one frame. |
| `Hud.DrawSprite(slot, x, y, w, h, r, g, b, a)` | `038D` | Sprite from a TXD, one frame. |
| `Hud.SwitchWidescreen(bool)` | `02A3` | Black bands. |
| `Hud.SetSpritesDrawBeforeFade(bool)` | `03E3` | Sprite draw order. |
| `Hud.LoadSplash(string)` | `044D` | Splash screen. |

**Typed (10.7)**: `Hud.Flash(HudObject)` (Armor/Health/Radar), `Hud.ShowTimer(int, bool, GxtKey)`,
`Hud.ShowCounter(int, CounterDisplay, GxtKey)` and `Hud.ShowNthCounter(...)`; the `string`
overloads stay for free text. `FLASH_HUD_OBJECT` only writes `CHud::m_ItemToFlash`: the radar
flashes clearly, while health and armour are a tint over the bars and at full values are almost
imperceptible.

> **Warning: `LOAD_MISSION_TEXT` is not "load the main table".** VC looks the name up in the
> offset table declared by `main.scm`; if it does not match, `CText::LoadMissionText` can spin
> forever (not an AV: a hang). `Text.LoadMissionText(string)` checks
> `CText::HasMissionTextOffsets` and throws `GameplayException` outside the game, but only call it
> with a table your own `main.scm` declares; for the stock keys use `Text.Print(GxtKey...)`
> without loading anything.

### 5.6 `Streaming`

Streaming **is not automatic** in this layer: you request, wait and create. `Streaming.LoadModel`
returns a `Wait` that is composed with `yield return`, so the script pauses without blocking the game
while the model finishes loading. If you create an entity without requesting its model first,
`Ped.Create`, `Car.Create` or `MapObject.Create` throw `GameplayException.ModelNotLoaded`. Besides
models, this is where collisions, interiors, IFP animations and special cutscene models are loaded;
streaming is released with `MarkModelAsNoLongerNeeded` or when the `MissionScope` closes. For a model
that is reused (for example, the one a spawn hook swaps in), `KeepLoaded(Model)` requests it with
`KEEP_IN_MEMORY` and `ReleaseKeepLoaded(Model)` releases it.

```csharp
yield return Streaming.LoadModel(Model.Infernus);   // requests, pumps and waits
var coche = Car.Create(Model.Infernus, pos, 90f);
// ... when done:
Streaming.MarkModelAsNoLongerNeeded(Model.Infernus);
```

| Command | Opcode | What it does |
|---|---|---|
| `RequestModel(Model)` | `0247` | Request without waiting. |
| `HasModelLoaded(Model)` | `0248` | Is it there yet? |
| `MarkModelAsNoLongerNeeded(Model)` | `0249` | Release. |
| `LoadAllModelsNow()` | `038B` | Blocking load of everything requested. |
| `IsModelAvailable(Model)` | `03C9` | Available now. |
| `LoadScene(x, y, z)` | `04A3` | Load buildings/collisions. |
| `RequestCollision(x, y)` | `04A4` | Collision for the zone. |
| `Switch(bool)` | `04A5` | Pause streaming. |
| `RequestAnimation(string)` | `04A6` | Request IFP. |
| `HasAnimationLoaded(string)` | `04A7` | Loaded? |
| `RemoveAnimation(string)` | `04A8` | Release IFP. |
| `LoadSpecialCharacter(int, string)` | `04A9` | Cutscene model in a slot. |
| `HasSpecialCharacterLoaded(int)` | `04AA` | Loaded? |
| `UnloadSpecialCharacter(int)` | `04AB` | Release slot. |
| `LoadSpecialModel(Model, string)` | `04AC` | Special model. |
| `SetAreaVisible(Interior)` | `04AD` | Make an interior visible. |

**Curated**: `Streaming.LoadModel` (Wait), `Streaming.Pump`, `Streaming.ReleaseModel`,
`Streaming.KeepLoaded`, `Streaming.ReleaseKeepLoaded`, `Streaming.GetNameOfVehicleModel`.

### 5.7 `Camera`

The script camera is a temporary override: **give it back** with `RestoreJumpcut` or
`SetBehindPlayer` when the scene ends, or the player loses control forever. From here you do fades,
shakes, looks at an entity or a point, fixed cameras and queries about whether a point is on screen.
Camera changes do not accumulate: the last one wins, and the normal camera only comes back when it
is explicitly restored or the script ends with cleanup.

**Mode and target (10.6).** `Camera.Mode` reads and writes `CCam::m_nCamMode` of the active camera
with the `CameraMode` enum; the setter only writes the field (it gives no target or position): for a
complete camera use `PointAtCar`/`PointAtChar`/`PointAtPlayer`/`SetFixedPosition` and `Restore` when
the scene ends. `Camera.Target` returns the entity the camera points at
(`CCam::m_pCamTargetEntity`) as an `Entity`, or an invalid entity when there is no target or it is
not a ped, a car or an object.

**FOV, aim and weapon mode (11.2).** `Camera.FieldOfView` sets a persistent 20..150 degree
override applied to `CDraw.FOV` after `CGame::Process` (the game overwrites it every frame from
`CCamera::Process`); `ResetFieldOfView()` returns to the engine value and a new game or load also
clears it. `Camera.AimPoint` reads and writes the normalised screen aim point
(`CCamera::m_f3rdPersonCHairMultX/Y`, 0..1, defaults 0.53/0.40) and `ResetAimPoint()` restores the
engine defaults. `Camera.AimTarget` reads and writes `m_vecAimingTargetCoors` through
`UpdateAimingCoors`. `Camera.SetWeaponMode(CameraMode, minZoom?, maxZoom?)` queues a player weapon
camera mode (Sniper, RocketLauncher, FirstPerson, M16FirstPerson, HelicannonFirstPerson or
Camera), `ClearWeaponMode()` clears it and `IsFirstPersonWeaponMode` reports whether the engine is
in a first-person weapon mode; out-of-range values throw `GameplayException` with the fix.

**Aiming ray (11.4, wrapper).** `Camera.GetAimRay(distance, weaponPos, out source, out target)`
calls `CCamera::Find3rdPersonCamTargetVector` (0x46F890), the same function the engine uses to aim
the player's shot from the active camera and `Camera.AimPoint`: `source` receives the ray origin
projected onto `weaponPos` and `target` the point `distance` units along the aim direction. It
returns `true` on the normal third-person path and `false` while the player holds look-behind; in
both cases it fills `source` and `target`. It checks the game thread and rejects with
`GameplayException` a non-finite or <= 0 `distance` and a `weaponPos` with NaN/infinity.

| Command | Opcode | What it does |
|---|---|---|
| `Shake(int)` (curated) | `0003` | Shake the camera. |
| `DoFade(ms, Fade)` | `016A` | Fade. |
| `GetFadingStatus()` | `016B` | Fading? |
| `SetFadingColor(r, g, b)` | `016C` | Fade colour. |
| `IsPointOnScreen(x, y, z, radius)` | `00C2` | Is the point visible? |
| `PointAtCar(Car, CameraMode, SwitchType)` | `015F` | Look at the car. |
| `PointAtChar(Ped, ...)` | `015F` | Look at the character. |
| `PointAtPlayer(Player, ...)` | `015F` | Look at the player. |
| `PointAtPoint(x, y, z, SwitchType)` | `015F` | Look at a point. |
| `RestoreJumpcut()` | `0169` | Return to the normal camera. |
| `SetBehindPlayer()` | `016A` | Behind the player. |
| `SetFixedPosition(...)` | `015F` | Fixed camera. |
| `GetAimRay(float, CVector, out CVector, out CVector)` (curated) | `0x46F890` | Third-person aiming ray. |
| `SetInFrontOfPlayer()` | `0160` | In front of the player. |
| `SetInterpolationParameters(float, ms)` | `0161` | Smoothing. |
| `SetGenerateCarsAround(bool)` | `0162` | Traffic around the camera. |
| `SwitchLift(bool)` / `SwitchSecurity(bool)` | `0163` / `0164` | Special cameras. |
| `GetDebugCoordinates()` / `GetDebugPointAt()` | `0165` / `0166` | Debug camera. |

### 5.8 `Blip`

A blip is a radar entry tied to an entity, a coordinate or a contact. It is created with
`Blip.AddForPed`, `AddForCar`, `AddForCoord` or `AddForContactPoint`, and configured with colour,
icon, scale and where it is shown (radar, map or both). **Always remove it** with `Remove()`: it is
the classic leak in a mod, because the game does not delete it when the entity disappears. The game
marks the slot as free on the next frame, so a freshly created blip may report `Exists = false` until
the following frame.

| Command | Opcode | What it does |
|---|---|---|
| `AddForCar(Car)` | `0186` | Blip that follows the car. |
| `AddForChar(Ped)` | `0187` | Blip that follows the character. |
| `AddForObject(MapObject)` | `0188` | Blip that follows the object. |
| `AddForPickup(Pickup)` | `03DC` | Blip that follows the pickup. |
| `AddForCoord(x, y, z)` | `018A` | Fixed blip. |
| `AddForContactPoint(x, y, z)` | `0189` | Mission icon. |
| `AddSpriteForCoord(...)` | `018B` | Radar sprite. |
| `AddShortRangeSpriteForCoord(...)` | `018C` | Short-range sprite. |
| `ChangeColor(BlipColor)` | `0165` | Colour. |
| `ChangeDisplay(BlipDisplay)` | `0167` | Radar/map/both. |
| `ChangeScale(int)` | `0168` | Size. |
| `Dim(bool)` | `0169` | Dim. |

**Curated**: `Blip.AddForPed`, `Blip.AddForCar`, `Blip.AddForCoord`, `Blip.Remove`, `SetColor`,
`SetDisplay`, `SetScale`, `AddForPickup`.

**No blip enumeration (10.5).** The `CRadar::ms_RadarTrace` array (32 slots) can be read, but
`ClearBlip`/`ChangeBlip*` do not take the slot: they need the full handle
`(counter << 16) | slot`, and the counter is not exposed with a verified address. Returning made-up
handles that fail silently would be worse than no query, so the handle returned by `Add` is kept.

### 5.9 `Clock`, `Stats`, `GameRules`

Three static classes that create nothing: they are called by type from any `Script` or event. The
clock marks the time and the game time; statistics are the counters the game keeps for the menu and
100%; and the global rules change how the whole save game behaves (wanted level, traffic, fights,
saving). None of them needs a handle or cleanup, but several only take effect while the player is in
a save game.

- **`Clock`**: the game clock, not the system one. `GetGameTimer()` (`00BE`) returns game
  milliseconds; `GetTimeOfDay(out h, out m)` (`00C0`) reads the time;
  `SetTimeOfDay(h, m)` (`00C1`) sets it; `GetMinutesToTimeOfDay(h, m)` (`00C2`) calculates how long
  is left. On loading a save game the clock can go backwards, which is why `Wait.Ms` uses a monotonic
  clock.
- **`Stats`**: the counters in the stats menu and for 100%. `RegisterMissionPassed(GxtKey)`,
  `GetProgressPercentage()`, `PlayerMadeProgress(int)`, `RegisterJumpDistance/Height/Flips/Spins`,
  `AddMoneySpentOnWeapons/Clothes/Property`, `RegisterHighestScore`, `RegisterFastestTime`,
  `RegisterBestPosition`, `RegisterLifeSaved`, `RegisterCriminalCaught`,
  `RegisterFireExtinguished`, `RegisterPassengerDroppedOffTaxi`, `RegisterMoneyMadeTaxi`,
  `SetPropertyAsOwned`, `SetTotalNumberOfMissions`, `SetTotalNumberOfKillFrenzies`... Several
  add to progress; do not call them twice for the same event.
  Vice City has no `GetStatValue(index)` like San Andreas: the counters are individual globals, so
  the layer exposes typed properties (`PeopleKilledByPlayer`, `CarsExploded`, `ProgressMade`...)
  instead of an index that does not exist.
- **`GameRules`**: the global rules of the save game. `IsPcVersion()`, `IsFrench()`, `IsGerman()`,
  `IsAustralian()`, `AreMeasurementsInMeters()`, `GetCollectablesCollected()`,
  `SetMaxWantedLevel(int)`, `SetWantedMultiplier(float)`, `SetPoliceIgnorePlayer(Player, bool)`,
  `SetEveryoneIgnorePlayer(Player, bool)`, `SetRiotIntensity(int)`, `SetFreeResprays(bool)`,
  `SetAllCarsCanBeDamaged(bool)`, `SetAllTaxisHaveNitro(bool)`, `SetCharsChatting(Ped, Ped, ms)`,
  `SetThreatForPedType(PedType, int)`, `ClearThreatForPedType(PedType, int)`,
  `ActivateSaveMenu()`, `HasSaveGameFinished()` (careful: on a new game it returns `True`).
- **`SaveGame` (11.3)**: save-slot titles instead of the game's `ITBEG` ("Al principio...").
  `SaveGame.Title` is applied to every save the game writes while set (`C_PcSave::SaveSlot` is
  hooked lazily; it patches the file, recomputes the additive checksum and calls
  `PopulateSlotInfo`); `SetSlotTitle(slot, title)` patches an existing save; `SlotTitle(slot)` /
  `TryGetSlotTitle(slot, out title)` read it and `GetSlotPath(slot)` returns the path. Slots are
  0..7 (`GTAVCsf1..8.b`) and titles are 1..22 printable characters; errors (slot, title, missing
  or corrupt file) throw `GameplayException` with the fix. `Title = null` restores the game text.

### 5.10 `MapObject` (Sanny `Object`), `Pickup`, `ScriptFire`, `Sphere`

Four classes for things that are neither peds nor vehicles: map objects with physics, pickups, script
fires and invisible detection spheres. All four create something the game owns, so it has to be
deleted or marked as no longer needed when done; the `MissionScope` does it automatically if you
created them inside. `MapObject` and `Pickup` need the model loaded before being created.

- **`MapObject`**: a map object with physics and rotation (crates, fences, furniture, ramps).
  `Create(Model, x, y, z)` (`0107`) requires the model loaded; `CreateNoOffset` places it exactly.
  `SetCoordinates`, `GetCoordinates`, `SetHeading`, `GetHeading`, `SetVelocity`, `AddToVelocity`,
  `FreezePosition`, `Rotate`, `Slide`, `PlaceRelativeToCar`, `SetRotation`, `Locate3D`,
  `IsInArea3D`, `HasCollidedWithAnything`, `MakeTargetable`, `SetRecordsCollisions`, `DontRemove`,
  `SetAreaVisible`, `SortOutCollisionWithCar`, `GetOffsetInWorldCoords`. Curated: `Delete`,
  `MarkAsNoLongerNeeded`, `Position`, `Heading`, `IsValid`.
  **State and damage (10.4).** `IsStatic` and `HasCollision` read the `CEntity` bits (`0x51` bit 2
  and bit 0); `Create` leaves the object static and colliding, and `SetDynamic`/`SetCollision`
  change them. `Damage(float)` and `Break()` call the native `CObject::ObjectDamage` (0x4E0990),
  which is what the engine runs when something hits the object. **Vice City keeps no object
  health**: the result depends on the *collision damage effect* column of `data/object.dat` and on
  `amount * m_fCollisionDamageMultiplier > 150`; a breakable model (`woodenbox`, `cardbox`,
  `trafficcone`...) plays its effect and disappears, and one without an effect ignores the hit.
  `Break()` is the heaviest hit (1000), the closest thing to San Andreas' `BREAK_OBJECT`, which VC
  does not have. There is no `Health`/`SetHealth` and no object-to-object `AttachTo`: for something
  that follows another object, keep the offset and call `SetPosition` every frame. `Velocity` and
  `TurnSpeed` are the linear and angular velocity; `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`
  and `ApplyTurnImpulse` (E7) apply forces and impulses through the object's `CPhysical`.
- **`Pickup`**: a pickup: weapon, money, health, clothes, property or protection.
  `Create(Model, PickupType, x, y, z)`, `CreateWithAmmo(...)`, `CreateMoney(x, y, z, cash)`,
  `CreateClothes(...)`, `CreateProtection(...)`, `CreateForSaleProperty(...)`,
  `CreateLockedProperty(...)`. Curated: `Remove`, `Exists`. If the player does not pick it up, it
  stays in the world until you delete it.
  **Querying the table (10.5).** `Pickup.Count`, `All()` (allocates one array) and
  `ForEach(PickupVisitor)` (no allocation per pickup) scan the 336 slots of
  `CPickups::aPickUps` and return only the active ones. `TryGetAt(slot, out pickup)` wraps one and
  `Slot`, `IsActive`, `Model` and `Position` describe it. The VC handle encodes the slot and a
  counter (`slot | (m_nIndex << 16)`), which is what `CPickups::GetActualPickupIndex` validates;
  the layer rebuilds it so `Remove` works on a pickup found in the table.
- **`CustomPickup` + `PickupOptions`**: a **managed** pickup: you choose the model, the aura colour
  and size, the collection radius, the effect, the blip and whether it respawns (and when). The
  object is created with `CPickups::GenerateNewOne` so a weapon keeps its extra object and the right
  flags, but `PickupManager` detaches it from the native table and owns the lifecycle: managed aura,
  distance check on `GameTicking`, effect, callbacks and the respawn timer. There is no thread or
  timer per pickup.

  ```csharp
  yield return Streaming.LoadModel(Model.Find("health"));

  CustomPickup health = CustomPickup.SpawnAt(position, new PickupOptions
  {
      Kind = PickupKind.Health,
      Radius = 2.5f,                                  // managed collection radius
      AuraColor = new CRGBA(255, 40, 40),             // red aura
      Respawn = TimeSpan.FromSeconds(30),             // null = never respawns
      Blip = BlipColor.Red,
      OnCollected = p => Text.Print("+health", 2000),
  });

  // A coroutine is accepted too, with Wait and the rest of the catalog:
  // OnCollectedRoutine = p => MyHandler(p)
  ```

  `Kind` is `PickupKind.Weapon(weapon, ammo)`, `Money(amount)`, `Health`, `Armour`,
  `Collectable(reward)` or `None` (callback only). If you leave `Model` unset the layer uses
  `health`, `bodyarmour`, `Money` or `package1`; a weapon does need its model (`WeaponModel.M4`,
  for example) and it has to be loaded first. `Remove()` is idempotent, `RespawnNow()` revives it,
  and `IsAlive`/`IsCollected`/`HasBeenCollected`/`Position`/`Radius` can be queried (and moved) at
  runtime. `Persistent` recreates the pickup after loading a save or starting a new game; it
  defaults to `false`, so a mission pickup disappears with the world even if it was not collected.
  `CanCollect` is an optional condition checked every tick while the player is inside the radius:
  returning `false` leaves the pickup in the world. Without it the native rule applies: health is
  only taken below `CPlayerInfo.MaxHealth`, armour below `MaxArmour`, and every other kind is
  always taken (`p => false` blocks it, `p => true` allows it even at full health). The
  `MissionScope` deletes it on close when it was created inside one. The native table has 336 slots
  and the distance check is 3D; VC's native aura
  colour depends on the model, which is why `AuraColor` is drawn by the manager instead. The manager
  also reproduces the spin and scale `DoPickUpEffects` applies to the model, and draws the aura with
  the same pattern: two rings that alternate every 512 ms and four stars that climb the model axis,
  so it looks and moves like a normal pickup.
- **`ScriptFire`**: a fire created by the script, distinct from the engine's fires.
  `Create(x, y, z)`, `CreateCarFire(Car)`, `CreateCharFire(Ped)`. Curated: `Remove`, `Exists`.
  It goes out by itself over time or when you delete it; do not wait for the game to clean it up.
- **`Sphere`**: an **invisible** detection sphere, not a drawing. `Create(x, y, z, radius)`
  (`03BC`) registers the sphere for conditions such as "is there anything inside?"; `Draw(...)`
  (`03BD`) draws a debug sphere. Curated: `Sphere.Remove`, `Sphere.Exists`. Use it for mission
  triggers and draw it only while you adjust the radius.

### 5.11 `Audio`, `Fx`, `Txd`, `Hud` (drawing)

Four support classes for presentation: mission audio and radio, visual effects, textures and HUD
drawing. `Audio` and `Fx` are effects the game plays or animates on its own; you only trigger them.
`Txd` and `Hud` do require you to manage resources and draw order, because the HUD is painted every
frame and a sprite or texture that is not released properly shows up on the next one.

- **`Audio`**: mission audio, the radio and the announcements. `LoadMissionAudio(slot, string)`,
  `HasMissionAudioLoaded(slot)`, `PlayMissionAudio(slot)`, `HasMissionAudioFinished(slot)`,
  `ClearMissionAudio(slot)`, `SetMissionAudioPosition(slot, x, y, z)`, `PlayMissionPassedTune(id)`,
  `SetRadioChannel(channel, ms)`, `SetMusicDoesFade(bool)`, `PlayAnnouncement(track)`,
  `PoliceRadioMessage(x, y, z)`, `LoadEndOfGameTune()`, `PlayEndOfGameTune()`,
  `StopEndOfGameTune()`. The slots are fixed: load one, use it and clear it before reusing it.
  `PlaySfx`/`PlayLoop` accept `ScriptSound` (the script-sound table) as well as the raw id.
  **Menu sounds (10.7):** there is no opcode; `Audio.PlayFrontEndSound(FrontEndSound)` calls
  `cDMAudio::PlayFrontEndSound` (0x5F9960), the same path the game menus use
  (`HighlightOption=195`, `EnterOrAdjust=196`, `Back=197`, `Fail=198`). Outside the game it throws
  `GameplayException` instead of touching the address.
  **Controls without an opcode (E7):** `SetEffectsMasterVolume`, `SetMusicMasterVolume`,
  `SetEffectsFadeVolume`, `SetMusicFadeVolume` (0..127), `SetRadioInCar`, `PlayFrontEndTrack`,
  `StopFrontEndTrack` and `IsMp3RadioAvailable` call `cDMAudio` with the game-image guard.
- **`Fx`**: single-frame effects owned by the game. `Explosion(pos, ExplosionType)` (`020C`),
  `ExplosionNoSound`, `BigGunFlash(...)`, `MovingParticle(ParticleObject, ...)` (`039D`),
  `Particle(ParticleType, ...)` (`0437`), `Corona(...)` (`024F`), `WeaponshopCorona(...)`
  (`04D5`). Do not try to keep them or move them afterwards: if you need something persistent,
  create the effect every frame. **Mind the two tables:** `CREATE_SINGLE_PARTICLE` indexes
  `ParticleType` (`Spark=0`, `Smoke=20`, …) and `ADD_MOVING_PARTICLE_EFFECT` indexes
  `ParticleObject` (`PavementSteam=0`, `DarkSmoke=4`, …); they are not interchangeable.
- **`Txd`**: texture dictionaries for sprites and fonts. `LoadDictionary(string)`,
  `LoadSprite(slot, string)`. Names are 7 characters, as in the game. Curated:
  `Txd.Remove()`. Load the TXD before drawing the sprite and release both when closing the UI.
- **`Hud`**: see §5.5. For your own UI use `Hud.DrawRect`/`DrawSprite` or the D3D8 overlay; for
  a menu with the mouse, `UiMode` + `Game.Mouse` (tested in game). HUD drawing goes in
  `GameEvents.DrawHud`, not in `OnTick`, so that it appears in the right order.

### 5.12 `Zone`, `Roads`, `Pad`, `Phone`, `Gang`, `Garage`

Six world classes that are not entities: zones, road nodes, pad, phone, gangs and garages. These are
the ones missions use to know where the player is, move the AI around the city or open a garage door.
Almost all of them are global or game tables, so a change affects the whole save game and not just
your scene; check the state before touching them.

- **`Zone`**: the boundaries and names of the map zones. `Zone.At(pos)` and `Zone.NameAt(pos)` use
  `ZoneKey` (`info.zon`); the zone opcodes (`IsInZone`, `IsPlayerInZone`) use `NavZoneKey`
  (`navig.zon`). **Do not mix them**: a `ZoneKey` in `IS_PLAYER_IN_ZONE` ends in an AV (`0x004DD75A`).
  `Zone.SetCivilianCarInfo(...)` is the civilian car table per zone.
  The `ZoneInfo` from `At` includes `CarDensity` and `PedDensity` (the day or night slot, depending
  on the time) and `PedGroup`, the `pedgrp.dat` group the zone uses; `Zone.PedGroupAt(pos)` returns
  it without building the snapshot. `CPopulation::ms_pPedGroups` has no verified address, so to
  change which skins spawn use `Zone.SetGroup(NavZoneKey, DayOrNight, pedGroup)`, which is the game
  opcode, not a private copy.
  **Audio zones (E7):** `Zone.AudioZoneAt(pos)`, `AudioZoneNameAt(pos)`, `AudioZoneIndexAt(pos)`,
  `AudioZoneByIndex(index)` and `AudioZoneCount` resolve `CTheZones::FindAudioZone` (`0x4DC370`)
  and `AudioZoneArray` (`0x9787B8`); `ZoneAudioInfo` is a snapshot of the navigation zone pointed
  to, not a live pointer.
- **`Roads`**: the traffic and pedestrian node network. `GetClosestCarNode`,
  `GetClosestCarNodeWithHeading`, `GetClosestPedNode`, `GetNthClosestCarNode`,
  `GetClosestStraightRoad`, `SwitchOn`/`SwitchOff`, `SwitchPedOn`/`SwitchPedOff`,
  `IsAreaOnScreen`, `AddRoutePoint`, `RemoveRoute`... It answers "where is the nearest road and
  which way does it go?", which is what an AI needs in order to drive.
- **`Pad`**: the state of the pad and the analogue axes. `GetControllerMode()`,
  `GetPositionOfAnalogueSticks(...)`, `IsInCarFireButtonPressed()`, `SetDrunkInputDelay(PadId, ms)`.
  For specific keys use `Game.Input` (`IsKeyDown` / `IsKeyJustPressed`); this class is for reading
  the pad the way the game reads it.
- **`Phone`**: a mission's public phone. `Phone.Grab(pos)` and `phone.TurnOn()/TurnOff()`;
  the booth ring is an 1880 ms phase of `CPhoneInfo::Update`, not the reuse of the handle
  (see [`gameplay-implementacion.md`](gameplay-implementacion.md) §5.22).
- **`Gang`**: the global tables of each gang. `Gang.SetPedModels`, `SetCarModel`, `SetWeapons`,
  `SetAttackPlayerWithCops`... They change which peds and cars the traffic spawns; for a normal
  mission it is not needed and the change stays until you restore it.
- **`Garage`**: a garage door with its type and its camera. `Garage.Create(...)` cannot be deleted
  in VC; it is opened/closed and its type is changed with the existing methods. Curated:
  `NoSpecialCameraForThisGarage()`. If the scene ends, close the door before leaving.

### 5.13 `Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`, `Debugger`

Five classes for scenes and debugging: full cutscenes, animated objects inside a cutscene, object
paths, card decks and the line debugger. A cutscene blocks the player's control and has its own cycle
(`Load`, `Start`, `HasFinished`, `Clear`), so it is chained with `Wait` and always cleaned up when
done. `ObjectPath` is still in `Generated` status: a route recorded by a mission is missing to
validate it in game.

- **`Cutscene`**: a cutscene from `cuts.img`. `Load(name)` (`0390`), `Start()` (`0391`),
  `HasFinished()` (`0392`), `GetTime()` (`0393`), `WasSkipped()` (`0394`), `Clear()` (`0395`),
  `SetOffset(x, y, z)`, `LoadUncompressedAnim(name)`, `SetAnimToLoop(name)`, `DisableShadows()`,
  `CreateDustEffectForHeli(...)`. `Load`/`Start` are **Verified** in game. Load before starting and
  call `Clear` when done, even if the player skips it.
- **`CutsceneObject`**: an object that only exists inside a cutscene.
  `Create(Model)`, `SetAnim(name)`, `AttachToBone(CutsceneObject, Bone)`, `AttachToVehicle(Car)`.
  The curated wrapper `AttachToComponent` validates the component name and throws `GameplayException`
  with the real list (the opcode crashes if the name does not exist). Bone names are those of the
  `.dff`, not those of the `.ifp`.
- **`ObjectPath`**: a predefined path for moving an object. `Initialise(pathId, width)`,
  `Start(MapObject)`, `SetPosition(float)`, `SetSpeed(float)`, `Clear()`. It is still `Generated`:
  a route recorded by a mission is missing. Do not use it as a substitute for a `Ped` task.
- **`CardDecks`**: a mission's card deck. `Shuffle(type)`, `FetchNextCard()`.
  It returns the next card and advances the deck; there is no way to rewind, so store the state if
  the scene can repeat.
- **`Debugger`**: the game's line debugger. `Enable()`, `Disable()`, `Line(f1..f6)`;
  **Verified** in game. It is used to draw lines and check positions; remove it in production.

### 5.14 `Restart`, `Mission`, `TaxiShortcut`, `KillFrenzy`, `StuckCarCheck`, `CarGenerator`

Six classes for setting up a mission's flow: respawn points, the mission state, taxi shortcuts,
frenzies, stuck car warnings and vehicle generators. They are static or global, not entities that are
created and deleted, and many follow the save game cycle. Use them when your script needs the game to
react (die, fail, respawn), not to move objects.

- **`Restart`**: the respawn points and the override for the next one. `AddHospital(x, y, z, heading)`,
  `AddPolice(...)`, `OverrideNext(...)`; curated `Restart.CancelOverride()`. It changes where the
  player respawns after dying or being busted; if you do not cancel it, the override stays active.
- **`Mission`**: the internal mission state. `LoadAndLaunchInternal(index)`; curated `Finish`,
  `Fail`. It marks the result so that the game shows "mission passed" or "failed" and updates
  progress; do not call it twice for the same ending. **Readable state (10.6).** `IsActive` calls the
  native `CTheScripts::IsPlayerOnAMission` (0x44FE30), the same check the engine runs; `Name` returns
  the name of the active mission thread or empty (VC stores no names in `main.scm`: its table only
  has offsets and `CRunningScript::Init` writes `"noname"`); `Start(index)` is the alias of
  `LoadAndLaunch` and `End()` the alias of `Finish`; `SetObjective(text)`/`ClearObjective()` are the
  `Text` help box (HUD), not an engine field. `MISSION_HAS_FINISHED` only runs when the calling
  thread has `m_bIsMissionScript`, so from a plugin `Finish`/`End` is a no-op.
- **`TaxiShortcut`**: a mission's taxi ride. `SetUpTaxi(...)`, `SetPickupPoint(...)`,
  `SetDropoffPointForMission(...)`, `ClearTaxi()`. It defines the two points and clears the taxi when
  the ride ends; without `ClearTaxi` the passenger may be left waiting.
- **`KillFrenzy`**: the kill frenzy. `Start(GxtKey, WeaponType, ms, targets, Model x4, beta)`,
  `ReadStatus()`. It starts the counter and returns whether it is still active or has finished; the
  time is in milliseconds and the models are the four target types.
- **`StuckCarCheck`**: the stuck car warning. `Add(Car, distance, ms)`, `IsCarStuck(Car)`,
  `Remove(Car)`. It registers a car with its radius and its time; query `IsCarStuck` and remove the
  registration with `Remove` when the scene ends.
- **`CarGenerator`**: a map vehicle spawn point. `Create(...)` (12 arguments),
  `Switch(int)`; curated `CarGenerator.Exists`. It does not create the car instantly: the game
  spawns it when the player gets close, so do not count on it in the same frame.
  **Listing the table (10.5).** `CarGenerator.Count` reads
  `CTheCarGenerators::NumOfCarGenerators` (0x975360), `At(index)`, `TryGet`, `All()` and
  `ForEach(CarGeneratorVisitor)` walk the global array (index = handle) and `Model`, `Position` and
  `IsEnabled` describe one. A negative model means "choose a car from the zone" and `Model` returns
  an invalid one. VC has no command to delete a generator: create it once and switch it off with
  `Switch(0)`.

### 5.15 Special vehicles: `Boat`, `Heli`, `Plane`, `Tank`, `Rc`

These classes have no generated wrappers: their commands are **curated** on top of `Car`, because the
vehicle already exists and only the task changes. They are used when the script needs a boat to dock,
a helicopter to fly over a point or a tank to detonate whatever it drives over. The entity is still a
`Car`: these classes only send it a subtype-specific order, so check the model first and do not use
them with a normal car.

- **`Boat`**: `Goto(Car, CVector)`, `Stop(Car)`, `Anchor(Car, bool)`, `SetCruiseSpeed(Car, float)`.
  It only makes sense with a boat model; `Anchor` leaves it still in the water.
- **`Heli`**: `GotoCoords(Car, CVector, speed)`, `SetOrientation(Car, degrees)`,
  `ClearOrientation(Car)`, `SetStabiliser(Car, bool)`, `FireHunterGun(Car)`,
  `MakeComeCrashingDown(Car)`. `FireHunterGun` only fires if the model has a cannon.
- **`Plane`**: `GotoCoords(Car, CVector, speed)`. The plane flies towards the point; it is not a
  driving task and it does not respect traffic lights or cars.
- **`Tank`**: `SetDetonateCars(Car, bool)`. Enables the tank to explode the vehicles it crushes.
- **`Rc`**: `GiveCar(CVector, heading)`, `GiveModel(Model, CVector, heading)`, `RemoveBuggy()`,
  `BlowUpBuggy()`, `SetDetonate(bool)`, `SetDetonateOnContact(bool)`. The RC is controlled separately;
  if you do not remove it with `RemoveBuggy`, it stays in the world when the scene ends.

### 5.16 The `main.scm` globals: `ScriptGlobals`

The script globals (`$n`) are a fixed array inside `CTheScripts::ScriptSpace`: `$n` lives at offset
`n * 4`, the first valid one is `$2` and the size (the last one that fits) is declared by the
`main.scm` in its header. The game stores that whole space in the save game, so a variable here
persists when saving and loading without its own files.

`ScriptGlobals` is the easy, validated access:

```csharp
int stage = ScriptGlobals.GetInt(300);       // $300
ScriptGlobals.SetInt(300, stage + 1);
float f = ScriptGlobals.GetFloat(301);       // the same slot as a float
ScriptGlobals.SetFloat(301, 1.5f);

int last = ScriptGlobals.LastSlot;           // $8583 with the original main.scm, $12800 with 51,204
bool ok = ScriptGlobals.IsValidSlot(300);    // does not allow writing outside the space
```

- `GetInt`/`SetInt`/`GetFloat`/`SetFloat` throw `GameplayException` if there is no save game or if
  the slot falls outside the variable space (writing outside overwrites the script bytecode).
  `TryGetInt`/`TrySetInt`/`TryGetFloat`/`TrySetFloat` return `false` instead of throwing.
- `VariableSpace` is the size in bytes read from the header; `LastSlot` the last valid global
  (capped at `$16383`, the maximum of the SCM's 16-bit argument).
- `IsSafeSlot(slot)` says whether the slot is above the original `main.scm`'s space
  (`$8584` onwards): the area the original script cannot reference and the recommended one for a
  mod. It does not guarantee that a custom `main.scm` does not use it.

**Named (CLEO Redux's `SCM.bind` style).** `Claim` claims a slot and `Bind` returns a named set. The
registry is per process: if another GTABridge plugin has already claimed the slot, `Claim`/`Add`
throw with the owner's name instead of letting them overwrite each other silently.

```csharp
private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMision")
    .Add("stage", 300)
    .Add("flag_a", 301);

protected override IEnumerator Main()
{
    yield return Wait.Until(() => Game.IsPlaying);

    Vars["stage"].Value = 2;          // $300
    int stage = Vars["stage"].Value;
    Vars["flag_a"].FloatValue = 1.5f; // $301 as a float
}
```

`Claim(owner, name, slot)` returns a loose `ScriptVariable` for a single variable.
`ScriptVariable.Value`/`FloatValue` read and write with the same validation.

**What "claiming" means (and what it does not).** The slot always exists already; claiming it does
not create it. GTABridge's registry prevents collisions between plugins, but it does not know the
game script's variables. For a new mod variable: use a slot above `$8583` (`IsSafeSlot`), or declare
the `$n` in the `main.scm` if you control its source. `$300-$303` in a normal `main.scm` belong to the
game. If you need a mark that survives the save game and tells yours apart from someone else's
variable, store a **mark** in the top 24 bits and the value in the low byte (for example
`0x47564200 | value`): if the slot holds anything else, it belongs to the game or another mod and
you must not write it.

Each slot stores an `int` (4 bytes). `GetFloat`/`FloatValue` read those same 4 bytes as IEEE 754; the
game does not distinguish types, just like `$var` and `$var@` in Sanny.

### 5.17 `UiWindow<TForm>` — a WinForms window over the game

An external window (like the console, but a form designed in Visual Studio) for menus, maps and
inventories. The mod designs a normal `Form` (`MainForm.cs` + `MainForm.Designer.cs`) and the SDK
does the rest: the STA thread, `WS_EX_NOACTIVATE` so a click never takes the focus from the game,
the position anchored to the game's client area, `UiMode` (cursor visible, look gated), the player
control and the restore on every exit path (death, arrest, load, back to the frontend).

```csharp
public sealed class Plugin : VCPlugin, IPlugin
{
    public void OnTick()
    {
        UiWindow<MainForm>.Toggle(Keys.NumPad7);            // NUM7 opens and closes it
        UiWindow<MainForm>.Update();                        // queue, closes and position

        if (UiWindow<MainForm>.IsOpen)
        {
            // Typed data in a single object: no methods with huge signatures.
            UiWindow<MainForm>.Channel<Snapshot>().Send(
                new Snapshot(Player.Local.Health, Game.PlayerInfo.Money));
        }
    }

    public void Shutdown() { UiWindow<MainForm>.Shutdown(); }
}

// MainForm.cs, designed in Visual Studio: it subscribes once and receives on its own thread.
public MainForm()
{
    InitializeComponent();
    UiWindow<MainForm>.Channel<Snapshot>().Received += s =>
    {
        healthLabel.Text = s.Health.ToString("0");
        moneyLabel.Text = s.Money.ToString();
    };
}

private void money_Click(object sender, EventArgs e)
{
    // Runs on the game thread and gives the result back to the window.
    int money = UiWindow<MainForm>.InvokeInGame(() =>
    {
        Game.PlayerInfo.Money += 1000;
        return Game.PlayerInfo.Money;
    });
    moneyLabel.Text = money.ToString();
}
```

- `Update()` must be called every frame from `OnTick` (inside the wait loop of a `Script`); it is
  the one that **runs the queue**: without `Update()`, `RunInGame`/`InvokeInGame` never run,
  `RequestClose()` never closes, and the close on death, load or frontend never happens. It does
  not open or close the window: for the key there is `Toggle(Keys)` (or `Tick(Keys)`, which does
  both) and, to choose the moment yourself, `Toggle()`, `Open()` and `Close()`. `Tick()` is the old
  name of `Update()`.
- `Open`/`Close`/`Toggle`/`IsOpen`/`RequestClose` and `Shutdown` control it programmatically.
- `Margin` and `Corner` (`UiCorner`) place it. `Corner` accepts `TopLeft`, `TopRight`,
  `BottomLeft`, `BottomRight`, `TopCenter`, `BottomCenter` and `Center`; `Margin` separates it
  from the border and `Offset` shifts the chosen corner. To center it:
  `UiWindow<MainForm>.Corner = UiCorner.Center;`. `Position` sets an exact point in client pixels
  (it wins over the corner, the margin and `Offset`). Either way it follows the game window when
  it moves.
- `ClickThrough = true` turns it into a HUD: layered and transparent to the mouse, so every click
  goes to the game; no `UiMode` and no player control (its buttons are unreachable).
- `FreezePlayer` (true by default) takes the input away while the window is open: no WASD, no
  jumping, no shooting and no camera. It uses the pad mask (`CPad.SetDisablePlayerControls`, the same
  `CPad.DisablePlayerControls` the game checks in every `Get*`), so the ped stays **still but
  damageable**: it can still be shot, run over or killed with the window open. That is what a debug
  menu wants and it does not break a mission you open it in. Closing only clears this window's bit,
  never the one a mission set with its own `SET_PLAYER_CONTROL 0`.
- `ProtectPlayer` (false by default) adds invulnerability: `SET_PLAYER_CONTROL 0` →
  `CPlayerInfo::MakePlayerSafe(true)`, which makes the ped bullet/fire/explosion/collision/melee
  proof and `m_bCanBeDamaged = false`, so `ExplodeHead` (1000 sniper damage) or zero health does not
  start the death until the window closes. It also stops the law enforcers and extinguishes fires
  and projectiles around the player. For a real pause screen, not for a menu that has to kill: with
  it on the menu must close first or give the control back for the hit. It implies the input freeze.
- `KeepOpenOnDeath` (false by default): on death or arrest the window **does not close**; it stays
  over the Wasted/Busted screen and, when the player respawns, `Update()` takes the cursor and
  freezes the input again (a `re-armed after death` line in the log). A save load or a return to the
  frontend still closes it. With the defaults the player can die with the menu open, so a debug menu
  that kills needs nothing else.
  The same holds for any game opcode: `Post` runs on the window thread; use
  `RunInGame`/`InvokeInGame`.
- **Transparent background.** A top-level form cannot take `BackColor = Color.Transparent`; the
  transparent background is a `TransparencyKey` equal to the form's `BackColor` (a color-keyed
  layered window). Set the pair in the property grid or, in the GTABridge Designer, with
  **Window > Transparent background**, which also paints the checkerboard on the canvas. Every
  control that paints that same color is part of the background too; a card or a panel with its own
  surface stays opaque.
- `BackgroundOpacity` (0 by default) is the background-only counterpart of the form's `Opacity`:
  above zero the helper puts a translucent window of `BackgroundColor` (black by default) behind the
  form, so the game shows through the background dimmed while the controls keep their own opacity.
  It is a second topmost, click-through window with `WS_EX_NOACTIVATE`, so the mouse and the game
  keep working, and it follows the form when it moves. The form background has to be transparent
  for the veil to be seen; without a `TransparencyKey` the helper keys out the form's `BackColor`.
- It hides itself when the game window is minimized, not visible, out of focus or showing the pause
  menu, and comes back in the same place; the window thread checks the game window itself, so it
  also works when the game stops ticking while minimized.
- `Channel<T>(name?)` is the typed game → window channel: `Send` from `OnTick`, `Received` on the
  window thread, and `Last` to paint a fresh open. Values sent before subscribing are delivered
  once it does; while the window is closed they are discarded.
- `InvokeInGame`/`TryInvokeInGame` run on the game thread and return the result (or rethrow the
  exception there); called from the game thread itself they run inline.
- `Post` (game to window) and `RunInGame` (window to game) are still there for one-off actions. A
  delegate created on the game thread must carry values, not game handles.
- Not visible over exclusive fullscreen, exactly like the console.

A complete example is in `examples/UiMenu/`: the form (`UI/MenuForm.cs` + `UI/MenuForm.Designer.cs`)
is designed in Visual Studio and the plugin is three calls.

The designer is **optional**: a `Form` is a class that adds its controls in the constructor, and the
designer only generates that code. It can also be written by hand, in a single `MenuForm.cs` with no
`.Designer.cs`, in any text editor; `examples/UiMenu.Preview` opens it outside the game to test tabs
and clicks without loading a save.

### 5.18 `Population` - the ambient population

`GTABridge.Gameplay.Population` controls the peds the game generates without creating or touching a
particular `Ped`. It is the missing piece for a zombie mod or an empty city: `Ped.All()` and
`Ped.InSphere` tell you who is there, `Population` decides who shows up.

| Member | What it does |
|---|---|
| `Density` | Density multiplier (0..3; 1 = normal). 0 stops generation but does not remove the peds already in the world. |
| `MaxPeds` | Cap for ambient peds (0..140, 25 by default). It is **sticky**: loading a save does not reset it. |
| `MaxPedsInterior` | Cap inside interiors (40 by default). |
| `ForcedType` | `PedType?` forced on new peds (`null` = normal mix). It is applied at spawn **with the type's skin**: gangs, `Criminal` and `Prostitute` use the models `data/default.ide` declares for them. Civilians and `Gang 8`/`Gang 9` keep the zone one. Rejects `Cop`, `Emergency` and `Fireman` (see below). |
| `ForcedTypeModels` | Models the forced type spawns with (read from `default.ide`). Empty when the type keeps the zone skin. |
| `ModelOverride` | `Model?` forced on new peds: every one spawns with that skin. `Model.Male01` turns the city into persistent zombies. Ped models only, and only if the model is loaded; it also replaces model 0 (PLAYER1), which the zone table can hand out and used to spawn a clone of the player. It wins over the `ForcedType` skin. |
| `Spawning` | `false` installs a detour on `CPopulation::AddToPopulation` (0x53BA80): no on-foot ped is generated. The ones already there stay until `ClearAmbient()`. |
| `Stats()` | One pool scan: `Total`, `Ambient`, `Mission`, `Other`, `Players`, `CivMale`, `CivFemale`, `Cops`, `Gangs`, `Emergency`, `Special`, `OtherType`. |
| `Ambient()` / `AmbientCount` | Snapshot and number of ambient peds (including the ones inside vehicles). |
| `ClearAmbient()` / `ClearAmbient(center, radius)` | Removes on-foot ambient peds with `CPopulation::RemovePed` (0x53B160), corpses included. It never touches the player, mission peds or peds inside a vehicle. |
| `ApplyPersistent()` | Applies the settings and subscribes once to `InitGame`, `RestartGame` and `MissionEnd`: the game resets density and the forced type on a load and at the end of a mission. |
| `Reset()` | Back to 1 / 25 / 40 / no forced type and turns `Spawning` on. |
| `PedSpawning` | Pre-spawn event (`PedSpawn`: `Type`, `Model`, `Position`). It runs on the game thread after `ForcedType`/`ModelOverride`; the handler can change type and skin, and both are validated before `AddPed`. |
| `PedSpawned` | Post event: the real `Ped` (handle, type, model). The origin may still be the engine default (`AddToPopulation` marks it after `AddPed`), so check `IsAmbient` on a later tick. It is what a zombie mod uses to order the attack. |
| `PedRemoved` | Event on `CPopulation::RemovePed` (0x53B160) before the removal: the `Ped` can still be read. It fires from `ClearAmbient()` and for the peds the engine streams out. |

**`ForcedType` and `ModelOverride` are applied at spawn.** Both are applied inside
`CPopulation::AddPed` (0x53B600) and only while `CPopulation::AddToPopulation` runs, so they do not
touch script-created peds (`CREATE_CHAR`) and do not use the engine's
`CPopulation.AllRandomPedsThisType`. `ForcedType` changes the ped **class and skin**: each type uses
the models `data/default.ide` declares for it (`CBa`/`CBb` for `Gang1`, `HNa`/`HNb` for `Gang2`,
..., `BMYCR`/`WMYCR`/`WMYPI` for `Criminal`, `HFYPR`/`BFYPR`/`WFYPR` for `Prostitute`), which the
setter keeps loaded with `KeepLoaded` and the detour alternates so a gang with two models mixes
both. That fills the street with that type instead of ordinary pedestrians. The civilians,
`Gang 8` and `Gang 9` have no model in `default.ide`: they change the class and keep the zone
skin. The type skin can be replaced with `ModelOverride`, which always wins. Gangs spawn as
singles again instead of "nothing spawns". The hook also turns the three types that crash the
engine (`Cop`, `Emergency`, `Fireman`) into a civilian and replaces model 0 (PLAYER1) with a
loaded civilian, which is what produced clones of the player. For specific cops or medics use
`Ped.Create` or `Ped.SetModel` with the model loaded.

**Zombies.** Changing the model is `Ped.SetModel`; making them attack is `Ped.KillPlayer`, and new
spawns become zombies with `Population.ModelOverride` plus `Population.PedSpawned`. The skin must be
loaded, and keeping it with `KeepLoaded` avoids a failed swap between spawns. The event runs inside
`AddPed`, so the attack is queued and done on the next tick:

```csharp
Streaming.KeepLoaded(Model.Male01);
yield return Streaming.LoadModel(Model.Male01);

Population.MaxPeds = 40;
Population.ModelOverride = Model.Male01;   // new spawns are zombies too
Population.ApplyPersistent();

foreach (Ped ped in Ped.InSphere(Player.Local.Position, 60f))
{
    if (!ped.IsAmbient || ped.IsInCar) continue;
    ped.SetModel(Model.Male01);   // releases the weapon it was holding
    ped.KillPlayer();
}

var pending = new Queue<int>();
Population.PedSpawned += ped => { if (ped.Exists) pending.Enqueue(ped.Handle); };

while (true)
{
    while (pending.Count > 0)
    {
        Ped ped;
        if (Ped.TryFromHandle(pending.Dequeue(), out ped) && ped.Exists &&
            !ped.IsInCar && !ped.IsDead && ped.Model.Id == Model.Male01.Id)
        {
            ped.KillPlayer();
        }
    }

    yield return Wait.Frames(1);
}
```

**Spawn events.** `PedSpawning` lets you rewrite the type and skin before the ped exists
(`PedSpawn.Model` must be loaded and `PedSpawn.Type` must be one of the types `ForcedType` accepts;
anything else is ignored and logged). There is no cancellation: the population code uses the pointer
`AddPed` returns, so a `null` would crash; use `Spawning = false` to stop the spawns. `PedRemoved`
reports the ped before it disappears (the handle becomes stale as soon as the event returns), so do
not keep it.

**Empty city.** `Spawning = false` cuts `AddToPopulation`; `ClearAmbient()` cleans the street. The log
leaves evidence: `Population: spawns suspended (Spawning = false)`, a
`Population: AddToPopulation suppressed N times` line every 3000 calls (about one every 50 s at
60 fps) and `Population: spawns resumed` when it comes back. Traffic drivers and passengers are
created by `CCarCtrl` through `AddPedInCar` and do not go through that hook, so they leave with the
car; for a truly empty city use `World.SetCarDensity(0)` and `Car` yourself.

```csharp
Population.Spawning = false;
Population.ClearAmbient();
Population.ApplyPersistent();   // still empty after loading a save
```

`Density = 0` is the soft alternative (police spawns from the wanted level still happen), and
`MaxPeds = 0` is the sticky cap. `Population` does not create peds: for one specific ped use
`Ped.Create`.

### 5.19 `Entity` and world queries

`Entity` is the common shape of a ped, a car or an object when the mod does not care which one it
is. It stores `Kind` (`Ped`, `Car`, `Object`) plus the handle and every property dispatches to the
matching wrapper, so there is no duplicated native code:

```csharp
Entity entity = Entity.FromPed(ped);
if (entity.Exists)
{
    entity.Position = spawn;
    entity.Heading = 90f;    // degrees, like the rest of the layer
    entity.Delete();
}
```

| Member | What it does |
|---|---|
| `Kind` / `Handle` / `IsValid` | Family, SCM handle and whether the value is bound (a `default` is not). |
| `Exists` | Re-reads the pool; a stale handle does not crash. |
| `Position` / `Heading` | Get/set; `Heading` in **degrees** (Sanny convention). |
| `Model` | Read-only; to change the skin, `entity.AsPed().Model = ...`. |
| `IsOnScreen` | Camera, through the opcode of the type. |
| `Delete()` | Deletes with the opcode of the type; a stale handle is a no-op. |
| `AsPed()` / `AsCar()` / `AsObject()` | The concrete wrapper; a kind mismatch throws a `GameplayException` with the fix. |
| `FromPed` / `FromCar` / `FromObject` | Builds the entity; a `default` wrapper gives an invalid entity (no memory is touched). |

The queries are split between the type and `World`, with the same semantics:

| Call | Result |
|---|---|
| `World.TryGetPed/Car/Object(handle, out ...)` | The wrapper, or `false` when the handle is stale. |
| `World.TryGetEntity(handle, out Entity)` | Tries ped, car and object (the handles are separate spaces). `TryGetEntity(handle, kind, out ...)` when the family is known. |
| `World.Count(EntityKind)` / `World.Count<Ped>()` | Live entities of one family; `Count<T>` rejects any other type with the fix. |
| `World.PedsInSphere` / `CarsInSphere` / `ObjectsInSphere` | Shorthands for `Ped.InSphere`, `Car.InSphere` and `MapObject.InSphere`. |
| `World.NearestPed/Car/Object(pos, maxDistance, predicate)` | The closest one; scans with `ForEach` (no array). |
| `Ped.All/ForEach/InSphere`, `Car.All/ForEach/InSphere`, `MapObject.All/ForEach/InSphere` | Snapshot (allocates an array), per-entity allocation-free scan and sphere. |

`All()` and `InSphere()` allocate one array per call: use them in a command or an event, not every
frame. `ForEach` takes a visitor (`PedVisitor`, `CarVisitor`, `MapObjectVisitor`) that returns
`false` to stop. `Nearest*` allocates only the condition delegate (or none when `null`).
`Car.InSphere` skips health-0 cars by default (`skipWrecked`), like `World.RandomCarInSphere`.

### 5.20 `Combat`, `Crosshair`, `Bullet` and `Projectile`

These four types are the generic combat surface added in 11.4; they include no car-turret
mechanic (the 11.5 `CarTurretProbe` experiment lives outside the SDK). `Combat` fires the weapon
the ped already holds and returns the native result: `true` when the shot actually fired.

```csharp
Player.Local.SetProtected(true);                       // keep test shots harmless
Ped ped = Player.Local.Ped;
Player.Local.GiveWeapon(WeaponType.Mp5, 500);
Player.Local.SetCurrentWeapon(WeaponType.Mp5);
// The weapon opcode updates the active slot on the next frame.
bool fired = Combat.Fire(ped);

// In a car: left or right side of the drive-by shot.
Player.Local.WarpIntoCar(car);
Player.Local.SetCanDoDriveBy(true);
bool driveBy = Combat.FireFromCar(ped, false, true);

// Engine crosshair on a target.
Crosshair.Show(targetPosition, new CRGBA(255, 96, 32, 220), 1.5f);
Crosshair.Clear();

// Bullets and projectiles: live views of the native tables.
int bullets = Bullet.Count;
int rockets = Projectile.Count;
bool launched = Projectile.Spawn(Entity.FromPed(ped), WeaponType.Rocket, position, 1f);
Projectile.RemoveAll();
```

| `Combat` member | What it does |
|---|---|
| `Fire(Ped)` | `CWeapon::Fire` (0x5D45E0) with the muzzle computed by the engine; dispatches by weapon type (instant hit, shotgun, projectile, area effect, melee). |
| `Fire(Ped, CVector)` | Same from an explicit source position; rejects NaN/infinity. |
| `FireFromCar(Ped, lookLeft = false, lookRight = false)` | `CWeapon::FireFromCar` (0x5D44E0): drive-by shot from the vehicle the ped is sitting in. |

All three validate the game thread, `Exists`, the active slot, a usable weapon and (for
`FireFromCar`) that the ped is inside a valid vehicle; otherwise a `GameplayException` with the
fix. `GiveWeapon`/`SetCurrentWeapon` do not update the active slot until the next frame: wait a
`yield return Wait.Frames(1)`. `CWeapon.FireProjectile` (0x5CCF90) only launches for the
**player** while the active camera is in an aiming mode (`Camera.Mode = CameraMode.RocketLauncher`,
`Sniper`, `M16FirstPerson` or the runabout variants); with the normal camera it returns `false`
without spawning a projectile.

| `Crosshair` member | What it does |
|---|---|
| `Show(CVector, CRGBA, float size = 1f)` / `Show(CVector, float size = 1f)` | Marks a world position with `CWeaponEffects::MarkTarget` (0x5D5060); stores the colour first because the binary ignores the colour arguments. `size` must be finite and > 0. |
| `Clear()` | Hides the marker (`CWeaponEffects::ClearCrossHair`). |
| `Visible`, `Position`, `Color`, `Size`, `Rotation` | Get/set of the global `gCrossHair` marker (0x9786EC). `Size` rejects invalid values. |

| `Bullet` (100 slots) and `Projectile` (32 slots) member | What it does |
|---|---|
| `Exists`, `Index` | Live slot view in the current world; a `default` or a slot from before a save load does not exist. |
| `Bullet.Weapon` / `Position` / `Velocity` / `Damage` / `DestroyTime` / `Creator` | Bullet read-back; `Creator` resolves the pointer through the ped, vehicle or object pool and returns `Entity`. |
| `Projectile.Weapon` / `Position` / `Timer` / `Source` | Projectile read-back; `Source` resolves like `Creator` (it may be a car). |
| `Count`, `All()`, `ForEach(visitor)`, `At(index)`, `TryGetAt(index, out ...)` | Table scan; `ForEach` allocates no per-entry object and stops when the visitor returns `false`; `All()` allocates an array. |
| `Bullet.Spawn(Entity creator, WeaponType weapon, CVector pos, CVector velocity)` | Adds a bullet through `CBulletInfo::AddBullet` (0x5C47C0); weapon 1..36 and finite coordinates. Returns `false` when the table is full. |
| `Projectile.Spawn(Entity source, WeaponType weapon, CVector pos, float power)` | Launches through `CProjectileInfo::AddProjectile` (0x5C7250); only `Grenade`, `DetonatorGrenade`, `Teargas`, `Molotov` or `Rocket`, and finite `power` >= 0. |
| `Projectile.RemoveAll()` / `RemoveDetonators()` | Clears every projectile or only the detonator ones. |

`Bullet.Spawn` and `Projectile.Spawn` accept any live `Entity` (`Entity.FromPed`,
`Entity.FromCar`, `Entity.FromObject`), so a mod can launch a rocket with a car as its source
without a new API. Argument errors throw `GameplayException` with a fix before touching the game.

## 6. Moving from Sanny/CLEO to this layer

| In Sanny | Here |
|---|---|
| `waitt 1000` | `yield return Wait.Ms(1000);` |
| `jump @label` / `jump_if_false` | `if` / `while` / `for` |
| `gosub @sub` | a normal method or a nested `IEnumerator` |
| `$GLOBAL` / `0@` | a C# field or local variable |
| `$PLAYER_CHAR` | `Player.Local.Ped` |
| `#MALE01` / `#INFERNUS` | `Model.Male01` / `Model.Infernus` |
| `009A: create_char` | `Ped.Create(...)` (requests the model first) |
| `00A5: create_car` | `Car.Create(...)` (picks the correct subclass) |
| `01B2: give_weapon_to_char` | `ped.GiveWeapon(WeaponType.M4, 60)` |
| `0187: add_blip_for_char` | `Blip.AddForPed(ped, BlipColor.Yellow)` |
| `0164: remove_blip` | `blip.Remove()` |
| `009B/00A6: delete_*` | `ped.Delete()` / `car.Delete()` |
| `01C2/01C3` | `MarkAsNoLongerNeeded()` or `MissionScope` |
| `00BB: print` | `Text.Print(GxtKey.M_PASS, 5000)` |
| `03E5: print_help` | `Text.PrintHelp(...)` |
| `020C: add_explosion` | `World.Explosion(pos, ExplosionType.Rocket)` |
| Opcode without a wrapper | `Native.Call("NAME", args...)` |

The complete translation guide, with the same script in both languages, is at
[`guia-migracion`](https://ete-okkk.github.io/GTABridge/#/guia-migracion) (or
`docs/web/content/guia-migracion.js`).

## 7. `Native`: the escape hatch for whatever is missing

```csharp
Native.Call("SET_PLAYER_HEALTH", 0, 100);              // action
bool muerto = Native.Check("IS_CHAR_DEAD", ped.Handle); // condition
NativeResult r = Native.Run("GET_CHAR_COORDINATES", ped.Handle);
float x = r.GetFloat(0);
```

`Native.Call` rejects conditions, jumps and commands marked as unsupported; `Native.Check` only
accepts conditions. The names are Sanny's (`docs/comandos-vc.md`).

## 8. Status: `Generated`, `Ported`, `Verified`

- **`Generated`**: only the generator wrapper. It has a signature and an opcode, but it may not have
  been exercised in game.
- **`Ported`**: it is covered by a hand-reviewed curated member (more convenient signature,
  validations).
- **`Verified`**: it has been exercised **in game** and there is a log that proves it
  (`tools/CommandGen/spec/verified.json`, 90 entries).

"It compiles" does not count. If a command appears as `Generated` and you use it, test it in game and
add the evidence; the generator does not mark anything by itself.

**Description coverage.** The **637** generated wrappers have their own description in
`tools/CommandGen/data/descriptions.json` (a summary of three or four sentences, parameters and
return), including the `LOCATE_*`/`IS_*IN_AREA*` variants and the `SET_*OBJ_*` tasks. The generator
emits those texts as XML (IntelliSense and API reference) and validates that the key exists in the
catalogue and that each `<param>` corresponds to a real argument: a typo breaks `--generate`, it does
not publish false documentation. Commands without `Verified` still keep their opcode in
[`comandos-vc.md`](comandos-vc.md).

## 9. Out of scope (on purpose)

| Sanny class | Commands | Reason |
|---|---:|---|
| `Credits` | 3 | Plays the credits and leaves the script blocked. |
| `Math` | 15 | They are macros over script variables (`ABS_VAR_INT`...): a C# `out` does not reproduce their semantics. |

Commands without a class (608) are control flow, variables, comparisons and maths: in C# they are
written with the language, not with opcodes.

## 10. Mistakes that have already cost a crash

- **Model not loaded**: `Create` throws `GameplayException.ModelNotLoaded`; do not ignore it with an
  empty `catch`. Request the model and wait.
- **`ZoneKey` in a zone opcode**: AV at `0x004DD75A`. Use `NavZoneKey` for `IsInZone`.
- **Calling from another thread**: `Scripting` and the opcodes share static buffers; outside the game
  thread it is a crash or silent corruption.
- **Dead handle**: storing a `Ped` across frames and using it after the game recycles it.
  Check `Exists`.
- **Forgotten blip**: it stays on the radar forever. `Remove()` or `MissionScope`.
- **`dev.ps1` closes the game without asking** when you save: save the game before changing code.
- **`UiMode` not closed**: the camera stays locked and the cursor is visible. Use `using` or let
  `MissionScope` close it.

---

**Next read:** [`fachada-game`](fachada-game.md) (the `Game` layer for plugins),
[`guia-migracion`](https://ete-okkk.github.io/GTABridge/#/guia-migracion),
[`comandos-vc`](comandos-vc.md) (full catalogue) and
[`gameplay-implementacion`](gameplay-implementacion.md) (log and evidence).
