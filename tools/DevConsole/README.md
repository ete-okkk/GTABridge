# GTABridge DevConsole 0.7.0

External interactive development terminal for a running **GTABridge** session on
**GTA Vice City 1.0 EN**. It connects to the game through a local named pipe (or, since
0.6.0, over an authenticated remote TLS transport) and shows live logs, game state, plugins,
metrics, entity inspection and a command REPL. It is a separate process (`net10.0 x64`,
self-contained in the zip, Terminal.Gui 2.6.0), so `gta-vc.exe` keeps its `net48/x86` runtime
with no new dependencies. 0.6.1 fixes keyboard input in **Comandos**: selecting the section
(sidebar click/arrows, or Enter/Space on it) moves focus to the command field, and the
content/section containers are focusable as Terminal.Gui v2 requires; `Esc` returns to the
sidebar. `--selftest` logs `viewer selftest focus command-input=ok|fail` (0.6.1).

0.7.0 adds **rich Spectre.Console output** (tables, rules, panels, markup and truecolor spans
rendered off-screen and mapped into Terminal.Gui) and **live autocomplete suggestions** in
Comandos, with contextual arguments, macros and plugin ids. The game still requires zero new
NuGet packages: Spectre.Console 0.57.2 is referenced only by the external viewer/Core.

## Rich output and autocomplete (0.7.0)

- `Spectre.Console 0.57.2` renders **Dashboard**, the **Help** overlay (`F1`) and command
  output (`help`, errors/warnings/echo tones, result lines). Renderables are captured to ANSI
  and parsed into a UI-independent `RichDocument` (`SpectreRichRenderer`,
  `AnsiDocumentParser`) with per-span RGB foreground/background and bold/dim/italic/underline/
  inverse flags; `UiRichView` draws them in Terminal.Gui with mouse wheel and
  `Up`/`Down`/`PageUp`/`PageDown`/`Home`/`End` scrolling. `--help` and `--list` on the CLI are
  also rendered as Spectre tables/panels.
- **Command suggestions** appear above the input as you type: matching commands with
  summaries, argument choices (`help`, `plugins info`, `inspect`, `log`, `export`), saved
  macros (`run`, `unmacro`, `@<name>`) and plugin ids. `Tab` applies/cycles the highlighted
  candidate, `Esc` closes the suggestion list (a second `Esc` returns to the sidebar), and
  `Enter` submits the typed line. `CommandCatalog.CompleteItems` in Core returns value,
  detail, kind and resulting line for each suggestion.

## Remote attach (0.6.0)

The host only listens remotely when explicitly enabled; the default remains the local pipe.

Game machine (environment before launching `gta-vc.exe`):

```powershell
$env:GTABRIDGE_DEVCONSOLE_LISTEN  = '192.168.1.20:47123'  # or 127.0.0.1:47123 / [::1]:47123
$env:GTABRIDGE_DEVCONSOLE_TOKEN   = '<32+ random token, see --generate-token>'
$env:GTABRIDGE_DEVCONSOLE_REMOTE  = 'observe'             # observe (default) | control | full
```

The log line `[DevConsole] remote listener on ... tls-sha256=<64 hex> policy=...` gives the
ephemeral certificate fingerprint (it changes every game restart). Viewer machine:

```powershell
$env:GTABRIDGE_DEVCONSOLE_TOKEN = '<same token>'
GTABridge.DevConsole.exe --generate-token                # optional: print a random 32-byte token
GTABridge.DevConsole.exe --connect 192.168.1.20:47123 --fingerprint <64 hex> --record remote.ndjson
```

- Transport: TCP + TLS 1.2 with a per-start self-signed certificate; the viewer pins its
  SHA-256 (`--fingerprint` required, no TOFU/insecure mode). The token is sent only inside
  TLS, compared in constant time, and never logged/recorded (`env` prints `<redacted>`).
- Nothing (hello, logs, state) is sent before `authOk`. Wrong token, missing token and protocol
  mismatch get the same `authFail` and disconnect. Five failures in 60 s pause accepts for 30 s.
- Policies are enforced by the **host**: `observe` allows observation and non-mutating
  commands and rejects mutations (`tp`, `spawn`, plugin mutations), `snapshot` and `eval`;
  `control` allows confirmed mutations and `snapshot`; `full` adds `eval` only when
  `GTABRIDGE_DEVCONSOLE_EVAL=1` is also set. The viewer refuses locally too and shows a
  `REMOTE <POLICY>` badge; in remote mode it does not scan local crash folders with the
  remote `logDir` and refuses `open`/`Ctrl+O` for game-machine artifact paths.
- One viewer per session across both transports (local pipe has priority; a remote attempt
  while busy is rejected with `remote viewer session busy` in the host log). `--list` remains
  local only. `--connect` cannot be combined with `--pipe`/`--pid`/`--replay`/`--list`.
- `GTABRIDGE_DEVCONSOLE_TOKEN_FILE` (first line, max 4 KiB) is an alternative to the token env
  var on the host. Missing/short tokens or invalid listen addresses disable the listener with a
  WARN; never expose the listener to the Internet. `full` + eval is effectively remote code
  execution with the game user's privileges. The design and threat model are in
  `docs/devconsole-remote.md` in the SDK repository.

## Opt-in C# eval (0.5.0)

`eval <expresion C#>` is **disabled by default** and is not a sandbox. The host only accepts
it when the game is started with `GTABRIDGE_DEVCONSOLE_EVAL=1` (the viewer advertises the
`eval` capability only then). Confirming with `F8` compiles a single C# expression with
out-of-process Roslyn (same toolchain as `SourceCompiler`, 15 s compile timeout) and runs it
on the game thread with your user privileges. The expression has `System`, `System.Linq`,
`GTABridge`, `GTABridge.Gameplay` and `GTABridge.ViceCity` in scope:

```text
eval Player.Local.Health            -> = 100
eval "hola".ToUpper()               -> = HOLA
eval 1 + 2 * 3                      -> = 7
```

The screen rejects statements, loops, lambdas, `new`, IO, process/network, reflection and
threading APIs and non-ASCII escapes, but it is a guard rail, **not** a security boundary:
trusted local development only. Keep `GTABRIDGE_DEVCONSOLE_EVAL` unset for normal play.

## Install

1. Extract this zip to `<game>\GTABridge\DevConsole\` (for example
   `C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\DevConsole\`).
2. Deploy the SDK runtime (`GTABridge.dll` 1.6.0 or newer) to `<game>\GTABridge\`.
3. Start the game. With the default `GTABRIDGE_CONSOLE_HOST=auto`, the SDK launches
   `GTABridge\DevConsole\GTABridge.DevConsole.exe --pipe GTABridge.DevConsole.<pid>`.

Manual start / live recording / offline replay:

```powershell
GTABridge.DevConsole.exe --pid <gta-vc-pid>
GTABridge.DevConsole.exe --pipe GTABridge.DevConsole.<gta-vc-pid>
GTABridge.DevConsole.exe --list                 # live local sessions (multiple game instances)
GTABridge.DevConsole.exe --record C:\logs\session.ndjson --pid <gta-vc-pid>
GTABridge.DevConsole.exe --replay C:\logs\session.ndjson
GTABridge.DevConsole.exe                      # discovers a live session pipe
GTABridge.DevConsole.exe --connect 192.168.1.20:47123 --fingerprint <sha256-hex> --record remote.ndjson
GTABridge.DevConsole.exe --generate-token     # prints a random 32-byte base64url token
GTABridge.DevConsole.exe --theme light --ascii
```

Options: `--pipe <name>`, `--pid <pid>`, `--list`, `--connect <host:port>`, `--fingerprint
<hex>`, `--token <secret>` (prefer `GTABRIDGE_DEVCONSOLE_TOKEN`), `--generate-token`,
`--record <archivo>`, `--replay <archivo>`,
`--theme dark|light`, `--ascii`, `--unicode`, `--selftest` (cycles every section, sends
`ping`, runs a confirmed eval when the host offers the opt-in `eval` capability, exports to a
temporary HTML and exits; logs `focus command-input=ok|fail` in 0.6.1), `--help`, `--version`. Theme and Unicode preference are saved in
`%LOCALAPPDATA%\GTABridge\DevConsole\settings.json`; CLI flags win. Macros live in
`%LOCALAPPDATA%\GTABridge\DevConsole\macros.json`, default exports in
`%LOCALAPPDATA%\GTABridge\DevConsole\exports\`, and viewer diagnostics in `viewer.log`.

The viewer is optional: if it is absent, closed or slow, the game keeps running and writes
the same plain file log (`<game>\GTABridge\logs\gtabridge-*.log`). `GTABRIDGE_CONSOLE_HOST=off`
disables the host; `internal` starts the host without auto-launching the viewer.

## Keys and sections

| Key | Action |
|---|---|
| `F1` | Help overlay / toggle |
| `F2` | Follow / pause auto-scroll in Eventos |
| `F3` | Toggle errors-only filter |
| `F4` | Cycle plugin filter |
| `F8` | Confirm a pending mutation (`tp`, `spawn`, `eval`) |
| `Esc` | Close suggestions / cancel a pending mutation / close help / back to sidebar |
| `Ctrl+K` | Jump to Comandos and focus the input |
| `Ctrl+E` | Export the current session timeline to HTML |
| `Ctrl+O` | Open the selected artifact or the file link in the selected event (allow-listed types only) |
| `/` | Search in Eventos (focus text filter) |
| `Q` / `Ctrl+Q` | Quit the viewer (the game keeps running) |

Sections: **Dashboard** (session, game/player state, activity sparkline, alerts, plugins,
metrics with per-metric sparklines; Spectre rules/tables with truecolor), **Eventos**
(filterable feed + detail), **Plugins** (loaded plugins, commands, metrics, recent errors),
**Paneles** (read-only panels contributed by plugins, with title and content), **Artefactos**
(crash folders found in the logs folder, plugin-published screenshots/files; Enter or `Ctrl+O`
opens allow-listed paths), **Entidades** (read-only `player` / `nearest ped|car|object` /
`ped|car|object <handle>` inspector), **Comandos** (REPL with history, live suggestion list,
`Tab` completion/cycling, Spectre-rendered output, usage validation and non-modal confirmation
for mutations), **Inspector** (session, state, `env`, `hooks`, `snapshot`), **Errores**
(Eventos filtered to Error). The **Help** overlay (`F1`) is a scrollable Spectre document with
navigation, keys, CLI and command tables; `Esc` closes it.

Only one viewer client is served at a time; closing it lets the host accept a reconnect and
replay the recent ring. `--replay` opens a recorded archive offline in read-only mode (the
header and footer show `REPLAY`, and commands are rejected without touching the game).

## Built-in and local commands

`help [comando]`, `ping`, `plugins [info <id>]`, `player`, `inspect player|nearest <ped|car|object>|<ped|car|object> <handle>`,
`tp <x> <y> <z>` *(mutation)*, `spawn <modelo> [x y z]` *(mutation)*, `hooks`, `env`,
`log tail [n]`, `metrics`, `snapshot [ruta]`, `eval <expresion C#>` *(mutation, opt-in
`GTABRIDGE_DEVCONSOLE_EVAL=1`, arbitrary C# with game privileges; single expression, compiled
out of process with Roslyn and executed on the game thread; F8 confirmation required)*.

Viewer-local commands (never sent to the game):

- `clear` — clears the viewer Eventos view only.
- `export [html|text] [ruta]` — exports the current timeline to a standalone HTML page or
  plain text (default path under `exports\`). `Ctrl+E` exports HTML with the default name.
- `macro <nombre> = <comando...>` — saves a named command line in `macros.json`
  (`macro` alone lists them); `macros` lists; `unmacro <nombre>` deletes;
  `run <nombre>` or `@<nombre>` expands it with the same parser, validation and `F8`
  confirmation. Macros can call built-ins, plugin commands and other macros (depth limit 4).

Mutations are never executed directly from the UI: the viewer asks for `F8` confirmation and
sends `confirmed:true`; the SDK still validates arguments, game state and pointers. For `eval`
the confirmation carries an explicit arbitrary-C# warning, the host refuses it without the
opt-in switch and `confirmed:true`, and the viewer refuses to offer it when the host does not
advertise the `eval` capability. The expression screen (single line, printable ASCII, no
statements/loops/lambdas/IO/process/network/reflection/threading) is not a security sandbox:
only enable eval on a machine and session you control.

## Recording, replay and export

- `--record <archivo>` stores every raw NDJSON wire line received from the game host:
  `hello`, `log`, `event`, `state`, `metric`, `commandResult`, `pong`. The archive is plain
  UTF-8 NDJSON and can be opened later with `--replay <archivo>`.
- `--replay` uses the same parser and view model as the live pipe, shows `REPLAY` in the
  header/footer, keeps commands disabled, and reports malformed or unknown archive lines as
  viewer warnings without crashing.
- `SessionExport` produces a self-contained HTML report (inline dark CSS, summary cards,
  metrics, warnings, escaped timeline table, artifact links) or plain text; every game/plugin
  field is HTML-escaped and nothing is fetched remotely. Artifact entries link to local
  `file:///` paths (`dump.dmp`/`context.txt`/screenshots) and include the crash file list.
- `--record`/`--replay` transcripts include the optional `hello.logDir` and the state
  `artifacts` array, so an offline replay still shows crash folders and plugin artifacts.

## Plugin API (C# 7.3 / net48 safe)

```csharp
using GTABridge;

[PluginInfo(Author = "you", Version = "1.0.0", Id = "MiMod")]
public class MiMod : GTABridge.ViceCity.VCPlugin, IPlugin
{
    public MiMod()
    {
        // Register once when the loader constructs the plugin (not a static PluginInit:
        // that hook belongs to the VCPlugin base type).
        DevConsole.RegisterCommand("mimod", "status", "Show my mod state",
            args => "activo; argumentos=" + string.Join(",", args));
        DevConsole.RegisterPanel("mimod", "status", "MiMod status",
            () => "active peds: 3\nother line");
        DevConsole.PublishArtifact("mimod", "shot1", "screenshot", "Beach shot",
            @"C:\shots\beach.png");
    }

    public void OnTick()
    {
        DevConsole.PublishMetric("mimod/active", 3, "peds");
        DevConsole.Event("mimodTick", "{\"ok\":true}");
    }

    public void OnDraw() { }
    public void Shutdown() { }
}
```

`DevConsole.RegisterCommand(scope, name, summary, handler)` runs on the game thread when the
viewer sends a command; returning a string yields result lines and throwing yields `ok:false`.

A plugin can also contribute a read-only panel to the viewer's **Paneles** section with
`DevConsole.RegisterPanel(scope, name, title, renderer)` (or the no-scope overload), and
publish screenshot/file artifact links with
`DevConsole.PublishArtifact(scope, name, kind, label, absolutePath)` (or the no-scope
overload; publishing the same scope/name replaces the path, max 32 artifacts, kinds such as
`screenshot`/`crash`/`file`). Call both once or as needed in the plugin constructor/methods.

The renderer runs on the game thread while the ~4 Hz state snapshot is collected, so keep it
cheap and non-blocking. Return `\n`-separated lines; the SDK caps panels at 16, lines at 40 and
line length at 200 characters, and turns a throwing renderer into a `panel error: ...` line
instead of disturbing the game. Duplicate or invalid names return `false` and log a warning.

## Protocol and build

The wire contract is UTF-8 NDJSON, protocol version 1 over
`\\.\pipe\GTABridge.DevConsole.<pid>` or the remote TLS transport (`auth`/`authOk`/`authFail`
prelude before `hello`, `hello` with `transport`/`remotePolicy`/optional `logDir` and optional
`eval` capability, `log`, `event`, `state` with optional `panels`/`artifacts`, `metric`, `command`,
`commandResult`, `pong`). See `docs/devconsole.md` and `docs/devconsole-remote.md` at the
repository root for the full contract, threading rules, threat model and verification evidence.

From the repository: `dotnet build tools\DevConsole\GTABridge.DevConsole\GTABridge.DevConsole.csproj -c Release`,
`dotnet test tools\DevConsole\GTABridge.DevConsole.Tests\GTABridge.DevConsole.Tests.csproj -c Release`,
`.\pack-console.ps1`.
