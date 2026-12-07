<p align="center">
  <img src="assets/banner.png" alt="GTABridge â€” a .NET SDK and runtime bridge for Grand Theft Auto">
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/GTABridge.VC"><img src="https://img.shields.io/nuget/v/GTABridge.VC.svg" alt="NuGet"></a>
  <a href="https://www.nuget.org/packages/GTABridge.VC"><img src="https://img.shields.io/nuget/dt/GTABridge.VC.svg" alt="NuGet downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="License: MIT"></a>
  <a href="https://github.com/ete-okkk/GTABridge/stargazers"><img src="https://img.shields.io/github/stars/ete-okkk/GTABridge.svg?style=flat" alt="GitHub stars"></a>
</p>

# GTABridge

A **.NET SDK and runtime bridge for Grand Theft Auto**. Write plugins and mods in C#: the game's
native classes (`CPed`, `CVehicle`, `CWorld`, `CCamera`, `CFont`â€¦) are exposed as .NET objects with
their real memory layout, and calling one of their methods calls the game's own function. Everything
else â€” LINQ, WinForms, sockets, files, `async` â€” is plain .NET, because the plugin runs inside the
game process.

> **Current scope: GTA Vice City 1.0 EN only.** The addresses are absolute and taken from that build;
> running on another executable makes the game crash, and that is deliberate: one build, fully
> supported. GTA III and San Andreas are not supported yet. The name and the architecture are ready
> for them, but they stay frozen until explicitly reopened.

## Lineage and name

GTABridge is the continuation of **GTASDK.NET**, started in 2020 by Zeyad A. (EightyVice) and uwx.
In December 2026 it was renamed **GTABridge** to give it its own identity and a name that will still
fit when GTA III and San Andreas are added. The code, the git history and the MIT licence are the
same; the original repository is [EightyVice/GTASDKNET](https://github.com/EightyVice/GTASDKNET).

## Requirements

| | |
|---|---|
| Game | GTA Vice City **1.0 EN** (`gta-vc.exe`, 3 088 896 bytes) |
| Runtime | .NET Framework 4.8 (already present in Windows 10/11) |
| To build | .NET SDK 6.0 or newer (Studio needs 8.0+; tested with 11.0) **or** Visual Studio 2022+ with the .NET Framework 4.8 targeting pack |
| Loader | Ultimate ASI Loader (VC ships `vorbisFile.dll`, which already is one) |

Supported builds, other ASI mods, Windowed Mode and the D3D8 caveat:
[`docs/compatibilidad.md`](docs/en/compatibilidad.md). What is done and what comes next:
[`PLAN.md`](PLAN.md) and the task backlog [`TASKS.md`](TASKS.md).

> **Prefer not to use the terminal?** **GTABridge Studio** (Windows, .NET SDK 8+) creates, lists,
> builds, deploys and launches plugins with buttons. It is packaged as
> `GTABridge.Studio-<version>.zip` (`.\pack-studio.ps1`; `release.ps1` attaches it to SDK
> releases); see [`tools/Studio/README.md`](tools/Studio/README.md). The CLI below remains the
> documented path.

## Create and manage a mod with Studio

For the normal loop â€” create, write code, build, deploy and play â€” **Studio plus an editor is
enough** once you have the Studio zip. You do not need to clone this repository, install the
template by hand or use the terminal: Studio runs `dotnet` for you.

| Requirement | Why it matters |
|---|---|
| Windows 10/11 **x64** | Studio is published for `win-x64`. |
| GTA Vice City **1.0 EN** | `gta-vc.exe` must be the 3 088 896-byte build. Steam/re-release and patched executables are rejected on purpose. |
| **.NET SDK 8.0 or newer** | Runs Studio and builds the plugin. On the first build the SDK restores the .NET Framework reference assemblies from NuGet when the targeting pack is missing. |
| .NET Framework **4.8** runtime | Already included in Windows 10/11; the plugin runs inside the game. |
| ASI loader | VC ships `vorbisFile.dll`, which loads `*.asi`; nothing else to install (if yours was removed, install Ultimate ASI Loader). `Deploy` copies `GTABridgeLoader.asi` next to `gta-vc.exe`. |
| NuGet access on first run | Downloads `GTABridge.VC.Templates`, `GTABridge.VC` and its dependencies. Offline: pre-populate the NuGet cache or use a local feed. |
| Write access to the game folder | If the game is under `Program Files`, Studio offers to restart elevated (UAC); installing it elsewhere avoids that. |
| An editor | VS Code, Visual Studio 2022/2026, Zed or any `.exe`, configured in **Settings**. Visual Studio is optional and Studio has no built-in code editor. |
| Basic C#/.NET | The wizard ships a working `Plugin.cs`; the rest is ordinary C# 7.3 on .NET Framework 4.8. |

First run:

1. Get `GTABridge.Studio-<version>.zip`: download it from the SDK release assets on GitHub (the
   `v1.0.4` release ships `GTABridge.Studio-0.4.0.zip`; a `studio-v*` release is only created when
   Studio is published on its own) or build it with `.\pack-studio.ps1` from the repo. Unzip it
   anywhere and start `GTABridge.Studio.exe` (SmartScreen: *More info â†’ Run anyway*; the exe is not
   signed).
2. **Settings**: choose the game folder and the editor (and its `.exe` if you want it pinned).
3. **New**: name, author, parent folder, game folder and package version (`Latest (1.*)` is fine).
   Studio installs the matching template, creates the project, writes `local.props`, builds with
   `Deploy` and verifies the resolved `GTABridge.VC` version.
4. Write the plugin in your editor. Back in Studio use **Build**, **Deploy** and **Play**; if the
   game is open, Studio offers to close and relaunch it.
5. Check `<game>\GTABridge\logs\gtabridge-*.log`: a non-zero `hooks: N` and `loaded <Name>` mean the
   loader and the plugin are wired.

Studio also covers the daily loop after the first build: the **Game** tab lists the deployed
`*.net.dll` and enables/disables them by renaming to `.disabled`, tails the latest
`gtabridge-*.log` with `ERROR`/AV highlighting and a last-session summary, and offers **Dev loop**
(`dev.ps1` in a console) and **Change version** (patch + restore + verification, with rollback).
The only things left outside Studio are writing code in your editor and breakpoint debugging with
Visual Studio ([`docs/depuracion.md`](docs/en/depuracion.md)).

## Install

The NuGet package carries the SDK **and** `GTABridgeLoader.asi`, so one command leaves everything
where the game expects it:

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Your name"
cd MiMod
# copy local.props.example to local.props and point GTABRIDGE_GAME_FOLDER to <game>\GTABridge
dotnet build -t:Deploy
```

`Deploy` copies your plugin, `GTABridge.dll`, EasyHook and the `System.*.dll` runtime into
`<game>\GTABridge\`, and `GTABridgeLoader.asi` next to `gta-vc.exe`. Then start `gta-vc.exe`
**from its own folder**.

Manual install (no NuGet):

1. Copy `GTABridgeLoader.asi` into the game folder (next to `gta-vc.exe`).
2. Create a `GTABridge` folder there and copy the runtime into it (`GTABridge.dll`,
   `EasyHook32.dll` and the `System.*.dll` files).
3. Put your plugins there too. **A plugin must be named `X.net.dll`** â€” the loader reads
   `*.net.dll`, plus `*.cs` / `*.vb` sources, which are compiled on the fly.
4. Start `gta-vc.exe` **from its own folder** (double click, not a shortcut with another working
   directory).
5. A console opens with the startup banner and `GTABridge\logs\` gets a log:

   ```
   [GTABridge] VC 10en | ...\gta-vc.exe | hooks: 10 | plugins: 2
   [plugins] MiMod [1.0.0] | OtroMod [1.0.0]
   ```

   `hooks: 0` means the executable is not VC 1.0 EN and no event will fire.
   Full walkthrough and troubleshooting: [`docs/instalacion.md`](docs/en/instalacion.md).

Each GitHub release contains, and only contains, what a player needs:

| Asset | Contents |
|---|---|
| `GTABridge.VC-<version>.zip` | `GTABridgeLoader.asi` at the root and `GTABridge\` with the runtime (`GTABridge.dll`, EasyHook, `System.*`, README and licences). **No plugins.** |
| `GTABridgeLoader.asi` | The loader on its own, for people who already have the folder installed. |
| `GTABridge.Studio-<version>.zip` | GTABridge Studio, the desktop app for creating and launching plugins. |
| `GTABridge.VC.<version>.nupkg`, `GTABridge.VC.Templates.<version>.nupkg` | The NuGet SDK and the `dotnet new` template. |

The example and test projects in the repository are development harnesses: they are not part of the
release and are not installed as factory plugins.

## A plugin is one class

```csharp
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "you", Version = "1.0.0", Id = "HelloMoney", Game = "VC")]
public class HelloPlugin : VCPlugin, IPlugin
{
    public void OnTick()
    {
        if (!Game.IsPlaying) return;                 // menu, loading, death fade...
        if (Game.Input.IsKeyJustPressed(Keys.F5))    // one shot per press
            Game.Player.Money += 1000;
    }

    public void OnDraw() { }
    public void Shutdown() { }
}
```

`Game` is the facade a new mod should start with: `Game.Player` (and `Game.Player.Vehicle`,
`Game.Player.Money`), `Game.Input`, `Game.World`, `Game.Radar`, `Game.Camera`, `Game.Script`.
Everything coming from the game is pointer-checked and returns `null` instead of crashing.
Implementing `IPlugin` is optional: the loader wires `OnTick`/`OnDraw`/`Shutdown` for you (see
[`docs/fachada-game.md`](docs/en/fachada-game.md)). If you come from Sanny or CLEO, the task-oriented
command layer (`Ped`, `Car`, `Player`, `World`, `Text`...) is documented in
[`docs/comandos-gameplay.md`](docs/en/comandos-gameplay.md).

Every field and method the SDK exposes is documented in the generated API reference. Read it offline
with `node docs/web/tools/gen-api.js` and open `docs/web/index.html`, or online at
**https://ete-okkk.github.io/GTABridge/**.

## Start a new mod

Install the template from nuget.org:

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Your name"
cd MiMod
dotnet build -t:Deploy
```

If you work from a clone, the template also picks up the local `artifacts\` folder when it exists:

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName
dotnet new gtabridge-plugin -n MiMod --Author "Your name"
```

A project created at the repo root restores `GTABridge.VC` from `..\artifacts` because the template
adds that folder as a local source when it exists. Outside the repo, pass
`--Artifacts C:\path\to\SDK\artifacts`.

It generates the `.csproj` (with the `GTABridge.VC` package), `Plugin.cs`, `.gitignore` and
`local.props.example`. Details: [`docs/build.md`](docs/en/build.md) Â§7.

## Building the SDK and the tools

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + tests + smoke + tools
dotnet build GTABridge.Managed.slnf -t:Deploy    # ...and copy them into the game folder
.\dev.ps1                                         # watch, build, deploy and relaunch on save
```

Deployment needs `local.props` (copy `local.props.example`) or the `GTABRIDGE_GAME_FOLDER`
environment variable pointing at the **plugins** folder (`<game>\GTABridge`). Full details,
troubleshooting and the C++/CLI loader: [`docs/build.md`](docs/en/build.md).

Everything that can be checked without the game runs in CI on every push:

```powershell
dotnet test GTABridge.Tests\GTABridge.Tests.csproj   # 160 tests: memory, layouts, SCM, manifest, settings, diagnostics...
.\release.ps1 -Version 1.0.0                         # tests + NuGet packages + player zip + Studio
```

The player zip contains only `GTABridgeLoader.asi` and the `GTABridge\` folder with the runtime; it
ships **no plugins**. The part that needs `gta-vc.exe` is covered by `GTABridge.Smoke`, a
development-only plugin (`GTABRIDGE_SMOKE=1`, or `F7`): it counts the per-frame events, checks the
D3D8 overlay and creates one vehicle of each subtype, then writes `SMOKE OK` to the log.

## Something is broken

A native crash (`0xC0000005`) cannot be caught from .NET, so the SDK writes what it was doing to a log
and, when it can, a minidump. **Read the log before anything else** â€” and if you are going to report
the problem, follow [`docs/reportar-bug.md`](docs/en/reportar-bug.md), which explains which files to
attach so the report can actually be investigated. For breakpoints, attaching Visual Studio and
reading a dump, see [`docs/depuracion.md`](docs/en/depuracion.md).

## Documentation

The full documentation lives in [`docs/en/`](docs/en/) (Spanish: [`docs/`](docs/)): quickstart, project template,
30-line tutorial, recipes, hooks, events, entities, input, deployment, migration from Sanny and a
searchable API reference. Start at [`docs/web/en/index.html`](docs/web/en/index.html).

## For help and support

- **Bugs and feature requests:** [GitHub Issues](https://github.com/ete-okkk/GTABridge/issues).
- **Questions and mods:** [GitHub Discussions](https://github.com/ete-okkk/GTABridge/discussions).
- **Discord:** the project's own server; the invite is published here when it opens.

The repository is public so the code can be read, used and starred, but the project is **closed to
contributions**: pull requests are not accepted. Do not use the old GTASDK.NET Discord as official
support; it belongs to the original project.

## Licence

MIT. See [`LICENSE`](LICENSE) and [`THIRD-PARTY.md`](THIRD-PARTY.md).

GTABridge is **not affiliated with Rockstar Games or Take-Two Interactive**. It does not distribute
`gta-vc.exe`, game assets, save games or third-party binaries without a compatible licence. You need
your own legitimate copy of GTA Vice City 1.0 EN.

## Credits

- **Zeyad A. (EightyVice)** and **uwx**, authors of the original GTASDK.NET.
- **DK22Pac** and the [plugin-sdk](https://github.com/DK22Pac/plugin-sdk) contributors.
- The [Sanny Builder](https://sannybuilder.com) and [CLEO Redux](https://re.cleo.li) communities.
- [EasyHook](https://github.com/EasyHook/EasyHook) and the .NET runtime packages.
- Everyone who tested the SDK in game and reported what broke.
