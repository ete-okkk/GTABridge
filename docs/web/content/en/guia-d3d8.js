GTABridgeDocs.page({
  id: 'guia-d3d8',
  lang: 'en',
  group: 'guias',
  title: 'Direct3D 8 overlay and Windowed Mode',
  order: 4,
  summary: 'How the overlay works, why the Windowed Mode crash does not come from the SDK, and what options exist.',
  tags: ['d3d8', 'overlay', 'direct3d', 'windowed mode', 'reset', 'crash', '0xc0000005', 'opt-out', 'gtabridge_d3d8_overlay'],
  body: `
<h1>Direct3D 8 overlay and Windowed Mode</h1>
<p class="lead">Vice City is <b>Direct3D 8</b> (<code>gta-vc.exe</code> imports
<code>Direct3DCreate8</code> from <code>d3d8.dll</code>). The overlay exposes the
game's <code>IDirect3DDevice8*</code> to draw and react to resets.</p>

<h2>How it is installed</h2>
<ul>
  <li>The global device is at <b>0x7897A8</b> (RenderWare releases it through its vtable on shutdown).</li>
  <li>A dedicated thread waits for the device to exist and hooks the entries of its vtable.</li>
  <li>It only hooks if the entries fall <b>inside <code>d3d8.dll</code></b>: it cannot detour random code.</li>
</ul>

<table>
  <thead><tr><th>Event</th><th>When</th></tr></thead>
  <tbody>
    <tr><td><code>EndScene</code></td><td>Before the original: the scene is still open → draws <b>on top of everything</b>.</td></tr>
    <tr><td><code>Present</code></td><td>Before the original.</td></tr>
    <tr><td><code>PreReset</code> / <code>PostReset</code></td><td>When changing resolution or video options. Under a compatibility <i>shim</i> (slot 14 in <code>apphelp.dll</code>) it is skipped and they do not fire.</td></tr>
  </tbody>
</table>
<p><b>The overlay is disabled by default</b> (safe with Windowed Mode and other render mods).
To use it you have to enable it with the environment variable or the marker file below
(both read once at startup).</p>
<p>The <code>d3d8.h</code> vtable: <code>Reset</code>=14, <code>Present</code>=15,
<code>BeginScene</code>=34, <code>EndScene</code>=35, <code>DrawPrimitiveUP</code>=72… The COM ABI
<code>__stdcall</code> passes <code>this</code> as the first stack argument.</p>

<h2>The crash with Windowed Mode</h2>
<p>A <i>Windowed Mode</i> mod that <b>recreates the device</b> when resizing the window triggers an AV
in the game's <b>teardown</b> path:</p>
${Docs.text`
gta-vc.exe 0x65D8F9  ->  mov edx,[eax]   con [0x7897B0] invalido  ->  AV 0xC0000005
`}
<div class="callout danger">
  <span class="callout-title">It is not SDK code</span>
  That path (<code>0x65D8D0</code>) calls <code>IDirect3DDevice8::Reset</code> directly
  (<code>call [device_vtable+0x38]</code>) and then releases global COM objects
  (<code>0x7897A8</code> device, <code>0x7897AC</code>, <code>0x7897B0</code>). The overlay only
  <b>reads</b> those globals. Because it hooks <code>Reset</code>, the native fault surfaces as a
  managed <i>Unhandled Exception</i>.
</div>

<h2>Mitigations already applied</h2>
<ul>
  <li>The <b>state block</b> <code>D3DSBT_ALL</code> is released <b>before</b> <code>Reset</code> and recreated <b>after</b> (a state block is a device resource).</li>
  <li>After <code>Reset</code> the device pointer is refreshed from the global and the drawing methods are re-bound.</li>
  <li>Runtime opt-out without recompiling (see below).</li>
</ul>

<h2>Enabling at runtime</h2>
<p>The overlay <b>is not installed by default</b>. It is enabled (opt-in) from
<code>VCPlugin.PluginInit</code> with one of these two, read once per process:</p>
${Docs.text`
Environment variable:  GTABRIDGE_D3D8_OVERLAY=1    (or on / true)
Marker file:           d3d8_overlay.on         next to GTABridge.dll
`}
<p>And it is forced off with <code>GTABRIDGE_D3D8_OVERLAY=0</code> (or <code>off</code>/<code>false</code>)
or with <code>d3d8_overlay.off</code>; if both markers exist, the <code>.off</code> wins.</p>

<h2>Alternatives if the crash affects you</h2>
<ol>
  <li><b>Leave the overlay disabled</b> (that is the default) — immediate fix. Mods that
      only use <code>CFont</code>/<code>CSprite2d</code> (events <code>Draw</code>/<code>DrawHud</code>)
      keep working; the HUDs and <code>TerritoryVisual</code> are designed
      for that.</li>
  <li><b>Do not use Windowed Mode</b> (or use one that does not recreate the device): it is the root cause of the AV.</li>
  <li><b>Windowed Mode with a stable device</b>: some forks do not call <code>Reset</code> when
      resizing (they resize the window and leave the backbuffer), and then there is no teardown.</li>
  <li><b>An opt-out for the <code>Reset</code> hook</b> (<code>GTABRIDGE_D3D8_RESET=0</code>), which
      leaves the overlay active for drawing but does not hook <code>Reset</code> (proposed, not
      implemented yet).</li>
</ol>

<div class="callout tip">
  <span class="callout-title">Recommendation</span>
  If you play with a Windowed Mode that recreates the device, leave the overlay disabled (the default
  value). If you need the overlay, play fullscreen or with a Windowed Mode that does not
  recreate the device, and enable it with <code>GTABRIDGE_D3D8_OVERLAY=1</code>.
</div>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-dibujo"><h3>Drawing →</h3><p>CFont, CSprite2d, D3D8Overlay.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>More rendering pitfalls.</p></a>
</div>
`
});
