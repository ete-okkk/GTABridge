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

- **Studio 0.4.2:** sees local `artifacts` (template + package source) so any new project resolves
  the newest available `GTABridge.VC` (1.6.0 here), references the sibling `UiKit\UiKit.csproj`
  (latest `UiKit.dll` in the designer output and deployed to the game), creates `MainForm` through
  Designer `--new-form` when the project has no form, and finds the Designer packed in a sibling
  `GTABridge.Designer-<version>` folder. Adds the **DevConsole** button (toolbar + Game tab):
  finds/launches the external viewer for the selected/running game (`--pid` when open) and
  shows a clear install hint when missing (9 `DevConsoleLauncherTests`). 181/181 Studio tests.
- **DevConsole 0.7.0 implemented and verified in game (2026-12-17): Phases 1-5 and all Phase 6
  items done, including remote attach.** External interactive terminal tool: game-side
  host/protocol/queues/commands/panels/artifacts/eval/remote listener in
  `GTABridge/Base/DevConsole*.cs` (net48/x86, zero new NuGet packages), viewer in
  `tools/DevConsole/` (Core + Terminal.Gui 2.6.0 + Spectre.Console 0.57.2, net10.0 x64
  self-contained 36.4 MB zip).
  0.2.0 added recording/replay, export, macros and sparklines; 0.3.0 added plugin panels and
  local multi-instance selection; 0.4.0 added artifact links; 0.5.0 added opt-in single-expression
  C# eval (`GTABRIDGE_DEVCONSOLE_EVAL=1`, confirmed, screened, out-of-process Roslyn compile,
  game-thread run, not a sandbox) and monotonic queue timeouts. **0.7.0** renders rich
  Spectre.Console output (Dashboard/Help/command output/CLI help+list; off-screen ANSI parsed
  into styled spans drawn by `UiRichView`) and adds live autocomplete suggestions in Comandos
  (context args, macros, plugin ids; `Tab` cycles, `Esc` closes). **0.6.1** fixed the viewer
  Comandos keyboard focus (`CanFocus` on content/section containers, selecting Comandos or
  Enter on the sidebar focuses the input, selftest logs `focus command-input=ok`). **0.6.0 adds authenticated
  remote attach:** opt-in `GTABRIDGE_DEVCONSOLE_LISTEN=<ip>:<port>` TCP + TLS 1.2 listener with
  an ephemeral self-signed certificate pinned by SHA-256 (`--fingerprint`), shared token
  (`GTABRIDGE_DEVCONSOLE_TOKEN`/`_TOKEN_FILE`, constant-time compare, no data before `authOk`,
  auth-failure pause), host-enforced `GTABRIDGE_DEVCONSOLE_REMOTE=observe|control|full` policy
  (default `observe`; mutations/`snapshot`/`eval` gated, `eval` only in `full` + eval opt-in,
  rejected before queue dispatch), shared single-viewer slot with local pipe priority, viewer
  `--connect`/`--token`/`--fingerprint`/`--generate-token`, `REMOTE <POLICY>` badge, local
  command refusal, remote artifacts not scanned/opened locally, secret redaction in
  `env`/logs/archives, auth lines excluded from recordings. Design/contract:
  `docs/devconsole-remote.md`.
  Evidence 0.7.0 (clean game folder `hooks: 11 | plugins: 0`, pipe pid 13960): live selftest
  `gtabridge-2026-12-17_115127.log` (`focus command-input=ok`, `PASS sections=9 ... events=8
  state=Running panels=0 artifacts=9 export=ok ping=ok eval=none`), archive
  `devconsole-session-0.7.0-live.ndjson` (74,793 B / 55 lines); replay selftest PASS; visual
  captures of Dashboard and Help Spectre tables; 27 Core tests (+3: completion details and
  Spectre parser/renderer).
  Evidence 0.6.0 remote attach (clean game folder `hooks: 11 | plugins: 0`,
  loopback `127.0.0.1`): observe `gtabridge-2026-12-17_104828.log` (`policy=observe`,
  `tls-sha256=8a63ef26...`, wire probe authOk/hello tls/observe/no eval, ping/player ok, host
  rejected tp/snapshot/eval, viewer selftest `PASS sections=9 ... artifacts=0 export=ok ping=ok
  eval=none`, archive `devconsole-session-0.6.0-observe.ndjson` 76,171 B / 61 lines, no
  auth/token); control `gtabridge-2026-12-17_105434.log` (`policy=control`, tp/snapshot ok,
  eval rejected, selftest `PASS ... ping=ok eval=none`, archive 75,641 B); full + eval
  `gtabridge-2026-12-17_105738.log` (`policy=full`, eval opt-in WARN, `Player.Local.Health` =>
  `= 100` compiled 763 ms, wrong token -> `authFail` + `remote auth failed from 127.0.0.1`
  without token, viewer selftest `eval=ok`/`ping=ok`, archive 76,830 B / 67 lines with
  capability `eval`, result `["= 100"]` and `TOKEN=<redacted>`). Tests: 432 SDK
  (26 `DevConsoleTests`) + 27 Core + 181 Studio. Deliverables:
  `artifacts/GTABridge.DevConsole-0.7.0.zip` (36.4 MB, SHA-256
  `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`),
  `artifacts/GTABridge.Studio-0.4.2.zip` + `Documents\GTABridge-Setup` copies;
  `docs/devconsole.md`, `docs/devconsole-remote.md`, `tools/DevConsole/README.md`.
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

**Next agent:** Phase 11 is closed (11.1-11.5) and the external DevConsole 0.7.0 is
implemented and verified in game on 2026-12-17 (Phases 1-5 and all Phase 6 items: recording/
replay, export with artifact links, macros, metric sparklines, plugin panels, local
multi-instance selection, crash/screenshot artifacts, the Studio DevConsole button, opt-in C#
eval and authenticated remote attach over TLS with host-enforced policy). The main
implementation tasks are the wrapper/easy-layer gaps below, in this order; section 5 (P3,
publication and maintenance) stays open in parallel.

## GTABridge DevConsole - live external development terminal (implemented 2026-12-16/17, v0.7.0)

> **Status:** **Phases 1-5 and all Phase 6 items implemented and verified in game
> (2026-12-17), version 0.7.0.** Remote attach across machines shipped in 0.6.0; 0.6.1 fixed
the viewer Comandos keyboard focus; 0.7.0 adds Spectre.Console rich output (Dashboard, Help,
command output, CLI help/list) and live autocomplete suggestions in Comandos (Tab cycles,
Esc closes; selftest still logs `focus command-input=ok`). opt-in TLS
> listener, ephemeral certificate pinning, shared token, host-enforced `observe|control|full`
> policy (design/contract in `docs/devconsole-remote.md`). `eval` is an explicit opt-in,
> confirmed, single-expression feature documented as not a security sandbox. Local pipe plus
> remote listener share one viewer slot; `--list` stays local-only.
> **Priority: P1 (closed).** This is the single source of truth for the external DevConsole:
> a terminal development tool attached to a running GTABridge session, not a passive log tail.
> Terminal.Gui lives **only in the external process** (net10.0 x64, published self-contained);
> `GTABridge.dll` stays net48/x86 with **zero new NuGet dependencies** and the existing
> internal ANSI console remains the fallback.
>
> **Implementation summary:** game side in `GTABridge/Base/DevConsoleProtocol.cs`,
> `DevConsoleState.cs`, `DevConsoleQueue.cs`, `DevConsoleHost.cs` (runtime, pipe writer,
> launcher, autotest, public `DevConsole` API) and `DevConsoleCommands.cs` (builtins);
> viewer in `tools/DevConsole/GTABridge.DevConsole.Core` (including `Session/SessionArchive.cs`,
> `Session/SessionExport.cs`, `Session/MetricSampler.cs`, `Commands/CommandMacros.cs`,
> `Session/ArtifactScanner.cs`),
> `GTABridge/Base/DevConsolePanels.cs` (plugin panels), `DevConsoleArtifacts.cs` (artifact links)
> and `DevConsoleRemote.cs` (remote TLS listener/token/policy/certificate); `GTABridge.DevConsole`
> (Terminal.Gui 2.6.0, Paneles/Artefactos sections, remote `--connect`); tests in
> `tools/DevConsole/GTABridge.DevConsole.Tests`; packaging `pack-console.ps1`, release/CI
> hooks, `docs/devconsole.md` and `tools/DevConsole/README.md`. State carries a `commands`
> array (builtins + plugin commands) for completion. Single active viewer per session: the
> host accepts a new client after the previous one disconnects (the autotest probe therefore
> needs the viewer closed or `internal` mode). 0.2.0 fixed pipe normalization (host keeps
> `GTABridge.DevConsole.<pid>` after stripping only `\\.\pipe\`), and added the Studio
> **DevConsole** button (0.4.2); 0.3.0 adds plugin panels (`DevConsole.RegisterPanel`, state
> `panels`, viewer Paneles section) and local multi-instance selection (`--list`, `--pid`/`--pipe`).
> **Evidence:** 0.7.0 rich output/autocomplete: live selftest `gtabridge-2026-12-17_115127.log`
> (`focus command-input=ok`, `PASS sections=9 ... state=Running panels=0 artifacts=9 export=ok
> ping=ok eval=none`), archive `devconsole-session-0.7.0-live.ndjson` (74,793 B / 55 lines);
> replay selftest PASS; visual captures of Dashboard/Help; 27 Core tests (new completion
> details + Spectre parser/renderer). 0.6.0 remote attach: `gtabridge-2026-12-17_104828.log` (observe),
> `gtabridge-2026-12-17_105434.log` (control), `gtabridge-2026-12-17_105738.log` (full + eval,
> `Player.Local.Health => = 100`), viewer selftest PASS observe/control `eval=none`, full
> `eval=ok`, archives `devconsole-session-0.6.0-observe|control|full-eval.ndjson`, 432 SDK tests
> (26 `DevConsoleTests`) + 27 Core tests, `artifacts/GTABridge.DevConsole-0.7.0.zip` SHA-256
> `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`; earlier 0.5.0 evidence
> `gtabridge-2026-12-17_100943.log` (eval enabled opt-in: warning on start, host
> pipe `GTABridge.DevConsole.2664`, `hooks: 11 | plugins: 0`, `eval started (opt-in C#):
> Player.Local.Health`, `eval compiled in 289 ms`, `eval ok (compile 289 ms, run 0 ms) ... => =
> 100`, live selftest `sections=9 ... state=Running panels=0 artifacts=9 export=ok ping=ok
> eval=ok`, 61-line archive with `capabilities` including `eval` and commandResult `= 100`),
> `gtabridge-2026-12-17_101026.log` (eval disabled: no warning, capabilities without `eval`,
> selftest `... ping=ok eval=none`, 55-line archive), `gtabridge-2026-12-17_085952.log`
> (0.4.0 artifact probe + panel + record/replay), `gtabridge-2026-12-16_234224.log` (panels +
> `--list` pid 12804), `gtabridge-2026-12-16_230701.log` (record/replay/export),
> `gtabridge-2026-12-16_222635.log` (`autotest PASS ... commands=14`, live Dashboard,
> `logs/devconsole-selftest.txt`), 432 SDK tests (26 `DevConsoleTests`) + 27 Core tests + 181
> Studio tests green, Release `-warnaserror` green for SDK, viewer and Studio,
> `tools/Generator --check` up to date, deliverables
> `artifacts/GTABridge.DevConsole-0.7.0.zip` (36.4 MB, SHA-256
> `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`) and
> `artifacts/GTABridge.Studio-0.4.2.zip` (SHA-256
> `CD32DB3DC16D78088655366BB23237A05315162F7F72BB1C1A94C2053EEA1A23`).

### Why this tool exists

Today the allocated console prints the SDK/plugin log line by line and the `logs\gtabridge-*.log`
file is the only durable record. That is useful for reproduction, but it is not a development tool:
the modder cannot see live state, inspect an entity, filter one plugin, run a command against the
running game, or read a structured error without editing code and rebuilding.

The DevConsole turns that console into an interactive development terminal:

- **Observe:** live session, player, world, plugins, metrics and event activity, not only text.
- **Inspect:** structured event details, ped/car/object/player state, hooks and environment.
- **Act:** typed commands executed on the game thread with asynchronous results, history and help.
- **Extend:** plugins publish metrics, events and commands through a small SDK API.
- **Never interfere:** if the viewer is absent, slow or closed, the game and the file log continue
  exactly as before; the game thread never waits for the tool.

**Why the UI must be external:** `gta-vc.exe` is a 32-bit net48 process with no `gta-vc.exe.config`
binding redirects; it already ships `System.Memory 4.5.4`, `System.Collections.Immutable` and
`System.Buffers`. Spectre.Console latest pulls newer `System.Memory`/new helper assemblies and
Terminal.Gui 2.x is net10.0-only; loading either in-process risks `FileLoadException`/AV and would
also need `SourceCompiler` references for hot `.cs` scripts. The external process has its own
runtime and dependency graph, can use the latest Terminal.Gui, and keeps Roslyn/C# 7.3 hot
compilation untouched.

### Product shape (what a finished build looks like)

```text
? Navigation ?????? GTABridge DevConsole 1.6.0 ? RUNNING ? 00:14:32 ? FPS 60 ??
? ? Dashboard     ?                                                           ?
? ? Eventos       ?   [ main panel for the selected section ]                ?
? ? Plugins       ?                                                           ?
? ? Entidades     ?                                                           ?
? ? Comandos      ?                                                           ?
? {} Inspector    ?                                                           ?
? ? Errores       ?                                                           ?
???????????????????????????????????????????????????????????????????????????????
? > spawn admiral 120 200                                                   ?
? F1 Ayuda  F2 Seguir  F3 Errores  Tab Foco  Ctrl+K Comandos  Q Salir       ?
?????????????????????????????????????????????????????????????????????????????
```

Minimum sections and behavior:

- **Dashboard:** game state (`RUNNING/MENU/LOADING/PAUSED/WASTED/BUSTED`), session uptime, FPS/frame
  time, SDK version/fingerprint/hooks, player summary (health, armour, money, wanted, weapon,
  vehicle, zone, mission), event counters (`info/warn/error`), events/s sparkline, last error
  marker, started plugins.
- **Events:** scrolling feed with severity/time/plugin/message, filters by level/plugin/text,
  follow/pause, jump to latest error, select an event to inspect full text, structured fields and
  stack trace; bounded client history (10,000 events) and replay of the server ring at connect.
- **Plugins:** loaded plugin list with status, event counts, last warn/error, last activity and
  plugin-published metrics; open a plugin detail (capabilities, commands, custom fields).
- **Entities/World:** read-only live inspector for peds/cars/objects: handle, model, position,
  heading, health/flags where safe, frozen/visible; nearest/lookup helpers and selectable detail.
  Mutating actions are commands, not direct clicks, and require confirmation in the UI.
- **Commands:** command input with history, autocomplete, `help <cmd>`, argument validation and
  async result pane. Built-ins: `help`, `plugins`, `plugins info <id>`, `player`, `tp <x> <y> <z>`,
  `spawn <model> [x y z]`, `inspect player|ped <handle>|car <handle>|object <handle>`,
  `hooks`, `env`, `log tail [n]`, `snapshot [path]`, `metrics`, `clear`. Plugins can register
  commands (example API shape, exact names settled in Phase 1/4):
  `DevConsole.RegisterCommand("mymod", "status", "Show my mod state", args => ...)` and
  `DevConsole.PublishMetric("mymod/active", 3)`.
- **Inspector/Debug:** selected entity/event/plugin detail, environment and hook table, export
  snapshot, copy selected line/field, jump to log file; optional theme/layout persistence in
  `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` (Phase 5).
- **Keyboard/mouse:** `F1` help, `F2` follow toggle, `F3` errors filter, `Tab` focus cycle,
  `Ctrl+K` command palette/commands, `/` search, `Enter` detail, `Esc` back, `Q` quit; mouse
  navigation allowed. Works from 80x24; tiny/unknown width must never crash. No key input is ever
  captured inside the game process.

### Fixed decisions and boundaries

- External executable name: **`GTABridge.DevConsole.exe`**; project tree under
  `tools/DevConsole/` (`GTABridge.DevConsole`, `GTABridge.DevConsole.Core`, tests). The game-side
  host lives in `GTABridge/Base/` and is compiled into `GTABridge.dll`.
- External target: **`net10.0` x64** with Terminal.Gui **2.6.0** (the current stable at
  2026-12-16). Publish **self-contained win-x64** in the release zip to avoid requiring a runtime
  on modder machines; keep `RollForward=LatestMajor` in the project for local `dotnet run`.
  Terminal.Gui is never referenced by `GTABridge.dll` or by a hot plugin source.
- Transport: **Windows named pipe** (local only, no TCP/UDP/firewall):
  `\\.\pipe\GTABridge.DevConsole.<pid>`. Protocol version `1`, UTF-8 NDJSON (one JSON object per
  line, `\n` terminated, max line 1 MiB; reject malformed/oversized lines and close only that
  client). The game is the pipe server; the viewer is the client. A viewer can reconnect; the game
  accepts a new client when the previous one disconnects.
- SDK API stays **C# 7.3 / net48 / x86**, no `Span<T>`/`Memory<T>` hot paths, no new NuGet
  packages, no reflection/unsafe command execution, and no changes to `SourceCompiler.References()`
  for the console feature. The public API uses only BCL types and primitives.
- The game thread never calls pipe/UI methods synchronously. Logging hooks enqueue a lightweight
  event and return. State snapshots are collected on the game thread (safe SDK reads) at most
  4 Hz and queued; commands are queued and drained on the game thread at a safe tick point.
- `Diagnostics` log files remain byte-for-byte plain (no ANSI, no JSON, no extra framing). Existing
  `ConsolePresentation` behavior/env vars (`GTABRIDGE_CONSOLE_STYLE=plain|color`, `NO_COLOR`,
  redirected output) and all `ConsolePresentationTests` stay green.
- New env switches:
  - `GTABRIDGE_CONSOLE_HOST=internal|external|auto|off` (default `auto`; `auto` launches the
    configured external exe when present, otherwise uses the internal ANSI console).
  - `GTABRIDGE_DEVCONSOLE_PATH=<exe>` (explicit path; otherwise
    `<plugins>\DevConsole\GTABridge.DevConsole.exe`, then next to the plugins folder).
  - `GTABRIDGE_DEVCONSOLE_STATE=0` disables periodic state snapshots; `GTABRIDGE_DEVCONSOLE_AUTOTEST=1`
    enables the in-game verification probe/log described below.
- Install layout: the extracted self-contained host lives in
  `<game>\GTABridge\DevConsole\GTABridge.DevConsole.exe` (the loader only scans top-level
  `*.net.dll`, so this folder is inert until launched). `pack-console.ps1` publishes a
  `GTABridge.DevConsole-<version>.zip`; add it to the release/Setup deliverables and update
  `Documents\GTABridge-Setup\README.txt` (new deliverable folder entry, verify `FileVersion` and
  SHA-256 like Studio/Designer). The external tool has its own version `0.5.0`, independent of the
  SDK version, and shake-hands protocol `1`.
- Do **not** use `SourceCompiler` or arbitrary `eval` in Phases 1-4. `eval` shipped in 0.5.0
  only as an explicit opt-in (`GTABRIDGE_DEVCONSOLE_EVAL=1`), confirmed, single-expression
  feature with an out-of-process Roslyn compile and a clear "not a security sandbox" warning;
  keep it out of normal game paths and never enable it by default.
- Do **not** put Terminal.Gui or Spectre.Console inside `GTABridge.dll`, do not remove the internal
  ANSI console, and do not make the game depend on the viewer being open.

### Wire protocol (Phase 1 contract)

All messages are one-line JSON objects with `"type"` and a monotonically increasing `"seq"` when
applicable. Exact field names are defined in `GTABridge/Base/DevConsoleProtocol.cs` and mirrored by
`tools/DevConsole/GTABridge.DevConsole.Core/Protocol/` with shared golden JSON tests in both test
projects.

- `hello`: game -> viewer on connect (`protocol`, `sessionId`, `pid`, `sdkVersion`,
  `gameVersion`, `startedUtc`, `capabilities`, `stateHz`, `ringCapacity`).
- `log`: game -> viewer (`seq`, `time`, `level`, `source`, `message`, `fields`/`exception`
  optional). Mirrors the plain log exactly; viewer formats colors/badges.
- `event`: game -> viewer (`seq`, `kind`, `source`, `payload`), e.g. `missionStart`, `missionEnd`,
  `save`, `load`, `wasted`, `busted`, `pluginLoaded`, `pluginError`, `entityDeleted`.
- `state`: game -> viewer (`seq`, `uptimeMs`, `gameState`, `fps`, `frameMs`, `player`, `world`,
  `mission`, `plugins`, `pluginsSummary`) at ~4 Hz; null-safe fields when not playing.
- `metric`: game -> viewer (`scope`, `key`, `value`, `unit`, `tags`, `updatedUtc`), latest value
  per key, coalesced in the game queue; plugins may publish their own keys.
- `command`: viewer -> game (`id`, `name`, `args` string array, optional `confirmed` bool).
- `commandResult`: game -> viewer (`id`, `ok`, `lines` string[], `error`, `durationMs`);
  one response per command, even on exception. `ping`/`pong` optional for liveness.
- Unknown message types are ignored with a one-time warning; malformed JSON never crashes either
  side. `seq` lets the viewer detect gaps after reconnect; client shows a reconnect notice.

Example (one line per message):

```json
{"type":"hello","protocol":1,"sessionId":"a4e15a6","pid":1234,"sdkVersion":"1.6.0","gameVersion":"VC 1.0 EN","capabilities":["log","state","command"],"stateHz":4,"ringCapacity":512}
{"type":"log","seq":41,"time":"14:32:10.120","level":"Warn","source":"Demo","message":"Model not loaded","fields":{"model":110}}
{"type":"state","seq":42,"uptimeMs":872340,"gameState":"Running","fps":60,"player":{"health":100,"money":400,"wanted":2,"weapon":"M4"},"plugins":[{"id":"MiMod","events":128,"errors":0}]}
{"type":"command","id":"c7","name":"inspect","args":["ped","77"]}
{"type":"commandResult","id":"c7","ok":true,"lines":["Ped#77 model=110 pos=(...)"],"error":null,"durationMs":8}
```

### Game-side queues and threading rules

- `ConsoleEventQueue`: bounded ring (default 2,048 entries, configurable) guarded by a short lock;
  `TryEnqueue` never blocks and returns false when full. Overflow policy: drop `Trace`/`Debug`
  first, coalesce repeated identical lines, increment dropped counters (`info/warn/error`) and
  emit a single summary event when space is free. Warn/error are never silently lost in the ring
  beyond the same bound (the file log is the durable record).
- Dedicated `ConsolePipeWriter` background thread (`IsBackground=true`, name
  `GTABridge.DevConsole.Pipe`): connects/accepts on the named pipe, serializes messages, writes with
  short timeouts (e.g. 100 ms) and never touches game objects. One writer thread owns the pipe.
- `DevConsoleRuntime`/`ConsoleHost` lifecycle: create in `Main` after `EnsureConsole`; destroy on
  `ExitGame`/`Shutdown` (join with short timeout, close pipe, restore no state in game). A missing
  or disappeared viewer leaves the host idle and retrying without log spam (rate-limit warnings).
- State collector: runs on the game thread at ~4 Hz only while `Game.IsPlaying` (and safely skips
  when loading/menu/dead); uses existing validated SDK getters (`Player`, `World`, `Mission`,
  `Entity` wrappers) and never reads raw pointers from the pipe thread. Collection must be O(1)
  and allocation-bounded; no `World` full sweeps every tick unless explicitly requested by an
  inspector query.
- Command queue: viewer `command` -> bounded concurrent queue; a drain hook in the game thread
  executes at most a small budget per tick (e.g. one command or 2 ms) while `Game.IsPlaying`, then
  returns `commandResult`. If the game is not playing, commands remain queued until available or
  time out (viewer shows timeout/error; game is never paused). Every handler is wrapped in
  `try/catch`; `StudioException`/`GameplayException`/validation errors become `ok:false` lines,
  never an unhandled exception/AV. Dangerous/mutating commands (`tp`, `spawn`, delete/damage if
  added) require `confirmed:true` sent only after an explicit UI confirmation; the server also
  validates arguments, state and pointer guards before executing.
- Metrics registry: thread-safe by key, bounded (e.g. 512 keys), latest value wins; plugins can
  publish from any thread without touching the pipe.

### Phases, rationale and acceptance

#### Phase 1 - Game-side host, protocol, queue and fallback (foundation)

**Why first:** every later panel/command depends on a stable, non-blocking, versioned contract.
It must be proven that adding the host to `GTABridge.dll` changes no startup/runtime behavior and
does not add dependencies or touch Roslyn.

Deliverables:
- [x] `GTABridge/Base/DevConsoleHost.cs`, `DevConsoleProtocol.cs`, `DevConsoleQueue.cs` (names may be
      refined, keep `DevConsole*` prefix); hook `Diagnostics.Write` to enqueue to the host while
      still writing the plain file log exactly as today; hook `GameEvents`/`Main.EnsureConsole`.
- [x] NDJSON encode/decode with explicit limits, ring buffer, overflow/drop policy, sequence
      numbers, reconnect, graceful shutdown, optional ring replay on connect.
- [x] Env switches (`GTABRIDGE_CONSOLE_HOST`, `GTABRIDGE_DEVCONSOLE_PATH`,
      `GTABRIDGE_DEVCONSOLE_STATE`, `GTABRIDGE_DEVCONSOLE_AUTOTEST`) and launcher (process started
      detached, path validation, no shell; log launch failure once and fall back).
- [x] Public minimal API stubs for plugins: `DevConsole.PublishMetric`, `DevConsole.RegisterCommand`
      descriptors (implementation of handlers can be completed in Phase 4; keep API C# 7.3).
- [x] Pure unit tests: NDJSON round-trip/golden samples in both the SDK and external Core project;
      bad/oversized JSON ignored; queue full drop/coalesce policy; no blocking with no reader;
      writer timeout/disconnect; command queue timeout/exception conversion; state serializer
      null-safety; C# 7.3/`SourceCompiler` compatibility (no new references).
- [x] In-game verification probe (`GTABRIDGE_DEVCONSOLE_AUTOTEST=1`) or temporary plugin: start
      game, connect a test pipe client, write logs/metrics/state, ensure the game runs without
      frame hitching/AV, file log unchanged, closing the client leaves the game running; cite
      `gtabridge-*.log` evidence.

**Acceptance:** `GTABridge.Managed.slnf` build/tests green; no new package references in
`GTABridge.csproj`; existing `ConsolePresentationTests` and log format tests unchanged; game
keeps running with viewer absent/closed/slow, and no game-thread wait on pipe. **Do not start
Phase 2 until this is green.**

#### Phase 2 - External Terminal.Gui shell, launcher and live event feed

**Why:** validates the UX and process boundary early: if the viewer cannot connect/reconnect and
display a pleasant live feed, deeper panels are wasted. Keep the first UI useful but small.

Deliverables:
- [x] `tools/DevConsole/` solution projects: `GTABridge.DevConsole.Core` (net10.0: protocol client,
      models, ring history, filters, formatting, command parser/validation deterministic and
      testable without a terminal) and `GTABridge.DevConsole` (net10.0, Terminal.Gui 2.6.0,
      x64 self-contained publish; no WinForms/WPF).
- [x] Terminal.Gui shell: sidebar sections, header session/status line, footer key hints, status
      line, minimum 80x24 layout, resize/tiny-terminal handling, theme (dark default, readable
      light option), `Q` quit, `F1` help.
- [x] Named-pipe client with reconnect/backoff, `hello` handshake, protocol-version check, initial
      ring replay, graceful EOF/close, no modal dialogs that can hang the terminal; log to a
      separate diagnostic file when the viewer itself fails.
- [x] Events section: live feed, level/plugin colors/badges, follow/pause, filter by level/plugin/
      text, select and detail view, clear view only (never clears game log), history cap 10,000.
- [x] Launcher integration and env switches: `auto` launches external when available; manual
      viewer connects to existing game by pid/pipe; single launch per session; close viewer does
      not stop game. Update Studio/Game tab or README later (Phase 5) if a button is added.
- [x] Unit tests for Core filters/history/parser/formatting and pipe framing with in-memory streams;
      manual smoke in a real terminal + in-game log evidence (`GTABRIDGE_DEVCONSOLE_AUTOTEST=1`).

**Acceptance:** a fresh game session with `GTABRIDGE_CONSOLE_HOST=auto` opens a responsive
Terminal.Gui window with live logs, colors, filters and replay; closing/reopening viewer works;
with `mixed`/bad/closed pipe the game continues; `GTABRIDGE_CONSOLE_HOST=internal|off` still works
and log file is plain; tests green.

#### Phase 3 - Live state, plugins, metrics and read-only inspector

**Why:** this is what makes the tool more than a log viewer: the modder can see what the game and
plugins are doing without adding temporary `Debug` prints.

Deliverables:
- [x] SDK state collector at ~4 Hz on the game thread: session/uptime/FPS/frame time, player
      summary, vehicle/zone/mission summary, plugin summaries, event counters; all null-safe and
      guarded when not playing. State payload versioned in protocol.
- [x] Plugin metrics/events API and registry; plugin list with event counts/errors/last activity;
      plugin detail view (metrics, commands, capabilities).
- [x] External Dashboard panel (compact, live sparkline for events/s and error counter; ASCII/
      Unicode fallback), session header, plugin summary, alert strip on new errors.
- [x] Entities/World tab (read-only): nearest ped/car/object and by handle lookup using existing
      `World.TryGet*`/entity queries; detail fields via validated SDK getters on the game thread;
      refresh on demand (not a full-world sweep every tick); clear "no entity/not playing" states.
- [x] Inspector/Debug tab base: selected entity/event/plugin detail, `env`/hooks/session info,
      copy/export snapshot text, open log folder. No mutation from UI yet.
- [x] Unit tests for state/metric serializers, formatters, null safety and entity detail mapping;
      in-game probe logs for state + metric + inspector output; no frame-time regression beyond
      bounded snapshot cost (measure and report).

**Acceptance:** dashboard updates smoothly without game hitches; plugin metrics reach the viewer;
inspecting player/nearest ped/car/object and opening details works while playing; menu/loading/
dead states show safe placeholders; tests and build `-warnaserror` green.

#### Phase 4 - Interactive commands, plugin command registry and safe actions

**Why:** commands turn observation into a development tool (reproduce a bug, spawn/teleport,
inspect state, ask a plugin for its status) while keeping the game thread and pointer rules safe.

Deliverables:
- [x] Command registry in SDK: name, aliases, summary/help, argument schema (string/int/float/
      bool/enum/optional), handler runs on game thread, result lines/error, mutation marker;
      plugin registration API stable and C# 7.3-safe; duplicate/conflict handling.
- [x] Built-in commands with validation and tests: `help`, `plugins`, `plugins info <id>`,
      `player`, `tp <x> <y> <z>`, `spawn <model> [x y z]`, `inspect player|ped|car|object ...`,
      `hooks`, `env`, `log tail [n]`, `metrics`, `snapshot [path]`, `clear`. Use existing validated
      wrappers (`Game.SpawnVehicle`, `Player`/`Entity.Teleport`, `World`, etc.) and clear
      `GameplayException` messages; never touch raw pointers without guards.
- [x] External Commands tab: input line, history (persist optional), autocomplete from registered
      commands/args, `F1`/`help`, result/error pane, running spinner, timeout (e.g. 5 s) and
      cancellation-safe UI when no game; confirmation dialog for mutation-marked commands;
      command palette (`Ctrl+K`).
- [x] Command audit/rate limits: bounded queue, one command budget per tick, no shell execution,
      max args/line length, dangerous actions require explicit confirm; unknown/invalid args show
      usage, never crash.
- [x] Tests: registry/validation/completion/help pure tests; fake game-thread executor tests for
      success/error/timeout/confirmation; in-game probe executes a safe command sequence
      (e.g. `player`, `inspect`, `spawn`/`tp` if designed) and verifies state/log without AV.

**Acceptance:** commands execute on the game thread and respond asynchronously; UI stays
responsive while game is busy; `tp`/`spawn` guarded; a plugin can register and run its own
command; closing viewer mid-command does not leak work or crash; tests and in-game log evidence.

#### Phase 5 - Polish, packaging, documentation and deliverables

**Why:** the tool must be installable without the repo, discoverable, tested and safe to ship; this
is where it stops being a developer prototype and becomes part of the GTABridge toolset.

Deliverables:
- [x] UX polish: consistent colors/theme, empty/error/loading states, keyboard help overlay,
      resize/min-size polish, Unicode/ASCII glyph fallback, optional layout/theme persistence in
      `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json`; verify no blocking modal paths.
- [x] Packaging: `pack-console.ps1` publishes self-contained win-x64 (no trimming surprises),
      produces `artifacts\GTABridge.DevConsole-<ver>.zip`, verifies PE/version/runtimeconfig,
      attaches to release/Setup; update `Documents\GTABridge-Setup` and `README.txt` (version,
      SHA-256, install path `<game>\GTABridge\DevConsole\`). Do not add it to the game folder
      automatically unless `Deploy`/docs say how it is installed.
- [x] Docs: `docs/devconsole.md` (overview, requirements, launch/env vars, layout, every command,
      plugin API example, protocol overview, troubleshooting/fallback, verification logs),
      update `tools/Studio/README.md`/`docs/studio.md` if a Studio "Open DevConsole" button is
      added, update `AGENTS.md` (status/commands/map), `CHANGELOG.md`, `TASKS.md` and site docs as
      applicable; bilingual docs follow the repo's i18n flow if published.
- [x] CI: build/test projects in their own job (net10 SDK; keep `.slnf` untouched), include
      `pack-console.ps1` artifact; ensure Studio/Designer jobs remain green.
- [x] Final in-game verification with a clean game folder and `auto`/`external`/`internal`/`off`
      modes; evidence `gtabridge-*.log` lines for launch/connect/state/command/cleanup; no AV,
      no frame hitch, log file plain; update deliverable copies and report versions/hashes.

**Acceptance:** all tests/builds `-warnaserror` green; zip deployable on a clean machine without
the repo; docs exact; in-game evidence for each mode; fallback verified; deliverables refreshed.

#### Phase 6 - Optional backlog after the core is closed (0.6.0/0.6.1/0.7.0 done 2026-12-17)

- [x] Record/replay sessions: `--record <archive>` (raw NDJSON wire transcript) and offline
      `--replay <archive>` read-only viewer mode with warnings for malformed lines.
- [x] Export HTML/text timeline: local `export [html|text] [ruta]` and `Ctrl+E`; self-contained
      escaped HTML report or plain text.
- [x] Richer charts: per-metric numeric ring (last 60 samples) and sparklines in Dashboard/Plugins.
- [x] Command macros/favorites: persistent `macro`/`macros`/`run`/`@name`/`unmacro` store and
      completion.
- [x] Studio integration button "Open DevConsole" (toolbar + Game tab) for the selected/running
      game with clear install hint when the viewer zip is missing (Studio 0.4.2).
- [x] Plugin-contributed panels: `DevConsole.RegisterPanel(scope, name, title, Func<string>)`
      (also no-scope), bounded snapshot (16 panels / 40 lines / 200 chars, renderer errors become
      `panel error: ...`), state `panels` array, viewer Paneles section (8 sections) and
      HTML/text export support; verified in game with temporary `DevConsolePanelProbe.cs`.
- [x] Multiple local game instances: `--list` enumerates live pipes, `--pid`/`--pipe` select one;
      `PipeDiscovery`/client keep `GTABridge.DevConsole.<pid>` (fixed in 0.3.0).
- [x] Screenshot/crash timeline links: `DevConsole.PublishArtifact(scope, name, kind, label,
      absolutePath)` (state `artifacts`, bounded 32/latest-wins), optional `hello.logDir`,
      crash `crash-*` scanning, viewer **Artefactos** section (9th section), timeline path
      extraction + `Ctrl+O`, local `artifacts`/`open [indice|ruta]` with allow-listed extensions
      (directories/images/docs/log/dump/zip only; exe/bat/cmd/ps1 rejected) and HTML `file:///`
      links in exports; verified in game (`gtabridge-2026-12-17_085952.log`).
- [x] `eval` single-expression C# execution (opt-in, 0.5.0): `GTABRIDGE_DEVCONSOLE_EVAL=1`
      default off, `eval` capability in `hello`, confirmed mutation (`F8` + arbitrary-C# warning),
      `DevConsoleEvalScreener` single-line printable-ASCII guard rail (no statements/loops/lambdas/
      `new`/IO/process/network/reflection/threading; explicitly not a sandbox), out-of-process
      Roslyn compile on a background thread (15 s kill timeout, diagnostics remapped, no CodeDom
      fallback, one compile/run at a time), execution on the game thread, 20 s viewer timeout,
      `= value` results/8 KiB cap, compile/run log lines; verified enabled (`gtabridge-2026-12-17_100943.log`,
      selftest `eval=ok`, `Player.Local.Health => = 100`) and disabled (`gtabridge-2026-12-17_101026.log`,
      `eval=none`); queue timeout moved to monotonic ticks after observing UTC clock jumps.
- [x] Remote/Attach across machines (0.6.0): opt-in `GTABRIDGE_DEVCONSOLE_LISTEN` TCP + TLS 1.2
      listener with ephemeral self-signed certificate pinned by SHA-256 (`--fingerprint`), shared
      token (`GTABRIDGE_DEVCONSOLE_TOKEN`/`_TOKEN_FILE`, constant-time compare, no data before
      `authOk`, 5-failure pause), host-enforced `GTABRIDGE_DEVCONSOLE_REMOTE=observe|control|full`
      policy (default observe; mutations/`snapshot` rejected in observe; `eval` only in full +
      `GTABRIDGE_DEVCONSOLE_EVAL=1`; rejected in `DrainOneCommand` before handlers), single viewer
      slot shared with local pipe priority, viewer `--connect`/`--token`/`--generate-token`,
      TLS pinning/auth fatal states, `REMOTE <POLICY>` badge and local refusals, remote artifacts
      not scanned/opened locally, secret redaction, auth lines excluded from recordings;
      verified in game observe/control/full+eval with loopback (`gtabridge-2026-12-17_104828.log`,
      `_105434.log`, `_105738.log`; archives `devconsole-session-0.6.0-*.ndjson`; two-machine LAN
      not physically exercised). `docs/devconsole-remote.md`, 432 SDK + 24 Core + 181 Studio tests.

### Verification matrix for an implementing agent

1. **Pure tests (no game/network):** protocol golden JSON + malformed/oversize; queue overflow and
   coalescing; reconnect/gaps; command registry/help/autocomplete/validation; filters/history;
   state/formatter null-safety; serialization order; no `Span`/`Memory`; C# 7.3 compatibility.
2. **Process/pipe test:** fake game pipe server + external Core client; disconnect/reconnect;
   blocked reader with timeout; bounded queue memory; multiple sequential clients; shutdown.
3. **In-game (required evidence):** clean game folder (expected `gta-vc.exe` size), plugin list,
   `GTABRIDGE_DEVCONSOLE_AUTOTEST=1` or temporary test plugin; verify viewer absent and present,
   auto/internal/external/off, resize/minimize, console QuickEdit/selection, game save/load/menu,
   command timeout/error, close viewer during streaming; cite `gtabridge-YYYY-MM-DD_HHMMSS.log`
   lines and note any AV/exception (must be none).
4. **Regression:** `dotnet build GTABridge.Managed.slnf -c Release -warnaserror`, SDK tests,
   Studio/Designer tests if touched, `dotnet run --project tools/Generator -- --check`, docs/i18n
   checks when docs touch published site, and existing console tests unchanged.
5. **No-go checks:** any new package in `GTABridge.dll`, any Terminal.Gui/Spectre reference in
   game process, any blocking pipe call on game thread, any command touching game memory off the
   game thread, any change to plain log format, any eval that is enabled by default or bypasses
   the opt-in/confirmation/screen/timeout guards.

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

