# PluginModular — modular plugin example

Example plugin that demonstrates three things a real mod eventually needs:

1. **Several `.cs` files in a single plugin.** `PluginModular.csproj` is SDK-style: it compiles
   every `.cs` in the folder and its subfolders into a single `PluginModular.net.dll`. You do not
   have to touch the `.csproj` when adding files.
2. **A third-party NuGet dependency.** `Newtonsoft.Json` is used in `Logica/Contador.cs` to
   save a counter in `PluginModular.json`. `Deploy` copies `Newtonsoft.Json.dll` next to the
   plugin.
3. **Its own menu with `UiMode`.** `UI/Menu.cs` draws the menu with the HUD and handles it with the
   mouse without the camera turning or the player firing.

## Files

| File | What it does |
|---|---|
| `Plugin.cs` | Entry point (`Script`): waits for a game session and advances the menu every frame. |
| `Logica/Contador.cs` | Persistence with `Newtonsoft.Json`; lives in the plugin folder. |
| `UI/Menu.cs` | Menu drawn with `Hud.DrawRect`/`Game.Hud` and `UiMode` + `Game.Mouse`. |

## Keys

- **B**: opens or closes the menu.
- **Left click** on an option: runs it (money, heal, create an Infernus, close).

## Build and deploy

Copy `local.props.example` to `local.props` and point it at the game's **plugins** folder (not the
root):

```powershell
dotnet build -t:Deploy
```

The package's `Deploy` copies **everything** the project outputs: `PluginModular.net.dll`,
`GTABridge.dll`, EasyHook, the `System.*.dll` files and `Newtonsoft.Json.dll`. It also leaves
`GTABridgeLoader.asi` next to `gta-vc.exe` if it finds the executable.

In the log (`<juego>\GTABridge\logs\`) `PluginModular` should appear loaded and, when you press
**B**, `PluginModular: menu abierto`.

> **Inside the repo**, this folder's `Directory.Build.targets` exists so that the package's
> `Deploy` target takes precedence (the repo's one copies only the plugin and `GTABridge.dll`, and
> would leave `Newtonsoft.Json.dll` out). If you copy this example outside the repo, that file does
> no harm: you can delete it.

## The third-party dependency

```xml
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
```

- It must be compatible with **.NET Framework 4.8** (`net48` or `netstandard2.0`). A
  `net6.0`/`net8.0` package will not do.
- The project is **x86**, like the game. A native library must be 32-bit.
- When deploying, the CLR resolves `Newtonsoft.Json.dll` from the plugin folder. There is nothing
  to register.
- Do not name a dependency `Algo.net.dll`: the loader would treat it as a plugin assembly too (it
  does not break, but it is confusing).

## What about a WinForms window?

This example uses the UI **inside** the game (the tested path: HUD + `UiMode` + `Game.Mouse`). A
real WinForms window is also possible, but it needs two things:

1. **Its own STA thread** with `Application.Run`; do not create it on the game thread.
2. **Marshal to the game thread**: the buttons cannot call the native API directly. They queue the
   action and the plugin's `OnTick`/`Main` runs it.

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

A real window steals focus from the game (`Game.Input` stops seeing the keys) and in fullscreen the
D3D8 device may cover it: in practice it works in **windowed mode**, `TopMost`, and considering
`ShowWithoutActivation`. For UI *inside* the game, stick with `UiMode` + HUD or the D3D8 overlay;
that is what is validated in a game session.

## More

- [`docs/comandos-gameplay.md`](../../docs/comandos-gameplay.md): the easy command layer.
- [`docs/fachada-game.md`](../../docs/fachada-game.md): the `Game` facade.
- [`docs/herramientas.md`](../../docs/herramientas.md): tests, smoke and internal generators.
