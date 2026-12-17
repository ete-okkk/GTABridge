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

## 0. State (2026-12-16)

- **Studio 0.4.1:** sees local `artifacts` (template + package source) so any new project resolves
  the newest available `GTABridge.VC` (1.6.0 here), references the sibling `UiKit\UiKit.csproj`
  (latest `UiKit.dll` in the designer output and deployed to the game), creates `MainForm` through
  Designer `--new-form` when the project has no form, and finds the Designer packed in a sibling
  `GTABridge.Designer-<version>` folder. 171/171 Studio tests and 181/181 Designer tests.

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
- **P1 closed (2026-12-15): W1-W6 and E1-E6 implemented and verified in game.** The twelve
  `mimenu test p1-*` tests passed: `p1-w1-ped`, `p1-w3-player`, `p1-w4-hud`, `p1-w6-physics`,
  `p1-e2-weapon-info`, `p1-e4-save-slots` and `p1-e5-model` (`gtabridge-2026-12-15_151625.log`);
  `p1-w2-vehicles`, `p1-e1-raycast` and `p1-e6-hud-text` (`gtabridge-2026-12-15_155000.log`);
  `p1-w5-scripts` (`gtabridge-2026-12-15_155638.log`); `p1-e3-markers`
  (`gtabridge-2026-12-15_160437.log`). `%APPDATA%\GTABridge\mimenu-tests.txt` records all of
  them. The fixed `Population` `AddPed` detour no longer turns ambient cops into `male01`.
- **P2 W7 closed (2026-12-15): camera, animation, radar, placeable, file loader and small
  wrappers implemented and verified in game.** `mimenu test p2-w7-wrappers: PASS`
  (`gtabridge-2026-12-15_165634.log`): placeable geometry/orientation, quaternion and col-sphere
  math, animation blocks/groups/hierarchy (`PED`, `abseil`), radar blip save/load/unique index,
  texture dictionary load/save/add/destroy, clump frame lookup (`chassis_dummy`), pad/weapon
  helpers and camera queries.
- **P2 E7 closed (2026-12-15): physics, attachments, pathfinding, audio zones and audio
  controls implemented and verified in game.** `mimenu test p2-e7-physics-path-audio: PASS`
  (`gtabridge-2026-12-15_171334.log`): `ApplyForce`/`ApplyImpulse`/`ApplyTurnForce`/
  `ApplyTurnImpulse` on `Car`, `Ped` and `MapObject`, `Ped.AttachTo`/`Detach` with
  `CPed.AttachedTo` and `PositionAttachedPed`, `World.FindPath` returning 2 pedestrian and 3 car
  nodes through `CPathFind.DoPathSearch`, `Zone` audio queries (`count=12`, `BEACH2`/`LEVEL_BEACH`)
  and `Audio`/`cDMAudio` volume, radio, front-end track and MP3 checks.
- **P2 D1 closed (2026-12-15): documentation and consistency cleanup.** `mimenu test
  p2-d1-docs-consistency: PASS` (`gtabridge-2026-12-15_172533.log`): `Player.MaxHealth`/
  `MaxArmour` matched `CPlayerInfo` (100/100), `IncreaseMaxHealth` (055E) and `IncreaseMaxArmor`
  (055F) raised them to 110 and the `CPlayerInfo` setters restored 100/100;
  `CTheScripts.StartNewScript(string)` rejected named entry points, `Ped.ClearFollowPath` (0549)
  ran, and `Hud.IsHelpMessageDisplayed` matched `CHud.IsHelpMessageBeingDisplayed`. Docs now fix
  `SetFreeHealthCare` (0414), `IncreaseMaxArmor`, `ClearFollowPath` and the CHud/W5/W7/E7 notes in
  ES/EN (`comandos-gameplay.md`, `gameplay-implementacion.md`, `cobertura-vc.md`); `gen-api`,
  `build-static` and `check-i18n --strict` are green and `DocsConsistencyD1Tests` add 5 pure tests.
- **Test host hang fixed (2026-12-15):** the Vice City wrapper delegates are lazy-bound on first
  use (414 hand-written + 50 generated), so touching a wrapper type outside `gta-vc.exe` no longer
  faults the test host, Studio or preview. `WrapperInitializationTests` runs every
  `GTABridge.ViceCity` class constructor; the full suite is **406/406** green in Debug and Release.
- **In-game queue:** the following tests are verified and no longer run:
  `10.1-entity`, `10.3-vehicles`, `10.4-objects-world`, `10.6-player-mission-camera`,
  `10.7-audio-fx-hud`, `10.8-quality`, `10.8-staleness-save`, `11.1-console`,
  `11.2-camera-fov-aim`, `11.3-save-title`, `11.4-combat`, `11.5-driveby-turret`,
  `p1-w1-ped`, `p1-w2-vehicles`, `p1-w3-player`, `p1-w4-hud`, `p1-w5-scripts`,
  `p1-w6-physics`, `p1-e1-raycast`, `p1-e2-weapon-info`, `p1-e3-markers`,
  `p1-e4-save-slots`, `p1-e5-model`, `p1-e6-hud-text`, `p2-d1-docs-consistency`,
  `p2-e7-physics-path-audio`, `p2-w7-wrappers`,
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

**Next agent:** Phase 11 is closed (11.1-11.5). The main implementation tasks are the
wrapper/easy-layer gaps below, in this order; section 5 (P3, publication and maintenance) stays
open in parallel.

## Main tasks - wrapper and easy-layer gaps (investigation 2026-12-14)

Investigation against plugin-sdk VC headers (`plugin_vc/game_vc`, commit `15f15b6`) and
`docs/coverage.json`: the easy layer already covers every opcode with a Sanny class (`810`
wrapped + `18` excluded on purpose out of `828`; `1,436` natives total), so the missing work is
low-level wrapper methods and higher-level easy-layer capabilities. Method counts are
approximate name matches; verify each native prologue against `gta-vc.exe` and close each task
with pure tests plus an in-game `mimenu test <id>: PASS` or equivalent log.

### P1 - wrapper (`GTABridge.ViceCity` / `Generated`)

- [x] **W1. `CPed` practical methods.** *(Closed 2026-12-15: `mimenu test p1-w1-ped: PASS`.)* The wrapper currently exposes only a handful of methods
      (`FindPlayerPed`, `AnswerMobile`, `RemoveWeaponModel`, `PlayAnimation`, `GetWeapon`,
      vehicle/animation helpers) while `CPed.h` declares 220. Add the mission/mod-facing subset,
      with validated pointers and `this` calls: state/task methods (`SetPedState`,
      `ClearObjective`, `ClearFollowPath`, `ClearWaitState`, `AimGun`, `Attack`, `Avoid`, `Flee`,
      `Idle`, `Pause`), perception (`CanSeeEntity`, `OurPedCanSeeThisOne`,
      `CheckThreatValidity`, `ReactToAttack`, `ReactToPointGun`), weapons/damage
      (`AddWeaponModel`, `GiveDelayedWeapon`, `GrantAmmo`, `GetWeaponSlot`, `InflictDamage`,
      `ClearWeapons`, `Dress`, `Undress`), and attachments/collision (`AttachPedToEntity`,
      `DettachPedFromEntity`, `PositionPedOutOfCollision`, `PlacePedOnDryLand`,
      `IsPedShootable`, `IsGangMember`, `GetNearestDoor`). Also replace the raw `bfFlagsA..M`
      bytes and `pNextPathNode`/`pLastPathNode` placeholder fields with typed bit/pointer
      properties where verified; keep the raw accessors for compatibility if needed.
- [x] **W2. `CVehicle` and `CAutomobile` methods.** *(Closed 2026-12-15: `mimenu test p1-w2-vehicles: PASS`.)* `CVehicle` has 64 of 68 header methods
      missing; add `BlowUpCar`, `BurstTyre`, `IsUpsideDown`, `IsOnItsSide`, `IsDoorClosed`/
      `IsDoorFullyOpen`/`IsDoorMissing`, `IsOpenTopCar`, `CanPedEnterCar`/`CanPedExitCar`,
      `GetHeightAboveRoad`, `OpenDoor`, `PlayCarHorn`, `ExtinguishCarFire`, `InflictDamage`,
      `AddPassenger`, `RemovePassenger`, `SetDriver`, `GetComponentWorldPosition`,
      `IsComponentPresent`. `CAutomobile` has no header methods wrapped (only `DamageManager`
      and `GetDoor`): add `Fix`, `PopBoot`, `CloseBoot`, `SetDoorDamage`, `SetBumperDamage`,
      `SetPanelDamage`, `SetTaxiLight`, `KnockPedOutCar`, `DoDriveByShootings`, `VehicleDamage`,
      `PlaceOnRoadProperly`. Also cover the subtype methods (`CBike`, `CBoat`, `CHeli`, `CPlane`,
      `CTrain`) at least for `Fix`, `KnockOffRider`, `AddWakePoint`, `SendDownSwat`, `LoadPath`,
      `AddPassenger`.
- [x] **W3. `CPlayerInfo` and `CPlayerPed` methods and fields.** *(Closed 2026-12-15: `mimenu test p1-w3-player: PASS`.)* Add `KillPlayer`,
      `ArrestPlayer`, `MakePlayerSafe`, `CancelPlayerEnteringCars`, `BlowUpRCBuggy`,
      `IsPlayerInRemoteMode`, `IsRestartingAfterDeath`/`IsRestartingAfterArrest`,
      `SavePlayerInfo`/`LoadPlayerInfo`, `Process`, `Clear`, `FindClosestCarSectorList`, and
      properties for the fields that have offset constants but no accessor (`m_pVehicleEx`,
      `m_nHookerMoneyTimer`, `m_nHookerTime`, `m_bFadeAfterRemoteVehicleExplosion`,
      `m_nBustedAudioStatus`, `m_nLastBustMessageNumber`, `m_pSkinTexture`). Add the practical
      `CPlayerPed` methods: `ReactivatePlayerPed`, `DeactivatePlayerPed`,
      `GetPlayerInfoForThisPlayerPed`, `ProcessPlayerWeapon`, `MakeObjectTargettable`,
      `KeepAreaAroundPlayerClear`, `DoStuffToGoOnFire`, `FindWeaponLockOnTarget`,
      `EvaluateTarget`.
- [x] **W4. `CHud` complete and safe.** *(Closed 2026-12-15: `mimenu test p1-w4-hud: PASS`.)* `CHud.cs` only wraps `SetHelpMessage`; add the rest of
      the 17 methods (`SetMessage`, `SetBigMessage`, `SetZoneName`, `SetVehicleName`,
      `IsHelpMessageBeingDisplayed`, `GetRidOfAllHudMessages`, `Draw`, `DrawAfterFade`,
      `DrawFadeState`, `Initialise`, `ReInitialise`, `ResetWastedText`, `Shutdown`) and the
      needed static HUD state fields. Audit `SetHelpMessage` against hard rule 10: it passes a
      managed `string` as `LPWStr`; confirm whether the native copies it or stores the pointer,
      and use a persistent buffer if it stores it.
- [x] **W5. `CTheScripts` cleanup and mission helpers.** *(Closed 2026-12-15: `mimenu test p1-w5-scripts: PASS`.)* Add `IsPlayerOnAMission`,
      `CleanUpThisPed`/`CleanUpThisVehicle`/`CleanUpThisObject`, `ClearSpaceForMissionEntity`,
      `Process`, `DrawScriptSpheres`, `UndoBuildingSwaps`, `UndoEntityInvisibilitySettings`,
      `UpdateObjectIndices`, `RemoveScriptTextureDictionary`; implement or explicitly document
      `StartNewScript(string)` (it currently throws `NotImplementedException`) and complete the
      missing `CRunningScript`/`CTheZones` helpers used by those flows.
- [x] **W6. `CPhysical`, `CMatrix`, `CEntity` and `CWeaponInfo` basics.** *(Closed 2026-12-15: `mimenu test p1-w6-physics: PASS`.)* `CPhysical` exposes
      fields only; wrap the force/collision API (`ApplyMoveForce`, `ApplyTurnForce`,
      `ApplyMoveSpeed`, `ApplyTurnSpeed`, `ApplyFriction`, `CheckCollision`,
      `GetHasCollidedWith`, `AddToMovingList`/`RemoveFromMovingList`, `ProcessEntityCollision`)
      and expose the collision-record array. `CMatrix` needs `Attach`, `Detach`,
      `GetForward`/`GetRight`/`GetUp`/`GetPosition`, `Rotate*`, `SetRotate*`, `SetScale`,
      `SetTranslate*`, `Translate`, `Update`, `CopyToRwMatrix`. Add
      `CEntity.GetBoundRadius`, `CEntity.GetColModel`, `CEntity.GetHeading`,
      `CEntity.SetPosition`, `CEntity.TransformFromObjectSpace`, and
      `CWeaponInfo.FindWeaponFireType`; replace the `CEntity` RW union `IntPtr` placeholders only
      where a safe typed wrapper exists.

### P1 - easy layer (`GTABridge.Gameplay`)

- [x] **E1. Detailed world raycast/collision.** *(Closed 2026-12-15: `mimenu test p1-e1-raycast: PASS`.)* Wrap `CWorld.ProcessLineOfSight`,
      `ProcessVerticalLine` and `TestSphereAgainstWorld` in a high-level `World.Raycast`/`Trace`
      API returning hit, point, normal, surface/material, entity and distance; keep
      `HasLineOfSight`/`GroundZ` as the fast queries. Validate the game thread, finite vectors,
      flags and out-entity resolution through the entity pools.
- [x] **E2. Weapon metadata.** *(Closed 2026-12-15: `mimenu test p1-e2-weapon-info: PASS`.)* `Weapon` only exposes `GetModel`, `GetTypeForModel` and
      `GetSlot`, while `CWeaponInfo` already has `Range`, `Damage`, `FiringRate`, `ReloadTime`,
      `Ammunition`, `Speed`, `Radius`, `Lifespan`, `Spread`, `WeaponFire`, `FireOffset`,
      `AnimToPlay`, `ModelId`, `Model2Id`, `WeaponFlags` and `WeaponSlot`. Expose a read-only
      `Weapon.Info(WeaponType)` view (or equivalent) and typed fire-type helper, with guards for
      non-weapon enum values and the game thread.
- [x] **E3. 3D markers and world fire/explosion helpers.** *(Closed 2026-12-15: `mimenu test p1-e3-markers: PASS`.)* Expose `C3dMarkers`/`C3dMarker`
      through the easy layer (place/update/remove marker, typed marker type/colour/size/pulse)
      and add typed `World` helpers over `CWorld.SetPedsOnFire`, `SetCarsOnFire`,
      `SetPedsChoking`, `TriggerExplosion(CVector, ..., CEntity creator, bool)` and
      `UseDetonator`; keep the existing SCM `Explosion` as the simple variant. Include cleanup
      and stale-creator handling.
- [x] **E4. Save-slot operations.** *(Closed 2026-12-15: `mimenu test p1-e4-save-slots: PASS`.)* `SaveGame` only manages titles and slot paths. Expose
      guarded slot operations over `C_PcSave.SaveSlot`, `DeleteSlot`, `PopulateSlotInfo`,
      `ErrorCode` and `GenericGameStorage.CheckSlotDataValid` (and document the menu/game-state
      preconditions, return `eSaveSlot`/`eSaveStatus` and never trigger them outside the game
      thread). Cover slot validation and corrupt/empty files.
- [x] **E5. `Model` metadata.** *(Closed 2026-12-15: `mimenu test p1-e5-model: PASS`.)* `Model.Info` is internal and only `Id`/`Name`/`Type`/`IsPed`/
      `IsVehicle`/`IsLoaded` are public. Add safe read-only metadata: model bounds/dimensions,
      vehicle type/class, game name, wheel/doors/handling data where verified, and guards for
      invalid/out-of-range ids. Keep streaming explicit.
- [x] **E6. HUD, text and screen helpers.** *(Closed 2026-12-15: `mimenu test p1-e6-hud-text: PASS`.)* Expose the `CHud` state that the easy layer lacks
      (`Hud.IsHelpMessageDisplayed`, zone/vehicle name override, `GetRidOfAllHudMessages`), add
      text measurement over `CFont.GetStringWidth`, and expose `Camera.GetScreenRect` so mods
      can do screen-space math without dropping to the raw camera wrapper. Decide and document
      whether custom screen-space drawing belongs here or stays in the low-level `CSprite2d`/
      `CFont` layer.

### P2 - remaining wrapper and easy-layer work

- [x] **W7. Camera, animation, radar, zones and small classes.** *(Closed 2026-12-15:
      `mimenu test p2-w7-wrappers: PASS` in `gtabridge-2026-12-15_165634.log`.)*
      `CCamera` adds the control/query methods (`AvoidTheGeometry`, `CalculateDerivedValues`,
      `CamControl`, `DeleteCutSceneCamDataMemory`, `DontProcessObbeCinemaCamera`,
      `DrawBordersForWideScreen`, `FinishCutscene`, `GetArrPosForVehicleType`,
      `GetCutSceneFinishTime`, `GetLookDirection`, `GetLookingForwardFirstPerson`,
      `GetLookingLRBFirstPerson`, `GetPositionAlongSpline`, `Get_Just_Switched_Status`,
      `IsItTimeForNewcam`, `LoadPathSplines`, `ProcessFade`, `ProcessMusicFade`,
      `ProcessObbeCinemaCamera*`, `RenderMotionBlur`, `SetCamCutSceneOffSet`,
      `SetCamPositionForFixedMode`, `SetCameraDirectly*`, `SetMotionBlurAlpha`,
      `SetNearClipScript`, `SetParametersForScriptInterpolation`, `SetRwCamera`,
      `SetZoomValue*`, `StartTransition*`, `StoreValuesDuringInterPol`, `TakeControl*`,
      `TryToStartNewCamMode`, `UpdateSoundDistances`, `UpdateTargetEntity`).
      `CAnimManager` locates and wraps the block lifecycle in gta-vc.exe (`GetNumRefsToAnimBlock`,
      `RemoveAnimBlockRef*`, `AddAnimBlockRef`, `RemoveAnimBlock`, `RemoveLastAnimFile`,
      `LoadAnimFile(s)`, `RegisterAnimBlock`, `CreateAnimAssocGroups`, `GetAnimGroupName`,
      `GetAnimation`, `RemoveFromUncompressedCache`, `UncompressAnimation`, `Shutdown`,
      `Initialise`); `CRadar` adds draw/save/load, `GetActualBlipArrayIndex`,
      `GetNewUniqueBlipIndex`, `SetRadarMarkerState` and `TransformRealWorldToTexCoordSpace`;
      `CTheZones` was already completed in P1 W5. `CPlaceable` adds both `IsWithinArea` overloads,
      `SetOrientation`/`GetOrientation` and `GetMatrix`; `CFileLoader` adds
      `LoadTexDictionary`/`SaveTexDictionary`/`AddTexDictionaries`/`DestroyTexDictionary`;
      `CClumpModelInfo` adds `GetFrameFromName`; the small helpers add `CBox.Set`, `CSphere.Set`,
      `CColSphere.Set`/`IntersectRay`, `CColBox.Set`/`CopyFrom`, `CQuaternion.Get`/`Set` (and
      fixes `GetAxisAngle` to the real half-angle convention), `CKeyboardState.Clear`, `CPad`
      `DoCheats`/`EditCodesForControls`/`ReconcileTwoControllersInput`/`KeyBoardCheatString` and
      `CWeapon.MakePedsJumpAtShot`/`BlowUpExplosiveThings`/`CheckForShootingVehicleOccupant`.
      `WrapperW7Tests` cover the reflection surface, pure math and guards; native delegates are
      lazily bound and wrappers stay inert outside gta-vc.exe.
- [x] **E7. Physics, attachments, pathfinding, audio zones and audio control.** *(Closed
      2026-12-15: `mimenu test p2-e7-physics-path-audio: PASS` in
      `gtabridge-2026-12-15_171334.log`.)* `EntityPhysics.cs` adds `ApplyForce` (native
      `CPhysical.ApplyMoveForce`), `ApplyImpulse` (direct `MoveSpeed` delta), `ApplyTurnForce`
      (native `CPhysical.ApplyTurnForce`) and `ApplyTurnImpulse` (direct `TurnSpeed` delta) on
      `Ped`, `Car` and `MapObject`, plus `TurnSpeed` and `MapObject.Velocity`; `Ped.AttachTo`/
      `Detach`/`IsAttached` wrap `CPed.AttachPedToEntity`/`DettachPedFromEntity`/`AttachedTo`
      with `PositionAttachedPed` refresh, and `CPhysical` exposes
      `PlacePhysicalRelativeToOtherPhysical`/`RemoveRefsToEntity`. `CPathFind.DoPathSearch`
      wraps the native `CPathFind::DoPathSearch` with a typed `CPathNode[]` result and
      `PathTypeCar`/`PathTypePed`/`DefaultDistanceLimit`, and `World.FindPath` exposes typed
      vector/pedestrian/car overloads. `Zone` adds `AudioZoneAt`/`AudioZoneNameAt`/
      `AudioZoneIndexAt`/`AudioZoneByIndex`/`AudioZoneCount` over the `CTheZones` helpers with
      `ZoneAudioInfo`. `Audio` exposes `SetEffectsMasterVolume`/`SetMusicMasterVolume`/
      `SetEffectsFadeVolume`/`SetMusicFadeVolume`/`SetRadioInCar`/`PlayFrontEndTrack`/
      `StopFrontEndTrack`/`IsMp3RadioAvailable` over guarded `cDMAudio` wrappers (game-image
      and range/string validation). `EasyLayerE7Tests` cover the public surface and pure guards;
      all native delegates are lazily bound and inert outside `gta-vc.exe`.
- [x] **D1. Documentation and consistency cleanup.** *(Closed 2026-12-15: `mimenu test
      p2-d1-docs-consistency: PASS` in `gtabridge-2026-12-15_172533.log`.)* `Player.MaxHealth`/
      `MaxArmour` XML docs now name `IncreaseMaxHealth` (0x055E)/`IncreaseMaxArmor` (0x055F)
      and the `CPlayerInfo` setters; `docs/comandos-gameplay.md` ES/EN fixes
      `SetFreeHealthCare` (0414), `IncreaseMaxArmor` spelling and `055E/055F`; the E7/W7 easy-layer
      additions (`FindPath`, forces/attachments, audio zones/controls) are documented in the same
      guides. `docs/gameplay-implementacion.md` ES/EN removes the pending `ClearFollowPath`
      (generated 0549), reconciles the ceilings and adds the `CHud`, `CTheScripts.StartNewScript(string)`,
      W7/E7 coverage notes (§5.48 and §11); `docs/cobertura-vc.md` ES/EN adds the P1/P2 addresses and
      notes (`CHud`, `CTheScripts`, `CPhysical`/`CPed`, `CPathFind`, `CTheZones`, `cDMAudio`, W7 and
      the player ceilings). `GTABridge.Tests/DocsConsistencyD1Tests.cs` adds 5 pure tests (404
      total at that cut; the `VehicleTests` hang fixed later, 406 total), and `gen-api`,
      `build-static` and `check-i18n --strict` are green.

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
- [ ] Territory capture progress from kills inside the zone (e.g. `Territory` adds progress
      per enemy killed within its radius, combinable with the stay-in-range capture; feedback
      from `UltimoEncargo`'s final fight).
- [ ] Custom pickup aura parity: native weapon pickups play the normal animation plus a blink
      and custom pickups do not; investigate `CustomPickup`/`PickupManager` and the creation
      path to match the native effect (minor cosmetic difference, feedback from `UltimoEncargo`).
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

