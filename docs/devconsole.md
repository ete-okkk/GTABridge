# GTABridge DevConsole

**Version 0.1.0 (2026-12-16).** An external, interactive development terminal for a running
GTABridge session on GTA Vice City 1.0 EN. It is not a log tail: it observes live state,
inspects entities and executes validated commands on the game thread while never making the
game depend on it.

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
| Game host, protocol, queues | `GTABridge/Base/DevConsole*.cs` | Named-pipe server, ring, metrics, state collector, command registry, builtins, launcher, autotest probe |
| Viewer Core | `tools/DevConsole/GTABridge.DevConsole.Core/` | Protocol parser/encoder, named-pipe client with reconnect, bounded history, filters, formatting, command catalog/parser/tracker, pipe discovery |
| Viewer UI | `tools/DevConsole/GTABridge.DevConsole/` | Terminal.Gui 2.6.0 shell: Dashboard, Eventos, Plugins, Entidades, Comandos, Inspector, Errores, Help |
| Viewer tests | `tools/DevConsole/GTABridge.DevConsole.Tests/` | xUnit tests for protocol golden lines, history/filters, command parser/catalog/completion, fake pipe client/reconnect/gaps/mismatch/unknown messages |
| Packaging | `pack-console.ps1` | Self-contained win-x64 publish, PE/version/runtimeconfig checks, `artifacts/GTABridge.DevConsole-0.1.0.zip` |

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

`GTABridge.DevConsole.exe [--pipe <name>] [--pid <pid>] [--theme dark|light] [--ascii|--unicode] [--selftest] [--help] [--version]`

- Without `--pipe`/`--pid`, discovers a live `GTABridge.DevConsole.<pid>` pipe.
- Settings: `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` (`theme`, `unicode`); CLI wins.
- Viewer diagnostics: `%LOCALAPPDATA%\GTABridge\DevConsole\viewer.log`.
- Install layout: `<game>\GTABridge\DevConsole\` (self-contained). The loader only scans top-level
  `*.net.dll`, so the folder is inert until launched.

## UI

- Header: viewer version, SDK version, game version, pid, game state, uptime, FPS, connection.
- Sidebar: Dashboard, Eventos, Plugins, Entidades, Comandos, Inspector, Errores.
- Footer: connection/session status, pending mutation confirmation, key hints.
- Dashboard: session/pipe/hello capabilities, game/player/world/mission state, event counters
  and 24 s activity sparkline (Unicode or ASCII with `--ascii`), last error, plugins, metrics,
  viewer warnings.
- Eventos: live feed (server ring replay + live logs/domain events), filters by level/plugin/
  text, follow/pause, detail pane with seq/level/source/time/repeat/payload, bounded 10,000
  entry history; `clear` clears only the viewer view.
- Plugins: loaded plugins with events/errors/metric counts, detail pane with plugin commands,
  metrics and recent errors.
- Entidades: read-only inspector via `inspect player|nearest ped|car|object|<kind> <handle>`.
- Comandos: REPL with history (↑↓), `Tab` completion from builtins + `state.commands`,
  local `help`/`clear`, validation, async results with 5 s timeout, non-modal confirmation on
  `F8`/`Esc` for mutations, command palette via `Ctrl+K`.
- Inspector: session/hello/state/selected event, automatic `env` + `hooks` request, input for
  read-only commands (`env`, `hooks`, `metrics`, `snapshot [ruta]`); mutations rejected here.
- Help overlay: `F1`.
- Themes: dark (default) and light; all roles set through `ConsoleTheme` schemes.
- Works from 80x24; tiny/unknown widths are clipped safely by Terminal.Gui, text is fitted to
  the driver's columns and nothing throws on resize.

## Protocol (version 1)

One UTF-8 JSON object per line, `\n` terminated, max line 1 MiB (malformed/oversized line
closes only that client; unknown types are ignored with a one-time warning and never crash).

Game -> viewer:

- `hello`: `{"type":"hello","protocol":1,"sessionId":"...","pid":1234,"sdkVersion":"1.6.0","gameVersion":"VC 1.0 EN","startedUtc":"...","capabilities":["log","state","event","metric","command"],"stateHz":4,"ringCapacity":512}`
- `log`: `type`, `seq`, `time`, `level` (`Trace|Debug|Info|Warn|Error`), `source`, `message`, optional `repeat` (coalesced duplicates).
- `event`: `seq`, `kind`, `source`, `payload` (object or null). Domain events: `newGame`, `load`, `missionStart`, `missionEnd`, `wasted`, `busted`, `sessionEnd`, `pluginLoaded`, `logsDropped` (with dropped counters).
- `state` (~4 Hz on the game thread): `seq`, `uptimeMs`, `gameState`, `fps`, `frameMs`, `player` (health/armour/money/wanted/weapon/inCar/vehicle or null), `world` (zone/weather/gameTimeMs or null), `mission` (active/name or null), `plugins` (`id/events/errors`), `pluginsSummary`, `commands` (`name/summary/mutation` including plugin commands).
- `metric`: `seq`, `scope`, `key`, `value`, `unit`, `tags`, `updatedUtc` (latest value per key; max 512 keys).
- `commandResult`: `id`, `ok`, `lines[]`, `error`, `durationMs`.
- `pong`: `id`.

Viewer -> game:

- `command`: `{"type":"command","id":"c7","name":"inspect","args":["ped","77"],"confirmed":true}` (`confirmed` optional, required by mutation commands).
- `ping`: `{"type":"ping","id":"p1"}`.

On connect the host sends `hello` and replays the last `ringCapacity` log/event items. Wire
`seq` is assigned monotonically when messages are written; the client reports gaps (dropped
ring entries) in the footer/dashboard.

## Queues and threading rules

- `DevConsoleQueue`: lock-guarded bounded ring (default 2,048 entries, replay 512). `TryEnqueueLog` never blocks. Repeated identical pending lines coalesce (`repeat`). Overflow evicts the oldest `Trace`/`Debug` first, counts dropped lines and emits one `logsDropped` event when room exists; `Warn`/`Error` are not silently lost beyond the ring bound (the file log is the durable record).
- State snapshots coalesce to the latest; dirty metrics coalesce per key (latest wins).
- One background thread `GTABridge.DevConsole.Pipe` owns the pipe server, JSON writing and short write timeouts (100 ms); a slow/dead client is disconnected. A short-lived reader thread per client reads/parses lines and enqueues commands/pongs. One client is served at a time.
- The game thread (`GameEvents.GameProcess` -> `DevConsoleRuntime`) only measures frame time, collects the O(1) state snapshot at 4 Hz (only when Vice City process is recognised; all reads guarded/try-catch) and drains at most one command per tick with a 5 s timeout budget.
- Every command handler is wrapped in `try/catch` (`GameplayException`/validation errors become `ok:false` lines) and runs on the game thread. `Game.IsPlaying` and pointer guards protect native calls.
- Shutdown happens on process exit (`ProcessExit`/`DomainUnload`); the host deliberately stays alive across `CGame::Shutdown` when returning to the menu so the viewer keeps working for the next game/save. Host lifecycle logs `[DevConsole] host started`, `viewer connected`, `viewer disconnected`, `autotest PASS/FAIL`.

## Built-in commands

| Command | Behaviour |
|---|---|
| `help [comando]` | Lists registered commands (SDK + plugins) or one command |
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
| `clear` | Viewer-local: clears the Eventos view (never touches the game log) |

Plugin API (public, BCL-only, C# 7.3): `DevConsole.PublishMetric(key, double|string|bool, unit?)`,
`DevConsole.RegisterCommand(scope, name, summary, Func<string[], string>)`,
`DevConsole.RegisterCommand(name, summary, handler)`, `DevConsole.Event(kind, payloadJson?)`,
`DevConsole.PipeName`.

## Verification evidence (2026-12-16)

- Unit: 419 SDK tests green (including 13 `DevConsoleTests`: golden NDJSON, parser limits, queue coalescing/drop/summary, metrics/state, registry/builtins, fake pipe end-to-end + reconnect, non-blocking enqueue, timeout conversion, plain-log mirror, internal/off modes); 12 DevConsole Core tests green (protocol parse/encode, history ring/filters/sparkline, command parser/catalog/completion/tracker, fake pipe connect/reconnect/gap/mismatch/unknown warning). SDK build Release `-warnaserror` and UI build `-warnaserror` clean; `tools/Generator --check` up to date.
- In-game Phase 1/4 probe (`GTABRIDGE_CONSOLE_HOST=internal`, `GTABRIDGE_DEVCONSOLE_AUTOTEST=1`, `gtabridge-2026-12-16_222635.log`):
  `22:28:02.603 INFO [DevConsole] autotest PASS protocol=1 client=first hello+command+state+metric(no) commands=14 client=reconnect hello+command+state+metric(yes)`;
  snapshot written `logs/devconsole-selftest.txt`; no AV.
- In-game Phase 2/3 viewer (`GTABRIDGE_CONSOLE_HOST=auto`, `gtabridge-2026-12-16_222635.log`):
  `22:26:36.145 INFO [DevConsole] host started pipe=12176 mode=auto viewer=launched (C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\DevConsole\GTABridge.DevConsole.exe)`;
  `22:26:37.491 INFO [DevConsole] viewer connected`; Terminal.Gui Dashboard showed `SDK 1.6.0 · VC 1.0 EN · pid 12176 · RUNNING · FPS 29.6 · CONECTADO`, live player `vida 100 · dinero $0 · wanted 0 · arma Unarmed`, zone `STREET3`, weather `ExtraSunny`.
- Viewer self-test against a mock pipe (dark/light, Unicode/ASCII): `viewer selftest PASS sections=7 unicode=True theme=dark ping=ok`; exits code 0.
- Packaging: `pack-console.ps1` produced `artifacts/GTABridge.DevConsole-0.1.0.zip` (35.9 MB, PE x64, `FileVersion 0.1.0.0`, self-contained `includedFrameworks`, SHA-256 `C794969425E9010B93A1D18A2D45B53E10E1E59AD52CC1B9A61035BB10227817`).

## Troubleshooting

- **Viewer says DESCONECTADO/CONECTANDO**: check the game is running with the DevConsole host (`GTABRIDGE_CONSOLE_HOST` not `off`), the viewer matches the game's pid (`--pid`/`--pipe`), and the log contains `[DevConsole] host started pipe=<pid>`.
- **Auto-launch does not open a window**: ensure `<game>\GTABridge\DevConsole\GTABridge.DevConsole.exe` exists or set `GTABRIDGE_DEVCONSOLE_PATH`; the launch failure is logged once and the internal console fallback remains.
- **Commands say "not connected"**: the pipe client is reconnecting; commands are only sent while connected. Wait for `CONECTADO` in the header.
- **Viewer opens with light/ASCII unexpectedly**: delete `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` or pass `--theme dark --unicode`.
- **Autotest never passes while the viewer is open**: the host serves one client at a time; close the viewer or run the autotest without auto-launch (`GTABRIDGE_CONSOLE_HOST=internal`).
- **Protocol mismatch**: viewer and `GTABridge.dll` must both speak protocol 1 (`hello` reports it).
