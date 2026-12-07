# MyMod — GTA Vice City plugin

Created with the [GTABridge](../docs/en/build.md) template. The target game is **GTA Vice City
1.0 EN**.

The template is a **skeleton**: `Plugin.cs` compiles and loads, but it does not bring its own
logic. Yours goes in `OnTick`/`OnDraw`.

## Before building: packages

`GTABridge.VC` is on nuget.org. If a `..\artifacts` folder also exists (the output of
`.\pack.ps1` in the SDK repo, or the one you pass with `--Artifacts`), the `.csproj` adds it as an
additional source; if it does not exist, the project restores from nuget.org without failing.

Full sequence using the repo's local packages:

```powershell
.\pack.ps1
dotnet new install (Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1).FullName
dotnet new gtabridge-plugin -n MyMod
cd MyMod
```

If you created the project outside the repo and want to use those `.nupkg` files, pass the path:

```powershell
dotnet new gtabridge-plugin -n MyMod --Artifacts C:\path\to\SDK\artifacts
```

## Build and deploy

1. Copy `local.props.example` to `local.props` and set `GTABRIDGE_GAME_FOLDER` to the game's
   **plugins** folder (`...\Grand Theft Auto Vice City\GTABridge`).
2. `dotnet build -t:Deploy` — builds and copies the plugin **and** the SDK runtime. It also puts
   `GTABridgeLoader.asi` next to `gta-vc.exe` (it ships inside the package; you do not need to
   download it).
3. Start `gta-vc.exe` **from its folder**. The log (`GTABridge\logs\`) must show `MyMod` loaded.

If the game is elsewhere, `GTABridgeLoaderFolder` points to the folder containing `gta-vc.exe`;
with `GTABridgeSkipLoader=true`, `Deploy` does not touch the loader.

To iterate without closing and opening the game by hand:

```powershell
.\dev.ps1              # watch, build, deploy and (re)launch the game
.\dev.ps1 -Once        # a single pass
```

All the plugin code is in `Plugin.cs`. The assembly is emitted as `MyMod.net.dll` without touching
the `.csproj`: that is the name the loader looks for.

## Where to start

The plugin starts with the `Game` facade and the `Gameplay` layer:

- `Game.Hud.Print("Hello", 20f, 20f)` draws text with the game font from `OnDraw`.
- `Game.SpawnVehicle(Model.Pcj600)` runs the full vehicle recipe without touching `CStreaming`.
- `Script` + `Wait` give you a coroutine with `yield return Wait.Ms(...)`, the CLEO style.
- `MissionScope` cleans up what you create when the script ends.

Guides: [`docs/en/fachada-game.md`](../docs/en/fachada-game.md),
[`docs/en/comandos-gameplay.md`](../docs/en/comandos-gameplay.md) and
[`docs/web/`](../docs/web/) (tutorial, recipes and reference). It implements `IPlugin`, so the
loader gives it `OnTick`/`OnDraw`/`Shutdown` without manual subscriptions.
