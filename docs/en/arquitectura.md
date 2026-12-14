# Architecture and project status

> Working document for GTABridge agents and maintainers.
> The essentials (map, commands and hard rules) are in [`AGENTS.md`](../AGENTS.md); the known
> traps, in [`gotchas.md`](gotchas.md); the class-by-class coverage with offsets and
> addresses, in [`cobertura-vc.md`](cobertura-vc.md).

## 1. Repo map (do not waste time exploring)

```
GTABridge.sln / GTABridge.Managed.slnf
GTABridge/                 ← the SDK (net48, x86, SDK-style)
  Base/                    ← Memory, PluginsLoader, SourceCompiler, *Plugin, events, Game facade, math
  ViceCity/                ← hand-written VC classes
  SanAndreas/  III/        ← empty and FROZEN (not touched)
  Generated/ViceCity/      ← offset partial classes (generated; do not edit by hand)
GTABridgeLoader/              ← C++/CLI, DllMain → thread → GTABridge.Main.Init (DO NOT CHANGE without reason)
VCVBExample/ IIIExample/ SAExample/                           ← legacy/frozen (outside the .slnf)
docs/                      ← documentation (index in AGENTS.md)
docs/web/                  ← static API web; CI publishes it on GitHub Pages
docs/arquitectura.md       ← this document
docs/cobertura-vc.md       ← offsets and addresses per class (ground truth)
docs/gotchas.md            ← hard rules and confirmed traps
docs/verificacion.md       ← verification method against gta-vc.exe
docs/compatibilidad.md     ← builds, OS, ASI, Windowed Mode
docs/herramientas.md       ← tests, smoke and internal generators (not published)
docs/depuracion.md         ← attach, breakpoints, native AV, minidump
PLAN.md                    ← what is done and what comes next (phases 1–5)
Directory.Build.props      ← common properties (net48, x86, C# 7.3, version) and GameFolder
Directory.Build.targets    ← `Deploy` target of the repo mods (only path to the game folder)
dev.ps1                    ← dev loop: watch, compile, deploy and relaunch the game
pack.ps1 / release.ps1     ← NuGet packages; tests + installable zip (+ tag / release draft)
packaging/                 ← packages csproj; packaging/GTABridge.VC/build/ = props/targets of the .nupkg
templates/gtabridge-plugin/ ← `dotnet new gtabridge-plugin` template (source of the templates package)
GTABridge.Tests/           ← xUnit tests outside the game (net48, x86)
GTABridge.Smoke/           ← in-session verification plugin (GTABRIDGE_SMOKE=1/guided, F7)
tools/Generator/           ← generates GTABridge\Generated from spec JSON (net8; outside the .slnf)
tools/CommandGen/          ← generates the GTABridge.Gameplay catalogue (net8; outside the .slnf)
.github/workflows/ci.yml   ← CI: build + tests + docs up to date + Generated up to date + packages
.github/workflows/pages.yml ← publishes docs/web on GitHub Pages (when the repo is public)
local.props                ← machine overrides (gitignored, see local.props.example)
```

**Boot flow:** `GTABridgeLoader.dll` (injected) → `GTABridge.Main.Init()` → `PluginsLoader` (reads `<folder>\*.net.dll`, `*.cs`, `*.vb`) → `PluginInit()` 1× per base type → ctor of each plugin → tick hook → `GameTicking` event.

**Real deployment (important):**
- **A single variable**: `GameFolder` = `GTABRIDGE_GAME_FOLDER` or `local.props` (root, gitignored). It is the **plugin folder** (`<game>\GTABridge`), not the game root.
- `Build` **does not** touch the game; `Deploy` copies (`dotnet build -t:Deploy`). The runtime (`GTABridge.dll` + `EasyHook*` + `System.*`) is deployed once, from `GTABridge`; each plugin copies its `X.net.dll` and the freshly compiled copy of `GTABridge.dll`.
- The game loads `*.net.dll` (convention: **the precompiled plugin must be called `X.net.dll`**), or `.cs`/`.vb` sources compiled on the fly.

---

## 2. Building (mandatory reading)

The managed projects (`GTABridge` and the development tools) are **SDK-style**
(`Microsoft.NET.Sdk`): the `.cs` are included on their own,
the dependencies are `PackageReference` and no machine path remains in the repo.

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + mods + tests + smoke (Debug)
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet build GTABridge.Managed.slnf -t:Deploy    # builds and copies to GameFolder
.\dev.ps1                                         # watch + compile + deploy + relaunch the game
.\pack.ps1                                        # NuGet packages in artifacts\ (Phase 2)
dotnet test GTABridge.Tests\GTABridge.Tests.csproj # tests outside the game (Phase 3)
dotnet run --project tools\Generator              # regenerates GTABridge\Generated\ViceCity
dotnet run --project tools\Generator -- --check   # fails if Generated/ is not up to date (CI)
dotnet run --project tools\CommandGen             # regenerates the GTABridge.Gameplay catalogue
dotnet run --project tools\CommandGen -- --check  # fails if the catalogue is not up to date (CI)
.\release.ps1 -Version 1.0.0                       # tests + packages + zip (Phase 3)
```

- **`GTABridge.Managed.slnf`** = the solution without `GTABridgeLoader` (C++/CLI). It is what is built
  with `dotnet build`; the loader still needs VS MSBuild (below).
- **Two different `Deploy`, same contract:** the **repo** mods use the one from
  `Directory.Build.targets` (`GTABridgeDeploy=true`); an **external** mod that references the
  `GTABridge.VC` package uses the one from `packaging/GTABridge.VC/build/GTABridge.VC.targets`, which
  also forces `X.net.dll` and copies the full runtime. Do not duplicate one inside the other.
- **`pack.ps1`** compiles `GTABridge` in Release with XML documentation and packages
  `GTABridge.VC` + `GTABridge.VC.Templates`. The template lives in `templates/gtabridge-plugin/`
  and is tested with `dotnet new install .\artifacts\...nupkg`; the generated project brings a
  local source `..\artifacts` that is only added if the folder exists (the SDK is not yet on
  nuget.org).
- **`Deploy`** is the only path to the game folder and **is not** run when compiling. Destination:
  `GameFolder` = environment variable **`GTABRIDGE_GAME_FOLDER`** or `local.props` at the root (gitignored;
  copy from `local.props.example`). It points to the **plugin folder** (`<game>\GTABridge`).
  Without either of the two, `Deploy` fails with a clear message (there are no hardcoded paths).
- **The .NET Framework 4.8 targeting pack IS installed** (VS 18 brings it), so **you do NOT need
  `TargetFrameworkRootPath`**. *Only if on another machine the pack is missing* (`MSB3644`): install the
  .NET 4.8 *Developer Pack* or add the `Microsoft.NETFramework.ReferenceAssemblies.net48` package
  + `/p:TargetFrameworkRootPath=...\build\`.
- **Visual Studio**: if the VS MSBuild/IDE does not have the **.NET SDK** component, it does not resolve
  `Microsoft.NET.Sdk` (`MSB4236` / `El SDK "Microsoft.NET.Sdk" especificado no se pudo encontrar`) → use
  **`dotnet build`** (or install that component from the VS Installer). On this machine the system `dotnet`
  does resolve it; VS `msbuild` needs that component (or `MSBuildSDKsPath`, see `docs/build.md`).
- **`dev.ps1`** is the dev loop (Phase 8): it compiles, watches
  `*.cs/*.csproj/*.props/*.targets/*.config/*.resx/*.slnf` (ignores `bin`, `obj`, `.git`, `docs`) and,
  after a debounce, recompiles, **closes `gta-vc.exe` before copying** (it keeps the DLLs locked),
  deploys and relaunches. It derives the executable from the parent folder of `GameFolder`.
  `-Once -NoLaunch` for CI/tests, `-NoRestart` to close the game by hand (Enter retries the
  deploy) and `-Smoke` to start with `GTABRIDGE_SMOKE=1`.
- Build, deployment and known problems detail: **`docs/build.md`**.
- Versioning: `<Version>` lives in `Directory.Build.props` (`AssemblyVersion` stays at
  `1.0.0.0` on purpose, versioning contract of `PLAN.md` §5). See
  [`../PLAN.md`](../PLAN.md).
- `IIIExample/` and `SAExample/` are **frozen**: they remain old-style and do not enter the
  `.slnf` or CI; they are not compiled or touched.

### Building the loader (`GTABridgeLoader` → `GTABridgeLoader.asi`)

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $MSB GTABridgeLoader\GTABridgeLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 `
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 `
  /p:OutDir="$env:TEMP\opencode\loader\" /v:minimal /nologo
```

- The vcxproj brings `PlatformToolset=v141` and SDK `10.0.17763.0`, **neither of the two installed** → they have to be passed by hand (there is only `v145` and `10.0.26100.0`). `OutDir` too, because the project's is `D:\GTAVC\` and D: does not exist (benign MSB8029 warning).
- `/clr` needs `mscoree.lib` → **do not generate it or fake it**: it is in `C:\Program Files (x86)\Windows Kits\NETFXSDK\4.8\Lib\um\x86\mscoree.lib` (exports `__CorDllMain@12`, exactly what the CRT asks for). The vcxproj references it with the `NetFxSdkUm` property (override: `/p:NetFxSdkUm=<dir>`).
- Verification: `dumpbin /imports GTABridgeLoader.asi` → `mscoree.dll … _CorDllMain` **by name** (hint 76 = the real export of `SysWOW64\mscoree.dll`), so it resolves at runtime.

**✅ The csproj are SDK-style: adding a `.cs` under `GTABridge\` (or the mod) compiles on its own.**
You no longer have to register `<Compile Include="..." />` by hand (it was the step that Phase 1 removed).

### Installing into the game (VC)

The game already brings **Ultimate ASI Loader** (`vorbisFile.dll`, it looks for `*.asi` in the root), so the loader goes as `.asi` in the root. `GTABridgeLoader.asi` does `Assembly.LoadFrom("GTABridge\GTABridge.dll")` **relative to the working directory**, and `Main.Init` takes that same folder as the plugin folder → everything goes together:

```
C:\Program Files (x86)\Grand Theft Auto Vice City\
├── GTABridgeLoader.asi                    ← from %TEMP%\opencode\loader\ (or the build OutDir)
└── GTABridge\
    ├── GTABridge.dll                   ← GTABridge\bin\Debug\
    ├── MiMod.net.dll                   ← your plugin (EVERY .net.dll here is loaded)
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.{Buffers,Collections.Immutable,Memory,Numerics.Vectors,Runtime.CompilerServices.Unsafe}.dll
```

- You have to **launch `gta-vc.exe` from its folder** (double click): if the CWD does not contain `gta-vc.exe`, `Managed()` leaves the path empty and boot blows up.
- Verification: `Main.Init` prints `[GTABridge] VC 10en | <path> | hooks: N | plugins: 1` + `loaded MiMod`. **`hooks: 0` = `GameEvents` did not hook** (build other than 1.0 EN) and the events will not fire.
- Boot/load errors go to the same console via `PluginEventsManager.Report`.
- **The console is opened by `Main.Init` (`EnsureConsole`) at the beginning, before any write**, not by the plugin: .NET caches `Console.Out` on its first use with the then-current handle, so a single message written while there is still no console (e.g. the "events not installed" of `GameEvents.Install`, which runs before building the plugins) leaves **all** the output — banner included — stuck to a dead handle, and it stays empty even if a plugin calls `AllocConsole()` afterwards (real bug: empty console in a session).
- Boot trace to file: `%TEMP%\GTABridge.startup.log` (deleted on every boot) → it says whether `Init` ran and how far. **If the console comes out empty, look at that file**: it does not exist = `Init` did not run (loader/CWD); it exists = the failure is there.

### Diagnostics and bisection (`Base/Diagnostics.cs`, Phase 0)

- **File log**: `<plugins folder>\logs\gtabridge-<date>.log` (one per session, the last 10 are kept). Levels `Trace/Debug/Info/Warn/Error`. `AutoFlush` on each line → it survives an AV. `Diagnostics.Info/Warn/Error/Debug/Trace`; `Error` also **dumps the breadcrumbs**.
- **Plugin prefix**: each line and breadcrumb comes out with `[Id]` (the `Id` of `PluginInfo` or the class name). The context is *thread-static* and the SDK sets it when building the plugin, in `OnTick`/`OnDraw`/`Shutdown` and around each `GameEvents` subscriber; it does not change the `Diagnostics` signature. `Diagnostics.PluginContext` exposes it read-only.
- **`Diagnostics.Once(key, level, message)`**: writes the first occurrence and counts the following ones (unique key per notice); `OnceCount` queries the total and `ResetOnce` clears it. The crash `context.txt` lists the repeats as «Suppressed repeats».
- **Breadcrumbs** (`Diagnostics.Breadcrumb("X: PlaceMarker")`): ring buffer of 200 in memory, dumped to the log on `Error`/crash. Rule 13: **mark BEFORE** every native call that may AV; an AV is not caught by `try/catch` in .NET 4, so the breadcrumb is the only proof.
- **Minidump**: `AddVectoredExceptionHandler` + `dbghelp!MiniDumpWriteDump` (without touching the loader) → `logs\crash-<date>\{dump.dmp, session.log, context.txt}`. **Solved trap**: the `ExceptionParam` of `MiniDumpWriteDump` is **`MINIDUMP_EXCEPTION_INFORMATION`** (ThreadId + `EXCEPTION_POINTERS*` + `ClientPointers=0`), **not** an `EXCEPTION_POINTERS`; passing the wrong struct gives `FALSE` + `ERROR_PARTIAL_COPY` (299) and a 0-byte `dump.dmp`. Also the dump is done **in an auxiliary thread** with a bounded wait (20 s): in the VEH thread dbghelp fails.
- **Switches** (read once in `Diagnostics.Init`, all optional): `GTABRIDGE_LOG=0`, `GTABRIDGE_LOGLEVEL`, `GTABRIDGE_LOGDIR`, `GTABRIDGE_CONSOLE=0`, `GTABRIDGE_CONSOLE_STYLE=plain|color` (console presentation; `plain` disables ANSI colours, `color` forces them; `NO_COLOR` also disables them), `GTABRIDGE_SAFEMODE=1` (no hooks or plugins), `GTABRIDGE_DISABLE=Id1,Id2`, `GTABRIDGE_MINIDUMP=0`, `GTABRIDGE_ALLOWPATCHEDEXE=1`, `GTABRIDGE_D3D8_OVERLAY` (the D3D8 overlay is **disabled by default**; `=1`/`on`/`true` or the `d3d8_overlay.on` marker enable it).
- **Console presentation (`Base/ConsolePresentation.cs`).** The window created by `Main.EnsureConsole` gets the title `GTABridge <version> - GTA Vice City`, a 2000-row scrollback buffer, an ASCII banner and ANSI/VT colours for timestamp, level and `[Id]` prefix; the file log does not change. When output is redirected, the host rejects `ENABLE_VIRTUAL_TERMINAL_PROCESSING`, `NO_COLOR` exists or `GTABRIDGE_CONSOLE_STYLE=plain`, it writes plain text.
- **`GTABRIDGE_TRACE_OPCODES=1`** leaves a breadcrumb with the opcode number before each command
  of `ScriptCall` (native AV diagnostics; off by default because it costs one string per
  call). It can also be enabled on the fly with `ScriptCall.TraceOpcodes = true`.
- **Fingerprint gate** (plan §2.4): if `GameInfo.Version == ViceCity10en` but `!IsFingerprintExact` → **it installs no hooks or loads no plugins** and says so in the log. A patched `.exe` (no-CD/widescreen) keeps the addresses: it is allowed with `GTABRIDGE_ALLOWPATCHEDEXE=1` (explicit warning). Another build: never.
- **Manifest**: `PluginInfo` accepts `Id`, `Name`, `Game`, `MinSdk`, `Description` and `Hotkeys` (all optional; `[PluginInfo(Author, Version)]` still works). The rules live in `PluginManifest.GetSkipReason(type, game, out reason)` (public and tested); `PluginsLoader` **always warns** about what it omits, never silently. `Hotkeys` only documents the keys and makes the loader warn at boot if two plugins declare the same one.
- `PluginInfoAttribute` **cannot** have the same name as a delegate type/field in the same scope (`CS0102`).
- Tests outside the game: `%TEMP%\opencode\phase0\Phase0Test.cs` (45 checks: log/levels/rotation, breadcrumbs, dedupe, manifest, `Main.Init` in safemode, real dump forcing an AV). It is compiled with Roslyn csc `/platform:x86` **copying all the `.dll` from `bin\Debug`** next to the `.exe` (otherwise, `FileNotFoundException`).
- Doc for the modder: `docs/reportar-bug.md` (what to attach, how to raise the log level, how to bisect).
- Diagnostic test plugin: `tools/CrashTest/` (`CrashTest.net.dll`). `Ctrl+F6` in a session forces a native AV; `CRASHTEST_AUTO=0` forces it from the constructor (without loading a save game, because `GameTicking` **does not run in the menu**). Verified in a session: `0xC0000005` → `logs\crash-*\` with a real `dump.dmp` (~366 KB), `context.txt` with breadcrumbs and `session.log`.

---

## 3. Conventions for writing code here

- **Classes per game**: `namespace GTABridge.ViceCity` / `.III` / `.SanAndreas`. Root `GTABridge` (`Memory`, `Scripting`, `Main`, attributes).
- **Entities = `partial class` with `public int BaseAddress`** + ctor `(IntPtr)`. Two halves:
  - `ViceCity/CPed.fields.cs` (hand) and `Generated/ViceCity/CPed.Fields.cs` (offsets) → **the generated one uses `// Name at offset 0xNN`, const `_Size`, and `MethodImpl(AggressiveInlining)` on each getter/setter**. Respect that exact pattern.
  - **`Generated/` is not edited by hand**: the type lives in `tools/Generator/spec/<Type>.json` and is regenerated with `dotnet run --project tools\Generator`; CI runs `-- --check` and fails if there is a diff. Spec format in `tools/Generator/README.md`.
  - Native methods: `[UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate void X(IntPtr _this, ...)` and call with `Memory.CallFunction<...>(0xADDRESS)((IntPtr)BaseAddress, args)`. `Cdecl` when there is no `this`.
- **Events**: each game base has `public static event GameTickingHanlder GameTicking;` and you subscribe with `GameTicking += MiTick;` in the plugin ctor.
- **Raising events**: ALWAYS `PluginEventsManager.SafeInvoke(GameTicking)` (never `?.Invoke()`): it isolates exceptions per subscriber.
- **Hooks**: `Memory.HookEx(addr, delegate)` and call the original with `handle.GetOriginal<T>()()`. `Memory.Hook()` (legacy) does not give access to the original.
- **Plugin attributes**: `[PluginInfo(Author=..., Version=...)]`, `[PluginOptions(OwnThread = false)]` (honoured today: no attribute = own thread).
- Plugin ctor: `(string[] cmdLine)` or no parameters.

## 4. Phase status (A-D)

### Phase A — Multi-version addresses *(blocks everything else)*
- [x] `GameInfo`: detect game + build (III/VC/SA, 10en/11en/Steam) by checksum/bytes, not by a single byte like `GameVersion`.
      Done: exe name → game; probe `RVA 0x267BED` (byte read from the **file**, never from the process memory) → VC build; fingerprint (size 3.088.896 + PE CheckSum `0x2F4042`) as confirmation (`IsFingerprintExact`). `GameInfo.DetectFrom(path)` allows detecting builds outside the process (tests/tools).
      *(Later decision: VC 1.0 EN is the only supported build; the multi-build detection and the III/SA probes are frozen with the rest of III/SA.)*
- [x] Offset database per build (embedded JSON) with access by symbol: `Addr.Get("CPed::FindPlayerPed")`.
      Done: `GTABridge/Base/offsets.json` (embedded resource, accepts `//` comments), own 2-level parser without external dependencies (it avoids binding failures inside the game). `ViceCity10en` table with 72 symbols. API: `Addr.Get/TryGet/GetOrDefault/Current/ActiveTable`; the table is chosen by `GameInfo.Version` with fallback to the game default.
- [ ] Migrate **all** the hardcoded addresses of `ViceCity/`, `Generated/`, `*Plugin.cs` and `Scripting` (e.g. `ScriptSpace 0x821280`, `ProcessOneCommand 0x44FBE0`, tick `0x405FA0`).
      **Decision: discarded for now** — the SDK will use only `gta-vc.exe` 1.0 EN, so the addresses stay hardcoded. `Addr.Get` is left ready for when this task is reopened.
- [ ] `SignatureScanner` (AOB with `?`) as fallback for unknown builds.

### Phase B — plugin-sdk events
- [x] Catalogue in `PluginEventsManager` (or `GameEvents`): `InitGame`, `GameTick` (already exists), `Draw`/`DrawAfterFade`, `ProcessScripts`, `MissionStart/End`, `Wasted/Busted`, `Keyboard(key, up)`, `PreReset/PostReset` (D3D), `ExitGame` (free hooks).
      Done: `GTABridge/Base/GameEvents.cs` (static class `GameEvents`), installed by `Main.Init` **only if** `GameInfo` says VC 1.0 EN.
      Addresses (10en) verified twice: against plugin-sdk's `meta/*.h` and against the disassembly of `gta-vc.exe` (`dumpbin /disasm`).
      | Event | Hook (function entry, cdecl) | Moment |
      |---|---|---|
      | `InitGame` | `InitialiseGame` 0x4A5C40 | after (new game) |
      | `ExitGame` | `CGame::Shutdown` 0x4A49E0 | **before** (free on the fly; also when returning to the frontend) |
      | `GameProcess` | `CGame::Process` 0x4A4410 | after (the keyboard/state polls run here) |
      | `ProcessScripts` | `CTheScripts::Process` 0x44FED0 | after |
      | `InitScripts` | `CTheScripts::Init` 0x450330 | after |
      | `Draw` | `Render2dStuff` 0x4A6190 | **before** (it stays below the HUD) |
      | `DrawHud` | `CHud::Draw` 0x557320 | after (above the HUD) |
      | `DrawAfterFade` | `CHud::DrawAfterFade` 0x5566E0 | after |
      | `RestartGame` | `CGame::ReInitGameObjectVariables` 0x4A4850 | after (load/save) |
      | `CPad::UpdateMouse` (not an event) | 0x4AD820 | always calls the original; with `UiMode` it copies the mouse for `Game.Mouse` and zeroes the pad state (look/shoot gate) |
      | `MissionStart`/`MissionEnd` | call (not hook) to `CTheScripts::IsPlayerOnAMission` 0x44FE30 | transitions per frame |
      | `Wasted`/`Busted` | polling of `CWorld::Players[0].m_nPlayerState` (0x94AD28+0xCC, byte) | transitions 0→1 / 0→2 |
      | `Keyboard(key, up)` | polling of `GetAsyncKeyState` (1×/frame) | transitions only, no repeats; also `IsKeyDown`/`IsKeyJustPressed`/`IsKeyJustReleased` |
      `GameTick` stays in `VCPlugin`, but it is raised with `GameEvents.RaiseEvent` so that it respects the same switches.
      Safety: each hook binds its original **before** activating (`Memory.HookEx(addr, handler, beforeActivate)`), and before hooking the expected bytes of that function are read **from the file** (`GameInfo.TryReadImageBytes`) and the hook is rejected if they do not match.
      *(The `PreReset`/`PostReset` pending here were resolved in Phase I by hooking the device vtable: see below.)*
- [x] Unsubscription/cleanup and hot enable/disable of a plugin.
      Done: C#'s normal `-=`; `GameEvents.Enabled` (master switch), `GameEvents.SetPluginEnabled("Type.Plugin", false)` (skips the subscribers of that type without unsubscribing; it works with lambdas because it goes up to the outer type), `GameEvents.Uninstall()` (unhooks; never call itself from a handler).
- Smoke test: `%TEMP%\opencode\phasea\PhaseATest.cs` → **85/85** (installation saved outside the game, idempotence, verification of the 10 addresses against the file, switches, exception isolation, keyboard with real transitions + 26 Phase C checks: sizes/layout of `CControllerState`/`CPad`/`CKeyboardState`, `IsKeyDown` against a fake buffer in the three keyboard zones, round-trip of `CPad` fields). It is compiled with Roslyn csc and `/platform:x86` against `GTABridge\bin\Debug\GTABridge.dll`.

### Phase C — Input
- [x] `CPad` (the game's pad/keyboard states) instead of Windows' `GetKeyState`.
      Done: `ViceCity/CPad.cs` (getters and `*JustDown` thiscall, `GetPad`/`UpdatePads`/`UpdateMouse`… cdecl, and the snapshots `TempKeyState` 0x864A00 → `NewKeyState` 0x7D15A8 → `OldKeyState` 0x7DDB88), `Generated/ViceCity/CPad.Fields.cs` (offsets, `_Size` 0x114), `ViceCity/CControllerState.cs` (struct of 21 `short`, 0x2A) and `ViceCity/CKeyboardState.cs` (0x270 = `FKeys[12]` + `standardKeys[256]` + 44 named fields `esc..apps`).
      **Key of `CKeyboardState.IsKeyDown(vk)`**: the game distributes each key among the three zones (normal VK → `standardKeys`, F1..F12 → `FKeys`, 44 special keys → named fields via codes 1000+i), so **you have to look at all three**; `VK_SHIFT`/`VK_RETURN`… point to several fields (generic + side).
- [x] Real down/up/repeat detection (`IsKeyJustPressed`; today F5 fires every frame).
      Done: `GameEvents` samples 1×/frame and stores transitions (`PollKeyboard`, after the original `CGame::Process` → `CPad::UpdatePads` has already run); `VCPlugin` exposes `IsKeyPressed` (state), `IsKeyJustPressed` and `IsKeyJustReleased` delegating to `GameEvents`. Source = the game keyboard: `VCPlugin.PluginInit` does `GameEvents.SetKeySampler(CPad.IsKeyDown)`; without a sampler → `GetAsyncKeyState`. Without hooks installed `IsKeyJustPressed/Released` return `false` (there is no frame to sample) and `IsKeyDown` falls back to `GetAsyncKeyState`. `VCPlugin` already uses `IsKeyJustPressed` in the development plugins.
      **Verified in a session: F5/F6/F7 fire only once per press.**

### Phase D — Scripting
- [x] Typed `Invoke<opcode>(...)` + `CommandResult` (`Scripting.Invoke` / `Command.CallResult`).
- [x] Strings and global/local variables as arguments; command result.
      Types: `GlobalVar` (tag 2), `LocalVar` (tag 3), `ScriptString` (8 bytes without tag), + int/uint/short/ushort/byte/sbyte/bool/float/double/Enum (tags 1,4,5,6).
      Output: `CommandResult.ConditionResult` (m_bCondResult) + `OutputParams` (params tag 2/3 written by the game).
- [x] `CTheScripts`: `Globals[]`, `Locals[]`, `StartNewScript`, list of threads.
      `CTheScripts.Globals(offset)`, `CTheScripts.Locals(script, index)`, `CTheScripts.StartNewScript(ipOffset)`, `CTheScripts.ActiveScripts()`, `CTheScripts.AllScriptSlots()`, `CTheScripts.ActiveScriptCount`.

---

### Phase D - Technical details validated in a session (commit 5a9ea92)

**New/modified files:**
| File | What it adds |
|---------|-----------|
| `ScriptCommands.cs` | `GlobalVar` (tag 2), `LocalVar` (tag 3), `ScriptString` (8 bytes without tag), `CommandResult` (`ConditionResult` + `OutputParams`), typed `Invoke`/`CallResult`, `InvokeVoid`/`Call` compat |
| `CTheScripts.cs` | `Globals/GlobalsFloat`, `Locals/LocalsFloat`, `StartNewScript(ipOffset)`, `ActiveScripts()`, `AllScriptSlots()`, `ActiveScriptCount`, `Read/WriteStringFromScriptSpace` |
| `CRunningScript.cs` | `LocalVar(index)`, `LocalVarFloat(index)`, `LocalVars[]` snapshot |

**Critical post-testing fixes in a session (commit 5a9ea92):**

*Problem:* `ActiveScripts` crashed when reading `Name` (invalid pointer in the linked list) and `StartNewScript(0x1000)` spawned an extra ped.

**Pointer validation (Phase 5.3, generalised):**

```csharp
// Memory: a pointer is only usable if it is non-null, user-space, aligned and with its
// bytes readable. TryReadPointer(targetSize) validates the whole node, not just 4 bytes.
Mem.IsValidPointer(addr, size, alignment);
Mem.TryReadPointer(addr, targetSize, out ptr);

// Any linked list is walked with the common walker: it validates head, node and link,
// stops at null / corrupt pointer / cycle (HashSet) and has a cap (DefaultMaxListNodes).
foreach (int node in Mem.WalkLinkedList(head, nodeSize, linkOffset)) { ... }
```

The wrappers expose `IsValid` and a safe iterator: `CPtrList.Nodes()`,
`CEntryInfoList.Nodes()`, `CTheScripts.ActiveScripts()`; `CPtrNode`/`CEntryInfoNode`/
`CRunningScript`/`CStreamingInfo` validate `Next`/`Previous` and their setters do not write to
unreadable memory. **Never** walk by hand with `while (node != null) node = node.Next`.

**VC 1.0 EN addresses confirmed/used in Phase D:**
| Symbol | Address | Use |
|---------|-----------|-----|
| `ScriptSpace` | `0x821280` | Globals base + bytecode |
| `ScriptParams` | `0x7D7438` | 32 params × 4 bytes (inputs/outputs) |
| `pActiveScripts` | `0x975338` | Head of the active scripts linked list |
| `ScriptsArray` | `0x7DFC40` | Static pool `CRunningScript[128]` |
| `ScriptSize` | `0x88` | `sizeof(CRunningScript)` |
| `StartNewScript` | `0x450270` | Cdecl, returns `CRunningScript*` |
| `ProcessOneCommand` | `0x44FBE0` | Thiscall |
| `CollectParameters` | `0x451010` | Thiscall, tags 1-6 + 8b string without tag |
| `m_aLocalVars` | `CRunningScript+0x30` | 16 × `tScriptParam` (4 bytes each) |
| `m_bCondResult` | `CRunningScript+0x79` | Condition flag |

**SCM encoding (ground truth from the `gta-vc.exe` disassembly):**
| Tag | Type | Size | Notes |
|-----|------|--------|-------|
| `0x01` | `int32` / `uint32` / `Enum` | 4 | Immediate |
| `0x02` | Global var | 2 | `ushort` offset from `ScriptSpace` |
| `0x03` | Local var | 2 | `ushort` index 0..15 → `m_aLocalVars[i]` |
| `0x04` | `int8` / `bool` / `byte` / `sbyte` | 1 | Immediate |
| `0x05` | `int16` / `uint16` | 2 | Immediate |
| `0x06` | `float` / `double` | 4 | Immediate |
| *(none)* | `string` | 8 | **No tag**, 8 raw bytes (ASCII, null-padded) — PRINT, PRINT_NOW, etc. |

**Output params:** Tags `0x02`/`0x03` are written back by the game into `ScriptParams` after `ProcessOneCommand`.

**Lessons / Gotchas for future phases:**
- **ALWAYS validate pointers** before dereferencing in the game's linked lists. Use `Memory.WalkLinkedList` (or the `Nodes()`/`ActiveScripts()` iterators): it validates that the node is complete, cuts at kernel space, corrupt links and self-loops.
- **Detect cycles** with the internal `HashSet<int>` of `Memory.WalkLinkedList` (the game can have corruption or loops) and respect `DefaultMaxListNodes` as a cap.
- **`cond=False` in a temporary script** is normal: our private `CRunningScript` does not keep condition state the same as the real scripts. **The output params DO work** (compare `ScriptParams` before/after).
- **`StartNewScript` with a random offset is dangerous**: `0x1000` falls inside `main.scm` → runs real bytecode → spawns entities. Use known entry point offsets or do not test randomly.
- **`ScriptString` = 8 fixed bytes without tag**: `Encoding.ASCII.GetBytes`, truncate to 7 chars + null. The string opcodes (PRINT_NOW, etc.) read 8 bytes and then call the helper `0x584F30`.
- **`CollectParameters` (0x451010)** uses `m_nIp` (offset 0x10) as a pointer to the bytecode. The handler of each opcode decides which tags to read.
- **`ScriptParams` @ 0x7D7438**: array of 32 `int32`. Reading before/after `ProcessOneCommand` detects outputs (tags 2/3 modified).

## 5. Overlay, infrastructure and tooling

### Phase I — Direct3D overlay (D3D8)
- [x] **Direct3D overlay** (`ViceCity/D3DOverlay.cs`). VC **is D3D8** (`gta-vc.exe` imports `Direct3DCreate8` from `d3d8.dll`; the "d3d9" that appear in the binary are only RenderWare source file names). The overlay exposes the game's `IDirect3DDevice8*` and per-frame/reset events. In-session test: key **Insert** (toggle drawing of a rectangle) / **Delete** (state). **Validated in a session** (EndScene/Present = 1/frame, without corrupting the render with `FillRect`).
      | Element | Notes (VC 1.0 EN) |
      |---|---|
      | Device global | **0x7897A8** = `IDirect3DDevice8*` (RenderWare frees it through its vtable on shutdown: 0x65BC82 `call [edx+8]`). **Do NOT** use `plugin-sdk common.cpp` `GetD3DDevice` (0x662EF0): it is obsolete for 1.0 EN (nobody references it). |
      | Vtable (`d3d8.h`) | `Reset`=14, `Present`=15, `BeginScene`=34, `EndScene`=35, `Clear`=36, `SetRenderState`=50, `SetTexture`=61, `SetTextureStageState`=63, `DrawPrimitive`=70, `DrawPrimitiveUP`=72, `SetVertexShader`=76 (in the D3D8 fixed pipeline it receives the FVF). COM ABI `__stdcall`: `this` is the **first stack argument** (not `ecx`). |
      | `D3D8Overlay` | `GetDevice()`, `TryInstall()`, `Uninstall()`; events `EndScene` (raised **before** the original: the scene is still open → useful to draw on top of everything), `Present`, `PreReset`/`PostReset`; helpers `SetRenderState`/`SetTexture`/`SetTextureStageState`/`SetVertexShader`/`DrawPrimitiveUP`/`Clear` + D3D constants (`D3DRS_*`, `D3DFVF_*`, `D3DPT_*`…). |
      | Installation | A dedicated thread (`VCPlugin.StartD3DOverlay`) waits for the device to exist and hooks the vtable. **Do not** install EasyHook from inside another hook (possible lock in EasyHook's ACL barrier). It only hooks if the vtable entries fall **inside `d3d8.dll`** → it cannot detour random code. |
      `Reset` is verifiable by changing the resolution/video options (it fires `PreReset`/`PostReset`) **only if slot 14 of the vtable points to `d3d8.dll`**; under a compatibility *shim* it points to `apphelp.dll` and the overlay skips it (`Reset (slot 14) … is not d3d8 (apphelp.dll); skipped.`), so there `EndScene`/`Present` work but the reset events do not fire. **GOTCHA**: the call-sites `[reg+0x3C]` of the 0x65Dxxx/0x65Exxx area are RenderWare **raster** objects, not the device; the device is located by the global 0x7897A8.
      **`Reset` hardening (important)**: RenderWare's D3D8 teardown calls `IDirect3DDevice8::Reset` directly (`call [device_vtable+0x38]` in `gta-vc.exe` 0x65D8D0) and then frees global COM objects (`0x7897A8` device, `0x7897AC`, `0x7897B0`). A **Windowed Mode mod** that recreates the device when resizing the window causes an AV there (`0x65D8F9`, `mov edx,[eax]` with `[0x7897B0]` invalid) — it is the game/mod teardown path, **not** our code (our overlay only *reads* those globals). Since the overlay hooks `Reset`, the native failure surfaces as a managed *Unhandled Exception*. Mitigations applied: (1) the **`D3DSBT_ALL` state block** is **freed before** `Reset` and **recreated afterwards** (`ReleaseStateBlock`/`CreateStateBlock` — a state block is a device resource); (2) after `Reset` the **device pointer is refreshed** from the global (0x7897A8) and the drawing methods are **re-bound** (`RebindDeviceMethods`); (3) **switch** without recompiling: the overlay is **DISABLED by default** (`D3D8Overlay.RuntimeEnabled` starts at `false`) and is enabled with `GTABRIDGE_D3D8_OVERLAY=1`/`on`/`true` **or** the `d3d8_overlay.on` file next to `GTABridge.dll`; `=0`/`off`/`false` or `d3d8_overlay.off` force it off (if both markers exist the `.off` wins). The installation thread is always launched from `VCPlugin.PluginInit` (once per process) but it hooks nothing if it is disabled. The smoke prints the real state at boot (`D3D8: instalado|pendiente (hilo de instalacion)|desactivado (por defecto)`); before it printed `overlay=False` because it read `Installed` in the ctor, before the installation thread finished.

### Phase F — Extended `Memory`
- [ ] `Patch` with `IDisposable` (nop/jump/call with revert of the original bytes).
- [ ] `Pattern.Scan(module, "55 8B EC ?? ...")`.
- [ ] `ReadDouble`, `ReadIntPtr`, null-terminated string without fixed length.
- [ ] Known pending fix: `GameVersion` is `internal` and only detects VC.

### Phase G — Plugin infrastructure
- [x] File logging → `Base/Diagnostics.cs` (Phase 0: log per session, levels, breadcrumbs, minidump).
- [x] Config per plugin + manifest (`Id`, `Game`, `Description`) → `Base/Settings.cs` + `PluginInfoAttribute` (Phases 0/4).
- [x] Dependencies and load order → `Base/PluginGraph.cs` (Phase 4).
- [ ] Hot-reload (`FileSystemWatcher`).
- [ ] Closing/restoring hooks in `ExitGame`: `GameEvents.Uninstall()` exists, but it is **not** called from the handler (uninstalling inside a hook is dangerous); a tested deferred close is missing.

### Phase H — Tooling
- [x] **Test harness ported to the repo** as `GTABridge.Tests` (xUnit, net48/x86, 108 tests; the checks that need `gta-vc.exe` are skipped if it is not there) and `GTABridge.Smoke` in a session.
- [x] **`Generated/` generator** published in `tools/Generator` (net8, outside the `.slnf`): one JSON per type in `tools/Generator/spec/`, deterministic emitter (LF and final newline) and `--check` in CI ("regenerate = empty diff"). It reproduces byte for byte the 10 files of `Generated/ViceCity`; the only change was normalising the final line break. It is not referenced from the runtime.
- [x] Migrate to SDK-style csproj (Phase 1) and package as NuGet (Phase 2: `GTABridge.VC` + template).
- [x] README with quickstart and real examples.

## 6. In-session verification

The release does not carry factory mods. Verification is done with `GTABridge.Smoke`, which lives in the
development repository and **is not published** in the zip: it is activated with `GTABRIDGE_SMOKE=1` or **F7**
and leaves `SMOKE OK` in `GTABridge\logs\gtabridge-<date>.log`.

### What the smoke covers
- It counts the events per frame, checks the D3D8 overlay, creates a vehicle of each subtype, validates `CMessages` and measures allocations.
- It creates, reads, modifies and deletes the families with an entity (`Ped`, `Car`, `MapObject`, `Blip`, `Sphere`, `Pickup`, `ScriptFire`, `Text`, `Hud`, `Clock`) inside a `MissionScope` and leaves `verified-candidate` for `spec/verified.json`.
- With `GTABRIDGE_SMOKE=guided` it prints a checklist and logs the evidence of save/load, cutscene and Wasted/Busted.

### In-session verification (blocking before considering a phase closed)
- [x] The smoke loads together with other development plugins: `plugins: N` and `GameTicking` 1×/frame.
- [ ] Check that **the cutscenes still work** (the tick hook must call the original).
- [x] **Create a vehicle of EACH subtype** without crash. `CVehicle.Create` dispatches by `eVehicleType` (`CAutomobile`/`CBike`/`CBoat`/`CHeli`/`CPlane`/`CTrain`); the smoke tests `landstal`, `pcj600`, `speeder`, `maverick` (CAutomobile + `GetVehicleAppearance()==HELI`), `chopper` (CHeli) and `deaddodo` (CPlane). `CTrain` does not apply (VC has no train models). *(Two gaps found and closed: the bike as `CAutomobile` ended up in `CMatrix::Attach`; the `deaddodo` plane as `CAutomobile` gave AV in the ctor.)*
- [x] **Safe `CMessages`**: the smoke (`F7`) checks `GetWideStringLength`, `WideStringCompare` (two cases) and `WideStringCopy` (two lengths, including the buffer size semantics: `4` → `'Vic'`), and that `AddBigMessage`/`AddMessage` keep **exactly the pointer of our persistent buffer** (big at `0x861010 + style*0xB0`, small at `0x9458D0 + slot*0x2C`). It is the direct proof of hard rule 10: if the game stored a temporary `string`, the content read would not match.
- 🔁 **Per-phase checklist (hard rule 12)**: when closing a new phase, define in advance the in-session case that **exercises the new path end to end** (create/use one instance of each new subtype, fire each new event, etc.) and run it before marking it as done. The smoke test is a necessary condition, not sufficient.
- **Gap detected and fixed**: the on-screen names by `PRINT_NOW` with `ScriptString` **are only seen if they match a GXT key** (it is not raw text). The console is the reliable source. For arbitrary text, `CMessages` already uses persistent native buffers (`AddBigMessage`/`AddMessage`, rule 10) and the smoke verifies that the game keeps the pointer.
- **Minor (non-blocking)**: `RequestModel`+`LoadAllRequestedModels` sometimes does not finish in the same frame and the spawn has to be retried (the log shows `no terminó de cargar; reintenta` and the 2nd attempt goes well). Optional: repeat the load in a loop for more frames or preload on selection.

## 7. Modernisation: status and notes

| Phase | Status | Where it lives |
|---|---|---|
| 0 — diagnostics | done | `Base/Diagnostics.cs`, `tools/CrashTest/`, `docs/reportar-bug.md` |
| 1 — modern build | done | SDK-style csproj, `Directory.Build.props/.targets`, `.slnf` |
| 2 — distribution | done | `pack.ps1`, `packaging/`, `templates/`, `docs/instalacion.md` |
| 3 — tests + CI | done | `GTABridge.Tests/`, `GTABridge.Smoke/`, `.github/workflows/ci.yml`, `release.ps1` |
| 4 — entry API | done | `Base/Game*.cs`, `Base/IPlugin.cs`, `Base/Settings.cs`, `Base/PluginGraph.cs`, `docs/fachada-game.md` |
| 5 — symbols + codegen | done | `tools/Generator/`, `GTABridge/Generated/` |
| 6 — performance | done | events without allocations (`Base/InvocationListCache.cs`, `Base/FunctionPointerCache.cs`), Roslyn out of process (`Base/SourceCompiler.cs`), measured in a session (`GTABridge.Smoke`) |
| 7 — documentation | done | `AGENTS.md` split, `docs/` and `docs/web`, Pages from CI |
| 8 — modder experience | M1–M3 validated in a session | `dev.ps1`, `Settings.Reload`, `docs/depuracion.md` |

### Phase 8 — details that are not obvious

- **There is no hot-reload of assemblies.** `PluginsLoader` (`Assembly.LoadFrom`) and `SourceCompiler`
  (`Assembly.Load(bytes)`) load into the default AppDomain, and .NET Framework cannot
  unload it. An AppDomain per plugin would break hooks, delegates and static events: the substitute is
  `dev.ps1` (compile + deploy + relaunch).
- **`Settings.Reload<T>(instance)`** rereads the JSON over an existing object; it only touches the keys
  present (a key deleted from the JSON keeps the last value, it does not go back to the default). It is called on
  the game thread, from `OnTick` or after a key, never from the watcher.
- **`docs/web` as an artifact**: CI uploads `docs/web` as `api-site` on every run and the
  `pages.yml` workflow publishes it on GitHub Pages (`https://ete-okkk.github.io/GTABridge/`).
- The manual validation of save/cutscene/Wasted is covered by the **guided smoke** (`GTABRIDGE_SMOKE=guided`,
  M2): it does not force the game state, it prints the checklist and logs the events the player
  causes, to attach them to a report.

### Phase 6 — details that are not obvious

- **Events without reflection on the hot path.** `PluginEventsManager.SafeInvoke` and
  `GameEvents.RaiseEvent` have typed overloads (`GameEventHandler`, `KeyboardEventHandler`,
  `D3DDeviceEventHandler`, `VCPlugin.GameTickingHanlder`) that call the delegate directly. The
  generic overload (`Delegate, params object[]`) is left for events with arbitrary arguments, but it
  is no longer used per frame: `DynamicInvoke` allocated the argument array, did *boxing* and reflected
  on the method on each call.
- **`IPlugin` dispatch without allocations.** `PluginsLoader` caches `OnTick`/`OnDraw`/`Shutdown`
  per plugin when attaching it and publishes an immutable `LifecycleEntry[]`; the frame only walks it (no
  `ToArray()` or new bound delegates, no `LifecycleLock`).
- **`IsPluginEnabled` with a fast path.** If there is no disabled plugin
  (`_anyDisabledPlugins == false`) the lock is not taken per subscriber/event/frame.
- **`gen-api.js` only documents the public surface**: it ignores `private`/`internal` types. If an
  internal type disappears from `api.json`, it is intentional.
- **Cached invocation list** (`Base/InvocationListCache.cs`): `Delegate.GetInvocationList()`
  allocated a `Delegate[]` on **each** raise of **each** event per frame. The event's delegate is
  immutable, so the instance is the key (it changes on subscribe/unsubscribe); the cache is
  `[ThreadStatic]`, capped at 128 entries and with a reference comparer. Measured in
  `GTABridge.Tests/AllocationTests.cs`: **0 B/event** with 3 subscribers (previously ~24 B).
- **Cached native delegates** (`Base/FunctionPointerCache.cs`): `Memory.CallFunction<T>` called
  `Marshal.GetDelegateForFunctionPointer` on each use, and that creates a new delegate (plus its
  marshalling stub) per call: `CFont.PrintString`, `CFont.GetStringWidth`, `CSprite2d.DrawRect`,
  `CPed.FindPlayerPed`... did it on each frame of `Draw`. Now it is cached by
  (delegate type, address) in a `[ThreadStatic]` dictionary (cap 256 entries), and
  `CallVirtualFunction` re-reads the vtable slot and caches by the destination address (a patched
  vtable is still respected). Measured: **0 B/call** (previously ~40 B).
- **In-session benchmark**: `GTABridge.Smoke` measures the managed allocations of 120 frames of
  real gameplay (after 60 of warmup and only when the checks have already finished) with
  `GC.GetAllocatedBytesForCurrentThread()` and reports them as `asignaciones en juego: N B en 120
  frames (X B/frame)`. It is the figure that includes the SDK + the HUD of the loaded mods. The gate is
  **< 64 KB/frame** (it can be tightened with `GTABRIDGE_SMOKE_MAX_ALLOC_KB`); the reference measured is
  **3,176 B/frame** with six plugins, and the log prints the budget next to the measurement. A
  per-frame regression (array or rebuilt `string`) shows up as tens of KB.
- **Roslyn out of process** (`SourceCompiler`): the hot `.cs` sources are **no** longer
  limited to C# 5. `SourceCompiler` looks, in order, for `GTABRIDGE_CSC` (override), the Roslyn
  `csc.exe` of Visual Studio/MSBuild (`…\MSBuild\Current\Bin\Roslyn\csc.exe`, it runs on .NET
  Framework) and the `csc.dll` of the .NET SDK (via `dotnet exec`, the newest). It compiles to a temporary
  `.dll` with `/langversion:latest`, loads it with `Assembly.Load(bytes)` and deletes the directory.
  Since the assembly loaded from bytes has no directory next to it to probe `GTABridge.dll`,
  `SourceCompiler` registers an `AssemblyResolve` that returns the SDK itself; without it
  `Assembly.GetTypes()` throws `ReflectionTypeLoadException` and the hot source does not load.
  `PluginsLoader` reports the `LoaderExceptions` and keeps the types that could be loaded.
  **On purpose Roslyn is NOT loaded inside `gta-vc.exe`**: its dependencies
  (`System.Collections.Immutable`, `System.Memory`, `System.Runtime.CompilerServices.Unsafe`)
  would clash without binding redirects (there is no `gta-vc.exe.config`) and boot would blow up. If there is no
  toolchain the Framework `CSharpCodeProvider` (C# 5) is used and a warning is given; if the toolchain exists
  but does not start, it also falls back. `SourceCompiler.CSharpCompilerName` is written in the
  log at boot (`in-memory C# compiler: …`). VB still uses `VBCodeProvider`.

### Phase 2 — details that are not obvious

- **Two `Deploy`, same contract.** The repo one (`Directory.Build.targets`) serves the
  example mods and copies only the plugin + `GTABridge.dll`. The package one
  (`packaging/GTABridge.VC/build/GTABridge.VC.targets`) copies **all** the output (plugin,
  `GTABridge.dll`, `EasyHook*.dll`, `System.*.dll`) because an external mod does not have the runtime
  deployed. Do not put one inside the other.
- **GOTCHA: on the first `dotnet build` the package's `.props`/`.targets` do not exist yet.**
  MSBuild restores and evaluates in the same pass, so `nuget.g.props` is not there yet. That is why
  the template declares **also** in the csproj `AssemblyName`, `AppendTargetFrameworkToOutputPath`
  and the `Reference` of `System.Windows.Forms`/`System.Drawing`. If you touch the template, keep those
  lines; the package repeats them as a safety net for the rest of the builds.
- **GOTCHA: `X.net.dll`.** The suffix is forced in the `.targets` (`AssemblyName`, `TargetName` and
  recalculated `TargetPath`), which is imported **after** `Microsoft.Common.targets`; doing it in a
  `.props` is not enough if the project already defined `AssemblyName` in its csproj.
- **GOTCHA: EasyHook's natives do not travel on their own.** The EasyHook 2.7.7097 package brings them as
  `content`, which `PackageReference` ignores. `pack.ps1` puts them in `build/native/` and the target
  `_GTABridgeCopyNativeRuntime` copies them to `$(TargetDir)`. Without `EasyHook32.dll` the hooks do not start.
- **GOTCHA: MSBuild build server.** If you repackage with the **same version** and test in the same
  project, the server reuses the old package evaluation: `dotnet build-server shutdown` +
  delete `obj/` (or raise the version). It is not an end-user problem.
- **Template:** the symbols are called `Author`/`Game`, so the options are `--Author` and
  `--Game`. With the symbol in lowercase, `dotnet new` exposes it as `--param:author`.
- **Testing the package without publishing:** `artifacts/` as an additional source in the mod's `.csproj`
  (`RestoreAdditionalProjectSources`).
  The acceptance criterion (Phase 2) is `dotnet new` → `dotnet build` → `-t:Deploy` → the log
  shows the plugin loaded.

### Phase 3 — details that are not obvious

- **`GTABridge.Tests` (xUnit, net48, x86, 108 tests):** `dotnet test GTABridge.Tests\GTABridge.Tests.csproj`.
  It ports the checks of the `%TEMP%` harnesses that do not need the game (memory, layouts,
  SCM, math, `Addr`, manifest, diagnostics, `SourceCompiler`). Those that do need the
  executable (fingerprint, bytes of the hooked functions) look for `GTABRIDGE_VC_EXE` and, if it is not
  there, the typical path; without the game **they are skipped** (CI does not have VC). CI treats them the same.
- **GOTCHA: `Marshal.GetDelegateForFunctionPointer` on an UNmapped address produces an
  AV (0xC0000005) on the spot**, not a managed error. Many wrappers (`CQuaternion`, `CWheel`…)
  have static fields `static readonly _Fn = Memory.CallFunction<_Fn>(0x4DFD30)`, so
  **touching the type** outside `gta-vc.exe` kills the process (it was exactly what broke a `CQuaternion`
  test). The tests only check their `_Size` constants (which do not initialise the class,
  because they are `const`). Rule: in tests outside the game, never instantiate a wrapper with
  native delegates; if the layout is needed, use `typeof(T)` + constants.
- **`Diagnostics.Init` is once per process** (it is the real boot path). To test the
  switches in a single process, `TestSupport.ResetDiagnostics()` closes the log and sets
  `_initialised = false` by reflection; without that the second `Init()` does not reread the environment.
  `[assembly: CollectionBehavior(DisableTestParallelization = true)]` is mandatory: the SDK is
  static state.
- **`gen-api.js` is deterministic**: `generatedAt` was removed from `api.json` (it changed on each
  run and made CI's "fail if there is a diff" impossible) and `stripModifiers()` removes **all**
  the leading modifiers (a `.replace(/^.../g)` only removed the first: types like `static int` or
  `new const uint` appeared). If you change the SDK, `node docs/web/tools/gen-api.js` and
  commit `api.json` + `content/api-data.js`.
- **`-warnaserror` clean:** the 11 `CS0108` that existed (constants `_Size` and `Hook`/`Construct`
  hiding the base class's) were resolved with `new`. CI compiles with
  `-warnaserror`; do not reintroduce hiding without `new`.
- **`GTABridge.Smoke`** replaces "testing by hand block by block" for what is only seen in a
  session: it counts events per frame (`GameTick`, `GameProcess`, `Draw`, `DrawHud`,
  `ProcessScripts`), checks the D3D8 overlay (`EndScene`/`Present`) and creates **a vehicle of each
  subtype** via `CVehicle.Create` (`landstal`/`pcj600`/`speeder`/`maverick`/`chopper`/`deaddodo`;
  hard rule 12) and validates `CMessages` (string utilities + that `AddBigMessage`/`AddMessage`
  keep the pointer of our persistent buffer) and measures the allocations of 120 real frames
  (after 60 of warmup), all to the log.
  It is activated with `GTABRIDGE_SMOKE=1` (about 60 frames into playing) or with **F7**. The verdict
  `SMOKE OK`/`SMOKE FAIL` **comes out at the end**, after the allocation probe (it warns first with
  `midiendo asignaciones: …`): the game has to be left running for a few seconds after the last
  check. What cannot be automated without touching the player's session (save/load,
  cutscenes, wasted/busted) is listed in the log as manual.
  `GTABRIDGE_SMOKE=guided` **does not run the battery**: it prints the checklist and logs what the player
  does (`RestartGame`, `MissionStart/End`, transitions of `CCutsceneMgr.Running` and of the player
  state, `Wasted`/`Busted`) and warns when a freshly written `GTAVCsf#.b` appears (a save made
  with the menu, CLEO or a mod; the smoke does not save). In that mode **F7** shows the accumulated state and
  `Shutdown` writes the summary; it is the evidence attached to a save/cutscene bug.
- **CI** (`.github/workflows/ci.yml`, `windows-latest`): build of the `.slnf` + tests + smoke with
  `-warnaserror`, `dotnet test`, `gen-api.js` **and failure if `api.json`/`api-data.js` change**, and
  `pack.ps1` with the `.nupkg` as an artifact. `GTABridgeLoader` is **not** compiled in CI (`v141` and
  `10.0.17763.0` are not in the image).
- **`release.ps1 -Version X.Y.Z`**: it requires a clean tree and `master`, passes the tests, packages,
  leaves `artifacts\GTABridge.VC-<version>.zip` (runtime + loader if it exists + mods) and with `-Tag`
  creates `vX.Y.Z` (`-Publish` adds the draft with `gh`). The in-session gate is still human.

### Phase 4 — details that are not obvious

Doc for the modder: **`docs/fachada-game.md`**.

- **`Game` is additive by contract.** `Game.Player`, `Game.Input`, `Game.World`, `Game.Radar`,
  `Game.Camera` and `Game.Script` return wrappers that already existed; they do not change any signature or the
  semantics of the old wrappers (rule 2 of the plan contract). `Game.Script` is
  `Scripting.Shared`, one more instance; the real state is in static SDK buffers.
- **`Game.Player` is `null` more times than it seems**: main menu, loading, death fade
  (`PLAYERSTATE_HASDIED`), arrest and failed mission. It is on purpose: `IsPlaying` is the
  gate that avoids touching dead pointers. In the menu `m_pPed` is 0, which is what the
  `null` returns (the slot's default state is `PLAYING`, so **the state alone is not enough**).
- **The validation lives in `Memory`**, not in `CEntity`: `Memory.IsReadable` (VirtualQuery by
  regions, not by block), `Memory.TryReadPointer` and `Memory.IsValidObject`. Reason: touching
  `CEntity`/`CPed`/`CPlayerInfo` outside `gta-vc.exe` runs its static initialisers
  (`static readonly _Fn = Memory.CallFunction(0x...)`) and **kills the test host with an AV**. The
  tests cover the logic in `Memory` and the wrappers are only exercised in a session (smoke).
  `D3DOverlay` no longer has its copy of `VirtualQuery`/`IsReadable`: it uses `Memory`'s.
- **New offsets verified against plugin-sdk `CVehicle.h`**: `m_pDriver` **0x1A8**,
  `m_passengers[8]` 0x1AC, `m_nNumPassengers` 0x1CC, `m_nMaxPassengers` 0x1D0, `m_nCreatedBy`
  0x1F8, `m_fHealth` 0x204 (the 0x1A0/0x1A1 colours of the vehicle facade fit).
  In `CPed`, `m_pVehicle` @ **0x3A8** and the flag `byteIsInVehicle` @ 0x3AC.
- **`IPlugin`**: if the plugin implements it, the loader hooks `GameTicking`→`OnTick`,
  `GameEvents.Draw`→`OnDraw` and `GameEvents.ExitGame`→`Shutdown`, and **forces inline
  construction** (`OwnThread` is ignored): the first tick can arrive before a
  constructor launched on another thread finishes. The dispatcher wraps each callback in `try/catch` because
  it is **a single subscriber** calling N plugins (`SafeInvoke`'s isolation is not enough there).
- **`Settings.Get<T>()`** deduces the id from the **assembly where the settings class is declared**
  (`typeof(T).Assembly`, `MiMod.net` → `MiMod`), not from the stack: `GetCallingAssembly` depends on
  inlining and would return `GTABridge` if the JIT does not inline `Get<T>()`. If the class lives in another
  assembly, `Settings.Get<T>("MiMod")`. The JSON is parsed with its own reader
  (`Base/Json.cs`, accepts comments) because inside the game a dependency that does not resolve is a
  `FileNotFoundException` at boot. A malformed file or an unknown key is
  warned about and the defaults keep being used.
- **`PluginGraph`** (public and tested, like `PluginManifest`) resolves `Priority`/`DependsOn`
  before building anything: iterative filtering (a dependency that drops drags its
  dependents) and then a stable order by priority with the rule "dependency before
  dependent". A dependency on itself is ignored (typo, not deadlock).
- **Acceptance criterion example**: a minimal plugin written only with `Game.*` + `Settings`,
  deployed by the normal `Deploy`. `GTABridge.Smoke`
  checks the facade and the `IPlugin` cycle in a session (`CheckLifecycle`/`CheckFacade`).

## 8. Scope

GTABridge is maintained **only for GTA Vice City 1.0 EN**. GTA III and San Andreas are left
**frozen** until further notice: `IIIExample/` and `SAExample/` are kept as historical
reference, they are not compiled in the `.slnf` or in CI, and changes in `GTABridge/III` or
`GTABridge/SanAndreas` are not accepted.
