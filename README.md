<p align="center">
  <img src="https://media.discordapp.net/attachments/279340296544714752/739381389300072540/gtasdk.png">
</p>

## What is GTASDK.NET?

A .NET SDK for writing plugins and mods for **Grand Theft Auto: Vice City**, in C#.

It is a .NET wrapper over [plugin-sdk](https://github.com/DK22Pac/plugin-sdk): the game classes
(`CPed`, `CVehicle`, `CWorld`, `CCamera`, `CFont`…) are C# objects with the real memory layout,
and calling one of their methods calls the game's own function. Everything else — LINQ, forms,
sockets, files, `async` — is plain .NET, because the plugin runs inside the game process.

> **Scope.** The SDK targets **GTA Vice City 1.0 EN and only that build.** The addresses are
> hardcoded absolute addresses taken from it; running on another executable makes the game
> crash, and that is a deliberate trade: one build, fully supported, instead of four builds
> half-supported. GTA III and San Andreas are not supported.

## Requirements

| | |
|---|---|
| Game | GTA Vice City **1.0 EN** (`gta-vc.exe`, 3 088 896 bytes) |
| Runtime | .NET Framework 4.8 (already present in Windows 10/11) |
| To build | .NET SDK 8 **or** Visual Studio 2022/2026 with the .NET Framework 4.8 targeting pack |
| Loader | Ultimate ASI Loader (VC ships `vorbisFile.dll`, which already is one) |

Supported builds, other ASI mods, Windowed Mode and the D3D8 caveat:
[`docs/compatibilidad.md`](docs/compatibilidad.md). What is already done and what comes next:
[`PLAN.md`](PLAN.md) and the task backlog [`TASKS.md`](TASKS.md).

## Install in five steps

1. Copy `GTASDKLoader.asi` into the game folder (next to `gta-vc.exe`).
2. Copy the `GTASDK.NET` folder (with `GTASDKNET.dll`, `EasyHook32.dll` and the `System.*.dll`
   files) into the same folder.
3. Put your plugins there too. **A plugin must be named `X.net.dll`** — the loader reads
   `*.net.dll`, plus `*.cs` / `*.vb` sources, which are compiled on the fly.
4. Start `gta-vc.exe` **from its own folder** (double click, not a shortcut with another
   working directory).
5. A console opens with the startup banner and `GTASDK.NET\logs\` gets a log:

   ```
   [GTASDK.NET] VC 10en | ...\gta-vc.exe | hooks: 10 | plugins: 3
   [plugins] VCTest [1.0.0] | VCTrainer [1.0.3] | VCGameplayDemo [0.2.0]
   ```

   `hooks: 0` means the executable is not VC 1.0 EN and no event will fire.
   Full walkthrough and troubleshooting: [`docs/instalacion.md`](docs/instalacion.md).

## A plugin is one class

```csharp
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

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

`Game` is the facade a new mod should start with: `Game.Player` (and
`Game.Player.Vehicle`, `Game.Player.Money`), `Game.Input`, `Game.World`, `Game.Radar`,
`Game.Camera`, `Game.Script`. Everything coming from the game is pointer-checked and returns
`null` instead of crashing. Implementing `IPlugin` is optional: the loader wires
`OnTick`/`OnDraw`/`Shutdown` for you (see [`docs/fachada-game.md`](docs/fachada-game.md)).

Every field and method the SDK exposes is documented in the generated API reference at
**https://ete-okkk.github.io/GTASDKNET/** (built from [`docs/web`](docs/web/) on every push once the
repository is public). To read it offline, run `node docs/web/tools/gen-api.js` and open
`docs/web/index.html`.

Start a new mod with the template — no XML, no absolute paths. The SDK is not on nuget.org yet, so
build the local packages and install the template from `artifacts\`:

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTASDK.NET.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtasdk-vc-plugin -n MiMod --Author "Your name"
cd MiMod
dotnet build -t:Deploy
```

A project created at the repo root restores `GTASDK.NET.VC` from `..\artifacts` thanks to the
generated `nuget.config`. Outside the repo, pass `--Artifacts C:\path\to\SDK\artifacts`.

It generates the `.csproj` (with the `GTASDK.NET.VC` package), `Plugin.cs`, `.gitignore` and
`local.props.example`. Details: [`docs/build.md`](docs/build.md) §7.

## Building the SDK and the samples

```powershell
dotnet build GTASDK.NET.Managed.slnf              # SDK + the sample mods + tests + smoke
dotnet build GTASDK.NET.Managed.slnf -t:Deploy    # ...and copy them into the game folder
.\dev.ps1                                         # watch, build, deploy and relaunch on save
```

Deployment needs `local.props` (copy `local.props.example`) or the `GTASDK_GAME_FOLDER`
environment variable pointing at the **plugins** folder (`<game>\GTASDK.NET`). Full details,
troubleshooting and the C++/CLI loader: [`docs/build.md`](docs/build.md).

Everything that can be checked without the game runs in CI on every push:

```powershell
dotnet test GTASDKNET.Tests\GTASDKNET.Tests.csproj   # 144 tests: memory, layouts, SCM, manifest, settings, diagnostics...
.\release.ps1 -Version 1.2.0                         # tests + NuGet packages + installable zip
```

The part that needs `gta-vc.exe` is covered by `GTASDKNET.Smoke` (`GTASDK_SMOKE=1`, or `F7`):
it counts the per-frame events, checks the D3D8 overlay and creates one vehicle of each subtype,
then writes `SMOKE OK` to the log.

## Something is broken

A native crash (`0xC0000005`) cannot be caught from .NET, so the SDK writes what it was doing to
a log and, when it can, a minidump. **Read the log before anything else** — and if you are going
to report the problem, follow [`docs/reportar-bug.md`](docs/reportar-bug.md), which explains
which files to attach so the report can actually be investigated. For breakpoints, attaching
Visual Studio and reading a dump, see [`docs/depuracion.md`](docs/depuracion.md).

## For help & support

Discord: https://discord.gg/M5KmxDH

## Licence

MIT. See [`LICENSE`](LICENSE).
