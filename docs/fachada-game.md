# La fachada `Game`

`GTASDK.Game` es el punto de entrada de un mod nuevo. Su objetivo es que empezar no requiera
conocer `CWorld.Players[0]`, `CPools` ni `common.FindPlayerPed`, y que **nada de lo que viene del
juego pueda crashear por un puntero viejo**.

Es **puramente aditiva**: cada miembro devuelve un wrapper que ya existía o `null`. No cambia
ninguna firma ni la semántica de los wrappers, así que un plugin antiguo sigue funcionando igual.

```csharp
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

[PluginInfo(Author = "tu nombre", Version = "1.0.0", Id = "MiMod", Game = "VC")]
public class MiMod : VCPlugin, IPlugin
{
    private readonly MiConfig _config;

    public MiMod()
    {
        // carpeta de plugins\MiMod.json (o MiMod\plugin.json). Sin fichero: valores por defecto.
        _config = Settings.Get<MiConfig>();
    }

    public void OnTick()
    {
        if (!Game.IsPlaying)                          // menú, carga, fundido de muerte...
            return;

        if (Game.Input.IsKeyJustPressed(Keys.F5))     // una sola vez por pulsación
            Game.Player.Money += _config.Dinero;
    }

    public void OnDraw() { }
    public void Shutdown() { }
}

public sealed class MiConfig
{
    public int Dinero = 1000;                         // valor por defecto
}
```

## Qué hay

| Miembro | Devuelve | Notas |
|---|---|---|
| `Game.IsPlaying` | `bool` | Hay partida cargada y el jugador está jugando. |
| `Game.Player` | `CPlayerPed` o `null` | `null` en el menú, al cargar y mientras está muerto/detenido. |
| `Game.TryGetPlayer(out p)` | `bool` | Igual, sin excepción. |
| `Game.PlayerInfo` | `CPlayerInfo` | `CWorld::Players[0]` (dinero, estado, skin). |
| `Game.Camera` | `CCamera` | `TheCamera`. |
| `Game.Script` | `Scripting` | Instancia compartida: `Game.Script[ScriptCommands.X].Call(...)`. |
| `Game.Input` | `GameInput` | `IsKeyDown` / `IsKeyJustPressed` / `IsKeyJustReleased`. |
| `Game.World` | `GameWorld` | `PlayerPosition`, `FindGroundZ`, `HasLineOfSight`, `Add`/`Remove`. |
| `Game.Radar` | `GameRadar` | `AddCoordBlip`, `AddEntityBlip`, `RemoveBlip`. |

Atajos que añade la fachada a los wrappers existentes:

```csharp
Game.Player.Vehicle        // CVehicle o null (CPed::m_pVehicle, validado)
Game.Player.Money          // CWorld::Players[0].Money
Game.Player.PlayerInfo     // CPlayerInfo del jugador 1
ped.IsInVehicle            // el flag crudo del juego
entity.IsValid             // dirección + vtable legibles
entity.PositionOrZero      // posición, o (0,0,0) si el puntero no es válido
vehicle.Driver             // CPed o null (CVehicle::m_pDriver)
vehicle.GetPassenger(i)    // CPed o null
vehicle.NumPassengers / MaxPassengers / CreatedBy / Health / PrimaryColor / SecondaryColor
```

## Por qué todo valida punteros

Una violación de acceso nativa (`0xC0000005`) es una *corrupted state exception*: en .NET
Framework 4 **no la captura `try/catch`**, así que "probar a ver si peta" no es una opción. Todos
los accesos que salen de la fachada pasan antes por `Memory.IsReadable` (que consulta
`VirtualQuery`) y devuelven `null` cuando el puntero no es de fiar:

- El ped del jugador no existe hasta que se carga la partida.
- `CPed::m_pVehicle` sigue apuntando a un vehículo mientras el ped se baja.
- Una entidad puede haberse borrado del mundo y su slot reutilizado.

Esos casos son normales, no errores, y por eso `Game.Player` y compañía son `null` en ellos.

## Ciclo de vida: `IPlugin`

Implementar `GTASDK.IPlugin` es opcional y sustituye a suscribirse a mano:

| Callback | Cuándo | Equivalente |
|---|---|---|
| `OnTick()` | una vez por frame, hilo del juego | `GameTicking` |
| `OnDraw()` | una vez por frame, después del HUD | `GameEvents.Draw` |
| `Shutdown()` | al cerrar el juego | `GameEvents.ExitGame` |

Un plugin que implementa `IPlugin` se construye **siempre inline** (se ignora `OwnThread`): el
primer tick puede llegar antes de que termine un constructor lanzado en otro hilo. Una excepción
en un callback se registra y se aísla: no detiene a los demás plugins ni al juego.

## Configuración por plugin

`Settings.Get<T>()` busca, junto al ensamblado que declara la clase de ajustes (normalmente la
carpeta de plugins, la que contiene `MiMod.net.dll` y `GTASDKNET.dll`):

1. `<Id>.json` — el id es el nombre del ensamblado donde está declarada la clase de ajustes, sin
   `.net` (`MiMod.net.dll` → `MiMod.json`).
2. `<Id>/plugin.json`.

Las claves que faltan conservan el valor por defecto del campo o propiedad. El fichero admite
comentarios `//` y `/* */`. Un fichero mal formado **no impide arrancar**: se avisa en el log y se
usan los valores por defecto. Una clave desconocida también se avisa (suele ser un typo).

`Settings.Reload<T>(config)` vuelve a leer el fichero sobre el objeto que ya tienes, sin reiniciar el
juego: solo cambia las claves presentes en el JSON (una clave borrada conserva el último valor) y
devuelve `false` si el fichero falta o no es válido, dejando el objeto intacto. Llámalo desde
`OnTick` (o tras una tecla), nunca desde un `FileSystemWatcher` en otro hilo:

```csharp
if (Game.Input.IsKeyJustPressed(Keys.F9))
    Settings.Reload(_config);
```

## Diagnóstico y convivencia

Cada línea del log y cada breadcrumb salen prefijados con `[Id]` del plugin que los escribió (el
`Id` de `PluginInfo`, o el nombre de la clase si no se declara). No hay que hacer nada: el SDK pone
el contexto al construir el plugin, en `OnTick`/`OnDraw`/`Shutdown` y alrededor de cada suscriptor de
`GameEvents`, así que un log con varios mods dice quién escribió cada línea.

Para un aviso que puede repetirse cada frame, `Diagnostics.Once` escribe la primera vez y cuenta el
resto, sin llenar el log. El contador se consulta con `OnceCount` y aparece en el `context.txt` del
crash como «Suppressed repeats»:

```csharp
Diagnostics.Once("MiMod: sin coche", LogLevel.Warn, "no hay coche que seguir");
...
int veces = Diagnostics.OnceCount("MiMod: sin coche");   // 1 = escrito una vez
Diagnostics.ResetOnce("MiMod: sin coche");               // permite que vuelva a escribirse
```

`GameEvents.SetPluginEnabled` apaga un plugin **de verdad** en caliente: se saltan sus callbacks
`OnTick`/`OnDraw`/`Shutdown` y sus handlers de eventos, sin descargarlo ni perder su estado. Acepta el
`Id`, el nombre de la clase o el nombre completo, sin distinguir mayúsculas:

```csharp
GameEvents.SetPluginEnabled("VCTrainer", false);   // pausa
GameEvents.SetPluginEnabled("VCTrainer", true);    // reanuda
```

Desactivar un nombre que no está instalado no es un error: un mod puede apagar un plugin opcional
sin comprobar antes si está cargado.

## Teclas declaradas

`[PluginInfo(Hotkeys = "F5,F7")]` declara las teclas que atiende el plugin. Es documentación y
diagnóstico: al arrancar el SDK escribe qué teclas declara cada uno y **avisa si dos plugins declaran
la misma**. No registra ni intercepta nada; cada plugin sigue consultando sus propias teclas:

```csharp
[PluginInfo(Author = "yo", Version = "1.0", Hotkeys = "F5,F7")]
public class MiMod : VCPlugin { ... }
```

## Orden de carga dependencias

```csharp
[PluginOptions(Priority = 100)]                 // menor primero; empate = orden de descubrimiento
[PluginOptions(DependsOn = "OtroMod, Tercero")]  // Id o nombre de clase
```

Si una dependencia no se va a cargar (no existe, está deshabilitada con `GTASDK_DISABLE` o se
omitió por su propia dependencia), el plugin **se omite con un aviso en el log** en vez de
arrancar a medias. Una dependencia siempre se construye antes que su dependiente, aunque tenga
más prioridad.

## Qué no cubre (todavía)

- **HUD**: para dibujar texto propio se sigue usando `GameEvents.Draw` + `CFont`/`CSprite2d`
  (la ruta validada en `VCTrainer`). `CHud::SetHelpMessage` no se expone en la fachada porque el
  juego guarda punteros a texto y hay que pasarle un buffer nativo persistente (regla 10 de
  [`gotchas.md`](gotchas.md)).
- **Eventos**: la fachada no inventa eventos nuevos; están en `GameEvents`.
