# GTABridge DevConsole

**Version 0.7.0 (2026-12-17).** An external, interactive development terminal for a running
GTABridge session on GTA Vice City 1.0 EN. It is not a log tail: it observes live state,
inspects entities, records/replays sessions, exports timelines with artifact links, shows
read-only panels contributed by plugins and crash/screenshot artifacts, executes validated
commands on the game thread, offers an explicit **opt-in** single-expression C# `eval`
(disabled by default, arbitrary code with game privileges), and since 0.6.0 can attach across
machines over an authenticated TLS transport (opt-in listener, ephemeral pinned certificate,
shared token and a host-enforced command policy); 0.6.1 fixes keyboard input in **Comandos**
(selecting the section focuses the command field; Terminal.Gui v2 required focusable containers);
0.7.0 renders rich Spectre.Console output (Dashboard, Help overlay, command output and CLI
`--help`/`--list`) and adds a live autocomplete suggestion list in Comandos. The game never
depends on it.

## Why external

`gta-vc.exe` is a 32-bit `net48` process with no binding redirects and already ships pinned
`System.Memory 4.5.4` / `System.Buffers` / `System.Collections.Immutable`. Terminal.Gui 2.6.0
and Spectre.Console 0.57.2 are `net10.0` viewer-only packages and would drag newer framework
assemblies into the game. Therefore:

- `GTABridge.dll` stays `net48/x86`, C# 7.3, **zero new NuGet packages**, no changes to
  `SourceCompiler.References()` or hot `.cs` scripts.
- The viewer is `tools/DevConsole/GTABridge.DevConsole/GTABridge.DevConsole.exe`, `net10.0`
  x64, Terminal.Gui 2.6.0 + Spectre.Console 0.57.2 (in Core), published self-contained win-x64
  (no runtime needed on the PC).
- The game side only enqueues bounded records and owns one background pipe writer thread.
  If the viewer is absent, slow or closes, the game keeps running and the plain log file is
  unchanged.

## Components

| Component | Path | Notes |
|---|---|---|
| Game host, protocol, queues | `GTABridge/Base/DevConsole*.cs` | Named-pipe server, ring, metrics, state collector, command/panel/artifact registries, builtins, launcher, autotest probe, opt-in eval screener/compiler/runner (`DevConsoleEval.cs`) and remote TLS listener/token/policy/certificate helpers (`DevConsoleRemote.cs`) |
| Viewer Core | `tools/DevConsole/GTABridge.DevConsole.Core/` | Protocol parser/encoder, transports (`PipeDevConsoleTransport`, `TlsTcpTransport` with certificate pinning + auth), client with reconnect, bounded history, filters, formatting, Spectre.Console off-screen renderer and ANSI-to-`RichDocument` parser (`Formatting/SpectreRichOutput.cs`), command catalog/parser/tracker with contextual suggestions (including raw `eval` expression extraction), remote-policy mirror, session archive/export, macros, metric sampler, pipe discovery/listing, artifact/crash scanner and path extractor |
| Viewer UI | `tools/DevConsole/GTABridge.DevConsole/` | Terminal.Gui 2.6.0 shell: Dashboard, Eventos, Plugins, Paneles, Artefactos, Entidades, Comandos, Inspector, Errores, Help, local commands; `UiRichView` truecolor span drawing, `MainWindow.Spectre.cs` renderers, live suggestion popup, Spectre CLI `--help`/`--list` |
| Viewer tests | `tools/DevConsole/GTABridge.DevConsole.Tests/` | xUnit tests for protocol golden lines, history/filters, command parser/catalog/completion (incl. details, context args, macros, plugin ids, opt-in `eval` validation and raw-expression extraction), Spectre capture/ANSI parsing/styles/tables, fake pipe client/reconnect/gaps/mismatch/unknown messages, remote hello/endpoint/fingerprint/policy and TLS pinning/auth loopback, recording/replay, export with artifact links, macros, metric sampler, pipe naming, panels, artifacts/crashes and path extraction |
| Packaging | `pack-console.ps1` | Self-contained win-x64 publish, PE/version/runtimeconfig checks, `artifacts/GTABridge.DevConsole-0.7.0.zip` |

## Environment switches (game side)

| Variable | Values / default | Effect |
|---|---|---|
| `GTABRIDGE_CONSOLE_HOST` | `auto` (default), `internal`, `external`, `off` | `auto`/`external` launch the viewer when the exe is found; `internal` starts the host (manual attach) without launching; `off` disables the host entirely. Existing internal ANSI console remains available (`GTABRIDGE_CONSOLE`, `GTABRIDGE_CONSOLE_STYLE`, `NO_COLOR` unchanged). |
| `GTABRIDGE_DEVCONSOLE_PATH` | exe path | Explicit viewer exe; missing path warns once and falls back. |
| `GTABRIDGE_DEVCONSOLE_STATE` | `0`/`false` disables | Disables periodic state snapshots (`stateHz` 0). |
| `GTABRIDGE_DEVCONSOLE_AUTOTEST` | `1` enables | In-game probe: waits for a running game, connects over the pipe, validates hello/replay, ping + 14 built-in commands (including unconfirmed mutation guards), state, metric, disconnect and reconnect; writes `[DevConsole] autotest PASS ...` to the plain log. Because the server serves one client at a time, a connected viewer must be closed for the probe to connect (or run with `internal` and no viewer). |
| `GTABRIDGE_DEVCONSOLE_EVAL` | unset/`0` disabled (default); `1`/`true`/`yes`/`on` enables | **Opt-in** for `eval <expresion C#>`: compiles a single-expression snippet with out-of-process Roslyn (15 s timeout) and executes it on the game thread with the user privileges. Logs a WARN on host start and advertises the `eval` capability in `hello`. Keep unset for normal play; see the eval section for limits (not a sandbox). |
| `GTABRIDGE_DEVCONSOLE_LISTEN` | unset/empty = disabled (default); `<ip>:<port>` (`[ipv6]:port`) | Starts the **remote TLS listener** on that address (port `0` picks an ephemeral port; logged). Invalid address or busy port logs a WARN and only disables the listener; the game and local pipe keep working. |
| `GTABRIDGE_DEVCONSOLE_TOKEN` / `GTABRIDGE_DEVCONSOLE_TOKEN_FILE` | token 16..512 chars or file (first line, max 4 KiB) | Shared secret required when `LISTEN` is set (env wins over file). Missing/short/read error fails closed with a WARN; no unauthenticated listener is ever opened. The token is sent only inside TLS, compared in constant time and never logged (`env` prints `<redacted>`). |
| `GTABRIDGE_DEVCONSOLE_REMOTE` | `observe` (default), `control`, `full` | Host-enforced policy for remote viewers: `observe` = observation + read-only commands (`tp`/`spawn`/plugin mutations, `snapshot` and `eval` rejected); `control` = mutations (`confirmed=true`) and `snapshot`; `full` = everything, with `eval` only when `GTABRIDGE_DEVCONSOLE_EVAL=1` too. Unknown values WARN and use `observe`. |

Viewer path resolution: `<plugins>\DevConsole\GTABridge.DevConsole.exe`, then
`<plugins parent>\DevConsole\GTABridge.DevConsole.exe`, then `<plugins parent>\GTABridge.DevConsole.exe`.

## Viewer CLI and storage

`GTABridge.DevConsole.exe [--pipe <name>] [--pid <pid>] [--list] [--connect <host:port> --fingerprint <sha256> [--token <secret>]] [--generate-token] [--record <archive>] [--replay <archive>] [--theme dark|light] [--ascii|--unicode] [--selftest] [--help] [--version]`

- Without `--pipe`/`--pid`/`--replay`/`--connect`, discovers a live `GTABridge.DevConsole.<pid>` pipe.
- `--connect <host:port>` attaches to a remote host over TLS. Requires `--fingerprint` (the
  host's 64-hex SHA-256 certificate fingerprint, printed in its `remote listener on ...` log
  line) and the shared token via `GTABRIDGE_DEVCONSOLE_TOKEN` (recommended) or `--token`.
  `--connect` cannot be combined with `--pipe`/`--pid`/`--replay`/`--list`; can be combined
  with `--record`, `--theme`, `--ascii` and `--selftest`. The token is never echoed or written
  to archives; the certificate is pinned (mismatch is fatal, no TOFU/insecure mode).
- `--generate-token` prints a fresh random 32-byte base64url token (43 chars) and exits; it is
  a local helper, no connection is made.
- `--list` prints every live local `GTABridge.DevConsole.<pid>` session (pid, pipe, process
  name) and exits; remote sessions are not discoverable.
- `--list` prints every live local `GTABridge.DevConsole.<pid>` session (pid, pipe, process
  name) and exits; use `--pid <pid>` or `--pipe <name>` to choose between several game
  instances. Without flags the newest live pipe is used.
- `--record <archive>` writes every raw NDJSON wire line received from the game (hello, log,
  event, state, metric, commandResult, pong) to the file while the viewer runs. `--record` and
  `--replay` cannot be combined.
- `--replay <archive>` opens a recorded session offline in read-only mode (`REPLAY` in the
  header/footer; commands are rejected and never sent anywhere).
- `--selftest` cycles all nine sections, sends `ping`, runs a confirmed `Player.Local.Health`
  eval when the connected host advertises the opt-in `eval` capability and the game is
  `Running` (waiting up to 20 s for the compile/execution result), exports the timeline to a
  temporary HTML (verified and removed) and logs `viewer selftest PASS ...` with
  mode/events/state/panels/artifacts/export/ping/eval (`eval=none` when not offered); since
  0.6.1 it also logs `viewer selftest focus command-input=ok|fail` after selecting Comandos.
- `--help` and `--list` print Spectre.Console panels/tables (when stdout is a real terminal;
  redirected output stays plain). `--help` lists all options and local commands, `--list` shows
  PID/pipe/process columns for live local sessions.
- Settings: `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` (`theme`, `unicode`); CLI wins.
- Macros: `%LOCALAPPDATA%\GTABridge\DevConsole\macros.json` (`version`, `macros` map).
- Default exports: `%LOCALAPPDATA%\GTABridge\DevConsole\exports\devconsole-<session>-<stamp>.html|txt`.
- Viewer diagnostics: `%LOCALAPPDATA%\GTABridge\DevConsole\viewer.log`.
- Install layout: `<game>\GTABridge\DevConsole\` (self-contained). The loader only scans top-level
  `*.net.dll`, so the folder is inert until launched.

## UI

- Header: viewer version, SDK version, game version, pid, game state, uptime, FPS, connection
  (`CONECTADO`/`REPLAY`/`DESCONECTADO`/`AUTENTICACION FALLIDA`) and `REMOTE <POLICY>` / `EVAL` badges
  when the session is remote (TLS) and/or the host advertises opt-in eval.
- Sidebar: Dashboard, Eventos, Plugins, Paneles, Artefactos, Entidades, Comandos, Inspector, Errores.
- Footer: connection/session status (`REC <lines>` while recording), pending mutation
  confirmation, key hints.
- Dashboard: rendered with Spectre.Console `Rule`/`Table`/markup and truecolor spans
  (session/transport including pipe or TLS + remote policy and replay source, game/player/world/
  mission state, event counters and 24 s activity sparkline (Unicode or ASCII with `--ascii`),
  last error, plugins table, metrics table with per-metric sparklines, viewer warnings).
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
- Dashboard: when `hello` advertises the `eval` capability, a WARN line states that
  arbitrary C# is enabled (opt-in) and that each eval asks for F8 confirmation.
- Entidades: read-only inspector via `inspect player|nearest ped|car|object|<kind> <handle>`.
- Comandos: REPL with history (`Up`/`Down`), live suggestion list above the input as you type
  (command names + summaries, contextual args, macros, plugin ids; up to 6 visible rows), `Tab`
  applies/cycles the highlighted candidate, `Esc` closes suggestions (a second `Esc` returns to
  the sidebar), `Enter` submits. Output is a scrollable `UiRichView` rendered by Spectre.Console
  markup (echoes, errors/warnings/success tones, plugin result lines, `help` tables/panels),
  with local commands, validation, async results with 5 s timeout (20 s for `eval`), non-modal
  confirmation on `F8`/`Esc` for mutations (`eval` shows an extra security warning and is
  refused locally when the host does not advertise the capability), command palette via
  `Ctrl+K`, quick HTML export via `Ctrl+E`. Since 0.6.1 selecting **Comandos** in the sidebar
  (mouse or keyboard) or pressing Enter/Space on it moves focus to the command input, and the
  content/section containers are focusable (`CanFocus=true`) so the field accepts typing.
- Inspector: session/hello/state/selected event, automatic `env` + `hooks` request when live,
  input for read-only commands (`env`, `hooks`, `metrics`, `snapshot [ruta]`); mutations and
  replay commands are rejected.
- Help overlay: `F1`, a scrollable Spectre.Console document with navigation, keys, CLI and
  command tables (includes the opt-in eval warning); wheel or `Up`/`Down`/`PageUp`/`PageDown`/
  `Home`/`End` scroll it, `Esc` closes it.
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
  (fixed in 0.3.0). Remote attach across machines is implemented in 0.6.0 (authenticated TLS
  transport, token, certificate pinning and host-enforced command policies); see the
  Remote attach section below and [`devconsole-remote.md`](devconsole-remote.md).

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

### Opt-in C# eval (0.5.0)

`eval` is an explicit opt-in developer feature, **off by default**, and deliberately not a
security sandbox. The real boundary is that the person running the game starts it with
`GTABRIDGE_DEVCONSOLE_EVAL=1` and confirms each command with `F8`; everything else is a guard
rail against accidents.

- **Opt-in:** the host reads `GTABRIDGE_DEVCONSOLE_EVAL` at startup, logs
  `WARN [DevConsole] eval enabled (opt-in): ...`, and includes `"eval"` in `hello.capabilities`.
  Without it `eval` stays listed in `help`/`state.commands` but every request returns
  `eval is disabled (opt-in): ...`; the viewer also refuses locally when the host does not
  advertise `eval`. `env` lists the switch.
- **Confirmation:** `eval` is registered as a mutation, so the host requires
  `confirmed=true` (and a game in progress) and the viewer routes it through the pending `F8`
  confirmation with a prominent arbitrary-C# warning; playback/replay never executes commands.
- **Single expression:** `eval <expresion C#>` keeps the raw line verbatim (quotes included)
  and wraps it in `return (<expresion>);` with `System`, `System.Linq`, `GTABridge`,
  `GTABridge.Gameplay` and `GTABridge.ViceCity` imported. Statements, blocks, loops, lambdas,
  `new`, string interpolation/verbatim strings, comments, non-ASCII escapes and the forbidden
  tokens listed in `DevConsoleEvalScreener` (process/file/network/reflection/threading/
  environment/exit APIs, unsafe, etc.) are rejected before compilation with
  `eval rejected: ...`. The screen is **not** a security boundary: expressions still call
  public SDK/game APIs and can change game state, and a blocking call can stall the game
  thread. Max expression length 1,024 characters.
- **Compilation (out of process):** the host compiles on a background thread
  (`GTABridge.DevConsole.EvalCompile`) via the same Roslyn toolchain discovery as
  `SourceCompiler` (`GTABRIDGE_CSC` override supported; CodeDom fallback is intentionally not
  used, so a machine without Visual Studio MSBuild or the .NET SDK reports a clear error).
  Temp files live under `%TEMP%\GTABridge\eval-*` and are removed; the compiler process is
  killed after 15 s (`eval compile timeout: ...`); diagnostics are mapped back to the
  expression's own line (`eval(1,...): error CS...`). Only one eval compile/run is allowed at
  a time (`eval is already compiling or running...`).
- **Execution:** the compiled snippet runs on the next game-thread tick (`GC`/memory untouched
  off-thread), at most one per tick; runtime exceptions become
  `eval runtime error: <Type>: <message>`, results are formatted as `= <value>` (invariant
  culture, `null`, capped at 8 KiB). The 20 s viewer timeout includes compile plus execution;
  execution itself cannot be preempted on the game thread, which is why the expression screen
  is strict and the feature is opt-in/trusted-only.
- **Logging:** `[DevConsole] eval started (opt-in C#): ...`, `eval compiled in N ms`,
  `eval ok (compile N ms, run M ms): ... => = ...`, `eval error ...`, `eval compile failed ...`.
- **Never enable it for untrusted users/plugins or a public session.** Keep
  `GTABRIDGE_DEVCONSOLE_EVAL` unset for normal play.

## Remote attach (0.6.0)

Full contract, threat model and verification notes: [`devconsole-remote.md`](devconsole-remote.md).

- **Opt-in listener:** `GTABRIDGE_DEVCONSOLE_LISTEN=<ip>:<port>` starts a TCP + TLS 1.2 listener
  in a background thread (`GTABridge.DevConsole.Remote`); unset means no listener (default).
  Each host start generates an ephemeral self-signed RSA-2048 certificate
  (`CertificateRequest.CreateSelfSigned`, re-imported via PKCS#12 for SChannel, never written
  to disk) and logs `[DevConsole] remote listener on <ip>:<port> tls-sha256=<64 hex>
  policy=<observe|control|full>`. The certificate changes on every game restart, so the viewer
  must be started with the new fingerprint after a restart.
- **Authentication:** after TLS the viewer sends one `auth` NDJSON line (protocol 1 + token);
  the host compares the SHA-256 of the token in constant time and answers `authOk` (then the
  normal `hello` + replay + stream) or the identical `authFail` and closes. Nothing (hello,
  logs, state, events) is sent before authentication. 5 failed handshakes/auth attempts in
  60 s pause accepts for 30 s. The token comes from `GTABRIDGE_DEVCONSOLE_TOKEN` or
  `GTABRIDGE_DEVCONSOLE_TOKEN_FILE` (first line, max 4 KiB); missing/short tokens disable the
  listener with a WARN (**fail closed**).
- **Host-enforced policy:** `GTABRIDGE_DEVCONSOLE_REMOTE` (default `observe`). Remote
  commands are checked in `DrainOneCommand` before any handler: `observe` allows observation
  and non-mutating commands only and rejects mutating commands (`tp`, `spawn`, plugin
  mutations), the host-write `snapshot` and `eval`; `control` allows confirmed mutations and
  `snapshot` but rejects `eval`; `full` allows `eval` only when `GTABRIDGE_DEVCONSOLE_EVAL=1`
  is also set. The rejection is a normal `commandResult` (`ok:false`, `remote policy '...'
  does not allow ...`) and a host WARN log line. Remote `hello` filters the `eval` capability
  to the `full` policy + opt-in and adds `transport:"tls"` / `remotePolicy`; local pipe
  `hello` adds `transport:"pipe"` and keeps the old semantics.
- **Single viewer:** the local pipe and the remote listener share one viewer slot. The pipe
  waits for the slot (local priority); a remote connection while the slot is held is closed
  and logged as `remote viewer rejected: session busy`.
- **Viewer:** `TlsTcpTransport` validates the pinned SHA-256 certificate before sending the
  token, consumes `auth`/`authOk`/`authFail` privately (never in recordings, exports or
  protocol warnings), treats fingerprint mismatch/authFail as terminal
  (`ConnectionState.AuthFailed`) and keeps retrying network/connect failures. The UI shows
  `REMOTE <POLICY>` next to `EVAL`, explains the policy in Dashboard/Inspector/help and refuses
  locally commands the policy does not allow (the host still enforces). In remote mode
  `hello.logDir` is not used to scan local crash folders, and `open`/`Ctrl+O` refuses
  artifact paths that belong to the game machine. `--selftest` runs eval only when the host
  advertises it (full + opt-in) and logs `eval=none` otherwise.
- **Secrets:** the token never appears in logs, `hello`, state, `env` (`<redacted>` /
  `<redacted path>`), recordings or exports. `GTABRIDGE_CSC`/plugin settings are unchanged.
- **Trust model:** trusted local/LAN/VPN development only. `full` + eval is effectively remote
  code execution with the game user's privileges; `eval` is still not a sandbox. Never expose
  the listener to the Internet or enable it for untrusted players; use `127.0.0.1` or a
  LAN/VPN address and firewall rules you control. The tool never edits firewall rules and has
  no discovery, relay, file download or remote UI.

### Not included yet

Multi-statement eval scripts and a true OS sandbox are intentionally out of scope. Remote
file download / remote artifact opening and remote discovery are not implemented; a two-machine
LAN check is still pending physical verification (loopback exercises the full TCP/TLS/auth
stack).

## Protocol (version 1)

One UTF-8 JSON object per line, `\n` terminated, max line 1 MiB (malformed/oversized line
closes only that client; unknown types are ignored with a one-time warning and never crash).

Game -> viewer:

- `hello`: `{"type":"hello","protocol":1,"sessionId":"...","pid":1234,"sdkVersion":"1.6.0","gameVersion":"VC 1.0 EN","startedUtc":"...","capabilities":["log","state","event","metric","command"],"stateHz":4,"ringCapacity":512,"transport":"pipe","logDir":"C:\\game\\GTABridge\\logs"}` (`transport` is `"pipe"` or `"tls"`; `remotePolicy` is added only on `tls`; `logDir` optional/additive; `"eval"` is appended to `capabilities` when `GTABRIDGE_DEVCONSOLE_EVAL` is enabled on a local pipe, and on a remote connection only when the policy is `full` too)
- `auth` / `authOk` / `authFail` (remote TLS transport only, before `hello`): viewer sends `{"type":"auth","protocol":1,"token":"<secret>"}`; host replies `{"type":"authOk","protocol":1}` (then normal protocol) or `{"type":"authFail","error":"authentication failed"}` and closes. The viewer consumes these lines privately.
- `log`: `type`, `seq`, `time`, `level` (`Trace|Debug|Info|Warn|Error`), `source`, `message`, optional `repeat` (coalesced duplicates).
- `event`: `seq`, `kind`, `source`, `payload` (object or null). Domain events: `newGame`, `load`, `missionStart`, `missionEnd`, `wasted`, `busted`, `sessionEnd`, `pluginLoaded`, `logsDropped` (with dropped counters).
- `state` (~4 Hz on the game thread): `seq`, `uptimeMs`, `gameState`, `fps`, `frameMs`, `player` (health/armour/money/wanted/weapon/inCar/vehicle or null), `world` (zone/weather/gameTimeMs or null), `mission` (active/name or null), `plugins` (`id/events/errors`), `pluginsSummary`, `commands` (`name/summary/mutation` including plugin commands), `panels` (`id/title/lines` contributed by plugins), `artifacts` (`id/kind/label/path` published by plugins).
- `metric`: `seq`, `scope`, `key`, `value`, `unit`, `tags`, `updatedUtc` (latest value per key; max 512 keys).
- `commandResult`: `id`, `ok`, `lines[]`, `error`, `durationMs`.
- `pong`: `id`.

Viewer -> game:

- `command`: `{"type":"command","id":"c7","name":"inspect","args":["ped","77"],"confirmed":true}` (`confirmed` optional, required by mutation commands; `eval` sends the raw expression as a single `args` element and the host also joins multi-token args with spaces).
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
- One background thread `GTABridge.DevConsole.Pipe` owns the pipe server, JSON writing and short write timeouts (100 ms); a slow/dead client is disconnected. A short-lived reader thread per client reads/parses lines and enqueues commands/pongs. One client is served at a time across both transports: the optional remote listener thread (`GTABridge.DevConsole.Remote`) shares the viewer slot, rejects while the local pipe holds it and serves TLS connections on the same protocol writer/reader path. Remote handshake/TLS/auth errors only close that connection and never touch the game thread.
- Server-side remote policy is applied to each queued request (`IsRemote`/`RemotePolicy` tags) in `DrainOneCommand` before dispatch; `eval`, mutating commands and host-write `snapshot` are rejected there with a normal `ok:false` result and a WARN log line. Remote auth/authOk/authFail lines are consumed by the TLS transport in the viewer, never written to `--record` archives.
- The game thread (`GameEvents.GameProcess` -> `DevConsoleRuntime`) only measures frame time, collects the O(1) state snapshot at 4 Hz (only when Vice City process is recognised; all reads guarded/try-catch) and drains at most one command per tick with a 5 s timeout budget. Timeout results are logged (`command '<name>' timed out before execution ...`).
- Every command handler is wrapped in `try/catch` (`GameplayException`/validation errors become `ok:false` lines) and runs on the game thread. `Game.IsPlaying` and pointer guards protect native calls. `eval` is the one asynchronous path: validation/confirmation happen on the game thread, Roslyn compilation runs on a named background thread (one at a time, 15 s timeout), and the compiled snippet executes on the game thread in `Tick` (`DrainEvalReady`); compile failures respond from the compile thread through the lock-guarded result queue.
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
| `eval <expresion C#>` *(mutation, opt-in)* | Requires `GTABRIDGE_DEVCONSOLE_EVAL=1`, `confirmed=true` and a running game; screens a single expression, compiles it out of process with Roslyn (15 s timeout) and runs it on the game thread; arbitrary code with game privileges (not a sandbox) |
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

- Unit: **432 SDK tests** green (26 `DevConsoleTests`: remote hello/auth golden lines,
  config/token/policy parsing and fail-closed rules, ephemeral certificate + SHA-256
  fingerprint, policy matrix and host enforcement, `env` token redaction, TLS loopback
  connect/auth/hello/replay/command/policy-rejection/bad-token integration and local-pipe/
  remote slot priority, plus the previous protocol/queue/eval/panel/artifact tests);
  **27 DevConsole Core tests** green (remote hello parsing, endpoint/fingerprint/policy
  validation, `TlsTcpTransport` pinning/token/authOk/authFail/refused-port retry against a
  loopback TLS server, contextual completion details/plugin ids/macros, Spectre capture and
  ANSI style/color/table parsing, plus previous suite); 181 Studio tests green (including 9
  `DevConsoleLauncherTests`). Release builds `-warnaserror` clean for SDK, viewer and Studio;
  `tools/Generator --check` up to date.
- **0.7.0 Spectre.Console output and autocomplete (2026-12-17):** `Spectre.Console 0.57.2` is
  referenced by viewer/Core only (SDK `GTABridge.dll` still `net48/x86` with zero new NuGet
  packages). `SpectreRichRenderer` captures off-screen ANSI at the content width and
  `AnsiDocumentParser` decodes SGR truecolor/256-color/styles into `RichDocument`; `UiRichView`
  draws spans with Terminal.Gui RGB attributes and supports wheel/key scrolling. Dashboard,
  Help overlay (`F1`), Comandos output and CLI `--help`/`--list` use Spectre tables/rules/
  markup (verified with replay and visual captures of the Dashboard and Help table rendering;
  fixed an unescaped `[mutacion]` markup in the command help table). Live selftest against a
  clean game folder (`GTABRIDGE_CONSOLE_HOST=internal`, `gtabridge-2026-12-17_115127.log`,
  `hooks: 11 | plugins: 0`, pipe pid 13960) logged `viewer selftest focus command-input=ok` and
  `viewer selftest PASS sections=9 unicode=False theme=dark mode=live events=8 state=Running
  panels=0 artifacts=9 export=ok ping=ok eval=none`; archive
  `devconsole-session-0.7.0-live.ndjson` (74,793 B, 55 lines). Replay selftest also passed
  (`mode=replay ... events=8 state=Running artifacts=9 export=ok ping=none eval=none`).
  Comandos suggestions are covered by the new Core test
  `CompletionItemsIncludeDetailsContextAndPluginIds` (names, `help`/`plugins info`/`inspect`/
  `log`/`export` args, macros, `@` macros, plugin ids) and the `SpectreOutputTests` pair (ANSI
  colors/styles/lines, markup/table capture, plain no-ANSI mode).
- **0.6.1 Comandos focus fix (2026-12-17):** `MainWindow` `_content` and `NewSectionView`
  containers are focusable (Terminal.Gui v2 refuses to focus a subview when a superview cannot
  focus) and `SelectSection(Section.Commands)` calls `SetFocus` on `_commandInput`; the sidebar
  Enter/Space on Comandos calls `ShowCommandsInput`. Live selftest with the 0.6.1 build
  (`GTABRIDGE_CONSOLE_HOST=internal`, `gtabridge-2026-12-17_111435.log`, pipe pid 10692) logged
  `viewer selftest focus command-input=ok` and `viewer selftest PASS sections=9 ... events=8
  state=Running panels=0 artifacts=9 export=ok ping=ok eval=none`, archive
  `devconsole-session-0.6.1-focus.ndjson` (64,702 B). A manual UI check moved from Dashboard to
  Comandos with the keyboard and typed `ping` + Enter: the screen showed `> ping` and submitted
  it (that separate viewer was intentionally opened without the game, so the submitted command
  reported `not connected`; input capture and focus are what the check verified, while the
  connected selftest above answered `ping=ok`). Core tests 24 green; viewer Release
  `-warnaserror` clean.
- In-game **remote attach 0.6.0** (clean game folder `hooks: 11 | plugins: 0`, final
  `GTABridge.dll` and 0.6.0 zip, loopback `127.0.0.1`, token generated for this run):
  - **observe** (`GTABRIDGE_CONSOLE_HOST=internal`, `GTABRIDGE_DEVCONSOLE_LISTEN=127.0.0.1:47123`,
    `GTABRIDGE_DEVCONSOLE_REMOTE=observe`, `gtabridge-2026-12-17_104828.log`):
    `[DevConsole] remote listener on 127.0.0.1:47123 tls-sha256=8a63ef2688d0b31303849cbe1c4f4b5cbd5ac881259b22c2072f99675089f9ce policy=observe`;
    wire probe got `authOk`, `hello` with `transport:"tls"`, `remotePolicy:"observe"` and
    capabilities `["log","state","event","metric","command"]` (no `eval`), `state:Running`,
    `ping`/`player` ok; host WARN lines `remote command rejected (observe): tp - remote policy
    'observe' does not allow mutating command 'tp'`, `snapshot - ... host-write command
    'snapshot'`, `eval - ... does not allow 'eval'`. Viewer
    `--connect 127.0.0.1:47123 --fingerprint ... --record ... --selftest` (token via env):
    `viewer selftest PASS sections=9 unicode=True theme=dark mode=live events=14
    state=Running panels=0 artifacts=0 export=ok ping=ok eval=none`; archive
    `devconsole-session-0.6.0-observe.ndjson` (76,171 bytes, 61 lines) has hello `transport=tls`,
    `remotePolicy=observe`, no auth/authOk line, no token and no command result for rejected
    commands.
  - **control** (`LISTEN=127.0.0.1:47126`, `REMOTE=control`, `gtabridge-2026-12-17_105434.log`,
    `tls-sha256=71f65a9d189e25bee853bc11b1e0220c92f86daa40a7ddfefb8a0e76c3f6bb83`): probe
    confirmed confirmed `tp`/`snapshot` executed (`teleported player to (83, -849.8, 10.31)`,
    snapshot file written) and `eval` rejected with `remote policy 'control' does not allow
    'eval'` (host WARN); viewer selftest `PASS sections=9 ... events=12 state=Running
    panels=0 artifacts=0 export=ok ping=ok eval=none`, game alive; archive
    `devconsole-session-0.6.0-control.ndjson` (75,641 bytes).
  - **full + eval** (`LISTEN=127.0.0.1:47127`, `REMOTE=full`, `GTABRIDGE_DEVCONSOLE_EVAL=1`,
    `gtabridge-2026-12-17_105738.log`,
    `tls-sha256=a7e4f258a4a5e36d54fef519756bb7c7ddcc4f89e00517b62a61db171cd5aa5e`):
    opt-in WARN logged; probe `hello` included capability `eval` and policies; `tp`/`snapshot`
    ok; `eval Player.Local.Health` returned `lines:["= 100"]` (`eval compiled in 763 ms`,
    `eval ok (compile 763 ms, run 0 ms): Player.Local.Health => = 100`). Wrong token got
    `{"type":"authFail","error":"authentication failed"}` and close; host logged `remote auth
    failed from 127.0.0.1` without the token. Viewer selftest recorded
    `viewer selftest eval ok lines== 100` and `viewer selftest PASS sections=9 ... events=19
    state=Running panels=0 artifacts=0 export=ok ping=ok eval=ok`; archive
    `devconsole-session-0.6.0-full-eval.ndjson` (76,830 bytes, 67 lines) has capability `eval`,
    `commandResult` lines `["= 100"]`, `env ... GTABRIDGE_DEVCONSOLE_TOKEN=<redacted>`, and no
    auth/token line. No token appears in the host logs or archives.
  - Wrong fingerprint is covered by `TlsTransportFailsFatalOnPinMismatchAndAuthFailAndRetriesRefused`
    (fatal before auth, error contains `fingerprint mismatch`). All in-game runs used loopback
    on one machine; **a two-machine LAN/VPN transfer was not physically exercised** (same
    TCP/TLS/auth stack, but firewall/LAN routing untested).
- **Local pipe and eval regression:** the previous 0.5.0 evidence remains valid behavior (the
  pipe protocol only gained additive `hello.transport:"pipe"`); `PipeHostStreamsHelloLogEventMetricStateAndCommands`
  and `EvalHostEnforcesOptInConfirmationAndExpressionScreen` pass. Historical evidence:
  `gtabridge-2026-12-17_100943.log` (eval enabled, `Player.Local.Health => = 100`, selftest
  `eval=ok`), `gtabridge-2026-12-17_101026.log` (eval disabled, `eval=none`),
  `gtabridge-2026-12-17_085952.log` (artifacts/panel/replay),
  `gtabridge-2026-12-16_234224.log` (panels/`--list`), `gtabridge-2026-12-16_230701.log`
  (record/replay/export), `gtabridge-2026-12-16_222635.log` (autotest commands=14).
- Packaging: `artifacts/GTABridge.DevConsole-0.7.0.zip` (36.4 MB, PE x64, `FileVersion
  0.7.0.0`, self-contained runtimeconfig, SHA-256
  `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`) and
  `artifacts/GTABridge.Studio-0.4.2.zip` (SHA-256
  `CD32DB3DC16D78088655366BB23237A05315162F7F72BB1C1A94C2053EEA1A23`). Setup copy refreshed
  (0.5.0 removed).

## Troubleshooting

- **A plugin panel does not appear**: register it in the plugin constructor with
  `DevConsole.RegisterPanel(scope, name, title, () => "line 1\nline 2")` (not a static
  `PluginInit` inside the plugin class), make sure the plugin loaded (`plugins`), and wait one
  state snapshot (~250 ms). A throwing renderer shows `panel error: ...` instead of crashing.
- **No artifacts appear**: crashes are scanned from `hello.logDir` (`<logs>\crash-*`); a
  plugin screenshot/file appears only after `DevConsole.PublishArtifact(...)` with an absolute
  path and the next state snapshot (~250 ms). `artifacts` lists them with indices; `open <indice|ruta>`
  refuses `.exe`/`.bat`/`.cmd`/`.ps1` and other non-allow-listed extensions by design.
- **`eval` says disabled (opt-in)**: restart the game with
  `GTABRIDGE_DEVCONSOLE_EVAL=1` before launching `gta-vc.exe` (the host reads it at startup and
  advertises `eval` only then). Without the switch the viewer refuses locally and the host
  rejects requests; keep it unset for normal play.
- **`eval` rejected or compile failed**: the screen only accepts one printable-ASCII
  expression without statements/loops/lambdas/`new`/IO/reflection/threading tokens
  (`eval rejected: ...`). Compile errors show `eval(1,...): error CS...`; if Roslyn is missing,
  install Visual Studio MSBuild or the .NET SDK (or set `GTABRIDGE_CSC` to csc.exe/csc.dll).
- **`eval` blocks or times out**: execution runs on the game thread and cannot be preempted;
  the expression screen forbids loops and blocking APIs, but a blocking public SDK call can
  still stall the game. Restart the game without `GTABRIDGE_DEVCONSOLE_EVAL`; never enable
  eval for untrusted input.
- **Several game instances**: run `GTABridge.DevConsole.exe --list` and attach with `--pid <pid>`
  or `--pipe GTABridge.DevConsole.<pid>`. Without flags the newest live pipe is used.
- **Viewer says DESCONECTADO/CONECTANDO**: check the game is running with the DevConsole host (`GTABRIDGE_CONSOLE_HOST` not `off`), the viewer matches the game's pid (`--pid`/`--pipe`), and the log contains `[DevConsole] host started pipe=GTABridge.DevConsole.<pid>`. The current host keeps the full protocol prefix; if you use an older `GTABridge.dll` with 0.3.0, update the SDK runtime too.
- **Auto-launch does not open a window**: ensure `<game>\GTABridge\DevConsole\GTABridge.DevConsole.exe` exists or set `GTABRIDGE_DEVCONSOLE_PATH`; the launch failure is logged once and the internal console fallback remains.
- **Commands say "not connected" or "replay is read-only"**: the pipe client is reconnecting, or the viewer is in `--replay` mode (commands are disabled by design). Wait for `CONECTADO` in the header; in replay open a live session instead.
- **Viewer opens with light/ASCII unexpectedly**: delete `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json` or pass `--theme dark --unicode`.
- **A macro is missing or wrong**: check `%LOCALAPPDATA%\GTABridge\DevConsole\macros.json` or run `macros`; a corrupt file is ignored safely (the viewer opens with no macros).
- **Replay says "session archive not found"**: pass an existing archive path to `--replay`; the error is printed before the UI starts (exit code 2).
- **Autotest never passes while the viewer is open**: the host serves one client at a time; close the viewer or run the autotest without auto-launch (`GTABRIDGE_CONSOLE_HOST=internal`).
- **Remote attach not found / connection refused**: start the game with `GTABRIDGE_DEVCONSOLE_LISTEN=<ip>:<port>` and a token of 16..512 chars (`GTABRIDGE_DEVCONSOLE_TOKEN` or `_TOKEN_FILE`); check the host log for `remote listener on ... tls-sha256=...`. The listener is disabled by default and fails closed on a missing/short token.
- **Remote auth failed/fingerprint mismatch**: copy the current `tls-sha256=` value from the host log (it changes every game restart), pass it to `--fingerprint`, and use the same token as the game (`GTABRIDGE_DEVCONSOLE_TOKEN`). A fingerprint mismatch or `authFail` is fatal by design; restart the viewer after fixing the values. Repeated bad attempts pause accepts for 30 s.
- **Remote command rejected**: the host policy (`GTABRIDGE_DEVCONSOLE_REMOTE`) does not allow it: `observe` (default) rejects mutations, `snapshot` and `eval`; `control` still rejects `eval`; `eval` needs `full` plus `GTABRIDGE_DEVCONSOLE_EVAL=1` and `confirmed=true`. The viewer refuses the same commands locally and shows `REMOTE <POLICY>`.
- **Remote artifacts**: `hello.logDir` belongs to the game machine, so remote mode does not scan local crash folders and `open`/`Ctrl+O` refuses published artifact paths; inspect or copy files on the game machine. `--list` only enumerates local pipes.
- **Protocol mismatch**: viewer and `GTABridge.dll` must both speak protocol 1 (`hello` reports it).
