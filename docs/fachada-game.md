# La fachada `Game`

`GTABridge.Game` es el punto de entrada de un mod nuevo. Su objetivo es que empezar no requiera
conocer `CWorld.Players[0]`, `CPools` ni `common.FindPlayerPed`, y que **nada de lo que viene del
juego pueda crashear por un puntero viejo**.

Es **puramente aditiva**: cada miembro devuelve un wrapper que ya existía o `null`. No cambia
ninguna firma ni la semántica de los wrappers, así que un plugin antiguo sigue funcionando igual.

> **¿Vienes de Sanny/CLEO?** La capa de comandos (`Ped`, `Car`, `Player`, `World`, `Text`...) está en
> [`comandos-gameplay.md`](comandos-gameplay.md). La fachada `Game` es para plugins que corren por
> frame; la capa de comandos es para scripts con esperas y misiones.

```csharp
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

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
| `Game.Hud` | `GameHud` | `Print`, `PrintCentered`, `Measure`, `LineHeight` (desde `OnDraw`). |
| `Game.Mouse` | `GameMouse` | `Position`, `Delta`, `IsDown`/`JustPressed`, `Visible`, `Captured`, `ResetDelta`. |
| `Game.SpawnVehicle(...)` | `CVehicle` o `null` | Crea delante del jugador con la clase correcta; no hay que tocar `CStreaming`. |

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

Implementar `GTABridge.IPlugin` es opcional y sustituye a suscribirse a mano:

| Callback | Cuándo | Equivalente |
|---|---|---|
| `OnTick()` | una vez por frame, hilo del juego | `GameTicking` |
| `OnDraw()` | una vez por frame, después del HUD | `GameEvents.Draw` |
| `Shutdown()` | al volver al frontend o cerrar (`CGame::Shutdown`); el plugin **no** se descarga | `GameEvents.ExitGame` |

`Shutdown` no es el final del plugin: el assembly no se puede descargar. La siguiente partida
lanza `GameEvents.InitGame` (partida nueva) o `GameEvents.RestartGame` (cargar), y ahí se
reconstruye lo que se haya cerrado. Un `Script` lo hace solo: reinicia `Main`. `Game.IsShuttingDown`
vuelve a `false` en esos dos eventos.

Un plugin que implementa `IPlugin` se construye **siempre inline** (se ignora `OwnThread`): el
primer tick puede llegar antes de que termine un constructor lanzado en otro hilo. Una excepción
en un callback se registra y se aísla: no detiene a los demás plugins ni al juego.

## Vehículos: `Game.SpawnVehicle`

Crear un coche a mano tiene una receta larga y con trampas: resolver el id por nombre, pedir el
modelo, esperar a que el streaming lo cargue, crear **la subclase correcta** (`CAutomobile`,
`CBike`, `CBoat`, `CHeli`, `CPlane` o `CTrain`), pintarlo con un color válido para ese modelo y
añadirlo al mundo. `Game.SpawnVehicle` hace todo eso en el hilo del juego:

```csharp
if (Game.Input.IsKeyJustPressed(Keys.F5))
{
    CVehicle car = Game.SpawnVehicle(Model.Infernus);   // 5 unidades delante del jugador
    if (car == null)
        Diagnostics.Warn("no se pudo crear el coche; mira el motivo en el log");
}
```

- Acepta un `Model` (`Model.Pcj600`, `Model.Maverick`…), el nombre del `.ide` o el id de `CModelInfo`.
- `Game.SpawnVehicle(Model.Maverick)` crea un `CAutomobile` porque el `.ide` lo declara `car`; que
  vuele lo decide el handling (`GetVehicleAppearance`). La fábrica sigue el tipo del `.ide`, que es
  lo que el juego espera para no reventar en el constructor.
- Si el jugador acaba de morir, no hay partida o el modelo aún está cargando, devuelve `null`
  (sin excepción). En el caso de carga, la petición queda hecha: vuelve a llamarlo en el
  siguiente tick.
- El vehículo queda como permanente (no se lo lleva el tráfico) y orientado hacia donde mira el
  jugador. `distance` cambia la separación; `inFrontOfPlayer: false` lo coloca en la posición del
  jugador.

## Texto en pantalla: `Game.Hud`

`Game.Hud` es `CFont` con la escala ya ajustada a la resolución. Llámalo desde un callback de
dibujo (`OnDraw`, `GameEvents.Draw` o `GameEvents.DrawAfterFade`):

```csharp
public void OnDraw()
{
    Game.Hud.Print("F5: coche", 20f, 20f);                          // coordenadas de pantalla
    Game.Hud.PrintCentered("Misión completada", 80f, 1.2f);         // escala 1.2x
    Game.Hud.Print("rojo", 20f, 60f, 1f, CRGBA.Red, eFontStyle.FONT_HEADING);
}
```

Cada llamada vuelve a fijar estilo, escala, color y sombra (los setters de `CFont` son estado
global). Fuera de partida no dibuja y devuelve `false`; nunca tumba el frame. `Measure` y
`LineHeight` sirven para colocar varias líneas sin números mágicos.

Para ver el propio log encima del juego, `LogOverlay` es un overlay **opt-in y desactivado por
defecto** con las últimas líneas de `Diagnostics` (también con `GTABRIDGE_LOG=0`):

```csharp
if (Game.Input.IsKeyJustPressed(Keys.F8))
    LogOverlay.Enabled = !LogOverlay.Enabled;

LogOverlay.Lines = 8;      // 1..40
LogOverlay.Scale = 0.7f;
```

## Ratón y modo UI: `Game.Mouse` + `UiMode`

`Game.Mouse` expone el ratón del sistema y del juego, ya muestreado una vez por frame:

```csharp
CVector2D pos = Game.Mouse.Position;          // píxeles de cliente, no unidades de mundo
CVector2D delta = Game.Mouse.Delta;           // movimiento de ESTE frame
if (Game.Mouse.JustPressed(MouseButton.Left))
    Seleccionar(pos);

bool visible = Game.Mouse.Visible;            // petición, con contador propio de ShowCursor
bool captured = Game.Mouse.Captured;          // ClipCursor a la ventana + recentrado
```

- `Position` sale de `GetCursorPos` + `ScreenToClient` sobre la ventana del juego.
- `Delta` es la diferencia de posición entre frames; `ResetDelta()` la pone a cero y llama a
  `CPad::ClearMouseHistory`, que es lo que evita el salto de cámara al entrar o salir de una UI.
- Los botones y la rueda salen del estado que el juego muestrea en `CPad::UpdateMouse`; no se
  vuelve a llamar a `GetMouseSetUp` (consumiría el movimiento del frame). Como
  `CPad::UpdateMouse` puede saltarse la copia en un frame (pads refrescándose, dispositivo
  DirectInput no adquirido), los botones se fusionan con `GetAsyncKeyState` mientras la ventana del
  juego está en primer plano; la rueda sigue viniendo del juego.
- `Visible` se re-afirma en cada frame (`ShowCursor` + `SetCursor(IDC_ARROW)`) porque VC vuelve a
  ocultar el cursor durante el juego. Además, mientras la UI manda, se enganchan
  `user32!ShowCursor`/`SetCursor` para ignorar los `FALSE` del juego y reponer la flecha; con el
  menú del juego abierto los detours dejan pasar todo.

Para menús, mapas o inventarios, envuelve el bloque con `UiMode`:

```csharp
using (GTABridge.Gameplay.UiMode.Begin())
{
    // dibuja el menú y lee Game.Mouse
}
// cursor y look restaurados; la cámara no da un salto
```

Mientras el scope vive, `CPad::UpdateMouse` sigue muestreando el ratón (para `Game.Mouse`) pero su
estado de pad se pone a cero: mover el ratón **no** gira la cámara ni dispara. Los scopes se pueden
anidar; el primero pide el cursor y el último lo devuelve. Al abrir el primero, el cursor se centra
en la ventana: ocultarlo no lo congela, así que sin eso la siguiente UI empezaría donde haya
quedado el cursor invisible. `MissionScope`, `RestartGame`, `ExitGame`, `Wasted` y `Busted` cierran
cualquier UI abierta, así que una carga o una muerte no dejan cursor fantasma ni cámara bloqueada.
Si el build no permite enganchar `CPad::UpdateMouse`, `UiMode` cae a `MouseAssociated = false` y lo
restaura al cerrar.

`UiMode.Begin()` fuera de partida (menú principal, carga, fundido de muerte) devuelve un scope
inerte: se puede usar siempre con `using` sin comprobar `Game.IsPlaying`.

> No lo usa el front-end: con `CMenuManager.MenuActive`, `Game.Mouse.Visible` no toca el cursor del
> juego. El mod dibuja su propia UI con `Text`/`Game.Hud` o el overlay D3D8.
## Configuración por plugin

`Settings.Get<T>()` busca, junto al ensamblado que declara la clase de ajustes (normalmente la
carpeta de plugins, la que contiene `MiMod.net.dll` y `GTABridge.dll`):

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
GameEvents.SetPluginEnabled("MiMod", false);   // pausa
GameEvents.SetPluginEnabled("MiMod", true);    // reanuda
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

Si una dependencia no se va a cargar (no existe, está deshabilitada con `GTABRIDGE_DISABLE` o se
omitió por su propia dependencia), el plugin **se omite con un aviso en el log** en vez de
arrancar a medias. Una dependencia siempre se construye antes que su dependiente, aunque tenga
más prioridad.

## Qué no cubre (todavía)

- **HUD del juego**: `Game.Hud` cubre dibujar texto propio con `CFont`, pero
  `CHud::SetHelpMessage` no se expone en la fachada porque el juego guarda punteros a texto y hay
  que pasarle un buffer nativo persistente (regla 10 de [`gotchas.md`](gotchas.md)).
- **Eventos**: la fachada no inventa eventos nuevos; están en `GameEvents`.
