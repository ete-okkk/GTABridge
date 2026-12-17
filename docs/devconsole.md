# GTABridge DevConsole

**Version 0.4.0 (2026-12-17).** An external, interactive development terminal for a running
GTABridge session on GTA Vice City 1.0 EN. It is not a log tail: it observes live state,
inspects entities, records/replays sessions, exports timelines with artifact links, shows
read-only panels contributed by plugins and crash/screenshot artifacts, and executes validated
commands on the game thread while never making the game depend on it.

## Why external

`gta-vc.exe` is a 32-bit `net48` process with no binding redirects and already ships pinned
`System.Memory 4.5.4` / `System.Buffers` / `System.Collections.Immutable`. Terminal.Gui 2.6.0
is `net10.0`-only and would drag newer framework assemblies into the game. Therefore:

- `GTABridge.dll` stays `net48/x86`, C# 7.3, **zero new NuGet packages**, no changes to
  `SourceCompiler.References()` or hot `.cs` scripts.
- The viewer is `tools/DevConsole/GTABridge.DevConsole/GTABridge.DevConsole.exe`, `net10.0`
  x64, Terminal.Gui 2.6.0, published self-contained win-x64 (no runtime needed on the PC).
- The game side only enqueues bounded records and owns one background pipe writer thread.
  If the viewer is absent, slow or closes, the game keeps running and the plain log file is
  unchanged.

## Components

| Component | Path | Notes |
|---|---|---|
| Game host, protocol, queues | `GTABridge/Base/DevConsole*.cs` | Named-pipe server, ring, metrics, state collector, command/panel/artifact registries, builtins, launcher, autotest probe |
| Viewer Core | `tools/DevConsole/GTABridge.DevConsole.Core/` | Protocol parser/encoder, named-pipe client with reconnect, bounded history, filters, formatting, command catalog/parser/tracker, session archive/export, macros, metric sampler, pipe discovery/listing, artifact/crash scanner and path extractor |
| Viewer UI | `tools/DevConsole/GTABridge.DevConsole/` | Terminal.Gui 2.6.0 shell: Dashboard, Eventos, Plugins, Paneles, Artefactos, Entidades, Comandos, Inspector, Errores, Help, local commands |
| Viewer tests | `tools/DevConsole/GTABridge.DevConsole.Tests/` | xUnit tests for protocol golden lines, history/filters, command parser/catalog/completion, fake pipe client/reconnect/gaps/mismatch/unknown messages, recording/replay, export with artifact links, macros, metric sampler, pipe naming, panels, artifacts/crashes and path extraction |
| Packaging | `pack-console.ps1` | Self-contained win-x64 publish, PE/version/runtimeconfig checks, `artifacts/GTABridge.DevConsole-0.4.0.zip` |

## Environment switches (game side)

| Variable | Values / default | Effect |
|---|---|---|
| `GTABRIDGE_CONSOLE_HOST` | `auto` (default), `internal`, `external`, `off` | `auto`/`external` launch the viewer when the exe is found; `internal` starts the host (manual attach) without launching; `off` disables the host entirely. Existing internal ANSI console remains available (`GTABRIDGE_CONSOLE`, `GTABRIDGE_CONSOLE_STYLE`, `NO_COLOR` unchanged). |
| `GTABRIDGE_DEVCONSOLE_PATH` | exe path | Explicit viewer exe; missing path warns once and falls back. |
| `GTABRIDGE_DEVCONSOLE_STATE` | `0`/`false` disables | Disables periodic state snapshots (`stateHz` 0). |
| `GTABRIDGE_DEVCONSOLE_AUTOTEST` | `1` enables | In-game probe: waits for a running game, connects over the pipe, validates hello/replay, ping + 14 built-in commands (including unconfirmed mutation guards), state, metric, disconnect and reconnect; writes `[DevConsole] autotest PASS ...` to the plain log. Because the server serves one client at a time, a connected viewer must be closed for the probe to connect (or run with `internal` and no viewer). |

Viewer path resolution: `<plugins>\DevConsole\GTABridge.DevConsole.exe`, then
`<plugins parent>\DevConsole\GTABridge.DevConsole.exe`, then `<plugins parent>\GTABridge.DevConsole.exe`.

## Viewer CLI and storage

`GTABridge.DevConsole.exe [--pipe <name>] [--pid <pid>] [--list] [--record <archive>] [--replay <archive>] [--theme dark|light] [--ascii|--unicode] [--selftest] [--help] [--version]`

- Without `--pipe`/`--pid`/`--replay`, discovers a live `GTABridge.DevConsole.<pid>` pipe.
- `--list` prints every live local `GTABridge.DevConsole.<pid>` session (pid, pipe, process
  name) and exits; use `--pid <pid>` or `--pipe <name>` to choose between several game
  instances. Without flags the newest live pipe is used.
- `--record <archive>` writes every raw NDJSON wire line received from the game (hello, log,
  event, state, metric, commandResult, pong) to the file while the viewer runs. `--record` and
  `--replay` cannot be combined.
- `--replay <archive>` opens a recorded session offline in read-only mode (`REPLAY` in the
  header/footer; commands are rejected and never sent anywhere).
- `--selftest` cycles all eight sections, sends `ping`, exports the timeline to a temporary
  HTML (verified and removed) and logs `viewer selftest PASS ...` with
  mode/events/state/panels/export/ping.
- Settings: `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` (`theme`, `unicode`); CLI wins.
- Macros: `%LOCALAPPDATA%\GTABridge\DevConsole\macros.json` (`version`, `macros` map).
- Default exports: `%LOCALAPPDATA%\GTABridge\DevConsole\exports\devconsole-<session>-<stamp>.html|txt`.
- Viewer diagnostics: `%LOCALAPPDATA%\GTABridge\DevConsole\viewer.log`.
- Install layout: `<game>\GTABridge\DevConsole\` (self-contained). The loader only scans top-level
  `*.net.dll`, so the folder is inert until launched.

## UI

- Header: viewer version, SDK version, game version, pid, game state, uptime, FPS, connection
  (`CONECTADO`/`REPLAY`/`DESCONECTADO`).
- Sidebar: Dashboard, Eventos, Plugins, Paneles, Artefactos, Entidades, Comandos, Inspector, Errores.
- Footer: connection/session status (`REC <lines>` while recording), pending mutation
  confirmation, key hints.
- Dashboard: session/pipe/replay source, game/player/world/mission state, event counters and
  24 s activity sparkline (Unicode or ASCII with `--ascii`), last error, plugins, metrics with
  per-metric sparklines, viewer warnings.
- Eventos: live feed (server ring replay + live logs/domain events), filters by level/plugin/
  text, follow/pause, detail pane with seq/level/source/time/repeat/payload, bounded 10,000
  entry history; `clear` clears only the viewer view.
- Plugins: loaded plugins with events/errors/metric counts, detail pane with plugin commands,
  metrics (+ sparklines) and recent errors.
- Paneles: read-only panels contributed by plugins (`DevConsole.RegisterPanel`), list with
  title/line count and a detail pane with the current lines; empty state explains the API.
- Artefactos: crash folders found under `<logs>\crash-*` (with their files) and artifact links
  published by plugins (`DevConsole.PublishArtifact`: screenshots, files). Detail shows
  kind/id/path/exists/size/modified; `Enter` or `Ctrl+O` opens allow-listed folders/files with
  the system shell (never executables/scripts). Selecting a timeline log/event also shows
  existing local file links in its detail pane and `Ctrl+O` opens the first one.
- Entidades: read-only inspector via `inspect player|nearest ped|car|object|<kind> <handle>`.
- Comandos: REPL with history (â†‘/â†“), `Tab` completion from builtins + `state.commands` + macro
  names, local commands, validation, async results with 5 s timeout, non-modal confirmation on
  `F8`/`Esc` for mutations, command palette via `Ctrl+K`, quick HTML export via `Ctrl+E`.
- Inspector: session/hello/state/selected event, automatic `env` + `hooks` request when live,
  input for read-only commands (`env`, `hooks`, `metrics`, `snapshot [ruta]`); mutations and
  replay commands are rejected.
- Help overlay: `F1`.
- Themes: dark (default) and light; all roles set through `ConsoleTheme` schemes.
- Works from 80x24; tiny/unknown widths are clipped safely by Terminal.Gui, text is fitted to
  the driver's columns and nothing throws on resize.

## Session tools (0.2.0)

### Recording and replay

- `SessionRecorder` (Core `Session/SessionArchive.cs`) appends raw NDJSON lines to an archive,
  thread-safely, with a line counter and clear I/O error capture (recording failures become a
  viewer warning; the live viewer keeps working).
- `SessionArchive.ReplayFile` feeds a recorded archive through the same parser and message
  types as the live pipe. Malformed/unknown archive lines are counted and reported as warnings;
  a missing archive fails with a clear CLI error. `SessionModel.OpenReplay` uses this path and
  exposes `IsReplay`/`ReplayResult`; `TrySendCommand` refuses commands while replaying.
- `DevConsoleClient.WireLine` emits every non-empty line read from the host, so the recording
  is the actual wire transcript (including the hello line and command results).

### Export

- `SessionExport.WriteHtml`/`WriteText` render the current timeline (hello, state, metrics,
  counts, warnings and bounded history entries) to a self-contained UTF-8 file. HTML uses
  inline dark CSS, summary cards and a timeline table; every game/plugin value is HTML-escaped
  (`SessionExport.EscapeHtml`) and no remote resource is referenced. Text is plain and
  readable in any editor.
- Viewer-local command `export [html|text] [ruta]`: defaults to HTML in `exports\`; `export
  text` selects `.txt`; `export <ruta>.txt` infers text; `Ctrl+E` exports HTML to the default
  name. It never sends anything to the game.

### Command macros / favorites

- `CommandMacroStore` persists named command lines in `macros.json` (max 100 macros, names
  `[A-Za-z0-9_.-]{1,32}`, command line max 8,000 chars, single line, no nested `@`/`macro`
  definition). It round-trips JSON safely and ignores corrupt files.
- In Comandos:
  - `macro <nombre> = <comando...>` saves a macro (`macro` or `macros` lists them);
  - `unmacro <nombre>` removes one;
  - `run <nombre>` or `@<nombre>` expands it with the usual parser, validation and `F8`
    confirmation; macro chains are limited to depth 4.
  - `Tab` completes macro names after `run`/`unmacro`.
- Macros can wrap read-only commands, plugin commands, mutations (confirm with `F8`) and
  local commands such as `export`.

### Metric sparklines

- `MetricSampler` keeps the last 60 numeric samples per `scope/key` (non-numeric metrics still
  update the latest value table but produce no sparkline). Dashboard and Plugins render the
  sparkline next to the latest value in Unicode or ASCII.

### Plugin panels and multiple instances (0.3.0)

- **Plugin panels:** `DevConsole.RegisterPanel(scope, name, title, Func<string> content)`
  (or the no-scope overload) adds a read-only panel. Call it once, normally in the plugin
  constructor (`PluginInit` is the `VCPlugin` base hook, not a per-plugin static hook). The
  renderer runs on the game thread during the ~4 Hz state snapshot; keep it cheap and
  non-blocking, return `\n`-separated lines. The registry caps panels at 16, lines at 40 and
  line length at 200 characters, silently rejects duplicates/invalid names with a warning and
  turns a throwing renderer into `panel error: ...` instead of disturbing the game.
- **Wire:** `state` gains an optional `panels` array
  (`[{"id":"scope.name","title":"...","lines":["..."]}]`). It is additive in protocol 1:
  older viewers ignore it and new viewers default to an empty list when absent.
- **Multiple local game instances:** each game host owns `\\.\pipe\GTABridge.DevConsole.<pid>`;
  `--list` enumerates the live pipes (pid/name/process) and `--pid` / `--pipe` attach to a
  specific instance. `PipeDiscovery` and the client now both keep the full protocol name
  (fixed in 0.3.0). Remote attach across machines is still not implemented (it needs an
  authenticated transport design).

### Artifact links (0.4.0)

- **Plugin artifacts:** `DevConsole.PublishArtifact(scope, name, kind, label, absolutePath)`
  (or no-scope overload) publishes a screenshot/file link. The same `scope.name` replaces the
  previous path (latest screenshot wins), max 32 entries; kind is `[A-Za-z0-9_-]{1,24}`
  (for example `screenshot`, `crash`, `file`), label defaults to the name, path must be an
  absolute single line of at most 512 characters. The state snapshot carries an optional
  `artifacts` array (`id`, `kind`, `label`, `path`), additive in protocol 1.
- **Crash artifacts:** the host adds optional `logDir` to `hello` (the folder of
  `Diagnostics.LogFile`). The viewer scans `<logDir>\crash-*` (up to 32 newest folders) and
  lists each folder with its files (`dump.dmp`, `context.txt`, `session.log`, ...). In replay
  mode the recorded `logDir` is used, so crash folders still appear while they exist on disk.
- **Safe opening:** only directories and files with allow-listed extensions are opened by the
  viewer (`png/jpg/jpeg/bmp/gif/webp`, `log/txt/dmp/json/html/htm/md/xml/csv/zip`,
  `DevConsole.exe --version`); `.exe`, `.bat`, `.cmd`, `.ps1` and others are rejected locally
  with a clear status/error. The SDK never opens or reads published paths.
- **Timeline links:** Eventos/Errores detail extracts existing absolute paths with those
  extensions from the selected entry and offers `Ctrl+O` to open the first; the Artefactos
  section lists crashes plus plugin artifacts. Local commands `artifacts` (list with indices)
  and `open [indice|ruta]` work from Comandos. Exports include an `Artefactos` section with
  HTML `file:///` links and relative crash file names (text lists paths and files).

### Not included yet

`eval`/C# snippet execution is intentionally **not** implemented: it needs an explicit
sandbox/opt-in design and security review (the backlog keeps it separate). Remote attach
across machines (authenticated transport) is also still backlog; local crash/screenshot
artifact links are implemented in 0.4.0 above.

## Protocol (version 1)

One UTF-8 JSON object per line, `\n` terminated, max line 1 MiB (malformed/oversized line
closes only that client; unknown types are ignored with a one-time warning and never crash).

Game -> viewer:

- `hello`: `{"type":"hello","protocol":1,"sessionId":"...","pid":1234,"sdkVersion":"1.6.0","gameVersion":"VC 1.0 EN","startedUtc":"...","capabilities":["log","state","event","metric","command"],"stateHz":4,"ringCapacity":512,"logDir":"C:\\game\\GTABridge\\logs"}` (`logDir` optional/additive)
- `log`: `type`, `seq`, `time`, `level` (`Trace|Debug|Info|Warn|Error`), `source`, `message`, optional `repeat` (coalesced duplicates).
- `event`: `seq`, `kind`, `source`, `payload` (object or null). Domain events: `newGame`, `load`, `missionStart`, `missionEnd`, `wasted`, `busted`, `sessionEnd`, `pluginLoaded`, `logsDropped` (with dropped counters).
- `state` (~4 Hz on the game thread): `seq`, `uptimeMs`, `gameState`, `fps`, `frameMs`, `player` (health/armour/money/wanted/weapon/inCar/vehicle or null), `world` (zone/weather/gameTimeMs or null), `mission` (active/name or null), `plugins` (`id/events/errors`), `pluginsSummary`, `commands` (`name/summary/mutation` including plugin commands), `panels` (`id/title/lines` contributed by plugins), `artifacts` (`id/kind/label/path` published by plugins).
- `metric`: `seq`, `scope`, `key`, `value`, `unit`, `tags`, `updatedUtc` (latest value per key; max 512 keys).
- `commandResult`: `id`, `ok`, `lines[]`, `error`, `durationMs`.
- `pong`: `id`.

Viewer -> game:

- `command`: `{"type":"command","id":"c7","name":"inspect","args":["ped","77"],"confirmed":true}` (`confirmed` optional, required by mutation commands).
- `ping`: `{"type":"ping","id":"p1"}`.

On connect the host sends `hello` and replays the last `ringCapacity` log/event items. Wire
`seq` is assigned monotonically when messages are written; the client reports gaps (dropped
ring entries) in the footer/dashboard.

**Pipe name:** the host consumes `\\.\pipe\GTABridge.DevConsole.<pid>` as the short name
`GTABridge.DevConsole.<pid>` (only the `\\.\pipe\` prefix is stripped). 0.2.0 fixes a 0.1.0
normalization bug that left only the pid as the pipe name and broke manual `--pid`/`--pipe`
attachment and pipe discovery (`HostNormalizesWindowsPipePathWithoutLosingProtocolPrefix`).

## Queues and threading rules

- `DevConsoleQueue`: lock-guarded bounded ring (default 2,048 entries, replay 512). `TryEnqueueLog` never blocks. Repeated identical pending lines coalesce (`repeat`). Overflow evicts the oldest `Trace`/`Debug` first, counts dropped lines and emits one `logsDropped` event when room exists; `Warn`/`Error` are not silently lost beyond the ring bound (the file log is the durable record).
- State snapshots coalesce to the latest; dirty metrics coalesce per key (latest wins).
- One background thread `GTABridge.DevConsole.Pipe` owns the pipe server, JSON writing and short write timeouts (100 ms); a slow/dead client is disconnected. A short-lived reader thread per client reads/parses lines and enqueues commands/pongs. One client is served at a time.
- The game thread (`GameEvents.GameProcess` -> `DevConsoleRuntime`) only measures frame time, collects the O(1) state snapshot at 4 Hz (only when Vice City process is recognised; all reads guarded/try-catch) and drains at most one command per tick with a 5 s timeout budget. Timeout results are logged (`command '<name>' timed out before execution ...`).
- Every command handler is wrapped in `try/catch` (`GameplayException`/validation errors become `ok:false` lines) and runs on the game thread. `Game.IsPlaying` and pointer guards protect native calls.
- Shutdown happens on process exit (`ProcessExit`/`DomainUnload`); the host deliberately stays alive across `CGame::Shutdown` when returning to the menu so the viewer keeps working for the next game/save. Host lifecycle logs `[DevConsole] host started`, `viewer connected`, `viewer disconnected`, `autotest PASS/FAIL`.

## Built-in and local commands

| Command | Behaviour |
|---|---|
| `help [comando]` | Lists registered commands (SDK + plugins + local) or one command |
| `ping` | Replies `pong`; verifies the game thread drains commands |
| `plugins [info <id>]` | Lists loaded plugins or shows class/version/description/hotkeys/commands/metrics |
| `player` | Health, armour, money, wanted, weapon, position, heading, zone, skin, vehicle, mission |
| `inspect player` / `inspect nearest ped|car|object` / `inspect ped|car|object <handle>` | Read-only entity detail (model, position, health/flags) |
| `tp <x> <y> <z>` *(mutation)* | `Player.SetPosition` with finite-number validation and `confirmed=true` requirement |
| `spawn <model> [x y z]` *(mutation)* | Resolves model, requests if not loaded, creates via `Game.SpawnVehicle` or `Car.Create`; `confirmed=true` requirement |
| `hooks` | Table of GameEvents specs with address + byte verification |
| `env` | SDK/game versions, executable/path/checksum, log path/level, GTABRIDGE_* switches, pipe, CLR, pid |
| `log tail [n]` | Last n (1..200, default 20) lines of the plain file log, shared read |
| `metrics` | Latest values published via `DevConsole.PublishMetric` |
| `snapshot [ruta]` | Writes a plain-text snapshot (env/state/metrics/recent ring) to the log directory or given path |
| `clear` *(local)* | Clears the Eventos view (never touches the game log) |
| `export [html|text] [ruta]` *(local)* | Writes the session timeline to a standalone file |
| `macro <nombre> = <comando...>` / `macros` *(local)* | Saves/list persistent command macros |
| `unmacro <nombre>` / `run <nombre>` / `@<nombre>` *(local)* | Removes/executes persistent command macros |
| `artifacts` *(local)* | Lists crash folders and plugin-published artifacts with indices |
| `open [indice|ruta]` *(local)* | Opens an allow-listed artifact/folder with the system shell |

Plugin API (public, BCL-only, C# 7.3): `DevConsole.PublishMetric(key, double|string|bool, unit?)`,
`DevConsole.RegisterCommand(scope, name, summary, Func<string[], string>)`,
`DevConsole.RegisterCommand(name, summary, handler)`, `DevConsole.RegisterPanel(scope, name, title, Func<string>)`,
`DevConsole.RegisterPanel(name, title, content)`, `DevConsole.PublishArtifact(scope, name, kind, label, absolutePath)`,
`DevConsole.PublishArtifact(name, kind, label, absolutePath)`, `DevConsole.Event(kind, payloadJson?)`,
`DevConsole.PipeName` (full `\\.\pipe\GTABridge.DevConsole.<pid>` path). Register commands and
panels in the plugin constructor (after the loader constructs it); a static `PluginInit` in a
plugin class is not called (the one-time hook is `VCPlugin.PluginInit` on the base class).

## Verification evidence (2026-12-17)

- Unit: 422 SDK tests green (16 `DevConsoleTests`: golden NDJSON, parser limits, queue
  coalescing/drop/summary, metrics/state, registry/builtins, pipe name normalization, panel
  registry/snapshot/encoding guards, artifact registry/latest-wins/absolute-path/state `logDir`
  checks, fake pipe end-to-end + reconnect, non-blocking enqueue, timeout conversion,
  plain-log mirror, internal/off modes); 19 DevConsole Core tests green (protocol
  parse/encode, `logDir`/state panels/artifacts, history ring/filters/sparkline, command
  parser/catalog/completion/tracker, fake pipe connect/reconnect/gap/mismatch/unknown warning,
  pipe naming, recorder/replay warnings, export HTML escaping/text including panels and
  artifact `file:///` links, macro store validation/round-trip, metric sampler, crash scanner,
  allow-listed open extensions and path extraction); 181 Studio tests green (including 9
  `DevConsoleLauncherTests`). Release builds `-warnaserror` clean for SDK, viewer and Studio;
  `tools/Generator --check` up to date.
- In-game artifact links + plugin panel + live record + replay (`GTABRIDGE_CONSOLE_HOST=internal`,
  `gtabridge-2026-12-17_085952.log`; temporary `DevConsoleArtifactProbe.cs` publishing
  `artifactprobe.shot`/`artifactprobe.status` and a temporary `logs\crash-20261217-000001/`
  folder, both removed after the test):
  `08:59:52.955 INFO  [DevConsole] host started pipe=GTABridge.DevConsole.11568 mode=internal viewer=manual`;
  `08:59:53.865 INFO  [GTABridge] ... | hooks: 11 | plugins: 1`;
  `08:59:53.880 INFO  [plugins] DevConsoleArtifactProbe [ArtifactProbe 1.0.0]`;
  `09:00:11.769 INFO  [DevConsole] viewer connected`; `09:00:23.130 INFO  [DevConsole] viewer disconnected`.
  Viewer log:
  `2026-12-17 09:00:11.749 starting viewer 0.4.0 pipe=GTABridge.DevConsole.11568 record=...devconsole-session-0.4.0-artifacts.ndjson ... selftest=1`;
  `2026-12-17 09:00:23.067 viewer selftest PASS sections=9 unicode=True theme=dark mode=live events=11 state=Running panels=1 artifacts=11 export=ok ping=ok`;
  `2026-12-17 09:00:23.832 starting viewer 0.4.0 replay=...devconsole-session-0.4.0-artifacts.ndjson ... selftest=1`;
  `2026-12-17 09:00:35.104 viewer selftest PASS sections=9 unicode=True theme=dark mode=replay events=11 state=Running panels=1 artifacts=11 export=ok ping=none`.
  Archive: 58 NDJSON lines, 81,368 bytes; `hello.logDir` =
  `C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\logs`; panel payload
  `[{"id":"artifactprobe.status","title":"Artifact Probe","lines":["artifacts probe ok","linea 2"]}]`;
  artifact payload
  `[{"id":"artifactprobe.shot","kind":"screenshot","label":"Captura <playa>","path":"C:\\Users\\ete\\AppData\\Local\\Temp\\opencode\\artifact-shot.png"}]`.
  `artifacts=11` = 10 crash folders present during the test (9 historical + 1 temporary) plus
  the plugin screenshot; after cleanup the temporary crash folder and probe are gone and the
  plugins folder has no `*.cs` / `*.net.dll` (9 historical crash folders remain in game logs).
- Earlier evidence remains: `gtabridge-2026-12-16_234224.log` (plugin panels + `--list` pid
  12804, live/replay `panels=1`), `gtabridge-2026-12-16_230701.log` (record/replay/export),
  `gtabridge-2026-12-16_222635.log` (autotest PASS commands=14, live Dashboard) and
  `logs/devconsole-selftest.txt`.
- Packaging: `artifacts/GTABridge.DevConsole-0.4.0.zip` (35.9 MB, PE x64, `FileVersion
  0.4.0.0`, self-contained runtimeconfig, SHA-256
  `F41BF2FF88EBA84505C6BE5F9AA96940E3163F3948572763015592F459FF00B6`); Studio
  `artifacts/GTABridge.Studio-0.4.2.zip` (SHA-256
  `CD32DB3DC16D78088655366BB23237A05315162F7F72BB1C1A94C2053EEA1A23`).

## Troubleshooting

- **A plugin panel does not appear**: register it in the plugin constructor with
  `DevConsole.RegisterPanel(scope, name, title, () => "line 1\nline 2")` (not a static
  `PluginInit` inside the plugin class), make sure the plugin loaded (`plugins`), and wait one
  state snapshot (~250 ms). A throwing renderer shows `panel error: ...` instead of crashing.
- **No artifacts appear**: crashes are scanned from `hello.logDir` (`<logs>\crash-*`); a
  plugin screenshot/file appears only after `DevConsole.PublishArtifact(...)` with an absolute
  path and the next state snapshot (~250 ms). `artifacts` lists them with indices; `open <indice|ruta>`
  refuses `.exe`/`.bat`/`.cmd`/`.ps1` and other non-allow-listed extensions by design.
- **Several game instances**: run `GTABridge.DevConsole.exe --list` and attach with `--pid <pid>`
  or `--pipe GTABridge.DevConsole.<pid>`. Without flags the newest live pipe is used.
- **Viewer says DESCONECTADO/CONECTANDO**: check the game is running with the DevConsole host (`GTABRIDGE_CONSOLE_HOST` not `off`), the viewer matches the game's pid (`--pid`/`--pipe`), and the log contains `[DevConsole] host started pipe=GTABridge.DevConsole.<pid>`. The current host keeps the full protocol prefix; if you use an older `GTABridge.dll` with 0.3.0, update the SDK runtime too.
- **Auto-launch does not open a window**: ensure `<game>\GTABridge\DevConsole\GTABridge.DevConsole.exe` exists or set `GTABRIDGE_DEVCONSOLE_PATH`; the launch failure is logged once and the internal console fallback remains.
- **Commands say "not connected" or "replay is read-only"**: the pipe client is reconnecting, or the viewer is in `--replay` mode (commands are disabled by design). Wait for `CONECTADO` in the header; in replay open a live session instead.
- **Viewer opens with light/ASCII unexpectedly**: delete `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` or pass `--theme dark --unicode`.
- **A macro is missing or wrong**: check `%LOCALAPPDATA%\GTABridge\DevConsole\macros.json` or run `macros`; a corrupt file is ignored safely (the viewer opens with no macros).
- **Replay says "session archive not found"**: pass an existing archive path to `--replay`; the error is printed before the UI starts (exit code 2).
- **Autotest never passes while the viewer is open**: the host serves one client at a time; close the viewer or run the autotest without auto-launch (`GTABRIDGE_CONSOLE_HOST=internal`).
- **Protocol mismatch**: viewer and `GTABridge.dll` must both speak protocol 1 (`hello` reports it).
