# CrashTest — checking diagnostics in a running game

Test plugin for **Phase 0**. It is not an example mod and does not form part of the SDK: it is used
to verify, with the game in front of you, that a native crash leaves on disk what the diagnostics
system promises to leave.

> **Use it only on a test installation.** Its sole purpose is to close the game.

## What it does

| Key | Action | What should happen |
|---|---|---|
| `Ctrl + F6` | Calls the address `0x00000004` (invalid pointer) | The game dies with `0xC0000005` and `logs\crash-<fecha>\` appears with `dump.dmp`, `context.txt` and `session.log`. In `context.txt` the last breadcrumb is `CrashTest: Ctrl+F6, antes de la llamada a 0x00000004`. |
| `Ctrl + F7` | Writes an `ERROR` | The game **stays alive**; the log has the breadcrumb section dumped by that `ERROR`. |
| `CRASHTEST_AUTO=20` | Crashes by itself 20 s **after the save is loaded** | Same as `Ctrl+F6`, but without pressing anything. |
| `CRASHTEST_AUTO=0` | Crashes in the plugin constructor | Tests the dump without loading a save (see note). |

The keys carry the `Ctrl` modifier on purpose: `F6`/`F7` on their own belong to the vehicle
spawner.

> **`Ctrl+F6` only works with a save loaded**, not in the menu: the SDK tick (`GameTicking`) runs
> inside the game loop, and it does not run in the front-end. If you need to test the dump without
> entering the game, use `CRASHTEST_AUTO=0`, which crashes from the plugin constructor.

## Build

With the SDK already built (`GTABridge\bin\Debug\GTABridge.dll`):

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\Roslyn\csc.exe" `
  /nologo /platform:x86 /target:library /out:CrashTest.net.dll `
  /r:"..\..\GTABridge\bin\Debug\GTABridge.dll" /r:System.Windows.Forms.dll CrashTest.cs
```

## Install

Copy `CrashTest.net.dll` to the plugins folder, along with the rest of the mods:

```
…\Grand Theft Auto Vice City\GTABridge\CrashTest.net.dll
```

On startup, the log should say:

```
[GTABridge]   loaded CrashTest.CrashTestPlugin [1.0.0]
```

## Check the result

1. `Ctrl + F6` inside the game.
2. The process closes. Look in `GTABridge\logs\`:

   ```
   logs\
     crash-2026-12-01_21-00-00\
       dump.dmp        ← real dump (tens or hundreds of KB, never 0 bytes)
       context.txt     ← SDK, build, plugins and breadcrumbs
       session.log     ← copy of the log of that session
   ```

3. `dump.dmp` opens with WinDbg/Visual Studio; `context.txt` can be read without tools.

If `dump.dmp` weighs **0 bytes**, the dump failed: `context.txt` decides between "it could not be
written" and "dbghelp failed" (with the error code). That file is the one to attach in a report,
together with the session log.

## Uninstall

Delete `GTABridge\CrashTest.net.dll` (and `CrashTest.net.pdb` if present). It leaves nothing else.

## Why you cannot "try to see if it crashes" from .NET

An access violation is a *corrupted state exception*: in .NET 4 the runtime lets it escape even if
there is a `try/catch` around the event subscriber. That is why this plugin does not try to catch
anything — it only marks a breadcrumb before the call and lets the SDK's VEH do its job. It is
exactly the same path a real mod crash will follow.
