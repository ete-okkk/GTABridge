GTABridgeDocs.page({
  id: 'guia-migracion',
  lang: 'en',
  group: 'guias',
  title: 'Sanny → GTABridge migration',
  order: 5,
  summary: 'Translate a Sanny Builder script to C#: equivalences, side-by-side examples and the pitfalls that have already cost us a crash.',
  tags: ['migration', 'sanny', 'scm', 'cleo', 'opcode', 'equivalences', 'ped', 'car', 'blip',
         'mission', 'missionscope', 'streaming', 'scriptstring', 'zonekey', 'navzonekey', 'wait',
         'model', 'gxt', 'tutorial'],
  body: `
<h1>Migrating from Sanny Builder to GTABridge</h1>
<p class="lead">You come from Sanny Builder, you know what <code>CREATE_CHAR</code> does and you want
the same result in C#. This guide translates the usual constructs, shows the same script in both
languages and gathers the pitfalls that have already cost a crash in this project.</p>

<div class="callout info">
  <span class="callout-title">There is no transpiler</span>
  GTABridge <b>does not interpret</b> <code>.scm</code> or run Sanny scripts: you rewrite the script
  with C# classes that call the same engine opcodes. The advantage is that you get a compiler,
  debugger, IntelliSense and the rest of .NET; the price is that control flow (<code>if</code>,
  <code>while</code>, <code>goto</code>) is written in C#, not with jumps.
</div>

<div class="callout tip">
  <span class="callout-title">The easy-layer reference</span>
  If you already know which command you want, <a href="#/ref-comandos">Easy commands</a> documents
  <code>Ped</code>, <code>Car</code>, <code>Player</code>, <code>World</code>, <code>Text</code>,
  <code>Hud</code>, <code>Streaming</code> and the rest of the classes, with their rules and the
  most used commands. The full list is in the <a href="#/api-index">API reference</a>.
</div>

<h2>1. The mental model shift</h2>
<p>A Sanny script is a list of lines that the engine executes and jumps with <code>GOTO</code>. In
GTABridge the equivalent is a <b>coroutine</b>: an <code>IEnumerator Main()</code> method that yields
with <code>yield return</code>. The SDK engine advances it once per frame, just like a
<code>main.scm</code> script.</p>

<table>
  <thead><tr><th>In Sanny</th><th>In GTABridge</th><th>Why</th></tr></thead>
  <tbody>
    <tr><td>Linear script with <code>wait</code></td><td><code>class MiScript : Script</code></td><td>The SDK discovers it as a normal plugin (<code>*.net.dll</code>).</td></tr>
    <tr><td><code>0001: wait 1000 ms</code></td><td><code>yield return Wait.Ms(1000);</code></td><td>The coroutine resumes when the wait is over.</td></tr>
    <tr><td><code>0002: jump @label</code> / <code>004D: jump_if_false</code></td><td><code>if</code>, <code>else</code>, <code>for</code>, <code>while</code></td><td>There are no labels or <code>GOTO</code>: the compiler structures the flow.</td></tr>
    <tr><td><code>0050: gosub @sub</code> / <code>0051: return</code></td><td>A normal method or a nested <code>IEnumerator</code></td><td>It composes with <code>yield return OtherMethod();</code>.</td></tr>
    <tr><td><code>$GLOBAL</code></td><td>A field or property of the class</td><td>Script state lives in the object, not in the SCM global table.</td></tr>
    <tr><td><code>0@</code>, <code>1@</code>, <code>var</code></td><td>C# local variables</td><td>The compiler checks types and scopes.</td></tr>
    <tr><td><code>$PLAYER_CHAR</code> / <code>$PLAYER_ACTOR</code></td><td><code>Player.Local</code> / <code>Player.Local.Ped</code></td><td>Player 0 is the protagonist of a normal game.</td></tr>
    <tr><td>Handle <code>0@</code> for a ped or car</td><td><code>Ped</code>, <code>Car</code>, <code>Blip</code>…</td><td>Structures with <code>Exists</code>, not loose integers.</td></tr>
    <tr><td><code>#MALE01</code>, <code>#INFERNUS</code></td><td><code>Model.Male01</code>, <code>Model.Infernus</code></td><td>The name resolves against the <code>.ide</code>; there are no hardcoded ids.</td></tr>
    <tr><td>Manual cleanup at the end</td><td><code>using (MissionScope.Begin(...))</code></td><td>The scope deletes or marks what was created inside, even if the script fails.</td></tr>
  </tbody>
</table>

<h2>2. Equivalence table</h2>
<p>The most used opcodes. The second column is the curated member (or the generated wrapper) that
calls the same native; if something is missing, <code>Native.Call</code> is still available.</p>

<table>
  <thead><tr><th>Sanny</th><th>GTABridge</th><th>Note</th></tr></thead>
  <tbody>
    <tr><td><code>0247: request_model</code></td><td><code>Streaming.RequestModel(model)</code></td><td>Requests; does not load. Inside a <code>Script</code>: <code>yield return Streaming.LoadModel(model);</code></td></tr>
    <tr><td><code>0248: has_model_loaded</code></td><td><code>Streaming.HasModelLoaded(model)</code> / <code>model.IsLoaded</code></td><td>You have to pump the queue; <code>LoadModel</code> does it for you.</td></tr>
    <tr><td><code>038B: load_all_models_now</code></td><td><code>Streaming.Pump()</code></td><td>Blocking. <b>Never in a loop</b>: use <code>LoadModel</code>.</td></tr>
    <tr><td><code>009A: create_char</code></td><td><code>Ped.Create(model, pos, heading)</code></td><td>The model must be loaded; otherwise it throws an exception with the missing call.</td></tr>
    <tr><td><code>00A5: create_car</code></td><td><code>Car.Create(model, pos, heading)</code></td><td>Picks the correct native subclass (car, boat, plane…).</td></tr>
    <tr><td><code>00A1: set_char_coordinates</code></td><td><code>ped.Position = pos;</code></td><td>Also <code>ped.SetPosition(pos)</code>.</td></tr>
    <tr><td><code>0173: set_char_heading</code></td><td><code>ped.SetHeading(degrees)</code></td><td>Degrees, like Sanny. The native API uses radians.</td></tr>
    <tr><td><code>01B2: give_weapon_to_char</code></td><td><code>ped.GiveWeapon(WeaponType.M4, 60)</code></td><td>The weapon model (<code>WeaponModel.M4</code>) must be loaded or the weapon is not visible.</td></tr>
    <tr><td><code>01B1: give_weapon_to_player</code></td><td><code>Player.Local.GiveWeapon(WeaponType.M4, 200)</code></td><td>Same streaming requirement to see it.</td></tr>
    <tr><td><code>0187: add_blip_for_char</code></td><td><code>Blip.AddForPed(ped, BlipColor.Yellow)</code></td><td>The blip follows the ped.</td></tr>
    <tr><td><code>0186: add_blip_for_car</code></td><td><code>Blip.AddForCar(car, ...)</code> / <code>car.AddBlip(...)</code></td><td>The blip follows the car.</td></tr>
    <tr><td><code>018A: add_blip_for_coord</code></td><td><code>Blip.AddForCoord(pos, ...)</code></td><td>A fixed point on the map, not an entity.</td></tr>
    <tr><td><code>0164: remove_blip</code></td><td><code>blip.Remove()</code></td><td>Handle <code>0</code> is valid; do not treat it as “no blip”.</td></tr>
    <tr><td><code>009B: delete_char</code> / <code>00A6: delete_car</code></td><td><code>ped.Delete()</code> / <code>car.Delete()</code></td><td>Immediate deletion. The mission alternative is <code>MarkAsNoLongerNeeded()</code>.</td></tr>
    <tr><td><code>01C2/01C3/01C4: MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED</code></td><td><code>ped.MarkAsNoLongerNeeded()</code>, <code>car.MarkAsNoLongerNeeded()</code> or <code>MissionScope.Begin(name, CleanupMode.MarkAsNoLongerNeeded)</code></td><td>Leaves the entity and lets streaming recycle it when you move away.</td></tr>
    <tr><td><code>0222: set_player_health</code></td><td><code>Ped me = Player.Local.Ped; me.Health = 200f;</code></td><td><code>Player</code>/<code>Ped</code> are structs: store the handle in a local variable before assigning a property.</td></tr>
    <tr><td><code>0109: add_score</code></td><td><code>Player.Local.AddMoney(5000);</code></td><td>Player money.</td></tr>
    <tr><td><code>010D: alter_wanted_level</code></td><td><code>Player.Local.AlterWantedLevel(3)</code> / <code>SetWantedLevel(3)</code></td><td><code>AlterWantedLevel</code> does not apply the normal decrease.</td></tr>
    <tr><td><code>00BB/00BC: print / print_now</code></td><td><code>Text.Print(GxtKey.M_PASS, 5000)</code></td><td>GXT key. The curated wrapper uses <code>PRINT</code> (0xBB); if you need the exact nuance of <code>PRINT_NOW</code>, <code>Native.Call("PRINT_NOW", ...)</code>.</td></tr>
    <tr><td><code>00BA: print_big</code></td><td><code>Text.PrintBig(GxtKey.M_PASS, TextStyle.Middle, 5000)</code></td><td>Explicit style and duration.</td></tr>
    <tr><td><code>03E5: print_help</code></td><td><code>Text.PrintHelp(GxtKey.M_PASS)</code></td><td>The game's help box.</td></tr>
    <tr><td>Arbitrary text (CLEO)</td><td><code>Text.Print("Look at the blip", 5000)</code></td><td>It is not a GXT key and does not have the 7-character limit.</td></tr>
    <tr><td><code>00C0: set_time_of_day</code></td><td><code>Clock.Set(hours, minutes)</code></td><td>Game clock, not system clock.</td></tr>
    <tr><td><code>01B5/01B6: force_weather</code></td><td><code>World.SetWeather(Weather.Sunny)</code> / <code>World.SetWeatherNow(...)</code></td><td>With transition or immediate.</td></tr>
    <tr><td><code>020C: add_explosion</code></td><td><code>World.Explosion(pos, ExplosionType.Rocket)</code></td><td>Visible explosion; do not use the damage native in an empty street.</td></tr>
    <tr><td><code>0121: is_player_in_zone</code></td><td><code>Zone.IsPlayerIn(NavZoneKey.Beach1)</code></td><td><b>NavZoneKey</b>, not <code>ZoneKey</code>: they are different tables.</td></tr>
    <tr><td>Informational zone of a position</td><td><code>Zone.At(pos)</code> / <code>Zone.NameAt(pos)</code></td><td>That is where <code>ZoneKey</code> is used (table from <code>info.zon</code>).</td></tr>
    <tr><td>Texture dictionary and sprite</td><td><code>Txd.LoadDictionary(name)</code>, <code>Txd.LoadSprite(slot, name)</code>, <code>Txd.Remove()</code></td><td>Names of 7 characters at most.</td></tr>
    <tr><td><code>0581: display_radar</code></td><td><code>Hud.SetRadarVisible(true)</code></td><td>—</td></tr>
    <tr><td>Timer / counter</td><td><code>Hud.ShowTimer(id, countdown, label)</code>, <code>Hud.ShowCounter(...)</code></td><td>They are hidden with <code>HideTimer</code>/<code>HideCounter</code>.</td></tr>
    <tr><td>Any opcode without a wrapper</td><td><code>Native.Call("NAME", args...)</code></td><td>Also <code>Native.Check</code> for conditions and <code>Native.Run</code> for outputs.</td></tr>
  </tbody>
</table>

<h2>3. The skeleton of a script</h2>
<p>Everything else is detail. A script with <code>wait</code> is a class that inherits from
<code>Script</code> and overrides <code>Main</code>:</p>
${Docs.csharp`
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Author = "your name", Version = "1.0.0", Id = "MiScript", Game = "VC")]
public sealed class MiScript : Script
{
    protected override IEnumerator Main()
    {
        // The menu has no world: wait until a game is running.
        yield return Wait.Until(() => Game.IsPlaying);

        // ... the script goes here ...
    }
}
`}
<p>The loader discovers it like any other plugin: you compile to <code>MiScript.net.dll</code> and
copy it to <code>GTABridge\\</code>. You do not have to touch <code>main.scm</code> or install
CLEO.</p>

<div class="callout tip">
  <span class="callout-title">Script or plugin?</span>
  If the mod is a sequence with waits (a mission, a tour, a timed spawn), use
  <code>Script</code>. If it is logic that runs every frame, a hook or an overlay, use
  <code>VCPlugin</code> and subscribe to <code>GameTicking</code>. You can have both in the same
  assembly.
</div>

<h2>4. The same script, side by side</h2>

<h3>4.1 Ped with weapon, blip and text</h3>
<div class="code-pair">
  <div class="code-pair-col">
    <h4>Sanny Builder</h4>
    ${Docs.text`
// Sanny Builder (VC)
thread 'DEMO'

0247: request_model #MALE01
0247: request_model #M4
038B: load_all_models_now

009A: 0@ = create_char 4 #MALE01 at 100.0 100.0 10.0
01B2: give_weapon_to_char 0@ 26 60
0187: 1@ = add_blip_for_char 0@
00BC: print_now 'M_PASS' 5000 1

0001: wait 15000 ms

0164: remove_blip 1@
009B: delete_char 0@
end_thread
`}
  </div>
  <div class="code-pair-col">
    <h4>GTABridge</h4>
    ${Docs.csharp`
[PluginInfo(Author = "your name", Version = "1.0.0",
    Id = "Demo", Game = "VC")]
public sealed class Demo : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);

        using (MissionScope.Begin("Demo"))
        {
            yield return Streaming.LoadModel(Model.Male01);
            yield return Streaming.LoadModel(WeaponModel.M4);

            Ped ped = Ped.Create(Model.Male01,
                new CVector(100f, 100f, 10f));
            ped.GiveWeapon(WeaponType.M4, 60);

            Blip blip = Blip.AddForPed(ped,
                BlipColor.Yellow);
            Text.Print(GxtKey.M_PASS, 5000);

            yield return Wait.Ms(15000);
        }
        // ped, blip and models clean themselves up.
    }
}
`}
  </div>
</div>

<ul>
  <li>Sanny's <code>038B</code> disappears: <code>Streaming.LoadModel</code> requests the model and
      pumps the queue every frame until it is loaded, with a maximum time and a clear error.</li>
  <li><code>Ped.Create</code> does not request the model for you. If it is missing, the exception
      tells you exactly which <code>LoadModel</code> to add; it is the same explicit rule as in
      Sanny.</li>
  <li>Handle <code>0@</code> becomes a <code>Ped</code>: it has <code>Exists</code>,
      <code>Position</code>, <code>Health</code> and named methods instead of loose opcodes.</li>
  <li>There are no cleanup lines: <code>MissionScope</code> registers the ped, the blip and the
      models requested inside the block and releases them on exit, even if the script fails or is
      cancelled.</li>
</ul>

<h3>4.2 Car with driver and mission cleanup</h3>
<p>The classic mission pattern: create the car, put the driver inside, add the blip and let the game
recycle the entities when the player moves away.</p>
${Docs.csharp`
using (MissionScope scope = MissionScope.Begin("Taxi",
    CleanupMode.MarkAsNoLongerNeeded))
{
    yield return Streaming.LoadModel(Model.Taxi);
    yield return Streaming.LoadModel(Model.Male01);

    Car taxi = Car.Create(Model.Taxi, Player.Local.Position, 90f);
    Ped driver = Ped.Create(Model.Male01, taxi.Position);

    taxi.WarpPedIn(driver);
    Blip blip = taxi.AddBlip(BlipColor.Yellow);

    // The mission ends when the car or the driver disappears.
    yield return Wait.Until(() => !taxi.Exists || !driver.Exists);
}
`}
<p>With <code>CleanupMode.MarkAsNoLongerNeeded</code> the car and the driver stay in the world and
the game recycles them when you move away, just like <code>MARK_CAR_AS_NO_LONGER_NEEDED</code>.
Models are always marked; blips are deleted because they have no “mark” equivalent.</p>

<h3>4.3 Player: health, money, weapon and wanted level</h3>
<table>
  <thead><tr><th>Sanny Builder</th><th>GTABridge</th></tr></thead>
  <tbody>
    <tr>
      <td>${Docs.text`
0222: set_player_health 0 200
0109: add_score 0 5000
01B1: give_weapon_to_player 0 26 200
010D: alter_wanted_level 0 3
`}</td>
      <td>${Docs.csharp`
yield return Streaming.LoadModel(WeaponModel.M4);

Player tommy = Player.Local;
tommy.Health = 200f;
tommy.AddMoney(5000);
tommy.GiveWeapon(WeaponType.M4, 200);
tommy.SetWantedLevel(3);
`}</td>
    </tr>
  </tbody>
</table>

<h2>5. Conditions, loops and variables</h2>
<p>What in Sanny is <code>00D6</code> + <code>004D</code> + labels is an
<code>if</code> in C#. A loop with <code>wait 0</code> is a <code>while</code> that yields every
iteration; <b>if it does not yield, the game freezes</b>.</p>

<table>
  <thead><tr><th>Sanny Builder</th><th>GTABridge</th></tr></thead>
  <tbody>
    <tr>
      <td>${Docs.text`
00D6: if 0
8118:   not is_char_dead 0@
004D: jump_if_false @FIN
// ...
:FIN
`}</td>
      <td>${Docs.csharp`
if (!ped.Exists)
{
    // ...
}
`}</td>
    </tr>
    <tr>
      <td>${Docs.text`
:LOOP
0001: wait 0 ms
00D6: if 0
8118:   not is_char_dead 0@
004D: jump_if_false @END
// ...
0002: jump @LOOP
:END
`}</td>
      <td>${Docs.csharp`
while (ped.Exists)
{
    // ...
    yield return null;   // wait 0: mandatory inside the loop
}
`}</td>
    </tr>
    <tr>
      <td>${Docs.text`
0050: gosub @MIFUNC
:MIFUNC
// ...
0051: return
`}</td>
      <td>${Docs.csharp`
private IEnumerator MIFunc()
{
    // ...
    yield return Wait.Frames(1);
}

// In Main:
yield return MIFunc();
`}</td>
    </tr>
  </tbody>
</table>

<p>Variables are C#'s too: a class field if it lasts the whole script, a local if it only lives in
a block. Random numbers, lists and strings are .NET's (<code>Random</code>, <code>List&lt;T&gt;</code>,
<code>string</code>); you do not need to port the SCM math commands.</p>

<div class="callout warn">
  <span class="callout-title">A long loop always yields</span>
  The runtime limits to 256 continuations per frame and throws if you chain coroutines without
  waiting, but it cannot interrupt a synchronous <code>while (true) { }</code>: that hangs the game.
  The rule is the same as in Sanny: every iteration of a game loop needs its <code>wait 0</code>.
</div>

<h2>6. The pitfalls that have already cost us a crash</h2>

<h3>6.1 Explicit streaming: request, load, create</h3>
<p>The order is Sanny's, with no magic behind it:</p>
${Docs.csharp`
Streaming.RequestModel(Model.Male01);
Streaming.Pump();                         // LOAD_ALL_MODELS_NOW
Ped ped = Ped.Create(Model.Male01, pos);
`}
<p>Inside a <code>Script</code> the short form is
<code>yield return Streaming.LoadModel(Model.Male01);</code>. <code>LoadModel</code> does not hide
streaming: it requests the model and returns a wait that pumps the queue every frame until it is in
memory. If the model does not arrive within 15 s, it throws an exception with the streaming state
instead of waiting forever.</p>

<h3>6.2 <code>ScriptString</code>: 7 characters, not a raw <code>string</code></h3>
<p>Text arguments that travel to an opcode are <code>ScriptString</code> (8 fixed bytes: 7
characters + terminator). Passing a raw <code>string</code> throws
<code>NotSupportedException</code>; an 8-character name would be truncated. The curated classes
(<code>Text</code>, <code>Txd</code>, <code>Zone</code>, <code>GxtKey</code>) wrap and validate
for you; if you call <code>Scripting.Invoke</code> by hand, wrap it yourself:</p>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR,
    actor, new ScriptString("PLAYER2"));
`}
<div class="callout warn">
  <span class="callout-title">On-screen text ≠ GXT key</span>
  <code>PRINT_NOW</code> resolves the text against <code>american.gxt</code>: if it is not a key, it
  is not shown. For free text use <code>Text.Print("...")</code>, which goes through the persistent
  native buffer of <code>CMessages</code> and does not have the 7-character limit.
</div>

<h3>6.3 <code>ZoneKey</code> is not <code>NavZoneKey</code></h3>
<p>There are two zone tables and two types:</p>
<ul>
  <li><code>ZoneKey</code> comes from <code>data/info.zon</code> and is used with
      <code>Zone.At(pos)</code> to know which informational zone you are in.</li>
  <li><code>NavZoneKey</code> comes from <code>data/navig.zon</code> and is what
      <code>IS_PLAYER_IN_ZONE</code>, <code>IS_CHAR_IN_ZONE</code>,
      <code>GET_RANDOM_CHAR_IN_ZONE</code> and the <code>SET_ZONE_*</code> accept.</li>
</ul>
<p>Passing a <code>ZoneKey</code> to a zone opcode does not return <code>false</code>: the game looks
up the label in the wrong table, gets <code>0xFFFF</code> and ends up reading an unmapped address
(<b>AV</b> at <code>0x004DD75A</code>). The type prevents the error at compile time; with the
<code>string</code> overload, the label is validated before calling the game.</p>
${Docs.csharp`
if (Zone.IsPlayerIn(NavZoneKey.Beach1))
    Text.Print("You are on the beach");

ZoneInfo info = Zone.At(Player.Local.Position);   // info.zon table
`}

<h3>6.4 The <code>Wait.Ms</code> clock when loading a save game</h3>
<p><code>Game.IsPlaying</code> becomes <code>true</code> during loading, before the world is ready.
The game's millisecond clock (<code>CTimer</code>) resets to 0 on load, so a wait anchored to the
previous value could hang for minutes. The runtime uses a monotonic clock: <code>Wait.Ms</code>,
<code>Streaming.LoadModel</code> and <code>World.GameTimeMs</code> never see time going
backwards.</p>
<p>Even so, if the script must not touch the world until there is a player, wait explicitly:</p>
${Docs.csharp`
yield return Wait.Until(() => Game.IsPlaying && Game.Player != null);
`}

<h3>6.5 Typed models, not loose strings</h3>
<p>The examples use <code>Model.Male01</code> and <code>Model.Taxi</code>. The name resolves
against the <code>.ide</code> and is cached, so a total conversion that rewrites the ids keeps
working. A <code>string</code> converts implicitly, useful when the name comes from a config file,
but in normal code use the typed catalogue:</p>
${Docs.csharp`
Ped.Create(Model.Male01, pos);        // good
Ped.Create("male01", pos);            // works, but do not use it in fixed code
Model.Find("male01");                 // resolves and throws if it does not exist
Model.TryFind(configName, out Model m);   // no exception for external data
`}

<h3>6.6 Handles: <code>Exists</code>, not comparisons with 0</h3>
<p><code>default(Ped)</code> is not “ped 0”: it is an unassigned handle. Check
<code>Exists</code>, which validates pointer and pool, and detects a recycled slot after loading a
save game.</p>
${Docs.csharp`
if (ped.Exists)
    ped.SetHealth(100f);

// Wrong: pool slot 0 can be a live ped.
if (ped.Handle != 0) { /* ... */ }
`}

<h3>6.7 Everything on the game thread</h3>
<p>Opcodes touch global engine state. <code>Script.Main</code>, <code>GameTicking</code> and
the events already run on the game thread; do not spawn a <code>Thread</code> or a
<code>Task</code> that calls the API. If you need heavy work, compute it outside and apply the
result on the next tick.</p>

<h3>6.8 Cleanup and restart</h3>
<p><code>MissionScope</code> cleans up the entities created inside it while a script is active.
When loading a save game or starting a new one, old handles stop being valid: the runtime restarts
the coroutine and calls <code>Main</code> again. Keep your own state in fields and reset it in
<code>OnRestart</code>; do not try to reuse a <code>Ped</code> from the previous game.</p>
${Docs.csharp`
protected override void OnRestart()
{
    _myPed = default(Ped);   // the previous world no longer exists
}
`}

<h2>7. What does not translate 1:1</h2>
<ul>
  <li><b>Labels and <code>GOTO</code></b>: they do not exist. Use <code>if</code>, <code>while</code>,
      methods and coroutines.</li>
  <li><b>SCM global variable table</b>: you do not need it. State lives in fields of the
      class. If you really have to read a game global, it is
      <code>CTheScripts.Globals(offset)</code>.</li>
  <li><b>Opcodes without a wrapper</b>: use <code>Native.Call</code>/<code>Native.Check</code> or the
      generated wrapper of the class (<code>Generated/Commands</code>). The full catalogue is in
      the <a href="#/api-index">API reference</a>.</li>
  <li><b>Changing the player model to a special character</b>: the model changes, but the
      animation and textures break. Use Tommy's official skins
      (<code>PLAYER2</code>…<code>PLAY12</code>) and see the
      <a href="#/recetas-personaje">character recipe</a>.</li>
  <li><b>GXT text</b>: GTABridge stores the key, not the text. Do not copy strings from
      <code>american.gxt</code>; use <code>GxtKey.*</code> or <code>Text.Print(string)</code> for
      your own text.</li>
  <li><b>CLEO and third-party <code>.cleo</code></b>: the project does not implement the CLEO ABI or
      run third-party scripts. If the mod depends on a CLEO plugin, that part has to be ported.</li>
</ul>

<h2>8. Recipe: port a script step by step</h2>
<ol>
  <li><b>Decide the type.</b> A sequence with waits? <code>Script</code>. Per-frame logic or a hook?
      <code>VCPlugin</code>.</li>
  <li><b>List the models.</b> Every <code>#MODEL</code> becomes <code>Model.X</code> (or
      <code>WeaponModel.X</code> if it is a weapon). Add a <code>yield return
      Streaming.LoadModel(...)</code> for each one before creating the entity.</li>
  <li><b>List the entities.</b> Peds, cars, objects, blips. Everything created inside the mission
      goes inside a <code>using (MissionScope.Begin(...))</code>.</li>
  <li><b>Translate conditions.</b> <code>00D6</code> + <code>004D</code> → <code>if</code>;
      <code>IS_CHAR_DEAD</code> → <code>!ped.Exists</code> or the matching wrapper.</li>
  <li><b>Translate waits.</b> <code>wait 0</code> → <code>yield return null</code>;
      <code>wait N</code> → <code>yield return Wait.Ms(N)</code>.</li>
  <li><b>Delete manual cleanup.</b> Remove <code>delete_char</code>, <code>delete_car</code>,
      <code>remove_blip</code> and <code>mark_*</code>: the scope does it. If you want the “mark”
      behaviour, choose <code>CleanupMode.MarkAsNoLongerNeeded</code>.</li>
  <li><b>Test in game.</b> Compile to <code>X.net.dll</code>, copy to
      <code>GTABridge\\</code> and watch the log. Streaming and model errors come out with the
      exact name and the missing call.</li>
</ol>

<div class="callout tip">
  <span class="callout-title">Phase closure criterion</span>
  A 30-line script that creates a ped with a weapon, a blip and a text, and cleans it up, should come
  out of this guide and the <a href="#/recetas-vehiculos">vehicle recipe</a> in under 15 minutes.
  If any of that is not clear, the documentation has a bug, not you.
</div>

<h2>9. See also</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Build, deploy and run the first plugin.</p></a>
  <a class="card" href="#/ref-scripting"><h3>Scripting and opcodes →</h3><p>Invoke, Command, ScriptString and variables.</p></a>
  <a class="card" href="#/recetas-scripting"><h3>Opcodes from C# →</h3><p>Concrete cases: explosion, weather, time.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Recipe: vehicles →</h3><p>Spawn a car with explicit streaming.</p></a>
  <a class="card" href="#/ref-mundo"><h3>World and streaming →</h3><p>Models, weather, zones and clock.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>The pitfalls that have already cost us a crash.</p></a>
</div>
`
});
