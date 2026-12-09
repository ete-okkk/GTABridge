# UiMenu — a WinForms menu over the game

Example plugin for **`GTABridge.Gameplay.UiWindow<TForm>`**: a normal `Form` designed with the
Visual Studio designer, hosted over the game. The mod does not write a thread, a Win32 style, a
position or a queue: the SDK does.

## Files

| File | What it does |
|---|---|
| `Plugin.cs` | The plugin. Three calls to `UiWindow<MenuForm>`: the toggle key, a typed channel for the status and `Shutdown`. |
| `UI/MenuForm.cs` | The form: `SetStatus` and the button handlers. |
| `UI/MenuForm.Designer.cs` | The layout, exactly as the designer writes it. |

The form is a plain `System.Windows.Forms.Form`. Nothing to inherit, nothing to call by hand.

## Keys

- **NUM7**: opens the menu and closes it again. NumLock must be on (with NumLock off the key sends
  `Home`).
- **Jugador**: `Curar`, `+$1000`, `Buscado 0`.
- **Mundo**: `Mediodia`, `Noche`, `Soleado`, `Lluvia`.
- **Cerrar (NUM7)**: the same as the key.

The window never takes the focus, so Vice City keeps running and the buttons work without opening
the pause menu. The consequence is that **the keyboard goes to the game**: it is a mouse window. A
`TextBox` would not receive keys.

## What the helper does

| Problem | Solved by |
|---|---|
| WinForms is not safe on the game thread | the helper owns an STA thread with its own message loop |
| Losing the focus pauses the game and stops the tick | `WS_EX_NOACTIVATE`, applied by the helper |
| Screen coordinates land on the wrong monitor | anchored to the game's client area; `Margin` and `Corner` |
| The player has to stand still while the menu is open | `UiMode` + `SET_PLAYER_CONTROL` on open, restored on close |
| Death, arrest or a load leaves the cursor taken | safety close in `Tick` + `_needRestoreControl` |
| The form cannot touch the game | `RunInGame` (window to game) and `Channel<T>` (game to window) |

## Design notes

- Dark palette with an amber accent: `FlatStyle.Flat` buttons, `Segoe UI` for the labels and
  `Consolas` for the status block (fixed width, so the numbers do not jump while they change).
- The "tabs" at the top are two flat buttons that show and hide two panels. A plain `TabControl`
  paints its frame and strip with the Windows theme, and inside a dark form that leaves a light
  border with no clean fix; with two panels the whole surface is under control.
- The form is created hidden and shown by the helper already positioned, so it never flashes at a
  screen corner first.

### Why the designer does not look exactly like the game

The Windows Forms designer renders **only** what is in `MenuForm.Designer.cs`. Anything that runs
in code does not appear in the preview: the selected tab (the constructor calls `SelectPage(0)` to
colour it and to swap the two panels), `DoubleBuffered`, and every value that comes from the game
(the status line is filled by `SetStatus`). Layout, colours, fonts and the visible page are the
real ones.

Two practical notes:

- Build the project in **Debug** once (`dotnet build -c Debug`) before opening the designer: it
  resolves the referenced assemblies from `bin\Debug`, and without them it falls back to default
  fonts and styles (the `No .dll or .exe files found in bin directory` warning in the Output
  window).
- `TopMost`, `ShowInTaskbar` and `StartPosition` are set in the designer to what `UiWindow` applies
  at runtime, so the property grid does not disagree with the game.

### Selecting the overlapping pages

The two panels (`pagePlayer`, `pageWorld`) share the same rectangle and the designer ignores
`Visible`, so both are drawn on top of each other and the last one (Mundo) covers the other. That
is normal, not a bug.

- **Properties** (the grid icon at the top of the window, not the lightning bolt): every value of
  the selected control. The dropdown above it lists all the controls, including the hidden page.
- **Document Outline** (`View > Other Windows > Document Outline` in Visual Studio): the tree of
  controls, the quickest way to select `pagePlayer` / `pageWorld` and their buttons.

### Run it without the game

`examples/UiMenu.Preview` is a tiny WinExe that opens `MenuForm` on its own:

```powershell
dotnet run --project examples\UiMenu.Preview\UiMenu.Preview.csproj
```

Tabs, colours, fonts and hover work. The buttons only queue their action
(`UiWindow.RunInGame`) and nothing runs it, and the status line keeps the placeholder: the real
values come from the game when the plugin is running. In Visual Studio, open
`examples/UiMenu.Preview/Program.cs` and press **F5**.

### The designer is optional

A form is a class that adds its controls in the constructor; the Windows Forms designer only
generates that code. The whole form can be written by hand, in a single file with no `.Designer.cs`
and no `.resx`, and edited in any text editor:

```csharp
public class MenuForm : Form
{
    public MenuForm()
    {
        Text = "menu";
        ClientSize = new Size(340, 270);
        DoubleBuffered = true;

        Controls.Add(new Label
        {
            Text = "NUM7 opens and closes",
            Location = new Point(14, 14),
            AutoSize = true
        });
    }
}
```

`examples/UiMenu` keeps the split (`MenuForm.cs` + `MenuForm.Designer.cs`) because it is meant to be
opened in Visual Studio; neither shape is better for the SDK. `UiMenu.Preview` works with both.

## How the two directions are used here

```csharp
// Game thread -> window thread: one typed object, never game handles.
UiWindow<MenuForm>.Channel<MenuStatus>().Send(new MenuStatus
{
    Health = Player.Local.Health,
    Money = Game.PlayerInfo.Money,
    ...
});

// The form subscribes once, in its constructor (the handler runs on the window thread).
UiWindow<MenuForm>.Channel<MenuStatus>().Received += SetStatus;

// Window thread -> game thread: the click only queues the action.
private void money_Click(object sender, EventArgs e)
    => UiWindow<MenuForm>.RunInGame(delegate { Game.PlayerInfo.Money += 1000; });
```

The status is refreshed every 6 ticks, not every frame: a menu does not need 60 updates per second.
When the form needs a value on demand instead of a stream, `InvokeInGame` runs a function on the
game thread and returns the result:

```csharp
int money = UiWindow<MenuForm>.InvokeInGame(() => Game.PlayerInfo.Money);
```

## Build and deploy

```powershell
dotnet build examples\UiMenu\UiMenu.csproj -c Release
dotnet build examples\UiMenu\UiMenu.csproj -c Release -t:Deploy
```

`Deploy` needs `local.props` at the repo root (see `local.props.example`) or the
`GTABRIDGE_GAME_FOLDER` environment variable pointing to the plugins folder
(`<game>\GTABridge`).

Inside the repo the project references `GTABridge.csproj` so CI compiles the example against the
current code. Outside the repo, replace that `ProjectReference` with the package:

```xml
<PackageReference Include="GTABridge.VC" Version="1.*" />
```

## Limits

- Not visible over exclusive fullscreen, like `AllocConsole()`.
- Mouse window: no keyboard in the form (`WS_EX_NOACTIVATE`).
