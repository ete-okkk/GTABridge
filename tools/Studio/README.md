# GTABridge Studio

Desktop app to **create, list, build, deploy and launch** [GTABridge](../README.md) plugins
without typing commands. It is an optional shortcut: the CLI and `dev.ps1` remain the documented
path.

## Requirements

- Windows 10/11 x64.
- **.NET SDK 8 or newer** (the same one needed to build a plugin). Studio launches it; if it is
  missing, it cannot continue.
- GTA Vice City **1.0 EN** already installed (`gta-vc.exe` of 3,088,896 bytes). Studio does not
  install or distribute the game; the Steam version and patched executables do not count.
- Network access to **nuget.org** on first creation (template, `GTABridge.VC` and dependencies) or a
  local cache/feed to work offline.
- Write permission on the game folder. If it is in `Program Files`, Studio offers to restart
  elevated (UAC); you can also install the game in another folder.
- A **code editor** (VS Code, Visual Studio 2022/2026, Zed or another `.exe`) configured in
  Settings. Studio does not ship its own editor.
- Basic C#: the wizard leaves a `Plugin.cs` that compiles and runs.

## Scope

It covers the create -> write code -> build -> deploy -> play cycle without cloning the repo or
using the terminal, plus day-to-day work:

- **Game tab**: deployed `*.net.dll` plugins, enable/disable with `.disabled`, open logs and tail
  the latest `gtabridge-*.log` with `ERROR`/AV and a session summary.
- **Dev loop**: opens the project's `dev.ps1` in a console (Ctrl+C works).
- **Design**: opens GTABridge Designer on the project form. The designer is a separate x86 tool
  shipped as its own zip (`GTABridge.Designer-<version>.zip`).
- **DevConsole**: opens the external GTABridge DevConsole viewer for the selected/running game
  (also available in the Game tab). The viewer is shipped separately as
  `GTABridge.DevConsole-<version>.zip`; if it is not extracted in
  `<game>\GTABridge\DevConsole\` (or next to Studio / in the repository build), Studio shows
  the install hint instead of failing silently.
- **Change version**: patches the `.csproj`, restores, verifies the resolved version and rolls back
  on failure.
- **Sample gallery**: when creating a plugin you can start from a minimal, already written
  `Plugin.cs` (empty, mission, vehicle or HUD); only that file is rewritten. *Empty* can be the
  `Plugin` base (`VCPlugin, IPlugin`) or `Script` (coroutine with `Main`).
- **Updates**: queries nuget.org and warns when there is a new `GTABridge.VC` version.
- **Light/dark theme and Spanish/English language**, stored in `projects.json`.

The editor and breakpoint debugging are out of scope by design.

## Install and open

1. Unzip `GTABridge.Studio-<version>.zip` into a folder, for example
   `%LOCALAPPDATA%\GTABridge\StudioApp`. The zip is generated with `.\pack-studio.ps1` or downloaded
   from the SDK release assets on GitHub (`0.4.2` is the current Studio version; a `studio-v*`
   release only exists when Studio is published separately).
2. Run `GTABridge.Studio.exe`.
3. The first time, Windows may show **SmartScreen** ("Windows protected your PC") because the
   executable is not signed: *More info* -> *Run anyway*.

## Quick flow

1. **New**: name, author, parent folder, game folder, package version, **sample** (empty, mission,
   vehicle or HUD) and, for *empty*, the **base** (`Plugin` or `Script`). If the project already
   exists on disk, use **Add existing** and pick the `.csproj` or its folder.
2. Studio installs the matching template version, generates the project, pins the version in the
   `.csproj`, writes `local.props`, builds with `Deploy` and verifies the resolved version.
   **Always latest available:** the version catalog merges nuget.org with the local `artifacts\`
   folder (next to the projects or `Documents\GTABridge\artifacts`), so the newest packages built
   on this machine are listed and used even before they are published. With *Latest (`1.*`)* the
   template comes from the newest local package when it is newer, and the generated `.csproj`
   adds that local folder as a source (`--Artifacts`), so any parent folder resolves the newest
   `GTABridge.VC`. If the sibling `UiKit\UiKit.csproj` exists, the project references it: the build
   output then carries the newest `UiKit.dll` for the designer and `Deploy` copies it to the game.
3. When it finishes you can **open the editor** or **play**.
4. In the list: **Build**, **Deploy**, **Build and deploy** and **Play**. If the game is open,
   Studio asks before closing it to copy the DLL.
5. **Game tab**: review the deployed plugins, enable/disable them and follow the log.
6. **Dev loop**: opens `dev.ps1` in a console to watch, build and relaunch on save.
7. **Change version**: pick another `GTABridge.VC` version without editing the `.csproj` by hand.
8. **Design**: opens the x86 designer on the project's form; save there and back in Studio press
   **Build** or **Deploy**.
9. **DevConsole**: opens the external terminal for the selected/running game; it needs
   `GTABridge.DevConsole-<version>.zip` extracted to `<game>\GTABridge\DevConsole\` (or next to
   Studio). The same button is in the **Game** tab. See [DevConsole](../DevConsole/README.md).

The project list lives in `%LOCALAPPDATA%\GTABridge\Studio\projects.json`. The game folder is read
from each project's `local.props`.

## Editor

*Open in editor* uses the editor configured in **Settings**: automatic, VS Code, Visual Studio
2022/2026, Zed, Explorer or another executable. You can pin the `.exe` path (`Code.exe`,
`devenv.exe`, `zed.exe`...) to always open with it; **Detect** fills in the installed path and
`...` lets you choose it by hand.

## Design

**Design** opens [GTABridge Designer](../Designer/README.md) on a project form; if there is no form
yet it offers to create `MainForm` first. The designer builds the project in `Debug` (the configuration
Studio uses), resolves the assemblies from the real output and opens the form on a design surface
with the `UiKit` toolbox; it has **Preview** (`F5`), saves the `*.Designer.cs` and wires events.

- If the project has one `*.Designer.cs`, it opens it; with several, a small dialog asks which one.
  `bin` and `obj` are ignored. A fresh project has no form yet: Studio offers to create `MainForm`
  and opens the designer with `--project <csproj> --new-form MainForm`, ready to design. A project
  created with the sibling `UiKit` reference gets its toolbox and preview from the newest kit build.
- The designer is found next to Studio, in a `Designer` subfolder, in a sibling
  `GTABridge.Designer-<version>` folder (the Setup zip layout), on the `PATH` or in the repository
  build; **Settings > Designer** pins an explicit `GTABridge.Designer.exe`.
- It is a **separate x86 process** on purpose: the plugins, `GTABridge.dll` and `EasyHook` are
  marked 32BITREQUIRED, so a 64-bit host could not load them. Download
  `GTABridge.Designer-<version>.zip` from the same release and extract it next to Studio (or set its
  path in Settings).

The game is not needed to design. After saving in the designer, **Build/Deploy** in Studio copies the
new form to the game.

## Settings: theme, language and updates

In **Settings** you choose the **theme** (light or dark) and the **language** (Spanish or English).
**Settings > Designer** optionally pins the path to `GTABridge.Designer.exe`; empty means automatic
detection. The theme applies immediately; the language applies when you save, without restarting.
Both are stored with the project list in `%LOCALAPPDATA%\GTABridge\Studio\projects.json`, so they come
back on the next start. The **Updates** button checks the latest published `GTABridge.VC` version on
nuget.org and offers to open the package page; on startup it checks in the background and, if there
is a new one, announces it in the status bar.

## DevConsole

**DevConsole** (toolbar and **Game** tab) starts `GTABridge.DevConsole.exe` for the selected
project's game (or the running `gta-vc.exe`), passing `--pid <pid>` when the game is open.
Studio looks for the viewer in `<game>\GTABridge\DevConsole\`, next to Studio, in a `DevConsole`
subfolder, in a sibling `GTABridge.DevConsole-<version>` Setup folder (newest wins), in the
repository build and on the `PATH`. If it is missing, a dialog explains where to extract
`GTABridge.DevConsole-<version>.zip` from the release. Double-clicking a log line is not needed:
the viewer has its own live Eventos, Dashboard and Comandos tabs; see
[DevConsole](../DevConsole/README.md).

## Game tab

- Lists the `*.net.dll` files in `<game>\GTABridge\` and their `.disabled` files. Enable/disable only
  renames: it deletes nothing. If the game is open, it warns and closes it to be able to rename;
  the change applies the next time it starts.
- The tail follows the most recent `gtabridge-*.log` with shared reads and highlights `ERROR`/AV,
  `WARN`, headers and `loaded`. The summary shows version, fingerprint, hooks, plugins and how many
  loaded.
- Only `*.net.dll` files appear; `.cs` sources compiled on the fly by the loader are not listed.

## Game in Program Files

If the `<game>\GTABridge` folder is not writable without administrator rights, Studio offers to
restart elevated, preserving the wizard (`--resume`). You can also choose another game folder.

## Logs

When launched from Studio, `GTABRIDGE_CONSOLE=0` is defined (it can be changed in Settings). The SDK
log remains in `<game>\GTABridge\logs\`.

## CLI equivalent

Everything Studio does can be done by hand:

```powershell
dotnet new install GTABridge.VC.Templates::1.0.4
dotnet new gtabridge-plugin -n MyPlugin --Author "Your name" -o "C:\My Mods\MyPlugin"
# edit MyPlugin.csproj: GTABridge.VC -> 1.0.4
# write local.props with <GTABRIDGE_GAME_FOLDER>
dotnet build "C:\My Mods\MyPlugin\MyPlugin.csproj" -t:Deploy -v:minimal
```

## Automated verification

For CI or click-free tests:

```powershell
GTABridge.Studio.exe --create-headless --name MyPlugin --author Tester `
  --parent "C:\Temp\projects" --game "C:\Program Files (x86)\Grand Theft Auto Vice City" `
  --version 1.0.4 --log "C:\Temp\studio.log"
```

The exit code is 0 when everything went well. The log includes `RESULT` lines with paths and the
resolved version. It is not the normal way to use it.

## Changes 0.4.2

- Added the **DevConsole** button (toolbar and Game tab) to open the external DevConsole viewer
  for the selected/running game, with a clear install hint when the viewer zip is not extracted.
- 181/181 Studio tests (9 new `DevConsoleLauncherTests`).

## Changes 0.4.1

- New projects use the newest available packages: the catalog merges local `artifacts\` with
  nuget.org, latest installs the local template when newer (`--nuget-source`), and the generated
  `.csproj` gets that folder as a source (`--Artifacts`) wherever the parent is.
- A sibling `UiKit\UiKit.csproj` is referenced automatically, so the project output has the latest
  `UiKit.dll` for the designer toolbox/preview and `Deploy` copies it to the game.
- The **Design** button creates `MainForm` through Designer `--new-form` on projects without a form;
  Designer is also found in a sibling `GTABridge.Designer-<version>` folder (Setup layout).
