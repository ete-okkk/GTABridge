# AGENTS.md — GTABridge

.NET SDK (net48, x86) for building plugins/mods for **GTA Vice City 1.0 EN**: a C# wrapper around
[plugin-sdk](https://github.com/DK22Pac/plugin-sdk) where every game class has the real layout
and its methods call the binary's functions.

> **Scope closed: Vice City 1.0 EN only.** The addresses are absolute and belong to that build;
> any other executable crashes on purpose. **GTA III and San Andreas are frozen** until further
> notice (`IIIExample/`, `SAExample/`, `GTABridge/III`, `GTABridge/SanAndreas`: do not touch them,
> they are not built by `.slnf`/CI). The project is closed: there is no `CONTRIBUTING.md` and
> contributions are not accepted.

## Status (2026-12)

- **DevConsole 0.7.0 (2026-12-17): external interactive development terminal implemented and
  verified in game (Phases 1-5 closed; all Phase 6 items done including remote attach).**
  `GTABridge.dll` keeps `net48/x86` and zero new NuGet packages:
  `GTABridge/Base/DevConsole*.cs` add a bounded lock-guarded ring/metric/command queue, one
  background named-pipe writer (`\\.\pipe\GTABridge.DevConsole.<pid>`, NDJSON protocol 1),
  a guarded O(1) state collector (~4 Hz, carries `plugins`, `commands`, `panels`, `artifacts`),
  game-thread command draining with a 5 s monotonic timeout, `DevConsole` public API
  (`PublishMetric`, `RegisterCommand`, `RegisterPanel`, `PublishArtifact`, `Event`) and builtins
  (`help`, `ping`, `plugins [info]`, `player`, `inspect`, `tp`/`spawn` requiring
  `confirmed=true`, `hooks`, `env`, `log tail`, `metrics`, `snapshot`, opt-in `eval`). Env
  switches: `GTABRIDGE_CONSOLE_HOST=auto|internal|external|off`, `GTABRIDGE_DEVCONSOLE_PATH`,
  `GTABRIDGE_DEVCONSOLE_STATE=0`, `GTABRIDGE_DEVCONSOLE_AUTOTEST=1`,
  `GTABRIDGE_DEVCONSOLE_EVAL=1` (opt-in, default off), `GTABRIDGE_DEVCONSOLE_LISTEN=<ip>:<port>`
  (remote TLS listener, default off), `GTABRIDGE_DEVCONSOLE_TOKEN`/`_TOKEN_FILE`,
  `GTABRIDGE_DEVCONSOLE_REMOTE=observe|control|full` (default observe); auto launches
  `<game>\GTABridge\DevConsole\GTABridge.DevConsole.exe` detached; internal ANSI console and
  plain log files are unchanged. Viewer (`tools/DevConsole/`: Core + Terminal.Gui 2.6.0 net10.0
  x64 self-contained, direct `System.Text.Json 11.0.1`): Dashboard, Eventos, Plugins, Paneles,
  **Artefactos** (crash folders from `hello.logDir` + plugin screenshots/files,
  `Enter`/`Ctrl+O`/`open` for allow-listed paths, no exe/scripts), Entidades, Comandos,
  Inspector, Errores, F1 help, dark/light themes, `--ascii`, `--selftest`, settings in
  `%LOCALAPPDATA%\GTABridge\DevConsole`. 0.2.0 added `--record`/`--replay`, `export`/Ctrl+E,
  macros, metric sparklines and fixed host pipe normalization. 0.3.0 added plugin panels
  (`RegisterPanel`, state `panels`) and local multi-instance selection (`--list` + `--pid`/`--pipe`,
  `PipeDiscovery` fix). 0.4.0 added artifact links (`PublishArtifact`, optional `hello.logDir`,
  state `artifacts`, bound 32/latest-wins), crash scanning, timeline path extraction/`Ctrl+O`,
  local `artifacts`/`open` commands, 9 viewer sections and `file:///` artifact links in
  HTML/text exports. 0.5.0 adds **opt-in single-expression C# eval**: disabled unless
  `GTABRIDGE_DEVCONSOLE_EVAL=1` (WARN on start, `eval` capability in hello; viewer refuses
  locally when absent), `eval` is a confirmed mutation with an arbitrary-C# warning, the raw
  expression is screened by `DevConsoleEvalScreener` (single printable-ASCII expression; no
  statements/loops/lambdas/`new`/IO/process/network/reflection/threading; **not a sandbox**),
  compiled out of process by Roslyn on a background thread (`GTABridge.DevConsole.EvalCompile`,
  same toolchain as `SourceCompiler`, 15 s kill timeout, diagnostics remapped, no CodeDom
  fallback) and executed on the game thread (`DrainEvalReady`), 20 s viewer timeout, `= value`
  results capped at 8 KiB; queue timeout now uses monotonic `Stopwatch` ticks (fixes false
  timeouts from system UTC clock jumps). 0.6.0 adds **authenticated remote attach**: opt-in TCP +
  TLS 1.2 listener with a per-start ephemeral self-signed RSA-2048 certificate re-imported via
  PKCS#12 and pinned by SHA-256 (`--fingerprint`, mismatch fatal); shared token via
  `GTABRIDGE_DEVCONSOLE_TOKEN`/`_TOKEN_FILE` (16..512 chars, hash + constant-time compare, sent
  only inside TLS, no hello/log/state before `authOk`, identical `authFail`, 5 failures/60 s pauses
  30 s); host-enforced `GTABRIDGE_DEVCONSOLE_REMOTE=observe|control|full` checked in
  `DrainOneCommand` before handlers (`observe` default: read-only observation/commands only,
  rejects mutations, host-write `snapshot` and `eval`; `control`: confirmed mutations + snapshot;
  `full`: adds `eval` only with `GTABRIDGE_DEVCONSOLE_EVAL=1`); remote hello filters `eval` and
  adds `transport:"tls"`/`remotePolicy` (local pipe adds `transport:"pipe"`); local pipe and
  remote listener share one viewer slot (local priority, remote rejected while busy); viewer
  `--connect`/`--token`/`--fingerprint`/`--generate-token`, TLS transport consumes auth lines
  privately (never in recordings/exports), `REMOTE <POLICY>` badge, local command refusals,
  remote artifacts not scanned against local `logDir` and `open`/`Ctrl+O` refused, tokens
  redacted in `env`/logs/archives. 0.6.1 fixes keyboard input in **Comandos**: Terminal.Gui v2
  requires focusable superviews (`_content` + section views `CanFocus=true`) and selecting
  Comandos (sidebar mouse/arrows or Enter/Space) sets focus on `_commandInput`; `Esc` returns to
  the sidebar; selftest logs `viewer selftest focus command-input=ok|fail` (live 0.6.1:
  `focus command-input=ok`, `PASS ... ping=ok`, archive `devconsole-session-0.6.1-focus.ndjson`
  64,702 B; manual typing `ping` + Enter submitted and showed `> ping`). 0.7.0 adds
  **Spectre.Console 0.57.2 rich output** (viewer/Core only; off-screen ANSI parsed into a
  `RichDocument` and drawn by `UiRichView` in Terminal.Gui: Dashboard/Help/command output as
  rules, tables, panels and truecolor spans; CLI `--help`/`--list` Spectre tables/panels) and
  **live autocomplete suggestions** in Comandos (`CommandCatalog.CompleteItems`: command names +
  summaries, contextual args, macros and plugin ids; suggestion list above the input, `Tab`
  applies/cycles, `Esc` closes, `Enter` submits). Tests: 432 SDK
  (26 `DevConsoleTests`) + 27 Core + 181
  Studio. Evidence 0.7.0: live selftest `gtabridge-2026-12-17_115127.log` (clean folder
  `hooks: 11 | plugins: 0`, pipe pid 13960; `focus command-input=ok`, `PASS sections=9 ...
  events=8 state=Running panels=0 artifacts=9 export=ok ping=ok eval=none`), archive
  `devconsole-session-0.7.0-live.ndjson` (74,793 B / 55 lines); replay selftest PASS; visual
  captures of Dashboard/Help Spectre tables. Evidence 0.6.0 remote attach (loopback `127.0.0.1`, clean game folder `hooks: 11 |
  plugins: 0`): `gtabridge-2026-12-17_104828.log` (observe, policy rejections tp/snapshot/eval,
  selftest `PASS ... artifacts=0 export=ok ping=ok eval=none`, archive 76,171 B / 61 lines),
  `gtabridge-2026-12-17_105434.log` (control, tp/snapshot ok, eval rejected, selftest `ping=ok
  eval=none`, archive 75,641 B), `gtabridge-2026-12-17_105738.log` (full + eval, `Player.Local.Health
  => = 100` compiled 763 ms, wrong token -> `authFail`/`remote auth failed` without token,
  selftest `ping=ok eval=ok`, archive 76,830 B / 67 lines capability `eval`, `["= 100"]`, env
  `TOKEN=<redacted>`); wrong pin covered by Core TLS test; two-machine LAN not physically tested.
  Earlier evidence: `gtabridge-2026-12-17_100943.log` (eval enabled, host pid 2664,
  `hooks: 11 | plugins: 0`, `eval started ... Player.Local.Health`, `eval compiled in 289 ms`,
  `eval ok ... => = 100`, live selftest `sections=9 ... state=Running panels=0 artifacts=9
  export=ok ping=ok eval=ok`, 61-line archive with capability `eval`), `gtabridge-2026-12-17_101026.log`
  (eval disabled, no warning, capability list without `eval`, selftest `... ping=ok eval=none`,
  55-line archive), `gtabridge-2026-12-17_085952.log` (0.4.0 artifact probe + panel + replay),
  `gtabridge-2026-12-16_234224.log` (panels/`--list` pid 12804),
  `gtabridge-2026-12-16_230701.log` (record/replay/export), `gtabridge-2026-12-16_222635.log`
  (autotest commands=14, live Dashboard). Deliverables: `artifacts/GTABridge.DevConsole-0.7.0.zip`
  (36.4 MB, SHA-256 `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`),
  `artifacts/GTABridge.Studio-0.4.2.zip` (SHA-256
  `CD32DB3DC16D78088655366BB23237A05315162F7F72BB1C1A94C2053EEA1A23`) + Setup copies; docs
  `docs/devconsole.md`, `docs/devconsole-remote.md` (remote TLS design/contract implemented in
  0.6.0); packaging/CI `pack-console.ps1`, `release.ps1`, `.github/workflows/ci.yml` `devconsole`
  job.

- **Studio 0.4.2 (2026-12-16): new projects always use the latest available and work with Designer; DevConsole button.**
  The version catalog merges the local `Documents\GTABridge\artifacts` packages (or
  `GTABRIDGE_ARTIFACTS`), creation installs the newest local template (`GTABridge.VC.Templates::1.6.0`
  with `--nuget-source`), passes `--Artifacts` when the feed is not the sibling default, and adds a
  reference to the sibling `UiKit\UiKit.csproj` (project output carries the latest `UiKit.dll`, 0.9.5).
  Studio's **Design** button creates `MainForm` through Designer `--new-form` when the project has no
  form yet, and Designer lookup also finds a sibling `GTABridge.Designer-<version>` folder (the Setup
  layout). 0.4.2 adds the **DevConsole** button (toolbar + Game tab) for the selected/running game with
  a clear install hint when missing; 181/181 Studio tests (9 `DevConsoleLauncherTests`) and 181/181
  Designer tests green; verified end to end with a fresh
  Studio project outside `Documents\GTABridge` resolving `GTABridge.VC 1.6.0`, building UiKit 0.9.5
  into its output and Designer 0.2.6 opening the new form.

- **Phase 11 closed (2026-12-14): 11.1-11.5 verified in game; SDK 1.6.0, 351 tests.**
  **11.4 generic combat helpers:** `CWeapon` adds the VC fire methods (`Fire` 0x5D45E0,
  `FireFromCar` 0x5D44E0, `FireMelee`, `FireInstantHit` 0x5D1140, `FireShotgun`, `FireProjectile`
  0x5CCF90, `FireAreaEffect`, `FireSniper`, `TakePhotograph`, `FireM16_1stPerson`,
  `FireInstantHitFromCar`, `LaserScopeDot`, `AddGunshell`, `DoBulletImpact`, lifecycle/update and
  static helpers); `CProjectileInfo.MaxProjectiles = 32`; `CBulletInfo.TryAddBullet` exposes the
  native boolean while `AddBullet` stays void. The easy layer adds `Combat.Fire`/`FireFromCar`,
  `Crosshair` over `CWeaponEffects` (show/clear/visible/position/color/size/rotation),
  `Bullet` and `Projectile` live-slot structs (`Count/All/ForEach/At/TryGetAt`, `Spawn`, and
  battle-tested `RemoveAll`/`RemoveDetonators`) plus `GameplayRuntime.EntityFromPointer` for
  resolving raw creator/source pointers through the entity pools. `CWeapon.FireProjectile` for
  the player only launches while an aiming camera mode is active (e.g.
  `Camera.Mode = CameraMode.RocketLauncher`) and returns false without it; the test arms and
  restores the camera. `CombatTests` (table sizes, inert defaults, guards, crosshair size); 351
  tests. Verified with `mimenu test 11.4-combat: PASS`
  (`gtabridge-2026-12-14_185835.log`: MP5 `Combat.Fire` clip 100->99, `FireInstantHit`,
  `FireProjectile` with camera armed, bullet/projectile spawn/track/remove and crosshair
  round-trip). **11.5 experimental drive-by/CarTurret probe:** `mimenu test
  11.5-driveby-turret: PASS` (`gtabridge-2026-12-14_190715.log`: Uzi drive-by left/right in an
  admiral clips 50->49->48, on-foot guard, car crosshair, rocket spawned with the car as creator
  and resolved back to `Car#769`). The experimental `CarTurretProbe` plugin (F8 arm/disarm, F9
  report; logs `[CarTurretProbe] shot=...`) lives outside the repo in
  `C:\\Users\\ete\\Documents\\GTABridge\\CarTurretProbe`, is not in the SDK release/NuGet and adds
  no CarTurret API: only the generic helpers ship. See §5.45-§5.46 of
  `docs/gameplay-implementacion.md`.
- **Phase 11 started (2026-12-14): 11.1 console, 11.2 camera and 11.3 save title verified in
  game (SDK 1.5.0, 346 tests at that cut).** `mimenu test 11.1-console: PASS` and
  `mimenu test 11.3-save-title: PASS` (`gtabridge-2026-12-14_180654.log`), `mimenu test
  11.2-camera-fov-aim: PASS` (`gtabridge-2026-12-14_180654.log`). The allocated console gets a
  GTABridge title, an ASCII banner, taller scrollback and ANSI/VT colours (levels, timestamp and
  `[Id]` context) with plain fallback (`GTABRIDGE_CONSOLE_STYLE=plain|color`, `NO_COLOR`,
  redirected output or no VT); the log file stays plain. `Camera.FieldOfView`/`ResetFieldOfView`
  rewrites `CDraw.FOV` after `CGame::Process` (range 20..150), `Camera.AimPoint`/`ResetAimPoint`
  wraps `CCamera.ThirdPersonChairMultX/Y` (0..1, defaults 0.53/0.40), `Camera.AimTarget` wraps
  `UpdateAimingCoors`, and `Camera.SetWeaponMode`/`ClearWeaponMode`/`IsFirstPersonWeaponMode` are
  backed by new `CCamera` wrappers (`AimingTargetCoors`, `PlayerWeaponMode*` at 0x700/0x708/0x70A,
  `SetNewPlayerWeaponMode`, `ClearPlayerWeaponMode`, `UpdateAimingCoors`,
  `Using1stPersonWeaponMode`, `Find3rdPersonQuickAimPitch`). `SaveGame` adds `Title` (lazy
  `C_PcSave::SaveSlot` detour that patches the title, zero padding and additive checksum and calls
  `PopulateSlotInfo`), `SetSlotTitle`, `SlotTitle`/`TryGetSlotTitle`, `GetSlotPath` and the pure
  `SaveFileFormat` reader/patcher (0x30-byte UTF-16LE description, 22 chars max, 0..7 slots). See
  §5.45 of `docs/gameplay-implementacion.md`.
- **Phase 10 closed (2026-12-14).** **10.1, common entity model and queries, implemented:**
  `Entity`/`EntityKind` (`Exists`, `Position`, `Model`, `Heading`, `IsOnScreen`, `Delete`,
  `AsPed/AsCar/AsObject`), `World.TryGetPed/Car/Object`, `TryGetEntity`,
  `Count(EntityKind)`/`Count<T>`, `Nearest*` and `Peds/Cars/ObjectsInSphere`, plus `Car` and
  `MapObject` `TryFromHandle/Count/All/ForEach/InSphere` and `MapObject.Model`. `IEntity` is
  deliberately out (casting these structs to an interface boxes them); `EntityKind` + `As*` is the
  allocation-free equivalent. **10.2, ped readable state, implemented:** getters that read the
  native flags directly (`IsFrozen`, `IsVisible`, `IsBleeding`, `IsInAir`, `IsLanding`,
  `IsRunning`, `IsAimingGun`, `IsPointingGunAt`, `IsLooking`, `IsTalking`, `IsFiringWeapon`,
  `HeedsThreats`, `StaysInSamePlace`, `CantBeDraggedOut`, `NeverTargeted`,
  `IsOnlyDamagedByPlayer`, `DrownsInWater`, `CanBeShotInVehicle`, `StaysInCarWhenJacked`,
  `KnockedUpIntoAir`, `HasFallenDown`, `HasMoneyFromScript`, `Proofs`, `ThreatSearch`, `Money`,
  `Accuracy`, `AnimGroup`, `Personality`), `PedThreat`/`PedProofs`, `GetWeapon(WeaponSlot)` and
  the `PedThreat` overloads of `SetThreatSearch` and `GameRules.Set/ClearThreatForPedType`. **10.2
  verified in game on 2026-12-13** (`gtabridge-2026-12-13_203522.log`): the player and the nearest
  ambient ped read correctly (`model=56 money=400 accuracy=60 personality=SensibleGuy threat=Gun,
  Explosion, DeadPeds`) and the freeze/visible/proofs/money/accuracy/threats round-trip returned
  `OK`, then restored. **10.1 verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_220831.log`, `mimenu test 10.1-entity: PASS: entity, ped, car and object
  queries, position, heading, delete and stale handles`): the player, a `male01` ped, an `admiral`
  and a `briefcase` were queried through the typed and untyped overloads, moved, deleted, and the
  stale handles rejected; the log also records the untyped `World.TryGetEntity(object handle=1) ->
  Ped` collision that makes the typed overload the correct call. **10.3, vehicle state and
  actions, implemented:** `Car.CreatedBy` (`VehicleOrigin`), `Appearance` (`VehicleAppearance`) and
  `IsAutomobile/Bike/Heli/Plane/Boat`, `IsLawEnforcement` through the native
  `CVehicle::IsLawEnforcementVehicle` (0x5B7D60; the `bIsLawEnforcer` bit is "chasing the player
  right now", not the classification), `IsWrecked`, `OccupantCount`/`IsOccupied`/`Occupants`/
  `ForEachOccupant`, `Burn()`, `Repair()`, `Damage(float)`, `PlaceOnGround()` (ground plus
  `CVehicle::GetHeightAboveRoad`) and `DoorState`/`IsDoorOpen` (`CAutomobile.m_aDoors`, 0x2BC; the
  angle, like `CDoor::IsClosed`, not `nState`); `CAutomobile.DamageManager`/`GetDoor`,
  `CVehicle.IsLawEnforcementVehicle`; `Car.SetModel` stays out. **10.3 verified in game on
  2026-12-13** (`gtabridge-2026-12-13_235104.log`, `mimenu test 10.3-vehicles: PASS`): the six
  families (`admiral`, `police`, `speeder`, `maverick`, `skimmer`, `pcj600`), occupancy, origin,
  appearance, law enforcement, colours, 1000→600→1000 health, `height above the road=0.99`, the
  front-left door opened by the ped entering and closed by `CloseDoors`, the boot opened by
  `PopBoot`, and the wreck after `Explode`. **10.4, objects, implemented:** `MapObject.IsStatic`,
  `HasCollision`, `Damage(float)` and `Break()` through the native `CObject::ObjectDamage`
  (0x4E0990). VC keeps **no object health**: the hit only applies the `data/object.dat` effect
  when `amount * multiplier > 150`, so `Break()` is a 1000 hit and the result is checked through
  `HasCollision` (the destroyed object stays in the pool). **10.5, population and world,
  implemented:** `Pickup.Count/All/ForEach/TryGetAt/Slot/IsActive/Model/Position` over `aPickUps`
  (the handle is `slot | (m_nIndex << 16)` and the layer rebuilds it so `Remove` validates),
  `CarGenerator.Count/MaxGenerators(185)/At/TryGet/All/ForEach/Model/Position/IsEnabled` over
  `aCarGenerators` (0xA0DC94) and `NumOfCarGenerators` (0x975360), `ZoneInfo.PedGroup`/
  `Zone.PedGroupAt` (`CZoneInfo.pedGroup`, 0x42), `World.PreviousWeather`/`ForcedWeather` and
  `Weather.None` (-1). `Population.PedGroup` stays out (no verified `ms_pPedGroups` address;
  `Zone.SetGroup` is the route), blips are not enumerable (the handle needs its counter) and VC has
  no `Stats.GetStatValue(index)`. **10.4 and 10.5 verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_092603.log`, `mimenu test 10.4-objects-world: PASS`): a `woodenbox` was
  static with collision, survived `Damage(50)` and lost collision with `Break()`, the player's zone
  carried its `PedGroup`, the weather was forced to `Foggy` and restored (`forced=None`), a $100
  pickup was found by slot (`handle=131072 slot=0 actual=0`) and a generator created with `admiral`
  was appended at index 0 and disabled. **10.6, player, mission and camera, implemented:**
  `Player.CurrentWeapon` (the active slot of `CPed::m_aWeapons`, 0x408/0x504, not the opcode),
  `Vehicle` (alias of `CurrentCar`), `Zone` (`ZoneInfo`), `IsOnMission` and
  `MaxHealth`/`MaxArmour` (`CPlayerInfo` 0x143/0x144); `Mission.IsActive` through the native
  `CTheScripts::IsPlayerOnAMission` (0x44FE30), `Mission.Name` (the active mission thread), the
  `Start(index)`/`End()` aliases and `SetObjective`/`ClearObjective` as the `Text` help box;
  `Camera.Mode` (`CCam::m_nCamMode`) and `Camera.Target` (`CCam::m_pCamTargetEntity` as `Entity`).
  VC stores no mission names (the `main.scm` table only has offsets and `CRunningScript::Init`
  writes `"noname"`) and `MISSION_HAS_FINISHED` only acts inside a mission script, so
  `Mission.Finish`/`End` from a plugin are documented no-ops. **10.6 verified in game on
  2026-12-14** (`gtabridge-2026-12-14_094600.log`, `mimenu test 10.6-player-mission-camera: PASS`):
  `money=0 wanted=0 health=100/100 armour=0/100 zone='STREET3' weapon=Unarmed`, the admiral as
  `Vehicle` (handle 769), `Camera.Mode=CamOnAString` with `Camera.Target=Car#769`, the mission flag
  raised at `$8585` (`IsActive=true`, `Name=''`) and cleared again, and the objective help box.
  **10.7, audio, FX, text and HUD, implemented:** typed `FrontEndSound` (there is no
  `PLAY_FRONTEND_SOUND` opcode: `Audio.PlayFrontEndSound` calls `cDMAudio::PlayFrontEndSound`,
  0x5F9960, with the `eSound` ids) and `ScriptSound` overloads of `PlaySfx`/`PlayLoop`; typed
  `Explosion`, `Corona`, `WeaponshopCorona`, `MovingParticle` (`ParticleObject`) and
  `Particle` (`ParticleType`, the `tParticleType` table of `CREATE_SINGLE_PARTICLE`, new 83-value
  enum); `Text.LoadMissionText(string)` with the `HasMissionTextOffsets` guard; and typed HUD
  `Flash(HudObject)`, `ShowTimer(int, bool, GxtKey)`, `ShowCounter(int, CounterDisplay, GxtKey)`
  and `ShowNthCounter`. **`LOAD_MISSION_TEXT` is a trap:** `CText::LoadMissionText` can spin
  forever when the name is not a mission table declared by the loaded `main.scm` (the first 10.7
  pass hung there, `gtabridge-2026-12-14_100140.log`), so it is documented and never called
  blindly. `FLASH_HUD_OBJECT` only sets `CHud::m_ItemToFlash`: radar flashes visibly, health and
  armour are subtle at full values. **10.7 verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_101345.log`, `mimenu test 10.7-audio-fx-hud: PASS`): script sound and
  loop (`Sound(257)`), the four menu beeps, the mission slots, `M_PASS`/`HELP1`, the grenade and
  mine explosions (protected player, health 100), `ParticleType.Smoke`, `PavementSteam`, the
  coronas/gun flash and the HUD timers/counters/radar. 322 tests. **10.8, quality and docs,
  verified in game on 2026-12-14:** every handle wrapper (`Ped`, `Car`, `MapObject`, `Entity`,
  `Pickup`, `CarGenerator`, `Blip`, `ScriptFire`, `Sound`) stores the
  `GameEvents.GameGeneration` it was built in, so `Exists` is false after `InitGame`/`RestartGame`
  even when the engine reused the slot and address; `World.Nearest*` no longer allocate a
  closure/delegate; `Fx.Particle` (0..82), `Fx.MovingParticle` (0..21), `Hud.Flash(HudObject)`,
  `Audio.PlayFrontEndSound`, `Mission.LoadAndLaunch` and `Text.LoadMissionText` are guarded with a
  `GameplayException` and a fix. Docs §5.44, the easy-layer recipe and 8 `QualityTests` (330
  tests). `mimenu test 10.8-quality: PASS` (`gtabridge-2026-12-14_103842.log`: kitchen-sink demo,
  8/8 guards and 10,088 B/sweep) and `mimenu test 10.8-staleness-save: PASS`
  (`gtabridge-2026-12-14_105222.log`: ped/car/object/pickup/Entity rejected after a load).
  **Phase 10 is closed.**

- **Phase 9 closed (2026-12-13).** The easy layer can order an existing entity but cannot
  enumerate, classify or control the population. **Phase 9** adds `Ped.All/ForEach/InSphere`,
  `Ped.Type/Origin/Is*`, `Population` (density, caps, forced type, spawn suppression, persistence),
  `Ped.SetModel` and spawn events; **Phase 10** completes the easy layer with world queries,
  readable state, typed values and the same pattern for cars and objects. Plan in `PLAN.md`
  §2.9-§2.10, backlog in `TASKS.md`. **9.0-9.2 implemented and verified in game
  (2026-12-13, `gtabridge-2026-12-13_115707.log`): `Ped.SetModel` on 10 ambient peds including
  cops, `NUM6` restore, `NUM8` queries all OK and `NUM9` rejecting a vehicle model, without AV.**
  **9.3 implemented** (`Population`: `AddToPopulation` detour for `Spawning`, `ClearAmbient` via
  `CPopulation::RemovePed`, `ApplyPersistent` on `InitGame`/`RestartGame`/`MissionEnd`, 275 tests);
  its first in-game passes confirmed the detour (`gtabridge-2026-12-13_124027.log`) and exposed
  four bugs, all fixed: `ForcedType = Cop` crashed the engine (`CCopPed` expects a subtype 0..5,
  the ped kept model -1 and `CWorld::Add` faulted; `crash-20261213-124013`), `ForcedType =
  Emergency`/`Fireman` also crashed because those constructors switch to model 5/6, which the
  population never streamed (`CPed::SetModelIndex` on a null clump; `crash-20261213-131942`), so
  `ForcedType` now only accepts the types that keep the zone model, the `mimenu` *Forced type*
  dropdown listed 8 labels while the code had 16 types (so `Gang 8` forced `Prostitute`), and
  `IsPlayerFriend` (`bScriptPedIsPlayerAlly`, 0x156 bit 4) was set on every ped, which made
  *Zombies* and `ClearAmbient` no-ops. **9.4 started:** a detour on `CPopulation::AddPed` (0x53B600),
  active only during `AddToPopulation`, applies `Population.ForcedType` (so gangs spawn again and
  the engine variable is no longer written) and the new `Population.ModelOverride` (every new ped
  with that model: persistent zombies), and replaces model 0 (PLAYER1) to stop the player clones
  seen with `Criminal`. A forced type also brings its skin from `data/default.ide`: the setter keeps
  the gang/criminal/prostitute models loaded and the detour alternates them (`TypeModelNames`,
  `ForcedTypeModels`), so `Criminal`/`Gang 1` really fill the street; civilians and `Gang8`/`Gang9`
  keep the zone skin and `ModelOverride` wins. Verified in game on 2026-12-13
  (`gtabridge-2026-12-13_150314.log`: `GANG1` 83/84, `GANG4` 89/90 and `Criminal` 30/48/73, no AV).
  **9.4 events implemented:** `PedSpawning` (pre, `PedSpawn` with a validated `Type`/`Model`
  replacement), `PedSpawned` (post, the real `Ped`) and `PedRemoved` (inside `RemovePed`, before the
  ped disappears); `mimenu` queues new zombies from `PedSpawned` and calls `KillPlayer` on the next
  tick. The events install their detours lazily, run on the game thread and have no cancellation
  (`Spawning = false` is the switch). `PedSpawned` is verified in game (2026-12-13,
  `gtabridge-2026-12-13_152735.log`: 1500 spawns, `zombie spawn N -> attack`); `mimenu` now logs the
  first `PedSpawning`/`PedRemoved` events of each session so the next pass covers them. **The
  `mimenu` Tests queue closed the remaining Phase 9 evidence on 2026-12-13**
  (`gtabridge-2026-12-13_214113.log` and `_220831.log`): `9.2-classification` (`ambient peds=13 with
  Random origin=13`), `9.4-spawn-events` (`PedSpawning`/`PedRemoved` observed) and both empty-city
  runs, `9.3-empty-city-save` and `9.3-empty-city-mission` (`empty for 5 min after a save load/mission
  end`, with `AddToPopulation suppressed 9000 times` and no AV). The mission variant raises
  `MissionStart`/`MissionEnd` through the mission flag instead of launching a mission. **9.6 closed
  in game on 2026-12-13** (`gtabridge-2026-12-13_225917.log`): `mimenu test 9.6-zombies-save: PASS:
  zombies survive a save/load (loads=1, spawns=15, attacks=15, model=7)`; the horde saved during the
  test was still there after the load and the new ambient peds spawned as male01 and attacked. The
  test protects the player, restores the population and leaves male01 loaded (the plugin keeps it),
  and `mimenu`'s start-up now pumps the model with a 15 s cap instead of `Streaming.LoadModel`,
  because a throw there stopped the coroutine (and with it the test queue) for good. The guide's
  §5.4 opcode table was corrected against `docs/comandos-vc.md`: it carried the San Andreas opcodes
  (`SET_PED_DENSITY_MULTIPLIER` is `03DE`, `FORCE_RANDOM_PED_TYPE` `03DF`, `CREATE_SWAT_ROPE`
  `0503`, and the same shift in the rest of the table).
  **`mimenu` has a Population tab** (density/caps/forced type, *No pedestrians*, *Zombies*,
  *Restore*, live counts) and logs every action at `INFO`.

- **English translation (2026-12-07).** Every source comment and every XML/IntelliSense doc is in
  English. The site still publishes `/` (Spanish) and `/en/` (English) from the same sources: 30
  pages in `docs/web/content/en/`, 21 guides in `docs/en/`, the full English API reference (399
  types, 5,902 members, 4,957 parameters and 236 returns) generated from the code, and the
  `gen-api`/`build-static`/`check-i18n --strict` flow in CI. The Spanish API reference is preserved
  from `docs/web/i18n/api.es.json`, an overlay applied on top of the English XML docs, so `/` does
  not regress. Studio generates its samples in the active language and its errors/progress go
  through `Localization.M(es, en)`; `GameplayException`, SDK warnings and demo/sample logs are in
  English. READMEs, the template and NuGet metadata are in English, and so are the root documents
  (`AGENTS.md`, `PLAN.md`, `TASKS.md`, `CHANGELOG.md`) and the release notes. Remaining: the
  technical/style review and browser QA. See [`docs/i18n.md`](docs/i18n.md).

- **1.0.5 (2026-12-07).** English is now the **source language** of the code and the site is built
  from it. Also fixes the flash of unstyled content on the static pages (`build-static.js` now wraps
  the prerendered body in `<article class="doc">`, exactly like hydration). 187/187 SDK tests and
  146/146 Studio tests; CI and Pages green. Release `v1.0.5` **published** as the only one (it
  replaces `v1.0.4`, withdrawn), with Studio 0.4.0, the loader, the zip and the two `.nupkg`. No API
  or behaviour changes.
- **1.0.4 (2026-12-06).** Adds `GTABridge.Gameplay.ScriptGlobals`: validated access to the `$n`
  globals of `main.scm` (`GetInt`/`SetInt`/`GetFloat`/`SetFloat` and the `Try*` variants, with
  `VariableSpace`/`LastSlot`/`IsValidSlot`/`IsSafeSlot`), named handles (`ScriptVariable`,
  `ScriptBindings` in the `SCM.bind` style) and a per-process registry to claim slots (`Claim`)
  without collisions between plugins. 187/187 tests and **verified in game** with
  `VCGlobalVarDemo` (`gtabridge-2026-12-06_225648.log`: `$8584` created and read back with value 3,
  `varSpace=51204`). Release `v1.0.4` **published**; the `.nupkg` files are in `artifacts/` and
  attached to the release, still to be uploaded to nuget.org. Details in §5.36 of
  `docs/gameplay-implementacion.md`.
- **1.0.3 withdrawn from GitHub (2026-12-06).** The release and tag were deleted; its 1.0.3
  packages remain on nuget.org. Fix for the lifecycle when returning to the menu: `ExitGame` is
  `CGame::Shutdown`, which also runs when leaving a session (not only when closing), and `Script`
  only listened to `RestartGame` (loading a save) while a new game raises `InitGame`. `Script` now
  listens to both, does not unsubscribe on `Shutdown`, and uses `GameEvents.GameGeneration` as a
  safety net. `Game.IsShuttingDown` returns to `false` on `InitGame`/`RestartGame` (before, it left
  `Game.Hud.Print`, `Game.SpawnVehicle`, `GameMouse` and `UiMode` inert forever). 162/162 tests and
  **verified in game** (`gtabridge-2026-12-06_202926.log`). **1.0.2 was withdrawn** (release and
  tag deleted; NuGet only allows unlisting). Details in §5.35 of
  `docs/gameplay-implementacion.md`.
- **Renamed to GTABridge (2026-12-05).** The project is no longer called GTASDK.NET: namespace
  `GTABridge`, assembly `GTABridge.dll`, packages `GTABridge.VC` and `GTABridge.VC.Templates`,
  template `gtabridge-plugin`, folder `<game>\GTABridge\`, loader `GTABridgeLoader.asi` and
  `GTABRIDGE_*` variables. It breaks existing mods (pre-1.0, a deliberate decision). Historical logs
  keep the `gtasdk-` prefix as evidence and the README explains the lineage from
  `EightyVice/GTASDKNET`.
- Phases 0–8 of the modernization are closed. Phase 8 (modder experience) was **validated in game**:
  M1, M2.1–M2.5 and M3.1–M3.4 (dev loop, `[Id]` prefix in the log, `Diagnostics.Once`, real shutdown
  of `IPlugin`, declared keys with conflict warnings, guided smoke with save/load and Busted on a
  `main.scm` without cutscenes; `Game.SpawnVehicle`, `Game.Hud`, `LogOverlay` and the new template
  tested with `VCVehicleSpawner` J/K/L/O).
- Full VC coverage with respect to plugin-sdk (199 headers, blocks 1–18), verified in game with the
  smoke and the sample mods.
- **`GTABridge.Gameplay`** (Sanny-style command and script layer on top of the wrappers): Phase 0
  **validated in game** (opcode bridge, `Model`, `Streaming`, `Ped`, `Car`, `Script`/`Wait`, blip and
  cleanup) and Phase 1 **validated in game** with `VCGameplayDemo` (`Player`, `Sphere`, `World`,
  `Clock`, `Text`/`Hud`, `Territory` with area on radar/map and capture, and `Car` with explicit
  streaming; full cleanup with **U**). Phase 2 **closed in game**: `MissionScope` with automatic
  per-script cleanup, `Roads` and `Zone` validated with **R** (taxi, node with heading, cleanup after
  6 s and `STREET3`/`LEVEL_BEACH` zone). Batch **B** of `VCGameplayDemo` became **`Verified`** in
  game (demo 0.4.6): `Gang` (9 slots), `Txd`, `Phone` (5 presses with ring and shake synchronized),
  `Garage` (`open=True closed=True`) and `Restart`, without an access violation. The cabin ring turned
  out to be the 1880 ms phase of `CPhoneInfo::Update` (§5.22), not handle reuse. Demo **0.5.3** adds
  the special-vehicle batch with **V** (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`) and was **`Verified`** in
  game on 2026-12-03. In 0.5.2 the helicopter, the `deaddodo` and the tank were already fine; 0.5.3
  fixed the boat, which spawned under the map because water was detected as "no ground" (§5.26 of
  `docs/gameplay-implementacion.md`). The Phase 1 catalog (`MapObject`, `Pickup`, `Stats`, `Audio`,
  `Fx`, `Camera`, extended `Hud`) became **Verified** with tour **G** of `VCGameplayDemo` (log and
  visual confirmation). `VCTerritory` was withdrawn as a mod. See
  [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md).
- Performance measured in game: **3176 B/frame** with 6 plugins loaded (gate: < 64 KB/frame).
- Discarded by decision: real hot-reload (without an isolated AppDomain an assembly cannot be
  reloaded; `dev.ps1` is used instead), closing hooks in `ExitGame` and replacing `EasyHook` (no
  measured failure). Details in [`PLAN.md`](PLAN.md) §1.1.
- **Phase 6 — GTABridge Designer closed (2026-12-09):** a 32-bit
  design host for GTABridge forms, with the `UiKit` toolbox built in, no assembly hiding and a live
  preview of the real form. **D1.0-D1.18 done**: `tools/Designer/`
  (`GTABridge.Designer.Core` net48, `GTABridge.Designer.exe` x86 and DPI-unaware,
  `GTABridge.Designer.Tests`; 128 tests green, PE `0x014C`). `ProjectHost` builds the plugin and asks
  MSBuild for `TargetPath`, `AssemblyResolver` loads its dependencies from that output, and
  `DesignHost` + `DesignerToolbox` open the compiled form on a `DesignSurface` with the `UiKit`
  controls; `DesignerPropertyGrid` + `DesignerEventBindingService` give the properties/events tabs,
  `Style`/`Items` editors and change tracking (`IsModified`). **Save** (`Ctrl+S`) compares a
  `DesignerSnapshot` taken at load with the live form and patches only the changed statements in the
  `*.Designer.cs` (properties, renames, added/removed controls and the `Controls.Add` order), so an
  untouched form is byte-for-byte the same. **Event wiring** writes the `+=` line and the handler
  method in the code-behind as soon as a handler is picked (or an event row is double-clicked),
  keeping both files' encoding and line endings; `ShowCode` opens the method. **Editing** makes the
  constructor's controls designer-owned (they were `InheritedReadOnly`), so the grid, the selection
  handles and the standard commands work: drag/resize with snap lines, arrows/`Shift`/`Ctrl`, align,
  size, spacing, z-order, cut/copy/paste/delete and undo/redo (property changes, add/remove and
  z-order). **Preview** (`F5`) shows a second instance of the compiled form as a borderless child
  in a panel, without the design grid, and `Sync` copies the current designer values (including
  added/removed controls and z-order) so unsaved edits show at once. It is **interactive**: a tab
  switches with a click, a toggle toggles and the plugin's handlers run, like the real form;
  `View > Run handlers in preview` turns them off (mouse, wheel and keyboard are swallowed per
  control) for a pure layout check. A constructor that throws leaves `DesignerPreview.Error`
  and the design canvas stays. **Studio integration** adds a **Design** button: `DesignerLauncher`
  finds `GTABridge.Designer.exe` (configured, next to Studio, a `Designer` folder, the `PATH` or the
  repository build), picks the single `*.Designer.cs` or asks which one, and starts it with
  `--project/--form`; `StudioSettings.DesignerPath` pins it in Settings. `pack-designer.ps1` publishes
  the x86 zip (PE `0x014C` checked), `release.ps1` attaches it and CI builds, tests and packs it. The
  gated tests loaded `MiUI.MiForm` and `UITest.MainForm`,
  round-tripped their files, wrote a changed property to a copy, replaced `btnClose.Click` in another
  copy, moved `btnClose` in another and previewed the real form. **D1.9** closed the phase in game:
  the real `MiUI` form was edited in the GUI (`titleBar.Title` and a moved `lblHint`), **Save** wrote
  exactly those two statements, `dotnet build -t:Deploy` compiled and deployed it, and **NUM9** in
  game showed the new title and the moved hint with the settings tab working
  (`gtabridge-2026-12-09_185742.log`); the sample was then restored and redeployed. **D1.10** closed
  the kit side: `UiKit` 0.2.0 adds the real **`UiTabControl`** with `UiTabPage` children (a `Panel`,
  not a `UserControl`, so each page is edited in place), six styles (`Segmented`, `Underline`,
  `Pills`, `Folder`, `Boxed`, `Rail`), **`UiInput`**, **`UiStepper`**, **`UiBadge`** and
  **`UiDivider`**, and shape-based variants in every existing control (`Raised`, `Notch`, `Timeline`,
  `DayNight`, `Traffic`, …). `UiTabControlDesigner : ParentControlDesigner` handles the click on the
  strip so the designer switches pages, and the non-selected pages are clipped with `Region` so
  **Save** after walking the tabs writes only `SelectedIndex` (no `Visible`/z-order noise). Verified
  in the designer (`UiKitDemo`: *Ajustes* switched with a click; `UITest`: *Ajustes* switched, the
  toggle inside it was selected and **Save** wrote one `SelectedIndex` statement) and in game
  (**NUM0** opened `UITest` with the *Acciones*/*Ajustes* pages and both
  worked; `gtabridge-2026-12-09_193113.log`); `UiKitDemo.exe gallery` shows every variant. **UiKit
  0.4.0** (D1.11/D1.12) gives every control its own colors (`SurfaceColor`, `BorderColor`,
  `TextColor`, `MutedColor`, `AccentColor`, `OnAccentColor`, `TrackColor`, `KnobColor`, `FillColor`,
  `HoverColor`, `PressedColor`, `DisabledColor`, `SelectionColor`, `GlowColor`, `ShadowColor` and
  `HighlightColor`) that follow `UiTheme` until the mod changes one, plus three more styles per
  control (13 button variants, 10 cards, 9 progress bars, 8 lists/sliders/tabs, …) and
  `AnimationEnabled`/`AnimationDuration`/`AnimationEasing` (the hover, press, toggle, progress and
  per-row hover animations now really tween: the shared animator used to start every channel at the
  destination). The **2026-12-10 follow-up** closed the three rough edges found with
  `MENUTEST`: a second **Save** no
  longer duplicates the controls added since the load (baseline refresh plus a writer guard); pages
  are added, removed and renamed from the **Control** menu and the **`TabPages`** dialog, with two
  default pages when the control is dropped; and the preview pairs by a unique snapshot **Key**, so
  unnamed or duplicate-named controls no longer disappear. The preview is also **interactive** now:
  a real `UiTabControl` switches page with a click, a toggle toggles and the handlers run;
  **View > Run handlers in preview** switches back to the read-only mode when a handler that
  expects the game must not run. Verified with `MENUTEST` in the designer and in game
  (`gtabridge-2026-12-10_114726.log`); 109 designer tests green. **0.1.1** repacks the designer
  zip: the `0.1.0` artifact was packed seconds before the interactive preview landed, so whoever
  downloaded it got the old read-only preview (the form painted, but tabs and toggles did
  nothing). The title bar and the status bar (`interactive, handlers run`) now tell the builds
  apart. **0.1.2 fixes Save after deleting a container:** a page's `Controls.Add` line belongs to
  the tab control and to the page, so it was recorded twice and the save failed with
  `Two edits overlap at offset 2769`; each line is removed once now, and the gated test deletes
  `MENUTEST`'s `UiTabControl` and saves a copy. **0.1.3 adds the settings dialog** (`File > Settings...`,
  `Ctrl+,`): build configuration, design grid (show/snap, 2–64 px, snap lines, smart tags), property
  order, confirm-on-close, preview handlers and remembered window layout, persisted in
  `%APPDATA%\GTABridge\Designer\settings.ini` (plain `key=value`, validated on load) and applied to the
  live canvas through `DesignHost.ApplySettings`; `GTABRIDGE_DESIGNER_SETTINGS` points at another
  file. **D1.16 adds UiKit 0.5.0**: `UiComboBox` (five styles, a floating list owned by the form,
  keyboard and wheel, outside-click close, `SelectedIndexChanged`/`DropDown`/`DropDownClosed`),
  `UiRadioGroup` (List/Pills/Segmented/Cards/Dots, one selected, animated dot), `UiAccordion`
  (Card/Underline/Filled/Ghost/Accent, a real container whose children sit under the header and
  whose body is clipped with a `Region`, with **Expand**/**Collapse** verbs) and `UiToolTip`
  (Bubble/Card/Accent/Outline/Dark, `SetToolTip`/`ShowFor`/`ShowAt`, above or below, click-through
  `HTTRANSPARENT` and a design-time sample). The checkbox was left out on purpose: `UiToggle`
  already has the `Check` style. The catalog, the gallery and `UiKitDemo.exe controls` show them,
  and four gated `UiKitControlsTests` checks plus a fifth for the fonts cover the toolbox, the
  unchanged catalog round-trip, dropping and saving each control and the live behavior. **D1.17
  adds private fonts**: `UiFonts` loads
  `.ttf`/`.otf`/`.ttc` with a `PrivateFontCollection` (no installation), the default folder is
  `Fonts` next to `UiKit.dll` (`<GTA>\GTABridge\Fonts`; the project output in the designer),
  `GTABRIDGE_FONTS` overrides it, and `UiTheme.Title`/`Body`/`Small`/`Mono` are writable so
  `UiFonts.Create` can be applied before the menu is built. `UiKitDemo\Fonts` proves it with
  Silkscreen in a real form and in the designer. **0.1.4 fixes the first save on a form without
  fields**: creations no longer get a blank line each (they go at the first statement's line) and
  the fields are written above the class brace with its indentation; authoring the `MenuDemo`
  example exposed it. **0.2.0 (2026-12-11) adds New form**: `File > New form...` (`Ctrl+N`), a
  toolbar button and `--project <csproj> --new-form <Name> [--folder <dir>]` write `<Name>.cs` and
  `<Name>.Designer.cs` (Visual Studio template: WinForms defaults, namespace from `RootNamespace`
  plus the folders, UTF-8 without BOM, CRLF, empty fields block) inside the project, build and open
  it, so a menu no longer starts with hand-written files; the folder must be inside the project
  folder and `DesignerFormScaffold` says why. **162 designer tests and 158 Studio tests green.**
  Verified with `mimenu` (GUI dialog and CLI, form loaded on the canvas). The first real use
  exposed two rough edges, both closed: the toolbox titles itself `Toolbox (WinForms only)` and the
  status says what is missing when the project has no control library in its output (a new form in a
  project without the `UiKit` reference showed only the WinForms controls), and the form type is
  resolved by **namespace + class** from the `*.Designer.cs` instead of the class name alone, so two
  `MainForm`s in different folders no longer load each other. **Designer 0.2.0 loads the assemblies
  from a shadow copy** (`AssemblyShadow`, `%TEMP%\gtabridge-designer-shadow`): the files in `bin\`
  stay free, so `dev.ps1` rebuilds and deploys with the designer open (it used to fail with
  `MSB3026`/`MSB3027`); designing a new build still needs a restart. 177 designer tests.
  **Designer 0.2.1** saves the form's size: `ClientSize` is `[Browsable(false)]` on `Control`, so the
  snapshot never captured it and a form resized in the canvas reopened at its old size; it is now
  captured explicitly for the root (and the preview uses it too). **Designer 0.2.2** adds
  `File > Fonts folder...` and `%APPDATA%\GTABridge\Designer\Fonts` (`GTABRIDGE_DESIGNER_FONTS`
  overrides it): the folder is added to `GTABRIDGE_FONTS` before the form loads and its
  `.ttf`/`.otf`/`.ttc` files are copied to `<output>\Fonts` on every build, so a downloaded font
  that is not installed shows on the canvas, in the preview and in the game after `Deploy`.
  **UiKit 0.8.0** adds a `Square` style (straight corners, no radius) to the controls that only had
  rounded boxes (`UiButton`, `UiCard`, `UiInput`, `UiComboBox`, `UiStepper`, `UiAccordion`,
  `UiToolTip`, `UiProgress`, `UiSlider`, `UiRadioGroup`) and makes `UiBadge.Square` truly square.
  **UiKit 0.9.0** puts `FontFamily`, `FontSize` and `FontStyle` in the **UiKit** category of
  `UiControl` and `UiPanel`: the private family wins over the standard `Font` (hidden from the
  grid), `UiFontFamilyConverter` lists the folder's families first and `UiFonts.Refresh()` re-scans
  the folder when the dropdown opens, so a new `.ttf` appears without a restart. `UiLabel` is the
  label-like control with those properties, `TextAlign`, `UseMnemonic` and `AutoSize`; a property
  change repaints the canvas immediately and **Save** writes the string/float/enum to the
  `*.Designer.cs`. Only the one-time kit update needs a designer restart. **Designer 0.2.3** stops
  saving the colors a control derives from another one (`FillColor` from `SurfaceColor`, `TextColor`
  from `ForeColor`, the hover/press/disabled shades from the fill): the save wrote them as explicit
  values, so a `Click` handler that changed `SurfaceColor`/`ForeColor` at runtime stopped repainting
  anything. The writer asks `PropertyDescriptor.ShouldSerializeValue` before adding a property and
  still updates a statement that is already in the file; three tests cover it. **UiKit 0.9.1** fixes
  dropping controls on a `UiTabControl` from the toolbox: its collection sends the new control to
  the selected page and then the framework moved it with `SetChildIndex` on the tab control, which
  threw "child is not a child control of this parent" and the control vanished (or went back to the
  previous page). `TabPageCollection.SetChildIndex` applies the index in the page that holds the
  child (verified in the Designer: a `UiInput` dropped with the `Console` tab active is saved inside
  `uiTabPage5`). It also honors the `SelectedIndex` the `*.Designer.cs` writes before its pages, so
  the form reopens on the tab that was chosen instead of the first one. **Designer 0.2.4** makes the
  toolbox use the tab page that is on screen: when the selection is still a control of another page
  (or a nested `UiTabControl` inside a page that is no longer visible), `AddFromToolbox` selects the
  visible page first, so the new control no longer lands in the hidden page (which looked like it
  "went back" to the previous tab). **UiKit 0.9.2** hides the non-selected pages with `Visible`
  instead of `Region`: a clipped page still answered the designer's drag hit test, so a control
  dragged over the visible page could be reparented into a hidden one (`Console` → `Player`).
  `UiTabPage.Visible` is hidden from the designer snapshot, so walking the tabs still writes only
  `SelectedIndex`. **Designer 0.2.5** skips a property the control hides (`Visible` on
  `UiTabPage`) when the snapshot is taken, which is what keeps that hidden state out of the
  `*.Designer.cs` even though the tab control toggles it. **UiKit 0.9.3** fixes the `UiInput` caret
  after Backspace (the assignment had already clamped it, so the extra decrement left the last
  character to its right) and the SDK `Deploy` copies a plugin's `<output>\Fonts` to the game, so a
  private font that the Designer sees is not silently replaced by the fallback in the game.
  **UiKit 0.9.4** makes the `UiInput` type in the game: the `WS_EX_NOACTIVATE` menu window never
  receives `WM_CHAR`, so a low-level hook translates the keys and applies them to the field while
  it is the editing target, without swallowing them (the game and the mod's hotkeys keep them).
  **UiKit 0.9.5** stops a field from editing just because it opened: Windows Forms gives the focus
  to the first selectable control when the form is shown, and the hook then typed every game key
  without a click (a menu also reopened on the page that hosted that field). A `UiInput` only
  starts editing on a click in the game host (focus still works in a normal foreground window),
  hiding the menu ends it, and a click on any `UiControl`/`UiPanel` (buttons, tabs, lists, cards)
  or on the form background ends it too (`UiInput.BlurActive()` for a plain `Panel`/`GroupBox`).
  `mimenu` sets `TabStop = false` on its console input and forces `SelectedIndex = 0` and no
  `ActiveControl` on every open, so it starts on **Commands** with nothing capturing the keyboard.
  **Designer 0.2.6** adds **Window > Transparent background**: a top-level form cannot take
  `BackColor = Color.Transparent`, so it sets `TransparencyKey` equal to the background color, keeps
  the pair together when the color changes, saves both statements and paints a checkerboard on the
  canvas and in the preview. The SDK adds `UiWindow<TForm>.BackgroundOpacity`/`BackgroundColor`, a
  translucent, click-through veil window behind the transparent form, so the game shows through the
  background dimmed while the controls stay opaque (the background-only counterpart of
  `Form.Opacity`). 181 designer tests.
  **UiKit 0.6.0** (same day) fixes two things the real menu exposed: an empty `UiList` draws a muted
  `Sin elementos` outside the designer (the three rows of the canvas are a sample, not `Items`, so
  the preview and the game showed nothing) and `UiAccordion` grows/collapses pushing the controls
  below it, like a web accordion (`PushSiblings`, default `true`). **UiKit 0.7.0** (same day) closes
  the canvas side: the control's height is what you see, so a folded section measures its header,
  two sections stack without the upper one owning the empty space, and the canvas pushes the
  siblings like the game (a folded `Size` is saved with `ExpandedHeight`, and opening the form moves
  nothing). Verified with the gated suite against `UiKitDemo` and with `mimenu` in the designer.
  Next: §9 (publication and community).
- **Studio (closed, 2026-12-06):** **Phase 5 — GTABridge Studio**. **P0, P1 and P2 implemented and
  verified**: `tools/Studio/` (Core net8 + WinForms GUI + 160 tests), `pack-studio.ps1`, CI and the
  asset in `release.ps1`. **0.4.0 repacked (2026-12-11):** the zip shipped `GTABridge Studio 0.3.0`
  in the window title (a string hardcoded in `Localization`, never bumped). The title is built from
  the assembly's `FileVersion` (`Localization.Version`) and `pack-studio.ps1` fails if Studio and
  Core disagree, so it cannot go stale again; the exe now reports `GTABridge Studio 0.4.0`.
  P0 was tested in game from a clean install (logs
  `gtabridge-2026-12-05_181703.log`, `_181850.log` and `_182344.log`; `version 1.0.1`, `hooks: 11`,
  `loaded Demo`/`MiPlugin`, ped/blip and `MissionScope('Demo') closed`). P1 adds the **Game** tab
  (deployed plugins and enable/disable with `.disabled`), the **log tail** with `ERROR`/AV and a
  summary, the **Dev loop** and **Change version** with rollback; verified in the GUI with a
  temporary project; CI green (P0 `47577504123`, P1 `47582504934`). **0.2.1** fixes the
  `ObjectDisposedException` of *Add existing* (menu released on `Closed`) and was verified by adding
  a real `.csproj` from the dialog; CI green (`47584302861`). **0.3.0** (P2) adds the **samples
  gallery**, the **update check** against nuget.org, the **light/dark theme**, the
  **Spanish/English language** and persistence of both in `projects.json`; page at `/studio/` with
  real screenshots. **0.3.1** (2026-12-06) turns the gallery into **minimal skeletons** (empty = own
  `Plugin.cs` without logic; mission = `Script` + `Wait.Until`; vehicle = spawn a car; HUD = a
  counter) and only rewrites `Plugin.cs`. **0.4.0** adds the **empty skeleton base** to the wizard:
  `Plugin` (`VCPlugin, IPlugin`) or `Script` (coroutine with `Main`); the samples are still `Script`
  and headless mode accepts `--base plugin|script` (146 tests). The **easy-layer documentation** was
  published on 2026-12-06 (`docs/comandos-gameplay.md`, `/ref-comandos/`) with a three- or
  four-sentence introduction per class and the **637** wrappers generated with a full description
  (three- or four-sentence summary, parameters and return) in
  `tools/CommandGen/data/descriptions.json`; the site premiered the `/` home page and its own
  "workshop manual" theme (blue-green chalkboard, bone text, amber accent and headings in Newsreader
  with text in IBM Plex Sans and code in IBM Plex Mono, all three self-hosted). The site also
  publishes a **static per-page version** generated by `docs/web/tools/build-static.js` from the same
  pages: `<id>/index.html`, `<id>.md` at the same path, `api/<Type>/index.html` + `api/<Type>.md`,
  `llms.txt` (map), `llms-core.txt` (a short read), `llms-full.txt` (file), `sitemap.xml` and
  `robots.txt`. The hash SPA is no longer the only entry point: a crawler or a URL reader gets the
  content without running JavaScript. It runs in `pages.yml`/CI and the outputs are gitignored
  (except `index.html` and `api.json`). **A URL reader will not swallow a large file**: Gemini
  stopped at character 13,472 of `llms-full.txt` (138 KB), so `llms-core.txt` is the short read and
  pages are split only from 50,000 characters (the AFDocs threshold), between sections and never
  inside a code block. Do not recommend `llms-full.txt` to a chat: it is for agents with file
  access. `examples/PluginModular/` (several `.cs` files, NuGet and a menu with `UiMode`) is part of
  CI (run `47658046414`). **P2** was closed in Studio 0.3.0 (see `docs/studio.md`).
- **Release composition (2026-12-06).** `release.ps1` always attaches `GTABridge.Studio-<ver>.zip`,
  `GTABridge.Designer-<ver>.zip`, `GTABridgeLoader.asi` on its own and `GTABridge.VC-<ver>.zip` with
  `GTABridgeLoader.asi` at the
  root + `GTABridge\` (runtime, README and licenses). **Zero factory mods**: neither smoke nor test
  projects. `-Update -Publish` rebuilds and replaces the assets of an existing release; v1.0.1 was
  fixed in place on 2026-12-06 and that same day moved from Studio 0.2.1 to **Studio 0.3.0** (old
  asset removed and notes table updated; no `studio-v*` tag was created, Studio travels inside the
  SDK release). Release **v1.0.2** (2026-12-06) publishes the minimal template and **Studio 0.3.1**;
  its NuGet packages are left in `artifacts\` to upload them. The test mods left the site and the
  public guides; `examples/` is not documented as a sample either.
- **Phase 4 closed** (closure and modder experience). The **Sanny → GTABridge migration guide** was
  **published on 2026-12-05** (`docs/web/content/guia-migracion.js`, `/guia-migracion/`; examples
  compiled against the SDK outside the game). The **per-command `Verified` status** and the
  **per-family smoke** were **closed in game on 2026-12-05** (§6.17 of the log,
  `gtasdk-2026-12-05_133726.log`): `spec/verified.json` stores the evidence (**90 commands** with a
  log), `coverage.json` publishes `typed.commands` (`Generated`/`Ported`/`Verified`) and
  `GTABridge.Smoke.CheckFamilies` created/read/modified/deleted the families with an entity inside a
  `MissionScope` (7 entities, 0 models, no AV). The **site was reviewed on 2026-12-05** against the
  current API (quickstart/template with `dotnet`, tutorial and examples with
  `Game`/`Gameplay`/`MissionScope`, live keys) and the **performance budget** documented (64 KB/frame,
  configurable with `GTABRIDGE_SMOKE_MAX_ALLOC_KB`; reference 3,176 B/frame). **Offline onboarding
  was closed on 2026-12-05**: the template adds `artifacts\` as an extra source only if the folder
  exists (`Artifacts` parameter, no `nuget.config`), documented in `docs/build.md` §7–§8, quickstart,
  template, tutorial, `README` and the package READMEs; validated with an empty NuGet cache, inside
  and outside the repo, with 0 restore/build errors. **1.0.0 was published on 2026-12-05**
  (`GTABridge.VC` and `GTABridge.VC.Templates` indexed on nuget.org), with the public repo, Pages
  (`https://ete-okkk.github.io/GTABridge/`), Issues/Discussions and release `v1.0.0`. The junior
  test uncovered an EasyHook resolution bug on a clean install (the CLR did not look in
  `<game>\GTABridge\`); `Main.Init` now registers an `AssemblyResolve` and the fix ships as
  **1.0.1**. Verified without EasyHook at the root: `hooks: 11` and the vehicle is created.
  **Next task:** create the Discord, request the `GTABridge.*` prefix reservation and review the
  public documentation (§9). The project remains closed to contributions.
  The tutorial now creates the ped at `Player.Local.Position`.
  The **`dotnet new` template + loose `.cs` sample** was **closed in game on 2026-12-05**
  (`gtasdk-2026-12-05_121400.log`, clean sample): the `.cs` is compiled in memory, creates ped + M4 +
  blip and `MissionScope` cleans them up in 15.2 s (`Ped(invalid)`/`Blip(invalid)`). The
  **`gtabridge-plugin` template** became a **minimal skeleton** in 1.0.2 (2026-12-06): it generates
  `[PluginInfo]` + `VCPlugin, IPlugin` with empty `OnTick`/`OnDraw`/`Shutdown`, without the **G**
  demo, `MiMod.json` or `Settings`. Studio 0.3.1 writes that same `Plugin.cs` for *Empty*, so it does
  not depend on the installed version of the template package. The pass uncovered two real bugs,
  already closed: hot source loading did not resolve `GTABridge`, and the game clock moves backwards
  when loading a save and hung `Wait.Ms` (§5.34 of the log, `GameplayRuntime.MonotonicClock`);
  `Blip.Remove` also ignored handle `0`. §2.7.1 (typed models) was closed in game on 2026-12-05
  (`gtasdk-2026-12-05_102635.log`, demo 0.9.5). **Catalog Phases 0 and 1 closed in game**
  (2026-12-03: `gtasdk-2026-12-03_194603.log` on foot and `gtasdk-2026-12-03_195516.log` with a car,
  demo **0.7.1**): 38 Sanny classes → 36 types, with the 14 demo families exercised without an AV.
  Catalog Phase 2 later closed the 5 cutscene classes and left **810/828** commands with a class
  (**637 generated wrappers + 173 `CoveredBy`**) and **18 excluded** with a reason. **Phase 3**
  (`Mouse`/`UiMode`) was **closed in game on 2026-12-04**: core validated on 2026-12-03
  (`gtasdk-2026-12-03_212024.log`, demo **0.7.3**, key **X**: `Game.Mouse`, `Visible`/`Captured`,
  `UiMode`, gate in `CPad::UpdateMouse`, instant cursor, recentering and `CLICK: ...` for L/R/M and
  wheel). Demo **0.7.6** adds **N** to toggle `Captured` with the UI open (`ClipCursor`) and
  **M**/**Q**/**S** for the matrix (nested UI, 50 toggles and closure via `MissionScope`); it also
  **survives Wasted/Busted** (loop with a guard and wait for respawn). On 2026-12-04
  (`gtasdk-2026-12-04_085631.log`, `_090606.log` and `_091608.log`) `Captured`, the pause menu,
  `Alt+Tab` (clip released when losing focus and reapplied when returning), nesting, the 50 toggles,
  closure via `MissionScope`, Wasted with resumption, loading a save, **X**/**N** in a car and
  fullscreen were validated. **X** in a cutscene was closed on 2026-12-04 with demo **0.9.1**
  (non-blocking `F10` + `X`, `gtasdk-2026-12-04_204914.log`). **Phase 2** (cutscenes + CLEO parity)
  was **closed in game on 2026-12-04** (`gtasdk-2026-12-04_113654.log`, demo 0.8.1): 5 new classes
  (`Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`, `Debugger`) and native extras
  (`Car` gears/engine/lights, `Weapon`, `World` random and weather, `Streaming` vehicle name,
  `Camera.IsWidescreen`, `Ped.PlayAnimation`, `Pad.TestCheat`); 637 generated wrappers + 173
  `CoveredBy` = **810/828** commands with a class. Keys **E** (extras), **A** (cutscene from
  `cuts.img`) and **W** (`ObjectPath`/`CardDecks`/`Debugger`). After closing it, `VCGameplayDemo` was
  reduced to a **minimal sample** (demo **0.9.0**, **F9** mounts/cleans and **U** exits): the tours
  from phases 0–3 were removed because **A**/**W**/**S** clashed with player movement and kept old
  tests mapped on every start. 0.9.0 was **verified in game on 2026-12-04**
  (`gtasdk-2026-12-04_115417.log`): clean start, **F9** mounted the ped/car and **U** cleaned up,
  without an AV. Demo **0.9.3** (`gtasdk-2026-12-04_231138.log`, key **F10**) closed the rest of
  Phase 2 in game: preloading of the 4 scene models, `Load`/`Start`/`Clear`, `SetAnim`,
  `AttachToBone`/`Component`/`Vehicle`, heli dust and `Debugger`, without an AV. `AttachToComponent`
  is a curated wrapper that validates the name with `0x407BB0` and throws `GameplayException` with
  the real component list (the opcode crashes at `0x00406599` if the name does not exist, §5.33).
  The history is in §6.14 of `docs/gameplay-implementacion.md`. See [`PLAN.md`](PLAN.md) §2.2, §2.3
  and §2.6. Demo **0.9.5** (key **Y**) also closed the explicit lifecycle of §2.7.2
  (`gtasdk-2026-12-04_232221.log` with **K** and `gtasdk-2026-12-04_233349.log` with **Y**):
  `MissionScope` accepts `CleanupMode.MarkAsNoLongerNeeded` and `Keep` per entity; five passes per
  key gave `delete=False/False/False; mark=True/True/True; keep=True/True/True`, without an AV.
  **K** clashed with `VCVehicleSpawner`; the pass with **Y** no longer shows the conflict warning.
  Details in §6.15.
  Open, not blocking: `GameRules.HasSaveGameFinished` (`03D9` returns `True` on a new game) and
  `ObjectPath.Start`/`SetSpeed`/`SetPosition`, which remain `Generated` until there is a route
  recorded by a mission.
  Details in §6.12 of [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) and in
  [`PLAN.md`](PLAN.md).
  Mind the zones: `ZoneKey` comes from `info.zon` (only `Zone.At`); the zone opcodes use `NavZoneKey`
  (`navig.zon`, byte-by-byte comparison). A `ZoneKey` in `IS_PLAYER_IN_ZONE` ends in an AV
  (`0x004DD75A`); it is documented in §5.29 of `docs/gameplay-implementacion.md`.

## Repository map

```
GTABridge.sln / GTABridge.Managed.slnf   ← what dotnet builds (without the C++/CLI loader)
GTABridge/                  ← the SDK: Base/ (Memory, loader, events, diagnostics, Game facade),
                             ViceCity/ (hand-written wrappers), Generated/ViceCity/ (offsets, generated),
                             III/ and SanAndreas/ (frozen)
GTABridgeLoader/            ← C++/CLI: DllMain → thread → GTABridge.Main.Init (do not change without a reason)
GTABridge.Tests/            ← xUnit outside the game (net48, x86)
GTABridge.Smoke/            ← in-game verification plugin (GTABRIDGE_SMOKE=1 or F7)
VCVBExample/ IIIExample/ SAExample/                             ← legacy/frozen (outside .slnf; see docs/herramientas.md)
                             ← the VCTest/VCTrainer/VCVehicleSpawner/VCGameDemo/VCGameplayDemo/
                               VCGlobalVarDemo test plugins were removed on 2026-12-12
tools/Generator/          ← generates GTABridge/Generated from tools/Generator/spec (net8, outside .slnf)
tools/CommandGen/         ← generates the GTABridge.Gameplay catalog (natives, enums, models, zones, GXT)
tools/Studio/             ← GTABridge Studio 0.4.2: Core (net8) + WinForms GUI (net8-windows) + tests
tools/Designer/           ← GTABridge Designer 0.2.6: x86 net48 design host (Core + WinForms GUI + tests)
tools/DevConsole/         ← GTABridge DevConsole 0.7.0: external Terminal.Gui net10.0 viewer (Core + viewer + tests, opt-in eval, remote TLS attach)
packaging/ templates/     ← GTABridge.VC NuGet packages + dotnet new template
docs/                     ← documentation (see index below); docs/web/ = published static site
Directory.Build.props/.targets ← net48/x86/C# 7.3/version and Deploy target
dev.ps1                   ← development loop: watch, build, deploy and (re)launch the game
sync.ps1                  ← checks/synchronizes the worktrees with origin/master
pack.ps1 / release.ps1    ← packages in artifacts/; tests + zip (loader + GTABridge/) + Studio + Designer
tools/git-hooks/          ← optional local hooks (pre-commit/post-commit)
local.props               ← machine paths (gitignored; see local.props.example)
```

**Startup:** `GTABridgeLoader.dll` (injected as `.asi`) → `Main.Init()` → `PluginsLoader` (loads
`<folder>\*.net.dll`, `*.cs`, `*.vb`) → `PluginInit()` 1× per base type → each plugin's ctor → tick
hook → `GameTicking` / `GameEvents` events.

**Deployment:** `GameFolder` = `GTABRIDGE_GAME_FOLDER` or `local.props`, and points to the **plugins
folder** (`<game>\GTABridge`), not the game root. `Build` does not touch the game; `Deploy` copies.
A precompiled plugin **must be named `X.net.dll`**.

## Commands

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + tests + smoke (Debug)
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet build GTABridge.Managed.slnf -t:Deploy    # builds and copies to GameFolder
.\dev.ps1                                         # watch + build + deploy + relaunch the game
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
dotnet run --project tools\Generator              # regenerates GTABridge\Generated
dotnet run --project tools\Generator -- --check   # fails if Generated/ is out of date (CI)
dotnet build tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj -c Release -warnaserror
dotnet test tools\Studio\GTABridge.Studio.Tests\GTABridge.Studio.Tests.csproj -c Release
.\pack-studio.ps1                                 # Studio zip in artifacts\
dotnet build tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj -c Release -warnaserror
dotnet test tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj -c Release
.\pack-designer.ps1                               # Designer zip in artifacts\
node docs\web\tools\gen-api.js                    # regenerates the API reference (api.json + api-data.js)
.\pack.ps1                                        # NuGet packages in artifacts\
.\release.ps1 -Version 1.0.0                      # tests + packages + zip + Studio + Designer
.\release.ps1 -Version 1.0.0 -Update -Publish      # replaces the assets of an existing release
```

- CI (`.github/workflows/ci.yml`): `-warnaserror` build, tests, API and `Generated/` up to date,
  packages, the `api-site` artifact (downloadable `docs/web`), the Studio and Designer zips and
  publication to GitHub Pages (`.github/workflows/pages.yml`). The C++/CLI loader is **not** built in
  CI (it needs the `v141` toolset, which is not in the image): build it locally with VS MSBuild, see
  [`docs/build.md`](docs/build.md).
- `docs/web/content/api-data.js` is **generated and not committed**; `docs/web/api.json` is (it is
  the snapshot against which CI checks that the API is up to date).

## Deliverables on this machine (mandatory from 2026-12-11)

Every **big update or finished milestone** ends by refreshing these two folders. They live
**outside the repo**, are never committed and are not published:

- `C:\Users\ete\Documents\GTABridge-Setup\` (next to `GTABridge\`, never inside it): the newest
  packed **Studio**, **Designer** and **DevConsole** (`GTABridge.Studio-<ver>.zip`,
  `GTABridge.Designer-<ver>.zip`, `GTABridge.DevConsole-<ver>.zip`). Only the current version
  stays: the previous zip is replaced, not accumulated. `README.txt` lists the versions, hashes
  and the date.
- `C:\Users\ete\Documents\GTABridge\artifacts\`: the newest **NuGet** packages
  (`GTABridge.VC.<ver>.nupkg` and `GTABridge.VC.Templates.<ver>.nupkg`), same rule (current version
  only).

The source is the repo's `artifacts\` (`pack-studio.ps1`, `pack-designer.ps1`, `pack-console.ps1`, `pack.ps1`). Copy from
there and verify before copying: `GTABridge.Studio.exe`/`GTABridge.Designer.exe`/`GTABridge.DevConsole.exe` `FileVersion` inside
the zip and the nupkgs by SHA-256. Never hand-edit a zip or a nupkg, and report the copied versions
in the answer.

## UiKit updates (mandatory from 2026-12-11)

`UiKit` lives outside this repo (`C:\Users\ete\Documents\GTABridge\UiKit`), but neither the designer
nor the game reads it from there: the designer loads the **project output**
(`…\bin\<config>\UiKit.dll`, shadow-copied when the form opens) and the game loads
`<game>\GTABridge\UiKit.dll`. A freshly built `UiKit.dll` that stays in `UiKit\bin\` is invisible to
both, and the symptom is a fix that "does not work" in the preview or in the game.

So **after every UiKit change** (version bump, control fix, new control), before opening or
reopening the form in the designer, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Users\ete\Documents\GTABridge\UiKit\deploy.ps1
```

It builds the kit, copies `UiKit.dll` (plus `.pdb`/`.xml`) to every project output that already has a
copy under `…\bin\<config>\` (`mimenu`, `UiKitDemo`, …) and to the game folder
(`GTABRIDGE_GAME_FOLDER`, the known path or `-GameFolder`), and prints the `ProductVersion`, the size
and the SHA-256 of every copy; it fails if they differ. `-Configuration Release` does the same for a
Release output, `-Check` only verifies, and `-SkipGame`/`-NoBuild` narrow it down. Then reopen the
form: .NET Framework cannot unload an assembly, so a designer that was already open keeps the shadow
copy it loaded.

Never leave a UiKit update that only exists in `UiKit\bin\`, and report the version and the locations
in the answer (like the other deliverables).

## Git, branches and worktrees (mandatory)

> A stale worktree produced a false verification on 2026-12-05: the checkout was 9 commits behind
> `origin/master` and the documents the agent read said that `2.7.1` and the loose `.cs` sample were
> still pending when they were already closed. The rule is not only "push": it is **synchronize
> before reading or touching anything** and **leave no local commits**.

1. **`origin/master` is the only integration reference.** Worktrees are checkouts, not parallel
   histories. Every work branch must follow `origin/master` (or its own remote branch if a PR is
   ever opened).
2. **When starting a session or task:** `git fetch --prune` and compare `HEAD` with `origin/master`.
   - `0 N` → fast-forward (`git merge --ff-only origin/master`) before reading documents or editing.
   - `N 0` → there are unpushed commits: `git push` immediately.
   - `N M` → diverged: `git fetch`, rebase onto `origin/master`; never a merge with a commit on
     `master`.
   - If you cannot synchronize (no network, local changes), **do not claim the repo state is
     current**; say which commit you are on.
3. **Every commit is published before changing worktree, task or answering "it's done".** A commit
   is never left only locally "for later". The push is part of the commit.
4. **Before verifying or planning:** confirm that `HEAD == origin/master` (or that your branch is
   pushed) and cite the commit. Never analyze `TASKS.md`/`PLAN.md`/`docs/` from a stale HEAD.
5. **One worktree = one branch.** Do not check out the same branch in two worktrees. Create
   worktrees from `origin/master` and remove them when done (`git worktree remove`); do not leave
   them parked.
6. **Forbidden:** `git push --force` on `master`, `git reset --hard` on shared branches and
   rewriting already published commits.
7. **Before `release.ps1`:** `.\sync.ps1 -Check` must report `0 0` in the release worktree and the
   tree must be clean (the latter is already enforced by `release.ps1`).
8. **Automation:** `.\sync.ps1` diagnoses; `-All -Pull` synchronizes clean worktrees; `-Push`
   publishes; `-InstallHooks` installs the local hooks that block commits from a stale worktree and
   warn about unpushed commits. Details and cases in
   [`docs/git-worktrees.md`](docs/git-worktrees.md).

```powershell
.\sync.ps1 -All              # is any worktree behind or with unpushed commits?
.\sync.ps1 -All -Pull        # fast-forward the clean worktrees that are only behind
.\sync.ps1 -Push             # publishes the current commit to origin/master
.\sync.ps1 -InstallHooks     # local hooks (once per clone)
```

## Hard rules (details in [`docs/gotchas.md`](docs/gotchas.md))

1. **Never call the address you just hooked** inside the handler: infinite recursion. Use the
   `Memory.HookEx` trampoline.
2. `PluginInit()` runs **1× per base type**, not per plugin (otherwise duplicated hooks and N×
   events).
3. **No `Span<T>`/`Memory<T>`** on critical paths: without binding redirects, `Unsafe` blows up
   startup.
4. Hooks are live objects: keep the `LocalHook` in a static field (EasyHook uninstalls it from its
   finalizer).
5. Hardcoded addresses = **VC 1.0 EN**. Another build → crash.
6. `Scripting` and `Command.Call` run **on the game thread** (`GameTicking`), never on their own
   threads; static buffers with a lock.
7. Supported script arguments: `int, uint, short, ushort, byte, sbyte, bool, float, double, Enum`;
   anything else throws `NotSupportedException`. Script strings are `ScriptString` (8 bytes: 7
   characters + terminator) and must be wrapped explicitly; a raw `string` fails in game (it
   happened to `Txd` and `Zone`, see §5.19 of `docs/gameplay-implementacion.md`).
8. `SourceCompiler` compiles `.cs` sources with **out-of-process Roslyn** (modern C#); without a
   toolchain it falls back to C# 5 and warns. Roslyn is **never** loaded inside the game. VB still
   uses `VBCodeProvider`.
9. Do not touch `GTABridgeLoader/` unless startup breaks.
10. If the game **stores** the pointer to the text (does not copy it), pass a persistent native
    buffer (`IntPtr`), never a `string`: the marshaler frees it on return and it dangles.
    `CMessages` already does it with its ring of buffers.
11. Create entities with the **correct class** for the model: use `CVehicle.Create` (dispatches by
    `eVehicleType`), do not imitate `CREATE_CAR` (it sends `plane` models to `CAutomobile` → AV).
    Whether a vehicle flies is decided by `tHandlingData::uFlags`, not by the `.ide` type.
12. **A phase is closed IN GAME**, not only with the smoke: exercise the new path end-to-end and,
    when there is a class hierarchy, one instance of **each** subtype. "It compiles" ≠ "it works".
    Every pending in-game check also lives in `mimenu`'s **Tests** tab: one button runs the queue
    (10 s between tests, HUD instructions and countdown), and a passed test is recorded in
    `%APPDATA%\GTABridge\mimenu-tests.txt` so it disappears from the queue (delete that file to
    run it again). Cite the `mimenu test <id>: PASS ...` lines as the evidence. The queue calls
    `Population.Reset()` before every test, so a check never depends on how populated the save
    happens to be; the tests that need entities create their own. The empty-city mission test
    raises the `MissionStart`/`MissionEnd` pair through the mission flag (this install's
    `main.scm` has no mission table, and launching a missing mission restarts the script), then
    restores the flag; it needs no real mission and no player action. The verified file starts
    with a version header (`# mimenu tests v2`): bump it when a test changes, or stale PASS lines
    would be reused. The full contract (base class, registration, persistence, timeouts and
    cleanup rules) is in [`docs/pruebas-mimenu.md`](docs/pruebas-mimenu.md).
13. **A native AV (`0xC0000005`) is not caught by `try/catch`** in .NET 4: validate the pointers
    before calling (`Memory.IsReadable`, `IsValidPointer`, `TryReadPointer`). Mark breadcrumbs before
    dangerous native calls.
14. A native `bool` return needs `[return: MarshalAs(UnmanagedType.U1)]`; otherwise .NET reads `EAX`
    as a 4-byte `BOOL` and it is always `true`.

## Documentation index

| Topic | Document |
|---|---|
| Detailed map, startup flow, build, deployment, diagnostics, conventions and phase status | [`docs/arquitectura.md`](docs/arquitectura.md) |
| Class-by-class coverage with offsets, sizes and addresses (ground truth) | [`docs/cobertura-vc.md`](docs/cobertura-vc.md) |
| The 14 full rules and the confirmed traps | [`docs/gotchas.md`](docs/gotchas.md) |
| Verification method against `gta-vc.exe` (plugin-sdk → binary → game) | [`docs/verificacion.md`](docs/verificacion.md) |
| Compatibility (builds, Windows, ASI, Windowed Mode, .NET) | [`docs/compatibilidad.md`](docs/compatibilidad.md) |
| Installing the SDK and building (including the C++/CLI loader) | [`docs/build.md`](docs/build.md), [`docs/instalacion.md`](docs/instalacion.md) |
| `Game` facade for new mods | [`docs/fachada-game.md`](docs/fachada-game.md) |
| Easy-wrapper commands (`Ped`/`Car`/`Player`/`World`/`Text`/`Hud`...) | [`docs/comandos-gameplay.md`](docs/comandos-gameplay.md) |
| Git, branches and worktrees: synchronization, push and hooks | [`docs/git-worktrees.md`](docs/git-worktrees.md) |
| Command and script layer (`GTABridge.Gameplay`): log, challenges, blueprints and validation | [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) |
| English translation: status, flow, API and decisions | [`docs/i18n.md`](docs/i18n.md) |
| Project plan: what is done and what is next (phases 1–5 and closure criteria) | [`PLAN.md`](PLAN.md) |
| GTABridge Studio: plan, architecture, flows and closure criteria | [`docs/studio.md`](docs/studio.md) |
| GTABridge DevConsole: external development terminal, host contract, eval and UI | [`docs/devconsole.md`](docs/devconsole.md) |
| GTABridge DevConsole remote attach: authenticated TLS design and 0.6.x implementation | [`docs/devconsole-remote.md`](docs/devconsole-remote.md) |
| GTABridge Designer: usage, save/preview and packaging | [`tools/Designer/README.md`](tools/Designer/README.md) |
| Single backlog: current state, prioritized missing work, decisions and identity/license | [`TASKS.md`](TASKS.md) |
| In-game tests for `mimenu`: base class, registration, queue, persistence and rules | [`docs/pruebas-mimenu.md`](docs/pruebas-mimenu.md) |
| Publication: operational checklist, public repo, packages and verification | [`docs/publicacion.md`](docs/publicacion.md) |
| Catalog of the 1,436 VC natives (opcode, Sanny, class and arguments) | [`docs/comandos-vc.md`](docs/comandos-vc.md) |
| Catalogs of enums, weapons, zones and GXT keys | [`docs/catalogos-vc.md`](docs/catalogos-vc.md) |
| Internal development tools (tests, smoke, generators) | [`docs/herramientas.md`](docs/herramientas.md) |
| Debugging a plugin (attach, breakpoints, native AV, minidump) | [`docs/depuracion.md`](docs/depuracion.md) |
| Direct3D 8 overlay | [`docs/D3D8Overlay.md`](docs/D3D8Overlay.md) |
| What to attach when reporting a bug | [`docs/reportar-bug.md`](docs/reportar-bug.md) |
| Browsable API reference (static site in `docs/web/`; can be hosted outside GitHub) | [`docs/web/`](docs/web/) |
