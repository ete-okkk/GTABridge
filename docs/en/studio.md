# GTABridge Studio — implementation plan

> **Status:** **P0, P1 and P2 implemented** (`tools/Studio/`, 158 tests, `pack-studio.ps1` and CI).
> The **GTABridge Designer** integration (*Design* button, D1.8) is done and the designer was
> verified end to end (D1.9, 2026-12-09): edit the form, save, `dotnet build -t:Deploy` and open it
> with NUM9 in the game. **UiKit 0.2.0** (D1.10) adds `UiTabControl` with real pages: the designer
> switches tabs with a click and each page is edited on the canvas, without a save writing
> `Visible` or the z-order. **UiKit 0.3.0** gives every control its own colors (surface, border, text,
> accent, track and knob) and at least three new styles per control; **UiKit 0.4.0** adds fill,
> hover, pressed, selection, glow, shadow and light colors per control and configurable animations
> (`AnimationEnabled`, `AnimationDuration`, `AnimationEasing`). Studio locates the x86
> executable, picks the project's `*.Designer.cs` and opens it with `--project`/`--form`.
> P0 was verified in a session from a clean installation: `version 1.0.1 | fingerprint: exact
> | hooks: 11`, `loaded Demo`/`MiPlugin`, ped with M4 and `MissionScope('Demo') cerrado: 2 entidades,
> 1 modelos`, without AV (`gtabridge-2026-12-05_181703.log`, `_181850.log`, `_182344.log`); CI green
> (run `47577504123`). P1 was verified in the GUI with a temporary project: enabling/disabling
> `test.net.dll`, an `ERROR`/`0xC0000005` line in the tail with the summary updated, the `dev.ps1`
> marker and the `1.0.1 -> 1.* -> 1.0.1` change with a real restore. P2 (2026-12-06) adds the
> examples gallery, the update check, the dark theme, the Spanish/English language switch and the
> persistence of both in `projects.json`; it was verified in the GUI with
> real screenshots (page `/studio/`). 0.3.1 turns the gallery into minimal skeletons and makes
> *Empty* write its own `Plugin.cs`; **0.4.0** lets you choose the base of that skeleton:
> `Plugin` (`VCPlugin, IPlugin`) or `Script` (coroutine with `Main`).
> **Version:** Studio `0.4.0` (`0.1.0` P0, `0.2.0` P1, `0.2.1` fix for *Add existing*,
> `0.3.0` P2, `0.3.1` minimal template/examples and `0.4.0` `Plugin`/`Script` base), with versioning
> **independent** of the SDK.
> **Block status:** closed; the summary is in [`TASKS.md`](../TASKS.md). This document explains the
> design, the decisions and the closing criteria.
> **The SDK scope does not change:** Vice City 1.0 EN. GTA III and San Andreas remain **frozen**
> (`IIIExample/`, `SAExample/`, `GTABridge/III`, `GTABridge/SanAndreas` are not touched).

## 1. What it is and what it is not

GTABridge Studio is a desktop application (WinForms) that does with buttons what today is done with
`dotnet new`, `local.props` and `dotnet build -t:Deploy`, and that also manages the user's plugin
list.

**It does:**

- Create a plugin from the template with name, author, folder, game and **package version**.
- List the plugins the user already has and compile, deploy and launch each one.
- Resolve the real friction points: game in `Program Files` (UAC), game open (DLL locked), NuGet
  cache with the old version and log console covering the game.
- Open the project in the configured editor: VS Code, Visual Studio 2022/2026, Zed, Explorer or
  another executable set in Settings.
- **Design**: open GTABridge Designer (x86) on the selected project's form. The designer is a
  separate zip of the release; Studio only locates it and launches it. With a `UiTabControl`
  selected, its **Control** and context menus offer **Add page**, **Remove page** and
  **TabPages...** to add, remove, rename and reorder tabs; each page's content is edited on the
  canvas.

**It does not:**

- It does not replace the CLI or `dev.ps1`: the documentation still teaches the commands.
- It does not compile on its own: it runs `dotnet` and shows its output.
- It does not edit code or load the plugin's assemblies: forms are delegated to GTABridge Designer,
  a separate x86 process.
- It does not support GTA III or San Andreas, and it does not install the game.
- It does not require the SDK repository: it works against nuget.org.

## 2. Closed decisions (2026-12-05)

| Topic | Decision |
|---|---|
| Name | **GTABridge Studio** (`GTABridge.Studio.exe`, folder `tools/Studio/`). |
| III / SA | The combo shows them **disabled** with the reason («VC 1.0 EN only; frozen»). Nothing is generated for them. |
| Distribution | **Zip only in the GitHub release** (`GTABridge.Studio-<ver>.zip`). No `dotnet tool`. |
| Package version | **Studio patches it** in the generated `.csproj` (`1.*` → `1.0.1`). The template does not change. |
| Versioning | **Independent**: `0.1.0` for P0, `0.2.0` for P1, `0.2.1` for the *Add existing* fix, `0.3.0` for P2, `0.3.1` for the template and the minimal examples and `0.4.0` for the `Plugin`/`Script` base; it is not tied to the SDK version. |
| UI | WinForms. Spanish and English since 0.3.0, with the texts in `Localization` (ES/EN keys) and light/dark theme. |
| Runtime | `net8.0-windows` **framework-dependent** with `RollForward=LatestMajor` (same pattern as `tools/Generator`). |
| Elevation | Studio does not ask for admin by default; only if the game folder is not writable. |

## 3. Requirements

- Windows 10/11 x64.
- **.NET SDK 8 or higher** (the same one needed to compile a plugin). Studio runs
  `dotnet build`; without the SDK it is useless, so the runtime is not packaged.
- GTA Vice City **1.0 EN** already installed. Studio does not install or distribute it.
- No administrator permissions, unless the game is in `Program Files` (see §7.1).

## 4. Architecture

```
tools/Studio/
  GTABridge.Studio.Core/       net8.0, no UI: logic and contracts
  GTABridge.Studio/            net8.0-windows, WinForms, reference to Core
  GTABridge.Studio.Tests/      net8.0, xUnit
pack-studio.ps1
```

- **Outside `GTABridge.Managed.slnf`**, like `tools/Generator`: it does not contaminate the net48/x86
  build.
- The root `Directory.Build.props` imposes `net48`/`x86`/C# 7.3 on every SDK-style project. The three
  Studio projects **override it in their `.csproj`**, like `tools/Generator`:
  `TargetFramework`, `PlatformTarget=AnyCPU`, `LangVersion=latest`, `Version=0.2.1`,
  `AssemblyName=GTABridge.Studio`.
- The `Deploy` target of `Directory.Build.targets` is inert without `GTABridgeDeploy=true`; it does
  not affect anything.
- **Forms in code** (no `.Designer.cs`): the diff is reviewable and there are no designer-generated
  files.
- All `dotnet` work goes through `ProcessStartInfo.ArgumentList` (paths with spaces without manual
  quotes) and `async/await`; the UI is blocked during the work and there is **Cancel**
  (`Process.Kill(entireProcessTree: true)`).

### Layers

| Project | Responsibility |
|---|---|
| `Core` | Version catalogue, `.csproj` patching, `local.props`, project store, game validation, `dotnet` and editor launcher. No WinForms references. |
| `Studio` | A main window, creation wizard and settings. It only paints and delegates. |
| `Tests` | xUnit over `Core`. It does not need the game or the network. |

## 5. Plugin creation flow

The wizard runs these steps in order. If one fails, it stops and shows the real `dotnet` output
(not a generic message).

1. **Validate the name**: valid assembly name (`[A-Za-z_][A-Za-z0-9_.]*`), without clashing with
   `GTABridge`. The output will be `<Name>.net.dll`.
2. **Resolve the folder**: `<parent>\<Name>`. If it exists and is not empty, ask
   (use another / cancel); never `--force` silently. By default the parent is
   `%USERPROFILE%\Documents\GTABridge`.
3. **Check `dotnet`**: `dotnet --version` ≥ 8. If it is missing, blocking message with the SDK
   download link (Studio cannot continue).
4. **Install the template of the same version**:
   `dotnet new install GTABridge.VC.Templates::<version>` when that version exists in the feed. If it
   does not exist, install the latest and warn. If there is no network and a template is already
   installed (`dotnet new list gtabridge`), use it with a warning; if there is none, abort with
   instructions. **Why the same version:** template and SDK are published as a pair and the generated
   code uses that version's API. New template + old SDK may not compile.
5. **Validate the game**: `gta-vc.exe` in the chosen folder (if the user chooses the game root, the
   plugin folder is `<game>\GTABridge`). Warn if the size is not `3.088.896` («it may not be
   1.0 EN»); the fine check is done by the SDK and appears in the log as `fingerprint: exact`.
6. **Permissions**: try to create `<plugins>\` (if missing) and a temporary inside it; delete it. If
   it gives `UnauthorizedAccessException`, offer to elevate (see §7.1).
7. **Game open**: `Process.GetProcessesByName("gta-vc")`. Offer «I close the game, deploy and
   relaunch it» with a warning to save the game. Clean close (`CloseMainWindow`, 5 s, then `Kill`).
8. **Generate**:
   ```
   dotnet new gtabridge-plugin -n <Name> --Author "<author>" -o "<parent>\<Name>"
   ```
9. **Pin the version** in `<Name>.csproj`: locate
   `<PackageReference Include="GTABridge.VC" Version="1.*" />` and write the chosen version. If the
   line is not found, **clear error** (the template changed) and leave the project untouched.
10. **Write `local.props`** with `GTABRIDGE_GAME_FOLDER = <game>\GTABridge` (valid XML, escape of
    `&`, UTF-8).
11. **Compile and deploy**: `dotnet build "<csproj>" -t:Deploy -v:minimal`.
12. **Verify the resolved version**: `dotnet list "<csproj>" package --format json` (SDK 8+) or
    parsing the text output. If the resolved one is not the pinned one, clear the HTTP cache and
    retry once (see §7.3).
13. **Add to the store** and, depending on what was chosen, open the editor or launch the game.

The exact commands it is going to run are shown in the wizard before pressing *Create*, so the user
learns the CLI path.

## 6. Package version selection

- **Source:** `https://api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json` (public, no auth).
- **Default:** «Latest (1.\*)», which is what the template does. The list is cached in
  `%LOCALAPPDATA%` so it can be used without network.
- **Manual:** text field to write a specific version (useful without network or for testing).
- **Known annotations:** `1.0.0` is shown as **not recommended** (EasyHook bug on clean
  installation, fixed in 1.0.1). The feed does not expose «unlisted» in the index; a request is not
  made per version.
- **What is written:** exact `Version="<chosen>"`, or `1.*` if «latest» was chosen.
- **Changing the version of an existing project:** *Change version* button (P1, §13). It patches the
  `.csproj` preserving BOM/CRLF, restores, verifies the resolved version and reverts if something
  fails.

## 7. Environment friction (and how it is resolved)

### 7.1 Game in `Program Files` (UAC)

The plugin folder is not writable without elevation in a typical installation. When the permission
test fails:

1. Dialog with two exits: *Restart Studio as administrator* or *Choose another folder*.
2. When elevating: save the wizard state in `%TEMP%\GTABridge.Studio\pending-create.json` and
   relaunch with `runas` and `--resume <path>`. If the current process is `dotnet.exe` (development),
   the relaunch is `dotnet "<assembly>" --resume <path>`.
3. The elevated instance recovers the state, continues the pending step and deletes the file.

### 7.2 Game open

`Deploy` fails if `gta-vc.exe` is running (DLL locked). Studio detects the process and offers to close
it, deploy and relaunch it. It never kills the game without asking.

### 7.3 NuGet cache with the old version

After publishing a patch, `dotnet restore` may keep resolving the previous version from the HTTP
cache (it really happened with 1.0.0 → 1.0.1). If the resolved version does not match the pinned one:

```
dotnet nuget locals http-cache --clear
dotnet restore "<csproj>" --force-evaluate
```

and the build is repeated once. If it still does not match, it warns with the real version.

### 7.4 The SDK console covers the game

When launching the game from Studio, `GTABRIDGE_CONSOLE=0` is set by default; the log remains in
`<game>\GTABridge\logs\`. There is a checkbox in Settings to show the console.

### 7.5 Paths, spaces and accents

Always `ArgumentList`; never concatenate the command line. The `dotnet` output is read as UTF-8.

### 7.6 SmartScreen

The `.exe` is not signed. The first run will show "Windows protected your PC". It is documented;
there is no signing certificate.

## 8. Screens

### 8.1 Main window

- Project list (`ListView` details): name, folder, pinned version, deployed yes/no and
  date of the last build.
- Buttons: *New*, *Add existing*, *Build*, *Deploy*, *Build and deploy*, *Play*,
  *Dev loop*, *Open folder*, *Open in the editor*, *Change version*, *Remove*, *Settings*. The
  bar *wraps* to several rows if the window is narrow.
- *Add existing* opens a menu (`.csproj` or folder). The menu is created **once** per window and
  is freed with the form: `Dispose` is not done in `Closed` because, from
  `System.Windows.Forms` 9, closing the drop-down still uses the menu and throws
  `ObjectDisposedException` (the regression fixed by 0.2.1).
- Bottom panel with the `dotnet` output in streaming, *Cancel* and the duration of the last step.
- Status bar with the detected `dotnet` version and the status of the last command.
- Double click on a row opens the project in the editor.
- Two tabs: **Projects** (the above) and **Game** (§8.4).

### 8.2 New plugin wizard

Name, author, parent folder, GTA folder, package version (combo + manual), **plugin base**
(`Plugin` = `VCPlugin, IPlugin` or `Script` = coroutine with `Main`) when the example is
*Empty*, examples, summary of the commands and *Create*. When finished: *Open in the editor* / *Play* /
*Close*. The base is only chosen for *Empty*: mission, vehicle and HUD are always `Script`.

### 8.3 Settings

Default GTA folder, editor (auto / VS Code / Visual Studio / Zed / other / Explorer),
optional path to the editor executable, optional path to `GTABridge.Designer.exe` and SDK console
yes/no.

- **Path to the executable:** if filled in, *Open in the editor* always uses that `.exe` (for example
  `Code.exe`, `devenv.exe` or `zed.exe`). Empty = automatic detection (PATH, VS Code or
  Zed installation and `vswhere`, which includes VS 2026). *Detect* proposes the path found; `...`
  lets you choose it by hand. «Other» requires a path and is not used with Explorer.
- **Designer:** optional path to `GTABridge.Designer.exe` (file or folder). Empty = looked for next
  to Studio, in a `Designer` folder, on the `PATH` and in the repository build. The *Design* button
  opens the project's only `*.Designer.cs` or asks which one when there are several; `bin` and `obj`
  are ignored.

### 8.4 «Game» tab (P1)

It uses the game folder of the selected project (its `local.props`; if there is no project, the one in
Settings). First it checks that `gta-vc.exe` exists and shows the path.

- **Deployed plugins:** it lists the `*.net.dll` of `<game>\GTABridge\` and the `*.net.dll.disabled`.
  Only those appear; the `.cs`/`.vb` sources that the loader compiles on the fly are not listed.
- **Enable/Disable:** renames `X.net.dll` ↔ `X.net.dll.disabled` (it does not delete anything). If the
  game is open, it warns and closes it before touching the file; the change applies when it is
  started again.
- **Open game folder** and **Open logs**.
- **Log tail:** follows the most recent `gtabridge-*.log`. It reads with
  `FileShare.ReadWrite|Delete` (the game keeps the file open), shows the last 64 KB on
  entry and appends the new content every 800 ms if *Follow* is checked. `ERROR`/AV in red, `WARN` in
  orange, `loaded` in green and the headers in blue; a log of more than 500 000 characters is reloaded
  from the tail.
- **Summary:** version, `fingerprint`, `hooks`, `plugins`, loaded names and error/warning count. If
  the file is very large, it scans head + tail and marks it «(partial)».
- **Refresh:** reinstalls the list and reloads the log.

## 9. Project store

`%LOCALAPPDATA%\GTABridge\Studio\projects.json`:

```json
{
  "settings": {
    "defaultGameFolder": "C:\\Program Files (x86)\\Grand Theft Auto Vice City",
    "editor": "auto",
    "editorPath": "",
    "showConsole": false,
    "lastKnownVersions": ["1.0.1", "1.0.0"]
  },
  "projects": [
    {
      "name": "MiPlugin",
      "csproj": "C:\\Users\\me\\Documents\\GTABridge\\MiPlugin\\MiPlugin.csproj",
      "addedUtc": "2026-12-05T17:26:16Z",
      "lastBuildUtc": "2026-12-05T17:28:25Z"
    }
  ]
}
```

- The **game folder** is read from the project's `local.props` (it is the source of truth); the saved
  field is only a fallback for projects without `local.props`.
- If the JSON is corrupt, it is renamed to `projects.json.bad` and it starts from scratch with a
  warning.
- «Add existing» accepts a `.csproj` or a folder; it does not scan the disk in the background.

## 10. Repository integration

- **CI** (`.github/workflows/ci.yml`): new steps with the SDK 8 that the job already uses:
  ```
  dotnet build tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj -c Release -warnaserror
  dotnet test  tools\Studio\GTABridge.Studio.Tests\GTABridge.Studio.Tests.csproj -c Release
  .\pack-studio.ps1

  dotnet build tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj -c Release -warnaserror
  dotnet test  tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj -c Release
  .\pack-designer.ps1
  ```
  and it uploads `artifacts/GTABridge.Studio-*.zip` (`studio`) and
  `artifacts/GTABridge.Designer-*.zip` (`designer`) as artifacts.
- **`pack-studio.ps1`**: publishes to `artifacts\studio-<ver>` (framework-dependent, `win-x64`),
  adds README/LICENSE and compresses `artifacts\GTABridge.Studio-<ver>.zip`. `-Version` optional (by
  default the one from the `.csproj`); `-Release` creates the tag `studio-v<ver>` and `-Publish`
  uploads it and creates the GitHub release for changes that do not go with an SDK release.
- **`pack-designer.ps1`**: publishes to `artifacts\designer-<ver>` (net48, x86), drops the symbols,
  checks the PE header (`0x014C`) and compresses `artifacts\GTABridge.Designer-<ver>.zip`. Its
  version also comes from the designer `.csproj`.
- **`release.ps1`**: builds Studio with `pack-studio.ps1`, the designer with
  `pack-designer.ps1` and always adds both zips to the SDK release assets. They are updated without
  forcing an SDK upload.
- **Documentation**: this document; `README` and `#/quickstart` with a 3-line notice («do you prefer
  not to use the terminal? Studio is in the release»); `AGENTS.md` (map and index) and `TASKS.md` up
  to date.
- The CLI and `dev.ps1` **remain the documented path**; Studio is an optional shortcut.

## 11. `Core` tests (no game or network)

| Case | What it checks |
|---|---|
| NuGet index | Parsing of `versions`, descending order and annotation of `1.0.0`. |
| `.csproj` patching | `1.*` → `1.0.1` with BOM and CRLF; already pinned; without `PackageReference` → clear error. |
| `local.props` | Valid XML, escape of `&`, path with spaces. |
| Game validation | `gta-vc.exe` missing; different size; non-writable folder (temporary). |
| Store | Round trip, corrupt JSON → backup and default values. |
| Project | Reading of `AssemblyName` and pinned version; moved/absent project. |
| Arguments | Exact construction of the `dotnet new/install/build/list` commands. |
| Pending state | Serialisation and resumption after elevating. |
| Runner | Capture of stdout/stderr and exit code (with a harmless process). |

## 12. P0 — checklist and criteria

- [x] **S0.1** Skeleton: the three projects compile, `Core` without UI dependencies, tests green
  with a trivial case.
- [x] **S0.2** Version catalogue + tests (including the 1.0.0 annotation).
- [x] **S0.3** `.csproj` patching + `local.props` + tests.
- [x] **S0.4** `dotnet` runner with streaming, cancellation and tests.
- [x] **S0.5** `GameInstall`: locate the exe, normalise the plugin folder, permissions, process and
  launch with `GTABRIDGE_CONSOLE=0` + tests.
- [x] **S0.6** Project store + tests.
- [x] **S0.7** Creation orchestration (install template, `dotnet new`, patch, `local.props`,
  build, version verification) with a fake runner + tests.
- [x] **S0.8** Main window: list, buttons and output panel.
- [x] **S0.9** Wizard + resumption after elevating.
- [x] **S0.10** Compile/deploy/play from the list, with game closing and cache check.
- [x] **S0.11** Settings and editor launcher (VS Code, Visual Studio 2022/2026, Zed, other or
  Explorer) with configurable path to the `.exe` and automatic detection.
- [x] **S0.12** `pack-studio.ps1`, CI and release asset. First green remote pass (run
  `47577504123`).
- [x] **S0.13** In-session test and documentation up to date (`README`, `#/quickstart`, `AGENTS.md`,
  `TASKS.md`, `CHANGELOG`).

**P0 closing criterion:**

1. [x] On a machine without `GTABridge\`, without `GTABridgeLoader.asi`, without `EasyHook*.dll`, with
   the template uninstalled and the NuGet cache empty (`NUGET_PACKAGES` to a new folder), Studio
   creates `MiPlugin` for VC with version **1.0.1**, deploys it and starts the game (25.9 s).
2. [x] In a session: `version 1.0.1 | fingerprint: exact | hooks: 11`, `loaded Demo`/`MiPlugin`, HUD
   visible, ped with M4 and blip, and `MissionScope('Demo') cerrado: 2 entidades, 1 modelos`, without
   AV.
3. [x] When reopening Studio, the project is still in the list and *Build*, *Deploy* and *Play* work.
4. [x] Creation via the CLI (the tutorial commands) still works the same.
5. [x] Tests and CI green; without AV or unhandled exceptions. **Local:** 118/118 (97 in P0) and
   `-warnaserror` green. **Remote:** P0 run `47577504123`, P1 run `47582504934` and 0.2.1 run
   `47584302861`, green.

The editor path was verified with a fake `.exe` configured as «Other»: Settings saved
`editorPath`, *Open in the editor* launched that executable with the project folder and *Detect*
finds on this machine Zed (`%LOCALAPPDATA%\Programs\Zed\Zed.exe`) and Visual Studio 2026
(`...\Microsoft Visual Studio\18\Community\Common7\IDE\devenv.exe`, via `vswhere -prerelease` or the
folder fallback).

## 13. P1 (implemented) and P2

**P1** - closed on 2026-12-05 in the GUI with a temporary project, 118 tests and green CI (run
`47582504934`).

- **«Game» tab** (`GameTabControl`, `DeployedPlugins`): lists the `*.net.dll` and their
  `.disabled`, allows enabling/disabling without deleting and opens the logs folder. Verified
  `test.net.dll` → `test.net.dll.disabled` → `test.net.dll`.
- **Log tail** (`GameLogs`, `GameLogLines`): shared read, *Follow*, highlighting of
  `ERROR`/AV/`WARN`/headers/`loaded` and summary of the last session. Verified with an
  `ERROR ... 0xC0000005` line added to the log: it appears in red and the summary changes to
  `errores: 1`.
- **Dev loop** (`DevLoop`): opens `dev.ps1` in a real console with `-NoExit` (Ctrl+C works). If the
  game is open, it warns first because `dev.ps1` closes it without asking. Verified with a
  `dev.ps1` that wrote its marker.
- **Change version** (`VersionChangeOrchestrator`, `ChangeVersionForm`): catalogue + manual, patching
  with BOM/CRLF, `restore`, verification with `dotnet list package` and **rollback** exact if it fails.
  Verified in the GUI `1.0.1 -> 1.* -> 1.0.1` with a real restore.

**P2** - closed on 2026-12-06. 0.3.0 (137 tests) shipped in release `v1.0.1`; **0.3.1**
(141 tests) turns the gallery into minimal skeletons and makes *Empty* write its own
`Plugin.cs`, and it travels in release `v1.0.5`. **0.4.0** (146 tests) adds the base
`Plugin`/`Script` for *Empty* (and `--base` in headless mode). The SDK release is the only
channel: there is no own `studio-v*` tag.

- **Web page `/studio/`** with real screenshots of the window in light and dark, requirements, flow,
  gallery and limits (`studio` section of `docs/web/content/`).
- **Check for updates**: the *Updates* button queries the latest published version of
  `GTABridge.VC` with the same `PackageVersionCatalog` used by *Change version* (nuget.org + cache),
  compares it with the projects' pinned versions (`PackageVersions.IsNewer`) and offers to open
  the package page. On startup it is checked in the background and only announced in the bar.
- **Examples gallery**: the wizard adds an *Example* combo (empty, mission, vehicle, HUD) and
  **0.4.0** a *Plugin base* combo for *Empty*. `Samples.Write` rewrites **only**
  `Plugin.cs`; the four options write a different, short file. *Empty* can be a
  `Plugin` with empty `OnTick`/`OnDraw`/`Shutdown` or a `Script` with `Main` and `Wait.Frames(1)`
  (it does not inherit the published template's demo), *mission* is a `Script` with `Main` and
  `Wait.Until`, *vehicle* creates an Infernus with `Streaming.LoadModel` + `MissionScope` and *HUD*
  paints a counter with `Text.Print`. All compile against the SDK without extra dependencies. Headless mode carries `SampleId` and `--base plugin|script`, and resumption preserves both.
- **Light/dark theme**: `ThemeManager` paints the window, panels, boxes, buttons, tabs and lists
  (header and rows included) and asks DWM for the dark title bar. The preview is applied in
  the Settings dialog itself; cancelling restores the saved theme. Native scroll bars
  follow the Windows theme and are not repainted.
- **Spanish/English language**: the texts live in `Localization` (keys with ES/EN pair) and
  `Strings` exposes them as properties, so changing the language rebuilds the window without
  restarting. New dialogs already come out in the active language.
- **Persistence**: `StudioSettings.Theme` and `StudioSettings.Language` travel in
  `%LOCALAPPDATA%\GTABridge\Studio\projects.json`; `Normalize` corrects invalid values and an old
  JSON without those fields starts in light/Spanish. Covered by tests.

## 14. Accepted risks

- **SmartScreen** for not being signed: it is documented.
- **`dotnet new install` touches the user's global template hive**: Studio warns about it and does not
  uninstall anything on its own.
- **`net8.0-windows` is out of support** since November 2026; `RollForward=LatestMajor` runs it on the
  installed runtime (11 on the test machine). Upgrading to `net10.0-windows` is one line when it is
  decided.
- **Enable/disable with the game open:** the DLL may be locked; Studio asks and closes it before
  renaming. It does not relaunch it: the change applies when starting it again.
- **The tail does not lock the log:** it opens with `FileShare.ReadWrite|Delete` and rereads from an
  offset; if the file is truncated or rotated, it reloads. A huge log is trimmed in the view (500 000
  characters) and the summary is marked «(partial)» if only head + tail is scanned.
- **`dev.ps1` closes the game without asking** when saving a change (there is no real hot-reload).
  Studio warns only if the game is open; save the game first.
- **Change version** needs `restore` (network or cache). If the restore fails or the resolved version
  does not match after clearing the HTTP cache, the `.csproj` is restored byte by byte.
- **Dark theme partially by design:** the own controls are painted; scroll bars, system menus and
  native dialogs follow the Windows theme. The title bar is requested from DWM and, if the system
  does not accept it, it stays light without breaking anything.
- **Language:** changing language rebuilds the controls of the main window (state and selection are
  preserved); a window open in another language is not translated on the fly.
- **Scope**: any feature not in §12/§13 is left for a later phase.

## 15. How an agent verifies it

```powershell
dotnet build tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj -c Release -warnaserror
dotnet test  tools\Studio\GTABridge.Studio.Tests\GTABridge.Studio.Tests.csproj -c Release
.\pack-studio.ps1
```

P1 is verified in the GUI with a temporary project whose `local.props` points to a game folder
with plugins and logs:

1. Open the **Game** tab and check the list of `*.net.dll` and the summary (`version`,
   `fingerprint`, `hooks`, `plugins`, loaded).
2. Select a plugin, *Disable* (it must show `X.net.dll.disabled` and the row in grey) and
   *Enable* (the original name returns).
3. Add an `ERROR ... 0xC0000005` line to the most recent log: with *Follow* checked it must appear
   in red and the summary must increase `errores`.
4. Press *Dev loop* with a `dev.ps1` that writes a marker; check that the console opens and
   that Ctrl+C cuts it.
5. *Change version* `1.0.1 -> 1.* -> 1.0.1`: check the `.csproj`, the resolved version in the
   output and that a restore failure reverts (tests of `VersionChangeOrchestrator`).
6. *Add existing* → *Project (*.csproj)...*: choose a real `.csproj` and check that the
   dialog opens, the row appears and `ObjectDisposedException` does not jump (the 0.2.0 regression;
   reproduced with click/`InvokePattern` on the menu in runtime 11.0.0).

In-session test of P0 (the same as the junior's second pass, but with clicks): delete the SDK
artifacts from the game, uninstall the template, empty the HTTP cache and create the plugin from
Studio. Expected evidence in `<game>\GTABridge\logs\`:

```text
[GTABridge] version 1.0.1 | fingerprint: exact
[GTABridge] ... hooks: 11 | plugins: N
[GTABridge]   loaded MiPlugin
```

The same path can be walked without clicks (for CI or a quick check). Write a log with
`RESULT` lines and return 0 if it works:

```powershell
GTABridge.Studio.exe --create-headless --name MiPlugin --author Tester `
  --parent "$env:USERPROFILE\Documents\GTABridge" `
  --game "C:\Program Files (x86)\Grand Theft Auto Vice City" `
  --version 1.0.1 --log "$env:TEMP\studio.log"
```

If something fails, it is noted in `TASKS.md` with the log and the exact command; S0.x is not marked
as done without that evidence (rule 12 of `AGENTS.md`).
