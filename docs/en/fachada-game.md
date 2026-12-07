# The `Game` facade

`GTABridge.Game` is the entry point for a new mod. Its goal is that getting started does not require
knowing `CWorld.Players[0]`, `CPools` or `common.FindPlayerPed`, and that **nothing coming from the
game can crash because of a stale pointer**.

It is **purely additive**: every member returns a wrapper that already existed or `null`. It changes
no signature or wrapper semantics, so an old plugin keeps working the same way.

> **Coming from Sanny/CLEO?** The command layer (`Ped`, `Car`, `Player`, `World`, `Text`...) is in
> [`comandos-gameplay.md`](comandos-gameplay.md). The `Game` facade is for plugins that run per
> frame; the command layer is for scripts with waits and missions.

```csharp
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "your name", Version = "1.0.0", Id = "MiMod", Game = "VC")]
public class MiMod : VCPlugin, IPlugin
{
    private readonly MiConfig _config;

    public MiMod()
    {
        // plugins folder\MiMod.json (or MiMod\plugin.json). No file: default values.
        _config = Settings.Get<MiConfig>();
    }

    public void OnTick()
    {
        if (!Game.IsPlaying)                          // menu, loading, death fade...
            return;

        if (Game.Input.IsKeyJustPressed(Keys.F5))     // once per press
            Game.Player.Money += _config.Dinero;
    }

    public void OnDraw() { }
    public void Shutdown() { }
}

public sealed class MiConfig
{
    public int Dinero = 1000;                         // default value
}
```

## What there is

| Member | Returns | Notes |
|---|---|---|
| `Game.IsPlaying` | `bool` | A save game is loaded and the player is playing. |
| `Game.Player` | `CPlayerPed` or `null` | `null` in the menu, while loading and while dead/stopped. |
| `Game.TryGetPlayer(out p)` | `bool` | Same, without an exception. |
| `Game.PlayerInfo` | `CPlayerInfo` | `CWorld::Players[0]` (money, state, skin). |
| `Game.Camera` | `CCamera` | `TheCamera`. |
| `Game.Script` | `Scripting` | Shared instance: `Game.Script[ScriptCommands.X].Call(...)`. |
| `Game.Input` | `GameInput` | `IsKeyDown` / `IsKeyJustPressed` / `IsKeyJustReleased`. |
| `Game.World` | `GameWorld` | `PlayerPosition`, `FindGroundZ`, `HasLineOfSight`, `Add`/`Remove`. |
| `Game.Radar` | `GameRadar` | `AddCoordBlip`, `AddEntityBlip`, `RemoveBlip`. |
| `Game.Hud` | `GameHud` | `Print`, `PrintCentered`, `Measure`, `LineHeight` (from `OnDraw`). |
| `Game.Mouse` | `GameMouse` | `Position`, `Delta`, `IsDown`/`JustPressed`, `Visible`, `Captured`, `ResetDelta`. |
| `Game.SpawnVehicle(...)` | `CVehicle` or `null` | Creates in front of the player with the correct class; you do not have to touch `CStreaming`. |

Shortcuts the facade adds to the existing wrappers:

```csharp
Game.Player.Vehicle        // CVehicle or null (CPed::m_pVehicle, validated)
Game.Player.Money          // CWorld::Players[0].Money
Game.Player.PlayerInfo     // CPlayerInfo of player 1
ped.IsInVehicle            // the game's raw flag
entity.IsValid             // readable address + vtable
entity.PositionOrZero      // position, or (0,0,0) if the pointer is not valid
vehicle.Driver             // CPed or null (CVehicle::m_pDriver)
vehicle.GetPassenger(i)    // CPed or null
vehicle.NumPassengers / MaxPassengers / CreatedBy / Health / PrimaryColor / SecondaryColor
```

## Why everything validates pointers

A native access violation (`0xC0000005`) is a *corrupted state exception*: in .NET
Framework 4 **`try/catch` does not catch it**, so "try it and see if it blows up" is not an option. All
accesses that leave the facade go first through `Memory.IsReadable` (which queries
`VirtualQuery`) and return `null` when the pointer cannot be trusted:

- The player's ped does not exist until the save game is loaded.
- `CPed::m_pVehicle` keeps pointing at a vehicle while the ped gets out.
- An entity may have been deleted from the world and its slot reused.

Those cases are normal, not errors, and that is why `Game.Player` and friends are `null` in them.

## Lifecycle: `IPlugin`

Implementing `GTABridge.IPlugin` is optional and replaces subscribing by hand:

| Callback | When | Equivalent |
|---|---|---|
| `OnTick()` | once per frame, game thread | `GameTicking` |
| `OnDraw()` | once per frame, after the HUD | `GameEvents.Draw` |
| `Shutdown()` | on returning to the frontend or closing (`CGame::Shutdown`); the plugin is **not** unloaded | `GameEvents.ExitGame` |

`Shutdown` is not the end of the plugin: the assembly cannot be unloaded. The next session
raises `GameEvents.InitGame` (new game) or `GameEvents.RestartGame` (load), and there
what was closed is rebuilt. A `Script` does it on its own: it restarts `Main`. `Game.IsShuttingDown`
goes back to `false` on those two events.

A plugin that implements `IPlugin` is **always** constructed inline (`OwnThread` is ignored): the
first tick can arrive before a constructor launched on another thread finishes. An exception
in a callback is logged and isolated: it does not stop the other plugins or the game.

## Vehicles: `Game.SpawnVehicle`

Creating a car by hand has a long recipe with traps: resolving the id by name, requesting the
model, waiting for streaming to load it, creating **the correct subclass** (`CAutomobile`,
`CBike`, `CBoat`, `CHeli`, `CPlane` or `CTrain`), painting it with a colour valid for that model and
adding it to the world. `Game.SpawnVehicle` does all of that on the game thread:

```csharp
if (Game.Input.IsKeyJustPressed(Keys.F5))
{
    CVehicle car = Game.SpawnVehicle(Model.Infernus);   // 5 units in front of the player
    if (car == null)
        Diagnostics.Warn("could not create the car; look for the reason in the log");
}
```

- Accepts a `Model` (`Model.Pcj600`, `Model.Maverick`...), the `.ide` name or the `CModelInfo` id.
- `Game.SpawnVehicle(Model.Maverick)` creates a `CAutomobile` because the `.ide` declares it `car`;
  whether it flies is decided by the handling (`GetVehicleAppearance`). The factory follows the `.ide` type, which is
  what the game expects in order not to blow up in the constructor.
- If the player has just died, there is no session or the model is still loading, it returns `null`
  (without an exception). In the loading case, the request has been made: call it again on the
  next tick.
- The vehicle is left as permanent (traffic does not take it) and facing where the
  player is looking. `distance` changes the separation; `inFrontOfPlayer: false` places it at the
  player's position.

## On-screen text: `Game.Hud`

`Game.Hud` is `CFont` with the scale already adjusted to the resolution. Call it from a drawing
callback (`OnDraw`, `GameEvents.Draw` or `GameEvents.DrawAfterFade`):

```csharp
public void OnDraw()
{
    Game.Hud.Print("F5: car", 20f, 20f);                          // screen coordinates
    Game.Hud.PrintCentered("Mission complete", 80f, 1.2f);        // scale 1.2x
    Game.Hud.Print("red", 20f, 60f, 1f, CRGBA.Red, eFontStyle.FONT_HEADING);
}
```

Each call sets style, scale, colour and shadow again (`CFont` setters are global
state). Outside a session it draws nothing and returns `false`; it never takes down the frame. `Measure` and
`LineHeight` are for placing several lines without magic numbers.

To see the log itself on top of the game, `LogOverlay` is an **opt-in overlay, disabled by
default** with the last lines of `Diagnostics` (also with `GTABRIDGE_LOG=0`):

```csharp
if (Game.Input.IsKeyJustPressed(Keys.F8))
    LogOverlay.Enabled = !LogOverlay.Enabled;

LogOverlay.Lines = 8;      // 1..40
LogOverlay.Scale = 0.7f;
```

## Mouse and UI mode: `Game.Mouse` + `UiMode`

`Game.Mouse` exposes both the system and the game mouse, already sampled once per frame:

```csharp
CVector2D pos = Game.Mouse.Position;          // client pixels, not world units
CVector2D delta = Game.Mouse.Delta;           // movement of THIS frame
if (Game.Mouse.JustPressed(MouseButton.Left))
    Seleccionar(pos);

bool visible = Game.Mouse.Visible;            // request, with its own ShowCursor counter
bool captured = Game.Mouse.Captured;          // ClipCursor to the window + recentring
```

- `Position` comes from `GetCursorPos` + `ScreenToClient` on the game window.
- `Delta` is the position difference between frames; `ResetDelta()` sets it to zero and calls
  `CPad::ClearMouseHistory`, which is what prevents the camera jump when entering or leaving a UI.
- The buttons and the wheel come from the state the game samples in `CPad::UpdateMouse`; it does
  not call `GetMouseSetUp` again (it would consume the frame's movement). Since
  `CPad::UpdateMouse` may skip the copy on a frame (pads refreshing, DirectInput
  device not acquired), the buttons are merged with `GetAsyncKeyState` while the game
  window is in the foreground; the wheel still comes from the game.
- `Visible` is re-asserted every frame (`ShowCursor` + `SetCursor(IDC_ARROW)`) because VC hides
  the cursor again during the game. In addition, while the UI is in charge,
  `user32!ShowCursor`/`SetCursor` are hooked to ignore the game's `FALSE` and put the arrow back; with the
  game menu open the detours let everything through.

For menus, maps or inventories, wrap the block with `UiMode`:

```csharp
using (GTABridge.Gameplay.UiMode.Begin())
{
    // draw the menu and read Game.Mouse
}
// cursor and look restored; the camera does not jump
```

While the scope lives, `CPad::UpdateMouse` keeps sampling the mouse (for `Game.Mouse`) but its
pad state is zeroed: moving the mouse does **not** turn the camera or fire. Scopes can be
nested; the first asks for the cursor and the last gives it back. When the first one opens, the cursor is centred
in the window: hiding it does not freeze it, so without that the next UI would start where the
invisible cursor happened to be. `MissionScope`, `RestartGame`, `ExitGame`, `Wasted` and `Busted` close
any open UI, so a load or a death leaves no ghost cursor or stuck camera.
If the build does not allow hooking `CPad::UpdateMouse`, `UiMode` falls back to `MouseAssociated = false` and
restores it on close.

`UiMode.Begin()` outside a session (main menu, loading, death fade) returns an inert
scope: it can always be used with `using` without checking `Game.IsPlaying`.

> The front-end does not use it: with `CMenuManager.MenuActive`, `Game.Mouse.Visible` does not touch the game
> cursor. The mod draws its own UI with `Text`/`Game.Hud` or the D3D8 overlay.
## Per-plugin configuration

`Settings.Get<T>()` looks, next to the assembly that declares the settings class (normally the
plugins folder, the one containing `MiMod.net.dll` and `GTABridge.dll`), for:

1. `<Id>.json` — the id is the name of the assembly where the settings class is declared, without
   `.net` (`MiMod.net.dll` → `MiMod.json`).
2. `<Id>/plugin.json`.

Missing keys keep the field or property's default value. The file accepts
`//` and `/* */` comments. A malformed file **does not prevent startup**: it is reported in the log and the
default values are used. An unknown key is also reported (usually a typo).

`Settings.Reload<T>(config)` reads the file again onto the object you already have, without restarting the
game: it only changes the keys present in the JSON (a deleted key keeps the last value) and
returns `false` if the file is missing or invalid, leaving the object intact. Call it from
`OnTick` (or after a key), never from a `FileSystemWatcher` on another thread:

```csharp
if (Game.Input.IsKeyJustPressed(Keys.F9))
    Settings.Reload(_config);
```

## Diagnostics and coexistence

Every log line and every breadcrumb comes prefixed with `[Id]` of the plugin that wrote it (the
`Id` from `PluginInfo`, or the class name if it is not declared). Nothing to do: the SDK sets
the context when constructing the plugin, in `OnTick`/`OnDraw`/`Shutdown` and around each subscriber of
`GameEvents`, so a log with several mods says who wrote each line.

For a warning that may repeat every frame, `Diagnostics.Once` writes the first time and counts the
rest, without filling the log. The counter is queried with `OnceCount` and appears in the crash's
`context.txt` as "Suppressed repeats":

```csharp
Diagnostics.Once("MiMod: no car", LogLevel.Warn, "there is no car to follow");
...
int times = Diagnostics.OnceCount("MiMod: no car");   // 1 = written once
Diagnostics.ResetOnce("MiMod: no car");               // allows it to be written again
```

`GameEvents.SetPluginEnabled` turns a plugin off **for real** at runtime: its `OnTick`/`OnDraw`/`Shutdown`
callbacks and its event handlers are skipped, without unloading it or losing its state. It accepts the
`Id`, the class name or the full name, case-insensitively:

```csharp
GameEvents.SetPluginEnabled("MiMod", false);   // pause
GameEvents.SetPluginEnabled("MiMod", true);    // resume
```

Disabling a name that is not installed is not an error: a mod can turn off an optional plugin
without checking beforehand whether it is loaded.

## Declared keys

`[PluginInfo(Hotkeys = "F5,F7")]` declares the keys the plugin handles. It is documentation and
diagnostics: on startup the SDK writes which keys each one declares and **warns if two plugins declare
the same one**. It registers or intercepts nothing; each plugin still checks its own keys:

```csharp
[PluginInfo(Author = "me", Version = "1.0", Hotkeys = "F5,F7")]
public class MiMod : VCPlugin { ... }
```

## Dependency load order

```csharp
[PluginOptions(Priority = 100)]                 // lowest first; tie = discovery order
[PluginOptions(DependsOn = "OtroMod, Tercero")]  // Id or class name
```

If a dependency is not going to load (it does not exist, it is disabled with `GTABRIDGE_DISABLE` or it was
skipped because of its own dependency), the plugin **is skipped with a warning in the log** instead of
starting half-way. A dependency is always constructed before its dependent, even if it has
higher priority.

## What it does not cover (yet)

- **Game HUD**: `Game.Hud` covers drawing your own text with `CFont`, but
  `CHud::SetHelpMessage` is not exposed in the facade because the game stores pointers to text and you
  have to pass it a persistent native buffer (rule 10 of [`gotchas.md`](gotchas.md)).
- **Events**: the facade does not invent new events; they are in `GameEvents`.
