GTABridgeDocs.page({
  id: 'tutorial-plugin',
  lang: 'en',
  group: 'empezar',
  title: 'Your first plugin (tutorial)',
  order: 4,
  summary: 'Step-by-step tutorial: from an empty project to a plugin that reads the game and draws.',
  tags: ['tutorial', 'first plugin', 'step by step', 'beginner', 'hello world', 'project', 'missionscope'],
  body: `
<h1>Your first plugin (tutorial)</h1>
<p class="lead">We are going to build, step by step, a plugin that reacts to a key, shows status on
screen and, in a second step, a 30-line script that creates a ped with a weapon, a blip and a text and
cleans it up on its own.</p>

<div class="callout info">
  <span class="callout-title">Requirements</span>
  .NET SDK 6+ and the game deployed with the SDK runtime (see <a href="#/quickstart">Quickstart</a>).
  The game must start showing <code>hooks: N</code> with N &gt; 0.
</div>

<h2>Step 1 — Create the project</h2>
<p>The fastest way is the official template. It generates a <code>net48</code>/<code>x86</code> project
with <code>MiPlugin.net.dll</code> output and deployment already configured:</p>
${Docs.bash`
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiPlugin --Author "your name"
cd MiPlugin
Copy-Item local.props.example local.props   # edit the game's GTABridge folder
`}
<p>From a clone of the SDK you can use the local packages in <code>artifacts\</code> with
<code>.\pack.ps1</code> and <code>--Artifacts C:\ruta\al\SDK\artifacts</code>.</p>
<p>If you prefer to do it by hand, the complete <code>.csproj</code> is in
<a href="#/plantilla-proyecto">Project template</a>.</p>

<h2>Step 2 — A tick and HUD plugin</h2>
<p>A plugin is a class that implements <code>IPlugin</code>. The loader constructs it and calls
<code>OnTick</code> (every frame), <code>OnDraw</code> (after the HUD) and <code>Shutdown</code>. The
<code>Game</code> facade saves you from touching opcodes for the common cases.</p>
${Docs.csharp`
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Id = "MiPlugin", Author = "your name", Version = "1.0", Game = "VC")]
public class MiPlugin : VCPlugin, IPlugin
{
    private bool _visible = true;

    public void OnTick()
    {
        if (!Game.IsPlaying) return;                 // menu, loading, death...

        if (Game.Input.IsKeyJustPressed(Keys.F5))
            _visible = !_visible;
    }

    public void OnDraw()
    {
        if (!_visible) return;

        Game.Hud.Print("F5: show/hide", 20f, 20f);
        Game.Hud.Print("Money: " + Game.Player.Money, 20f, 44f);
        Game.Hud.Print("Health: " + Game.Player.Health, 20f, 68f);
    }

    public void Shutdown() { }
}
`}
<p>The tick runs <b>every frame</b>: do not do heavy work there (nor <code>Console.WriteLine</code>
per frame). State that does not change is cached.</p>

<h2>Step 3 — The 30-line script</h2>
<p>For a sequence with waits (a mission, a tour, a timed spawn) use <code>Script</code>: the runtime
advances one <code>IEnumerator</code> per frame, just like a <code>main.scm</code> thread.
<code>MissionScope</code> deletes what was created on exit, even if the script fails.</p>
<p>Create <code>Demo.cs</code> next to <code>Plugin.cs</code> and paste this:</p>
${Docs.csharp`
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Id = "Demo", Author = "your name", Version = "1.0", Game = "VC")]
public sealed class Demo : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);   // wait until there is a game session

        using (MissionScope.Begin("Demo"))
        {
            yield return Streaming.LoadModel(Model.Male01);
            yield return Streaming.LoadModel(WeaponModel.M4);

            Ped ped = Ped.Create(Model.Male01, Player.Local.Position);   // next to the player
            ped.GiveWeapon(WeaponType.M4, 60);

            Blip blip = Blip.AddForPed(ped, BlipColor.Yellow);
            Text.Print("Demo: look at the ped", 5000);

            yield return Wait.Ms(15000);
        }
        // ped, blip and models clean themselves up.
    }
}
`}
<p>The script is compiled into the same <code>X.net.dll</code> and the loader discovers it like any
other plugin. There is no need to touch <code>main.scm</code> or install CLEO. The text goes in as a
literal string on purpose: GXT keys with placeholders (for example <code>M_PASS</code>, which carries
<code>$H</code>) are printed with the placeholder as is.</p>

<h2>Step 4 — Build and deploy</h2>
${Docs.bash`
dotnet build -t:Deploy
`}
<p><code>Deploy</code> copies <code>MiPlugin.net.dll</code> <b>and</b> the freshly built
<code>GTABridge.dll</code> to the plugins folder. Close the game before deploying.</p>

<h2>Step 5 — Test</h2>
<ol>
  <li>Launch <code>gta-vc.exe</code> from its folder.</li>
  <li>In the log (<code>GTABridge\\logs\\</code>) <code>loaded MiPlugin</code> should appear.</li>
  <li>Enter the game: you will see the HUD; <b>F5</b> toggles it. <code>Demo</code> creates the ped
      after a few seconds and cleans it up at 15.</li>
</ol>

<p>On startup a black console with the log opens. That is normal, but it covers the game for a moment
and steals focus: close it or drag it, or start the game with <code>GTABRIDGE_CONSOLE=0</code> so it is
not created (the log still goes to <code>GTABridge\\logs\\</code>).</p>

<div class="callout danger">
  <span class="callout-title">If the plugin “disappears”</span>
  It is almost always a <code>MissingMethodException</code> in the constructor: the deployed
  <code>GTABridge.dll</code> is old compared to the plugin. Deploy both again.
</div>

<h2>Step 6 — Without the facade (native API)</h2>
<p>If you need to draw with the game font or read state that the facade does not expose, you can use the
<code>GTABridge.ViceCity</code> classes directly from a classic <code>VCPlugin</code>:</p>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "your name", Version = "1.0")]
public class MiPlugin : VCPlugin
{
    public MiPlugin(string[] cmdLine)
    {
        GameTicking += OnTick;         // once per frame
        GameEvents.DrawHud += OnHud;   // drawing on top of the HUD
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5))
            Console.WriteLine("health = " + CPed.FindPlayerPed().Health);
    }

    private void OnHud()
    {
        float s = CScreen.Height / 448.0f;
        CFont.SetBackgroundOff();
        CFont.SetScale(0.9f * s, 1.7f * s);
        var white = new CRGBA(255, 255, 255, 255);
        CFont.SetColor(ref white);
        CFont.PrintString(20, 20 * s, "Money: " + CPlayerInfo.Player1.Money);
    }
}
`}

<h2>Step 7 — Next steps</h2>
<div class="card-grid">
  <a class="card" href="#/guia-migracion"><h3>Migrating from Sanny →</h3><p>Scripts with waits, models and cleanup.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Spawn vehicles →</h3><p>Model, streaming and the correct class.</p></a>
  <a class="card" href="#/guia-eventos"><h3>More events →</h3><p>Draw, DrawHud, DrawMenuMap, Keyboard.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>Avoid the classic crashes.</p></a>
</div>
`
});
