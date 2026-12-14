# Installing GTABridge in GTA Vice City

> For the player: what to copy and where. To **create** a mod, [`build.md`](build.md) §7.

---

## 1. Requirements

| | |
|---|---|
| Game | GTA Vice City **1.0 EN** — `gta-vc.exe` of 3,088,896 bytes. The Steam version and the *re-release* do not work. |
| Runtime | .NET Framework **4.8** (Windows 10/11 already includes it). |
| Loader | Ultimate ASI Loader. The VC installation already includes `vorbisFile.dll`, which loads every `*.asi` in the root: nothing else has to be installed. |

The SDK checks the executable on startup. If it is not exactly VC 1.0 EN it **installs no hooks and
loads no plugins**, and says so in the log: it is intentional, because the addresses are taken from
that binary and on another build the game crashes silently.

---

## 2. Installation

```
Grand Theft Auto Vice City\
├── gta-vc.exe
├── vorbisFile.dll                 ← Ultimate ASI Loader (it already came with the game)
├── GTABridgeLoader.asi               ← 1. the loader
└── GTABridge\                    ← 2. the runtime and the mods
    ├── GTABridge.dll
    ├── EasyHook.dll
    ├── EasyHook32.dll
    ├── EasyLoad32.dll
    ├── System.Buffers.dll
    ├── System.Collections.Immutable.dll
    ├── System.Memory.dll
    ├── System.Numerics.Vectors.dll
    ├── System.Runtime.CompilerServices.Unsafe.dll
    ├── MiMod.net.dll              ← 3. your plugins
    └── logs\                      ← 4. created on its own
```

1. Copy **`GTABridgeLoader.asi`** to the game root, next to `gta-vc.exe`. If you use the NuGet
   package, `dotnet build -t:Deploy` copies it for you (it travels inside `GTABridge.VC`); the rest is
   a manual installation.
2. Copy the **`GTABridge\`** folder with `GTABridge.dll`, `EasyHook*.dll` and the `System.*.dll`.
   If you install an already compiled mod, all of that comes in its zip; if you build it yourself,
   `dotnet build -t:Deploy` leaves it there (see [`build.md`](build.md) §3).
3. Put the plugins **in that same folder**, named **`X.net.dll`** (the loader only reads
   `*.net.dll`, in addition to `*.cs`/`*.vb` sources that it compiles on the fly).
   The `.cs` sources on the fly use **Roslyn** if the machine has Visual Studio or the .NET SDK
   (they support modern C#); if not, they are compiled with the Framework compiler (C# 5) and the log
   warns with the line `in-memory C# compiler: …`. To force a specific compiler:
   `set GTABRIDGE_CSC=C:\ruta\a\csc.exe`.
4. Launch **`gta-vc.exe` from its folder** (double click; a shortcut whose working directory is
   another one will not do, because the loader resolves `GTABridge\` relative to it).

---

## 3. Checking that it started

A console opens and a log is written to `GTABridge\logs\gtabridge-<fecha>.log`. The header should
look like:

```
[GTABridge] version 1.0.0 | fingerprint: exact
[GTABridge] VC 10en | C:\...\gta-vc.exe | hooks: 10 | plugins: 2
[GTABridge]   loaded MiMod
```

| Line | Meaning |
|---|---|
| `hooks: 10` | The SDK events are hooked. Correct. |
| `hooks: 0` | The `.exe` is not VC 1.0 EN (or the *fingerprint* does not match): **nothing is installed**. |
| `plugins: N` | Plugins loaded. `0` with a `*.net.dll` in the folder: the log says why it was skipped (wrong game, higher `MinSdk`, disabled `Id`…). |

If the `.exe` is VC 1.0 EN but patched (no-CD, widescreen…), the SDK refuses by default. It can be
allowed explicitly with `GTABRIDGE_ALLOWPATCHEDEXE=1`, accepting the risk.

---

## 4. Frequent problems

| Symptom | Cause / solution |
|---|---|
| The console appears **empty** | Look at `%TEMP%\GTABridge.startup.log`: it says whether `Init` got to run. If it does not exist, the problem is the loader or the working directory. |
| `hooks: 0` | The executable is not VC 1.0 EN. There is nothing to fix in the SDK. |
| The plugin does not appear in the list | Check the name (`X.net.dll`), that it is in `GTABridge\` and the `Game`/`MinSdk` of `[PluginInfo]`. |
| `Access denied` when deploying | `gta-vc.exe` is open: close it before copying. |
| The game crashes on startup | Launch with `GTABRIDGE_SAFEMODE=1` (no hooks and no plugins). If it starts that way, a plugin is to blame: bisect with `GTABRIDGE_DISABLE=Id1,Id2`. |
| Crash with the *Windowed Mode* mod when changing resolution | The D3D8 overlay is disabled by default; if you enabled it, remove it (`GTABRIDGE_D3D8_OVERLAY=0` or `d3d8_overlay.off` next to `GTABridge.dll`). The rest of the SDK keeps working. |

Useful environment variables (all optional):

| Variable | Effect |
|---|---|
| `GTABRIDGE_LOGLEVEL=Debug` | More detail in the log (`Trace`/`Debug`/`Info`/`Warn`/`Error`). |
| `GTABRIDGE_LOG=0` | Does not write the log to a file. |
| `GTABRIDGE_CONSOLE=0` | Does not open the console. |
| `GTABRIDGE_CONSOLE_STYLE=plain\|color` | Console presentation: `plain` without ANSI colours, `color` forces them; `NO_COLOR` also disables them. |
| `GTABRIDGE_SAFEMODE=1` | Installs no hooks and loads no plugins. |
| `GTABRIDGE_DISABLE=Id1,Id2` | Skips those plugins (by `[PluginInfo(Id=...)]` or class name). |
| `GTABRIDGE_MINIDUMP=0` | Does not generate minidumps. |
| `GTABRIDGE_ALLOWPATCHEDEXE=1` | Allows a patched `.exe` with the same addresses. |
| `GTABRIDGE_D3D8_OVERLAY=1` | Enables the Direct3D 8 overlay (**disabled by default**; accepts `0`/`off`/`false` to force it off). See `D3D8Overlay.md`. |

Logs live in `GTABridge\logs\` (the last 10 are kept). On a native crash (`0xC0000005`),
`logs\crash-<fecha>\` is created with `dump.dmp`, the session log and the *breadcrumbs*; to report it
follow [`reportar-bug.md`](reportar-bug.md).

---

## 5. Uninstall

Delete `GTABridgeLoader.asi` and the `GTABridge\` folder. Nothing else in the game is touched.
