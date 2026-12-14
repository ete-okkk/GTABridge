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

## 0. State (2026-12-14)

- SDK **1.6.0** in the tree; last published release **1.0.5** (the 1.6.0 packages are in
  `artifacts/` for the next release).
- **Phase 11 closed (2026-12-14): 11.1 console, 11.2 camera FOV/aim, 11.3 save-slot title,
  11.4 generic combat helpers and 11.5 experimental drive-by/CarTurret probe verified in game.**
  `mimenu test 11.1-console: PASS`, `mimenu test 11.2-camera-fov-aim: PASS` and
  `mimenu test 11.3-save-title: PASS` (`gtabridge-2026-12-14_180654.log`); `mimenu test
  11.4-combat: PASS` (`gtabridge-2026-12-14_185835.log`); `mimenu test 11.5-driveby-turret:
  PASS` (`gtabridge-2026-12-14_190715.log`, with the external probe firing `shots=3 missed=0`).
  11.5 stays experimental outside the SDK: the `CarTurretProbe` plugin is in
  `C:\Users\ete\Documents\GTABridge\CarTurretProbe`, not in this repo or release; only the
  generic helpers ship.
- **Phase 9 is closed:** 9.0-9.6 verified in game. 9.6 closed on 2026-12-13 with
  `mimenu test 9.6-zombies-save: PASS: zombies survive a save/load (loads=1, spawns=15,
  attacks=15, model=7)` (`gtabridge-2026-12-13_225917.log`).
- **Phase 10:** 10.1 (entity model and queries), 10.2 (ped readable state), 10.3 (vehicle state
  and actions), 10.4/10.5 (objects, pickups, car generators, zones and weather), 10.6 (player,
  mission and camera) and 10.7 (audio, FX, text and HUD) verified in game. 10.4/10.5 closed on
  2026-12-14 with `mimenu test 10.4-objects-world: PASS`
  (`gtabridge-2026-12-14_092603.log`). 10.6 closed the same day with
  `mimenu test 10.6-player-mission-camera: PASS` (`gtabridge-2026-12-14_094600.log`) and 10.7 with
  `mimenu test 10.7-audio-fx-hud: PASS` (`gtabridge-2026-12-14_101345.log`). 10.8 closed the same
  day with `mimenu test 10.8-quality: PASS` (`gtabridge-2026-12-14_103842.log`: 10,088 B/sweep,
  8/8 guards, recycled handles) and `mimenu test 10.8-staleness-save: PASS`
  (`gtabridge-2026-12-14_105222.log`: ped/car/object/pickup/Entity rejected after `RestartGame`).
  **Phase 10 is closed.**
- **In-game queue:** the following tests are verified and no longer run:
  `10.1-entity`, `10.3-vehicles`, `10.4-objects-world`, `10.6-player-mission-camera`,
  `10.7-audio-fx-hud`, `10.8-quality`, `10.8-staleness-save`, `11.1-console`,
  `11.2-camera-fov-aim`, `11.3-save-title`, `11.4-combat`, `11.5-driveby-turret`,
  `9.2-classification`, `9.4-spawn-events`, `9.3-empty-city-save`, `9.3-empty-city-mission`
  and `9.6-zombies-save`.
- The queue lives in `mimenu`, outside this repository
  (`C:\Users\ete\Documents\GTABridge\mimenu`). It is the user-facing test mod, not part of the SDK
  build.

### Phase 11 - polish, camera, save title and combat (11.1-11.5 closed 2026-12-14)

- [x] **11.1 Console presentation.** `ConsolePresentation` (internal): window title
      `GTABridge <version> - GTA Vice City`, 2000-row scrollback, console-only ASCII banner,
      ANSI/VT colours for time/level/plugin context and plain fallback (`NO_COLOR`,
      `GTABRIDGE_CONSOLE_STYLE=plain|color`, redirected output, no VT); the log file is unchanged.
      `ConsolePresentationTests`; `mimenu test 11.1-console: PASS`
      (`gtabridge-2026-12-14_180654.log`).
- [x] **11.2 Camera FOV, aim point and weapon mode.** `Camera.FieldOfView`/`ResetFieldOfView`
      (20..150, rewrite of `CDraw.FOV` after `CGame::Process`), `Camera.AimPoint`/`ResetAimPoint`
      (`CCamera.ThirdPersonChairMultX/Y`, 0..1, defaults 0.53/0.40), `Camera.AimTarget`
      (`UpdateAimingCoors`), `Camera.SetWeaponMode`/`ClearWeaponMode`/
      `IsFirstPersonWeaponMode`; new `CCamera` wrappers (`AimingTargetCoors`,
      `PlayerWeaponMode*`, `SetNewPlayerWeaponMode`, `ClearPlayerWeaponMode`,
      `UpdateAimingCoors`, `Using1stPersonWeaponMode`, `Find3rdPersonQuickAimPitch`).
      `PlayerMissionCameraTests`; `mimenu test 11.2-camera-fov-aim: PASS`
      (`gtabridge-2026-12-14_180654.log`).
- [x] **11.3 Save-slot title.** `SaveGame` (`Title`, `SetSlotTitle`, `SlotTitle`,
      `TryGetSlotTitle`, `GetSlotPath`; lazy `C_PcSave::SaveSlot` detour, additive checksum,
      `PopulateSlotInfo`, slots 0..7, titles 1..22 chars, UTF-16LE 0x30-byte description) and
      pure `SaveFileFormat`; `SaveGameTests` with synthetic and temp files; `mimenu test
      11.3-save-title: PASS` (`gtabridge-2026-12-14_180654.log`).
- [x] **11.4 Generic combat helpers.** `CWeapon` fire methods (`Fire`, `FireFromCar`, `FireMelee`,
      `FireInstantHit`, `FireShotgun`, `FireProjectile`, `FireAreaEffect`, `FireSniper`,
      `TakePhotograph`, `FireM16_1stPerson`, `FireInstantHitFromCar`, `LaserScopeDot`,
      `AddGunshell`, `DoBulletImpact`, lifecycle/update and static helpers),
      `CProjectileInfo.MaxProjectiles = 32`, `CBulletInfo.TryAddBullet` (bool result),
      `Combat.Fire`/`FireFromCar`, `Crosshair` over `CWeaponEffects`, `Bullet`/`Projectile` live
      slot structs (`Count/All/ForEach/At/TryGetAt`, `Spawn`, `RemoveAll`/`RemoveDetonators`) and
      `GameplayRuntime.EntityFromPointer`. Pure `CombatTests` (351 tests total). `mimenu test
      11.4-combat: PASS` (`gtabridge-2026-12-14_185835.log`).
- [x] **11.5 Experimental drive-by/CarTurret probe.** `mimenu test 11.5-driveby-turret: PASS`
      (`gtabridge-2026-12-14_190715.log`): Uzi drive-by left/right from an admiral, on-foot
      guard, car crosshair and a car-sourced rocket tracked back to `Car#769`. The experimental
      `CarTurretProbe` plugin (F8 arm/disarm, F9 report) stays outside the repo in
      `C:\Users\ete\Documents\GTABridge\CarTurretProbe`; no CarTurret API is shipped.

**Next agent:** Phase 11 is closed (11.1-11.5); section 5 (P3, publication and maintenance) is
still open.

## 1. P1/P2 - 10.4/10.5 Objects and world (closed 2026-12-14)

Verified in game with `mimenu test 10.4-objects-world: PASS`
(`gtabridge-2026-12-14_092603.log`). Corrections against Vice City's real API:

- [x] `MapObject.IsStatic` and `HasCollision` read the `CEntity` bits (`IsStatic`,
      `UseCollision`); `SetCollision` already existed.
- [x] `MapObject.Damage(float)` and `Break()` through `CObject::ObjectDamage` (0x4E0990). VC has
      no object health, so there is no `Health`/`SetHealth` and no object-to-object `AttachTo`;
      both are documented, with the `SetPosition`-per-frame recipe.
- [x] `Population.PedGroup` is **not** exposed (`ms_pPedGroups` has no verified address); the
      zone group is read through `ZoneInfo.PedGroup`/`Zone.PedGroupAt` and changed with
      `Zone.SetGroup`.
- [x] `World.PreviousWeather`/`ForcedWeather` typed, plus `Weather.None` (-1, the value the engine
      keeps when nothing is forced); `Clock` and `Stats` already existed.
- [x] `Zone` beyond `At`: `ZoneInfo.PedGroup` and `Zone.PedGroupAt`.
- [x] `Pickup` and `CarGenerator` enumeration over their tables; blips stay out (the handle needs
      its counter) and both limits are documented.
- [x] In-game test, docs and status.

## 2. P2 - 10.6 Player, mission and camera (closed 2026-12-14)

Verified in game with `mimenu test 10.6-player-mission-camera: PASS`
(`gtabridge-2026-12-14_094600.log`). Already present: `Player.Money`, `WantedLevel`, `Health`,
`Armour`, `CurrentCar`, `InCar`, `IsOnFoot`; `Camera.Position`, `Fade`, `Shake`, `IsWidescreen`;
`Mission.LoadAndLaunch/Finish/Fail`.

- [x] `Player.CurrentWeapon` (the active slot of `CPed::m_aWeapons`, 0x408/0x504),
      `Player.Vehicle` (alias of `CurrentCar`), `Player.Zone` (`ZoneInfo`),
      `Player.IsOnMission` and `Player.MaxHealth`/`MaxArmour` (`CPlayerInfo` 0x143/0x144).
- [x] `Mission.IsActive` (native `CTheScripts::IsPlayerOnAMission`, 0x44FE30), `Mission.Name` (the
      active mission thread: VC stores no names, so it is empty for the stock missions),
      `Mission.Start(index)`/`End()` aliases, and `SetObjective`/`ClearObjective` as the `Text`
      help box, not an engine state. `MISSION_HAS_FINISHED` only acts inside a mission script, so
      `Finish`/`End` from a plugin are documented no-ops.
- [x] `Camera.Mode` (get/set `CCam::m_nCamMode`), `Camera.Target` (`CCam::m_pCamTargetEntity` as
      `Entity`) and typed enums; the rest already existed.
- [x] In-game test `10.6-player-mission-camera`; docs and status.

## 3. P3 - 10.7 Audio, FX, text and HUD (closed 2026-12-14)

Verified in game with `mimenu test 10.7-audio-fx-hud: PASS`
(`gtabridge-2026-12-14_101345.log`).

- [x] Typed `FrontEndSound` and `Audio.PlayFrontEndSound(FrontEndSound)`; mission audio slots.
      VC has **no** `PLAY_FRONTEND_SOUND` opcode: the layer calls `cDMAudio::PlayFrontEndSound`
      (0x5F9960), the game's menu path, with the `eSound` ids (195-199, 169, 176-179).
      `PlaySfx`/`PlayLoop` also accept `ScriptSound`.
- [x] Missing `Fx` effects and typed `ExplosionType` overloads: `Corona` (`CoronaType`/`FlareType`),
      `WeaponshopCorona`, `MovingParticle(ParticleObject, ...)` and `Particle(ParticleType, ...)`.
      `CREATE_SINGLE_PARTICLE` indexes the **`tParticleType`** table, not `ParticleObject`; the new
      83-value `ParticleType` enum fixes the overload.
- [x] `Text` GXT helpers (generated `Print`/`PrintBigQ`/`PrintHelp`/`Clear*`) and a curated
      `LoadMissionText(string)` with the `HasMissionTextOffsets` guard. **Do not call it with an
      arbitrary name:** `CText::LoadMissionText` can spin forever when the name is not a table the
      loaded `main.scm` declares (the first 10.7 pass hung there, log `_100140`).
- [x] Typed `HudObject` and HUD helpers: `Flash(HudObject)`, `ShowTimer(int, bool, GxtKey)`,
      `ShowCounter(int, CounterDisplay, GxtKey)` and `ShowNthCounter(...)`; `ShowTimer`,
      `ShowCounter`, `SetRadarVisible`, `Flash(int)`, `AreWantedStarsFlashing`, `SwitchWidescreen`,
      `DrawRect` and `SetSpritesDrawBeforeFade` already existed. `FLASH_HUD_OBJECT` only sets
      `CHud::m_ItemToFlash`: radar is visible, health/armour are subtle at full values.
- [x] Typed IDs wherever the game has a table (`FrontEndSound`, `ScriptSound`, `HudObject`,
      `ExplosionType`, `CoronaType`, `FlareType`, `ParticleType`, `ParticleObject`,
      `MissionAudioSlot`, `TimerDirection`, `CounterDisplay`).
- [x] In-game test `10.7-audio-fx-hud`; docs and status. 322 tests.

## 4. P3 - 10.8 Quality and docs (closed 2026-12-14)

Verified in game with `mimenu test 10.8-quality: PASS`
(`gtabridge-2026-12-14_103842.log`, 10,088 B/sweep) and
`mimenu test 10.8-staleness-save: PASS` (`gtabridge-2026-12-14_105222.log`).

- [x] Every new wrapper validates pointers, handles and thread and throws `GameplayException`
      with a fix: the table/argument guards of `Fx.Particle` (0..82), `Fx.MovingParticle` (0..21),
      `Hud.Flash(HudObject)` (3/4/8), `Audio.PlayFrontEndSound`, `Mission.LoadAndLaunch` (>= 0)
      and `Text.LoadMissionText` (1..7 chars + `main.scm` table), all validated before the
      thread/game check. `QualityTests` pins them.
- [x] Staleness tests across save/load for every entity family: every handle wrapper carries the
      world generation (`GameplayRuntime.WorldGeneration`/`IsCurrentWorld`), so `Exists` is false
      after `InitGame`/`RestartGame` even when the engine reused the slot and address.
      `10.8-staleness-save` checks ped, car, object, pickup and `Entity` (car generator when the
      save has one; this `main.scm` has none); the pure part is
      `QualityTests.HandlesFromThePreviousWorldAreStale`.
- [x] Allocation audit: `World.Nearest*` no longer allocate a closure/delegate; `10.8-quality`
      measures a full sweep with `GC.GetAllocatedBytesForCurrentThread` against 64 KB/frame
      (3 warm-up + 20 measured sweeps). No LINQ in the hot paths (`CatalogTypes`/`Zone` only use
      it in error messages).
- [x] Docs, recipes, API, i18n and a "kitchen sink" demo in `mimenu`: §5.44 (es/en), the
      easy-layer section of `recetas-entidades` (es/en), the guide, and `10.8-quality` as the demo
      (entities, state, world, player/mission/camera, audio/HUD).
- [x] Close Phase 10 with the criteria of `PLAN.md` §2.10 and the logs cited:
      `10.8-quality` PASS (10,088 B/sweep, 8 guards) and `10.8-staleness-save` PASS (every old
      handle rejected after a load).

## 5. P3 - Publication and maintenance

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

## 6. P4 - Loose ends and refactors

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

## 7. Closed phases (summary)

| Block | Closed | Where |
|---|---|---|
| SDK base, VC coverage, Gameplay 0-2, catalog and mouse/UI (phases 0-8) | 2026-12-03 to 2026-12-05 | `PLAN.md`, `CHANGELOG.md`, `docs/` |
| English source language and site (1.0.5) | 2026-12-07 | `docs/i18n.md`, `CHANGELOG.md` |
| GTABridge Studio 0.4.0 (P0-P2) | 2026-12-11 | `docs/studio.md` |
| GTABridge Designer 0.2.6 and UiKit 0.9.5 | 2026-12-11/12 | `tools/Designer/README.md`, `CHANGELOG.md` |
| Custom pickups | 2026-12-12 | `CHANGELOG.md`, `docs/gameplay-implementacion.md` |
| Phase 9, 9.0-9.6 | 2026-12-13 | `PLAN.md` §2.9, `CHANGELOG.md` |
| Phase 10, 10.1-10.8 | 2026-12-13/14 | `PLAN.md` §2.10, `CHANGELOG.md`, `docs/gameplay-implementacion.md` §5.44 |

The test queue verified `10.1-entity`, `9.2-classification`, `9.4-spawn-events`,
`9.3-empty-city-save` and `9.3-empty-city-mission` on 2026-12-13
(`gtabridge-2026-12-13_214113.log` and `_220831.log`), `9.6-zombies-save` the same day
(`gtabridge-2026-12-13_225917.log`), `10.3-vehicles` (`gtabridge-2026-12-13_235104.log`),
`10.4-objects-world` on 2026-12-14 (`gtabridge-2026-12-14_092603.log`),
`10.6-player-mission-camera` the same day (`gtabridge-2026-12-14_094600.log`) and
`10.7-audio-fx-hud` the same day (`gtabridge-2026-12-14_101345.log`).

## 8. Discarded by decision (not tasks)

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

## 9. Identity, license and credits (closed)

- MIT license in `LICENSE` and in the packages; copyright `(c) 2020 Zeyad A.` and
  `(c) 2026 GTABridge contributors`.
- `THIRD-PARTY.md` with plugin-sdk (zlib), EasyHook (MIT), the `System.*` packages, Sanny
  Builder, game data and CLEO Redux (not redistributed).
- Name `GTABridge` (free on NuGet, GitHub and domains); credits to Zeyad A./EightyVice, uwx,
  DK22Pac, Sanny Builder, CLEO Redux, EasyHook and the testers; legal notice of non-affiliation
  with Rockstar/Take-Two.
- Own banner and icon; README with lineage, support and license; publication metadata, public
  repo, Pages, Issues, Discussions and secret scanning.

