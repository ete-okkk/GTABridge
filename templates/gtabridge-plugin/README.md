# MiMod — plugin de GTA Vice City

Creado con la plantilla de [GTABridge](../docs/build.md). El juego objetivo es **GTA Vice City
1.0 EN**.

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
   `MiMod` cargado; dentro del juego, **G** crea delante del jugador el vehículo de `MiMod.json`
   y **R** relee ese fichero sin reiniciar.

Si el juego está en otra ruta, `GTABridgeLoaderFolder` apunta a la carpeta de `gta-vc.exe`; con
`GTABridgeSkipLoader=true` el `Deploy` no toca el loader.

Para iterar sin cerrar y abrir el juego a mano:

```powershell
.\dev.ps1              # vigila, compila, despliega y (re)lanza el juego
.\dev.ps1 -Once        # una sola pasada
```

Todo el código del plugin está en `Plugin.cs`. El assembly sale como `MiMod.net.dll` sin tocar el
`.csproj`: es el nombre que el loader busca.

El plugin empieza con la fachada `Game`: `Game.SpawnVehicle(Model.Pcj600)` hace la receta completa
del vehículo (pedir el modelo, esperar a que cargue, crear la subclase correcta, pintarlo y
añadirlo al mundo) sin tocar `CStreaming`, y `Game.Hud.Print` dibuja texto con la fuente del juego
desde `OnDraw`. En `MiMod.json` el vehículo se sigue escribiendo por su nombre del `.ide`
(`"pcj600"`): el plugin lo convierte con `Model.TryFind` antes de llamar a `SpawnVehicle`.
Implementa `IPlugin`, así que el loader le da `OnTick`/`OnDraw`/`Shutdown` sin suscripciones
manuales. Guía completa: [`docs/fachada-game.md`](../docs/fachada-game.md).

Para dar valores propios, crea `MiMod.json` junto al `.dll` (las claves que falten usan los
valores por defecto del campo de `Config`):

```json
{
  "vehiculo": "pcj600"
}
```

`Settings.Reload` (R en este ejemplo) aplica los cambios en caliente; una clave borrada conserva
el último valor. Si quieres ver el log en pantalla mientras juegas puedes activar el overlay
opcional desde tu código con `LogOverlay.Enabled = true` (desactivado por defecto).
