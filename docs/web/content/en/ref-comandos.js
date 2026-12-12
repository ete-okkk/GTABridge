GTABridgeDocs.page({
  id: 'ref-comandos',
  lang: 'en',
  group: 'referencia',
  title: 'Easy commands (Char, Car, Game...)',
  order: 9,
  summary: 'The Sanny/CLEO-style layer of GTABridge.Gameplay: Ped, Car, Player, World, Text, Hud, Streaming and the rest, with their rules and the most used commands.',
  tags: ['gameplay', 'commands', 'sanny', 'cleo', 'char', 'ped', 'car', 'player', 'game', 'world',
         'text', 'hud', 'streaming', 'missionscope', 'wait', 'reference', 'wrapper'],
  body: `
<h1>Easy commands (Char, Car, Game...)</h1>
<p class="lead">You come from Sanny Builder or CLEO Redux and want the same result without touching
pointers: <code>GTABridge.Gameplay</code> translates the Vice City opcodes into C# classes with safe
handles, enums, <code>Wait</code> and automatic cleanup.</p>

<div class="callout info">
  <span class="callout-title">Coverage</span>
  <b>828</b> commands with a class, <b>810</b> with a wrapper (<b>637</b> generated + <b>173</b> curated),
  <b>90</b> marked <code>Verified</code> with an in-game log and <b>18</b> excluded with a reason. The
  <b>637</b> generated wrappers have their own description (a three or four sentence summary, parameters
  and return value) in IntelliSense and in the <a href="#/api-index">API reference</a>. The full catalogue
  is in <code>docs/comandos-vc.md</code>; the long guide, in
  <a href="https://github.com/ete-okkk/GTABridge/blob/master/docs/comandos-gameplay.md"
     target="_blank" rel="noopener">docs/comandos-gameplay.md</a>.
</div>

<h2>The model: a script is a coroutine</h2>
${Docs.csharp`
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Id = "MyMission", Author = "your name", Version = "1.0.0", Game = "VC")]
public sealed class MyMission : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);   // menu, loading, death...
        yield return Streaming.LoadModel(Model.Male01);  // requests and waits
        yield return Streaming.LoadModel(WeaponModel.M4);

        using (MissionScope.Begin("MyMission"))
        {
            Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
            actor.GiveWeapon(WeaponType.M4, 500);
            Blip.AddForPed(actor, BlipColor.Yellow);

            yield return Wait.Ms(15000);
            Text.Print("End of the scene", 3000);
        }   // deletes the ped and the blip, even if something fails
    }
}
`}

<h2>The rules that apply to everything</h2>
<ol>
  <li><b>Game thread.</b> <code>Main</code>, <code>OnTick</code> and the events run there. If
  you open a thread of your own (socket, watcher, WinForms), queue the action and run it on the tick.</li>
  <li><b>The model is requested first.</b> <code>Ped.Create</code>, <code>Car.Create</code> and
  <code>MapObject.Create</code> do not request streaming: use
  <code>yield return Streaming.LoadModel(model)</code>. If it is missing, they throw
  <code>GameplayException.ModelNotLoaded</code>. Weapons are another model
  (<code>WeaponModel.M4</code>, <code>WeaponModel.Colt45</code>, etc.): load it before
  <code>GiveWeapon</code> or the wrapper also throws instead of requesting it on its own.</li>
  <li><b>Degrees, not radians.</b> <code>SetHeading(90)</code>, <code>Create(..., heading)</code> and
  <code>GetHeading()</code> use Sanny's convention.</li>
  <li><b>A handle can die.</b> Check <code>Exists</code>; <code>Delete()</code> is
  immediate, <code>MarkAsNoLongerNeeded()</code> lets streaming recycle it.</li>
  <li><b><code>MissionScope</code></b> deletes or marks what was created inside it, and closes <code>UiMode</code>
  on load or exit.</li>
  <li><b><code>Native</code></b> is the hatch: <code>Native.Call</code>,
  <code>Native.Check</code> and <code>Native.Run</code> for whatever has no wrapper.</li>
</ol>

<h2>Class map</h2>
<table>
  <thead><tr><th>Sanny</th><th>C#</th><th>How to get it</th><th>What for</th></tr></thead>
  <tbody>
    <tr><td><code>Char</code></td><td><code>Ped</code></td><td><code>Ped.Create</code>, <code>Player.Local.Ped</code>, <code>Car.Driver</code></td><td>Characters, tasks, health, weapons, animations.</td></tr>
    <tr><td><code>Car</code></td><td><code>Car</code></td><td><code>Car.Create</code>, <code>Game.SpawnVehicle</code></td><td>Vehicles, driving, paint, damage.</td></tr>
    <tr><td><code>Player</code></td><td><code>Player</code></td><td><code>Player.Local</code></td><td>Money, health, wanted level, weapons, position.</td></tr>
    <tr><td><code>World</code></td><td><code>World</code></td><td>static</td><td>Weather, density, ground, explosions, cleanup.</td></tr>
    <tr><td><code>Text</code></td><td><code>Text</code></td><td>static</td><td>GXT messages or free text.</td></tr>
    <tr><td><code>Hud</code></td><td><code>Hud</code></td><td>static</td><td>Radar, timers, counters, rectangles and sprites.</td></tr>
    <tr><td><code>Streaming</code></td><td><code>Streaming</code></td><td>static</td><td>Request, wait for and release models, IFP and TXD.</td></tr>
    <tr><td><code>Camera</code></td><td><code>Camera</code></td><td>static</td><td>Fades, looks, fixed cameras.</td></tr>
    <tr><td><code>Blip</code></td><td><code>Blip</code></td><td><code>Blip.AddFor...</code></td><td>Radar markers.</td></tr>
    <tr><td><code>Object</code></td><td><code>MapObject</code></td><td><code>MapObject.Create</code></td><td>Map objects, physics and rotation.</td></tr>
    <tr><td><code>Game</code></td><td><code>GameRules</code></td><td>static</td><td>Global rules: wanted level, traffic, versions.</td></tr>
    <tr><td><code>Stat</code></td><td><code>Stats</code></td><td>static</td><td>Save game stats and progress.</td></tr>
    <tr><td><code>Cutscene</code></td><td><code>Cutscene</code></td><td>static</td><td>Load and start cutscenes.</td></tr>
  </tbody>
</table>

<h2>Ped (Char)</h2>
<p><code>Ped</code> is any character: the player, a pedestrian, a cop or a mission actor.
It is created with <code>Ped.Create</code> after requesting its model, or obtained from
<code>Player.Local.Ped</code>, from <code>Car.Driver</code> or with <code>Ped.FromHandle</code>. The
handle belongs to the ped pool and can die if the game recycles it, so check
<code>Exists</code> before a batch of calls. The class covers AI tasks, health and armour,
weapons, animations, relationships and area or state conditions.</p>
${Docs.csharp`
yield return Streaming.LoadModel(Model.Male01);
yield return Streaming.LoadModel(WeaponModel.M4);
Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
actor.GiveWeapon(WeaponType.M4, 300);      // the weapon model is already loaded
actor.SetObjGotoCoordOnFoot(x, y);         // task: returns immediately
if (!actor.Exists) { /* the game recycled it */ }
`}
<div class="callout warn">
  <span class="callout-title">Armour, not Armor; Exists, not null</span>
  <code>Ped</code> is a struct: to know whether it is still alive use <code>Exists</code>, do not compare
  it with <code>null</code>. The facade uses the British spelling <code>Health</code> and
  <code>Armour</code>; the Sanny commands keep <code>SetHealth</code>,
  <code>AddArmor</code>… but the property is <code>Armour</code>: <code>ped.Armor</code> does not
  exist.
</div>
<p>The most used commands: <code>Create</code>, <code>CreateInsideCar</code>,
<code>SetCoordinates</code>, <code>SetHealth</code>/<code>GetHealth</code>,
<code>AddArmor</code>/<code>GetArmor</code>, <code>SetIdle</code>,
<code>SetObjGotoCoordOnFoot</code>, <code>SetObjEnterCarAsDriver</code>,
<code>SetObjLeaveCar</code>, <code>SetObjKillCharOnFoot</code>,
<code>SetObjFleePlayerOnFootAlways</code>, <code>TurnToFaceCoord</code>,
<code>WarpFromCarToCoord</code>, <code>StoreCarIsIn</code>, <code>IsInZone</code>,
<code>IsSittingInCar</code>, <code>GetOffsetInWorldCoords</code>.</p>
<div class="callout warn">
  <span class="callout-title">ZoneKey is not NavZoneKey</span>
  <code>Ped.IsInZone</code> takes <code>NavZoneKey</code> (<code>navig.zon</code>). A
  <code>ZoneKey</code> (<code>info.zon</code>) in a zone opcode causes an AV at
  <code>0x004DD75A</code>.
</div>

<h2>Car</h2>
<p><code>Car</code> is a vehicle: car, bike, boat, helicopter, plane, tank or RC.
<code>Car.Create</code> picks the right native subclass according to the <code>.ide</code>; do not imitate
<code>CREATE_CAR</code> with <code>CAutomobile</code> or the game blows up. The handle is from the vehicle
pool and can die if it explodes or streaming recycles it. Here you have position and heading, health and
damage, paint, driving tasks, occupants, doors, siren and model variants.</p>
${Docs.csharp`
yield return Streaming.LoadModel(Model.Infernus);
Car car = Car.Create(Model.Infernus, Player.Local.Position, 90f);
car.SetColors(1, 1);
car.GotoCoordinates(new CVector(200f, 300f, 10f));
`}
<p><code>Car.Create</code> picks the right native subclass (car, boat, plane, heli, bike,
tank). Do not imitate <code>CREATE_CAR</code> with <code>CAutomobile</code>. Key commands:
<code>SetCoordinates</code>/<code>GetCoordinates</code>, <code>SetHealth</code>/<code>GetHealth</code>,
<code>ChangeColor</code>/<code>GetColors</code>, <code>GotoCoordinates</code>,
<code>SetTempAction</code>, <code>SetRamCar</code>, <code>FreezePosition</code>,
<code>SetCanBurstTires</code>/<code>BurstTire</code>, <code>SwitchSiren</code>,
<code>GetDriver</code>, <code>GetNumberOfPassengers</code>.</p>

<h2>Player</h2>
<p><code>Player</code> is player 0 (<code>Player.Local</code>) or player 1 (<code>Player.From(1)</code>).
Most methods check <code>Game.IsPlaying</code> and do nothing in the menu or during
death, so you can call them from <code>OnTick</code> without checking the state every frame.
It covers money, health, armour, wanted level, weapons, position, current vehicle and the states the HUD
shows for the player. For operations that have no player version, convert it with
<code>Player.Ped</code>.</p>
${Docs.csharp`
Player.Local.AddMoney(5000);
Player.Local.SetWantedLevel(3);
Player.Local.GiveWeapon(WeaponType.M4, 200);
Player.Local.SetPosition(new CVector(198f, -881f, 9f));
`}
<p><code>Player</code> and <code>Ped</code> are <b>structs</b>: <code>Player.Local.Health = 200f</code>
does not compile (CS1612) because <code>Local</code> is a property. Save the handle in a local
variable and assign there: <code>Ped me = Player.Local.Ped; me.Health = 200f;</code>. Method calls
(<code>AddMoney</code>, <code>SetWantedLevel</code>, <code>SetPosition</code>) do work
on the temporary.</p>
<p>Curated methods: <code>Health</code>, <code>Armour</code>, <code>Money</code>,
<code>WantedLevel</code>, <code>AddMoney</code>, <code>GiveWeapon</code>, <code>SetAmmo</code>,
<code>SetControl</code>, <code>SetInvincible</code>, <code>WarpIntoCar</code>... The opcodes:
<code>AlterWantedLevel</code>, <code>StoreWantedLevel</code>, <code>GetChar</code>,
<code>StoreCarIsIn</code>, <code>IsInAnyCar</code>, <code>SetDrunkenness</code>,
<code>MakeFireProof</code>, <code>SetFreeHealthCare</code>.</p>

<h2>World, Text and Hud</h2>
<p><code>World</code> gathers the global changes that do not belong to an entity: weather, time,
traffic density, ground height, explosions, fires and area cleanup. <code>Text</code> is
the game's message system and accepts both 7-character GXT keys and free text; the latter goes through
a persistent native buffer, so the game never keeps a pointer to a temporary
<code>string</code>. <code>Hud</code> is the rest of the interface: radar, timers,
counters, help, rectangles, sprites, widescreen and blinking. All three are static and are called
by type, without creating anything.</p>
${Docs.csharp`
World.SetWeather(Weather.Sunny);
World.Explosion(pos, ExplosionType.Rocket);
Text.Print("Watch the blip", 5000);         // free text
Text.Print(GxtKey.M_PASS, 5000);            // GXT key
Hud.SetRadarVisible(false);
Hud.ShowTimer(1, true);
Hud.DrawRect(20f, 20f, 200f, 40f, 0, 0, 0, 170);
`}
<p><code>Text.Print(string)</code> uses a persistent native buffer: the game never keeps a
pointer to a temporary <code>string</code>. <code>Hud</code> has radar, timers,
counters, rectangles, sprites, widescreen and blinking.</p>

<h2>Streaming: request, wait, create</h2>
<p>Streaming is not automatic in this layer: you request the model, wait and create.
<code>Streaming.LoadModel</code> returns a <code>Wait</code> that composes with
<code>yield return</code>, so the script pauses without blocking the game. If you create an
entity without requesting its model first, <code>Ped.Create</code>, <code>Car.Create</code> or
<code>MapObject.Create</code> throw <code>GameplayException.ModelNotLoaded</code>. Besides
models, this also loads collisions, interiors, IFP animations and special cutscene models;
release with <code>MarkModelAsNoLongerNeeded</code> or let the <code>MissionScope</code> do it.</p>
${Docs.csharp`
yield return Streaming.LoadModel(Model.Infernus);   // requests, pumps and waits
var car = Car.Create(Model.Infernus, pos, 90f);
// ...
Streaming.MarkModelAsNoLongerNeeded(Model.Infernus);
`}
<p>There is no implicit loading: <code>Streaming.LoadModel</code> returns a <code>Wait</code>.
<code>Streaming.Pump</code> exists, but it is blocking: do not use it every frame.</p>

<h2>A mouse menu: UiMode</h2>
<p><code>UiMode</code> is a scope that releases the cursor, blocks the camera and shooting and lets your
menu receive clicks without the player moving. It is nestable, closes on its own with
<code>MissionScope</code>, loading, death or Busted, and outside gameplay returns an inert scope, so
you can always use it with <code>using</code>. To read the clicks, combine
<code>Game.Mouse</code> with your own drawing in <code>GameEvents.DrawHud</code>.</p>
${Docs.csharp`
using (UiMode.Begin())   // cursor visible, camera and shooting blocked
{
    if (Game.Mouse.JustPressed(MouseButton.Left))
        Select(Game.Mouse.Position);
}
// cursor and look restored, no camera jump
`}
<p><code>UiMode</code> is nestable and closes on its own with <code>MissionScope</code>, loading, death or
Busted. Outside gameplay it returns an inert scope, so you can always use it with
<code>using</code>.</p>

<h2>An external window: UiWindow</h2>
<p>If you prefer a real window designed in Visual Studio (menus, maps, inventories) instead of drawing
inside the game, <code>UiWindow&lt;TForm&gt;</code> hosts a normal <code>Form</code> over the game: its own
STA thread, <code>WS_EX_NOACTIVATE</code> so a click never takes the focus from the game, the position
anchored to the game's client area, <code>UiMode</code> and the player control while it is open, and the
restore on death, arrest, load or back to the frontend. The mod only writes the form and three calls.</p>
<p>The designer is optional: a <code>Form</code> is a class that adds its controls in the constructor,
so the form can also be written by hand in a single file, with no <code>.Designer.cs</code>, in any
editor. <code>examples/UiMenu.Preview</code> opens it outside the game to test tabs and clicks without
loading a save.</p>
${Docs.csharp`
public void OnTick()
{
    UiWindow<VCMenu>.Tick(Keys.NumPad7);          // opens and closes it

    if (UiWindow<VCMenu>.IsOpen)
    {
        int money = Game.PlayerInfo.Money;        // read on the game thread...
        UiWindow<VCMenu>.Post(f => f.SetMoney(money));   // ...paint it on the window thread
    }
}

// inside the form: window -> game, queued to the game thread
private void heal_Click(object sender, EventArgs e)
    => UiWindow<VCMenu>.RunInGame(delegate { Player.Local.SetInvincible(true); });
`}
<p><code>ClickThrough = true</code> turns it into a HUD: every click goes to the game and the player keeps
the control. Not visible over exclusive fullscreen, exactly like the console. A complete example
(the form designed in Visual Studio plus the three-call plugin) is in <code>examples/UiMenu/</code>.</p>

<p>A top-level form cannot take <code>BackColor = Color.Transparent</code>; the transparent background
is a <code>TransparencyKey</code> equal to the form's <code>BackColor</code> (the GTABridge Designer
sets it with <b>Window &gt; Transparent background</b> and draws the checkerboard on the canvas).
<code>UiWindow&lt;TForm&gt;.BackgroundOpacity</code> (0 by default) then puts a translucent, click-through
window of <code>BackgroundColor</code> behind the form, so the game shows through the background
dimmed while the controls stay opaque; the form's own <code>Opacity</code> fades everything,
controls included.</p>

<h2>Status: Generated, Ported, Verified</h2>
<ul>
  <li><b>Generated</b>: wrapper from the generator; signature and opcode, may not have been tested in game.</li>
  <li><b>Ported</b>: covered by a curated member reviewed by hand.</li>
  <li><b>Verified</b>: exercised <b>in game</b> with a log in
  <code>tools/CommandGen/spec/verified.json</code>.</li>
</ul>
<p>"It compiles" does not count. If you use a new <code>Generated</code> one, test it in game and add the
evidence.</p>

<div class="callout tip">
  <span class="callout-title">Keep going</span>
  <a href="#/guia-migracion">Migration from Sanny</a> (side-by-side equivalences),
  <a href="#/ref-scripting">Scripting and opcodes</a> (<code>Native</code>) and
  <a href="#/api-index">API reference</a> (exact signature of each wrapper).
</div>
`
});
