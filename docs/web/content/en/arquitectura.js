GTABridgeDocs.page({
  id: 'arquitectura',
  lang: 'en',
  group: 'empezar',
  title: 'Architecture',
  order: 3,
  summary: 'Repository map and startup flow, from the loader to the plugins.',
  tags: ['architecture', 'structure', 'repo', 'loader', 'pluginsloader', 'main', 'flow', 'iplugin'],
  body: `
<h1>Architecture</h1>
<p class="lead">How the repository is organised and how everything starts, from the <code>.asi</code> to your plugin's first tick.</p>

<h2>Repository map</h2>
${Docs.text`
GTABridge.sln / GTABridge.Managed.slnf   <- what is built with dotnet (without the loader)
GTABridge/                 <- the SDK (SDK-style, net48, x86, C# 7.3, globs)
  Base/                    <- Memory, PluginsLoader, SourceCompiler, Game, events, Settings
  ViceCity/                <- hand-written VC wrappers
  Gameplay/                <- command and script layer: Script, Ped, Car, Model, MissionScope...
  Generated/ViceCity/      <- generated partial classes (offsets, fields)
  III/  SanAndreas/        <- frozen (do not touch)
GTABridgeLoader/              <- C++/CLI: DllMain -> thread -> GTABridge.Main.Init
GTABridge.Tests/           <- xUnit outside the game
GTABridge.Smoke/           <- internal in-game verification plugin (not published)
tools/                     <- Generator (offsets) and CommandGen (Gameplay catalog)
templates/                 <- dotnet new gtabridge-plugin template
docs/                      <- documentation (this site and notes)
`}
<p>The projects are <b>SDK-style</b>: any <code>.cs</code> you add to
<code>GTABridge\\</code> enters the build without touching the <code>.csproj</code>.</p>

<h2>Startup flow</h2>
<ol>
  <li>The game loads <b><code>GTABridgeLoader.asi</code></b> (via Ultimate ASI Loader, which looks for <code>*.asi</code> in the root).</li>
  <li>The loader does <code>Assembly.LoadFrom("GTABridge\\\\GTABridge.dll")</code> relative to the working directory.</li>
  <li>It calls <b><code>GTABridge.Main.Init()</code></b> from its own thread.</li>
  <li><code>Main.Init</code> opens the console (<code>EnsureConsole</code>) and passes the same folder to <b><code>PluginsLoader</code></b>.</li>
  <li><code>PluginsLoader</code> looks for <code>*.net.dll</code>, <code>*.cs</code> and <code>*.vb</code> in the folder.</li>
  <li><code>PluginInit()</code> runs <b>once per base type</b> (hooks the tick, installs events).</li>
  <li>Each plugin's constructor is built and the game tick is hooked.</li>
  <li>Every frame <code>GameTicking</code> is fired (and the rest of the events).</li>
</ol>

${Docs.text`
GTABridgeLoader.asi  ->  Main.Init()  ->  PluginsLoader  ->  PluginInit()  ->  plugin ctor  ->  GameTicking
`}

<h2>Base types</h2>
<table>
  <thead><tr><th>Base type</th><th>Game</th><th>Status</th></tr></thead>
  <tbody>
    <tr><td><code>GTABridge.ViceCity.VCPlugin</code> + <code>IPlugin</code></td><td>Vice City 1.0 EN</td><td><span class="badge ok">Functional</span></td></tr>
    <tr><td><code>GTABridge.III.IIIPlugin</code></td><td>GTA III</td><td><span class="badge todo">Frozen</span></td></tr>
    <tr><td><code>GTABridge.SanAndreas.SAPlugin</code></td><td>San Andreas</td><td><span class="badge todo">Frozen</span></td></tr>
  </tbody>
</table>
<p>A plugin can inherit from <code>VCPlugin</code> and subscribe to <code>GameTicking</code>, or
implement <code>IPlugin</code> and receive <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>
from the loader without manual subscriptions. A <code>Script</code> is one more plugin: the runtime
advances its <code>IEnumerator Main()</code> once per frame.</p>

<h2>Plugins folder</h2>
<p>The plugins folder is the one that contains <code>GTABridge.dll</code>. In a real deployment:</p>
${Docs.text`
Vice City:  <game>\\GTABridge\\
`}

<div class="callout info">
  <span class="callout-title">Convention</span>
  The precompiled plugin must be named <code>X.net.dll</code>. Every <code>*.net.dll</code> in that
  folder is loaded automatically.
</div>

<h2>Plugin attributes</h2>
${Docs.csharp`
[PluginInfo(
    Id = "MiMod",
    Name = "MiMod",
    Author = "your name",
    Version = "1.0",
    Game = "VC",
    Hotkeys = "F5,F6",
    Description = "What the mod does")]
[PluginOptions(OwnThread = false)]   // without the attribute = own thread
public class MiPlugin : VCPlugin, IPlugin
{
    public void OnTick() { /* ... */ }
    public void OnDraw() { /* ... */ }
    public void Shutdown() { }
}
`}
<p>The constructor can take <code>string[] cmdLine</code> or no parameters. Declare the keys in
<code>Hotkeys</code>: the loader warns if two mods use the same one.</p>

<div class="callout tip">
  <span class="callout-title">Do not touch the loader</span>
  <code>GTABridgeLoader/</code> is C++/CLI and is only rebuilt if the startup changes. For day-to-day
  work <code>dotnet build GTABridge.Managed.slnf</code> is enough.
</div>
`
});
