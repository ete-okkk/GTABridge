# Debugging a GTABridge plugin

A native AV (`0xC0000005`) is **not caught by `try/catch`** in .NET Framework 4 (rule 13 of
[`gotchas.md`](gotchas.md)). That is why the SDK is designed to leave a trail before the process
dies: log, breadcrumbs and minidump. This guide covers both routes: the debugger for logic and
the artifacts for the native fault.

## 0. Before touching the debugger

1. **Build in `Debug` and deploy**: the `.pdb` files of `GTABridge.dll` and your `X.net.dll` are copied to
   the plugins folder. Without them, the debugger only shows addresses.
2. **Start the game from its folder** (not from another working directory): that way it finds
   `models/`, `audio/` and the `GTABridge` folder.
3. **Confirm the SDK loaded**. In `GTABridge\logs\gtabridge-<date>.log` there must be the header with
   the version, the `exact` fingerprint and the list of plugins. If nothing appears, look at
   `%TEMP%\GTABridge.startup.log` (startup trace, rewritten on every start).

```powershell
# Normal loop: build, deploy and relaunch on save
.\dev.ps1

# Only build/deploy (without launching the game)
.\dev.ps1 -Once -NoLaunch

# Start with the automatic smoke
.\dev.ps1 -Once -Smoke

# Guided smoke: checklist + save/load evidence, cutscene and Wasted/Busted
$env:GTABRIDGE_SMOKE = 'guided'
.\dev.ps1
```

## 1. Attaching Visual Studio

**Option A — attach to an already running game** (works for `OnTick`, `OnDraw`, keys and events that
happen after loading a save game):

1. Start `gta-vc.exe` normally.
2. In Visual Studio: *Debug → Attach to Process…* → `gta-vc.exe`.
3. In *Attach to* choose **Managed (v4.x)**. If you also need to see the native frame that called
   the wrapper, choose **Managed + Native** (the `gta-vc.exe` functions will show up without names:
   the 2003 binary does not ship symbols).

**Option B — launch it from Visual Studio** (to stop in the constructor or in `PluginInit`):

1. Project properties → *Debug* → *Start external program* = `...\gta-vc.exe`,
   *Working directory* = the game folder.
2. *Debug → Start Debugging*.

If the CLR starts inside the native process before VS attaches, use the explicit trick in
the plugin constructor (or on the first line of `OnTick`):

```csharp
#if DEBUG
if (!System.Diagnostics.Debugger.IsAttached)
    System.Diagnostics.Debugger.Launch();   // choose the VS instance in the dialog
#endif
```

> `Debugger.Launch()` opens a dialog every time. Guard it with your own environment variable
> (`if (Environment.GetEnvironmentVariable("MIMOD_DEBUG") == "1")`) so as not to bother the rest of
> the team.

**Just My Code**: leave it enabled. Disabling it puts the whole runtime and marshalling on the stack and
makes an `OnTick` unreadable. You only need it if you are debugging inside the SDK and want to see the
frames of `Memory.CallFunction`.

## 2. Where to put breakpoints

| What | Where | Note |
|---|---|---|
| Per-frame logic | `OnTick` | Fires ~30 times/s: put the condition in the key `if`, not a loose breakpoint |
| HUD | `OnDraw`/`DrawHud` | Same: break only when `Game.Input.IsKeyJust(...)` is true |
| Startup | Plugin constructor, `PluginInit` | Runs only once, before there is a session |
| Events | Handler of `GameEvents.Wasted`, `RestartGame`… | Useful for save/cutscene |
| Native wrapper | The `GTABridge.ViceCity` method it calls | Check the pointers first: a `null` here is an AV, not an exception |

A breakpoint in `OnTick` **freezes the game**, not the console. If the game stays black with the
debugger stopped, that is expected: press *Continue*.

## 3. When the fault is a native AV

The debugger stops with `0xC0000005` and a stack without names. For it to stop **at the exact point**
(and not only when Windows kills the process):

- *Debug → Windows → Exception Settings → Win32 Exceptions* → check
  `0xC0000005 Access violation`.
- With *Managed + Native* you will see the last native frame; with managed only, the last C#
  wrapper that called.

The investigation order is always the same:

1. **Read the breadcrumb**. The log and `context.txt` keep the last ~200 actions with the plugin and the
   function. The last line is what was being attempted when it died.
2. **Validate the pointer before calling again**: `Memory.IsReadable(ptr, size)`,
   `Memory.IsValidPointer(ptr)`, `Memory.TryReadPointer(...)`. Do not wrap the call in
   `try/catch`: it does not help and it hides the next fault.
3. **Add the missing breadcrumb** (`Diagnostics.Breadcrumb("MiMod: ...")`) before the
   dangerous call and repeat. One breadcrumb per native call, not per line.
4. If the fault is in a layout (offset/size/vtable), check it against
   [`cobertura-vc.md`](cobertura-vc.md) and the method in [`verificacion.md`](verificacion.md).

## 4. Minidump and crash artifacts

With `GTABRIDGE_MINIDUMP` enabled (by default), an AV leaves in `GTABridge\logs\` a folder
`crash-<YYYYMMDD-HHMMSS>\` with:

| File | Content |
|---|---|
| `dump.dmp` | Minidump with stacks, modules and the exception record |
| `session.log` | Copy of the session log (not lost when the process dies) |
| `context.txt` | Version, fingerprint, loaded plugins and breadcrumbs in text |

To analyse it: *File → Open → File* in VS, or `windbg -z dump.dmp`. Select
**managed debugging** if the fault is in C#; the native stack needs mixed mode.
The dump is `MiniDumpNormal`: you have stacks and modules, but **not** full memory, so the
locals may be missing. That is what the breadcrumb and the log are for, not the dump.

`GTABRIDGE_MINIDUMP=0` disables writing if another debugger is already attached or if the disk is
full.

## 5. Bisection without deleting files

| Variable | Effect |
|---|---|
| `GTABRIDGE_SAFEMODE=1` | Loads the SDK but **installs no hooks or plugins**. Separates "the SDK fails" from "a mod fails" |
| `GTABRIDGE_DISABLE=MiMod,OtroMod` | Skips those plugins (by `Id` or class name). The rest loads normally |
| `GTABRIDGE_TRACE_OPCODES=1` | Breadcrumb with the opcode number before each `GTABridge.Gameplay` command: the dump/log says **which opcode** went down, not just which method |
| `GTABRIDGE_LOGLEVEL=Debug` | Adds settings, hooks and loading detail |
| `GTABRIDGE_LOGLEVEL=Trace` | Everything; useful for seeing the exact order of events |
| `GTABRIDGE_LOG=0` | No file (console only) |
| `GTABRIDGE_LOGDIR=<path>` | Changes the log folder |
| `GTABRIDGE_CONSOLE=0` | Does not open the SDK console |
| `GTABRIDGE_CONSOLE_STYLE=plain\|color` | Disables or forces ANSI/VT console colours (`NO_COLOR` also disables them) |
| `GTABRIDGE_ALLOWPATCHEDEXE=1` | Allows installing hooks with an executable that does not match the fingerprint (diagnosis only) |

Start with `GTABRIDGE_SAFEMODE=1`. If it does not fail in safe mode and does with a single plugin, the culprit is
identified without touching the game. The log says which plugins were skipped and why.

## 6. Frequent failures and what to look at

| Symptom | Probable cause | Where to look |
|---|---|---|
| The game starts but the SDK does nothing | Different fingerprint (not VC 1.0 EN) or `.asi` not loaded | Log header and `%TEMP%\GTABridge.startup.log` |
| `MiMod` does not appear in the log | The DLL is not called `MiMod.net.dll`, `MinSdk` is higher or a dependency skips it | `PluginsLoader` log |
| `MissingMethodException` on load | Plugin built against a newer SDK than the deployed one | Rebuild the mod **with** `-t:Deploy` (copies `GTABridge.dll`) |
| No HUD or keys | The plugin does not implement `IPlugin` or it was disabled at runtime | Log and `GameEvents.IsPluginEnabled` |
| Hang on save/load or in a cutscene | Poorly exercised path; breadcrumb of the last event | Log + guided smoke |
| Works without a debugger and fails with it | Timing change: the bug is a race | `Trace` log, not the debugger |
| The console does not show up | `GTABRIDGE_CONSOLE=0` or the game was launched without a console | Environment variable |

## 7. What to attach to a report

Follow [`reportar-bug.md`](reportar-bug.md): log version, mod + other plugins, steps, expected vs
actual, reproducibility and the full `crash-*` folder (or the log and `context.txt`). Without that, an AV is
"it blows up on my machine" and there is nothing to investigate.
