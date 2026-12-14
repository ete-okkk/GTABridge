# GTABridge — TASKS

> **The project's single backlog.** It gathers what is already closed, the current phase and what is
> still to do, in the order in which it is planned to be tackled. `PLAN.md` is the design document;
> this is the to-do list.
>
> **Last updated:** 2026-12-13. **GTABridge 1.0.5 + Studio 0.4.0** published. Tests green: 231 SDK,
> 158 Studio and 181 designer; `pack-studio.ps1` and `pack-designer.ps1` generate their zips (the
> designer ships from the next release, now **0.2.6**, with **New form**, the interactive preview,
> the container-delete fix, a settings dialog, the first-save format fix, the form size saved, a
> folder for private fonts, the derived-color save fix and **Window > Transparent background**).
> **UiKit 0.9.0** adds the font
> properties and `UiLabel`; **0.9.1** fixes dropping controls on a `UiTabControl` and the saved
> `SelectedIndex`; **0.9.2** hides the non-selected pages with `Visible`, so a drag cannot reparent
> a control into a hidden page; **0.9.3** fixes the `UiInput` caret after Backspace and the SDK
> `Deploy` carries the project's `Fonts` folder; **0.9.4** makes the `UiInput` type in the game
> (low-level hook while it is the editing target, without swallowing the keys).
> **Phase 6 closed (2026-12-09):** **GTABridge Designer** (0.2.0), a 32-bit design host for
> GTABridge forms. **D1.0-D1.20 done** (skeleton, project host, design surface, property grid, save
> to `*.Designer.cs`, event wiring, editing, live preview, Studio/packaging integration, the
> end-to-end edit, save, deploy and in-game check, and **UiKit 0.2.0**: `UiTabControl` with pages,
> four new controls and shape-based styles; **UiKit 0.3.0** adds per-control colors and at least
> three more styles to every control, **UiKit 0.4.0** adds fill/hover/press/selection/glow/
> shadow/light colors and configurable animations, and **UiKit 0.5.0** adds `UiComboBox`,
> `UiRadioGroup`, `UiAccordion` and `UiToolTip` with their styles, colors, animations, catalog,
> gallery and end-to-end tests); plan and evidence in §8. The next work is §9
> (publication and community).
> **1.0.5** documents the code in English (comments and XML/IntelliSense), regenerates the 637
> command wrappers from the English descriptions, keeps the bilingual site (`/` Spanish, `/en/`
> English) with the Spanish API reference in `docs/web/i18n/api.es.json` and fixes the flash of
> unstyled layout on the static pages. No API changes. **1.0.3**
> fixes the restart of `Script` and `Game.IsShuttingDown` when returning to the menu; **1.0.2** published
> the **minimal** `gtabridge-plugin` template (without the G demo or `MiMod.json`) and Studio 0.3.1,
> whose *Empty* writes its own `Plugin.cs` and whose samples are short skeletons; **0.4.0**
> lets you choose the base of that skeleton (`Plugin` or `Script`). No API changes.
> P0 was tested in game **from scratch** (no `GTABridge\`, no loader, no `EasyHook*.dll`,
> template uninstalled and empty NuGet cache): `version 1.0.1 | fingerprint: exact | hooks: 11`,
> `loaded Demo`/`MiPlugin`, ped with M4 and `MissionScope('Demo') cerrado: 2 entidades, 1 modelos`
> (`gtabridge-2026-12-05_181703.log`, `_181850.log`, `_182344.log`). P1 was verified in the GUI with a
> temporary project: enabling/disabling `test.net.dll`, an `ERROR`/`0xC0000005` line in the tail with
> the updated summary, the `dev.ps1` marker and the `1.0.1 -> 1.* -> 1.0.1` change with restore and
> verification. P2 adds a samples gallery, update check, dark theme, Spanish/English language
> and persistence; verified in the GUI and with real screenshots at `/studio/`.
> **1.0.1** remains published and **1.0.0** unlisted.
>
> **Studio 0.4.0 published on 2026-12-06** inside release `v1.0.3` (0.3.1 shipped in `v1.0.2`;
> 0.3.0 in `v1.0.1`). No `studio-v*` tag is created: Studio ships inside the
> SDK release.
>
> **1.0.3 withdrawn from GitHub (2026-12-06):** its release and tag were deleted; the 1.0.3 packages
> remain on NuGet. Fix for `Script` and `Game.IsShuttingDown` when returning to the menu and
> starting another game (§5.35 of `docs/gameplay-implementacion.md`), **verified in game**
> (`gtabridge-2026-12-06_202926.log`). 162/162 tests. **1.0.2 was withdrawn** from GitHub; on NuGet
> it remains to unlist it.
>
> **1.0.4 published (2026-12-06):** `GTABridge.Gameplay.ScriptGlobals` (`$n` globals with range,
> `Bind`/`Claim` and `ScriptVariable`/`ScriptBindings`), **187/187 tests** and **verified in game**
> (`gtabridge-2026-12-06_225648.log`: `$8584` created and read back with value 3). Release `v1.0.4`
> published with Studio 0.4.0, the loader, the zip and the two `.nupkg`; the packages are in
> `artifacts/`. Withdrawn when **1.0.5** was published; `v1.0.5` is now the only release/tag.
>
> **1.0.5 published (2026-12-07):** English source for comments and XML docs, English command
> descriptions, bilingual site preserved and the static-page layout fix. Release `v1.0.5` with
> Studio 0.4.0, the loader, the zip and the two `.nupkg`; the packages are in `artifacts/`.
>
> **Next development phase (2026-12-13):** **Phase 9 — Gameplay world query and population** (§13),
> followed by **Phase 10 — Easy-layer completeness** (§14). They come from the 2026-12-13 review:
> the easy layer can order an existing entity but cannot enumerate, classify or control the
> population, so a zombie or no-peds mod still needs `CPools`, raw fields and reset-prone opcodes.
> Publication §9 stays as a parallel non-blocking track.
>
> **Next task — current priority (2026-12-09):** **Phase 6 — GTABridge Designer is closed** (§8). The
> 32-bit design host opens the real forms with the `UiKit` toolbox, no assembly hiding and a live
> preview. **D1.9** edited `MiUI\MiForm.Designer.cs` in the GUI, saved it, deployed it and verified
> the result in game (`gtabridge-2026-12-09_185742.log`); **D1.10** added the real `UiTabControl`
> with pages (switching tabs in the designer and editing each page), four new controls and
> shape-based styles, verified in the designer and in game
> (`gtabridge-2026-12-09_193113.log`). The **2026-12-10 follow-up** fixed the duplicate second
> save, added page management (verbs, `TabPages` dialog, two default pages) and made the preview
> pair unnamed controls, verified with `MENUTEST` and in game
> (`gtabridge-2026-12-10_114726.log`). **UiKit 0.5.0** adds `UiComboBox`, `UiRadioGroup`,
> `UiAccordion` and `UiToolTip`; the catalog, the gallery and the four new end-to-end tests cover
> them. **178 designer tests and 158 Studio tests green**;
> `pack-designer.ps1` ships the x86 zip, now **0.2.4**: the `0.1.0` artifact was packed just
> before the interactive preview, so it kept the read-only one, `0.1.1` still failed to save
> after deleting a container, `0.1.3` adds the settings dialog (`File > Settings...`,
> `Ctrl+,`), `0.1.4` fixes the format of the first save on a form without fields, **0.2.0**
> writes a new form (`<Name>.cs` + `<Name>.Designer.cs`) from the window or with `--new-form`,
> and **0.2.1** saves the form's `ClientSize` (it is not browsable, so a resized form reopened at
> its old size).
> The remaining work is §9 (publication and community). **Custom pickups (§10.3) are
> implemented and closed in game** (2026-12-12).
>
> **Pending, non-blocking:** upload `GTABridge.VC.1.0.5.nupkg` and
> `GTABridge.VC.Templates.1.0.5.nupkg` to nuget.org; unlist the 1.0.2
> (`dotnet nuget push`, §7 of
> [`docs/publicacion.md`](docs/publicacion.md)) and §9 (publication and community): Discord, the
> reservation of the `GTABridge.*` prefix and a review of the public documentation. The P0/P1 checklist and the
> green CI (P0 `47577504123`, P1 `47582504934`, 0.2.1 `47584302861`) are in §7.3–§7.5.
>
> **Legend:**
> - `- [x] ~~texto~~` → **done and verified** (in game where applicable; the log is linked).
> - `- [ ]` → **pending**.
> - **▶** → **current phase**: it goes after the closed ones and before the future ones.
> - A phase is not marked closed just because it compiles (rule 12 of `AGENTS.md`).

---

## 0. Goal and scope

- [x] ~~A C# SDK for creating plugins and mods for GTA Vice City, wrapping
  [plugin-sdk](https://github.com/DK22Pac/plugin-sdk) with the real class layout and calls
  to the binary's functions.~~
- [x] ~~Scope closed to **GTA Vice City 1.0 EN**; any other executable installs no hooks or plugins.~~
- [x] ~~GTA III and San Andreas **frozen** until further notice; they are not compiled in the managed
  solution or in CI.~~
- [x] ~~Ergonomics north star: writing a mod should feel like **CLEO Redux**, but in typed C# and
  with the names, classes and opcodes of **Sanny Builder**.~~
- [x] ~~Scope decisions: no SCM interpreter, no CLEO ABI, no running third-party `.cleo`, no
  ImGui/UI toolkit, no dependency on an installed CLEO.~~

---

## 1. ✅ SDK base — modernization (phases 0–8, closed)

- [x] ~~C++/CLI loader (`DllMain` → own thread → `Main.Init`), loading of `*.net.dll`/`*.cs`/`*.vb`,
  `PluginInit()` 1× per base type, tick hook and events.~~
- [x] ~~SDK-style projects `net48`/`x86`/C# 7.3, `GTABridge.Managed.slnf` and `Deploy` target with a
  single path (`GTABRIDGE_GAME_FOLDER` or `local.props`).~~
- [x] ~~NuGet package `GTABridge.VC`, `dotnet new gtabridge-plugin` template, `pack.ps1`,
  `release.ps1` and the loader inside the package.~~
- [x] ~~Diagnostics (per-session log, breadcrumbs, minidump, `Diagnostics.Once`), `dev.ps1`, `[Id]`
  prefix in the log, real shutdown of `IPlugin`, keys with conflict warnings and
  `Game.SpawnVehicle`/`Game.Hud`/`LogOverlay`.~~
- [x] ~~Guided smoke with save/load, cutscene and `Wasted`/`Busted`; measured budget:
  **3,176 B/frame** with 6 plugins (gate: < 64 KB/frame).~~
- [x] ~~Discarded by decision: real hot-reload, unhooking in `ExitGame` and replacing
  `EasyHook`. Detail in [`PLAN.md`](PLAN.md) §1.1.~~
- [ ] Review the known `GameVersion` fix: today it is `internal` and only detects VC. It does not block
  because the scope is only VC 1.0 EN.

---

## 2. ✅ Vice City coverage (closed)

- [x] ~~**199 headers** of plugin-sdk VC, blocks 1–18, with layout and native methods; ground truth
  tables in `docs/cobertura-vc.md`; 18 blocks validated in game.~~
- [x] ~~Executable fingerprint: `3.088.896` bytes and PE checksum `0x002F4042`.~~
- [x] ~~`CMessages` with a ring of native buffers; object pool with stride `0x1A0`; animations and
  bones resolved; optional D3D8 overlay hardened.~~
- [x] ~~No headers pending a wrapper; only those without ground truth in
  plugin-sdk VC (`CCheat`, `CExplosion`, `CPauseMenu`, `CCollision`, `CGarage`) are left out.~~
- [ ] `CPauseMenu` does not exist in plugin-sdk VC; if it is ever needed, document the decision and do not
  invent an address.

---

## 3. ✅ GTABridge.Gameplay — phases 0–2 closed in game

- [x] ~~Script runtime (`Script`/`Wait`/scheduler, `ScriptContext`, handles with `Exists`,
  `GameplayException`, thread guard) and `MissionScope` with automatic cleanup and nesting.~~
- [x] ~~Curated catalog: `Streaming`, `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`,
  `Pickup`, `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Pad`, `Mission`,
  `Roads`, `Zone`, `Gang`, `Garage`, `Phone`, `Txd`, `Restart` and special vehicles.~~
- [x] ~~Phases 0, 1 and 2 validated in game; Phase 1 catalog with the **G** tour; batch of special
  vehicles **V** (including the boat on water); cutscenes and `ObjectPath`/`CardDecks`/`Debugger`
  (demo 0.9.3).~~
- [x] ~~Explicit lifecycle (§2.7.2): `CleanupMode.Delete`/`MarkAsNoLongerNeeded` and `Keep`.
  Five passes in game gave `delete=False/False/False; mark=True/True/True;
  keep=True/True/True` (`gtasdk-2026-12-04_232221.log`, `_233349.log`).~~
- [x] ~~Curated `AttachToComponent` (validates with `0x407BB0` and throws `GameplayException` with the
  real component list instead of the AV at `0x00406599`).~~
- [x] ~~`Fx.DrawShadow` out of scope: VC does not expose `CShadows` in plugin-sdk.~~

---

## 4. ✅ Typed Sanny catalog — phases 0–1 closed in game

- [x] ~~`tools/CommandGen` (net8): `--refresh-data`, `--generate`, `--check` and `--self-test`.~~
- [x] ~~`NativeTable.g.cs` with the **1,436** natives; `Native.Call/Check/Run/Get<T>`; **46 enums**
  generated and catalogs (`Model`, `WeaponModel`, `ObjectModel`, `ZoneKey`, `NavZoneKey`, `GxtKey`).~~
- [x] ~~**810/828** commands with a class (**637** generated wrappers + **173** `CoveredBy`) and **18**
  excluded with a reason; 608 class-less ones left out as redundant with C#.~~
- [x] ~~`Verified` per command: `spec/verified.json` (90 with a log), `coverage.json` with
  `typed.commands` (90 `Verified` / 147 `Ported` / 573 `Generated`) and `Estado` per opcode in
  `docs/comandos-vc.md`.~~

---

## 5. ✅ Mouse / UI — Phase 3 closed in game (2026-12-04)

- [x] ~~`Game.Mouse` (`Visible`/`Captured`), `UiMode` and gate in `CPad::UpdateMouse`, with the cursor
  instantly updated and recentered.~~
- [x] ~~Nested UI matrix, 50 toggles, close via `MissionScope`, pause menu, `Alt+Tab`
  (clip released and reapplied), fullscreen and cutscene (demo 0.9.1, **F10** + **X**).~~
- [x] ~~Survives `Wasted`/`Busted`; keys **X**/**N**/**M**/**Q**/**S** validated in game.~~
- [ ] **X1/X2** buttons: only if the test mouse has them; the state already comes out of
  `CMouseControllerState.Bmx1/Bmx2` and `VK_XBUTTON1/2`.
- [ ] Delta in **exclusive fullscreen**: if the cursor gets stuck, accumulate the raw delta from
  `CPad::UpdateMouse`.

---

## 6. ✅ Phase 4 — closure and modder experience (closed on 2026-12-05)

### 6.1 Done within the phase

- [x] ~~Explicit lifecycle and typed models throughout the public surface (§2.7.1/§2.7.2): demo, smoke,
  XML docs, template, facade and guides with `Model.*` (`gtasdk-2026-12-05_102635.log`).~~
- [x] ~~Per-family smoke: creates/reads/modifies/deletes `Ped`, `Car`, `MapObject`, `Blip`, `Sphere`,
  `Pickup` and `ScriptFire` inside a `MissionScope`, with 7 entities and 0 models on closing
  (`gtasdk-2026-12-05_133726.log`, `SMOKE OK`, no AV).~~
- [x] ~~Performance budget: 64 KB/frame configurable with `GTABRIDGE_SMOKE_MAX_ALLOC_KB`,
  reference 3,176 B/frame and a measured 238 B/frame in the smoke run.~~
- [x] ~~Web reviewed against the current API: quickstart, template, tutorial with `Game`/`Gameplay` and
  a 30-line script, searchable commands, recipes and regenerated `api.json` (446 types).~~
- [x] ~~**Sanny → GTABridge migration guide** published (`#/guia-migracion`): equivalences,
  side-by-side examples and pitfalls (`NavZoneKey`, `ScriptString`, streaming, `Wait.Ms` clock).~~
- [x] ~~**Template + loose `.cs` sample** closed in game (`gtasdk-2026-12-05_120344.log`,
  `_121400.log`, `_113301.log`): two real bugs fixed (`AssemblyResolve`, `MonotonicClock`)
  and `Blip.Remove` with handle `0`. Tests **160/160**.~~
- [x] ~~**Offline onboarding**: `artifacts\` as an extra source only if it exists, the `Artifacts`
  parameter, no `nuget.config`; validated with an empty NuGet cache inside and outside the repo
  (`docs/build.md` §7–§8).~~
- [x] ~~**Rename to GTABridge** (namespace, assembly, packages, template, folder, loader and
  variables), `Generated`/catalog/API regenerated and mods migrated.~~
- [x] ~~**1.0.0 published on nuget.org** (2026-12-05) and verified from the public feed with
  `NUGET_PACKAGES` empty.~~

### 6.2 Tests, incidents and evidence (1.0.1)

- [x] ~~**Junior's test (first pass).**~~ Installation, `restore`/`build` and `Deploy` from
  nuget.org worked, but the game started with `hooks: 0` and a `FileNotFoundException` for EasyHook:
  the CLR was not resolving dependencies from `<juego>\GTABridge\` when there was no copy in the root.
  **A real 1.0.0 bug**, fixed with an `AssemblyResolve` in `Main.Init`.~~
- [x] ~~**Publish 1.0.1.**~~ **Done on 2026-12-05 21:05 UTC** (`GTABridge.VC`); the 1.0.1 template
  got indexed at 21:14. The feed's `.nupkg` carries nuget.org's `.signature.p7s`, so its
  SHA-256 does not match the local one; the `GTABridge.dll` inside is indeed the verified build.~~
- [x] ~~**Junior's test (second pass, clean).**~~ **2026-12-05, 17:26–17:33.** They
  deleted `GTABridge\`, `GTABridgeLoader.asi` and the `EasyHook*.dll` from the game root; template
  uninstalled, HTTP cache cleared and `NUGET_PACKAGES` empty. With only the published documentation:
  `dotnet new install` → **1.0.1**, `dotnet new gtabridge-plugin`, `local.props`, the 30-line
  script in `Demo.cs` and `dotnet build -t:Deploy`. **From zero to deployed: ~2 min 20 s.** `Deploy`
  **created** `<juego>\GTABridge\` and copied the loader. In game:
  `version 1.0.1 | hooks: 11 | plugins: 2`, `loaded Demo` and `loaded MiPlugin.Plugin`; ped with M4,
  blip and text, and `[Demo] MissionScope('Demo') cerrado: 2 entidades, 1 modelos` at 15 s. No AV.~~
- [x] ~~**Tutorial friction fixed** (commit `637fddf`, deployed to Pages):
  `Text.Print(GxtKey.M_PASS)` printed the `$H` marker raw → now a literal string; it states
  that the script goes in `Demo.cs`; and it warns about the console covering the game
  (`GTABRIDGE_CONSOLE=0`).~~
- [x] ~~**Unlist 1.0.0 from both packages.**~~ The API returns `"listed": false` for 1.0.0
  and `true` for 1.0.1.~~
- [x] ~~**Release `v1.0.1` published** with `GTABridge.VC-1.0.1.zip` and the two `.nupkg`.~~
- Honest note: the test game has other mods (CLEO, modloader, SilentPatch, d3d8); GTABridge was
  removed, not the rest, so **it is not a literal vanilla install**. The "machine that never had
  the SDK" path is indeed tested.

### 6.3 Open loose ends from closed phases (non-blocking)

- [ ] `ObjectPath.Start`/`SetSpeed`/`SetPosition` (a route recorded by a mission is missing).
- [ ] `GameRules.HasSaveGameFinished` (`03D9` returns `True` on a new game).
- [x] ~~Decide whether `VCTest`, `VCTrainer`, `VCGameDemo` and `VCVehicleSpawner` stay in the
  default `Deploy` or move to a test profile.~~ **Resolved 2026-12-12:** the test/demo projects
  were removed from the repo and from the game folder; `Deploy` now only copies `GTABridge.dll`
  and `GTABridge.Smoke.net.dll`.
- [ ] Optional 3D territory border: recover the `C3dMarkers` from the historic `VCTerritory` as a
  presentation extra, without putting it in the logic class.

---

## ✅ 7. GTABridge Studio (0.4.0) — closed (P0–P2)

### 7.1 Goal

That a modder can **create, list, compile, deploy and launch** their plugins without typing
commands, choosing the **package version**, and can still do it via CLI if they prefer.
The full design, the reason behind each decision and the detail of the flows are in
[`docs/studio.md`](docs/studio.md).

### 7.2 Closed decisions (2026-12-05)

| Topic | Decision |
|---|---|
| Name | **GTABridge Studio**; folder `tools/Studio/`; exe `GTABridge.Studio.exe`. |
| III / SA | **Disabled in the combo** with the reason; nothing is generated for them. |
| Distribution | **Zip only in the release** (`GTABridge.Studio-<ver>.zip`), no `dotnet tool`. |
| Package version | The GUI **patches** the `.csproj` version; the template does not change. |
| Versioning | **Independent** of the SDK (`0.1.0` P0, `0.2.0` P1, `0.2.1` *Add existing* fix, `0.3.0` P2, `0.3.1` minimal template/samples and `0.4.0` `Plugin`/`Script` base). |
| Runtime / UI | WinForms `net8.0-windows` framework-dependent with `RollForward=LatestMajor`; Spanish/English and light/dark theme since 0.3.0. |

### 7.3 P0 — checklist (detail in `docs/studio.md` §12)

- [x] **S0.1** Skeleton: `Core` (net8), `Studio` (net8-windows) and `Tests` (xUnit) compile; a
  trivial test green; the three outside `GTABridge.Managed.slnf`. (`tools/Studio/`.)
- [x] **S0.2** Version catalog from
  `api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json`, with "latest (1.\*)" by default, manual
  entry, cache and `1.0.0` marked as not recommended. Tests.
- [x] **S0.3** Patching of the `.csproj` (`1.*` → chosen version, with BOM/CRLF) and writing of
  `local.props`. Tests, including the clear error if it does not find the `PackageReference`.
- [x] **S0.4** `dotnet` runner: `ArgumentList`, streaming output, exit code and
  cancellation with a process tree. Tests with `cmd.exe` and real cancellation.
- [x] **S0.5** `GameInstall`: locates `gta-vc.exe`, normalizes the plugins folder, write test,
  process detection/shutdown and launch with `GTABRIDGE_CONSOLE=0`. Tests of
  resolution, size and permissions.
- [x] **S0.6** Store `%LOCALAPPDATA%\GTABridge\Studio\projects.json` (settings + projects, corrupt
  JSON → backup). Round-trip, corruption and deduplication tests.
- [x] **S0.7** Creation orchestration: install the template of the same version, `dotnet new`,
  patch, `local.props`, build, verification of the resolved version and HTTP cache cleanup if it does not
  match. Tests with a fake runner, including the already installed template (code 106).
- [x] **S0.8** Main window: list, buttons, output panel and status bar.
- [x] **S0.9** Creation wizard (name, author, folder, game, version, command summary) and
  resumption after elevation with `--resume`.
- [x] **S0.10** Compile/deploy/play from the list, closing the game if it is open.
  Verified with real clicks on `MiPlugin` (build 1.9 s; deploy and `Jugar` started the game).
- [x] **S0.11** Settings and editor launcher (VS Code, Visual Studio 2022/2026, Zed, other or
  Explorer) with a configurable path to the `.exe` and automatic detection.
- [x] **S0.12** `pack-studio.ps1`, CI steps (`-warnaserror` + `dotnet test` + `publish` +
  artifact) and asset in `release.ps1`. First remote pass **green** (run `47577504123`).
- [x] **S0.13** In-game test from scratch and documentation up to date (`README`, `#/quickstart`,
  `docs/studio.md`, `AGENTS.md`, `TASKS.md`, `CHANGELOG`). Evidence in the header and in §7.4.

### 7.4 P0 closure criterion

1. [x] ~~With the game **without** `GTABridge\`, without `GTABridgeLoader.asi`, without `EasyHook*.dll`, template
   uninstalled and an empty NuGet cache (`NUGET_PACKAGES` pointing to a new folder), Studio creates `MiPlugin`
   for VC with version **1.0.1**, deploys it and starts the game.~~ (25.9 s the first time.)
2. [x] ~~In game: `version 1.0.1 | fingerprint: exact | hooks: 11`, `loaded MiPlugin`, the plugin's
   HUD visible, ped with M4 and tutorial blip (`Demo`) and automatic cleanup
   (`MissionScope('Demo') cerrado: 2 entidades, 1 modelos`), no AV.~~
3. [x] ~~On reopening Studio the project is still in the list and *Compile*, *Deploy* and *Play*
   work (build 1.9 s; the deploy copied DLL + runtime + loader; `Jugar` started the game and loaded
   `Demo` and `MiPlugin`).~~
4. [x] ~~Creation via CLI (the tutorial commands) still works the same: the installed template
   is used with `dotnet new` and `dotnet build -t:Deploy`.~~
5. [x] ~~Tests and CI green; no AV and no unhandled exceptions.~~ **Local:** 118/118 tests (97 when
   closing P0) and `-warnaserror` build green. **Remote:** CI `47577504123` green (build + tests +
   `pack-studio.ps1`).

### 7.5 P1

- [x] **P1.1 "Game" tab**: lists the deployed `*.net.dll`, enables/disables them by renaming to
  `*.disabled` (closes the game if needed) and opens the logs folder. Verified in the GUI with
  `test.net.dll`: `TOGGLE_OFF=True` and `TOGGLE_ON=True`.
- [x] **P1.2 Log tail**: follows the most recent `gtabridge-*.log` with shared reading, highlights
  `ERROR`/`WARN`/AV and shows version, `fingerprint`, `hooks`, loaded plugins and error/warning
  count. Verified by adding `ERROR ... 0xC0000005`: the text turned red and the
  summary changed to `errores: 1`.
- [x] **P1.3 Dev loop**: launches the project's `dev.ps1` in a real console (Ctrl+C works) with
  a warning if the game is open. Verified with a temporary `dev.ps1` that wrote its marker.
- [x] **P1.4 Change version**: dialog with catalog/manual, patching with BOM/CRLF, `restore`,
  verification of the resolved version and **rollback** on failure. Verified in the GUI:
  `1.0.1 -> 1.* -> 1.0.1` with a real restore and without leaving the `.csproj` half-done.

**P1 closure:** 118 tests (21 new for `DeployedPlugins`, `GameLogs`, `DevLoop` and
`VersionChangeOrchestrator`), `-warnaserror` build and GUI with a temporary project. The Game tab
only lists `*.net.dll`; the `.cs` sources that the loader compiles on the fly do not appear (it warns
in the tab itself). **Remote CI green: run `47582504934`.**

**0.2.1 (2026-12-05):** fixes the `ObjectDisposedException` of *Add existing*. The menu
(`.csproj` / folder) was released on `Closed` and `System.Windows.Forms` 9+ kept closing the
dropdown. Now it is created once per window and released with the form. Verified in the GUI
by adding `MiPlugin.csproj` from the dialog (row in the list and "Added MiPlugin" state, no
exception); 118 tests and `-warnaserror` build green. **Remote CI green: run `47584302861`.**

### 7.6 P2

- [x] **`/studio/` web page with screenshots** (2026-12-06): requirements, flow, gallery, dark theme and
  language, limits; real screenshots of the window in light and dark.
- [x] **Check for updates of the published SDK** (2026-12-06): *Updates* button and
  startup check against nuget.org; compares with the pinned versions and offers to open the
  package.
- [x] **Samples gallery** (2026-12-06): *Sample* combo in the wizard (empty, mission, vehicle,
  HUD); `Samples.Write` writes a different `Plugin.cs` per option, without touching anything else.
- [x] **Minimal template and empty (1.0.2 / Studio 0.3.1, 2026-12-06):** `gtabridge-plugin` generates an
  empty `Plugin.cs` (no G, `MiMod.json` or `Settings`) and Studio's *Empty* writes that same
  skeleton even if the installed template carries the demo. *Mission* stays as `Script` + `Wait.Until`;
  *Vehicle* spawns a car and *HUD* paints a counter. 141 tests.
- [x] **Dark theme, language and persistence** (2026-12-06): `StudioSettings.Theme` and
  `.Language`, applied on save and restored on start; localization, normalization and
  round-trip tests.
- [x] **Internal sample `examples/PluginModular/`** (several `.cs`, third-party
  `PackageReference`, JSON persistence and a menu with `UiMode` + `Game.Mouse`). It compiles in CI, but since
  2026-12-06 it has no public page: the test mods and `examples/` left the site. The
  gallery generated by Studio (mission/vehicle/HUD with the script already written) was closed in 0.3.0 and
  reduced to skeletons in 0.3.1.
- [x] **Easy-layer documentation (2026-12-06):** `docs/comandos-gameplay.md` and `#/ref-comandos`
  cover the model, the rules and the commands of the 40 classes (`Ped`/`Car`/`Player`/`World`/`Text`/
  `Hud`/`Streaming`...). Each class opens with a three- or four-sentence explanation and
  `data/descriptions.json` adds a summary/parameters/return in Spanish to **the 637** generated
  wrappers (IntelliSense and API), with **three or four sentences** per command, including the
  `LOCATE_*`/`IS_*IN_AREA*` variants and the `SET_*OBJ_*` tasks. The site premieres a presentation
  home page (`#/home`) and its own "workshop manual" theme (blue-green chalkboard, bone text, amber
  accent, flat boxes and self-hosted fonts: Newsreader for headings, IBM Plex Sans and IBM Plex Mono).
  Published coverage: 828 with a class, 810 with a
  wrapper, 90 `Verified`; the full catalog remains in `docs/comandos-vc.md`. **Remote CI green:
  run `47658046414`.**
- [x] **Release composition and mod cleanup (2026-12-06):** `release.ps1` always attaches
  Studio, `GTABridgeLoader.asi` on its own and `GTABridge.VC-<version>.zip` with `GTABridgeLoader.asi` +
  `GTABridge/` (runtime, README and licenses), without any factory `.net.dll`. `-Update -Publish`
  replaces the assets of an existing release; v1.0.1 was fixed in place with Studio 0.2.1 and, on
  2026-12-06, with Studio 0.3.0. In 1.0.2, 0.3.1 rewrites only `Plugin.cs` and the package
  template stops carrying the G demo. The
  test mods (`VCTest`, `VCTrainer`, `VCVehicleSpawner`, `VCGameplayDemo`, `VCGameDemo`) and
  `examples/` left the site and the public guides; on 2026-12-12 the test mods were also removed
  from the repo and the game folder, so only `GTABridge.Smoke` remains as an internal harness.

### 7.7 Assumed risks

- Unsigned exe → SmartScreen the first time; it is documented.
- `dotnet new install` touches the global template hive: it warns and nothing is uninstalled on its own.
- `net8.0-windows` out of support since 2026-11; `RollForward=LatestMajor` runs on the installed
  runtime. Moving to `net10.0-windows` is one line.
- Any feature outside §7.3–§7.6 is left for a later phase.

---

## ▶ 8. GTABridge Designer (0.2.0) - closed (D1.0-D1.20, 2026-12-11)

### 8.1 Goal

A **design host for GTABridge forms** that works out of the box with a plugin (x86, net48) and with
the `UiKit` controls, without hiding assemblies, without choosing `bin` and without a single
instance:

1. **Open** any `*.Designer.cs` of a plugin (or of a standalone WinForms test project), or create
   it from scratch (`File > New form...` / `--new-form`: `<Name>.cs` + `<Name>.Designer.cs`).
2. **Toolbox** with `UiKit` (18 controls in 0.5.0) and `System.Windows.Forms`, always populated.
3. **Edit**: select, move, resize, snap lines, z-order, align, undo/redo and clipboard.
4. **Properties**: `Style` enums, `Items` with the string collection editor and the events tab.
5. **Save** to the same `*.Designer.cs`, preserving the format, and generate the `+=` handler in the
   `*.cs`.
6. **Live preview** of the real form outside the game (the game is not needed to design).
7. **Studio integration**: a *Design* button that opens the designer with the project and the form.

Out of scope for 0.2.0: GTA III/SA, `.resx` with images, inherited forms and a code editor.

### 8.2 Why — diagnosis of the current designer (UiTools)

| Symptom | Cause | What this host does |
|---|---|---|
| The toolbox never shows `UiKit` | 64-bit host; `GTABridge.dll`, `*.net.dll` and `EasyHook*` are marked **x86** (`32BITREQUIRED`); the scan has no `try/catch` and aborts on the first failure | **x86** host: everything loads, nothing is hidden |
| `Bin directory '...\bin\Release' not found` | `bin` is derived from the Configuration chosen in a dialog | builds the project and resolves from its real output, always the same folder |
| `Could not find type 'UITest.MainForm'` | the plugin assembly is x86 and the host is 64-bit | resolves in x86 |
| Assemblies restored too early / "another instance is open" | single instance plus an external script guessing when it ends | one process that owns its lifecycle |
| The canvas is a bare `Form` | the root type cannot be loaded | same fallback **by design**, plus a real preview on demand |

### 8.3 Feasibility — verified on 2026-12-09 (local harnesses, no game)

- **32-bit host over the x86 plugin:** `EasyHook`, `EasyLoad32`, `GTABridge`, `UiKit` and
  `UITest.net` load with **0 `BadImageFormatException`** (the same scan in 64 bits throws 5).
- **Design engine:** `DesignSurface` + `IDesignerHost` and the designer's own deserializer read
  `UITest\MainForm.Designer.cs` → `392×332` with its controls (including the `UiTabControl` pages)
  in place.
- **Real form outside the game:** `new UITest.MainForm()` builds, shows and paints (7 controls,
  `Acciones`/`Ajustes` loaded). `UiWindow` in the constructor is safe without the game.
- **Kit catalog:** `UiKitCatalog` builds with its controls, now including the four new families.

Conclusion: the engine is free (`System.ComponentModel.Design`); what is missing is the host.

### 8.4 Architecture

`tools/Designer/` (outside `GTABridge.Managed.slnf`, like Studio):

```
GTABridge.Designer.exe   x86, net48, WinForms (Core + GUI + Tests, like Studio)
├── ProjectHost       dotnet build + AssemblyResolve (bin\Debug + GTABridge package)
├── DesignHost        DesignSurface + IDesignerHost, one per form
├── Toolbox           UiKit + System.Windows.Forms (own IToolboxService)
├── CodeModel         snapshot + text scanner + writer: .Designer.cs -> edits -> .Designer.cs
├── EventWiring       handler in .cs + `+=` in .Designer.cs
└── Preview           real form in a panel, with fallback to the canvas
```

Decisions:

| Topic | Decision |
|---|---|
| Bitness | **x86** (`PlatformTarget x86`); AnyCPU would run 64-bit and break |
| Versioning | independent of the SDK, `0.1.0` first, shipped inside the SDK release like Studio |
| Distribution | `GTABridge.Designer-<ver>.zip` in the release (`pack-designer.ps1`) |
| Dependencies | only `System.Design`; **no compile-time reference to `GTABridge.dll`** (loaded by reflection) and no Roslyn (the save path scans the small `.Designer.cs` subset and uses the framework's CodeDom serializers for the values) |
| Rebuild | restart the design process (no assembly unload in .NET Framework) |

### 8.5 Compatibility contract (what makes it 100 %)

A form/kit is designable when:

- [ ] the layout lives in `InitializeComponent` (nothing laid out in the constructor);
- [ ] the class is `partial`, has a parameterless constructor and no `Application.Run`;
- [ ] the constructor does not touch the game (`UiWindow` is safe, `Player`/`Game` are not);
- [ ] controls are `public`, with a parameterless constructor and `[ToolboxItem(true)]`;
- [ ] properties are designer-serializable (`enum`, `string`, `int`, `float`, `Color`, `string[]`);
- [ ] events are `public event EventHandler`;
- [ ] `[DefaultValue]`, `[Category]` and `[Description]` are present (clean grid);
- [ ] no `UiWindow` inside the form (it belongs to the plugin);
- [ ] the designer runs **DPI-unaware**, like the game, so the preview matches.

`UiKit` already satisfies all of them; the checklist is what the designer must enforce and document.

### 8.6 Milestones

- [x] **D1.0** Skeleton: `tools/Designer/` with `Core` (net48), `Designer` (WinForms, x86) and
  `Tests`; outside `GTABridge.Managed.slnf`; one trivial test green. **Done on 2026-12-09**:
  `GTABridge.Designer.Core` (command line, `DesignerOptions`), `GTABridge.Designer.exe` (x86,
  DPI-unaware, window with the target) and `GTABridge.Designer.Tests` (15 tests green). The PE
  header says `0x014C` (x86) and the window opens with `MiUI` as target. Commands and decisions in
  [`tools/Designer/README.md`](tools/Designer/README.md).
- [x] **D1.1** `ProjectHost`: build the `.csproj` and resolve assemblies from its output plus the
  `GTABridge` package; clear error if the build fails. Tests. **Done on 2026-12-09**:
  `ProjectHost` runs `dotnet build` and asks `dotnet msbuild -getProperty:TargetPath` for the real
  output (no `bin` guessing, no Configuration dialog), `AssemblyResolver` probes that folder on
  `AssemblyResolve`, and `IProcessRunner` keeps the tests off MSBuild. **34 tests green**, including
  two gated by `GTABRIDGE_DESIGNER_PROJECT` that built the real `MiUI` project, resolved
  `MiUI.net.dll` and found its `Form` type (11 s).
- [x] **D1.2** `DesignHost` + toolbox: open a `*.Designer.cs`, create the root as its base type,
  apply the statements and show `UiKit` + `System.Windows.Forms` in the toolbox. Verified with
  `UITest\MainForm.Designer.cs` and `MiUI\MiForm.Designer.cs`. **Done on 2026-12-09**: `DesignHost`
  loads the compiled form on a `DesignSurface` (root = the real type; falls back to `Form` when the
  constructor is not design-safe, with the reason from `LoadErrors`), `DesignerToolbox` is a real
  `IToolboxService` (Windows Forms + one category per output assembly with controls) and the window
  has toolbox, canvas, `PropertyGrid` and status bar. **43 tests green**; the gated ones loaded
  `MiForm` and `MainForm` and added a `UiKit` control; the window opened `MiForm` with `UiKit` in the
  toolbox and 7 controls, **without hiding any DLL**.
- [x] **D1.3** Properties and events: `PropertyGrid` with `Style`/`Items` and the events tab.
  **Done on 2026-12-09**: `DesignerPropertyGrid` binds the selection (one or several controls) to
  the grid and adds the design-time `EventsTab`; `DesignerEventBindingService` (a real
  `IEventBindingService` registered in the surface) lists every public event and reads the handler
  the compiled form already wired (WinForms `EventHandlerList` and direct event fields). `DesignHost`
  subscribes to `IComponentChangeService` and exposes `IsModified`/`Modified`/`MarkSaved`; the
  window shows `*` in the title. `Style` (enum) and `Items` (`string[]`) use the standard
  `EnumConverter` and `StringArrayEditor`. **51 tests green** (8 new); the gated ones verified
  `Items` on the real `MiUI`/`UITest` forms.
- [x] **D1.4** Save: CodeDom back to `*.Designer.cs` preserving format and order; round-trip test
  (open → save → no diff). **Done on 2026-12-09**: `DesignerSnapshot` captures the live form at load
  (the framework marks the constructor's controls as inherited and read-only, so its serializer skips
  them); `DesignerWriter` compares that baseline with the form at save and edits only the changed
  statements, and `DesignerSource` patches the original text, so an untouched form is byte-for-byte
  the same. Supports changed properties (replaced in place or inserted in alphabetical order),
  renamed controls (field, `this.old` references and `// name` header), added controls (field,
  creation, block and `Controls.Add`) and removed controls. Values come from the framework's CodeDom
  serializers with the invariant culture (`1.5F`, `Color.FromArgb`, `new string[] { ... }`). The
  window has **Save** and `Ctrl+S`, and closing with unsaved changes asks first. **64 tests green**
  (13 new); the gated ones open the real `MiUI`/`UITest` forms, save without edits and assert the
  file is identical, change a property in a copy and add a `UiKit` control in another copy.
- [x] **D1.5** Event wiring: double click on an event → handler in `*.cs` + `+=` in the designer.
  **Done on 2026-12-09**: `DesignerEventBindingService` writes the binding as soon as the handler is
  picked (or the event row is double-clicked), with `DesignerEventWiring` patching both source
  files. `DesignerEventWriter` adds/replaces/removes the `+=` line after the properties of the
  control block (form events use `this.Load`, not `this.form.Load`), and `DesignerCodeFile` inserts
  the method before the class closing brace with the signature of the delegate
  (`EventHandler` → `object sender, System.EventArgs e`, `MouseEventHandler` → its own args) and the
  file's indentation. `DesignerFile` keeps the encoding, BOM and line endings and does not rewrite
  an unchanged file. The events tab offers a drop-down of compatible methods (`EventHandlerNameConverter`)
  and still accepts a new name; the `PropertyGridView` child, not the `PropertyGrid`, receives the
  double click, so both are hooked. `ShowCode` opens the code-behind at the handler (the shell
  association, Notepad as fallback). A control that is not in the `.Designer.cs` yet keeps the
  binding pending and `Save` writes it after adding the control. **81 tests green** (17 new); the
  gated one replaces `btnClose.Click` in a copy of the real `UITest`/`MiUI` form.
- [x] **D1.6** Editing: move, resize, snap, z-order, align, undo/redo and clipboard. **Done on
  2026-12-09**: the form is loaded from its compiled type, so the constructor's controls were marked
  `InheritedReadOnly` and neither the grid nor the standard commands touched them. `DesignHost` now
  replaces the inheritance service with `DesignerInheritanceService` (everything `NotInherited`),
  clears the attribute each designer cached and refreshes the descriptors, so the controls are
  editable and `ControlDesigner.SelectionRules` returns `Moveable`/`AllSizeable`. The surface gets
  a `MenuCommandService` (the framework registers cut/copy/paste, delete, select all, align, size,
  spacing, z-order, tab order, lock and the keyboard move/resize there), a
  `WindowsFormsDesignerOptionService` with snap lines on, a `CodeDomComponentSerializationService`
  with the `IDesignerSerializationService` adapter the clipboard needs, and a `DesignerUndoEngine`.
  The window has **File/Edit/Format** menus and `Ctrl+Z`/`Ctrl+Y`/`Ctrl+X`/`Ctrl+C`/`Ctrl+V`/
  `Delete`/`Ctrl+A`, arrows move, `Shift`+arrows resize, `Ctrl`+arrows snap and `Ctrl+Shift`+arrows
  snap the size; the shortcuts only run while the canvas has focus, so the property grid keeps its
  own keys. Undo/redo records property changes and a custom add/remove step with the parent and the
  index (`Controls`/`Parent` framework units cannot be restored for a compiled form and are
  filtered); z-order is saved by rewriting the `Controls.Add` lines and is undoable through a
  `DesignerCommands` step. **95 tests green** (14 new);
  the gated ones move `btnClose` in a copy of the real `MiUI` form and assert the new `Location`.
  Undoing an add keeps the instance in the design container until the session ends so redo can
  reuse it (documented in §8.8).
- [x] **D1.7** Live preview of the real form, with fallback to the canvas if the constructor throws.
  **Done on 2026-12-09**: `DesignerPreview` creates a second instance of the compiled root type and
  embeds it as a borderless child (`TopLevel = false`, `FormBorderStyle = None`) in an auto-scroll
  panel, centered, so the plugin paints as in the game without the design grid or selection handles.
  The window has a **Preview** button and `View > Preview` (`F5`); switching back restores the design
  canvas without reloading the surface. `Sync` copies the current designer state over the preview
  (the values `DesignerWriter` would save, including controls added or removed and the z-order), so
  unsaved edits show at once; the root `ClientSize` is read from the live design form because it is
  not browsable and the snapshot never carries it. The preview started as **read-only** (mouse,
  wheel and keyboard messages swallowed per control with a `NativeWindow`, so a click never ran a
  plugin handler); **on 2026-12-10 it became interactive** (see the D1.10 follow-up): the real
  controls handle the input and the handlers run, and `View > Run handlers in preview` switches
  back to the read-only mode when a handler that expects the game must not run. A constructor that
  is not design-safe makes `Load` return `false`, the reason stays in `Error` and the window keeps
  the canvas; when the design host itself fell back to a plain `Form`, **Preview** is disabled.
  `DesignerSnapshot` now records the resolved parent name (site fallback) instead of raw
  `Control.Name`, so the preview and the z-order grouping work when a control has no name.
  **102 tests green** (7 new); the gated one builds the real project, previews its form and checks
  that the control count matches the design root.
- [x] **D1.8** Studio integration (*Design* button) + `pack-designer.ps1` + release asset + CI.
  **Done on 2026-12-09**: `DesignerLauncher` (Studio Core) finds `GTABridge.Designer.exe` (configured
  path, next to Studio, a `Designer` folder, the `PATH` or the repository build), lists the project's
  `*.Designer.cs` (skipping `bin`/`obj`) and starts it detached with
  `--project … --form … --configuration Debug`. Studio has a **Design** button: with one form it opens
  straight away, with several a picker asks, and a project without a form gets a clear message.
  `StudioSettings.DesignerPath` + **Settings > Designer** pin the executable (file or folder), with
  Spanish/English texts and validation. `pack-designer.ps1` publishes the Release x86 build, drops the
  symbols, checks the PE header (`0x014C`) and produces `artifacts\GTABridge.Designer-<ver>.zip` with
  README, LICENSE and THIRD-PARTY. `release.ps1` attaches it to the SDK release and CI builds, tests
  and packs it (`designer` artifact). **158 Studio tests green** (12 new for the launcher) and the
  designer suite still 102/102.
- [x] **D1.9** End to end: edit `MiUI\MiForm.Designer.cs`, save, `dotnet build -t:Deploy` and verify
  in game (NUM9). **Done on 2026-12-09**: the real `MiUI` form was opened in
  `GTABridge.Designer.exe` (Debug, 7 controls), `titleBar.Title` was changed to `Mi menu D1.9` in the
  property grid and `lblHint` was moved from `(14, 282)` to `(26, 276)` with the keyboard (the * and
  the status bar confirmed both edits). **Save** rewrote exactly those two statements (2 insertions,
  2 deletions; every other byte identical, same encoding and line endings) and cleared the modified
  marker. `dotnet build -t:Deploy` compiled and deployed `MiUI.net.dll` with the other plugins
  disabled. In game **NUM9** opened the menu with the new title and the hint on the button row; the
  **Ajustes** tab still switched, the toggle and the slider worked and the menu closed with NUM9
  (`gtabridge-2026-12-09_185742.log`: `UiWindow<MiForm>: open`). After the check the sample form was
  restored and redeployed with `--no-incremental` (the string `Mi menu D1.9` is in neither the
  deployed DLL nor the source), and `UITest`/`UiMenu` were re-enabled.
- [x] **D1.10** UiKit 0.2.0: a real `UiTabControl` with pages, new controls and shape-based styles.
  **Done on 2026-12-09**: `UiTabControl : Panel` holds `UiTabPage : Panel` children, lays them in the
  content area and clips the non-selected ones with `Region` (no `Visible` or z-order churn), so a
  save after walking the tabs writes nothing about them. `UiTabControlDesigner :
  ParentControlDesigner` handles `WM_LBUTTONDOWN` on the strip, so in the designer a click changes
  page and the visible page's controls are selectable and editable. Six styles: `Segmented`,
  `Underline`, `Pills`, `Folder`, `Boxed` and `Rail` (vertical). New controls: `UiInput`,
  `UiStepper`, `UiBadge` and `UiDivider`. New variants that change the shape, not only the color:
  `Gradient`, `Raised`, `Pill` and `Neon` (button); `Dashed`, `Notch`, `Header` and `Glow` (card);
  `Timeline` and `Banded` (list); `Dots`, `Glow` and `Striped` (progress); `Ticks`, `Dots` and
  `Neon` (slider); `DayNight` and `Rocker` (toggle); `Folder` and `Boxed` (tabs); `Traffic` and
  `Solid` (title bar). `UiKitGallery` (`UiKitDemo.exe gallery`) shows every variant and `UiKitDemo`
  now uses `UiTabControl`. **Verified in the designer**: `UiKitDemo` opened and clicking *Ajustes*
  switched the page; in `UITest`, clicking *Ajustes* switched the page, clicking `toggleAuto` inside
  it selected `(310, 4) 42×24` and **Save** wrote only `this.tabs.SelectedIndex = 1;` for the chosen
  tab (no `Visible`, z-order or `Region` lines; the file was restored afterwards). **Verified in
  game**: **NUM0** opened the new `UITest` menu with the *Acciones* and *Ajustes* pages, clicking
  *Ajustes* showed the toggle and slider and both worked, and NUM0 closed it without an AV
  (`gtabridge-2026-12-09_193113.log`: `UiWindow<MainForm>: open`). `UiKit` builds as AnyCPU/net48 and
  now also references `System.Design` for the designer; the game resolves it from the GAC (the menu
  loaded in game). The designer suite (102) and the Studio suite (158) stay green.

  **Follow-up (2026-12-10), from the first real session with `MENUTEST`:** three rough edges, all
  fixed. (1) A second **Save** in the same session duplicated every control added since the load:
  `DesignHost.Save` now refreshes the baseline snapshot after writing and `DesignerWriter` skips a
  field that is already in the file. (2) `UiTabControl` had no way to add or remove pages and an
  empty one painted nothing in the preview or the game: the designer now offers the verbs
  **Add page**/**Remove page** and the **`TabPages`** editor (Add/Remove/Up/Down/Title), a dropped
  control starts with two pages, and an empty control paints its frame at run time. (3) The preview
  paired controls by `Name` only, so unnamed or duplicate-named controls collapsed into one: the
  snapshot now carries a unique `Key` per control and the preview pairs by it, with type/position
  as fallback. Because this host's runtime `PropertyGrid` does not draw its command links, the new
  **Control** menu and the canvas context menu expose the selected designer's verbs and modal
  property editors. **Verified in the designer** with `MENUTEST`: add a page, rename it in the
  `TabPages` dialog, save twice without duplicates, and preview with all the kit controls;
  **verified in game** (NUM0, *Acciones*/*Ajustes*) without an AV (`gtabridge-2026-12-10_114726.log`).

  **Same day, the preview became interactive:** it was read-only by design (a `NativeWindow` per
  control swallowed the mouse, the wheel and the keyboard so a click could not run a handler that
  expects the game), but that also kept a `UiTabControl` from switching page and a toggle from
  toggling, so the preview was "just a picture". The controls now receive the input and the
  plugin's handlers run, exactly like the real form; `DesignerPreview.Interactive` (the new
  **View > Run handlers in preview** item) turns them off and restores the read-only mode when a
  handler that calls the game API must not run (the designer process is x86 and a native access
  violation cannot be caught). The gated real-form test clicks the strip of a real `UiTabControl`
  and sends the mouse messages to the `UiToggle` of `UiKitDemo`, checks that both arrive and that
  `SelectedIndex` and `Checked` change (the toggle's `Click` is completed through `OnClick` when
  another window covers the `WindowFromPoint` check, so the test does not depend on the desktop
  stacking), and four unit tests cover the interactive default, a real
  `WM_LBUTTONDOWN` arriving at the control and the read-only mode swallowing it (also when it is
  switched on a loaded preview). **109 designer tests green**; the gated real-form save and preview
  checks pass with `UiKitDemo`.

- [x] **D1.11** UiKit 0.3.0: per-control colors and at least three more styles per control.
  **Done on 2026-12-10.** Every control now derives from `UiControl`/`UiPanel`, which expose
  `SurfaceColor`, `BorderColor`, `TextColor`, `MutedColor`, `AccentColor`, `OnAccentColor`,
  `TrackColor` and `KnobColor` (plus `DangerColor`/`SuccessColor`/`WarningColor` where they apply)
  in the `UiKit` category. A color that is not set follows `UiTheme` on every paint, so the global
  theme still works; setting one changes only that instance. `ForeColor` is honored for text and
  the `ShouldSerialize` methods keep the unset colors out of the `*.Designer.cs` (the gated
  real-project test adds a control, sets `SurfaceColor` and checks that exactly that line is
  written). The new styles are **Button** `Success`, `Soft`, `Glass`; **Badge** `Gradient`, `Soft`,
  `Square`; **Card** `Accent`, `Inset`, `Glass`; **Divider** `Dotted`, `Accent`, `Gradient`;
  **Input** `Outline`, `Soft`, `Search`; **List** `Sidebar`, `Checklist`, `Framed`; **Progress**
  `Neon`, `Ruler`, `Slim`; **Slider** `Segmented`, `Boxed`, `Minimal`; **Stepper** `Outline`,
  `Ghost`, `Split`; **Tabs** `Buttons`, `Minimal`, `Chips`; **TabControl** `Cards`, `Minimal`,
  `Framed`; **TitleBar** `Gradient`, `Minimal`, `Surface`; **Toggle** `Power`, `Plus`, `Star`.
  `UiKitGallery` (`UiKitDemo.exe gallery`) shows every style and a "Colores por control" row with
  cyan/green/custom instances. `UiKit` 0.3.0 builds with `-warnaserror`; 109 designer tests and 158
  Studio tests stay green.

- [x] **D1.12** UiKit 0.4.0: fill/hover/press colors for every style and configurable animations.
  **Done on 2026-12-10.** The second color pass adds `FillColor` (the style's main fill, so `Pill`,
  `Neon`, `Glass` and the rest accept a fill), `HoverColor`, `PressedColor`, `DisabledColor`,
  `SelectionColor`, `GlowColor`, `ShadowColor` and `HighlightColor`, and makes an explicit
  `BorderColor`/`TextColor` win in every variant (before, `Primary` ignored `TextColor`). Each
  control also exposes `AnimationEnabled`, `AnimationDuration` (ms) and `AnimationEasing`
  (`Linear`, `EaseOut`, `EaseInOut`, `EaseOutBack`, `Bounce`); hover/press, the toggle knob, the
  progress bar, the tab/list/stepper row highlight and the title bar close button tween with them.
  The toggle animation "did not play" because the shared animator created every channel with
  `Current = to`: the first frame already was the destination. `UiAnimator.Animate` now takes the
  `from` value, keeps a single timer and stops it when the last channel ends. Verified with a
  timed probe (toggle 0→0.19→…→1 and hover the same) and by painting every style with custom
  colors. `UiKit` 0.4.0 builds with `-warnaserror`; 109 designer tests and 158 Studio tests stay
  green.

- [x] **D1.13** Designer 0.1.1: the published zip carries the interactive preview.
  **Done on 2026-12-10.** The `GTABridge.Designer-0.1.0.zip` in `artifacts/` was packed at
  12:44:12, six seconds before the interactive preview landed (12:44:18): whoever downloaded it
  got the old read-only preview, where the form painted but a click on a tab or a toggle did
  nothing and the status bar did not mention the handlers. Both designer projects move to
  **0.1.1**, `.\pack-designer.ps1` repacks the zip from the current Release build (x86 checked) and
  the stale 0.1.0 zip is removed, so the window title, the Explorer file version (until now
  `Directory.Build.props` pinned it at the SDK `1.0.6`) and the preview status
  (`interactive, handlers run`) tell the two builds apart. Verified with the packaged exe on
  `MENUTEST`: `F5` showed the interactive status, a click switched to *Settings* (`label2`) and the
  toggle went from checked to unchecked. 109 designer tests and 158 Studio tests stay green.

- [x] **D1.14** Save after deleting a container: one removal per line.
  **Done on 2026-12-10.** Deleting `MENUTEST`'s `UiTabControl` failed to save with
  `Two edits overlap at offset 2769`, which is exactly the
  `this.uiTabControl1.Controls.Add(this.uiTabPage1);` line. That line is a statement of the tab
  control and the page's own `Controls.Add`, so `RemoveComponent` recorded the removal twice and
  `DesignerSource.Apply` rejected the overlap. `RemoveComponent` now receives the set of lines
  already removed and removes each one once, so deleting a container also deletes its pages and
  their controls without touching the rest of the file. Covered by a synthetic container test and
  by the gated real-form test that deletes `MENUTEST`'s `UiTabControl`, saves a copy and checks
  that the pages are gone while the title bar stays. 111 designer tests and 158 Studio tests stay
  green; the packaged designer is repacked as **0.1.2**, because the `0.1.1` zip was already
  downloadable and still had the overlap.

- [x] **D1.15** Settings dialog: useful preferences, persisted and applied live.
  **Done on 2026-12-10.** `File > Settings...` (`Ctrl+,`) opens a dialog with four groups:
  **Build** (`Debug`/`Release` for the next build, still overridden by `--configuration`),
  **Design grid** (show grid, snap to grid, size 2–64 px, snap lines and smart tags, pushed into
  the surface's `WindowsFormsDesignerOptionService` and applied to the live canvas),
  **Editor** (property order `Categorized`/`Alphabetical`, confirm on close and run preview
  handlers by default) and **Window** (remember position, size, toolbox and properties widths).
  `DesignerSettings` persists them in `%APPDATA%\GTABridge\Designer\settings.ini` as plain
  `key=value`, validates every value on load (a bad or out-of-range one falls back instead of
  breaking the window), writes through a temporary file and honours
  `GTABRIDGE_DESIGNER_SETTINGS` for a portable copy or a test. A saved rectangle that no longer
  touches a connected screen is ignored. Verified with the packaged exe: `Ctrl+,` opened the
  dialog, toggling **Show the grid** and accepting wrote `ShowGrid=false`, and closing stored the
  window size and panel widths. **122 designer tests** (11 new) and 158 Studio tests stay green;
  the zip is repacked as **0.1.3**.

- [x] **D1.16** UiKit 0.5.0: four more controls, end to end.
  **Done on 2026-12-10.** `UiComboBox` (Boxed, Underline, Filled, Pill, Outline) shows the chosen
  option and opens a floating list as a child of the form, so no new window steals the focus in
  game; it chooses above or below, scrolls wheeling, takes the arrows/Home/End/Enter/Escape, closes
  on an outside click and raises `SelectedIndexChanged`/`DropDown`/`DropDownClosed`.
  `UiRadioGroup` (List, Pills, Segmented, Cards, Dots) keeps one option selected, works with the
  mouse and the keyboard, animates the chosen dot and raises `SelectedIndexChanged`.
  `UiAccordion` (Card, Underline, Filled, Ghost, Accent) is a real container: children added from
  the toolbox or with `Controls.Add` live under the header, `Content` is the same collection, the
  body is clipped with a `Region` while the header animates, and the designer exposes
  **Expand**/**Collapse** verbs. `UiToolTip` (Bubble, Card, Accent, Outline, Dark) can be used like
  a `ToolTip` with `SetToolTip(control, text)` or explicitly with `ShowFor`/`ShowAt`, chooses above
  or below, and its `HTTRANSPARENT` window lets clicks pass through; it paints a dashed sample in
  the designer so it can be placed. The checkbox was intentionally left out: `UiToggle` already
  covers it with its `Check` style. `UiKitCatalog` and `UiKitGallery` show every style,
  `UiKitDemo.exe controls` is an interactive window for the four, and the four control checks in
  `UiKitControlsTests` verify the toolbox, the unchanged catalog round-trip, dropping and saving
  each control, and the live combo/radio/accordion/tooltip behavior; the fifth check is the
  private-font test of D1.17. **128 designer tests** and 158 Studio tests green.

- [x] **D1.17** Private fonts from a folder, without installing them.
  **Done on 2026-12-10.** `UiFonts` loads `.ttf`/`.otf`/`.ttc` with a process-wide
  `PrivateFontCollection`: `AddDirectory`, `AddFile`, `LoadDefault`, `HasFamily`, `GetFamily` and
  `Create`. The default folder is `Fonts` next to `UiKit.dll` (in the game
  `<GTA>\GTABridge\Fonts`; in the designer, the project output), and `GTABRIDGE_FONTS` points at
  another folder or a `;`-separated list. `UiTheme.Title`/`Body`/`Small`/`Mono` are no longer
  `readonly`, so a mod can set them to `UiFonts.Create(...)` before building the menu.
  `UiKitDemo\Fonts` ships Silkscreen and Press Start 2P, the `.csproj` copies them to the output and
  `PageAjustes` paints a label with Silkscreen; the designer runs the same constructor and shows
  the private font, which the gated test asserts. The probe confirmed that the private
  `FontFamily` works with the `TextRenderer` that `UiTheme.DrawText` uses; `AddFontResourceEx`
  alone did not make `new Font("name")` see the font, so `UiFonts.Create` is the supported path.
  Limits: a private font is assigned in code (the grid's font editor lists installed fonts) and
  the collection lives until the process ends.

- [x] **D1.18** First save on a form without fields, with designer formatting.
  **Done on 2026-12-10.** Authoring `MenuDemo` (a plugin menu, NUM9) through the design surface
  exposed two format bugs in `DesignerWriter`, both cosmetic but visible the first time a modder
  adds controls to a form that the template left empty: every creation was inserted right after
  the `{` with one leading newline, so the file ended up with a blank line between each pair of
  controls, and the first field went to `ClassBodyEnd - 1`, which wrote it on the class brace's
  line and left the brace at column 0. `DesignerSource` now exposes `ClassBodyLineStart`,
  `ClassIndent` and a `FieldsBlockStarted` flag; `AddCreation`/`AddSuspendLayout` insert at the
  first statement's line start when there is no `new` statement to append to; `AddField` writes
  the block above the class brace, with `ClassIndent + "    "` and a single blank line, and a new
  form's `Controls.Add` lines go in its own block instead of before `SuspendLayout`. The new
  `AddedControls_OnAFormWithoutFields_KeepTheDesignerLayout` test locks the exact output and
  **128 designer tests** stay green (with and without `GTABRIDGE_DESIGNER_PROJECT`); the zip is
  repacked as **0.1.4**.

- [x] **D1.19** New form from the designer: `<Name>.cs` + `<Name>.Designer.cs`.
  **Done on 2026-12-11.** Creating a menu by hand failed because the two files have to live inside
  the project folder and follow the Visual Studio template, so the designer now writes them:
  **File > New form...** (`Ctrl+N`), a toolbar button and `--project <csproj> --new-form <Name>
  [--folder <dir>]`. `DesignerFormScaffold` (Core) validates the class name (identifier, no keyword,
  no device name), refuses an existing file and a folder outside the project, derives the namespace
  from `RootNamespace` plus the folders, and writes UTF-8 without BOM / CRLF with the WinForms
  defaults (`AutoScaleDimensions`, `AutoScaleMode`, `ClientSize` 300×300, `Name`, `Text`,
  `components`, `Dispose`, empty fields block). After creating it the project is built and the form
  is opened, so the toolbox, Save and Preview work at once; with another form already loaded the
  pair is written and the window asks for a restart (assemblies cannot be unloaded). Verified with
  `C:\Users\ete\Documents\GTABridge\mimenu` (template project, empty `Menus` folder): the GUI dialog
  created `Menus\MenuForm` and a second form, both built and loaded on the canvas
  (`mimenu.Menus.MenuForm · 0 controls`), and `DesignerFormScaffoldTests` compile the pair, load it
  on a `DesignSurface`, add a button, save and compile the result again. **162 designer tests.**
  The first real session with `mimenu` closed two more things: the toolbox titles itself
  `Toolbox (WinForms only)` (and the status says what is missing) when the project's output has no
  control library, because the kit only reaches the toolbox through `bin\Debug` — `mimenu` needed
  `<ProjectReference Include="..\UiKit\UiKit.csproj" />`, which also makes the package's `Deploy`
  copy `UiKit.dll` to the game; and `FindFormType` resolves the type by **namespace + class** read
  from the `*.Designer.cs`, so `Menus\MainForm` and a root `MainForm` no longer load each other.
  Verified on `mimenu\Menus\MainForm.Designer.cs`: `mimenu.Menus.MainForm · 0 controls`, the
  toolbox with the 18 `UiKit` controls and a `UiKit.UiButton` added from it.

- [x] **D1.20** Rebuild with the designer open: shadow copy of the output.
  **Done on 2026-12-11.** `dev.ps1` failed with `MSB3026`/`MSB3027` ("being used by another
  process", blocked by `GTABridge.Designer`) because `Assembly.LoadFrom` on
  `bin\Debug\mimenu.net.dll` keeps the file mapped for the life of the process. `AssemblyShadow`
  copies the output to `%TEMP%\gtabridge-designer-shadow\<pid>-<random>` (no `.pdb`, no `ref\`,
  folders of dead processes removed on start, three retries per file for a build that is
  finishing) and the window loads the form, resolves the dependencies and fills the toolbox from
  the copy. The original `bin\` is free: verified with `mimenu` (designer open, `dotnet build`
  exited 0 while the form stayed loaded). The session keeps the copy it loaded, so designing a new
  build still needs a restart. 3 tests, **162**.

- [x] **D1.21** UiKit 0.6.0: the two traps the real menu exposed.
  **Done on 2026-12-11.** `mimenu`'s `MainForm` showed both: (1) `UiList` painted its three sample
  rows only in the designer, so a list without `Items` was invisible in the preview and in the game
  (the cursor changed over an empty rectangle) — the canvas keeps the samples and the runtime draws
  a muted `Sin elementos` in the first row; (2) `UiAccordion` kept its height and clipped the body,
  so expanding it did not move anything below — at runtime and in the preview it now grows and
  pushes the sibling controls below it (absolute offsets captured at form creation, so toggles,
  partial animations and external resizes stay consistent), `PushSiblings=false` restores the fixed
  height clip, a docked accordion never pushes and the design canvas still only clips so the save
  keeps the authored layout. The gated `UiKitControlsTests` check the new runtime accordion (height
  40/160 and the label below at 80/200) against the real `UiKitDemo`; 162 designer tests green.

- [x] **D1.22** A UiKit update reaches the designer on the first try.
  **Done on 2026-12-11.** A kit built in `UiKit\bin\` was invisible to the designer (it loads the
  *mod's* output and shadow-copies it) and to the game (`<game>\GTABridge\UiKit.dll`), so a fix
  could still look broken after a clean kit build. `UiKit\deploy.ps1` builds the kit, refreshes
  `UiKit.dll` (+ `.pdb`/`.xml`) in every `…\bin\<config>\` that already has a copy (`mimenu`,
  `UiKitDemo`, …) and in the game folder (`GTABRIDGE_GAME_FOLDER`/`-GameFolder`), respects
  Debug/Release and fails if a SHA-256 differs; `-Check`, `-SkipGame` and `-NoBuild` narrow it.
  The rule is in `AGENTS.md` (section *UiKit updates*), the kit README and the designer README.
  Verified with `-Check` after a full run: 0.6.0, 152576 bytes, `0D5E5431F43C…` in `mimenu`,
  `UiKitDemo` and the game.

- [x] **D1.23** UiKit 0.7.0: two accordions can be stacked in the canvas.
  **Done on 2026-12-11.** `mimenu`'s form exposed it: a folded section kept the height of the
  unfolded one and clipped the body, so its invisible rectangle owned the space below the header;
  a second section dropped there was covered (or became a child of the first) and the canvas could
  not be stacked. Now the control's height is the visible state: folding shrinks it to the header,
  the canvas pushes the controls below it like the game, and opening a form moves nothing (the
  authored layout is the state). A folded `Size` is saved with **`ExpandedHeight`** (written by the
  designer itself), and the sibling offset is **relative** to the height change instead of absolute
  positions captured at creation. `PushSiblings = false` keeps the fixed height and the region
  clip; a docked accordion changes height but does not push. Verified with `UiKitDemo` in the
  designer and with a real `mimenu` form (two folded sections at `Top` 13 and 53; expanding the
  first moves the second to 173 and back), 162 designer tests green.

- [x] **D1.24** The designer saves the form's size.
  **Done on 2026-12-11.** A form resized in the canvas reopened at its old size (300×300 in
  `mimenu`). `ClientSize` is `[Browsable(false)]` on `Control`, so `DesignerSnapshot` never carried
  it, `DesignerPropertyFilter` writes `ClientSize` instead of `Size` for the root, and the save had
  nothing to compare: **Save** wrote every other property and left the old `ClientSize`. The
  snapshot now captures it explicitly for the root, the writer replaces the existing
  `this.ClientSize = new System.Drawing.Size(...)` statement, and the preview receives it from the
  snapshot instead of the old workaround. `ResizedForm_WritesTheClientSize` locks it (resizing the
  form to 500×420 replaces 320×200) and the untouched-form test stays byte-for-byte; **163 designer
  tests** green. Designer **0.2.1** (repacked and delivered to `GTABridge-Setup`).

- [x] **D1.25** A dedicated folder for private fonts.
  **Done on 2026-12-11.** A downloaded font that is not installed in Windows could not be used in a
  form designed with the designer: the form's `UiFonts.Create` looked in `<output>\Fonts` and the
  user had to guess that path. The designer now has **`%APPDATA%\GTABridge\Designer\Fonts`**
  (`GTABRIDGE_DESIGNER_FONTS` overrides it), created on startup with a `README.txt`;
  `File > Fonts folder...` opens it. `DesignerFonts.Register` adds it to `GTABRIDGE_FONTS` before the
  form constructor runs, and every build copies the `.ttf`/`.otf`/`.ttc` files to
  `<output>\Fonts`, so the canvas and the preview see them and `dotnet build -t:Deploy` copies the
  output folder (fonts included) to `<game>\GTABridge`. Verified with the downloaded
  `rage italic.ttf` (family **Rage Italic**): the designer's folder loads it, the `mimenu` form shows
  it in the title and it is in the game folder. 7 new `DesignerFontsTests` (the path, the README,
  the filter, the copy, the merge and the environment), **170 designer tests** green.
- [x] **D1.26** Square variants for the controls that only had rounded boxes.
  **Done on 2026-12-11.** **UiKit 0.8.0** adds a `Square` style (straight corners, radius 0) to
  `UiButton`, `UiCard`, `UiInput`, `UiComboBox`, `UiStepper`, `UiAccordion`, `UiToolTip`,
  `UiProgress`, `UiSlider` and `UiRadioGroup`, mirroring each one's base style; `UiBadge.Square`
  changes from radius 3 to 0. The controls that already had a straight variant (`UiList.Plain`,
  `UiTabs.Underline`, `UiToggle.Check`, `UiTitleBar`, `UiDivider`, ...) are unchanged. The gallery
  picks the new values up from the enums. The kit was rebuilt and `deploy.ps1` left 0.8.0
  (154,112 bytes, SHA-256 `FCF1BD70FD15…`) in `mimenu`, `UiKitDemo` and the game.

- [x] **D1.27** `UiLabel` and the UiKit font properties.
  **Done on 2026-12-11.** The label-like control and the font properties are in **UiKit 0.9.0**.
  `UiControl` and `UiPanel` expose **`FontFamily`**, **`FontSize`** and **`FontStyle`** in the
  **UiKit** category: when one is set, the private family from the fonts folder wins over the
  standard `Font` (which is hidden from the grid, so the Windows editor that only lists installed
  fonts is not in the way). `UiFontFamilyConverter` lists the folder's families first and the
  installed ones after, and calls `UiFonts.Refresh()` when the dropdown opens, so a `.ttf` copied
  with the designer open appears without a restart. `UiLabel` is the label (`TextAlign`,
  `UseMnemonic`, `AutoSize`, `Padding`, `GetPreferredSize`) with the same font properties.
  Verified in the real designer with `FontLabelDemo`: selecting `Rage Italic` repainted the canvas
  immediately, **Save** wrote `this.probeLabel1.FontFamily = "Rage Italic"` (and `FontSize`), and a
  new font added while the designer was open appeared in the dropdown and was applied live. The
  gated `UiLabel_PrioritizesTheUiKitFontProperties` locks the priority, the hidden `Font` and the
  converter; **171 designer tests** green. The only restart is the one-time `UiKit.dll` update.

- [x] **D1.28** Do not freeze the colours a control derives from another one.
  **Done on 2026-12-11.** A `Click` handler on a `UiButton` that set `SurfaceColor`/`ForeColor` did
  nothing. The handler ran, but **Save** had already written `FillColor`, `TextColor`, `HoverColor`,
  `PressedColor` and `DisabledColor` from the previous session: the snapshot compares values, so
  changing `SurfaceColor` also changed the `FillColor` getter and the writer stored the derived copy
  as an explicit value; from then on `FillColor` shadowed `SurfaceColor` and `TextColor` shadowed
  `ForeColor`. `DesignerWriter` now asks `PropertyDescriptor.ShouldSerializeValue` before adding a
  property that is not in the file yet and keeps updating an existing statement (so a reset still
  reaches the file). `mimenu`'s `uiButton1` was cleaned of the five frozen lines; the real form and
  event, invoked through `Control.OnClick`, went from purple/white to white/black. Three tests:
  `DerivedColor_FollowsTheBaseInsteadOfBeingWritten`,
  `NewControl_WritesOnlyThePropertiesItSerializes` and
  `ResetColor_StillUpdatesAnExistingStatement`; **174 designer tests** green.

- [x] **D1.29** Drop controls on a `UiTabControl` and reopen on the saved tab.
  **Done on 2026-12-11.** With a non-first tab active, a toolbox control either disappeared or went
  back to the previous page: `TabPageCollection.Add` sends the new control to the selected page and
  the framework then calls `SetChildIndex(child, 0)` on the **tab control**, where the child is no
  longer present; the base collection throws `ArgumentException` ("child is not a child control of
  this parent") and `ToolPicked` swallows it. `TabPageCollection.SetChildIndex` now applies the
  index in the page that holds the child. In the same pass, `SelectedIndex` is honored when the
  `*.Designer.cs` writes it before its `Controls.Add` lines (`EffectiveSelectedIndex`), so the form
  reopens on the tab that was chosen instead of the first one. Verified in the real Designer with
  `mimenu`: with `Console` active, a `UiInput` was saved as
  `this.uiTabPage5.Controls.Add(this.uiInput3)`, and reopening the form showed `Console` with the
  input; a second **Save** without edits was byte-identical. Gated tests
  `NewControl_DroppedOnATabControl_GoesToItsSelectedPage` and
  `TabControl_HonorsASelectedIndexSavedBeforeItsPages`; **176 designer tests** green. The fix ships
  in **UiKit 0.9.1**; no Designer rebuild is needed.

- [x] **D1.30** The toolbox uses the tab page that is on screen.
  **Done on 2026-12-11.** After D1.29 the control was created, but it still landed in the page of
  the **selected** component: with a `UiCard` selected in `Player` and the `Console` tab on screen,
  `IToolboxUser.ToolPicked` used that page and the card appeared behind `Console` (only its selection
  adorner was visible). `DesignHost.AddFromToolbox` now calls `SelectVisibleTabPage` first: it walks
  the selected control's ancestors, and if it finds a tab page that is not the host's `SelectedPage`
  (or a nested tab control inside such a page) it selects the visible page, so the framework creates
  the control there. The host is recognised by its `SelectedPage` property, so the core keeps no
  reference to the kit. Verified with the real `mimenu` in Designer 0.2.4: card selected in `Player`,
  click `Console`, add a `UiCard` -> `this.uiTabPage5.Controls.Add(this.uiCard2)` and
  `SelectedIndex = 2`; the card is on screen. Gated test
  `Toolbox_UsesTheVisibleTabPage_EvenWhenTheSelectionIsOnAHiddenPage`; **177 designer tests** green.
  Packed as **Designer 0.2.4**.

- [x] **D1.31** A drag must not reparent a control into a hidden tab page.
  **Done on 2026-12-11.** The user's step-by-step exposed the remaining path: a `UiBadge` added to
  `Console` was **dragged** inside the visible page and ended up inside `uiTabPage3` (`Player`).
  The non-selected pages were clipped with `Region`; the designer did not paint them, but their
  control tree still answered the drop hit test, so the control under the pointer was the nested
  `UiTabControl` of the hidden `Commands` page. **UiKit 0.9.2** hides the non-selected pages with
  `Visible` and clears the old region: hidden pages, and all their children, are out of the
  designer's hit test, the mouse and the painting. `UiTabPage.Visible` is `[Browsable(false)]` and
  `DesignerSerializationVisibility.Hidden`, and `DesignerSnapshot` no longer captures `Visible`
  when the property is hidden, so walking the tabs and saving still writes only `SelectedIndex`.
  Verified with the packed Designer 0.2.4 + UiKit 0.9.2 on the real `mimenu`: add a `UiBadge` on
  `Console`, drag it 150 px; **Save** keeps `this.uiTabPage5.Controls.Add(this.uiBadge1)` and a new
  `Location`, with no `Visible` lines in the file. `UiKit 0.9.2` is deployed to `mimenu`,
  `UiKitDemo` and the game. Packed as **Designer 0.2.5**: it also skips a property the control
  hides (`Visible` on `UiTabPage`) in the snapshot, so the visibility the tab control manages never
  reaches the file.
- **Designer 0.2.6 — transparent background.** A top-level form cannot take
  `BackColor = Color.Transparent` (Windows Forms throws *Control does not support transparent
  background colors*): the transparent background is a `TransparencyKey` equal to the form's
  `BackColor`. **Window > Transparent background** sets and clears the pair through the change
  service (so undo and the save path see it), moves the key with the background color while the
  form stays transparent, keeps the canvas honest by painting a checkerboard in the form's `Paint`
  event (design-time only, and the preview does the same), and leaves the `*.Designer.cs` with the
  ordinary `this.TransparencyKey = ...` statement, so Visual Studio and the game get it too.
  `UiWindow<TForm>.BackgroundOpacity`/`BackgroundColor` add the background-only counterpart of
  `Form.Opacity`: a translucent, topmost, click-through (`WS_EX_TRANSPARENT|WS_EX_LAYERED|
  WS_EX_NOACTIVATE`, a tool window) veil behind the transparent form, so the game shows through the
  background dimmed while the controls keep their own opacity. Verified on the real `mimenu` form
  over a fake game window (the keyed background shows the 60 % veil; the checkerboard appears in
  the canvas; WindowFromPoint over the keyed area returns the game, not the veil) and with
  `WindowFromPoint`/`GetLayeredWindowAttributes`; 181 designer tests and 231 SDK tests.

### 8.7 Closure criterion

1. [x] Opens `UITest\MainForm.Designer.cs` and `MiUI\MiForm.Designer.cs` with **zero** assembly
   errors and **without hiding** any DLL. (D1.2 and the gated tests; D1.9 opened `MiUI` from the GUI
   with all its dependencies in place.)
2. [x] Change a `Style`, move a control, edit `Items`, add a button and wire `Click`; save and the
   project compiles without manual fixes. (D1.3–D1.6 tests do it on copies of the real forms,
   including the `+=` line and the handler; D1.9 changed a property and moved a control on the real
   project, saved two statements and compiled/deployed it without fixes.)
3. [x] `design.ps1` is no longer needed for the mods. (It was the 64-bit UiTools workaround that moved
   `GTABridge.dll`, `*.net.dll` and `EasyHook*` out of `bin`; the designer is x86, loads them and
   hides nothing. The old script is left in `MiUI` only as history.)
4. [x] Tests green and CI builds/packs the x86 designer. (109 designer tests and 158 Studio tests;
   CI run `48424289767` built, tested, packed and uploaded the `designer` artifact.)
5. [x] Verified in game: the menu edited in the designer looks and works the same. (D1.9, NUM9:
   `Mi menu D1.9`, the moved hint, the settings tab and a clean close.)
6. [x] A real `UiTabControl` with pages: the designer switches tabs with a click, each page's
   controls are editable and a save does not rewrite the pages, and the pages switch in game.
   (D1.10: `UiKitDemo`/`UITest`, `SelectedIndex` as the only saved statement, NUM0 with Acciones and
   Ajustes working, `gtabridge-2026-12-09_193113.log`; the 2026-12-10 follow-up adds/removes and
   renames pages from the designer and closes the second-save duplication, with `MENUTEST` and the
   `gtabridge-2026-12-10_114726.log` game check.)

### 8.8 Risks and limits

- **x86 mandatory**: a 64-bit host would need `GTABridge` and the plugins rebuilt as AnyCPU.
- **One process per design session**: no assembly unload in .NET Framework; a rebuild means
  restarting the designer (same as VS's design server). The rebuild itself is possible with the
  designer open: D1.20 loads the assemblies from a **shadow copy** in `%TEMP%`, so `bin\` stays free
  and `dev.ps1` builds and deploys while the form is being designed
  (`AssemblyShadowTests` locks the behavior: the original file can be replaced while the copy is
  loaded).
- **Code serialization is the risky 20 %**: preserving formatting, comments and order, and naming
  event handlers without collisions. D1.4 solves it by patching the original text instead of
  regenerating it; the remaining limits are resources (images/icons need a `.resx`) and a new
  container with children added in the same save, whose `Controls.Add` may land outside the
  container block.
- **Compiled form and undo**: `BeginLoad(Type)` runs the constructor and the framework marks its
  controls `InheritedReadOnly`; D1.6 replaces the inheritance service so the grid and the standard
  commands work. The framework undo cannot restore `Controls`/`Parent` for such a form (it can clear
  the whole form), so D1.6 filters those notifications and records add/remove itself with the parent
  and index. Z-order is saved and undoable (the `DesignerCommands` step captures the child order);
  undoing an add keeps the instance in the design container until the session ends so redo can reuse
  it.
- **Preview only if the constructor is design-safe**; otherwise the canvas is the fallback. The
  preview is a second instance and, by default, **interactive**: the controls handle the input and
  the handlers run; **View > Run handlers in preview** makes it read-only (input swallowed) for a
  handler that does not have the game.
- **DPI**: the designer must be DPI-unaware (like `gta-vc.exe`) or the preview will not match.

### 8.9 UiKit 0.2.0 — pages, new controls and shape-based styles

The kit that the designer offers in its toolbox grew with D1.10 (all of it lives in the companion
`UiKit` sample project outside this repository, next to `MiUI`/`UITest`; the designer discovers the
controls by reflection, so no host change was needed):

| Control | Styles |
|---|---|
| `UiTabControl` + `UiTabPage` | `Segmented`, `Underline`, `Pills`, `Folder`, `Boxed`, `Rail` |
| `UiButton` | + `Gradient`, `Raised`, `Pill`, `Neon` |
| `UiCard` | + `Dashed`, `Notch`, `Header`, `Glow` |
| `UiList` | + `Timeline`, `Banded` |
| `UiProgress` | + `Dots`, `Glow`, `Striped` |
| `UiSlider` | + `Ticks`, `Dots`, `Neon` |
| `UiToggle` | + `DayNight`, `Rocker` |
| `UiTabs` | + `Folder`, `Boxed` |
| `UiTitleBar` | + `Traffic`, `Solid` |
| `UiInput` (new) | `Boxed`, `Underline`, `Filled`, `Pill` |
| `UiStepper` (new) | `Boxed`, `Pill` |
| `UiBadge` (new) | `Solid`, `Outline`, `Dot`, `Tag` |
| `UiDivider` (new) | `Line`, `Dashed`; horizontal or vertical |

The tab control is the one that changes how a form is designed: `UiTabPage` is a `Panel` (not a
`UserControl`), so dropping controls inside a page and clicking the strip in the designer edits
each page in place. `UiTabControlDesigner` is a `ParentControlDesigner` that routes
`WM_LBUTTONDOWN` on the strip to `SelectedIndex`. The selected page is shown by clipping with
`Region`, so `Visible` and the z-order never change and the generic save path writes only what the
user edited. `UiKitGallery` (`UiKitDemo.exe gallery`) shows every variant side by side.

Pages are managed like the Windows Forms `TabControl`: dropping the control creates two pages; with
the control selected, **Control > Add page**, **Remove page** and **TabPages...** (also on the canvas
context menu) add, remove, rename and reorder them. The page title is `Text`; `UiTabPage` makes it
browsable again because a plain `Panel` hides it. An empty control paints its frame outside the
designer instead of vanishing, so the preview and the game always show it.

### 8.10 UiKit 0.3.0 — colors per control and three new styles per control

The 2026-12-10 request was that the modder can set the colors of each control from the property
grid, as with `BackColor`/`ForeColor` in Windows Forms, instead of the colors being hardcoded in
`UiTheme`. `UiKit` 0.3.0 adds the `UiKit` category to every control:

| Property | Role | Default |
|---|---|---|
| `SurfaceColor` | body fill | `UiTheme.Surface` |
| `BorderColor` | borders and separators | `UiTheme.Border` |
| `TextColor` | primary text | `UiTheme.Text` (or `ForeColor` when the mod changes it) |
| `MutedColor` | secondary text and labels | `UiTheme.TextMuted` |
| `AccentColor` | selection, focus, main fill | `UiTheme.Accent` |
| `OnAccentColor` | text/icons over the accent | `Contrast(AccentColor)` |
| `TrackColor` | bars and sunken areas | `UiTheme.Surface` |
| `KnobColor` | slider/toggle knob | `Color.White` |

Each property is nullable internally: unset follows `UiTheme` live (the old behavior), set changes
only that instance, and `ShouldSerializeX`/`ResetX` keep the default out of the designer file. The
existing aliases `UiBadge.Accent` and `UiProgress.Color` are kept for source compatibility but
hidden from the grid (use `AccentColor`). `UiCard` and `UiTabControl` derive from `UiPanel`, which
exposes the same colors.

The styles added on top of 8.9 are:

| Control | New styles | Total |
|---|---|---|
| `UiButton` | `Success`, `Soft`, `Glass` | 13 |
| `UiBadge` | `Gradient`, `Soft`, `Square` | 7 |
| `UiCard` | `Accent`, `Inset`, `Glass` | 10 |
| `UiDivider` | `Dotted`, `Accent`, `Gradient` | 5 |
| `UiInput` | `Outline`, `Soft`, `Search` (with a magnifier) | 7 |
| `UiList` | `Sidebar`, `Checklist`, `Framed` | 8 |
| `UiProgress` | `Neon`, `Ruler`, `Slim` | 9 |
| `UiSlider` | `Segmented`, `Boxed`, `Minimal` | 8 |
| `UiStepper` | `Outline`, `Ghost`, `Split` | 5 |
| `UiTabs` | `Buttons`, `Minimal`, `Chips` | 8 |
| `UiTabControl` | `Cards`, `Minimal`, `Framed` | 9 |
| `UiTitleBar` | `Gradient`, `Minimal`, `Surface` | 7 |
| `UiToggle` | `Power`, `Plus`, `Star` | 7 |

`UiKitGallery` wraps its sections and shows every style, plus a **Colores por control** row built
from the same controls with cyan/green/custom colors. The designer tests are unchanged in count
(109); the gated save test now also writes a `SurfaceColor` and checks the line, and the preview
test clicks a real tab strip and sends `WM_LBUTTON*` to a real toggle (completing the `Click`
through `OnClick` when the desktop covers `WindowFromPoint`). `UiKit.csproj` moved to **0.3.0**.

### 8.11 UiKit 0.4.0 — full palette per style and configurable animations

The 2026-12-10 follow-up found two limits: a style such as `Pill` had no property to change its
fill (the body was a blend only some variants exposed), and several colors that one variant accepted
were ignored by another. `UiKit` 0.4.0 makes the palette explicit and adds motion:

| Property | Role | Default |
|---|---|---|
| `FillColor` | main fill of the style | what the variant picks (`AccentColor` in `Primary`, `SurfaceColor` in `Secondary`, `DangerColor` in `Danger`, …) |
| `HoverColor` | fill under the pointer (animated) | the style lightens the fill |
| `PressedColor` | fill while pressed | the style darkens the fill |
| `DisabledColor` | fill when disabled | fill blended with `TrackColor` |
| `SelectionColor` | selected row/tab | `AccentColor` |
| `GlowColor` | halo of `Neon`/`Glow` and the progress bar | `AccentColor`, or the fill in bars |
| `ShadowColor` | shadows, dark bevels and pressed tint | `Color.Black` |
| `HighlightColor` | light lines, gradient end and hover tint | `Color.White` |

`ResolveFill` applies the base fill, then hover and press with the animation level, then the
disabled fill; `StyleBorder`/`StyleText` make an explicit `BorderColor`/`TextColor` win in every
variant. Style-specific colors keep their own properties: `UiButton.DangerColor`/`SuccessColor`,
`UiTitleBar.DangerColor`/`WarningColor`/`SuccessColor`, `UiInput.PlaceholderColor`/`CaretColor`,
`UiBadge.DotColor`, `UiDivider.LineColor`/`LabelColor`.

Motion is part of the base classes: `AnimationEnabled` (default `true`), `AnimationDuration`
(milliseconds, default 160, `0` = instant) and `AnimationEasing` (`Linear`, `EaseOut` = the old
curve, `EaseInOut`, `EaseOutBack`, `Bounce`). The single-timer `UiAnimator` now takes the starting
value of each channel, so a re-entry continues from the current frame, and it removes the channel
when it finishes. The toggle bug was exactly that: `Current` started at the destination and the
knob jumped; the timed probe reads `0 → 0.19 → 0.36 → … → 1.00` over ~160 ms. The same animation
drives the button hover/press, the progress value, the hovered row of `UiList`/`UiTabs`/
`UiTabControl`/`UiStepper` and the close button of `UiTitleBar`. `UiKitGallery` gained a row with a
filled `Pill`, a custom `Neon`, a slow `EaseOutBack` button, a custom bar/card and an animated
toggle. `UiKit.csproj` moved to **0.4.0**; 109 designer tests and 158 Studio tests stay green.

---

## 9. Open loose ends (non-blocking for the current phase)

- [ ] **Own Discord** and link it in `README`, the package README and the site.
- [ ] **Reservation of the `GTABridge.*` prefix** on nuget.org (email to `account@nuget.org`).
- [ ] **Out-of-date template README** in 1.0.0/1.0.1 (it says the SDK is not published).
  Fixed in the repo; it ships in the next package version.
- [ ] Upload the **social preview** by hand (Settings → General → Social preview, `assets/banner.png`).
- [ ] Review the pre-existing AV on closing with the smoke (§5.31): fixed with `CVehicle.Delete()`,
  but it is worth leaving it covered by the closing smoke.
- [ ] `GameVersion` `internal` and VC only (see §1); `CPauseMenu` without ground truth (see §2).
- [ ] X1/X2 and delta in exclusive fullscreen (see §5); `ObjectPath` and `HasSaveGameFinished` (see §6.3).

---

## 10. Future phases

### 10.1 Publication and quality gate

- [x] ~~Build from a clean clone without `local.props` or machine paths.~~
- [x] ~~Tests, CI, `Generated/` and catalog green; `release.ps1` generates packages and an installable zip.~~
- [x] ~~Complete user documentation: install, build, first mod, report a bug,
  compatibility and support.~~
- [x] ~~`CHANGELOG.md` up to date and release notes.~~
- [x] ~~Public repo, Pages, Issues, Discussions and release `v1.0.1`.~~
- [ ] Support channel tested with a real case (log + `crash-*/` + minidump).

### 10.2 Later maintenance

- [ ] **English translation (1.1.0).** Site (36 pages), the package READMEs and the **9,953
  XML comments** of 342 C# files. 1.0.x is published in Spanish by a deliberate decision; the
  scope and the glossary are in [`docs/publicacion.md`](docs/publicacion.md).
- [ ] **Keyboard navigation while a window is open (idea, 2026-12-11).** The keys already reach
  both the game (`Game.Input.IsKeyJustPressed`) and the menu, and `UiWindow<TForm>.IsOpen` lets a
  mod implement arrows itself, which is enough for the mouse-first menus. A future convenience
  would be a `UiWindow<TForm>` event with the keys pressed while the window is open, raised on the
  window thread, so the form does not have to poll or marshal from the game thread.
- [ ] Deprecation window: `[Obsolete]` in the N minor and removal in the next MAJOR.
- [ ] Review offsets/wrappers when a fix affecting VC 1.0 EN appears.
- [ ] Keep expanding `Verified` as the community exercises commands.
- [ ] GTA III and San Andreas: **frozen**; they would only be resumed with an explicit decision and a
  new scope.

### 10.3 Custom pickups (closed 2026-12-12)

> **Status 2026-12-12: implemented and closed in game** (wrapper, easy layer, manager, tests, docs,
> the P tour in `VCGameplayDemo` — retired later the same day — and three logged sessions). The
> closure evidence is the `gtabridge-2026-12-12_134205.log` / `gtabridge-2026-12-12_135902.log`
> pair cited below.

- [x] ~~**Goal.** Let a mod create a pickup with its own configuration from `GTABridge.Gameplay`, in
  the same easy style as the rest of the CLEO layer: position, model, aura color, collection
  radius, the action/script that runs when it is collected, whether it can respawn (and after how
  long), pickup kind (weapon with ammo, money, health/armour, collectable), optional radar blip
  and text key, and lifecycle inside `MissionScope`. It stays managed: no CLEO ABI or installed
  CLEO is required (§11).~~
- [x] ~~**Wrapper level (`GTABridge.ViceCity`).** Verify, complete and document what the binary
  already exposes.~~ **Done (2026-12-12).**
  - Corrected the `tPickupMessage` fields against reVC: it is the **floating label** drawn by
    `RenderPickUpText` (screen position, scale, colour, out-of-stock/quantity, money), **not** the
    aura of every pickup. `CPickup.Effects` was really two bit flags at 0x30 and is now `Flags` +
    `WasAmmoCollected`/`WasControlMessageShown`. `GenerateNewOne` takes a `string` text key and
    semantic parameters; `TryGet`/`TryGetActive` and `DetachObjects` were added, and
    `CObject.PreRenderEffects` exposes the CEntity flag at 0x55 bit 6.
  - The native aura colour is selected by `CPickups::DoPickUpEffects` from the model/weapon, so a
    custom colour is drawn by the manager (`DRAW_CORONA`) instead of writing the shared colour
    table.
  - Radius: the game's own touch test is hardcoded (~1.8 units of 3D distance); the custom radius
    is a managed 3D distance check in `PickupManager`, which also removes the object from the
    native table so the two rules never fight.
- [x] ~~**Easy layer (`GTABridge.Gameplay`).** New `CustomPickup` + `PickupOptions` built on the
  existing `Pickup` struct and `PickupType`.~~ **Done (2026-12-12).**
  - `CustomPickup.Create(options)` / `CustomPickup.SpawnAt(position, options)`; `PickupOptions`
    carries `Model`, `Position`, `Type`, `Kind` (`Weapon(weapon, ammo)`, `Money(amount)`,
    `Health`, `Armour`, `Collectable(reward)`, `None`), `Radius`, `AuraColor`, `AuraSize`,
    `Respawn` (`TimeSpan?`, null = never), `Blip`, `TextKey`, `Persistent`, `CanCollect`
    (`Func<CustomPickup, bool>`), `OnCollected` (`Action<CustomPickup>`) and
    `OnCollectedRoutine` (`Func<CustomPickup, IEnumerator>`).
  - `OnCollectedRoutine` runs through `CoroutineRunner`, which follows the same `Wait`,
    `yield return null` and nested-enumerator rules as `Script`.
  - `CustomPickup.PickupCollected` (static event) reports every collection on the game thread.
  - Idempotent `Remove()`, `RespawnNow()`, `IsCollected`, `IsAlive`, `HasBeenCollected`,
    `Position` and `Radius` at runtime; respawn calls `GenerateNewOne` again and reports -1 when
    the 336-slot table is full.
- [x] ~~**Ticking and cleanup.**~~ **Done (2026-12-12).** `PickupManager` is subscribed to
  `GameTicking` once, draws the aura, checks the 3D radius, applies the effect, dispatches the
  callbacks and owns the respawn timers. `CustomPickup.Create` registers `Remove` through
  `MissionScope.TrackCleanup`, so the usual scope close deletes the pickup, its blip and its
  object. No per-pickup timer or thread.
- [x] ~~**Persistence.**~~ **Done (2026-12-12).** The object is detached from the native pickup
  table (`PickupType = 0`, object pointers cleared), so VC's save writes no slot for it and can
  never duplicate or reinterpret it. `Persistent = false` is the default (a mission pickup goes
  with the world); `Persistent = true` recreates it on the first tick of the next
  `GameGeneration` (`InitGame`/`RestartGame`), never from inside the reset event.
- [x] ~~**Tests.**~~ **Done (2026-12-12).** 13 new net48/x86 tests (`CustomPickupTests`): option
  validation (radius, aura size, respawn interval, weapon ammo, money amount, 7-char text key),
  radius collection, respawn timing, never-respawn, idempotent `Remove`, `RespawnNow`, the
  coroutine handler, the persistent/transient generation reset, live position/radius and
  bounds-checked `CPickups.TryGet`. `tPickupMessage` was added to `LayoutTests` (0x1C).
- [x] ~~**Docs and demo.**~~ **Done (2026-12-12).** `docs/comandos-gameplay.md` and
  `docs/en/comandos-gameplay.md` have the section and the example; the API reference was
  regenerated; `VCGameplayDemo` key **P** spawned one pickup per kind/colour (health with a 20 s
  respawn, armour, M4 with ammo, money, collectable with a coroutine callback) and **P** again or
  **U** removed them. The demo was retired with the other test plugins on 2026-12-12; the logs
  remain the evidence.
- [x] ~~**Collection condition.**~~ **Done (2026-12-12).** `PickupOptions.CanCollect`
  (`Func<CustomPickup,bool>`) is checked every tick while the player is inside the radius; `false`
  leaves the pickup in the world and a throw is logged and treated as `false`. Without it, the
  native rule applies: health below `CPlayerInfo.MaxHealth`, armour below `MaxArmour`, every other
  kind always. `EffectIsUseful` on the backend keeps the manager testable. 3 new tests.
- [x] ~~**Closure criterion (in game).** With the log cited: health, armour, weapon with ammo, money
  and collectable pickups, a visible aura color per pickup, two different radii (one that only
  triggers close and one far), `OnCollected` running script code, one respawn after the configured
  delay and one `Never`, `Remove` in the middle, cleanup via `MissionScope`, and no access
  violation after 5 minutes and after loading a save.~~ **Closed in game (2026-12-12).**
  - **Pass 2026-12-12** (`gtabridge-2026-12-12_125049.log`): five kinds created (models
    366/368/280/337/410) and collected, aura and radii visible, callbacks and the collectable
    coroutine, health armed its 20 s respawn, no AV. It found the models static; the fix went
    through `UpdateRwFrame` (0x489360, native pointer) and then `CMatrix::UpdateRW` (0x4DF8F0),
    and the aura became the native flickering rings and stars.
  - **Pass 2026-12-12** (`gtabridge-2026-12-12_134205.log`): the five kinds again with the new
    spin and aura, health collected three more times after the respawn (`13:44:22`, `13:44:56`,
    `13:46:43`), a save load at `13:46:57` without an AV and without recreating the collected
    transient pickups, and 4 min 52 s of session without an AV.
  - **Pass 2026-12-12** (`gtabridge-2026-12-12_135902.log`): the tuned radii (1,5 / 1,75 / 2 /
    2,5 / 3), the five kinds collected, health taken after the full-health check and its 20 s
    respawn, and `P pickups cleaned` at `14:00:39` (in-game `Remove` plus `MissionScope` dispose),
    without an AV. The health-at-full rejection and the custom condition were confirmed in that
    session by the author.
- [x] ~~**Risks / open questions to resolve before coding.**~~ **Resolved (2026-12-12).** The
  colour is **not** a per-pickup field: `tPickupMessage` is only the floating label and the aura
  comes from `aPickupColors[WeaponForModel(model)]`, so the manager draws its own. `StandProximity`
  is not used by the VC touch test (it is the III/SA field layout); the radius is the managed 3D
  check. `MaxPickUps` is 336; `GenerateNewOne` returns -1 when full and the wrapper reports it.
  `PickupType` only builds the object/flags for us because the slot is immediately detached, so
  the native respawn/effects do not run and cannot disagree with the manager. Models still have to
  be loaded by the mod, like every entity.

---

## 11. Discarded by decision (not tasks)

- [x] ~~SCM interpreter, transpiler or running third-party `.cs`/`.cleo`.~~
- [x] ~~CLEO ABI or dependency on an installed CLEO.~~
- [x] ~~ImGui, file, ini, clipboard, bitwise or memory as commands: they are already in .NET or in
  `Memory`.~~
- [x] ~~Enums of model IDs or of `SfxMission`; duplicating `PedType`, `Weather`, `PickupType`,
  `GarageType` or `BlipColor`.~~
- [x] ~~Copying the GXT text: only the keys are used.~~
- [x] ~~Silent fallback to `0`.~~
- [x] ~~Porting the 608 class-less SCM commands: C# already has `if`, `while`, variables and `Math`.~~
- [x] ~~GTA III and San Andreas support (frozen).~~
- [x] ~~Code editor inside Studio or distribution as a `dotnet tool`: the GUI launches the user's
  editor and it is shipped as a zip.~~

---

## 12. Identity, license and credits (closed)

- [x] ~~**MIT** license in `LICENSE` and in the packages.~~
- [x] ~~Copyright: `(c) 2020 Zeyad A.` + `(c) 2026 GTABridge contributors`.~~
- [x] ~~`THIRD-PARTY.md` with plugin-sdk (zlib), EasyHook (MIT), `System.*` packages, Sanny Builder,
  game data and CLEO Redux (not redistributed).~~
- [x] ~~Name **`GTABridge`** (free on NuGet, GitHub and domains checked); full rename.~~
- [x] ~~Credits (Zeyad A./EightyVice, uwx, DK22Pac, Sanny Builder, CLEO Redux, EasyHook and testers)
  and legal notice of non-affiliation with Rockstar/Take-Two.~~
- [x] ~~Own banner and icon; README rewritten with lineage, support and license.~~
- [x] ~~Publication metadata (`Authors=ete-okkk`, `RepositoryUrl`, `PackageProjectUrl`, icon,
  README) and nuget.org account with API keys.~~
- [x] ~~Public repo with description, homepage, 11 topics, Issues, Discussions, secret scanning and
  Pages.~~

---

## 13. ▶ Phase 9 — Gameplay world query and population (planned 2026-12-13)

> **Why:** the easy layer is entity-centric. `Ped` already has `KillPlayer`, `Kill`, `SetObj*`,
> `Flee`, `GoTo`, `GiveWeapon`, `SetProofs` and the rest, but there is no way to obtain the list of
> generated peds, to classify them (ambient/mission/gang/cop/player) or to control the population
> without `CPools`, raw fields and opcodes that `CPopulation::Initialise` and
> `CMissionCleanup::Process` reset. This phase closes that gap; it is the enabler for zombie,
> no-peds, horde and survivor mods.
>
> **Status (2026-12-13): 9.0, 9.1 and 9.2 implemented and verified in game.**
> `gtabridge-2026-12-13_115707.log`: `Ped.SetModel` on 10 ambient peds including cops, `NUM6`
> restore, `NUM8` queries all OK and `NUM9` rejecting a vehicle model, without AV. The checkboxes
> for 9.3-9.6 stay unchecked; the pool iterator reuse and the mixed mission/gang/emergency pass
> are still open.

### 13.1 Generator and wrappers (9.0)

- [x] Fix the `CPed*` returns of `CPopulation.AddPed`, `AddPedInCar` and
      `AddDeadPedInFrontOfCar`: the delegate returns `IntPtr` and the public method wraps it
      (`p != IntPtr.Zero ? new CPed(p) : null`). A formatted-class return copies the ped's vtable
      pointer into `BaseAddress`. Verified by `GeneratedDelegatesTests`.
- [x] Add a one-byte field kind to the generator (or a `partial` override) for
      `CPopulation.ZoneChangeHasHappened` at `0xA10B31`.
- [x] Expose `CPopulation.MaxNumberOfPedsInUseInterior` (`0x694DCC`, default 40). `ms_bGivePedsWeapons`
      was not confirmed and is not exposed.
- [x] Static test: no delegate in `GTABridge/Generated` returns a wrapper class, and no nested
      delegate takes one as `this` (`NoDelegateTakesAViceCityWrapperAsThis`).
- [x] `dotnet run --project tools\Generator -- --check` clean.
- [x] `vtable`/`ThisCall` delegates pass `(IntPtr)BaseAddress`, not the managed wrapper (36
      `CEntity` delegates regenerated; the first in-game pass crashed on the old signature).

### 13.2 Pool queries (9.1)

- [x] `Ped.Count`, `Ped.All()`, `Ped.ForEach(PedVisitor)` and
      `Ped.InSphere(CVector, float, bool skipDead = true, bool skipPlayer = true)`.
- [ ] `Car` and `MapObject` stay in Phase 10; the internal pool iterator is written once so they
      reuse it without a second implementation (today each family has its own loop).
- [x] `World.RandomCharInSphere` skips the player (today it can return it) and the doc says so.
      `NUM8` saw `randomSeen=25`, `randomPlayer=OK`.
- [ ] Allocation policy: `All()` is a snapshot and is documented as "not per frame"; `ForEach`
      does not allocate per ped. `Snapshot(List<Ped>)` overload for reuse is still open.
- [x] Tests outside the game for the pure iterator/classification helpers
      (`PedClassificationTests`).

### 13.3 Identity (9.2)

- [x] `Ped.Type` (`PedType`, `CPed.PedType` @0x3D4).
- [x] `Ped.Origin` (`Random`/`Mission`/`Unknown`, `CharCreatedBy` @0x160) and `Ped.TryFromHandle`.
- [x] `IsPlayer`, `IsAmbient` (`Random && !IsPlayer`), `IsMission`, `IsGang` (`Gang1..Gang9`),
      `IsCop`, `IsEmergency`, `IsSpecial`, `IsPlayerFriend`.
- [x] `Ped.Model` setter and `Ped.SetModel(Model)` with the full skin-swap lifecycle
      (`RemoveWeaponModel(-1)`, `CWorld.Remove`, `DeleteRwObject`, `SetModelIndex`, `CWorld.Add`
      and the `Dress` task reset); the model must be loaded and `IsPed`; it throws for the player
      and for a ped inside a car, and releases the weapon in hand.
- [x] Generator: every `vtable`/`ThisCall` delegate uses `IntPtr thisArg` and passes
      `(IntPtr)BaseAddress` (36 `CEntity` delegates regenerated); the
      `NoDelegateTakesAViceCityWrapperAsThis` test guards it.
- [x] `Streaming.KeepLoaded(Model)`/`ReleaseKeepLoaded(Model)` with `KeepInMemory`.
- [x] In-game check: player, ambient and cop classified correctly; `NUM5` changed cops with
      models 1/97/98 and civilians, `NUM6` restored them and `NUM9` rejected a vehicle model
      (`gtabridge-2026-12-13_115707.log`). ~~A mission/gang/emergency mix is still open for 9.6.~~
      **Closed on 2026-12-13** (`gtabridge-2026-12-13_214113.log`): `mimenu test 9.2-classification:
      PASS: civ, gang, cop, medic and fireman classified; 13 ambient peds scanned`, with `total=19
      ambient=13 mission=5 players=1` and `ambient peds=13 with Random origin=13`.

### 13.4 Population (9.3)

- [x] New `GTABridge.Gameplay.Population`: `Density`, `MaxPeds`, `MaxPedsInterior`, `ForcedType`,
      `ModelOverride`, `Total`, `AmbientCount`, `Stats()` (`PopulationStats` with `CivMale`,
      `CivFemale`, `Cops`, `Gangs`, `Emergency`, `Special`, `OtherType`, origins) and `Ambient()`.
- [x] `Spawning` with a lazy detour on `CPopulation::AddToPopulation` (0x53BA80) that returns
      without spawning; the hook is installed once, kept in a static field and forwards to the
      trampoline while spawning is on. If the hook cannot be installed it falls back to
      `MaxPeds = 0` + `Density = 0` and says so in the log.
- [x] `ClearAmbient()` / `ClearAmbient(CVector center, float radius)` using
      `CPopulation::RemovePed` (0x53B160) on peds that are `IsAmbient`, on foot and not in a
      vehicle; corpses included. In-car peds are left because the vehicle points at them.
      `IsPlayerFriend` is **not** a filter: it reads `bScriptPedIsPlayerAlly` (0x156 bit 4, what
      opcode 04F5 sets) and in the 2026-12-13 session it was set on every ped, so filtering by it
      made `ClearAmbient` and `mimenu` *Zombies* no-ops (`near=12`, `removed 0`).
- [x] `ApplyPersistent()` and automatic reapply on `InitGame`, `RestartGame` and `MissionEnd`, with
      a single set of subscriptions and `Persistent` to report it.
- [x] Document that `Density`/`ForcedType` are reset by `CPopulation::Initialise` and
      `CMissionCleanup::Process`, while `MaxPeds` is sticky; `Density = 0` does not remove existing
      peds and `addCop` can still add cops. `PopulationTests` covers the clamping and the forceable
      types (275 tests).
- [x] `ForcedType` limited to the types that keep the zone model (`CivMale`, `CivFemale`,
      `Gang1..9`, `Criminal`, `Prostitute`) after two AVs on 2026-12-13: `Cop` makes
      `CPopulation::AddPed` (0x53B600) hand the zone model to `CCopPed`, which expects a subtype
      0..5, so the ped keeps model -1 and `CWorld::Add` faults in `CEntity::GetBoundRect`
      (`crash-20261213-124013`); `Emergency`/`Fireman` switch to model 5/6, which the population
      did not stream, and `CPed::SetModelIndex` faults on the null clump
      (`crash-20261213-131942`). The exceptions explain it and point at `Ped.Create`/`Ped.SetModel`,
      and the `mimenu` dropdown no longer offers them.
- [x] In-game: the `AddToPopulation` detour installs (`Population: AddToPopulation detour
      installed`, `gtabridge-2026-12-13_124027.log`).
- [x] In-game: no on-foot ambient ped for 5 minutes with `Spawning = false`, including after a load
      and after a mission. **Verified on 2026-12-13:** `mimenu test 9.3-empty-city-save: PASS: empty
      for 5 min after a save load (125 known drivers)` in `gtabridge-2026-12-13_214113.log`, and
      `mimenu test 9.3-empty-city-mission: PASS: empty for 5 min after a mission end (loads=0,
      missions=1, spawns=0, known drivers=0)` in `gtabridge-2026-12-13_220831.log`, with
      `AddToPopulation suppressed 9000 times`, no AV. The mission run raises
      `MissionStart`/`MissionEnd` through the mission flag (the installed `main.scm` has no mission
      table), then restores the slot.

### 13.5 Spawn lifecycle (9.4)

- [x] Spawn hook: the `AddToPopulation` detour marks the window (static bool) and the
      `CPopulation::AddPed` detour (0x53B600) rewrites `(pedType, modelIndex)` only for ambient
      spawns. `Population.ForcedType` is applied there instead of `AllRandomPedsThisType` (gangs
      spawn as singles again), `Population.ModelOverride` gives every new ambient ped that model
      (persistent zombies) and model 0 (PLAYER1) is replaced by a loaded civilian, which is what
      produced clones of the player under `Criminal`.
- [x] `ForcedType` brings its skin: `Population.TypeModelNames` returns the models
      `data/default.ide` declares for each type, the setter resolves them by name, keeps them with
      `KeepLoaded` and the detour alternates them (`ForcedTypeModels` exposes the list). Civilians
      and `Gang8`/`Gang9` keep the zone skin; `ModelOverride` wins. `mimenu` shows the ids.
      **Verified in game (2026-12-13, `gtabridge-2026-12-13_150314.log`):** `GANG1` 83/84,
      `GANG4` 89/90 and `Criminal` 30/48/73 applied from the menu, `ambient spawns ... use the
      model 83/89/30`, no AV.
- [x] `Population.PedSpawning` (pre): `PedSpawn` with `PedType`, `Model`, `Position` and a
      `Model`/`Type` replacement; runs on the game thread, after `ForcedType`/`ModelOverride`, and
      validates the replacement (forceable type, loaded ped model) before `AddPed`. `mimenu` logs
      the first 3 per session (`PedSpawning N type=... model=... pos=...`). **Verified in game
      (2026-12-13, `gtabridge-2026-12-13_214113.log`):** `mimenu test 9.4-spawn-events: PASS:
      PedSpawning and PedRemoved fired (1 spawns, 14 removals)`; the 220831 log shows the same
      lines at startup (`PedSpawning 1..3 type=CIVFEMALE/CIVMALE ...`).
- [x] `Population.PedSpawned` (post): the real `Ped` (handle, type, model). `mimenu` uses it to
      queue new zombies and attack on the next tick. **Verified in game (2026-12-13,
      `gtabridge-2026-12-13_152735.log`):** 1500 spawns queued (`zombie spawn N handle=... model=7
      -> attack`) and the user confirmed the new zombies attack.
- [x] `Population.PedRemoved` on `CPopulation.RemovePed` (0x53B160), raised before the original so
      the ped is still readable; it fires for `ClearAmbient` and for the engine's stream-out.
      `mimenu` logs the first 3 per session and one every 50 (`ped removed N handle=... ambient=...`).
      **Verified in game (2026-12-13, `gtabridge-2026-12-13_214113.log`):** the
      `9.4-spawn-events` PASS follows `ClearAmbient removed 14 peds, PedRemoved=14`; the 220831 log
      shows `ped removed 1 handle=770 ambient=True model=11`, `2 handle=1025 ... model=33` and
      `3 handle=1537 ... model=69`.
- [x] Cancellation is `Spawning = false` (AddToPopulation), not null from `AddPed`; the
      `CREATE_RANDOM_CHAR_AS_DRIVER/PASSENGER` case (they go through `AddPedInCar`) is still not
      covered and is documented.
- [x] Hook teardown: the handles live in static fields (no dangling `LocalHook`). Deliberately not
      uninstalled on `ExitGame`: that event is `CGame::Shutdown`, also raised when returning to the
      menu, and removing the detours there would break the next session; a .NET plugin cannot
      unload anyway.

### 13.6 Demos, docs and verification (9.6)

- [x] `mimenu`: a **Population** tab page under *Commands* with *Density* / *Max peds* / *Interior*
      sliders and steppers, *Forced type*, *No pedestrians (block + clear)*, *Zombies*, *Restore
      models*, *Clear*, *Reset*, *Refresh* and a live counts line. It runs every action through
      `InvokeInGame` and shows the result on the window thread.
- [x] `mimenu` follow-up from the first pass: the *Forced type* dropdown is built from the same
      array as the types (14 entries) and only lists the types that keep the zone model; it used to
      show 8 labels, so `Gang 8` forced `Prostitute`. Every action logs an `INFO` line so the next
      in-game pass leaves evidence. *Zombies* no longer filters by `IsPlayerFriend` (the ally flag
      was set on every ped, so it did nothing) and logs `near/changed/inCar/notAmbient/failed`.
      *Zombies* also enables the persistent `ModelOverride` (the plugin keeps Male01 loaded) and
      *Restore models* clears it; the Live line shows the model of the new peds.
- [x] `docs/comandos-gameplay.md` and `docs/en/comandos-gameplay.md`: `Population` section (5.18)
      with the zombie and empty-city recipes, `Ped.SetModel`/`KillPlayer`, the traffic exception,
      `ApplyPersistent` and the `ForcedType` limits (Cop rejected; gangs keep the model).
- [ ] `docs/comandos-gameplay.md`: fix the §5.4 opcode table (`03DE`, `03DF`, `0503`, ...).
- [x] `gen-api`, `api.json` and the web page regenerated; `CHANGELOG` updated.
- [ ] Pass 1 (log): zombie horde + save/load, new spawns as zombies, no AV. *(The horde and new
      spawns are verified (2026-12-13, `gtabridge-2026-12-13_152735.log`); the save/load leg is the
      only part still open.)*
- [x] Pass 2 (log): empty city for 5 minutes, after a load and after a mission, no spawns, no AV.
      `gtabridge-2026-12-13_214113.log` (save) and `gtabridge-2026-12-13_220831.log` (mission):
      `mimenu test 9.3-empty-city-save: PASS` and `9.3-empty-city-mission: PASS`, `AddToPopulation
      suppressed 9000 times`, `0 on-foot`.
- [ ] Closure: all criteria of `PLAN.md` §2.9 checked and the logs cited in this section.

---

## 14. Phase 10 — Easy-layer completeness (continuation, planned 2026-12-13)

> **Why:** Phase 9 makes the population reachable; Phase 10 makes the rest of the easy layer
> complete enough that an ambitious mod never drops to `Raw`, `Memory` or an opcode. The rule is
> "query + readable state + typed value", with action-only APIs documented as the exception.

### 14.1 Common entity model and queries (10.1)

- [x] `Entity` with `Handle`, `Exists`, `Position`, `Model`, `Heading`, `Delete` and
      `IsOnScreen`, shared by `Ped`, `Car` and `MapObject` (`AsPed/AsCar/AsObject`,
      `FromPed/FromCar/FromObject`). `IEntity` was left out on purpose: casting these structs to an
      interface boxes them, which a per-frame query must not do; `EntityKind` plus the `As*`
      methods covers the same use.
- [x] `World.TryGetPed/Car/Object(handle)`, `World.TryGetEntity`, `World.Count<T>` /
      `World.Count(EntityKind)`.
- [x] `Ped.TryFromHandle`, `Car.TryFromHandle`, `MapObject.TryFromHandle`.
- [x] `World.NearestPed/Car/Object(position, maxDistance, predicate = null)`.
- [x] `World.PedsInSphere/CarsInSphere/ObjectsInSphere` (arrays; `Ped.ForEach`, `Car.ForEach`
      and `MapObject.ForEach` are the allocation-free forms), plus `Car`/`MapObject`
      `Count/All/ForEach/InSphere` and `MapObject.Model`.
- [x] In-game pass of 10.1 (queries, `Entity.Delete`, `IsOnScreen`, nearest and sphere) with a log.
      **Verified on 2026-12-13** (`gtabridge-2026-12-13_220831.log`): `mimenu test 10.1-entity:
      PASS: entity, ped, car and object queries, position, heading, delete and stale handles` (the
      player, a `male01` ped, an `admiral` and a `briefcase`, with `Entity.Position/Heading`
      setters and the stale handles rejected). The log keeps the untyped `World.TryGetEntity(object
      handle=1) -> Ped` line as evidence of the handle-space collision; the typed overload is what
      the test asserts.

### 14.2 Ped state and typed values (10.2)

- [x] Getters for the write-only flags: `IsFrozen`, `IsVisible`, `IsBleeding`, `IsRunning`,
      `IsAimingGun`, `IsPointingGunAt`, `IsLooking`, `IsTalking`, `IsFiringWeapon`, `IsInAir`,
      `IsLanding`, `StaysInSamePlace`, `NeverTargeted`, `IsOnlyDamagedByPlayer`,
      `CanBeShotInVehicle`, `DrownsInWater`, `CantBeDraggedOut`, `StaysInCarWhenJacked`,
      `HeedsThreats`, `KnockedUpIntoAir`, `HasFallenDown`, `HasMoneyFromScript`, `Proofs`,
      `ThreatSearch`, `Money`, `Accuracy`, `AnimGroup` and `Personality`. `IsCrouched` is the
      existing `IsDucking` (opcode) and `PlayerFriend` the existing `IsPlayerFriend`.
- [x] Typed `PedThreat` (also the mask for `SetThreatForPedType`), `PedProofs`,
      `WanderDirection`, `WeaponSlot` and `PedOrigin`; `GetWeapon(WeaponSlot)` overload.
      `Ped.Say` is not possible: Vice City has no `SET_CHAR_SAY` and `CPed::Say` takes private
      sound ids; `Undress`/`Dress` already exist as generated commands.
- [x] `SetMoney(int)` with `Money`, `SetThreatSearch(PedThreat)`, `SetProofs(PedProofs)` and
      `GameRules.Set/ClearThreatForPedType(PedType, PedThreat)`.
- [x] In-game pass of 10.2 **verified in game** on 2026-12-13
      (`gtabridge-2026-12-13_203522.log`): player and nearest ambient ped read
      (`model=56`, `money=400`, `accuracy=60`, `anim=Man`, `personality=SensibleGuy`,
      `threat=Gun, Explosion, DeadPeds`) and the round-trip `frozen False->True`, `visible True->False`,
      `proofs None->All`, `money 400->1234`, `accuracy 60->77`, `threats ...->Gun, Explosion`
      returned `OK`, then the values were restored.

### 14.3 Vehicles (10.3)

- [ ] `Car.All/ForEach/InSphere/Nearest`; `Car.Driver`, `Car.Passengers`, `Car.Occupants`.
- [ ] `Color1`/`Color2` get/set, `IsLawEnforcement`, `IsBoat/Heli/Plane/Bike`, `IsWrecked`.
- [ ] `Fix`, `Burn`, `Explode`, `SetDoorOpen/Close`, `IsDoorOpen`, `Damage`, `PlaceOnGround`.
- [ ] `Car.SetModel` only for verified cases; otherwise documented as unsupported.

### 14.4 Objects and world (10.4/10.5)

- [ ] `MapObject.All/ForEach/InSphere`, `IsStatic`, `HasCollision`, `SetCollision`, `Break`,
      `Health`, `SetHealth`, `AttachTo`.
- [ ] `Population.PedGroup`/`ms_pPedGroups` after locating the address; per-zone helpers.
- [ ] `World.Clock`/weather getters, `Stat` helpers and `Zone` data beyond `At` (population, gangs,
      thresholds).
- [ ] `Pickup`/`Blip`/`CarGenerator` enumeration where the pool or table exposes it.

### 14.5 Player, mission and camera (10.6)

- [ ] `Player.WantedLevel` get/set, `Money`, `CurrentWeapon`, `Vehicle`, `Zone`, `IsInVehicle`,
      `IsOnMission`, `MaxHealth`/`MaxArmour`.
- [ ] `Mission` state and objectives (`IsActive`, `Name`, `Start/End`, `SetObjective`).
- [ ] `Camera.Mode`, `Position`, `Target`, `Fade`, `Shake` and `IsWidescreen` get/set.

### 14.6 Audio, FX, text and HUD (10.7)

- [ ] Typed front-end sounds (`Audio.PlayFrontEndSound(FrontEndSound)`), 3D play at a position and
      mission-audio slots.
- [ ] Coronas/particles and the missing `Fx` effects; `Text` GXT helpers; HUD counters and radar.
- [ ] Typed IDs wherever the game has a table (`FrontEndSound`, `HudObject`, `ExplosionType`, ...).

### 14.7 Quality and docs (10.8)

- [ ] Every new wrapper validates pointers, handles and thread; `GameplayException` with a fix.
- [ ] Staleness tests across save/load for every entity family.
- [ ] Allocation audit: query paths within the 64 KB/frame budget; no LINQ or closure in hot paths.
- [ ] Docs/recipes/API/i18n and a "kitchen sink" demo in `mimenu`.
- [ ] Closure: all criteria of `PLAN.md` §2.10 checked and the in-game logs cited.

---

## 15. Phase numbering and status note

- Phase 9 and 10 continue the numbering of the closed modernization phases 0-8 (`AGENTS.md`); the
  earlier PLAN sections 2.1-2.8 keep their own names and history.
- **In-game validation queue:** every pending check lives in `mimenu` > **Tests** (one button; 10 s
  between tests; HUD instructions and countdown); a pass is persisted in
  `%APPDATA%\GTABridge\mimenu-tests.txt` and disappears from the queue. Before every test the queue
  calls `Population.Reset()` (a check never depends on the save's population) and the empty-city
  mission test raises `MissionStart`/`MissionEnd` through the mission flag (this `main.scm` has no
  mission table; launching a missing mission restarts the script), then restores it. The verified
  file has a `# mimenu tests v2` header; bump it when a test changes. See rule 12 of `AGENTS.md`
  and `docs/verificacion.md` §6.
- Phase 9 is implemented: 9.0-9.5 are verified in game and the in-game queue closed 9.2, 9.4 and
  both empty-city runs on 2026-12-13 (`gtabridge-2026-12-13_214113.log` and
  `gtabridge-2026-12-13_220831.log`); the zombie-horde save/load leg and the 9.6 documentation items
  are the only evidence missing. Phase 10 has **10.1 (entity model and queries) verified in game**
  (`gtabridge-2026-12-13_220831.log`: `mimenu test 10.1-entity: PASS`) and **10.2 (ped readable
  state) verified in game** (`gtabridge-2026-12-13_203522.log`). A milestone is not "closed" until
  it is verified in game (rule 12 of `AGENTS.md`).
