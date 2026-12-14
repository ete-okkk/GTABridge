# How to report a GTABridge failure

This document exists for a specific reason: **an SDK failure almost never leaves a message**.
The game called a wrong memory address and Windows closed the process with
`0xC0000005` (access violation). In .NET 4 that exception is a *corrupted state exception*:
`try/catch` **does not** catch it, so there is no stack, no message, no clue.

The only thing that survives that closure is what was written to disk **before**. That is why the SDK
writes a log and saves the last actions (breadcrumbs). A report without those files is
"the game closes on me" and cannot be investigated; with them you usually get to the exact line.

---

## 1. First of all: the three files

| What | Where | What it is for |
|---|---|---|
| **Session log** | `<carpeta de plugins>\logs\gtabridge-<fecha>.log` | SDK version, detected build, loaded plugins, warnings and the last actions before the failure |
| **Crash folder** | `<carpeta de plugins>\logs\crash-<fecha>\` | Only if the process died: `dump.dmp`, `context.txt`, `session.log` |
| **Startup trace** | `%TEMP%\GTABridge.startup.log` | Only if the game did not even get to create the log (broken startup) |

If the log does not exist and the trace does, the problem is at startup (loader or working
directory). If neither exists, `GTABridge` did not get to run: the game was launched from a working
directory different from its own, or the `.asi` is missing.

The folder keeps the **last 10** logs; the crash-* are not deleted on their own.

---

## 2. Increase the log detail

By default the log writes `Info`, `Warn` and `Error`. For a report it is worth launching once
with more detail:

```bat
REM from the game folder, in the same console
set GTABRIDGE_LOGLEVEL=Debug
gta-vc.exe
```

To leave it fixed without touching the system, create a `gtabridge.bat` next to `gta-vc.exe` with those
two lines.

---

## 3. Isolate the culprit without deleting anything

Almost all failures are from a mod, not the SDK. There are two switches to separate them in a
single run:

| Variable | Effect |
|---|---|
| `GTABRIDGE_SAFEMODE=1` | Loads the SDK, detects the build, **installs no hooks and loads no plugins**. |
| `GTABRIDGE_DISABLE=MiMod,OtroMod` | Loads everything **except** those plugins. Accepts the `Id` from `[PluginInfo]`, class name or full name. |

Procedure:

1. `GTABRIDGE_SAFEMODE=1` → does it start and play fine?
   - **Yes**: the problem is a plugin or a hook. Continue to step 2.
   - **No**: the problem is the SDK or the installation. Report with the safemode log.
2. `GTABRIDGE_DISABLE=` with half the mods → does the failure disappear? Narrow it down until you find one.
3. With a single mod active, reproduce the failure.

Each skipped plugin leaves an explicit line in the log; it is never skipped silently:

```
WARN  [GTABridge]   skipped MyMod.MyPlugin (disabled by GTABRIDGE_DISABLE (VCTerritory))
```

---

## 4. All environment variables

| Variable | Values | Default |
|---|---|---|
| `GTABRIDGE_LOG` | `0` disables the file | active |
| `GTABRIDGE_LOGLEVEL` | `Trace`, `Debug`, `Info`, `Warn`, `Error` | `Info` |
| `GTABRIDGE_LOGDIR` | alternative path for the logs | `<plugins>\logs` |
| `GTABRIDGE_CONSOLE` | `0` does not open a console window | window open |
| `GTABRIDGE_CONSOLE_STYLE` | `plain` disables ANSI colours, `color` forces them; `NO_COLOR` also disables them | automatic |
| `GTABRIDGE_SAFEMODE` | `1` without hooks or plugins | disabled |
| `GTABRIDGE_DISABLE` | comma-separated list | empty |
| `GTABRIDGE_MINIDUMP` | `0` does not write a dump | dump active |
| `GTABRIDGE_D3D8_OVERLAY` | `1`/`on`/`true` enables the D3D8 overlay; `0`/`off`/`false` forces it off | disabled |
| `GTABRIDGE_ALLOWPATCHEDEXE` | `1` installs hooks even if the `.exe` does not match the reference build | disabled |

---

## 4 bis. "The log says it loads nothing"

If the log contains:

```
WARN  [GTABridge] the executable does not match the reference VC 1.0 EN build
WARN  [GTABridge] ... NO HOOKS and NO PLUGINS will be loaded.
```

it means the SDK **cannot prove** that the executable is VC 1.0 EN (3,088,896 bytes,
PE checksum `0x2F4042`) and, for safety, installs nothing. All the addresses the SDK uses
are absolute addresses of that build: hooking them on another one is the way to end up in a
`0xC0000005` without diagnosis.

It is the normal case of a **patched `.exe`** (no-CD, widescreen, resolution change by
patch): it keeps the addresses and only changes the size/checksum. If you know it is a patched VC 1.0 EN,
launch once with:

```bat
set GTABRIDGE_ALLOWPATCHEDEXE=1
gta-vc.exe
```

And if the game closes, remove that variable before reporting: it is the first thing that is ruled out.

**Do not** use it to "test whether it works" with another version of the game (1.1, Steam, pirated
with another executable): the addresses are different and the failure is guaranteed.

---

## 5. What to attach in the report

Always attach:

- the `gtabridge-<fecha>.log` of the session that failed (not a later session);
- the complete `crash-<fecha>\` folder if it exists (`context.txt` already includes SDK, build, plugins and
  the last breadcrumbs; `dump.dmp` allows seeing the exact stack);
- the `.net.dll` of the mods that were loaded, or their exact version;
- if the failure depends on an action: which key, which menu, which mission, which vehicle.

And **describe the sequence**: "I press F10 in front of the beach, the territory appears, after 2
seconds it closes". A failure reproducible in 3 steps gets fixed; "sometimes it closes" does not.

Do not attach screenshots of the log: it is text and can be searched.

---

## 6. If there is no crash folder

If the process died without leaving `crash-*`, look in `context.txt`… which will not exist. In that case the
log should have the last lines. If the log ends mid-line, the failure was a
`0xC0000005` with no handler: note the last line and the mod that was being used.

If the game **freezes** (does not close), there will be no crash: enable `GTABRIDGE_LOGLEVEL=Debug` and
repeat; the last lines say what was being executed.

---

## 7. How a failure enters the SDK (workflow)

1. **You detect** the failure while playing. Nobody needs to reproduce it at that moment: note
   the time and save the log and the crash folder.
2. **You accumulate**: gather several failures in a list (which mod, which version, which sequence, which
   files). One report per failure, but one submission per batch.
3. **You send the batch**. With the log and `context.txt` it is known which mod, which version and which action.
4. **It is reviewed**: it is reproduced, the wrong address or layout is located and it is fixed.
5. **A new version is published** with the fix. The log of the new session indicates the SDK version,
   so a later report can always be placed in time.

A failure that cannot be reproduced with the log **is not discarded**: it is noted with the version and
watched in case it reappears with more data.

---

## 8. Report template

```
Failure:        (one sentence)
SDK:            (line "[GTABridge] version ..." from the log)
Game/build:     (line "[GTABridge] ... | hooks: N | plugins: N")
Plugins:        (line "[plugins] ...")
Reproducible:   always / sometimes / once
Steps:          1. ... 2. ... 3. ...
Expected:       ...
Happens:        ...
Attachments:    gtabridge-....log, crash-...\, mods .net.dll
Also tested:    safemode=1 (starts / does not start), disable=... (disappears / does not)
```
