# MiMod — plugin de GTA Vice City

Creado con la plantilla de [GTASDK.NET](../../docs/build.md). El juego objetivo es **GTA Vice City
1.0 EN**.

1. Copia `local.props.example` a `local.props` y pon en `GTASDK_GAME_FOLDER` la carpeta de
   **plugins** del juego (`...\Grand Theft Auto Vice City\GTASDK.NET`).
2. `dotnet build -t:Deploy` — compila y copia el plugin **y** el runtime del SDK.
3. Arranca `gta-vc.exe` **desde su carpeta**. En el log (`GTASDK.NET\logs\`) debe aparecer
   `MiMod` cargado; dentro del juego, `F5` escribe en la consola.

Todo el código del plugin está en `Plugin.cs`. El assembly sale como `MiMod.net.dll` sin tocar el
`.csproj`: es el nombre que el loader busca.

El plugin empieza con la fachada `Game` (`Game.IsPlaying`, `Game.Player`, `Game.Input`,
`Game.World`, `Game.Radar`) e implementa `IPlugin`, así que el loader le da `OnTick`/`OnDraw`/
`Shutdown` sin suscripciones manuales. Guía completa: [`docs/fachada-game.md`](../../docs/fachada-game.md).

Para dar valores propios, crea `MiMod.json` junto al `.dll` (las claves que falten usan los
valores por defecto del campo de `Config`):

```json
{
  "saludo": "buenas"
}
```
