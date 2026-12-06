# PluginModular — ejemplo de plugin modular

Plugin de ejemplo que demuestra tres cosas que un mod real acaba necesitando:

1. **Varios `.cs` en un solo plugin.** `PluginModular.csproj` es SDK-style: compila todos los
   `.cs` de la carpeta y subcarpetas en un único `PluginModular.net.dll`. No hay que tocar el
   `.csproj` al añadir archivos.
2. **Una dependencia NuGet de terceros.** `Newtonsoft.Json` se usa en `Logica/Contador.cs` para
   guardar un contador en `PluginModular.json`. `Deploy` copia `Newtonsoft.Json.dll` junto al
   plugin.
3. **Un menú propio con `UiMode`.** `UI/Menu.cs` dibuja el menú con el HUD y lo maneja con el ratón
   sin que la cámara gire ni el jugador dispare.

## Archivos

| Archivo | Qué hace |
|---|---|
| `Plugin.cs` | Entrada (`Script`): espera a que haya partida y avanza el menú cada frame. |
| `Logica/Contador.cs` | Persistencia con `Newtonsoft.Json`; vive en la carpeta del plugin. |
| `UI/Menu.cs` | Menú dibujado con `Hud.DrawRect`/`Game.Hud` y `UiMode` + `Game.Mouse`. |

## Teclas

- **B**: abre o cierra el menú.
- **Clic izquierdo** en una opción: ejecutarla (dinero, curar, crear un Infernus, cerrar).

## Compilar y desplegar

Copia `local.props.example` a `local.props` y pon la carpeta de **plugins** del juego (no la raíz):

```powershell
dotnet build -t:Deploy
```

El `Deploy` del paquete copia **todo** el output del proyecto: `PluginModular.net.dll`,
`GTABridge.dll`, EasyHook, los `System.*.dll` y `Newtonsoft.Json.dll`. También deja
`GTABridgeLoader.asi` junto a `gta-vc.exe` si encuentra el ejecutable.

En el log (`<juego>\GTABridge\logs\`) debe aparecer `PluginModular` cargado y, al pulsar **B**,
`PluginModular: menu abierto`.

> **Dentro del repo**, el `Directory.Build.targets` de esta carpeta existe para que mande el target
> `Deploy` del paquete (el del repo copia solo el plugin y `GTABridge.dll`, y se dejaría
> `Newtonsoft.Json.dll`). Si copias este ejemplo fuera del repo, ese archivo no estorba: puedes
> borrarlo.

## La dependencia de terceros

```xml
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
```

- Tiene que ser compatible con **.NET Framework 4.8** (`net48` o `netstandard2.0`). Un paquete
  `net6.0`/`net8.0` no vale.
- El proyecto es **x86**, como el juego. Una librería nativa debe ser de 32 bits.
- Al desplegar, el CLR resuelve `Newtonsoft.Json.dll` desde la carpeta del plugin. No hay que
  registrar nada.
- No llames a una dependencia `Algo.net.dll`: el loader la trataría también como assembly de plugin
  (no rompe, pero es confuso).

## ¿Y una ventana WinForms?

Este ejemplo usa la UI **dentro** del juego (la ruta probada: HUD + `UiMode` + `Game.Mouse`). Una
ventana WinForms real también es posible, pero necesita dos cosas:

1. **Hilo STA propio** con `Application.Run`; no la crees en el hilo del juego.
2. **Marshalear al hilo del juego**: los botones no pueden llamar a la API nativa directamente.
   Encolan la acción y la ejecuta el `OnTick`/`Main` del plugin.

```csharp
private readonly ConcurrentQueue<Action> _pendiente = new ConcurrentQueue<Action>();

public void OnTick()
{
    Action accion;
    while (_pendiente.TryDequeue(out accion))
        accion();
}

private void BotonDinero_Click(object sender, EventArgs e)
{
    _pendiente.Enqueue(() => { if (Game.IsPlaying) Player.Local.AddMoney(1000); });
}

private void AbrirVentana()
{
    var hilo = new Thread(() =>
    {
        var formulario = new MiFormulario(_pendiente);
        Application.Run(formulario);
    });
    hilo.SetApartmentState(ApartmentState.STA);
    hilo.IsBackground = true;
    hilo.Start();
}
```

Una ventana real roba el foco al juego (el `Game.Input` deja de ver las teclas) y en pantalla
completa el dispositivo D3D8 puede taparla: en la práctica va en **modo ventana**, `TopMost` y
valorando `ShowWithoutActivation`. Para UI *dentro* del juego, quédate con `UiMode` + HUD u overlay
D3D8; es lo que está validado en partida.

## Más

- [`docs/comandos-gameplay.md`](../../docs/comandos-gameplay.md): la capa de comandos fácil.
- [`docs/fachada-game.md`](../../docs/fachada-game.md): la fachada `Game`.
- [`docs/herramientas.md`](../../docs/herramientas.md): tests, smoke y generadores internos.
