# TASKS - GTABridge backlog

> Single backlog for the work that is still open. Closed phases and their detail live in
> [`CHANGELOG.md`](CHANGELOG.md), [`PLAN.md`](PLAN.md) and the documents linked from each summary;
> this file keeps only the current state, the missing work and the decisions that must not be
> reopened.
>
> **Priority:** **P0** blocks a closure, **P1** is the next milestone, **P2** is planned work,
> **P3** is maintenance/publication and **P4** is optional or a refactor.
>
> **Closure rule:** a milestone is not closed because it compiles or because the unit tests pass.
> It needs an in-game pass with a `mimenu test <id>: PASS ...` line (or the equivalent smoke log),
> and the documents listed in the task. The full test contract is in
> [`docs/pruebas-mimenu.md`](docs/pruebas-mimenu.md).

## 0. State (2026-12-13)

- SDK **1.4.0** in the tree; last published release **1.0.5** (the 1.4.0 packages are in
  `artifacts/` for the next release).
- **Phase 9 is closed:** 9.0-9.6 verified in game. 9.6 closed on 2026-12-13 with
  `mimenu test 9.6-zombies-save: PASS: zombies survive a save/load (loads=1, spawns=15,
  attacks=15, model=7)` (`gtabridge-2026-12-13_225917.log`).
- **Phase 10:** 10.1 (entity model and queries) and 10.2 (ped readable state) verified in game.
  10.3-10.8 are the planned backlog (P1-P3 below).
- **In-game queue:** the following tests are verified and no longer run:
  `10.1-entity`, `9.2-classification`, `9.4-spawn-events`, `9.3-empty-city-save`,
  `9.3-empty-city-mission` and `9.6-zombies-save`.
- The queue lives in `mimenu`, outside this repository
  (`C:\Users\ete\Documents\GTABridge\mimenu`). It is the user-facing test mod, not part of the SDK
  build.

**Next agent:** start with **1.1** (P1, 10.3). Do not start 10.4/10.5 before 10.3 is closed; the
decisions at the top of section 1 are already approved.

## 1. P1 - 10.3 Vehicles

Decisions approved on 2026-12-13, do not reopen:

- `IsWrecked` = `Health <= 0` (verified after `Explode()`); no native status field in VC.
- `Repair()` = health + `CDamageManager.ResetDamageStatus` for `CAutomobile` + close doors.
- `Damage(float)` = lower `Health` and document that it does not create visual damage or an
  explosion; `Explode()` is the action for that.
- Individual `OpenDoor` is **not** exposed unless its `componentId` is validated; expose
  `IsDoorOpen` and keep `CloseDoors` (all doors).
- Keep `PrimaryColor`/`SecondaryColor` setters; do not add duplicate `Color1`/`Color2` names.
- `Car.SetModel` only if the target has the same `GetVehicleAppearance` and both models are
  loaded; otherwise document it as unsupported.

### 1.1 Occupants and origin

- [ ] `Car.Occupants` (driver + passengers) and `Car.ForEachOccupant` allocation-free.
- [ ] `Car.OccupantCount` and `Car.IsOccupied`.
- [ ] `Car.CreatedBy` typed as `VehicleOrigin` (`Random`, `Mission`, `Parked`, `Permanent`) from
      `CVehicle.m_nCreatedBy` (0x1F8).

Offsets: driver 0x1A8, passengers 0x1AC (8 pointers), count 0x1CC. `Car.All/ForEach/InSphere` already
exist and `World.NearestCar` covers the nearest query; add a `Car.Nearest` convenience only if it
reads better in the docs.

### 1.2 Type and state

- [ ] `IsBoat`, `IsHeli`, `IsPlane`, `IsBike` through `CVehicle.GetVehicleAppearance` (0x5BAA80;
      values 1-5) and a typed `VehicleAppearance` enum. Remember `maverick` is declared as a car
      but its handling flags make it a helicopter.
- [ ] `IsLawEnforcement` from `bIsLawEnforcementVeh` (bit 0 of 0x1FC; verify in game with a police
      car and a civilian car) or the `CVehicle::IsLawEnforcementVehicle` native.
- [ ] `IsWrecked` = `Health <= 0` (see the decisions above).

### 1.3 Colors

- [ ] Setters for `PrimaryColor`/`SecondaryColor` (0x1A0/0x1A1). `SetColors(int,int)` stays as
      the opcode path (`CHANGE_CAR_COLOUR`, 0x0229).

### 1.4 Actions

- [ ] `Burn()` wrapping `ScriptFire.CreateCarFire(Car)` (`START_CAR_FIRE`, 0x0325); return the
      `ScriptFire`.
- [ ] `Repair()`: health 1000 + `CAutomobile.m_carDamage` (0x2A0)
      `ResetDamageStatus()` + `CloseDoors()` only for `VehicleAppearance.Automobile`; other
      vehicles get health only. Verify with a damaged car in game.
- [ ] `Damage(float)`: subtract from `Health`, clamp at 0, document the visual/explosion limit.
- [ ] `PlaceOnGround()`: `World.GetGroundZFor3DCoord(x, y, z)` + set Z; document water/air behavior.

### 1.5 Doors

- [ ] `IsDoorOpen(CarDoor)` reading `CAutomobile.m_aDoors` (0x2BC, 6 doors, `nState` at +0xA).
- [ ] `CarDoor` enum (bonnet, boot, front/rear left/right) verified against the binary.
- [ ] `CloseDoors()` already exists. Do not expose `OpenDoor` unless the `componentId` call is
      tested; document the limitation.

### 1.6 Model (only if verified)

- [ ] `Car.SetModel` only for the same appearance and with both models loaded; otherwise document
      it as unsupported (a car-to-boat swap can crash).

### 1.7 In-game test `10.3-vehicles`

- [ ] Create an `admiral`, a police car, a `speeder`, a `maverick`, a `skimmer` and a `pcj600`
      (or the models that load on this install).
- [ ] Check `Occupants`, `Driver`, `CreatedBy`, colors round-trip, `IsLawEnforcement`, the
      appearance of each vehicle, `PlaceOnGround`, `Damage`/`Repair`, `Burn`, `Explode`/
      `IsWrecked` and `IsDoorOpen`/`CloseDoors`.
- [ ] Delete everything in `Cleanup()`; no AV.
- [ ] Update `docs/comandos-gameplay.md` and `docs/en/comandos-gameplay.md`, the API reference,
      `CHANGELOG.md` and the status rows of `AGENTS.md`/`PLAN.md`.

Acceptance: `mimenu test 10.3-vehicles: PASS ...` with the checks above and no AV.

## 2. P1/P2 - 10.4/10.5 Objects and world

Corrections against Vice City's real API (do not promise SA-only members):

- [ ] `MapObject.IsStatic` and `HasCollision` reading the `CEntity` bits (`IsStatic`,
      `UseCollision`); `SetCollision` already exists.
- [ ] `MapObject.Damage(float)` and `Break()` through `CObject::ObjectDamage` (native, no health
      getter in VC). There is no `Health`/`SetHealth` and no object-to-object `AttachTo`; document
      both and show the `SetPosition`-per-frame recipe.
- [ ] `Population.PedGroup`/`ms_pPedGroups` only after locating the address; otherwise document
      the limit and use `Zone.SetGroup` (already present).
- [ ] `World` weather getters and a typed `Stat` helper; `Clock` and `Stats` already exist.
- [ ] `Zone` beyond `At`: groups/gangs and thresholds where `CTheZones` exposes them (`ZoneInfo`
      already has name, level and densities).
- [ ] `Pickup`/`Blip`/`CarGenerator` enumeration (`All/Count/ForEach`) if the pool or table
      exposes it; otherwise document why not.
- [ ] In-game test for the new members; docs and status.

## 3. P2 - 10.6 Player, mission and camera

Already present: `Player.Money`, `WantedLevel`, `Health`, `Armour`, `CurrentCar`, `InCar`,
`IsOnFoot`; `Camera.Position`, `Fade`, `Shake`, `IsWidescreen`; `Mission.LoadAndLaunch/Finish/Fail`.

- [ ] `Player.CurrentWeapon` (getter), `Player.Vehicle` (alias of `CurrentCar`), `Player.Zone`,
      `Player.IsOnMission`, `Player.MaxHealth`/`MaxArmour`.
- [ ] `Mission.IsActive` (native `IsPlayerOnAMission`), `Mission.Name` (empty when the loaded
      `main.scm` has no mission table), `Mission.Start/End` aliases, and `SetObjective` as a
      HUD/text helper, not an engine state.
- [ ] `Camera.Mode` (get/set), `Camera.Target` and typed enums; the rest already exists.
- [ ] In-game test `10.6-player-mission-camera`; docs and status.

## 4. P3 - 10.7 Audio, FX, text and HUD

- [ ] Typed `FrontEndSound` and `Audio.PlayFrontEndSound(FrontEndSound)`; mission audio slots.
      `PlaySfx`, `PlayLoop` and 3D playback already exist.
- [ ] Missing `Fx` effects and a typed `ExplosionType` overload; coronas, particles and the
      explosion calls already exist.
- [ ] `Text` GXT helpers that the engine exposes.
- [ ] Typed `HudObject` and the missing HUD counters/radar helpers; `ShowTimer`, `ShowCounter`,
      `SetRadarVisible` and `Flash(int)` already exist.
- [ ] Typed IDs wherever the game has a table (`FrontEndSound`, `HudObject`, `ExplosionType`, ...).
- [ ] In-game test `10.7-audio-fx-hud`; docs and status.

## 5. P3 - 10.8 Quality and docs

- [ ] Every new wrapper validates pointers, handles and thread and throws `GameplayException`
      with a fix.
- [ ] Staleness tests across save/load for every entity family.
- [ ] Allocation audit: query paths within 64 KB/frame; no LINQ or closures in hot paths.
- [ ] Docs, recipes, API, i18n and a "kitchen sink" demo in `mimenu`.
- [ ] Close Phase 10 only with the criteria of `PLAN.md` §2.10 and the logs cited.

## 6. P3 - Publication and maintenance

- [ ] Own Discord linked from `README`, the package README and the site.
- [ ] Reserve the `GTABridge.*` prefix on nuget.org (email to `account@nuget.org`).
- [ ] Upload the social preview by hand (`assets/banner.png`).
- [ ] Test the support channel with a real case (log + `crash-*/` + minidump).
- [ ] Ship the corrected template README in the next package.
- [ ] Deprecation window: `[Obsolete]` in the N minor and removal in the next MAJOR.
- [ ] Review offsets/wrappers when a fix affecting VC 1.0 EN appears.
- [ ] Keep expanding `Verified` as the community exercises commands.
- [ ] GTA III and San Andreas stay frozen until an explicit decision and a new scope.

The English translation is closed in 1.0.5; do not reopen it as a pending task.

## 7. P4 - Loose ends and refactors

- [ ] `GameVersion` is `internal` and only detects VC; revisit only if a real need appears.
- [ ] `CPauseMenu` does not exist in plugin-sdk VC; keep the decision documented.
- [ ] X1/X2 buttons and the mouse delta in exclusive fullscreen (only if a test mouse exposes
      them or the cursor gets stuck).
- [ ] `ObjectPath.Start/SetSpeed/SetPosition` to cover a route recorded by a real mission.
- [ ] `GameRules.HasSaveGameFinished` (`03D9` returns `True` on a new game).
- [ ] Optional 3D territory border with `C3dMarkers`, outside the logic class.
- [ ] Keyboard navigation while a `UiWindow` is open (convenience event; the current mods poll).
- [ ] Reuse one pool iterator for `Car`/`MapObject` instead of one loop per family, and add
      `Snapshot(List<Ped>)`; measure the allocation budget.
- [ ] Cover the closing AV with the smoke (fixed with `CVehicle.Delete()`, worth a regression
      check).

## 8. Closed phases (summary)

| Block | Closed | Where |
|---|---|---|
| SDK base, VC coverage, Gameplay 0-2, catalog and mouse/UI (phases 0-8) | 2026-12-03 to 2026-12-05 | `PLAN.md`, `CHANGELOG.md`, `docs/` |
| English source language and site (1.0.5) | 2026-12-07 | `docs/i18n.md`, `CHANGELOG.md` |
| GTABridge Studio 0.4.0 (P0-P2) | 2026-12-11 | `docs/studio.md` |
| GTABridge Designer 0.2.6 and UiKit 0.9.5 | 2026-12-11/12 | `tools/Designer/README.md`, `CHANGELOG.md` |
| Custom pickups | 2026-12-12 | `CHANGELOG.md`, `docs/gameplay-implementacion.md` |
| Phase 9, 9.0-9.6 | 2026-12-13 | `PLAN.md` §2.9, `CHANGELOG.md` |
| Phase 10, 10.1-10.2 | 2026-12-13 | `PLAN.md` §2.10, `CHANGELOG.md`; 10.3-10.8 are P1-P3 |

The test queue verified `10.1-entity`, `9.2-classification`, `9.4-spawn-events`,
`9.3-empty-city-save` and `9.3-empty-city-mission` on 2026-12-13
(`gtabridge-2026-12-13_214113.log` and `_220831.log`), and `9.6-zombies-save` the same day
(`gtabridge-2026-12-13_225917.log`).

## 9. Discarded by decision (not tasks)

- SCM interpreter, transpiler or running third-party `.cs`/`.cleo`.
- CLEO ABI or dependency on an installed CLEO.
- ImGui, file, ini, clipboard, bitwise or memory as commands: they are already in .NET or in
  `Memory`.
- Model-ID enums or enums duplicating `PedType`, `Weather`, `PickupType`, `GarageType` or
  `BlipColor`.
- Copying GXT text: only the keys are used.
- Silent fallback to `0`.
- Porting the 608 class-less SCM commands: C# already has `if`, `while`, variables and `Math`.
- GTA III and San Andreas support (frozen).
- A code editor inside Studio or distribution as a `dotnet tool`.

## 10. Identity, license and credits (closed)

- MIT license in `LICENSE` and in the packages; copyright `(c) 2020 Zeyad A.` and
  `(c) 2026 GTABridge contributors`.
- `THIRD-PARTY.md` with plugin-sdk (zlib), EasyHook (MIT), the `System.*` packages, Sanny
  Builder, game data and CLEO Redux (not redistributed).
- Name `GTABridge` (free on NuGet, GitHub and domains); credits to Zeyad A./EightyVice, uwx,
  DK22Pac, Sanny Builder, CLEO Redux, EasyHook and the testers; legal notice of non-affiliation
  with Rockstar/Take-Two.
- Own banner and icon; README with lineage, support and license; publication metadata, public
  repo, Pages, Issues, Discussions and secret scanning.
