# Changelog

Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
The project uses semantic versioning for the packages (`GTABridge.VC`).

## [Unreleased]

### Added

- **GTABridge DevConsole 0.7.0 (Spectre.Console rich output and Comandos autocomplete, 2026-12-17).**
  Viewer-only feature (host/protocol unchanged; SDK still zero new NuGet packages):
  `Spectre.Console 0.57.2` is referenced only by the external viewer Core. New
  `Formatting/SpectreRichOutput.cs` renders renderables off-screen at the content width and
  parses ANSI SGR (truecolor, 256-color, bold/dim/italic/underline/inverse) into a UI-neutral
  `RichDocument`; `UiRichView` draws the spans with Terminal.Gui RGB attributes and supports
  wheel/key scrolling. Dashboard, the `F1` Help overlay, Comandos output (`help` tables/panels,
  styled echoes/errors/warnings/results) and CLI `--help`/`--list` now use Spectre tables,
  rules, panels and markup (the command-output renderer escapes literal brackets; a visual
  replay pass caught and fixed an unescaped `[mutacion]` tag). `CommandCatalog.CompleteItems`
  adds structured suggestions (value, detail, kind, completed line) plus contextual completion
  for `help`, `plugins info <id>`, `inspect`/`nearest`, `log tail`, `export html|text`, macros
  (`run`/`unmacro`/`@name`) and plugin ids; Comandos shows a live up-to-6-row suggestion list
  above the input as you type, `Tab` applies/cycles, `Esc` closes the list (second `Esc` returns
  to the sidebar), `Enter` submits. Themed help/command output uses the active dark/light
  palette and ANSI-only rendering; redirected CLI output stays plain. Tests: 27 Core tests
  (new `CompletionItemsIncludeDetailsContextAndPluginIds` and two `SpectreOutputTests`), 432
  SDK and 181 Studio green; viewer Release `-warnaserror` clean. Evidence: live selftest
  against a clean game folder (`GTABRIDGE_CONSOLE_HOST=internal`, `hooks: 11 | plugins: 0`,
  pipe pid 13960, `gtabridge-2026-12-17_115127.log`) logged `viewer selftest focus
  command-input=ok` and `viewer selftest PASS sections=9 unicode=False theme=dark mode=live
  events=8 state=Running panels=0 artifacts=9 export=ok ping=ok eval=none`; archive
  `devconsole-session-0.7.0-live.ndjson` (74,793 B / 55 lines); replay selftest PASS; visual
  captures of Dashboard and Help Spectre tables. Deliverable:
  `artifacts/GTABridge.DevConsole-0.7.0.zip` (36.4 MB, SHA-256
  `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`) refreshed in
  `Documents\GTABridge-Setup` (0.6.1 removed).
- **GTABridge DevConsole 0.6.1 (Comandos keyboard focus fix, 2026-12-17).**
  Viewer-only fix (no host/protocol changes): Terminal.Gui v2 does not focus a subview when a
  superview has `CanFocus=false`, so the command `TextField` in **Comandos** could never receive
  keyboard focus (typing did nothing unless commands were sent programmatically). `_content` and
  all section views created by `NewSectionView` are now focusable; `SelectSection(Section.Commands)`
  calls `SetFocus()` on `_commandInput`, and pressing Enter/Space on the sidebar Comandos entry
  calls `ShowCommandsInput()`; `Esc` still returns focus to the sidebar. `--selftest` now logs
  `viewer selftest focus command-input=ok|fail` after selecting Comandos. Tests: 24 Core green,
  viewer Release `-warnaserror` clean (SDK 432 and Studio 181 unchanged). Evidence:
  `viewer selftest focus command-input=ok` + `viewer selftest PASS sections=9 ... events=8
  state=Running panels=0 artifacts=9 export=ok ping=ok eval=none` with the 0.6.1 build
  (`gtabridge-2026-12-17_111435.log`, archive `devconsole-session-0.6.1-focus.ndjson` 64,702 B);
  manual UI check typed `ping` + Enter and showed/submitted `> ping`. Deliverable:
  `artifacts/GTABridge.DevConsole-0.6.1.zip` (35.9 MB, SHA-256
  `BB5DF137201D969AB90DB5EBC5C2C6B9407B4F68618AB62D1D37E7E6DFE9A07E`) refreshed in `Documents\GTABridge-Setup` (0.6.0 removed).
- **GTABridge DevConsole 0.6.0 (authenticated remote attach, 2026-12-17).**
  SDK: opt-in `GTABRIDGE_DEVCONSOLE_LISTEN=<ip>:<port>` starts a TCP + TLS 1.2 listener in a
  background thread (`DevConsoleRemote.cs`, net48/x86 BCL only) with a per-start ephemeral
  RSA-2048/SHA-256 self-signed certificate re-imported through PKCS#12 (never persisted); the
  host logs `remote listener on <ip>:<port> tls-sha256=<64 hex> policy=<...>`. Authentication
  requires `GTABRIDGE_DEVCONSOLE_TOKEN` or `GTABRIDGE_DEVCONSOLE_TOKEN_FILE` (16..512 chars,
  first line max 4 KiB; missing/short/invalid config disables the listener with a WARN; fail
  closed): the viewer sends `{"type":"auth","protocol":1,"token":"..."}` after TLS, the host
  compares SHA-256 hashes in constant time, replies `authOk` + normal `hello`/replay/stream or
  the identical `authFail` and closes; nothing is sent before auth and 5 failures in 60 s pause
  accepts for 30 s. `GTABRIDGE_DEVCONSOLE_REMOTE=observe|control|full` (default observe) is
  enforced in `DrainOneCommand` before handlers: observe rejects mutating commands (`tp`,
  `spawn`, plugin mutations), host-write `snapshot` and `eval`; control allows confirmed
  mutations and `snapshot`; `full` adds `eval` only with `GTABRIDGE_DEVCONSOLE_EVAL=1` (normal
  eval opt-in/confirmation/screen/timeouts remain). `hello` always carries
  `transport:"pipe"|"tls"`, remote connections add `remotePolicy` and filter the `eval`
  capability to full+opt-in. Local pipe and remote listener share one viewer slot (local pipe
  waits, remote is rejected while busy). `env` redacts the token/token-file values. Viewer
  Core: `IDevConsoleTransport`/`PipeDevConsoleTransport`/`TlsTcpTransport` (TCP connect, TLS
  1.2/1.3, SHA-256 certificate pinning, auth exchange consumed before the NDJSON reader; auth
  lines never written to recordings/exports or reported as unknown messages), fatal
  `ConnectionState.AuthFailed` on pin mismatch/authFail, retryable network failures,
  `DevConsoleRemotePolicies` refusal mirror. Viewer 0.6.0: `--connect <host:port>`,
  `--token` (or `GTABRIDGE_DEVCONSOLE_TOKEN`), `--fingerprint <64 hex>`, `--generate-token`,
  `REMOTE <POLICY>` badge, Dashboard/Inspector/help policy text, local refusals for disallowed
  mutation/snapshot/eval, remote sessions skip local crash scanning (`hello.logDir`) and refuse
  local `open`/`Ctrl+O` for game-machine artifact paths, selftest runs eval only when offered
  (`eval=ok` full+eval; `eval=none` observe/control).
  Tests: 432 SDK (26 `DevConsoleTests`) + 24 Core + 181 Studio; Release `-warnaserror` clean.
  In-game evidence (loopback `127.0.0.1`, clean game folder `hooks: 11 | plugins: 0`):
  `gtabridge-2026-12-17_104828.log` (observe, wire probe authOk/hello tls/observe/no eval,
  ping/player ok, host rejects tp/snapshot/eval, viewer selftest `PASS sections=9 ...
  artifacts=0 export=ok ping=ok eval=none`, archive `devconsole-session-0.6.0-observe.ndjson`
  76,171 B / 61 lines, no auth/token), `gtabridge-2026-12-17_105434.log` (control, tp/snapshot
  executed, eval rejected, selftest `ping=ok eval=none`, archive 75,641 B), `gtabridge-2026-12-17_105738.log`
  (full + `GTABRIDGE_DEVCONSOLE_EVAL=1`, `Player.Local.Health` => `= 100` compiled 763 ms,
  wrong token -> `authFail` + `remote auth failed from 127.0.0.1` without token, selftest
  `eval ok lines== 100` and `PASS ... events=19 ... export=ok ping=ok eval=ok`, archive
  `devconsole-session-0.6.0-full-eval.ndjson` 76,830 B / 67 lines capability `eval`,
  `commandResult` `["= 100"]`, `TOKEN=<redacted>`). Wrong fingerprint covered by Core TLS test;
  two-machine LAN not physically exercised. Design/contract: `docs/devconsole-remote.md`.
  Deliverable: `artifacts/GTABridge.DevConsole-0.6.0.zip` (35.9 MB, SHA-256
  `FD7958250A9C9C5E87C0C2544D493C8C29F5265EB67A3AB8785F3D453EED588F`) refreshed in
  `Documents\GTABridge-Setup` (0.5.0 removed).
- **GTABridge DevConsole 0.5.0 (opt-in C# eval, 2026-12-17).**
  SDK: `GTABRIDGE_DEVCONSOLE_EVAL=1` opts in (default off; a WARN is logged on host start
  and `"eval"` is appended to `hello.capabilities`). `eval <expresion C#>` is a builtin
  mutation requiring `confirmed=true` and a running game; the raw expression is preserved
  verbatim and screened by `DevConsoleEvalScreener` (single printable-ASCII expression,
  max 1,024 chars; rejects statements/blocks/loops/lambdas/`new`/interpolation/comments and
  process/file/network/reflection/threading/environment/exit tokens; explicitly **not** a
  security sandbox). `DevConsoleEvalCompiler` compiles on a named background thread with the
  Roslyn toolchain discovered by `SourceCompiler` (same references, `GTABRIDGE_CSC` override,
  15 s kill timeout, temp dir cleaned, diagnostics remapped to `eval(1,...)`, no CodeDom
  fallback); `DevConsoleEvalRunner` executes on the game thread in `DrainEvalReady` (one
  compile/run at a time), formats results as `= value` (invariant culture, `null`, 8 KiB cap)
  and turns runtime exceptions into `eval runtime error: ...`. Queue age timeout now uses
  monotonic `Stopwatch` ticks instead of wall-clock UTC (fixing false `command timed out`
  results after system clock adjustments). Viewer 0.5.0: `eval` in the command catalog with
  an explicit arbitrary-code security warning and `F8` confirmation, raw expression
  extraction (`CommandCatalog.TryGetEvalExpression`, quotes preserved), local refusal when
  the host lacks the `eval` capability, `EVAL` header badge, Dashboard warning, help text,
  20 s eval timeout, selftest runs a confirmed `Player.Local.Health` eval when offered (waits
  up to 20 s and logs `eval=ok|error|timeout|none`), help/confirm text updates.
  Tests: 425 SDK (19 `DevConsoleTests`) + 20 Core + 181 Studio. Evidence (final DLL + zip):
  `gtabridge-2026-12-17_100943.log` (eval enabled: opt-in warning, host pid 2664,
  `hooks: 11 | plugins: 0`, `Player.Local.Health` compiled in 289 ms -> `= 100`, selftest
  `sections=9 ... artifacts=9 export=ok ping=ok eval=ok`, 61-line archive with capability
  `eval` and `lines:["= 100"]`), `gtabridge-2026-12-17_101026.log` (disabled: no warning,
  capability list without `eval`, selftest `... ping=ok eval=none`, 55-line archive).
  Deliverable: `artifacts/GTABridge.DevConsole-0.5.0.zip` (35.9 MB, SHA-256
  `F79714B11FAB949F467A28102EEC15C9E1F83E5322126FF0EE9FC99426B7AB7B`). Remote attach shipped
  in 0.6.0.
- **GTABridge DevConsole 0.4.0 (artifact links: crash folders, screenshots and timeline links, 2026-12-17).**
  SDK: `DevConsole.PublishArtifact(scope, name, kind, label, absolutePath)` (no-scope overload)
  publishes screenshot/file links (max 32, same scope/name latest wins, absolute single-line
  path <=512 chars, kind `[A-Za-z0-9_-]`); state gains optional `artifacts`
  (`id`/`kind`/`label`/`path`); hello gains optional `logDir` (Diagnostics.LogFile folder).
  Viewer: new **Artefactos** section (9 sections) listing crash `crash-*` folders under
  `hello.logDir` (up to 32, with files) and plugin artifacts; detail shows kind/id/path/exists/
  size/modified; `Enter`/`Ctrl+O`/local `open [indice|ruta]` opens only directories and
  allow-listed image/doc/log/dump/archive extensions (exe/bat/cmd/ps1 rejected); local
  `artifacts` lists with indices; Eventos/Errores detail extracts existing local file paths
  from the selected entry and `Ctrl+O` opens the first; HTML/text exports add an Artefactos
  section (HTML `file:///` links + crash file list). Selftest reports `sections=9 ...
  artifacts=N`. Tests: 422 SDK (16 `DevConsoleTests`) + 19 Core + 181 Studio. Evidence:
  `gtabridge-2026-12-17_085952.log` (temporary `DevConsoleArtifactProbe.cs` publishing
  `artifactprobe.shot`/`artifactprobe.status` and temporary `crash-20261217-000001`, removed
  afterwards; live selftest `sections=9 ... panels=1 artifacts=11 export=ok ping=ok`, replay
  `mode=replay ... panels=1 artifacts=11 export=ok ping=none`, 58-line archive). Deliverable:
  `artifacts/GTABridge.DevConsole-0.4.0.zip` (35.9 MB, SHA-256
  `F41BF2FF88EBA84505C6BE5F9AA96940E3163F3948572763015592F459FF00B6`). `eval` and remote
  cross-machine attach remain backlog.
- **GTABridge DevConsole 0.3.0 (plugin panels and multiple local instances, 2026-12-16).**
  SDK: `DevConsole.RegisterPanel(scope, name, title, Func<string>)` (and no-scope overload)
  registers read-only panels rendered on the game thread in the ~4 Hz state snapshot; bounded
  to 16 panels, 40 lines and 200 chars/line, duplicate/invalid names warn and a throwing
  renderer becomes `panel error: ...` without disturbing the game. `state` gains an optional
  `panels` array (`id`/`title`/`lines`), additive in protocol 1. Viewer: new **Paneles**
  section (8 sections; list + detail), export includes panels, selftest reports `panels=N`;
  `--list` enumerates live local `GTABridge.DevConsole.<pid>` sessions and `--pid`/`--pipe`
  select one among multiple game instances; `PipeDiscovery.TryGetPid` accepts both full and
  short protocol names. Plugin docs now register commands/panels in the plugin constructor
  (`PluginInit` is the base-type hook, not a per-plugin static). Tests: 421 SDK (15
  `DevConsoleTests`) + 18 Core + 181 Studio. Evidence: `gtabridge-2026-12-16_234224.log`
  (temporary `DevConsolePanelProbe.cs` registering `panelprobe.status`, removed afterwards;
  `plugins: 1`, `--list` pid 12804, live selftest `sections=8 ... panels=1 export=ok ping=ok`,
  replay `mode=replay ... panels=1 export=ok ping=none`, 54-line archive with panel lines).
  Deliverable: `artifacts/GTABridge.DevConsole-0.3.0.zip` (35.9 MB, SHA-256
  `074F3A642BDA24C53EA3C11FD254A3BE50C3A5C8D8A0B4CBBBE90FC51F275151`). `eval` and remote
  cross-machine attach remain backlog (eval needs an explicit sandbox/opt-in design).
- **GTABridge DevConsole 0.2.0 (recording/replay, export, macros, metric sparklines, 2026-12-16).**
  Viewer: `--record <archive>` saves the raw NDJSON wire transcript; `--replay <archive>` opens it
  offline read-only (`REPLAY`; commands rejected; malformed lines become warnings); `export
  [html|text] [ruta]` and `Ctrl+E` write a self-contained escaped HTML timeline or plain text;
  persistent command macros (`macro <nombre> = <comando...>`, `macros`, `run <nombre>`,
  `@<nombre>`, `unmacro <nombre>`) in `macros.json`; per-metric 60-sample sparklines in
  Dashboard/Plugins. Core adds `SessionArchive`, `SessionExport`, `CommandMacroStore`,
  `MetricSampler` and `DevConsoleClient.WireLine`. Game host fixes pipe normalization so
  `\\.\pipe\GTABridge.DevConsole.<pid>` keeps its protocol prefix (manual `--pid`/`--pipe` and
  pipe discovery now work); timeout results log one warning. Tests: 420 SDK (14
  `DevConsoleTests` including pipe normalization) + 17 Core tests. Evidence:
  `gtabridge-2026-12-16_230701.log` (live record selftest `mode=live events=8 state=Running
  export=ok ping=ok`, replay `mode=replay ... ping=none`, 49-line archive). Deliverable:
  `artifacts/GTABridge.DevConsole-0.2.0.zip` (35.9 MB, SHA-256
  `E2D55B98C3ED77C46CB1C00D1ADA045A3CBD53808289A643B46C39E3F2239168`). `eval`/C# execution is
  not included (needs explicit sandbox/opt-in design); plugin panels/remote attach remain backlog.
- **GTABridge Studio 0.4.2 (DevConsole button, 2026-12-16).** Toolbar and Game tab add a
  **DevConsole** button that finds and starts `GTABridge.DevConsole.exe` for the selected or
  running game (`--pid` when open), searching `<game>\GTABridge\DevConsole\`, next to Studio,
  `DevConsole`, setup sibling folders, repository build and `PATH`, with a clear install hint
  when the zip is not extracted. 181/181 Studio tests (9 `DevConsoleLauncherTests`); deliverable
  `artifacts/GTABridge.Studio-0.4.2.zip` (SHA-256
  `CD32DB3DC16D78088655366BB23237A05315162F7F72BB1C1A94C2053EEA1A23`).
- **GTABridge DevConsole 0.1.0 (external interactive development terminal, 2026-12-16).**
  Game side (`GTABridge/Base/DevConsole*.cs`, net48/x86, zero new NuGet packages): bounded
  lock-guarded ring/metric/command queue, background named-pipe writer
  (`\\.\pipe\GTABridge.DevConsole.<pid>`, NDJSON protocol 1 with hello/replay), guarded O(1)
  state snapshots at ~4 Hz (including `plugins` and `commands`), game-thread command draining
  with 5 s timeout, public `DevConsole` API (`PublishMetric`, `RegisterCommand`, `Event`) and
  builtins (`help`, `ping`, `plugins [info]`, `player`, `inspect`, `tp`/`spawn` guarded by
  `confirmed=true`, `hooks`, `env`, `log tail`, `metrics`, `snapshot`). Switches:
  `GTABRIDGE_CONSOLE_HOST=auto|internal|external|off`, `GTABRIDGE_DEVCONSOLE_PATH`,
  `GTABRIDGE_DEVCONSOLE_STATE=0`, `GTABRIDGE_DEVCONSOLE_AUTOTEST=1`; internal ANSI console and
  plain log files unchanged. Viewer (`tools/DevConsole/`: Core + Terminal.Gui 2.6.0 net10.0
  x64 self-contained, direct `System.Text.Json 11.0.1`): Dashboard, Eventos (filters/follow/
  detail, 10k bounded history), Plugins, Entidades (read-only inspector), Comandos (history,
  Tab completion, F8 mutation confirmation, 5 s timeout), Inspector (`env`/`hooks`/`snapshot`),
  Errores, F1 help, dark/light themes, `--ascii`, `--selftest`, settings/viewer log in
  `%LOCALAPPDATA%\GTABridge\DevConsole`. Packaging `pack-console.ps1`, release/CI `devconsole`
  job, `docs/devconsole.md`, `tools/DevConsole/README.md`. Evidence:
  `gtabridge-2026-12-16_222635.log` (`autotest PASS protocol=1 ... commands=14`, auto-launch
  and live Dashboard with SDK 1.6.0/RUNNING), 13 SDK `DevConsoleTests` + 12 Core tests (419 SDK
  tests total), viewer selftest `PASS sections=7 ... ping=ok`, deliverable
  `artifacts/GTABridge.DevConsole-0.1.0.zip` (35.9 MB, SHA-256
  `C794969425E9010B93A1D18A2D45B53E10E1E59AD52CC1B9A61035BB10227817`).
- **P2 D1 documentation and consistency cleanup.** `Player.MaxHealth`/`MaxArmour` XML docs now
  match the generated `IncreaseMaxHealth` (0x055E)/`IncreaseMaxArmor` (0x055F) and the
  `CPlayerInfo` setters. `docs/comandos-gameplay.md` (ES/EN) fixes `SetFreeHealthCare` (0414),
  the `IncreaseMaxArmor` spelling and the ceiling opcodes, and documents the E7 physics/attachment,
  `World.FindPath`, audio-zone and `cDMAudio` controls. `docs/gameplay-implementacion.md` (ES/EN)
  removes the pending `Ped.ClearFollowPath` (generated 0549), reconciles the health/armour
  ceilings, refreshes the easy-layer catalogue and adds §5.48 with the `CHud` buffers/state,
  `CTheScripts.StartNewScript(string)` limitation, W7/E7 notes and D1 evidence.
  `docs/cobertura-vc.md` (ES/EN) adds the P1/P2 addresses and coverage notes (`CHud`,
  `CTheScripts`, `CPhysical`/`CPed`, `CPathFind`, `CTheZones`, `cDMAudio`, W7, player ceilings).
  `DocsConsistencyD1Tests` cover the docs/opcode agreement without native calls; API snapshots,
  static docs and `check-i18n --strict` regenerated; verified in game with `mimenu test
  p2-d1-docs-consistency: PASS` (`gtabridge-2026-12-15_172533.log`).
- **P2 E7 physics, attachments, pathfinding, audio zones and audio controls.** `Ped`, `Car` and
  `MapObject` gain `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce` and `ApplyTurnImpulse`
  (native `ApplyMoveForce`/`ApplyTurnForce` and direct `MoveSpeed`/`TurnSpeed` deltas), plus
  `TurnSpeed` and `MapObject.Velocity`; `Ped.AttachTo`/`Detach`/`IsAttached` use
  `CPed.AttachPedToEntity`/`DettachPedFromEntity`/`AttachedTo` with `PositionAttachedPed`, and
  `CPhysical` adds `PlacePhysicalRelativeToOtherPhysical`/`RemoveRefsToEntity`. `CPathFind`
  wraps the native `DoPathSearch` with typed `CPathNode[]` results and
  `PathTypeCar`/`PathTypePed`/`DefaultDistanceLimit`; `World.FindPath` adds pedestrian/car
  overloads. `Zone` exposes audio-zone queries (`AudioZoneAt`, `AudioZoneNameAt`,
  `AudioZoneIndexAt`, `AudioZoneByIndex`, `AudioZoneCount`, `ZoneAudioInfo`) over `CTheZones`.
  `Audio` adds guarded `cDMAudio` controls (`SetEffectsMasterVolume`, `SetMusicMasterVolume`,
  `SetEffectsFadeVolume`, `SetMusicFadeVolume`, `SetRadioInCar`, `PlayFrontEndTrack`,
  `StopFrontEndTrack`, `IsMp3RadioAvailable`). Native delegates are lazily bound and guarded so
  the new paths stay inert outside gta-vc.exe. `EasyLayerE7Tests` cover the surface and pure
  guards; verified in game with `mimenu test p2-e7-physics-path-audio: PASS`
  (`gtabridge-2026-12-15_171334.log`).
- **P2 W7 wrappers.** `CCamera` adds the remaining control/query methods (look direction,
  first-person and spline queries, `TakeControl*`, fixed-mode/zoom/transition/interpolation,
  cutscene/motion-blur and `TryToStartNewCamMode`); `CAnimManager` wraps the VC block lifecycle
  found in gta-vc.exe (refs, add/remove block, `LoadAnimFile(s)`, `RegisterAnimBlock`,
  `CreateAnimAssocGroups`, `GetAnimGroupName`, `GetAnimation`, `UncompressAnimation`,
  `Shutdown`/`Initialise`); `CRadar` adds draw helpers, `GetActualBlipArrayIndex`,
  `GetNewUniqueBlipIndex`, `SetRadarMarkerState`, `TransformRealWorldToTexCoordSpace` and
  radar blip save/load; `CPlaceable` adds `IsWithinArea`, `SetOrientation`/`GetOrientation` and
  `GetMatrix`; `CFileLoader` adds RenderWare-backed texture dictionary load/save/add/destroy;
  `CClumpModelInfo` adds `GetFrameFromName`; the small helpers add `CBox.Set`, `CSphere.Set`,
  `CColSphere.Set`/`IntersectRay`, `CColBox.Set`/`CopyFrom`, `CQuaternion.Get`/`Set` (fixing
  `GetAxisAngle` to the half-angle convention), `CKeyboardState.Clear`, `CPad` cheat/input helpers
  (`DoCheats`, `EditCodesForControls`, `ReconcileTwoControllersInput`, `KeyBoardCheatString`) and
  the three remaining `CWeapon` static methods. Native delegates are lazily bound and new paths
  validate pointers/game image so they are inert outside gta-vc.exe. `WrapperW7Tests` cover the
  pure surface/guards; verified in game with `mimenu test p2-w7-wrappers: PASS`
  (`gtabridge-2026-12-15_165634.log`).
- **P1 easy layer E1-E6.** `World.Raycast`/`Trace` return a `RaycastHit` (hit, point, normal,
  surface/piece ids A/B, resolved `Entity`, raw pointer, distance) over
  `CWorld.ProcessLineOfSight`, with `RaycastFlags` validation, game-thread/finite guards;
  `World.RaycastVertical`/`TraceVertical` wrap `ProcessVerticalLine` (passing the ending Z the
  native expects, `origin.Z - distance`), `World.TestSphere` wraps
  `TestSphereAgainstWorld` with stale-ignore handling. `Weapon.Info`/`TryGetInfo` expose
  read-only `WeaponStats` from `CWeaponInfo` plus `GetFireType` (weapon or weapon.dat name), with
  non-weapon enum guards. `Marker`/`MarkerType` expose the 32 3D markers (create with
  Arrow/Cylinder, typed properties for id/type/position/size/colour/pulse/rotation/range/
  brightness, idempotent remove; `PlaceMarker` distance-modulates the alpha of Cylinder markers
  while the `Colour` setter writes the exact RGBA, and `Marker.Count` scans live slots instead of
  the per-frame `C3dMarkers.NumActiveMarkers` render counter) and are tracked by `MissionScope`; `World` adds
  `SetPedsOnFire`, `SetCarsOnFire`, `SetPedsChoking`, creator-aware `TriggerExplosion`,
  `UseDetonator` and `ExtinguishCarFires` with stale-creator checks. `SaveGame` adds guarded
  `SaveSlot`, `DeleteSlot`, `PopulateSlotInfo`, `ErrorCode`, `CheckSlotDataValid`/`IsSlotValid`,
  `InspectSlot`/`InspectSlotFile` (empty/corrupt/valid), with playable-game preconditions.
  `Model` adds read-only metadata (`InfoName`, game name, bounds/dimensions/radius/colmodel,
  vehicle type/class/doors/wheels/handling id/flags, ped fields). `Hud` exposes
  `IsHelpMessageDisplayed`, state, zone/vehicle name overrides, `GetRidOfAllHudMessages`;
  `Text.MeasureWidth`/`Measure` wrap `CFont.GetStringWidth`; `Camera.GetScreenRect`/`ScreenRect`
  expose the HUD screen rectangle. `EasyLayerP1Tests` cover the pure guards and file inspection.
- **P1 W6 `CPhysical`, `CMatrix`, `CEntity` and `CWeaponInfo` basics.** `CPhysical` wraps
  `ApplyMoveForce`, `ApplyTurnForce`, `ApplyMoveSpeed`, `ApplyTurnSpeed`, `ApplyAirResistance`,
  both `ApplyFriction` overloads, `CheckCollision`, `GetHasCollidedWith`, `AddCollisionRecord`,
  `AddToMovingList`/`RemoveFromMovingList`/`RemoveAndAdd`, virtual `ProcessEntityCollision`
  (vtable slot 17) and the collision-record array (`GetCollisionRecord`/`TryGetCollisionRecord`),
  and fixes the `CollideInfo`/`NumCollisionRecords`/`field_E7` offsets plus adds
  `CollisionList`, `MovingListNode`, `CollideExtra`, `PhysColliding`, `MoveFlags`, `CollFlags`,
  `LastCollType` and `ZoneLevel`. `CMatrix` adds `GetPosition`/`GetRight`/`GetForward`/`GetUp`,
  `Translate`, `Rotate*`, `SetRotate*` (including inline `SetRotateYOnly`), `SetTranslate*`,
  `SetScale`, `ResetOrientation`, `SetUnity`, `Reorthogonalise`, `CopyOnlyMatrix`,
  `CopyToRwMatrix`, `Update`, `Attach`/`AttachRW`/`Detach`, `TransformPoint` and `Multiply3x3`,
  with lazy native binding so the type stays safe outside the game. `CEntity` adds
  `GetColModel`, `GetBoundRadius`, `GetHeading`, `SetPosition` and `TransformFromObjectSpace`;
  `CWeaponInfo` adds `FindWeaponFireType`. `PhysicsWrapperTests` and the prologue/vtable checks
  cover it.
- **P1 W5 `CTheScripts` cleanup/mission helpers and `CRunningScript`/`CTheZones` helpers.**
  `CTheScripts` adds `IsPlayerOnAMission`, `IsPlayerStopped`, `IsVehicleStopped`,
  `CleanUpThisPed`/`CleanUpThisVehicle`/`CleanUpThisObject`, `RemoveThisPed`,
  `ClearSpaceForMissionEntity` (with vector finite + entity validation), `Process`,
  `DrawScriptSpheres`, `UndoBuildingSwaps`, `UndoEntityInvisibilitySettings`,
  `UpdateObjectIndices`, `RemoveScriptTextureDictionary`, `Init`, `StartTestScript`,
  `ReadMultiScriptFileOffsetsFromScript` and `ReadObjectNamesFromScript`, all with lazy delegate
  binding so touching the type outside the game stays safe; `StartNewScript(int)` validates the
  ScriptSpace range and `StartNewScript(string)` now throws a documented
  `NotSupportedException` (VC `main.scm` has offsets, not engine-visible names).
  `GetScriptSlot`/`AllScriptSlots` return the 128 static slots active or not (`IsActive` tells
  them apart), matching the free-list pool at `0x7DFC40`.
  `CRunningScript` adds `Init`, `CollectParameters` (pointer and `int[]`), `UpdateCompareFlag`
  and `GetScriptSpaceBase`. `CTheZones` adds the remaining header helpers: `CreateZone`,
  `FindNextZoneByLabelAndReturnIndex`, `Init`, `InitialiseAudioZoneArray`,
  `InsertZoneIntoZoneHierRecursive`, `ZoneIsEntirelyContainedWithinOtherZone`, `LoadAllZones`,
  `LoadOneZone`, `SaveAllZones`, `SaveOneZone` (the per-zone calls advance `data` and use
  `size` as a running byte counter incremented by 0x38, not a capacity limit; `SaveAllZones`
  overwrites `size` with 0x8BE0), `PostZoneCreation`, `SetPedGroup`,
  `SetZoneCarInfo`, `SetZoneCivilianCarInfo` and `SetZonePedInfo`, with pointer/enum/array
  guards. `ScriptsWrapperTests` and the prologue checks cover it.
- **P1 W4 `CHud` complete and safe.** `CHud` now wraps `Draw`, `DrawAfterFade`, `DrawFadeState`,
  `GetRidOfAllHudMessages`, `Initialise`, `IsHelpMessageBeingDisplayed`, `ReInitialise`,
  `ResetWastedText`, `SetBigMessage`, `SetMessage`, `SetPagerMessage`, `SetVehicleName`,
  `SetZoneName` and `Shutdown`, plus typed HUD state fields (message/zone/vehicle timers and
  states, wanted/energy/weapon/clock state, flash and draw flags, current names and stored
  message text). `SetHelpMessage` was fixed to marshal both bool flags as U1 and to pass a
  persistent UTF-16 buffer instead of a managed string; `SetZoneName`/`SetVehicleName` store
  the pointer natively, so they always pass persistent native buffers (hard rule 10).
  `HudWrapperTests` and the prologue checks cover it.
- **P1 W3 `CPlayerInfo` and `CPlayerPed` wrapper methods and fields.** `CPlayerInfo` adds
  `Clear`, `Process`, `IsPlayerInRemoteMode`, `IsRestartingAfterDeath`/`IsRestartingAfterArrest`,
  `KillPlayer`, `ArrestPlayer`, `CancelPlayerEnteringCars`, `MakePlayerSafe`, `BlowUpRCBuggy`,
  `SavePlayerInfo`/`LoadPlayerInfo`, `FindClosestCarSectorList` and the missing
  `VehicleEx`/`HookerMoneyTimer`/`HookerTime`/`FadeAfterRemoteVehicleExplosion`/
  `BustedAudioStatus`/`LastBustMessageNumber`/`SkinTexture` properties. `CPlayerPed` adds
  `ReactivatePlayerPed`/`DeactivatePlayerPed`, `GetPlayerInfoForThisPlayerPed`,
  `ProcessPlayerWeapon`, `MakeObjectTargettable`, `KeepAreaAroundPlayerClear`,
  `DoStuffToGoOnFire`, `FindWeaponLockOnTarget` and `EvaluateTarget`, with validated pointers,
  player indices and finite arguments. `MakeObjectTargettable` takes the single object-handle
  argument verified in the binary (`ret 4`); the plugin-sdk header's second bool does not exist
  in VC 1.0 EN and passing it would unbalance the stack. `PlayerWrapperTests` and the prologue
  checks cover it.
- **P1 W2 `CVehicle`, `CAutomobile` and subtype wrapper methods.** `CVehicle` adds virtual
  dispatchers for `GetComponentWorldPosition`, `IsComponentPresent`, `SetComponentRotation`,
  `OpenDoor`, `IsDoorReady`/`IsDoorFullyOpen`/`IsDoorClosed`/`IsDoorMissing`, `IsOpenTopCar`,
  `BlowUpCar`, `BurstTyre`, `GetHeightAboveRoad` and `PlayCarHorn`, and thiscall wrappers for
  `CanPedEnterCar`/`CanPedExitCar`, `IsUpsideDown`/`IsOnItsSide`, `ExtinguishCarFire`,
  `InflictDamage`, `AddPassenger` (two overloads), `RemovePassenger` and `SetDriver`, all with
  pointer/entity/enum/finite guards. `CAutomobile` adds `Fix`, `PopBoot`, `CloseBoot`,
  `PlaceOnRoadProperly`, `SetTaxiLight`, `SetDoorDamage`/`SetBumperDamage`/`SetPanelDamage`,
  `KnockPedOutCar`, `DoDriveByShootings` and `VehicleDamage`. Subtypes add `CBike.Fix`/
  `KnockOffRider`/`DoDriveByShootings`/`VehicleDamage`, `CBoat.AddWakePoint`/`PruneWakeTrail`/
  `ApplyWaterResistance`/`DoDriveByShootings`, `CHeli.SendDownSwat`, static `CPlane.LoadPath` and
  `CTrain.AddPassenger`. `CloseBoot` closes the boot through virtual `OpenDoor` (boot node 18,
  `eDoors.BOOT`, ratio 0); plugin-sdk's 0x585D80 is really the side-door closer. `DoDriveByShootings` on
  `CAutomobile`, `CBike` and `CBoat` skips the
  native when there is no valid driver (the native dereferences `m_pDriver` at `+0x1A8`
  unconditionally), and `CBoat.ApplyWaterResistance` guards a missing `m_pBoatHandling` block.
  `VehicleWrapperTests` and the prologue/vtable checks cover the build.
- **P1 W1 `CPed` practical wrapper methods.** `CPed` now wraps the mission/mod-facing
  `CPed.cpp` subset with validated `this` and pointer arguments: state (`AimGun`, `Attack`,
  `Avoid`, `Flee`, `Idle`, `Pause`, `SetIdle`, `ClearObjective`, `ClearFollowPath`,
  `ClearWaitState`, `SetMoveState`, `SetAttackTimer`), perception (`CanSeeEntity`,
  `OurPedCanSeeThisOne`, `CheckThreatValidity`, `ReactToAttack`, `ReactToPointGun`, `SetAttack`,
  `SetLook`, `SetLookFlag`, `ClearLookFlag`, `SetAimFlag`, `ClearAimFlag`, `SetFlee`),
  weapons/damage (`AddWeaponModel`, `GiveDelayedWeapon`, `GrantAmmo`, `SetAmmo`,
  `GetWeaponSlot`, `SetCurrentWeapon`, `InflictDamage`, `ClearWeapons`, `Dress`, `Undress`),
  objectives (`SetObjective` overloads, `SetPedStats`), attachments/collision
  (`AttachPedToEntity`, `DettachPedFromEntity`, `PositionPedOutOfCollision`,
  `PlacePedOnDryLand`, `IsPedShootable`, `IsGangMember`, `GetNearestDoor`, `KillPedWithCar`,
  `WarpPedIntoCar`) and typed `bfFlagsA..M` bit properties plus `NextPathNode`/`LastPathNode`
  and `GetPathNodeState`. Raw flag/path-node fields stay for compatibility. `PedWrapperTests`
  and the prologue check cover the build.
- **Console presentation (11.1).** The allocated console gets the title
  `GTABridge <version> - GTA Vice City`, a taller scrollback buffer, a console-only ASCII banner
  and ANSI/VT colours for timestamp, level (`Trace`/`Debug`/`Info`/`Warn`/`Error`) and plugin
  context; the log file keeps the plain lines (`ConsolePresentation`, internal). Colours fall back
  to plain on old consoles, redirected output, `NO_COLOR` or `GTABRIDGE_CONSOLE_STYLE=plain`
  (`=color` forces them). Verified in game with `mimenu test 11.1-console: PASS`
  (`gtabridge-2026-12-14_180654.log`): title, banner in the console buffer, console mode `0x7`
  (VT enabled) and a log file without escape sequences.
- **Camera FOV, aim point and weapon mode (11.2).** `Camera.FieldOfView` /
  `ResetFieldOfView()` apply a persistent override (20..150 degrees) to `CDraw.FOV` after
  `CGame::Process` so the next render uses it; `Camera.AimPoint` / `ResetAimPoint()` read/write the
  normalised screen aim point (`CCamera::m_f3rdPersonCHairMultX/Y`, 0..1, defaults
  `0.53`/`0.40`); `Camera.AimTarget` round-trips `CCamera::UpdateAimingCoors`;
  `Camera.SetWeaponMode` / `ClearWeaponMode` / `IsFirstPersonWeaponMode` queue and clear a player
  weapon camera mode with validation. New `CCamera` wrappers: `AimingTargetCoors`,
  `PlayerWeaponMode`/`MinZoom`/`MaxZoom`, `SetNewPlayerWeaponMode` (0x46B90D),
  `ClearPlayerWeaponMode` (0x46FE51), `UpdateAimingCoors` (0x467A8C),
  `Using1stPersonWeaponMode` (0x46B8E2) and `Find3rdPersonQuickAimPitch` (0x46F7C6). Verified in
  game with `mimenu test 11.2-camera-fov-aim: PASS` (`gtabridge-2026-12-14_180654.log`).
- **Save-slot titles (11.3).** `GTABridge.Gameplay.SaveGame` lets a mod write the slot description
  instead of the game's `ITBEG` fallback ("Al principio..."): `SaveGame.Title` sets the title for
  every save the game writes while active (lazy `C_PcSave::SaveSlot` detour patches the freshly
  written file, recomputes the additive checksum and calls `PopulateSlotInfo`),
  `SaveGame.SetSlotTitle(slot, title)` patches an existing save file (+ `PopulateSlotInfo`),
  `SlotTitle`/`TryGetSlotTitle` read it back and `GetSlotPath` returns the game's path. Slots are
  0..7, titles 1..22 printable characters, stored in the 0x30-byte UTF-16LE description of block
  0. The pure `SaveFileFormat` helper validates the block chain and checksum and is covered by
  temp-file tests. Verified in game with `mimenu test 11.3-save-title: PASS`
  (`gtabridge-2026-12-14_180654.log`): SaveSlot override, existing-slot patch with accents, slot
  table refresh and the default description restored after clearing `Title`.
- **Generic combat helpers (11.4).** `CWeapon` wraps the VC fire methods (`Fire` 0x5D45E0,
  `FireFromCar` 0x5D44E0, `FireMelee`, `FireInstantHit` 0x5D1140, `FireShotgun` 0x5CD340,
  `FireProjectile` 0x5CCF90, `FireAreaEffect`, `FireSniper`, `TakePhotograph`,
  `FireM16_1stPerson`, `FireInstantHitFromCar`, `LaserScopeDot`, `AddGunshell`, `DoBulletImpact`,
  lifecycle/update and static helpers). `CProjectileInfo.MaxProjectiles = 32`;
  `CBulletInfo.TryAddBullet` exposes the native boolean result while `AddBullet` stays void. The
  easy layer adds `Combat.Fire`/`FireFromCar` (guards with fixes, no allocation), `Crosshair`
  over `CWeaponEffects` (`Show`/`Clear`/`Visible`/`Position`/`Color`/`Size`/`Rotation`; `Show`
  stores the colour before `MarkTarget`), and live-slot structs `Bullet` (100 slots) and
  `Projectile` (32 slots) with `Count`/`All`/`ForEach`/`At`/`TryGetAt`, `Spawn`, `RemoveAll`/
  `RemoveDetonators` and creator/source resolution through `GameplayRuntime.EntityFromPointer`.
  `CWeapon.FireProjectile` for the player only launches while an aiming camera mode is active
  (`Camera.Mode = CameraMode.RocketLauncher`, etc.); the test arms and restores it. `CombatTests`
  add table-size, inert-default, guard and crosshair-size checks (351 tests). Verified in game
  with `mimenu test 11.4-combat: PASS` (`gtabridge-2026-12-14_185835.log`): crosshair
  round-trip, bullet spawn/forEach/tryGet/expiry, projectile spawn/track/remove, MP5
  `Combat.Fire` clip 100->99, `FireInstantHit` and rocket `FireProjectile` with the camera armed.
- **Experimental drive-by/CarTurret probe (11.5).** `mimenu test 11.5-driveby-turret: PASS`
  (`gtabridge-2026-12-14_190715.log`) proves the generic helpers are enough without adding a
  CarTurret API to the SDK: Uzi drive-by left/right inside an admiral consumes a round per shot
  (clip 50->49->48), the on-foot guard throws, the target crosshair round-trips in the car, and
  a rocket spawned with the car as creator is tracked back to `Car#769` and removed. The
  experimental `CarTurretProbe` plugin (F8 arm/disarm, F9 report; logs `shot=1 ... clip=30->29`)
  stays outside the repository in `C:\Users\ete\Documents\GTABridge\CarTurretProbe` and is not
  part of the SDK release or packages.
- **RecoilModes low-level wrappers.** Added the two wrappers the external `RecoilModes`
  experiment needed: `CCamera.Find3rdPersonCamTargetVector` (0x46F890) and the
  `CSprite2d.Draw(CRect, CRGBA, u1..v4)` overload (0x5786A0) used by the HUD crosshair.
  The easy layer adds `Camera.GetAimRay(distance, weaponPos, out source, out target)`, which
  validates the game thread, a finite positive distance and a finite weapon position, returns the
  native bool (true on the normal third-person path, false while look-behind is held) and still
  fills both vectors in both cases. `PlayerMissionCameraTests` adds the guard checks;
  `GameInfoTests` checks both prologues when `gta-vc.exe` is present (352 tests). The UV overload
  stays in the ViceCity drawing layer: the easy layer's HUD sprites are SCM slots without UVs.
- **Version 1.6.0.** SDK version bumped from 1.5.0 to 1.6.0; 351 unit tests.

### Removed

- **The internal test/demo plugins.** `VCTest`, `VCTrainer`, `VCVehicleSpawner`, `VCGameDemo`,
  `VCGameplayDemo` and `VCGlobalVarDemo` were removed from the repo, from `GTABridge.sln`,
  `GTABridge.Managed.slnf` and the game folder; `Deploy` now only copies `GTABridge.dll` and
  `GTABridge.Smoke.net.dll`. `GTABridge.Smoke` (in-game verification) and `GTABridge.Tests`
  (256 unit tests) stay. Throwaway leftovers of the old name and templates (`GTASDKNET.dll`,
  `Example.net.dll.disabled`, `UiTemplate.net.dll.disabled`) were removed from the game folder too.

### Fixed

- **The full Release test suite crashed/hung in a test host because wrapper types bound native
  delegates eagerly.** `CVehicle`, `CObject` and the other Vice City classes initialized
  `Memory.CallFunction` delegates in `static readonly` field initializers. Touching a type outside
  `gta-vc.exe` (test host, Studio, preview) called `Marshal.GetDelegateForFunctionPointer` against
  an unmapped game address; the optimized JIT initialized those types before the `Exists`/guard
  branch, so `VehicleTests` and `ObjectAndWorldTests` faulted the host and `dotnet test -c Release`
  reported a blocked test host. All 464 wrapper delegates (414 hand-written across 50 files and 50
  generated in `CEntity`/`CPopulation`) are now lazy properties bound on first use, and the
  generator emits the same pattern (`Generated/` regenerated). `WrapperInitializationTests` runs
  every `GTABridge.ViceCity` class constructor outside the game; the full suite is 406/406 green
  in Debug and Release.
- **The smoke still expected `CMessages.GetWideStringLength("GTABridge")` to return 6** (the
  length of the old `GTASDK` name); it now expects 9, so the in-game smoke reports `SMOKE OK`.
- **Ambient police and emergency spawns turned into `male01` civilians.** The `Population`
  `AddPed` detour converted every `Cop`/`Emergency`/`Fireman` ambient spawn into `CivMale`, but
  the engine's second `AddPed` argument for `Cop` is a cop subtype (0..5), not a ped model index:
  subtype 0 hit the model-0 fallback and became model 7 (`male01`), and subtypes 1..5 became
  unrelated models. Legitimate special spawns are now left untouched; they are only reinterpreted
  as civilians when `ForcedType`/`ModelOverride` is active or the engine-forced special argument
  is invalid (subtype > 5 or an unloaded medic/fireman model).
- **A handle from before a save load could control the reloaded entity.** `Ped.Exists`/`Car.Exists`
  compared the raw pointer with the pool slot, but loading a save destroys and recreates the
  entities: the engine can reuse the same slot and address, so the old handle silently pointed at a
  different ped/car/object. Every handle wrapper now stores the `GameEvents.GameGeneration` it was
  built in (`InitGame` and `RestartGame` bump it before raising the event) and `Exists` is false in
  the new world; `Ensure` reports `GameplayException.Stale` and the fix (re-resolve with
  `World.TryGet*`). The wrappers are `Ped`, `Car`, `MapObject`, `Entity`, `Pickup`, `CarGenerator`,
  `Blip`, `ScriptFire` and `Sound`. Pure tests (runtime not attached) skip the check.
- **`World.NearestPed/Car/Object` allocated a closure on every call.** The anonymous delegate
  captured `best`/`chosen`, so a per-frame "nearest" query created garbage; they now scan the pool
  inline like `Random*InSphere`, with no closure or LINQ.
- **`Fx.Particle` indexed the wrong particle table, and `LOAD_MISSION_TEXT` can hang.** In the
  unreleased 10.7 work the typed overload took `ParticleObject` (`eParticleObjectType`, the table
  of `ADD_MOVING_PARTICLE_EFFECT`) while `CREATE_SINGLE_PARTICLE` indexes `tParticleType`; it now
  takes the new `ParticleType` enum. Also, `Text.LoadMissionText("MAIN")` in the in-game test hung
  the game (`gtabridge-2026-12-14_100140.log`): `CText::LoadMissionText` loops forever when the
  name is not a mission table the loaded `main.scm` declares. The test no longer calls it and the
  curated method checks `CText::HasMissionTextOffsets` and documents the trap.
- **`Car.PlaceOnGround` buried the car.** It put the origin (the middle of the chassis) on the
  ground Z, so half the vehicle ended under the pavement (seen in game on 2026-12-13). It now adds
  the height of the model's bounding box (`-CColModel.m_boundBox.min.z`, the
  `CVehicle::GetHeightAboveRoad` that the engine's `PlaceOnRoadProperly` adds), so the car sits on
  its wheels; it does not tilt it to a slope. When there is no ground below (water, out of the
  map) the vehicle is left alone.
- **The `World` section of the guide listed the San Andreas opcodes.** `docs/comandos-gameplay.md`
  and `docs/en/comandos-gameplay.md` §5.4 had `SET_PED_DENSITY_MULTIPLIER` as `01EC`,
  `FORCE_RANDOM_PED_TYPE` as `03E7`, `CREATE_SWAT_ROPE` as `03F2` and the same shift in the rest of
  the table (those are SA ids). Every row was corrected against `docs/comandos-vc.md`: `03DE`,
  `03DF`, `0503`, `03BA`/`042B`/`0339` (clear/occupied area), `04F9`/`04FA` (extra colours),
  `03B7`/`03AD` (processing/rubbish), `0591`/`04C0`/`04C1` (doors/roadblocks), `0469`/`0327`
  (random cop/car), `057C` (hurricanes), `054D` (radio event), `031A`/`03AE` (fires/particles),
  `0523`/`048C` (glass/pickup) and `04F8` (set piece).
- **`Population.ForcedType` was invisible: the street looked the same.** The engine applies the
  type to the `CPed` class, not to the model the zone picked, so `Criminal` or `Gang 1` only changed
  behaviour and left ordinary pedestrians on screen (seen in `gtabridge-2026-12-13_143334.log`, a
  full street of civilians with `forced Criminal` and later `forced GANG1`). The setter now reads
  the models `data/default.ide` declares for each type (`CBa`/`CBb` = `Gang1`, `HNa`/`HNb` =
  `Gang2`, `SGa`/`SGb` = `Gang3`, `CLa`/`CLb` = `Gang4`, `GDa`/`GDb` = `Gang5`, `BKa`/`BKb` =
  `Gang6`, `PGa`/`PGb` = `Gang7`, `BMYCR`/`WMYCR`/`WMYPI` = `Criminal`, `HFYPR`/`BFYPR`/`WFYPR` =
  `Prostitute`), resolves them by name, keeps them loaded with `Streaming.KeepLoaded` and the
  `AddPed` detour alternates them (`Population.ForcedTypeModels` exposes the list). Civilians and
  `Gang8`/`Gang9` have no model in this `default.ide` and keep the zone skin, and `ModelOverride`
  still wins. `mimenu` shows the ids in *Live* and in its log.
- **`ForcedType = Criminal` spawned clones of the player, and gang types stopped the spawns.** The
  engine's `AllRandomPedsThisType` path hands the zone model to `CPopulation::AddPed`, and the zone
  group table can return model 0 (PLAYER1): the ped is then a copy of the player (seen in
  `gtabridge-2026-12-13_141223.log`, handle 6149, `type=Criminal model=0`). `ForcedType` now rewrites
  the arguments in the `AddPed` detour instead of the engine variable, so gangs spawn as singles,
  model 0 is replaced with a loaded civilian and the cop/emergency/fireman types cannot crash.
- **`Population.ForcedType = Cop` crashed the engine.** The setter wrote
  `CPopulation.AllRandomPedsThisType = COP` (the same variable as `FORCE_RANDOM_PED_TYPE`), and
  `CPopulation::AddToPopulation` then called `CPopulation::AddPed` (0x53B600) with the zone model
  (`WMORI`, 56). `AddPed` hands it to `CCopPed`'s constructor, which expects a cop subtype 0..5 and
  only calls `SetModelIndex` in that range, so the ped kept `m_nModelIndex = -1` and the
  `CWorld::Add` inside `AddPed` faulted in `CEntity::GetBoundRect` (0x4BB5C0 -> 0x4893D0 reading
  `ms_modelInfoPtrs[-1]`); the minidump is `crash-20261213-124013`. **`Emergency` and `Fireman` had
  the same problem for another reason**: their constructor switches the ped to model 5 (medic) or 6
  (fireman), which the population never streamed, so `CPed::SetModelIndex` built the clump from a
  null pointer and faulted at `0x640D0B` (minidump `crash-20261213-131942`). `ForcedType` now only
  accepts `CivMale`, `CivFemale`, `Gang1..9`, `Criminal` and `Prostitute` (they go through
  `CPed(type, model)` and keep the zone model), and the exception explains the alternatives
  (`Ped.Create` or `Ped.SetModel` with the model loaded). The `mimenu` dropdown lists only those.
- **`mimenu` Population: the *Forced type* dropdown was out of sync with the types it applied.**
  The designer listed 8 labels while the code had 16 types, so `Cop` (index 3) forced `Cop` (the
  crash), `Gang 8` forced `Prostitute` and `Gang 9` forced `Gang 1`. The labels now come from the
  same array as the types, with only the model-preserving types (14 entries), and the *Zombies* /
  *Restore* / *Apply* / *Clear* / *Reset* / *No pedestrians* actions write an `INFO` line to the log
  so an in-game pass can be checked afterwards.
- **`IsPlayerFriend` made *Zombies* and *ClearAmbient* no-ops.** The property reads
  `bScriptPedIsPlayerAlly` (`bfFlagsK`, 0x156 bit 4, the bit opcode 04F5 sets and clears), and in
  the 2026-12-13 session it was set on **every** ped, including the player. `mimenu` skipped those
  peds in *Zombies* (12 peds in range, 0 changed) and `Population.ClearAmbient` removed 0. Neither
  filters by that flag any more: the criterion is `IsAmbient` + on foot + not inside a vehicle. The
  property is documented as unreliable for "do not touch" tests. *Zombies* now logs
  `near/changed/already/inCar/notAmbient/invalidModel/failed`.
- **Generated `CEntity` virtual delegates marshaled `this` as a managed object.** The `vtable`
  entries emitted `public delegate void CEntity__SetModelIndex(CEntity thisArg, ...)` and invoked
  it with `this`. A class parameter is marshaled as the address of the **managed wrapper**, not
  `BaseAddress`, so the game read the wrapper fields as if they were the native entity. It is the
  same trap already documented for `CEntity.UpdateRwFrame` (Eip=0x489360, Ecx=managed object); the
  new `Ped.SetModel` hit it with `SetModelIndex`/`DeleteRwObject` and the game hung and closed on
  `PedPopTest` NUM5. The generator now emits `IntPtr thisArg` and passes `(IntPtr)BaseAddress` for
  every `vtable`/`ThisCall` member, `CEntity.Methods.cs` was regenerated (36 delegates) and a test
  fails if a nested delegate takes a wrapper class as its first parameter.
- **`Ped.SetModel` did not complete the live model swap.** Fixing `this` alone is not enough: the
  first version only called `DeleteRwObject()` + `SetModelIndex`, which is written for a ped being
  created. A live ped keeps `m_pCurWeaponAtomic` (0x1F0) pointing inside the destroyed clump and is
  registered in `CWorld`, so the next frame could still follow a stale pointer. It now reproduces
  `CPed::Undress`/`CPed::Dress` without their destructive `RequestSpecialModel`:
  `RemoveWeaponModel(-1)` (0x4FFD80), `CWorld.Remove` (0x4DB310), `DeleteRwObject`,
  `SetModelIndex`, `CWorld.Add` (0x4DB3F0) and the `Dress` task reset (`PedState`, `LastAction`,
  objective, `WaitState`). It throws for the player (use `CPlayerInfo.SetPlayerSkin`) and for a ped
  inside a vehicle; the weapon in hand is released (give it again). See §5.37 of
  `docs/gameplay-implementacion.md`. **Verified in game** (`gtabridge-2026-12-13_115707.log`):
  `NUM5` changed 10 ambient peds including cops (models 1/97/98), `NUM6` restored them, `NUM8`
  passed all nine checks and `NUM9` rejected `infernus`, without AV.
- **The generator emitted `CPed*` returns as wrapper classes.** `CPopulation.AddPed`,
  `AddPedInCar` and `AddDeadPedInFrontOfCar` were marshaled as a formatted class: the CLR copied
  the first four bytes of the created ped (its vtable pointer) into `CPed.BaseAddress`, so the
  returned handle and its hook were unusable. The spec now uses `"wrapReturn": "CPed"`: the
  delegate returns `IntPtr` (the type a hook forwards) and the public method wraps it.
  `CPopulation.ZoneChangeHasHappened` (`0xA10B31`) is a one-byte `bool`, not a four-byte `int`
  that clobbered the next three bytes on write.
- **`SetInvincible` no longer calls an opcode Vice City does not have.**
  `SET_PLAYER_INVINCIBLE`/`SET_CHAR_INVINCIBLE` (`012D`/`012C`) are marked unsupported in the VC
  catalogue (the game has no handler for them), so `Player.SetInvincible`/`Ped.SetInvincible` were
  a no-op that still promised invulnerability. `Player.SetInvincible` is now an alias of the new
  `SetProtected` and `Ped.SetInvincible` of `SetProofs`.
- **UiKit 0.9.5 — a menu no longer types without a click.** Windows Forms gives the focus to the
  first selectable control when a form is shown; in the game host the `UiInput` keyboard hook then
  applied every game key to the field without the player clicking it, and the tab control opened on
  the page that hosted the field. A `UiInput` now starts editing only on a click when the host window
  is not the foreground one (focus still works in a normal app), hiding the menu ends editing, and
  a click on any `UiControl`/`UiPanel` (buttons, tabs, lists, cards) or on the form background ends
  it too (`UiInput.BlurActive()` for a plain panel). `mimenu` sets `TabStop = false` on its console
  input and forces **Commands** with no `ActiveControl` on every open.
- **`UiWindow` freezes the player without making them invulnerable.** `ControlPlayer` used
  `SET_PLAYER_CONTROL 0` → `CPlayerInfo::MakePlayerSafe(true)`, which also left the ped bullet,
  fire, explosion and collision proof and `m_bCanBeDamaged = false`: `ExplodeHead` (1000 sniper
  damage) was ignored and zero health did not start the death, so a menu that opened during a
  mission made the player immortal. It is split into two options: `FreezePlayer` (true by default)
  switches off the pad groups with `CPad.SetDisablePlayerControls`, so the ped stops receiving
  input but stays damageable, and `ProtectPlayer` (false by default) adds the old `MakePlayerSafe`
  for a real pause screen. Closing clears only the bit the window set, never a mission's own
  `SET_PLAYER_CONTROL 0`. `CPad` gained `SetDisablePlayerControls`/`SetEnablePlayerControls`,
  `ArePlayerControlsDisabled` and the `ePlayerControl` mask; `Player.SetControl` documents that it
  makes the ped invulnerable. `mimenu`'s *Explode head* now kills with the menu open, no control
  juggling.

### Added

- **Quality pass (10.8): world generation, allocation audit and guards.** The handle generation
  above; `Fx.Particle` (0..82) and `Fx.MovingParticle` (0..21) reject values outside their tables
  with a `GameplayException` that names the enum; `Hud.Flash(HudObject)` only accepts
  `Armor=3`/`Health=4`/`Radar=8`; `Audio.PlayFrontEndSound` only the `FrontEndSound` ids;
  `Mission.LoadAndLaunch` rejects negative indexes; and `Text.LoadMissionText` requires a 1..7
  character name before the `main.scm` table check. They validate before the thread/game check.
  `GTABridge.Tests/QualityTests.cs` adds 8 tests (330 total). **Verified in game on 2026-12-14:**
  `10.8-quality` PASS (`gtabridge-2026-12-14_103842.log`: kitchen-sink demo, 8/8 guards, recycled
  handles and a full query sweep of 10,088 B with `GC.GetAllocatedBytesForCurrentThread` against
  64 KB/frame, 3 warm-up + 20 sweeps) and `10.8-staleness-save` PASS
  (`gtabridge-2026-12-14_105222.log`: ped 257, car 769, object 7425 and pickup 131072 rejected
  after `RestartGame`, plus the three `Entity` values). The car generator check only runs when the
  save has one (this `main.scm` declares none and VC cannot remove it). **Phase 10 is closed.**
- **Audio, FX, text and HUD state (10.7).** `FrontEndSound` + `Audio.PlayFrontEndSound`: VC has no
  `PLAY_FRONTEND_SOUND` opcode, so the layer calls `cDMAudio::PlayFrontEndSound` (0x5F9960, the menu
  path) with the `eSound` ids `MenuStarting=169`, radio `176/177`, `Hud=179`,
  `HighlightOption=195`, `EnterOrAdjust=196`, `Back=197`, `Fail=198`, `AudioTest=199`; outside the
  game it throws `GameplayException`. `PlaySfx`/`PlayLoop` accept `ScriptSound`. `Fx` gains typed
  `Explosion`/`ExplosionNoSound` (`ExplosionType`), `Corona` (`CoronaType`/`FlareType`),
  `WeaponshopCorona`, `MovingParticle` (`ParticleObject`) and `Particle` (`ParticleType`, a new
  83-value enum for the `tParticleType` table of `CREATE_SINGLE_PARTICLE`, which is **not** the
  particle-object table). `Text.LoadMissionText(string)` is guarded by
  `CText::HasMissionTextOffsets` and documented: `CText::LoadMissionText` can spin forever when the
  name is not a mission table declared by the loaded `main.scm`. Typed HUD `Flash(HudObject)`,
  `ShowTimer(int, bool, GxtKey)`, `ShowCounter(int, CounterDisplay, GxtKey)` and
  `ShowNthCounter`. `FLASH_HUD_OBJECT` only sets `CHud::m_ItemToFlash`: radar flashes visibly,
  health/armour are subtle at full values. 8 new tests (322/322). **Verified in game on
  2026-12-14** (`gtabridge-2026-12-14_101345.log`): `mimenu test 10.7-audio-fx-hud: PASS`, with the
  loop handle `Sound(257)`, the four menu beeps, the mission slots, `M_PASS`/`HELP1`, a grenade and
  a silent mine explosion (player protected, health 100), `ParticleType.Smoke`, `PavementSteam`,
  the coronas/gun flash and the HUD timer/counter/radar/flash. The first pass
  (`gtabridge-2026-12-14_100140.log`) hung in `CText::LoadMissionText("MAIN")`, which is why the
  test no longer calls it blindly.
- **Player, mission and camera state (10.6).** `Player.CurrentWeapon` reads the active slot of
  `CPed::m_aWeapons` (`m_currentWeapon` at 0x504, `CWeapon` at 0x408, stride 0x18), the same value
  `GET_CURRENT_PLAYER_WEAPON` returns; `Player.Vehicle` is the alias of `CurrentCar`, `Player.Zone`
  returns the `ZoneInfo` of the player, `Player.IsOnMission` follows `Mission.IsActive`, and
  `Player.MaxHealth`/`MaxArmour` read `CPlayerInfo` (0x143/0x144). `Mission.IsActive` calls the
  native `CTheScripts::IsPlayerOnAMission` (0x44FE30, also public as
  `GameEvents.IsPlayerOnAMission`); `Mission.Name` reads the active mission thread (VC stores no
  names: the `main.scm` table only has offsets and `CRunningScript::Init` writes `"noname"`);
  `Mission.Start(index)`/`End()` are aliases of `LoadAndLaunch`/`Finish`; and
  `Mission.SetObjective`/`ClearObjective` are the `Text` help box, not an engine state.
  `MISSION_HAS_FINISHED` only runs when the calling thread is a mission script, so `Finish`/`End`
  from a plugin are documented no-ops. `Camera.Mode` reads/writes `CCam::m_nCamMode` (the setter
  does not set a target: `PointAt*`/`SetFixedPosition` do) and `Camera.Target` returns
  `CCam::m_pCamTargetEntity` as an `Entity`. New `CPed.GetWeapon(slot)`/`ActiveWeaponSlot` over
  `m_aWeapons`. 4 new tests (314/314). **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_094600.log`): `mimenu test 10.6-player-mission-camera: PASS`, with
  `money=0 wanted=0 health=100/100 armour=0/100 zone='STREET3' weapon=Unarmed`, the admiral as
  `Vehicle` (handle 769), `Camera.Mode=CamOnAString` with `Camera.Target=Car#769`, the mission flag
  raised at `$8585` (`IsActive=true`, `Name=''`) and cleared again, and the objective help box.
- **Objects and world state (10.4/10.5).** `MapObject.IsStatic` and `HasCollision` read the
  `CEntity` bits; `MapObject.Damage(float)` and `Break()` call the native
  `CObject::ObjectDamage` (0x4E0990). Vice City keeps **no object health** and no
  object-to-object `AttachTo`, so there is no `Health`/`SetHealth`: the hit only applies the
  `data/object.dat` effect when `amount * multiplier > 150`, and a broken object stays in the
  pool with `bIsVisible`/`bUsesCollision` cleared. `Pickup` gains
  `Count/All/ForEach/TryGetAt/Slot/IsActive/Model/Position` over `aPickUps`, rebuilding the
  `slot | (m_nIndex << 16)` handle so `Remove` validates its counter. New `CarGenerator`
  enumeration (`Count`, `MaxGenerators` 185, `At`, `TryGet`, `All`, `ForEach`, `Model`,
  `Position`, `IsEnabled`) over `aCarGenerators` (0xA0DC94) and `NumOfCarGenerators` (0x975360).
  `ZoneInfo.PedGroup`/`Zone.PedGroupAt` read `CZoneInfo.pedGroup` (0x42); `Population.PedGroup`
  stays out because `ms_pPedGroups` has no verified address (`Zone.SetGroup` is the route).
  `World.PreviousWeather`/`ForcedWeather` are typed and `Weather.None` (-1) is the value the
  engine keeps when nothing is forced. Blips are not enumerable (the handle needs its counter)
  and VC has no `Stats.GetStatValue(index)`; both limits are documented, as is the follower
  recipe (`SetPosition` per frame). 11 new tests (310/310). **Verified in game on 2026-12-14**
  (`gtabridge-2026-12-14_092603.log`): `mimenu test 10.4-objects-world: PASS`, with a `woodenbox`
  that reports static + collision, survives `Damage(50)` and loses collision on `Break()`, the
  player's zone and `PedGroup`, the weather forced to `Foggy` and restored, a $100 pickup found by
  slot (`handle=131072 slot=0 actual=0`) and a car generator created with `admiral`, appended at
  index 0 and disabled.
- **Vehicle state, occupants and actions (10.3).** `Car.CreatedBy` (`VehicleOrigin`),
  `Appearance` (`VehicleAppearance`) and `IsAutomobile/Bike/Heli/Plane/Boat`; `IsLawEnforcement`
  calls `CVehicle::IsLawEnforcementVehicle` (0x5B7D60), a **model** switch (the `bIsLawEnforcer`
  bit only says the car is chasing the player right now); `IsWrecked` (`Health <= 0`);
  `OccupantCount`, `IsOccupied`, `Occupants` and `ForEachOccupant(PedVisitor)` (driver first, then
  the eight seats); `Burn()` (returns the `ScriptFire`), `Repair()` (health 1000 +
  `CDamageManager.ResetDamageStatus` + `CloseDoors`, only for `CAutomobile`), `Damage(float)` (no
  visual damage or explosion) and `PlaceOnGround()`; `DoorState`/`IsDoorOpen(CarDoor)` read
  `CAutomobile.m_aDoors` (0x2BC) and compare the angle, like `CDoor::IsClosed` (`nState` is the
  swing state, which `POP_CAR_BOOT` does not touch). New `CAutomobile.DamageManager`/`GetDoor` and
  `CVehicle.IsLawEnforcementVehicle`. `Car.SetModel` is not exposed (a swap to another appearance
  can crash). 8 new tests (299/299). **Verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_235104.log`): `mimenu test 10.3-vehicles: PASS`, with the six families,
  occupancy, origin, appearance, law enforcement, colours, health 1000→600→1000, the front-left
  door opened by the entering ped and closed by `CloseDoors`, the boot opened by `PopBoot` and the
  wreck after `Explode`.
- **The zombie mode survives a save/load (9.6, Phase 9 closed).** `Population.ModelOverride`
  (`male01`), `Population.ApplyPersistent` and the `AddPed`/`AddToPopulation` detours keep working
  in a loaded game: the peds saved in the file stay, every new ambient ped spawns as `male01` and
  the `PedSpawned` handler orders `KillPlayer` again. **Verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_225917.log`): `mimenu test 9.6-zombies-save: PASS: zombies survive a
  save/load (loads=1, spawns=15, attacks=15, model=7)`; the horde saved during the test was still
  in the loaded game. The test (`mimenu`, outside the repo) protects the player while it runs and
  restores the protection and the population in `Cleanup()`, and does not release `male01` because
  the plugin keeps it loaded. `mimenu`'s start-up now pumps `male01` with a 15 s cap instead of
  `Streaming.LoadModel`: that wait throws on a timeout and the exception ended the whole coroutine,
  which also stopped the test queue. Phase 9 (9.0-9.6) is closed.
- **Ped readable state (10.2).** Vice City has no `IS_CHAR_*` opcode for most of the flags the
  `SET_CHAR_*` commands write, so the setters were one-way. `Ped` now reads the native fields
  directly (no opcode, no allocation): `IsFrozen` (`CPhysical::bIsFrozen`), `IsVisible`,
  `Proofs`/`SetProofs(PedProofs)` (`CEntity` proof bits), `IsOnlyDamagedByPlayer`, `IsBleeding`,
  `IsInAir`, `IsLanding`, `IsRunning`, `IsAimingGun`, `IsPointingGunAt`, `IsLooking`, `IsTalking`,
  `IsFiringWeapon`, `HeedsThreats`, `StaysInSamePlace`, `CantBeDraggedOut`, `NeverTargeted`,
  `DrownsInWater`, `CanBeShotInVehicle`, `StaysInCarWhenJacked`, `KnockedUpIntoAir`,
  `HasFallenDown`, `HasMoneyFromScript`, `Money`, `Accuracy`, `AnimGroup`, `Personality` and
  `ThreatSearch`. New `PedThreat` mask (ped types plus `Gun`/`CopCar`/`FastCar`/`Explosion`/
  `Fireman`/`DeadPeds`) with `SetThreatSearch(PedThreat)` and
  `GameRules.Set/ClearThreatForPedType(PedType, PedThreat)`, and a `GetWeapon(WeaponSlot)`
  overload (`GET_CHAR_WEAPON_IN_SLOT` is 1-based). `Ped.Say` is not possible: Vice City has no
  `SET_CHAR_SAY` and the internal `CPed::Say` takes private sound ids; `Undress`/`Dress` already
  existed as generated commands. **Verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_203522.log`): the player and the nearest ambient ped read
  `model=56 money=400 accuracy=60 anim=Man personality=SensibleGuy threat=Gun, Explosion,
  DeadPeds`, and the round-trip `frozen False->True`, `visible True->False`, `proofs None->All`,
  `money 400->1234`, `accuracy 60->77`, `threats ...->Gun, Explosion` returned `OK`, then the
  values were restored.
- **Common entity model and world queries (10.1).** New `Entity` (a `Kind` + handle value with
  `Exists`, `Position`, `Model`, `Heading`, `IsOnScreen`, `Delete`, `AsPed/AsCar/AsObject` and
  `FromPed/FromCar/FromObject`) and `EntityKind`, so a radar, a cleanup pass or a horde mod does not
  care whether it is holding a ped, a car or an object. `World.TryGetPed/Car/Object`,
  `World.TryGetEntity`, `World.Count(EntityKind)`, `World.Count<T>()`, `World.Nearest*` and
  `World.PedsInSphere/CarsInSphere/ObjectsInSphere`; `Car` and `MapObject` gained
  `TryFromHandle`, `Count`, `All`, `ForEach` and `InSphere`, and `MapObject.Model` reads the engine
  field. `IEntity` was left out on purpose: casting these structs to an interface boxes them.
  Heading stays in degrees (Sanny convention); `Entity.Model` is read-only and `Car.InSphere`
  skips health-0 cars by default. **Verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_220831.log`): `mimenu test 10.1-entity: PASS`, with the player, a `male01`,
  an `admiral` and a `briefcase` queried, moved, deleted and their stale handles rejected; the log
  also records the untyped `World.TryGetEntity(object handle=1) -> Ped` handle collision that makes
  the typed overload the correct call.
- **Spawn events: `Population.PedSpawning`, `PedSpawned` and `PedRemoved` (9.4).** `PedSpawning`
  runs inside `CPopulation::AddPed` (0x53B600) after `ForcedType`/`ModelOverride` and hands a
  `PedSpawn` whose `Type`/`Model` the handler may replace; the replacement is validated (forceable
  type, loaded ped model) and an invalid one is ignored with a warning instead of crashing. There is
  no cancellation on purpose (`AddToPopulation` dereferences the `AddPed` result; use
  `Population.Spawning = false`). `PedSpawned` receives the real `Ped` right after it exists, and
  `PedRemoved` fires inside `CPopulation::RemovePed` (0x53B160) before the ped disappears. The
  detours install lazily when the first handler subscribes and require the game thread.
  `mimenu` uses `PedSpawned` to queue new zombies and order `KillPlayer` on the next tick, outside
  the population call stack.
- **`Population.ModelOverride`: ambient spawns with a fixed model (9.4).** `Model?` that
  `CPopulation::AddPed` (0x53B600) applies to every ped created by `AddToPopulation`, only while
  that call runs (a static flag set by the `AddToPopulation` detour), so script-created peds are
  untouched. `Model.Male01` turns the city into persistent zombies; the model must be a ped model
  and loaded (`Streaming.KeepLoaded`), and `mimenu` loads Male01 when the plugin starts.
  `Population.ForcedType` now uses the same hook instead of `CPopulation.AllRandomPedsThisType`,
  which also fixes the gang types (the engine's group branch stopped normal spawns) and turns any
  `Cop`/`Emergency`/`Fireman` that arrives through the engine variable into a civilian instead of
  crashing. Model 0 (PLAYER1) is replaced by a loaded civilian, so the player clones that appeared
  with `Criminal` are gone.
- **`Population` in `GTABridge.Gameplay` (Phase 9.3).** `Density`, `MaxPeds`,
  `MaxPedsInterior`, `ForcedType`, `Total`/`AmbientCount`/`Stats()` (`PopulationStats` with
  origins and `CivMale`/`CivFemale`/`Cops`/`Gangs`/`Emergency`/`Special`), `Ambient()` and
  `ClearAmbient()`/`ClearAmbient(center, radius)`. `Spawning = false` installs a lazy detour on
  `CPopulation::AddToPopulation` (0x53BA80) that keeps the trampoline and forwards while on, so no
  on-foot ambient ped is generated (it falls back to `MaxPeds = 0` + `Density = 0` with a log line
  if the hook cannot be installed). `ClearAmbient` uses the engine's `CPopulation::RemovePed`
  (0x53B160) on ambient peds on foot that are not player friends, corpses included, and leaves the
  ones inside vehicles because the vehicle points at them. `ApplyPersistent()` subscribes once to
  `InitGame`, `RestartGame` and `MissionEnd` (the engine resets density and the forced type there;
  `MaxPeds` is sticky). `mimenu` gets a **Population** tab under *Commands* with the density/caps
  sliders, forced type, *No pedestrians*, *Zombies*, *Restore models*, *Clear*, *Reset*, *Refresh*
  and a live counts line. 18 new tests (275/275). **Verified in game on 2026-12-13**
  (`gtabridge-2026-12-13_214113.log` and `_220831.log`): the empty city held for 5 minutes after a
  save load and after a mission end (`mimenu test 9.3-empty-city-save`/`-mission: PASS`, no AV), the
  mission variant raising `MissionStart`/`MissionEnd` through the mission flag because this install's
  `main.scm` has no mission table.
- **Population queries and identity in `GTABridge.Gameplay`.** `Ped.All()` (snapshot), `Ped.Count`,
  `Ped.ForEach(PedVisitor)` (allocation-free) and `Ped.InSphere(center, radius, skipDead,
  skipPlayer)` expose the 140-slot pool; `Ped.TryFromHandle` reports a live handle. `Ped.Type`,
  `Ped.Origin` (`Random`/`Mission`/`Unknown`), `IsPlayer`, `IsAmbient`, `IsMission`, `IsGang`,
  `IsCop`, `IsEmergency`, `IsSpecial` and `IsPlayerFriend` classify a ped without `Raw`, and
  `Ped.SetModel`/`Ped.Model` swap a live ped's model with the native `DeleteRwObject` + virtual
  `SetModelIndex` sequence. `Streaming.KeepLoaded`/`ReleaseKeepLoaded` keep a model such as a
  zombie skin in memory between spawns; `World.RandomCharInSphere` no longer returns the player.
  `CPopulation` gained `MaxNumberOfPedsInUseInterior` (`0x694DCC`, default 40). 10 new tests
  (256/256).
- **Control and invulnerability as separate player operations.** `Player.SetControl(bool state,
  bool invulnerable)` chooses the old `MakePlayerSafe` or an input-only freeze; `Player.FreezeInput`
  takes/releases the input without touching the damage flags, `Player.SetProtected` flips the
  damage gate without touching the input, and `IsInputFrozen`/`IsProtected` read both.
  `FreezeInput` only clears the pad bit it set (a mission's own `SET_PLAYER_CONTROL 0` survives),
  and `SetProtected(false)` also clears the five proofs and `bOnlyDamagedByPlayer` that
  `MakePlayerSafe` leaves. Underneath: `CPad.SetDisablePlayerControls`/
  `SetEnablePlayerControls`, `CPad.ArePlayerControlsDisabled`, the `ePlayerControl` flags and
  `CPlayerPed.CanBeDamaged` (reVC's `m_bCanBeDamaged`, the gate `InflictDamage`/`SetDie` check for
  the player; plugin-sdk labels the same byte `m_bDrunkVisualsWearOff`).
- **`UiWindow<TForm>.Update()` and `Toggle(Keys)`.** The per-frame work is now `Update()` (the
  queue of `RunInGame`/`InvokeInGame`, `RequestClose`, the safety close and the position) and
  opening/closing is `Toggle()` or `Toggle(Keys)`; `Tick()` and `Tick(Keys)` stay as the old names.
  A mod can toggle the menu however it wants (a key, a pad button, an event) and still call
  `Update()` every frame. `mimenu` does exactly that. The `ExplodeHead` docs were corrected: the
  opcode is a lethal 1000-damage sniper headshot (no `SetHealth` needed), and Vice City never
  removes the player's head (a normal death) while a ped's head is only hidden when the engine's
  gore setting is on.
- **`UiWindow<TForm>.KeepOpenOnDeath`.** False by default: a death or an arrest closes the window.
  When true, the form stays over the Wasted/Busted fade and the respawn, and `Update()` re-arms the
  cursor and freezes the input again when the player is playable again (`re-armed after death` in
  the log); a load or a return to the frontend still closes it. It does not decide whether the
  player can die: that is `FreezePlayer` and `ProtectPlayer`. With the defaults the player can die
  with the window open, so a debug menu that kills needs nothing else.
- **Custom pickups (`CustomPickup` + `PickupOptions`).** `GTABridge.Gameplay` can now create a
  pickup with its own model, aura colour/size, 3D collection radius, effect (`Weapon`, `Money`,
  `Health`, `Armour`, `Collectable`, `None`), blip, GXT key, respawn delay (or never), persistent
  flag and `OnCollected` action or coroutine. A single `PickupManager` on `GameTicking` owns the
  distance check, the flickering rings and stars aura (registered like `DoPickUpEffects`), the
  native model spin/scale, the effect, the callbacks and the timers; the native
  object is created with `CPickups::GenerateNewOne` and immediately detached from the 336-slot
  table, so the native update/save/cleanup never touch it and `MissionScope` can delete it. The
  wrapper also gained `CPickups.TryGet`/`TryGetActive`, `tPickupMessage`'s real fields and
  `CObject.PreRenderEffects` (CEntity flags at 0x55). 13 new tests (243/243) and the **P** tour in
  `VCGameplayDemo` 0.9.6.
- **Transparent background and background-only opacity.** A top-level form cannot take
  `BackColor = Color.Transparent` (*Control does not support transparent background colors*): the
  transparent background is a `TransparencyKey` equal to the form's `BackColor`, the color-keyed
  layered window. **GTABridge Designer 0.2.6** adds **Window > Transparent background**, which sets
  and clears that pair, keeps it together when the background color changes, saves both statements
  and paints a checkerboard on the canvas and in the preview. The form's existing
  `Opacity` fades the whole window; the new **`UiWindow<TForm>.BackgroundOpacity`** (0..1) and
  **`BackgroundColor`** are its background-only counterpart: above zero the helper puts a
  translucent, topmost and click-through window behind the transparent form (`WS_EX_NOACTIVATE`,
  so the mouse and the game keep working; it follows the form when it moves), so the game shows
  through the background dimmed while the controls stay opaque. 3 new designer tests and 1 for the
  opacity clamp.
- **`UiWindow<TForm>.ClickThrough` keeps a transparency key**: the HUD mode published `LWA_ALPHA`
  alone, which clears the color key and the form's `Opacity`; it now sends
  `LWA_ALPHA | LWA_COLORKEY` with the form's opacity.
- **`UiKit\deploy.ps1` and the UiKit update rule**: the designer loads the kit from the *mod's*
  output (shadow-copied) and the game from `<game>\GTABridge`, so a `UiKit.dll` left in `UiKit\bin\`
  was used by neither. The script builds the kit, refreshes every `…\bin\<config>\` that already has
  a copy and the game folder (Debug/Release aware), prints the version, size and SHA-256 of each
  copy and fails if they differ, and the rule is now mandatory in `AGENTS.md`.
- **`GTABridge.Gameplay.UiWindow<TForm>`**: hosts a WinForms form as an external window over the
  game without writing any plumbing. The mod only designs the form (`Form.cs` +
  `Form.Designer.cs`); the helper owns the STA thread with its own message loop,
  `WS_EX_NOACTIVATE` (a click never takes the focus, so Vice City does not pause and the tick keeps
  running), the position anchored to the game's client area with a configurable corner and margin
  (and it follows the game window when it moves), `UiMode` plus `SET_PLAYER_CONTROL` while it is
  open with the restore on every exit path (close, death, arrest, load, back to the frontend), and a
  two-way bridge (`Post` to the window thread, `RunInGame` to the game thread). `ClickThrough`
  turns it into a click-through HUD. 15 new tests for the placement and the configuration.
- **`UiWindow<TForm>.Position` and `.Offset`**: an exact point inside the game's client area in
  client pixels (`Position`, which wins over the corner, the margin and the offset) and a
  displacement from the chosen corner (`Offset`). Both are re-applied on each open and keep
  following the game window. 5 new tests.
- **`examples/UiMenu/`**: a complete WinForms menu over the game (`UI/MenuForm.cs` +
  `UI/MenuForm.Designer.cs` designed in Visual Studio, three calls to `UiWindow<TForm>`), built by
  CI. The plugin reads the state on the game thread and sends it through a typed `Channel`; every
  button is queued with `RunInGame`.
- **`UiWindow<TForm>.Channel<T>(name?)`** and **`UiChannel<T>`**: a typed channel from the game
  thread to the window thread, so the mod sends a whole object (`Send`) instead of writing a form
  method with one parameter per value. The form subscribes to `Received` once and the handler runs
  on the window thread; `Last` paints a fresh open, values sent before subscribing are delivered
  afterwards and a full channel drops the oldest. 15 new tests.
- **`UiWindow<TForm>.InvokeInGame` / `TryInvokeInGame`**: run an action or a function on the game
  thread from the window and get the result back (or the original exception, rethrown on the
  caller). Called from the game thread itself they run inline; from the window thread they wait for
  the next `Tick()` with a timeout, so a paused or loading game cannot freeze the window forever.
- **`UiWindow<TForm>` hides with the game**: the form hides while the game window is minimized,
  hidden, out of focus or showing the pause/front-end menu, and comes back in the same place. The
  window thread checks the game window itself (so it also works when the game stops ticking while
  minimized); the pause state comes from `GameEvents.GameProcess`, because the mod's tick is skipped
  while the game is paused. 4 new tests.
- **`UiCorner.Center`, `TopCenter` and `BottomCenter`**: the window can be centered in the game's
  client area (or horizontally centered at the top/bottom margin) instead of only in a corner.
  `Offset` and `Position` keep working on top of it. 5 new tests.
- **GTABridge Designer 0.2.0 — New form.** `File > New form...` (`Ctrl+N`), the toolbar button and
  `--project <csproj> --new-form <Name> [--folder <dir>]` write `<Name>.cs` and
  `<Name>.Designer.cs` with the Visual Studio template (WinForms defaults, namespace from
  `RootNamespace` plus the folders, UTF-8 without BOM, CRLF, empty fields block), build the project
  and open the form. The class name is validated, an existing file is refused and the folder must be
  inside the project folder (an SDK-style project compiles only its own files, which is what a
  hand-made menu misses); `pack-designer.ps1` fails if Studio and Core versions differ. Verified with
  `mimenu` (both the dialog and the command line; `mimenu.Menus.MenuForm · 0 controls` on the
  canvas) and with 30 new tests, 158 in the suite. The first real session with `mimenu` added two
  fixes: the toolbox says `Toolbox (WinForms only)` and the status names the missing control library
  when the project's output has no `UiKit.dll` (the kit only reaches the toolbox through the
  project's output, so the reference has to be in the `.csproj`), and `FindFormType` resolves the
  type by namespace + class from the file, so a `MainForm` in `Menus\` is not confused with another
  `MainForm` in the project root. **The design session loads the project's assemblies from a shadow
  copy** (`AssemblyShadow`): the files in `bin\` stay free, so `dev.ps1` can rebuild and deploy while
  the designer is open (it failed with `MSB3026`/`MSB3027`, "being used by another process"); the
  session keeps the copy it loaded, so designing a new build still needs a restart. 162 designer
  tests.
- **GTABridge Designer 0.2.2 — private fonts that are not installed.** The designer has its own
  folder, **`%APPDATA%\GTABridge\Designer\Fonts`** (`GTABRIDGE_DESIGNER_FONTS` overrides it), and
  **File > Fonts folder...** creates it, opens it in Explorer and writes a `README.txt`. The folder
  is added to `GTABRIDGE_FONTS` before the form constructor runs and its `.ttf`/`.otf`/`.ttc` files
  are copied to `<project output>\Fonts` on every build, so the canvas and the preview draw the
  private font and `dotnet build -t:Deploy` leaves it in `<game>\GTABridge\Fonts`. Verified with a
  downloaded `Rage Italic` and the `mimenu` form; 7 new tests.
- **UiKit 0.8.0 — `Square` variants.** The controls that only had rounded boxes (`UiButton`,
  `UiCard`, `UiInput`, `UiComboBox`, `UiStepper`, `UiAccordion`, `UiToolTip`, `UiProgress`,
  `UiSlider` and `UiRadioGroup`) get a `Square` style with straight corners; `UiBadge.Square` is
  truly square now. The controls that already had a straight variant are unchanged.
- **UiKit 0.9.0 — `UiLabel` and the UiKit font properties.** `UiControl` and `UiPanel` expose
  `FontFamily`, `FontSize` and `FontStyle` in the **UiKit** category; a set family/size/style wins
  over the standard `Font` (hidden from the grid) and resolves through `UiFonts`. The
  `UiFontFamilyConverter` lists the fonts folder first and calls `UiFonts.Refresh()` when it opens,
  so a new `.ttf` shows up without restarting the designer; `UiLabel` is the label control with
  `TextAlign`, `UseMnemonic` and `AutoSize`. Verified in the designer: a property change repaints
  the canvas and **Save** writes `FontFamily = "..."`/`FontSize` to the `*.Designer.cs`.
- **UiKit 0.9.1 — tabs that accept controls and keep the chosen one.** A control dropped from the
  toolbox on a `UiTabControl` did nothing (or moved back to the previous page): `TabPageCollection`
  sends it to the selected page, and the framework then moves it with `SetChildIndex` on the tab
  control, where it is no longer a child, so the base collection threw `ArgumentException` ("child
  is not a child control of this parent") and the designer swallowed it.
  `TabPageCollection.SetChildIndex` now applies the index in the page that holds the child. The
  control also honors a `SelectedIndex` written before its pages (the `*.Designer.cs` order), so the
  form reopens on the tab that was chosen instead of the first one. Verified with `mimenu`: an input
  added with the `Console` tab active is saved inside `uiTabPage5`, reopens there and a second save
  is byte-identical.
- **UiKit 0.9.2 — dragging a control no longer reparents it to a hidden tab.** The non-selected
  pages were clipped with `Region`: they were not painted, but their control tree still answered
  the designer's drop hit test, so a control dragged inside `Console` could be reparented into
  `Player` (the nested tab control of the hidden `Commands` page). The selected page is now the
  only one with `Visible = true`; the rest are hidden, which also hides their children from the
  mouse, the painting and the designer. `UiTabPage.Visible` is hidden from the property grid and
  from the `*.Designer.cs` (the tab control owns it), and the snapshot skips it, so walking the
  tabs and saving still writes only `SelectedIndex`. Verified with `mimenu` in Designer 0.2.4:
  add a `UiBadge` on `Console`, drag it, save → it stays in `uiTabPage5`.
- **UiKit 0.9.3 — the input caret after Backspace and the fonts on deploy.** `UiInput` deleted
  the last character and then moved the caret twice: assigning `Text` already clamped it through
  `OnTextChanged`, and the handler decremented it again. The caret ended one position before the
  end, the last character stayed painted to its right and the next Backspace ate the character
  before it; only clicking the field (which sends the caret to the end) recovered. The caret is now
  placed at the index of the removed character. The Designer copies its font folder to
  `<output>\Fonts` on every build, but the game only reads `<game>\GTABridge\Fonts`: a font added
  after the last deploy showed on the canvas and in the preview and left the game on the fallback.
  The SDK's `Deploy` target now also carries `<output>\Fonts` for the projects that deploy file by
  file (the `GTABridge.VC` package already copied the whole output). Verified with the real
  `mimenu` form in a real window: `abcde` plus three Backspaces leaves `ab` with the caret at 2,
  and after `dotnet build -t:Deploy` the game folder received `Montserrat-Regular.ttf`.
- **UiKit 0.9.4 — the input types inside the game.** `UiWindow` hosts the menu in a window that
  never activates (`WS_EX_NOACTIVATE`) so Vice City does not pause, and Windows therefore sends
  every key to the game window: the `UiInput` painted the caret and received the mouse but no
  `WM_CHAR` arrived, which made the console field unusable in game. While the field is the editing
  target (a click, not necessarily the WinForms focus, which a non-active window never gets), a
  low-level keyboard hook translates the keys with the active layout and applies them to the
  control: printable characters (Shift, Caps Lock, AltGr, dead keys), Backspace, Delete, arrows,
  Home/End and Ctrl+V. The keys are forwarded, never swallowed, so the game and the mod's hotkeys
  keep working; when the field's own window is in the foreground the hook does nothing, so a normal
  WinForms application does not type twice. Verified with a menu over a second window of the same
  process (the same process and thread layout the game has): `ab`, Shift+C, Left and Backspace
  produce `abC`, `abxC` and `abC`; in a normal window the same keys produce `ab` once.
- **GTABridge Designer 0.2.5 — the snapshot respects a hidden property.** `UiTabPage` hides
  `Visible` because the tab control owns it. `DesignerSnapshot` used to add `Visible` explicitly
  for every control, so with UiKit 0.9.2 a page switch was captured as an edit and written as
  `Visible = true/false`. It now only captures the local visibility when the property is browsable;
  a control that hides it keeps that state out of the `*.Designer.cs`. No other behaviour changes.
- **GTABridge Designer 0.2.3 — the derived colours are not written.** Changing `SurfaceColor` or
  `ForeColor` in code (a `Click` handler) did nothing on a button that had been saved once: the
  snapshot compares values, so the save also wrote the derived `FillColor`, `TextColor`,
  `HoverColor`, `PressedColor` and `DisabledColor` as explicit values, and those shadowed the base
  properties from then on. The writer asks `PropertyDescriptor.ShouldSerializeValue` before adding
  a property that is not in the file yet (and still updates a statement that is already there), so
  a control keeps resolving the derived colours by itself. Three tests; the `mimenu` button now
  goes from purple/white to white/black on click.
- **GTABridge Designer 0.2.4 — the toolbox goes to the page on screen.** After 0.2.3 the control was
  no longer lost, but it still landed in the page of the **selected** component: with a control
  selected in `Player` and the `Console` tab visible, `ToolPicked` created the new control in
  `Player`, behind the visible page (only the selection adorner could be seen there). `DesignHost`
  now selects the visible tab page before creating the control when the current selection lives in
  another page, including a nested `UiTabControl` in a page that is no longer shown. The tab host is
  recognised by its `SelectedPage` property, so the core does not reference UiKit. Verified with
  `mimenu`: card selected in `Player`, click `Console`, add a `UiCard` → it is saved inside
  `uiTabPage5` and `SelectedIndex = 2`. Gated test
  `Toolbox_UsesTheVisibleTabPage_EvenWhenTheSelectionIsOnAHiddenPage`; 177 designer tests.
- The version is now **1.0.6** (unreleased). `UiWindow` is documented in §5.17 of
  `docs/comandos-gameplay.md` and on the `/ref-comandos/` page of the site in both languages.

### Fixed

- **Custom pickup spin: crash and then no visible motion.** The first rotation pass called the
  generated `CEntity.UpdateRwFrame()`, whose delegate declares `CEntity thisArg`; the marshaler
  passed the managed object address instead of `BaseAddress` (`Ecx=0x0F0BFFEC` in the minidump).
  The backend now calls 0x489360 with the real pointer, but that is not what moves the model: the
  renderer draws the frame's `RwMatrix`, so the `CMatrix` also has to be copied with
  `CMatrix::UpdateRW` (0x4DF8F0) before `UpdateRwFrame`. `CMatrix` gained `UpdateRW()` (bound
  lazily, because a static delegate breaks the off-game tests) and the models now spin and scale
  like the native pickups. The aura also follows `DoPickUpEffects`: two rings that alternate every
  512 ms plus four stars along the model axis, all with `AuraColor`/`AuraSize` and the game clock,
  instead of one fixed `DRAW_CORONA`.
- **Pickup collection condition.** `PickupOptions.CanCollect` (`Func<CustomPickup, bool>`) is
  checked every tick while the player is inside the radius; `false` leaves the pickup in the world
  and a throwing handler is logged and treated as `false`. Without it the native rule applies:
  health only below `CPlayerInfo.MaxHealth`, armour only below `MaxArmour`, every other kind
  always, so a health pickup is no longer consumed at full health. The demo radii were tuned down
  (1.5 / 1.75 / 2 / 2.5 / 3). Custom pickups are **closed in game** with
  `gtabridge-2026-12-12_134205.log` (respawn, save load, 4 min 52 s without an AV) and
  `gtabridge-2026-12-12_135902.log` (tuned radii, full-health rule, `P pickups cleaned` at
  `14:00:39`); see the custom pickups entry in this changelog.
- **Pickup wrapper layouts.** `tPickupMessage` now names the real VC fields (`Pos`, `Scale`,
  `OutOfStock`, `Quantity`, `Money`); it is the floating label of `RenderPickUpText`, not a
  per-pickup aura. `CPickup.Effects` was really two bit flags at 0x30 and is now `Flags` +
  `WasAmmoCollected`/`WasControlMessageShown`. `CPickups.GenerateNewOne` takes semantic parameters
  and a managed text key. Verified against `gta-vc.exe` (`CPickups::Init` and `SetModelIndex`).
- **`UiBadge.Square` still had rounded corners.** The style named `Square` drew a 3 px radius; it
  now uses 0, like the new `Square` variants of the other controls. **UiKit 0.8.0.**
- **The designer did not save the form's size.** `ClientSize` is `[Browsable(false)]` on `Control`,
  so `DesignerSnapshot` skipped it; the save path writes `ClientSize` for the root (not `Size`), so
  a form resized in the canvas was saved without its new size and reopened at the old one. It is
  captured explicitly for the root now, the preview takes it from the snapshot too, and
  `ResizedForm_WritesTheClientSize` covers it. **Designer 0.2.1.**
- **`UiList` looked empty outside the designer.** A list without `Items` painted nothing at runtime,
  while the canvas showed three sample rows (`Item 1..3`) that were not real rows: `mimenu`'s form
  looked broken in the preview and in the game while the cursor changed over the invisible control.
  The samples stay in the canvas and the runtime now draws a muted `Sin elementos` in the first row;
  the mod fills the list with `Items` (collection editor) or `SetItems(...)`. **UiKit 0.6.0.**
- **`UiAccordion` did not make room when it expanded.** It kept its height and clipped the body, so
  the content below stayed where it was. At runtime (and in the designer preview) it now grows and
  pushes the controls below it in the same container, and pulls them back when it collapses, like a
  web accordion; the offset was absolute (positions captured when the form is created) and 0.7.0
  made it relative. `PushSiblings = false` restores the fixed-height clip and a docked accordion
  never pushes. **UiKit 0.6.0.**
- **`UiAccordion` could not be stacked in the design canvas.** A folded section kept the height and
  clipped the body, so its invisible rectangle covered the space below the header; a second section
  dropped there was hidden (or became a child of the first) and two accordions could not be stacked.
  The control's height is now the visible state (a folded section measures its header), the canvas
  pushes the controls below it like the game, and opening a form does not move anything; a folded
  `Size` is saved with `ExpandedHeight` (written by the designer itself) and the sibling offset is
  relative to the height change. `PushSiblings = false` keeps the fixed height and the region clip.
  **UiKit 0.7.0.**
- **Studio 0.4.0 shipped with `GTABridge Studio 0.3.0` in the window title.** The title was a
  hardcoded string in `Localization` that was not bumped with `<Version>`. It is built from the
  assembly's `FileVersion` now (`Localization.Version`, metadata stripped), so bumping the version
  is enough; `pack-studio.ps1` refuses to pack when Studio and Core disagree, and two tests pin the
  title to the assembly. The `0.4.0` zip in `artifacts\` was repacked (the title is what tells the
  two builds apart).
- **`CTheScripts` faulted outside the game and took the test suite with it.** The
  `_startNewScript` delegate was built in the field initializer with
  `Marshal.GetDelegateForFunctionPointer` against a `gta-vc.exe` address, and any access to the
  type (even `ScriptGlobals.IsValidSlot` reading `ScriptSpaceLength`) ran it in a process without
  the game behind it: an uncatchable access violation in `dotnet test`. The delegate is now created
  on first use, so the type is safe to touch outside the game and the full suite passes again.
- **`UiWindow<TForm>` stole the focus (and paused the game) the first time it opened.** Windows
  only honours `WS_EX_NOACTIVATE` when the window is **created** with it: applying it with
  `SetWindowLong` afterwards covers clicks, but the first `ShowWindow` still activates the window.
  Harmless in a normal process, fatal here: the mod lives inside `gta-vc.exe`, which is the
  foreground process, so that first show took the focus and Vice City opened its pause menu once.
  The helper now emits a small subclass of the form at runtime with the style in `CreateParams`
  and `ShowWithoutActivation`, so the mod keeps a plain `Form` (the designer is untouched) and the
  window never activates, not even the first time. A sealed form falls back to the previous
  behaviour with a warning. 4 new tests (230 in total).

## [1.0.5] - 2026-12-07

### Changed

- **English is the source language of the code.** Every comment and every XML/IntelliSense doc (SDK,
  Studio, demos, examples, tools, tests, template and loader) is in English, so the generated
  `GTABridge.xml` and the NuGet IntelliSense are English. The 637 command descriptions in
  `tools/CommandGen/data/descriptions.json` are English and the generated wrappers were regenerated
  from them.
- **The site serves both languages from the same sources.** `/` is still the Spanish edition and
  `/en/` is English, the API reference included. `gen-api.js` reads the English `///` docs and the
  Spanish reference is preserved by `docs/web/i18n/api.es.json`, an `id` / `id|signature` overlay.
  The old English overlays and their extraction/merge tools were removed.
- Root documents (`AGENTS.md`, `PLAN.md`, `TASKS.md`, `CHANGELOG.md`), the maintenance READMEs, the
  scripts, the CI workflows and the website tooling are English too.

### Fixed

- **Flash of unstyled content on every static page.** `build-static.js` put the sections of a page
  directly inside `.content`, which is a flex container, so the first paint laid them out in a row
  until `app.js` hydrated the page. The prerendered content now goes inside
  `<article class="doc">`, exactly like the hydrated version, so there is no layout jump.

### Notes

- No API or behaviour changes: 187/187 SDK tests and 146 Studio tests.
- The Spanish edition of the website, the Spanish Studio strings, the historical log quotes and the
  test data with accents stay in Spanish on purpose (see `docs/i18n.md`).

## [1.0.4] - 2026-12-06

### Added

- **`GTABridge.Gameplay.ScriptGlobals`**: validated access to the `$n` global variables of
  `main.scm` (`GetInt`/`SetInt`/`GetFloat`/`SetFloat` and the `Try*` variants), with the real range
  read from the header (`VariableSpace`, `LastSlot`, `IsValidSlot`, `IsSafeSlot`) and a per-process
  registry to claim slots and avoid clashes between plugins (`Claim`, `Bind`, `ScriptVariable`,
  `ScriptBindings`). It is the equivalent of `SCM.readVar`/`writeVar`/`bind` in CLEO Redux. 25 new
  tests (187 in total). The `VCGlobalVarDemo` demo now uses the helper.

### Notes

- Verified in game with `VCGlobalVarDemo` (`gtabridge-2026-12-06_225648.log`): it creates `$8584`
  with the magic and reads it back on load with value 3 (`varSpace=51204`); the full cycle of
  pressing **F11**, saving and loading was already closed with `gtabridge-2026-12-06_221644.log`.
- `GameplayRuntime` subscribes to `InitGame` when the plugins load: that way the first `OnTick`
  already knows there is a game and `ScriptGlobals` can read the `main.scm` header without waiting
  for the `GameProcess` at the end of the frame.

## [1.0.3] - 2026-12-06

### Added

- **GTABridge Studio 0.4.0.** The wizard now lets you choose the base for *Empty*: `Plugin`
  (`VCPlugin, IPlugin` with `OnTick`/`OnDraw`/`Shutdown`) or `Script` (coroutine with `Main` and
  `Wait`). Mission, vehicle and HUD are still `Script`; the combo is disabled with them. Headless
  mode accepts `--base plugin|script`. 146 tests.

### Fixed

- **`Script` survives returning to the menu and starting another game.** `CGame::Shutdown` (the
  `ExitGame` event) also runs when returning to the frontend; the base class unsubscribed and only
  listened to `RestartGame`, which is the *load game* path, not the *new game* one (`InitGame`). It
  now listens to both, does not unsubscribe on `Shutdown` and, as a safety net, restarts `Main` if
  `GameEvents.GameGeneration` changed even though the event was lost. See §5.35 of
  `docs/gameplay-implementacion.md`.
- **`Game.IsShuttingDown` returns to `false`** on `InitGame`/`RestartGame`. It used to be a latch:
  after returning to the menu, `Game.Hud.Print`, `Game.SpawnVehicle`, `GameMouse` and `UiMode`
  stayed inert for the rest of the process even if you started another game.

### Notes

- **Withdraws 1.0.2.** Its `Script` died when returning to the menu and starting another game, so
  the `v1.0.2` release and tag have been removed from GitHub. 1.0.3 is the version to use.
- Verified in game (`gtabridge-2026-12-06_202926.log`): mission launched again after `Esc` → menu
  → new game and `MissionScope` closed three times in the same process, without an AV.

## [1.0.2] - 2026-12-06

### Added

- **Minimal template.** `dotnet new gtabridge-plugin` generates an empty `Plugin.cs`
  (`[PluginInfo]` + `VCPlugin, IPlugin` with `OnTick`/`OnDraw`/`Shutdown`), without the vehicle demo
  with **G**, `MiMod.json` or `Settings`. The template's `README.md` explains what it brings and
  links the guides; the code you want is written in `OnTick`/`OnDraw`. No API changes.
- **GTABridge Studio 0.3.1.** The wizard's *Empty* writes its own minimal `Plugin.cs` (it does not
  inherit the published template's demo); *Mission* becomes a `Script` skeleton with `Main` and
  `Wait.Until`, and *Vehicle*/*HUD* stay at creating a car and painting a counter. The gallery
  rewrites **only** `Plugin.cs`, with tests that verify it.

- **GTABridge Studio 0.2.0.** WinForms GUI (`tools/Studio/`) that creates, lists, builds, deploys and
  launches Vice City plugins choosing the `GTABridge.VC` version (P0 was 0.1.0). It includes a cached
  version catalog, `.csproj` patching that preserves BOM/CRLF, automatic `local.props`, a `dotnet`
  runner with streaming and cancellation, closing the game before deploying, permission detection
  with elevated resumption (`--resume`), settings and an editor launcher (VS Code, Visual Studio
  2022/2026, Zed, another one or Explorer) with a configurable path to the `.exe` and automatic
  detection. **P1** adds the "Game" tab (deployed `*.net.dll` plugins and enable/disable with
  `.disabled`), tail of `gtabridge-*.log` with `ERROR`/AV highlighted and a summary of the last
  session, *Dev loop* (`dev.ps1` in a console) and *Change version* with restore, verification and
  rollback. It is published as `GTABridge.Studio-<version>.zip` (framework-dependent, net8) with
  `pack-studio.ps1`; CI and `release.ps1` include it. 118 `Core` tests and a `--create-headless`
  mode for verification. Tested in game from a clean install (P0: `version 1.0.1 | hooks: 11`,
  `loaded Demo`/`MiPlugin` and `MissionScope` cleanup) and in the GUI with a temporary project
  (P1: toggle, `ERROR`/`0xC0000005` line, `Dev loop` and `1.0.1 -> 1.* -> 1.0.1`).
- **GTABridge Studio 0.3.0 (2026-12-06).** P2: samples gallery (mission, vehicle and HUD) that
  writes a complete `Plugin.cs`, update check against nuget.org, light/dark theme, Spanish/English
  and persistence of theme and language in `projects.json`. 137 tests and a `/studio/` page with
  real screenshots. It is published as `GTABridge.Studio-0.3.0.zip` inside release `v1.0.1`
  (without its own tag).
- **Easy-commands guide (`docs/comandos-gameplay.md` and `#/ref-comandos`).** Documents the
  `GTABridge.Gameplay` layer as someone coming from Sanny/CLEO would use it: coroutine model,
  rules (thread, streaming, degrees, handles, `MissionScope`), map of the 40 classes and the
  commands actually used in `Ped`/`Car`/`Player`/`World`/`Text`/`Hud`/`Streaming`/`Camera`/`Blip`
  and the rest. Each class opens with a three- or four-sentence explanation (what it is, how to get
  it, what it covers and what care it needs) aimed at newcomers. Coverage is published: 828
  commands with a class, 810 with a wrapper and 90 `Verified`; the full catalog remains in
  `docs/comandos-vc.md`.
- **Command descriptions in the code.** `tools/CommandGen/data/descriptions.json` stores summary,
  parameters and return in Spanish for **the 637 generated wrappers**, including the niche families
  `LOCATE_*`, `IS_*IN_AREA*`, `SET_*OBJ_*` and the odd states of `Ped`/`Player`/`Car`. Each summary
  has **three or four sentences** (what it does, what it returns, when it is used and what limit it
  has), not one line. The generator emits them as XML documentation of the wrappers, so IntelliSense
  and the API reference no longer show only "Sanny X"; a misspelled key or parameter makes
  `--generate`/`--check` fail.
- **Documentation site: new home page and theme.** The URL without a hash opens a presentation page
  (`#/home`) with the first-steps walkthrough, what you can do and the project status, instead of
  landing on an API class. The theme moves from Vice City's pink/cyan palette to its own "workshop
  manual": blue-green chalkboard background, bone text and a single amber accent, with flat boxes,
  square corners and 1 px lines (no shadows or gradients). Headings in **Newsreader** (serif), text
  in **IBM Plex Sans** and code/labels in **IBM Plex Mono**, all three self-hosted in
  `docs/web/assets/fonts/` (latin subset, ~150 KB) so the site keeps working offline and asks
  nothing from third parties. Tables wrap themselves in a container with horizontal scroll, so they
  take the full width on desktop without leaving gaps. Search, highlighting, recipes and navigation
  are kept.
- **`examples/PluginModular/` sample.** Plugin in three `.cs` files (entry, persistence and menu), a
  third-party NuGet dependency (`Newtonsoft.Json`) and a menu with `UiMode` + `Game.Mouse` that
  saves a counter to JSON. It is built in CI with `-warnaserror` as an internal sample; it no longer
  has its own page on the site.

### Changed

- **SDK release composition.** `release.ps1` always attaches GTABridge Studio in its current version,
  `GTABridgeLoader.asi` on its own and the `GTABridge.VC-<version>.zip` with `GTABridgeLoader.asi`
  at the root and the `GTABridge/` folder (runtime, README and licenses). The zip **no longer
  carries factory mods**: neither the smoke nor the test projects. `-Update -Publish` rebuilds and
  replaces the assets of an existing release; v1.0.1 was fixed in place with Studio 0.2.1 and, on
  2026-12-06, with Studio 0.3.0 (the previous asset was removed). The test mods and `examples/` left
  the site and the public guides.

### Fixed

- **Studio 0.2.1: *Add existing* no longer crashes.** The menu (`.csproj` or folder) was created on
  each click and released on `Closed`; with `System.Windows.Forms` 9+ the dropdown close still used
  the already released menu and threw `ObjectDisposedException`. Now the menu is created once per
  window and released with the form. Verified in the GUI by adding a real `.csproj` from the
  dialog, without an exception and with the row in the list.
- **README of the `GTABridge.VC.Templates` package.** 1.0.0 and 1.0.1 ship a README that starts by
  saying that `GTABridge.VC` "is not yet published on nuget.org" and points to the local packages
  in `artifacts\`. That is no longer true: the README opens with
  `dotnet new install GTABridge.VC.Templates` and leaves the local path as an alternative. Published
  versions are immutable, so the corrected text will ship in the next version.

## [1.0.1] - 2026-12-05

### Fixed

- **Clean install without `EasyHook` at the root.** The loader loads `GTABridge.dll` with
  `Assembly.LoadFrom` from `<game>\GTABridge\`, but the CLR did not add that folder to the probing
  path. In a fresh install (without a previous copy of `EasyHook.dll` next to `gta-vc.exe`) the
  runtime failed with a `FileNotFoundException` for EasyHook and then for `System.*`, left
  `hooks: 0` and loaded the plugin without a tick. `Main.Init` now registers an `AssemblyResolve`
  that resolves the dependencies from the `GTABridge.dll` folder, before `Diagnostics` and
  `GameEvents`. Detected by the junior test on a clean install. **1.0.0 is unlisted: use 1.0.1.**

## [1.0.0] - 2026-12-05 (unlisted)

### First GTABridge release

- `GTABridge.VC` and `GTABridge.VC.Templates` are published as **1.0.0**. Versions 1.2.0/1.3.0
  were internal before the rename and were not published with the `GTABridge.*` IDs.
- **Public repository.** The code is published under the MIT license, like the original project,
  with GitHub Pages (`https://ete-okkk.github.io/GTABridge/`), Issues and Discussions. The project
  remains closed to contributions: pull requests are not accepted.
- **The loader travels inside `GTABridge.VC`.** `dotnet build -t:Deploy` copies
  `GTABridgeLoader.asi` next to `gta-vc.exe` (only if the destination contains it) and the runtime
  into `<game>\GTABridge\`. There is no longer any need to download the `.asi` separately or depend
  on a GitHub Release. The binary is versioned in `GTABridgeLoader\prebuilt\` so that `pack.ps1`
  and CI include it; `GTABridgeLoaderFolder` and `GTABridgeSkipLoader` let you change the
  destination or disable it.

### Renamed to GTABridge (2026-12-05) — breaking change

- **The project moves from GTASDK.NET to GTABridge.** Its own identity and a name that will still
  hold when GTA III and San Andreas are added. It breaks pre-1.0 mods (a conscious decision before
  1.0):
  - namespace `GTASDK` → `GTABridge` (`GTABridge.ViceCity`, `GTABridge.Gameplay`);
  - assembly `GTASDKNET.dll` → `GTABridge.dll`;
  - packages `GTASDK.NET.VC` / `.Templates` → `GTABridge.VC` / `GTABridge.VC.Templates`;
  - template `gtasdk-vc-plugin` → `gtabridge-plugin`;
  - game folder `GTASDK.NET\` → `GTABridge\` and loader `GTASDKLoader.asi` →
    `GTABridgeLoader.asi`;
  - variables `GTASDK_*` → `GTABRIDGE_*` and logs `gtasdk-*.log` → `gtabridge-*.log` (the
    historical ones keep the old prefix as evidence).
- **License and brand:** `LICENSE` keeps Zeyad A. and adds the contributors; a new
  `THIRD-PARTY.md` with plugin-sdk (zlib), EasyHook and `System.*` (MIT), the Sanny Builder data and
  the legal notice; its own banner and icon in `assets/`; README with lineage, credits and support;
  NuGet metadata with `Authors=ete-okkk`, copyright, icon and README.

### Offline onboarding from local packages (2026-12-05)

- **The template adds `artifacts\` as an extra source only if the folder exists** (`--Artifacts`
  parameter, default `..\artifacts`), without `nuget.config`: a project created from nuget.org
  restores even if `artifacts\` does not exist, and one created in the repo finds the local
  `.nupkg` files. The source is project-level and does not touch the global NuGet configuration.
- **Documented flow in order:** `.\pack.ps1` → `dotnet new install <local nupkg>` →
  `dotnet new gtabridge-plugin` → `dotnet build -t:Deploy`, in `docs/build.md` §7–§8, quickstart,
  template, tutorial, `README` and the package READMEs. `pack.ps1` prints the next two commands
  when it finishes.
- **Validated with an empty NuGet cache and an isolated template hive:** project in the repo root
  (`..\artifacts`) and outside it (`--Artifacts <path>`), both with restore and build without
  errors. The tutorial now creates the ped at `Player.Local.Position`, next to the player.

### Per-command `Verified` status and per-family smoke (2026-12-05)

- **`coverage.json` publishes the status of each command.** `typed.commands` brings `Total` (810),
  `Verified`, `Ported`, `Generated`, the `ByClass` breakdown and `VerifiedCommands` with the C#
  command, Sanny, opcode, date, log and how it was exercised. `docs/comandos-vc.md` adds `Estado`
  per opcode and `Verified` per class. Seed: **84 commands** with a log from phases 0–2; the
  in-game smoke pass (`gtasdk-2026-12-05_133726.log`) added six more and leaves **90 `Verified`**
  (147 `Ported`, 573 `Generated`).
- **`tools/CommandGen/spec/verified.json`** is the evidence source (`sanny` + `date` +
  `evidence` + `how`). `--check` fails if a name does not exist, has no class or belongs to an
  excluded class; `--self-test` covers the registry and the total of 810.
- **`GTABridge.Smoke.CheckFamilies`**: creates, reads, modifies and deletes `Ped`, `Car`,
  `MapObject`, `Blip`, `Sphere`, `Pickup` and `ScriptFire`, and exercises `Text`, `Hud` and `Clock`,
  inside a `MissionScope`; on closing it requires that the ped/car/object have disappeared (the
  blip is removed by the scope, but `Exists` gives one frame of grace). It leaves
  `verified-candidate: OPCODE (Tipo.Miembro)` in the log. **Validated in game on 2026-12-05**
  (`gtasdk-2026-12-05_133726.log`, `SMOKE OK`, 7 entities and 0 models without an AV); its six new
  candidates (`SET_CHAR_HEALTH`, `PRINT`, `GET_OBJECT_HEADING`, `SET_OBJECT_HEADING`,
  `DISPLAY_ONSCREEN_TIMER`, `CLEAR_ONSCREEN_TIMER`) are in `verified.json`.
- **Fixed the `World`/`Weather` clash in the generator.** The two Sanny classes share a C# type, so
  two files with the same name were emitted: the second overwrote the first and
  `SET_ALLOW_HURRICANES` was counted as generated without existing. Now one file is emitted per C#
  type (`World.g.cs` with 39 commands) and `--self-test` checks it.
- **Independent coverage audit:** `tools/CommandGen/verify-coverage.ps1` cross-checks
  `natives.json`, the table in `comandos-vc.md`, the **637** `[Sanny]` in `Generated/Commands` and
  the **173** signatures curated via reflection over `GTABridge.dll`. It reports **810/810**
  commands in scope with a wrapper or `CoveredBy`, **608 without a class** outside (covered by C#),
  **18 excluded** (`Credits`/`Math`) and **0 opcodes `>= 0A00`** (the CLEO Redux extensions are not
  imported). No gaps.

### Site up to date and performance budget (2026-12-05)

- **API reference regenerated:** 446 types (previously 313/376 in the local copy). It includes
  `World.SetAllowHurricanes`, which the committed `api.json` did not have.
- **Quickstart and template** aligned with the real build: `dotnet build
  GTABridge.Managed.slnf`, `-t:Deploy` with `GTABRIDGE_GAME_FOLDER` and `dotnet new
  gtabridge-plugin`; the tutorial shows the `Game` facade and a 30-line `Script` with
  `MissionScope`.
- **API errors fixed on the site:** `Common` (the class is capitalized), `FindPlayerSpeed` returns
  a pointer to `CVector`, `CStats.Get/SetPedsKilledOfThisType`, `CWorld.GetPlayer(i)` and
  `Scripting` only accepts `ScriptString` (a raw `string` throws `NotSupportedException`).
  `CSprite2d.DrawRect` documented with `ref CRect`; fixed `ref new CRGBA(...)` (does not compile)
  and `CText.CKeyEntry` (the type is `CKeyEntry`).
- **Samples updated:** VCVehicleSpawner (J/K/L/O), VCTrainer (F12/F4/H), VCTest (F1/F2/F3/F8),
  `VCGameplayDemo`/`VCGameDemo` instead of the withdrawn `VCTerritory`.
- **Performance budget:** the smoke prints the **64 KB/frame** limit next to the measurement, lets
  you configure it with `GTABRIDGE_SMOKE_MAX_ALLOC_KB` and documents the **3,176 B/frame** reference
  with six plugins. The in-game evidence is still `gtasdk-2026-12-05_133726.log` (238 B/frame).

### Typed models, template and loose sample (2026-12-05)

- **`Model` throughout the public API.** New `Game.SpawnVehicle(Model)` overload and
  `Model.TryFind(string, out Model)` for names that come from configuration; demo, smoke, template,
  facade and XML docs use `Model.*` instead of loose strings. Verified in game
  (`gtasdk-2026-12-05_102635.log`, demo 0.9.5).
- **`dotnet new gtabridge-plugin` template.** Converts the `MiMod.json` name with
  `Model.TryFind`, calls `Game.SpawnVehicle(Model)` and writes the created vehicle to the log.
- **`examples/EjemploSuelto.cs`.** A single `.cs` that is copied to the plugins folder and compiled
  in memory by the loader: `Script`/`Wait`, explicit streaming, `Ped.Create` with M4, `Blip`, `Text`
  and automatic cleanup with `MissionScope`. `SourceCompilerTests` compiles it on every CI build.
- **Fixed hot `.cs` source startup.** The assembly compiled in memory references `GTABridge` but is
  loaded from bytes, without a directory where the CLR can find it: `Assembly.GetTypes()` failed
  with `ReflectionTypeLoadException` and the plugin did not appear. `SourceCompiler` registers an
  `AssemblyResolve` that returns the already loaded SDK and `PluginsLoader` writes the
  `LoaderExceptions` (and keeps the types that could be loaded).
- **`Blip.Remove` no longer ignores handle 0.** The first blip of the session gets handle
  `(0 << 16) | 0 = 0`, which is valid (`_bound` is what marks a blip as usable), so the guard
  `Handle == 0` left that blip on the radar forever, also when closing a `MissionScope`.
- **`MissionScope` leaves a trace in the log when it closes** (`MissionScope('X') cerrado: N
  entidades, M modelos`), so automatic cleanup can be checked without guessing.
- **The `GTABridge.Gameplay` clock no longer goes backwards when loading a save.** `Game.IsPlaying`
  can be true during loading, before `CTimer::Initialise` resets the clock to 0, and the runtime
  switches from `Environment.TickCount` to `CTimer` on the first event; a `Wait.Ms` anchored before
  the jump waited the whole previous value (the loose sample ended up 5,277,245 ms behind and did
  not clean the ped or the blip). `GameplayRuntime.NowMilliseconds` goes through a monotonic clock
  (`MonotonicClock`, test `TheRuntimeClockNeverGoesBackwards`). Validated in game with the clean
  loose sample: created at 12:14:07 and cleaned at 12:14:22, 15.2 s real
  (`gtasdk-2026-12-05_121400.log`).

### X in cutscene and smoke CheckPhase2 (demo 0.9.1, 2026-12-04)

- **`VCGameplayDemo` 0.9.1 — non-blocking harness for X in a cutscene.** **F10** loads and
  starts `tax_1` without blocking the main loop (the previous attempt did it with a coroutine and
  X only arrived as a keyboard event) and **X** toggles `UiMode`, with an on-screen label.
  **F10** again cancels it and calls `Cutscene.Clear()`. Verified in game
  (`gtasdk-2026-12-04_204914.log`): `UiMode: activo (cutscene=si, running=True, time=833 ms)`,
  closure `Visible=False Captured=False` and `Cutscene.Clear()` without an AV. With this **Phase 3
  has no pending items**.
- **Smoke `CheckPhase2` passed with F7** and the final SDK: `SMOKE OK` and **214.2 B/frame** in
  `gtasdk-2026-12-04_204602.log` (demo 0.9.0) and **238.0 B/frame** in
  `gtasdk-2026-12-04_205439.log` (demo 0.9.1); the reads of `Cutscene`,
  `Camera.IsWidescreen`, `Streaming.GetNameOfVehicleModel`, `Weapon.GetModel`/`GetTypeForModel`,
  `World.CurrentWeather` and `World.Random*InSphere` without an AV.
- **`CVehicle.Delete()` and clean closure after F7.** The `gta-vc.exe` AV when closing after the
  smoke (§5.31) was because vehicles were taken out with `CWorld.Remove` and left their slot in the
  pool. Now `CVehicle.Delete()` validates that the pointer is in `CPools.VehiclePool`, computes the
  SCM handle with `CPool.GetRef` and runs `DELETE_CAR` (`0x00A6`), the game's own path; the smoke
  uses it in the 6 classes and in `Game.SpawnVehicle`. `gtasdk-2026-12-04_214638.log`:
  `SMOKE OK`, **238.0 B/frame** and closure through the menu without a `crash-*` folder.

### Cutscenes, remaining classes and extras (Phase 2, closed in game on 2026-12-04)

> Demo **0.8.1** with **E** (native extras), **A** (a real cutscene from `anim/cuts.img`, which also
> exercises `CutsceneObject`) and **W** (`ObjectPath`/`CardDecks`/`Debugger`). The closure pass
> (`gtasdk-2026-12-04_113654.log`) found no AV or exceptions. The first pass of **E** (demo 0.8.0)
> found and fixed an AV in `Ped.PlayAnimation` (see below). After closing the phase, the demo was
> reduced to **0.9.0** (minimal sample **F9**/**U**).

- **Demo 0.9.0 — the phase 0–3 tours were removed.** `VCGameplayDemo` no longer maps
  **T**/**C**/**R**/**G**/**B**/**V**/**P**/**F**/**Y**/**X**/**N**/**M**/**Q**/**S** or
  **E**/**A**/**W** at startup. **A**/**W**/**S** are the player's movement keys and they started a
  cutscene, a tour or the UI while walking; on top of that, startup still announced
  `P = Fase 0`, `F = Fase 1` as if they were the priority. Now the demo is inert when loading a
  game: **F9** mounts/cleans a minimal sample (explicit streaming, ped with M4, blip, `infernus`,
  sphere, `GroundZ` and cleanup) and **U** exits. The tour code remains in the git history and its
  validation in §6.14 of `docs/gameplay-implementacion.md`. **Verified in game on 2026-12-04**
  (`gtasdk-2026-12-04_115417.log`, demo 0.9.0): clean start (only `ejemplo listo`), **F9** created
  `Ped(257)` with M4 and `Car(769)` with `ground Z=9,27`, and **U** cleaned everything without an
  AV.
- **Closure validation**: `GetTypeForModel(M4)=#26`, `PlayAnimation(0)=ok`, gears/engine/lights with
  toggle and restore, `ObjectPath`/`CardDecks`/`Debugger`, and `Cutscene` (`tax_1`) finished or
  skipped with `Clear()` without an AV. `tax_1` lasts ~89.8 s; the demo's 15 s timeout cut three
  passes. **X** during the cutscene could not be exercised (the tour blocked the loop and X only
  arrived as a keyboard event): still pending in `PLAN.md` §2.3.

- **Fixed after the first in-game pass** (`gtasdk-2026-12-04_102318.log`, AV at `0x405704`):
  `CEntity.RwObject`/`RwAtomic`/`RwClump` returned the **address of the field** instead of the
  pointer (generator placeholder; `_vtable` stays the same because `CallVirtualFunction` expects
  the address of the object). `Weapon.GetTypeForModel` failed because `CWeaponInfo.GetByIndex` read
  a nonexistent pointer at `0x782A14` (that is **where** the `CWeaponInfo[37]` array is).
  `PlayAnimation` now checks `CAnimManager.HasAnimation` (group bounds), initializes the clump's
  `RpAnimBlendClumpData` with `RpAnimBlendClumpInit` (`0x407520`) if missing, and the smoke uses
  `NavZoneKey.Beach1` in `IS_PLAYER_IN_ZONE`.

- **5 new Sanny classes** in `GTABridge/Gameplay/Generated/Commands/`: `Cutscene` (11),
  `CutsceneObject` (5), `ObjectPath` (5), `CardDecks` (2) and `Debugger` (3). The catalog goes to
  **638 wrappers** (+26) and **172 `CoveredBy`**; `coverage.json` leaves only `Credits` and `Math`
  out, with a reason. `CutsceneObject` and `ObjectPath` have a curated partial handle (`FromHandle`,
  `Exists`, `ToString`) and `Cutscene` adds overloads with `string`, `Running` and
  `TimeMilliseconds`.
- **Native extras** (CLEO behavior, without depending on installed CLEO):
  `Car.NumberOfGears`/`CurrentGear`/`EngineOn`/`LightsOn` (`m_nVehicleFlags` bits, handling at
  `0x120`), `Weapon.GetModel` and `GetTypeForModel` (`aWeaponInfo`), `World.RandomCharInSphere`,
  `RandomCarInSphere`, `RandomObjectInSphere` (reservoir over the pools, without an auxiliary list)
  and `World.CurrentWeather`, `Streaming.GetNameOfVehicleModel`
  (`CVehicleModelInfo::m_szGameName`), `Camera.IsWidescreen` (`TheCamera` + 0x6D),
  `Ped.PlayAnimation` (`CAnimManager::BlendAnimation` over `m_pRwObject`),
  `Pad.TestCheat`/`ResetCheats` (`CPad::AddToPCCheatString`).
- **`CPools.ObjectPool`** uses the pool's real stride (`0x1A0`, `CPool<CObject, CCutsceneObject>`);
  before it was 0 and `GetAt` could not iterate objects.
- **`tools/CommandGen --objects=all`** emits the **4,142 objects** from the `.ide` files; by default
  the 317 common ones are kept so as not to bloat `ObjectModel`.
- **`GTABridge.Smoke`**: `CheckPhase2` reads `Cutscene`, camera, weather, vehicle name, weapons and
  one `Random*InSphere` from each pool.
- **Tests**: 155, with `CutsceneObject`/`ObjectPath` handles and the presence/metadata `[Sanny]`
  of the new classes and extras.
- **Out of scope:** `Fx.DrawShadow` (VC does not expose `CShadows` in plugin-sdk; an address is not
  guessed, nor is CLEO's `016F` opcode used).

### Mouse and UI (Phase 3, closed in game on 2026-12-04)

> Validated with `VCGameplayDemo` 0.7.3 and `gtasdk-2026-12-03_212024.log`: instant cursor,
> recentering on open, look/fire blocked and `CLICK: ...` for left, right, middle and wheel
> up/down. On 2026-12-04 (`gtasdk-2026-12-04_085631.log`, demo 0.7.4) `Captured` with **N**
> (`ClipCursor` + recentering), the pause menu and `Alt+Tab` (clip released when losing focus and
> reapplied when returning) were also validated. The same date, with `_090606.log` (0.7.5) and
> `_091608.log` (0.7.6): nesting (**M**), 50 toggles (**Q**), closure via `MissionScope` (**S**),
> `Captured` in both directions, Wasted with the demo resumed, loading a save, **X**/**N** in a car
> and fullscreen. **X** during a cutscene remains as a non-blocking pending item; see `PLAN.md`
> §2.3.

- **`Game.Mouse`** (`GameMouse`): `Position` in client pixels (`GetCursorPos` +
  `ScreenToClient`), per-frame `Delta`, `IsDown`/`JustPressed`/`JustReleased`, `Visible`,
  `Captured` and `ResetDelta`.
- **`Visible`/`Captured`**: `ShowCursor` reaffirmed every frame (VC hides it again) +
  detours in `user32!ShowCursor`/`SetCursor` while the UI is in charge (they ignore the game's
  `FALSE` and restore `IDC_ARROW`), `ClipCursor` to the client rect + recentering, clip released
  when losing focus and restoration on `ExitGame`/`RestartGame`. It does not touch the frontend
  cursor (`CMenuManager.MenuActive`).
- **`UiMode`** (`GTABridge.Gameplay`): nestable scope that requests the cursor, centers it on open
  and suspends look/fire; idempotent `Dispose`, inert outside a game and closed by `MissionScope`,
  `RestartGame`, `ExitGame`, `Wasted` and `Busted`.
- **Look gate**: hook in `CPad::UpdateMouse` 0x4AD820 (prologue verified against the `.exe`).
  It calls the original, copies `NewMouseControllerState` for `Game.Mouse` and zeroes the pad state
  the game consumes. If the prologue does not match, `UiMode` uses `MouseAssociated = false` and
  restores it.
- **`CPad.NewMouseControllerState`/`OldMouseControllerState`** (0x94D788/0x936908) exposed as
  read-only wrappers.
- **`VCGameplayDemo` 0.7.6**, keys **X**, **N**, **M**, **Q** and **S**: **X** toggles `UiMode`,
  shows position, delta and buttons and leaves `CLICK: izquierdo/derecho/central pulsado/soltado`
  in the log for each edge; with the UI open, **N** toggles `Captured` to validate `ClipCursor`
  and its release when losing focus; **M** opens a second nested `UiMode`, **Q** runs
  50 `Visible`/`Captured` toggles and **S** opens a `UiMode` inside a `MissionScope` to validate
  that the scope closes it. The demo **survives Wasted/Busted** (0.7.6): the loop waits for the
  respawn instead of ending, the events close the UI with the world still alive and the keys come
  back on respawn. **`GTABridge.Smoke`** adds `CheckMouse` (position, `Visible` round trip,
  `UiMode` opened and closed). New offline tests (`MouseTests`).
- **Buttons**: in addition to `NewMouseControllerState`, `Poll` merges the physical state with
  `GetAsyncKeyState` when the game window is in the foreground, because `CPad::UpdateMouse` has
  early returns that can skip the copy for a frame.

### Sanny catalog (Phase 1, class catalog complete)

- **612 generated wrappers** (previously 189) in `GTABridge/Gameplay/Generated/Commands/` (39
  files) for **38 Sanny classes → 36 types** (`Ped`, `Player`, `Car`, `MapObject`, `Stats`, `World`,
  `Text`, `Camera`, `Blip`, `Garage`, `Hud`, `Streaming`, `Audio`, `Pickup`, `Clock`, `Fx`,
  `ScriptFire`, `Pad`, `Zone`, `Gang`, `Restart`, `Phone`, `Sphere`, `Mission`, `Txd`, `GameRules`,
  `Roads`, `TaxiShortcut`, `StuckCarCheck`, `KillFrenzy`, `CarGenerator`, …) with **172
  `CoveredBy`**: **784/828** commands with a class (95 %) and 55 % of the 1,436 natives.
- **44 commands from 7 classes are deliberately excluded** and published in `coverage.json`
  (`typed.excluded`) with their reason: `Math` (macros over script variables), `Cutscene`,
  `CutsceneObject`, `ObjectPath` (Phase 2), `Debugger`, `Credits` and `CardDecks`. The other 608
  natives have no class in Sanny and are only reachable with `Native`.
- Emitter: **multiple outputs as `out` parameters** in Sanny order (`Car.GetColors`,
  `Player.GetWheelieStats` with 6, `Pad.GetPositionOfAnalogueSticks` with 4); `Create` checks
  `ModelNotLoaded` **without requesting the model** and registers the handle in the active
  `MissionScope`; `SfxMission` is emitted as `ScriptString` (never a raw `string`); `Index` receiver
  for `Player` and `Handle` for the rest; a class whose commands are already covered by the curated
  catalog does not emit a file. Non-colliding names: `Game` → `GameRules`, `Shortcut` →
  `TaxiShortcut`, `Weather` → `World`, `Path` → `Roads`. Alias `WeatherType` → `CWeather.Weather`.
- **`CarGenerator`** (new curated struct): `CREATE_CAR_GENERATOR` returns the handle and `Switch`
  lets you turn it off; VC has no command to delete a generator, so it is documented as part of the
  mission's world.
- **`VCGameplayDemo` 0.7.1**, key **Y** (`TypedFamiliesTour`): generated wrappers of `Player`
  (including the 6 outputs of `GetWheelieStats`), `Car` (if there is a car), `World`, `Camera`,
  `Blip.AddForCoord`, `Pad`, `GameRules`, `Roads.AddRoutePoint`/`RemoveRoute`, `StuckCarCheck`,
  `TaxiShortcut` (with `ClearTaxi`), `KillFrenzy.ReadStatus`, `CarGenerator.Create` + `Switch(0)`
  (turned off on the spot with `CCarGenerator.SwitchOff`) and `MapObject.Create` inside a
  `MissionScope`. **Tested on foot in game** (`gtasdk-2026-12-03_194603.log`, demo 0.7.0 with the
  `L` key, see below): no AV and with the `MapObject` cleaned by the scope; the pass with a car is
  in the next block.

### Validated in game (Phase 1 closed)

- **2026-12-03, two sessions without AV or errors** (`gtasdk-2026-12-03_194603.log` on foot and
  `gtasdk-2026-12-03_195516.log` with a car, demo 0.7.1, key **Y**): `Player` (`GetCoordinates`,
  `GetHeading`, `GetCurrentWeapon`, `GetWheelieStats` with the 6 outputs, `IsInZone`, `IsInAnyCar`),
  `Car` (`GetCoordinates`, `GetOffsetInWorldCoords`, `GetColors=1/1`, `GetModel=#141`, `GetSpeed`,
  `GetDriver=Ped(invalid)`, passengers), `World` (`GetGroundZFor3DCoord=9,27`,
  `IsAnyPickupAtCoords`), `Camera` (`IsPointOnScreen`, `GetDebugCoordinates=0,0`),
  `Blip.AddForCoord`+`Remove`, `Pad` (sticks, `GetControllerMode=0`,
  `IsInCarFireButtonPressed=False`), `GameRules` (PC/meters/cheats/language),
  `Roads.AddRoutePoint`/`RemoveRoute`, `StuckCarCheck` (`Add`/`IsCarStuck=False`/`Remove`),
  `TaxiShortcut` (all 4 with `ClearTaxi`), `KillFrenzy.ReadStatus=0`, `CarGenerator.Create`
  (`NumCarGenerators 0->1`, `Switch(0)` leaves `Enabled=False`) and `MapObject.Create=barrel1` with
  the `MissionScope` deleting it. What was not exercised remains `Generated`, and so does
  `GameRules.HasSaveGameFinished` (`03D9` returns `True` on a new game: it is still to be confirmed
  which global it reads).

### Fixed (demo 0.7.1)

- **The typed-families key was `L` and clashed with `VCVehicleSpawner`** (which spawns an
  `infernus` with `L`). The `Hotkeys` warning detected it on startup, but in game the effect was
  confusing: the tour ran **and** a car that was not its own appeared. It is now **Y**, a key that
  no plugin declares.
- **`GameRules.HasSaveGameFinished`** returns `True` on a new game (opcode `03D9`); it remains
  `Generated` and noted as pending verification against the binary, because the rest of
  `GameRules` does match what is expected.

### Sanny catalog (Phase 1, pilot)

- **Fixed: AV when running `IS_PLAYER_IN_ZONE` with a key from `info.zon`.** The zone opcodes
  (`IS_PLAYER_IN_ZONE`, `IS_CHAR_IN_ZONE`, `SET_ZONE_*`, `GET_RANDOM_CHAR_IN_ZONE`) search the
  **navigation** table (`data/navig.zon`) and compare the label byte by byte. Passing
  `ZoneKey.Street3` (`street3`) made the game compute `0x94B990 + 0xFFFF * 0x38` and read
  `0xCCB958`; depending on the session it returned `False` or crashed with `0xC0000005` at
  `0x004DD75A`. New `NavZoneKey` (12 labels from `navig.zon`, ordinal comparison) for
  `Zone.IsPlayerIn`/`IsPedIn`/`GetRandomChar`/`SetZone*`, generated `Ped.IsInZone` and the
  `zone_key` arguments of `Native`; the `string` overloads validate before calling. `ZoneKey` is
  kept for `Zone.At` (`info.zon`).
- **189 typed wrappers** from the Sanny classes `Char` and `Text` in
  `GTABridge/Gameplay/Generated/Commands/Ped.g.cs` and `Text.g.cs`: constructors, actions,
  conditions (`bool`/property), outputs (`CVector` for three floats) and `[Sanny]` with
  `ClassName`. The 42 commands already covered by the curated catalog are marked `CoveredBy` and
  are not duplicated.
- **`CommandGen`** emits the wrappers per class, updates `coverage.json`
  (`typed.generated`/`typed.coveredBy`) and `docs/comandos-vc.md`; `--check` walks `Generated/` in
  subfolders and deletes orphan `.g.cs` files.
- **`VCGameplayDemo` 0.6.1**, key **F**: exercises the pilot in game (constructor, read, action,
  conditions and `Text.Display`). **Validated in game on 2026-12-03**
  (`gtasdk-2026-12-03_181903.log`): three passes without an AV, `Ped.Create=Ped(769/1025/1281)`,
  `GetHealth=100`, `DoesExist=True`, `IsInCar=False`, `IsInZone(BEACH2)=True`, `Text` OK and the
  test ped is released after 2.5 s; **P** was also revalidated with
  `Zone.IsPlayerIn(NavZoneKey.Beach2)=True`. The demo also records a trace of its shortcuts with
  `GameEvents.Keyboard` (`tecla <nombre> recibida (VK <n>)`) to distinguish a key that does not
  arrive from a lost edge while the game is paused.

### Modder experience (Phase 8 · M3)

- **`Game.SpawnVehicle(nombre|id, delanteDelJugador, distancia)`**: creates a vehicle in front of
  the player with the full recipe (`RequestModel` + `LoadAllRequestedModels` with retry,
  `CVehicle.Create` with the `.ide` subclass, a color valid for the model, orientation and
  `CWorld.Add`). It returns `null` without throwing if there is no game, the name is not a vehicle
  or the model is still loading; the request is left done for the next tick.
  `CPlaceable.SetHeading` exposes the orientation (0x4BBA80) it uses.
- **`Game.Hud`** (`Print`, `PrintCentered`, `Measure`, `LineHeight`): text with `CFont` and the
  scale adjusted to the resolution, ready for `OnDraw`/`Draw`. Outside a game it does not draw and
  returns `false`.
- **`LogOverlay`**: optional overlay with the last lines of the log (`DrawAfterFade`), **disabled
  by default**; `Diagnostics.RecentLines(n)` exposes the in-memory ring (also with
  `GTABRIDGE_LOG=0`).
- **Template**: `Plugin.cs` drops to ~30 lines and uses `Game.SpawnVehicle`/`Game.Hud` without
  touching `CStreaming`; it declares `G,R` (letters: F5 is usually taken by CLEO for saving),
  hot-reloads `MiMod.json` and debuts `dev.ps1`.
- **Samples**: `VCVehicleSpawner` uses `Game.SpawnVehicle` and `Game.Hud` (J/K select, L creates,
  `O` toggles the log overlay); the list names were corrected to the real ones in
  `data/default.ide` (`trash`, `peren`, `blistac`, `washing`, `rancher`). The smoke checks the
  facade (`infernus` → `CAutomobile`, `pcj600` → `CBike`, nonexistent name → `null`,
  `Game.Hud.Measure > 0`).

### Modder experience (Phase 8 · M1)

- **`dev.ps1`**: development loop. Watches sources (`*.cs`, `*.csproj`, `*.props`, `*.targets`,
  `*.config`, `*.resx`, `*.slnf`), batches bursts, builds with `-t:Deploy` and relaunches
  `gta-vc.exe`. It ignores `bin`, `obj`, `.git`, `artifacts` and `docs`. It reads `GameFolder` from
  `local.props` or `GTABRIDGE_GAME_FOLDER`; `-Once`, `-NoLaunch`, `-NoRestart`, `-Smoke`, `-Project`
  and `-GameExe`.
- **`Settings.Reload<T>(T)` / `Reload<T>(T, id)`**: re-reads the JSON over an existing instance
  without restarting the game. It only applies the keys present (a deleted key keeps the last
  value) and returns `false` without touching the object if the file is missing or invalid.
  Documented in `docs/fachada-game.md`.
- **`VCTest`** debuts a sample setting (`VCTest.json`): it reads it on startup and **F2** calls
  `Settings.Reload`, printing the new values to the console. It serves as an end-to-end test of hot
  reload.

### Modder experience (Phase 8 · M2)

- **`[Id]` prefix in the log**: the SDK sets an ambient context per thread when constructing the
  plugin, in `OnTick`/`OnDraw`/`Shutdown` and around each `GameEvents` subscriber; every line and
  breadcrumb says which mod wrote it (`PluginInfo.Id` or the class name). It is queried with
  `Diagnostics.PluginContext`, without changing any signature.
- **`Diagnostics.Once(clave, nivel, mensaje)`**: writes the first occurrence and counts the
  following ones; `OnceCount`/`ResetOnce` query and reset the counter. An error per frame stops
  filling the log, and the crash's `context.txt` shows how many times it repeated.
- **Real shutdown of `IPlugin`**: `SetPluginEnabled` now really stops `OnTick`/`OnDraw`/
  `Shutdown` (before it only skipped the event handlers, because the lifecycle subscriber is
  `PluginsLoader`). It accepts the `Id`, the class name or the full name, case-insensitively.
  Dispatch only checks the gate when some plugin is disabled, so the normal frame takes no locks.
- **`VCTest`**: F3 disables/re-enables `VCTrainer` and `VCGameDemo` hot (events and `IPlugin`
  lifecycle) and F1 demonstrates `Once` (five calls, a single warning); its messages go through
  `Diagnostics` to be seen with the prefix.
- **Declared keys**: `PluginInfo.Hotkeys` documents each plugin's keys and the loader warns on
  startup if two declare the same one (the samples already declare duplicated `F6`/`F7`). It does
  not register or intercept anything: each plugin still checks its own keys.
- **Guided smoke**: `GTABRIDGE_SMOKE=guided` does not run the automatic battery; it prints the
  checklist and records `RestartGame`, `MissionStart/End`, cutscene and player-state transitions,
  `Wasted`/`Busted`, and the notice of each freshly written `GTAVCsf#.b`. **F7** shows the
  accumulated state and `Shutdown` writes the summary.

### GTABridge.Gameplay (special vehicles)

- **Batch V `Verified` in game (demo 0.5.3, 2026-12-03)**: `Rc`, `Heli`, `Boat`, `Plane` and `Tank`
  ran fully with **V** without an AV or exceptions (`gtasdk-2026-12-03_103126.log`): RC
  010C/0409/046E/04DB, helicopter 04A2/0564, boat 02D3/0323/02D4 with 30.5 m of travel and
  `z=6,0`, plane 04D2 and tank 0493. The user visually confirmed that the boat floats and sails, and
  that the helicopter, plane and tank look fine. §6.9.
- **`VCGameplayDemo` 0.5.3 · boat**: the water search used "`FindGroundZFor3DCoord` returns
  `false`", which is also true off the map or where collision is missing; the `speeder` ended up at
  `z=-79,9`. It now uses the game's real table (`CWaterLevel.GetWaterLevelNoWaves`), requires that
  there be no collision above the surface and creates it at `nivel + 0,5 m`. New
  `GTABridge/ViceCity/CWaterLevel.cs` with `GetWaterLevel` (0x5C2C80),
  `GetWaterLevelNoWaves` (0x5C2BE0) and `IsInWaterTable`, which validates the table rectangle before
  calling because original VC 1.0 does not check the indices. Documented in §5.26.
- **`VCGameplayDemo` 0.5.2 · V key**: acceptance batch of `Rc` (`GiveCar`, `GiveModel`,
  `GetCar`, `SetDetonate`, `SetDetonateOnContact`, `BlowUpBuggy`, `RemoveBuggy`), `Heli`
  (`GotoCoords`, `SetOrientation`, `ClearOrientation`, `SetStabiliser`, `FireHunterGun`,
  `MakeComeCrashingDown`), `Boat` (`Goto`, `Stop`, `SetCruiseSpeed`, `Anchor`), `Plane`
  (`GotoCoords`) and `Tank` (`SetDetonateCars`). Each command runs on a disposable vehicle and the
  `MissionScope` cleans cars and models; the RC block restores the player, the detonation flags and
  the wanted level in a `finally`.
- **`VCGameplayDemo` 0.5.2 · visibility of the special batch**: the `hunter` spawns 1.5 m off the
  ground and is given 7 s of rotor (04A2 does not move it until `m_aWheelSpeed[1] > 0.15`); the tank
  spawns in front and lasts 4 s; the plane is still `deaddodo` because in VC's `.ide` it is the only
  `plane` model (and `CPlane` ties it to `flight2.dat`; `04D2` runs but does not take over). The
  camera follows helicopter, boat, plane and tank with an explicit mode (18/22) and `SwitchJumpCut`
  (2), and is restored with `RestoreJumpCut`, also in the `finally`. Documented in §5.24 and §5.25.
- **`CPlane` initializes its path**: the native constructor leaves `m_nPlaneId` and `m_nCurPathNode`
  unwritten and `CPlane::ProcessControl` uses them as indices. The wrapper sets them to 0 and exposes
  `PlaneId`, `CurrentPathNode` and `IsTempPlane` (0x2A0/0x2A4/0x2B3), avoiding reading garbage from
  the pool when creating a `deaddodo` from script.
- **`Camera.PointAt` no longer uses `MODE_NONE` by default**: in VC, `MODE_NONE` resolves against
  the *previous* target, so asking for a car's camera while on foot gave `MODE_FOLLOWPED` over a
  vehicle and left the view fixed with a gray sky. `PointAt(Car)` uses `ModeCamOnAString` (18),
  `PointAt(Ped)`/`PointAtPlayer` use `ModeFollowPed` (4), the default switchstyle becomes
  `SwitchJumpCut` (2) and the constants `ModeFixed`, `ModeBehindBoat` and `SwitchSmooth` are
  exposed.
- **`Rc.GiveCar` requires `rcbandit` to be loaded.** Opcodes `010C`/`046E` do not request the model
  and the game can crash if it is missing; they now throw `GameplayException.ModelNotLoaded` with
  the same check as `Rc.GiveModel`. Documented in `docs/gameplay-implementacion.md` §5.23.
- **Water detection for the boat test**: the demo uses `CWorld::FindGroundZFor3DCoord`
  (no collision below = water) to find a sea point near the player, instead of depending on fixed
  coordinates.

### Fixed

- **`CPhone.PlayerIsClose` was `m_visibleToCam`.** The plugin-sdk header names byte 0x30 as
  `m_bPlayerIsClose`, but the binary (and VC's reverse-engineered code) uses it as
  `m_visibleToCam`: it is the flag that decides whether the cabin is processed.
  `CPhone.VisibleToCam` is added and `PlayerIsClose` remains as an obsolete alias.
- **The cabin ring is not a state, it is a phase of 1880 ms.** `Phone.TurnOn` only sets
  `m_nState = 9`; the sound fires on entering the odd half of the game clock. The
  `VCGameplayDemo` 0.4.6 demo aligns the power-on with the silent half and waits 4 s, and
  `Phone.TurnOn` documents the cadence. Before, with 1.2–3 s windows, the ring only sounded some
  of the time. **Confirmed in game:** 5 presses with the shake and the sound starting together.

- **`CallVirtualFunctionReadsTheRightSlot` test (intermittent AV in CI).** The delegate that
  provided the function pointer was a temporary from
  `Marshal.GetFunctionPointerForDelegate<AddDelegate>(Add)`: the GC could collect it before the
  indirect call and the thunk was left dangling. It is now stored in a variable and kept alive with
  `GC.KeepAlive` until after invoking it.
- **`Settings` read the JSON from `logs\`.** `PluginDirectory` used `Diagnostics.Directory`, which
  is the log folder (`<plugins>\logs`), not the plugins folder: with the default configuration no
  `MiMod.json` was found and everything stayed at the default values (it affected `VCGameDemo` and
  any mod with settings). Now the file is resolved next to the assembly that declares the settings
  class (`MiMod.net.dll` → `MiMod.json`), with a fallback to the SDK folder and to the log folder for
  assemblies compiled in memory. Two new tests cover `Get` and `Reload` on disk.
- **`dev.ps1` built with the game open and still relaunched.** `Deploy` failed when copying the
  `X.net.dll` locked by `gta-vc.exe`, and the build result was mixed with the `dotnet` output (a
  function that always emitted text was "truthy"). It now builds first without touching the game,
  closes `gta-vc.exe` just before copying, relaunches only if the deploy went well and brings the
  game back with the previous version if the deploy fails. With `-NoRestart`, Enter retries the
  deploy when the game is already closed.
- **Downloadable web API**: CI uploads `docs/web` as the `api-site` artifact while GitHub Pages is
  not available for the private repo.
- **`docs/depuracion.md`**: Visual Studio attach, breakpoints, native AV, breadcrumbs and minidump.

### Documentation and project (Phase 7)

- **`AGENTS.md` becomes an index** (~110 lines). The detail is spread across
  `docs/arquitectura.md` (map, build, conventions, phase status), `docs/cobertura-vc.md`
  (offsets and addresses per class) and `docs/gotchas.md` (the 14 rules and the confirmed traps).
- **New documentation**: `docs/compatibilidad.md` (build, OS, ASI, Windowed Mode, D3D8),
  `docs/ejemplos.md` (mods and tools, keys and status) and `docs/verificacion.md` (previously
  `FINAL.md`). The modernization plan moved to `docs/plan-modernizacion.md` (today `PLAN.md`).
- **Explicit scope**: GTA Vice City 1.0 EN only. GTA III, San Andreas and
  `IIIExample`/`SAExample` remain frozen; `VCVBExample` is marked as legacy. There is no
  `CONTRIBUTING.md`: the project is closed.
- **Automatic GitHub Pages** (`.github/workflows/pages.yml`): every push to `master` regenerates the
  API reference and publishes `docs/web`. It is left **ready but inactive** while the repo is
  private (Pages does not exist for private repos on the free plan); it activates when it is made
  public. `content/api-data.js` stops being committed (it is generated in CI and locally);
  `api.json` stays as a snapshot for the CI check.
- Cleanup: `FINAL.md` and the plan leave the root for `docs/`; the website document no longer
  mentions III/SA as pending.

### Performance (Phase 6)

- **Event dispatch without allocations.** `GameEvents.RaiseEvent` and
  `PluginEventsManager.SafeInvoke` called `Delegate.GetInvocationList()` on every event and every
  frame, which allocated a new `Delegate[]` per raise. Now the list is cached per subscription state
  (`Base/InvocationListCache.cs`, `[ThreadStatic]`, cap 128).
  - `GameEvents.RaiseEvent`: **0 B/event** with 3 subscribers (previously ~24 B).
  - `PluginEventsManager.SafeInvoke`: **0 B/invocation** (previously ~24-32 B).
  - `IsPluginEnabled`: fast path without a lock or `Type.FullName` when no plugins are disabled.
- **Native calls without a new delegate.** `Memory.CallFunction<T>` built a delegate with
  `Marshal.GetDelegateForFunctionPointer` on every use (~40 B per call, plus the marshalling stub).
  The drawing wrappers (`CFont.PrintString`, `CFont.GetStringWidth`, `CSprite2d.DrawRect`,
  `CPed.FindPlayerPed`…) did it on every frame. They are now cached by (type, address) in
  `Base/FunctionPointerCache.cs` (`[ThreadStatic]`, cap 256); `CallVirtualFunction` re-reads the
  vtable slot and caches by destination.
  - `Memory.CallFunction`: **0 B/call** (previously ~40 B).
- **`VCTrainer` HUD**: caches the option lines (12 strings), the state and the panel geometry;
  before it built ~14 strings and measured all texts with `GetStringWidth` on every frame. A stable
  frame with the HUD visible no longer generates strings.
- **In-game measurement**: `GTABridge.Smoke` reports `asignaciones en juego: N B en 120 frames (X
  B/frame)` measured with `GC.GetAllocatedBytesForCurrentThread()` over real frames, with all mods
  loaded. The `SMOKE OK`/`SMOKE FAIL` verdict is printed **after** the probe (before, it appeared
  first and the log ended up without the number if the game was closed upon seeing it).

### Changes

- **Hot `.cs` sources with modern C# (Roslyn).** `SourceCompiler` compiles with VS/MSBuild's
  Roslyn `csc.exe` or with the .NET SDK's `csc.dll` (`dotnet exec`), outside the game process, with
  `/langversion:latest`. If there is no toolchain, the Framework's `CSharpCodeProvider` (C# 5) is
  used and a warning is shown. `GTABRIDGE_CSC` lets you force a specific compiler. The compiler in
  use is written to the log on startup (`in-memory C# compiler: …`). Roslyn is not loaded inside
  `gta-vc.exe`: its dependencies would clash without binding redirects.
- **Game linked lists validated** (Phase 5.3): `Memory.IsValidPointer`,
  `Memory.TryReadPointer(addr, targetSize)` and the shared walker `Memory.WalkLinkedList` (stops on
  null, corrupt pointer, cycle and cap). `CPtrList.Nodes()`, `CEntryInfoList.Nodes()` and
  `CTheScripts.ActiveScripts()` use it; `CPtrNode`, `CEntryInfoNode`, `CRunningScript` and
  `CStreamingInfo` expose `IsValid` and safe `Next`/`Previous`.
- **Generator for `Generated/`** (`tools/Generator`) with a `--check` mode in CI.

## [1.2.0] — internal, before the rename

- **Opt-in** D3D8 overlay (`GTABRIDGE_D3D8_OVERLAY=1` or file `d3d8_overlay.on`), disabled by
  default because of its interaction with windowed mods.
- Hardening of the overlay `Reset` (state block released/recreated, device re-bind).
- `GTABridge.Tests` (xUnit, net48/x86) and `GTABridge.Smoke` in game; CI with a `-warnaserror`
  build, tests, API docs and packages.
- `GTABridge.VC` package + `dotnet new gtabridge-plugin` template.
