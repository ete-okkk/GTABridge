# MiMod — plugin de GTA Vice City

Creado con la plantilla de [GTABridge](../docs/build.md). El juego objetivo es **GTA Vice City
1.0 EN**.

La plantilla es un **esqueleto**: `Plugin.cs` compila y se carga, pero no trae lógica propia. La
tuya va en `OnTick`/`OnDraw`.

## Antes de compilar: paquetes

`GTABridge.VC` está en nuget.org. Si además existe una carpeta `..\artifacts` (la salida de
`.\pack.ps1` en el repo del SDK, o la que pases con `--Artifacts`), el `.csproj` la añade como
fuente adicional; si no existe, el proyecto restaura de nuget.org sin fallar.

Secuencia completa usando los paquetes locales del repo:

```powershell
.\pack.ps1
dotnet new install (Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1).FullName
dotnet new gtabridge-plugin -n MiMod
cd MiMod
```

Si creaste el proyecto fuera del repo y quieres usar esos `.nupkg`, pasa la ruta:

```powershell
dotnet new gtabridge-plugin -n MiMod --Artifacts C:\ruta\al\SDK\artifacts
```

## Compilar y desplegar

1. Copia `local.props.example` a `local.props` y pon en `GTABRIDGE_GAME_FOLDER` la carpeta de
   **plugins** del juego (`...\Grand Theft Auto Vice City\GTABridge`).
2. `dotnet build -t:Deploy` — compila y copia el plugin **y** el runtime del SDK. También deja
   `GTABridgeLoader.asi` junto a `gta-vc.exe` (viaja dentro del paquete; no hay que descargarlo).
3. Arranca `gta-vc.exe` **desde su carpeta**. En el log (`GTABridge\logs\`) debe aparecer
   `MiMod` cargado.

Si el juego está en otra ruta, `GTABridgeLoaderFolder` apunta a la carpeta de `gta-vc.exe`; con
`GTABridgeSkipLoader=true` el `Deploy` no toca el loader.

Para iterar sin cerrar y abrir el juego a mano:

```powershell
.\dev.ps1              # vigila, compila, despliega y (re)lanza el juego
.\dev.ps1 -Once        # una sola pasada
```

Todo el código del plugin está en `Plugin.cs`. El assembly sale como `MiMod.net.dll` sin tocar el
`.csproj`: es el nombre que el loader busca.

## Por dónde empezar

El plugin arranca con la fachada `Game` y la capa `Gameplay`:

- `Game.Hud.Print("Hola", 20f, 20f)` dibuja texto con la fuente del juego desde `OnDraw`.
- `Game.SpawnVehicle(Model.Pcj600)` hace la receta completa del vehículo sin tocar `CStreaming`.
- `Script` + `Wait` dan una corrutina con `yield return Wait.Ms(...)`, el estilo de CLEO.
- `MissionScope` limpia lo que crees al terminar el script.

Guías: [`docs/fachada-game.md`](../docs/fachada-game.md),
[`docs/comandos-gameplay.md`](../docs/comandos-gameplay.md) y
[`docs/web/`](../docs/web/) (tutorial, recetas y referencia). Implementa `IPlugin`, así que el
loader le da `OnTick`/`OnDraw`/`Shutdown` sin suscripciones manuales.
