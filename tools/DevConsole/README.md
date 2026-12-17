# GTABridge DevConsole 0.1.0

External interactive development terminal for a running **GTABridge** session on
**GTA Vice City 1.0 EN**. It connects to the game through a local named pipe and shows live
logs, game state, plugins, metrics, entity inspection and a command REPL. It is a separate
process (`net10.0 x64`, self-contained in the zip, Terminal.Gui 2.6.0), so `gta-vc.exe` keeps
its `net48/x86` runtime with no new dependencies.

## Install

1. Extract this zip to `<game>\GTABridge\DevConsole\` (for example
   `C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\DevConsole\`).
2. Deploy the SDK runtime (`GTABridge.dll` 1.6.0 or newer) to `<game>\GTABridge\`.
3. Start the game. With the default `GTABRIDGE_CONSOLE_HOST=auto`, the SDK launches
   `GTABridge\DevConsole\GTABridge.DevConsole.exe --pipe GTABridge.DevConsole.<pid>`.

Manual start (connect to an already running session):

```powershell
GTABridge.DevConsole.exe --pid <gta-vc-pid>
GTABridge.DevConsole.exe --pipe GTABridge.DevConsole.<gta-vc-pid>
GTABridge.DevConsole.exe                      # discovers a live session pipe
GTABridge.DevConsole.exe --theme light --ascii
```

Options: `--pipe <name>`, `--pid <pid>`, `--theme dark|light`, `--ascii`, `--unicode`,
`--selftest` (cycles every section and exits), `--help`, `--version`. Theme and Unicode
preference are saved in `%LOCALAPPDATA%\GTABridge\DevConsole\settings.json`; CLI flags win.
Viewer diagnostics go to `%LOCALAPPDATA%\GTABridge\DevConsole\viewer.log`.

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
| `F8` | Confirm a pending mutation (`tp`, `spawn`) |
| `Esc` | Cancel mutation / close help / back to sidebar |
| `Ctrl+K` | Jump to Comandos and focus the input |
| `/` | Search in Eventos (focus text filter) |
| `Q` / `Ctrl+Q` | Quit the viewer (the game keeps running) |

Sections: **Dashboard** (session, game/player state, activity sparkline, alerts, plugins,
metrics), **Eventos** (filterable feed + detail), **Plugins** (loaded plugins, commands,
metrics, recent errors), **Entidades** (read-only `player` / `nearest ped|car|object` /
`ped|car|object <handle>` inspector), **Comandos** (REPL with history, `Tab` completion,
usage validation and non-modal confirmation for mutations), **Inspector** (session, state,
`env`, `hooks`, `snapshot`), **Errores** (Eventos filtered to Error).

Only one viewer client is served at a time; closing it lets the host accept a reconnect and
replay the recent ring. The viewer's own history (10,000 entries) is independent from the
game's log file.

## Built-in commands

`help [comando]`, `ping`, `plugins [info <id>]`, `player`, `inspect player|nearest <ped|car|object>|<ped|car|object> <handle>`,
`tp <x> <y> <z>` *(mutation)*, `spawn <modelo> [x y z]` *(mutation)*, `hooks`, `env`,
`log tail [n]`, `metrics`, `snapshot [ruta]`, `clear` (viewer local view only).

Mutations are never executed directly from the UI: the viewer asks for `F8` confirmation and
sends `confirmed:true`; the SDK still validates arguments, game state and pointers.

## Plugin API (C# 7.3 / net48 safe)

```csharp
using GTABridge;

[PluginInfo(Author = "you", Version = "1.0.0", Id = "MiMod")]
public class MiMod : GTABridge.ViceCity.VCPlugin, IPlugin
{
    public void OnTick()
    {
        DevConsole.PublishMetric("mimod/active", 3, "peds");
        DevConsole.Event("mimodTick", "{\"ok\":true}");
    }

    public void OnDraw() { }
    public void Shutdown() { }

    public static void PluginInit()
    {
        DevConsole.RegisterCommand("mimod", "status", "Show my mod state",
            args => "activo; argumentos=" + string.Join(",", args));
    }
}
```

`DevConsole.RegisterCommand(scope, name, summary, handler)` runs on the game thread when the
viewer sends a command; returning a string yields result lines and throwing yields `ok:false`.

## Protocol and build

The wire contract is UTF-8 NDJSON, protocol version 1 over
`\\.\pipe\GTABridge.DevConsole.<pid>` (`hello`, `log`, `event`, `state`, `metric`, `command`,
`commandResult`, `pong`). See `docs/devconsole.md` at the repository root for the full
contract, threading rules and verification evidence.

From the repository: `dotnet build tools\DevConsole\GTABridge.DevConsole\GTABridge.DevConsole.csproj -c Release`,
`dotnet test tools\DevConsole\GTABridge.DevConsole.Tests\GTABridge.DevConsole.Tests.csproj -c Release`,
`.\pack-console.ps1`.
