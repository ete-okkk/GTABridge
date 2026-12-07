GTABridgeDocs.page({
  id: 'recetas-teclado',
  lang: 'en',
  group: 'recetas',
  title: 'Plugin skeleton + keyboard',
  order: 5,
  summary: 'The minimal template for a VC plugin with a tick and key detection without repeats.',
  tags: ['recipe', 'snippet', 'plugin', 'template', 'tick', 'keyboard', 'vcplugin', 'keys'],
  body: `
<h1>Plugin skeleton + keyboard</h1>
<p class="lead">The minimal template: inherit from <code>VCPlugin</code>, subscribe to the tick and
detect keys without repeats.</p>

<h2>Minimal plugin</h2>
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
        GameTicking += OnTick;
        Console.WriteLine("[MiPlugin] loaded");
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5))
        {
            CPed ped = CPed.FindPlayerPed();
            Console.WriteLine("health = " + ped.Health);
        }
    }
}
`}

<div class="callout info">
<span class="callout-title">Two valid ways</span>
<p>The one above is the <b>classic style</b>: inherit from <code>VCPlugin</code> and subscribe to
<code>GameTicking</code>. For new mods the style of the
<a href="#/tutorial-plugin">tutorial</a> is recommended: <code>VCPlugin, IPlugin</code> with
<code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>, which the loader calls without you
having to hook anything. Do not mix the two in the same class. <code>PluginInfo.Id</code> is optional:
if it is missing, the class name is used.</p>
</div>

<h2>Key rules</h2>
<table>
  <thead><tr><th>Key</th><th>Typical use</th></tr></thead>
  <tbody>
    <tr><td>F1 / F2 / F3</td><td><b>Reserved for VC replay</b>. Do NOT hook them: it freezes the game.</td></tr>
    <tr><td>F4–F12</td><td>Free for your mod. The SDK does not reserve keys in a normal installation.</td></tr>
  </tbody>
</table>
<div class="callout tip">
  <span class="callout-title">Reserve one key per mod</span>
  If two plugins use the same key, both react. Document yours.
</div>

<h2>A toggle (show/hide)</h2>
${Docs.csharp`
private bool _visible;

private void OnTick()
{
    if (IsKeyJustPressed(Keys.F5))
        _visible = !_visible;
}
`}

<h2>A cycle of options</h2>
${Docs.csharp`
private int _option;

private void OnTick()
{
    if (IsKeyJustPressed(Keys.F12))
        _option = (_option + 1) % 4;

    if (IsKeyJustPressed(Keys.F4))
        Execute(_option);
}
`}

<h2>Registering the project</h2>
<ol>
  <li>Create a <b>standalone</b> project that outputs <code>X.net.dll</code>.</li>
  <li>Reference <code>GTABridge.dll</code>.</li>
  <li>Set up the post-build step to copy the <code>.dll</code> (and <code>GTABridge.dll</code>) into the game folder.</li>
</ol>
<div class="callout danger">
  <span class="callout-title">Always copy GTABridge.dll next to the plugin</span>
  An old <code>GTABridge.dll</code> + a new plugin = <code>MissingMethodException</code> in the ctor
  and the plugin does not load.
</div>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Build and deploy.</p></a>
  <a class="card" href="#/ref-input"><h3>Input →</h3><p>CPad, gamepad, keyboard.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Events →</h3><p>Draw, DrawHud, Keyboard…</p></a>
</div>
`
});
