GTABridgeDocs.page({
  id: 'ref-teclas',
  lang: 'en',
  group: 'referencia',
  title: 'Keys and game versions',
  order: 8,
  summary: 'The .NET Keys enum and the compatibility note (Vice City 1.0 EN).',
  tags: ['keys', 'keyboard', 'input', 'windows.forms', 'version', '1.0 en', 'compatibility'],
  body: `
<h1>Keys</h1>
<p class="lead">Keys are expressed with .NET's <b><code>System.Windows.Forms.Keys</code></b>
enum. Add <code>using System.Windows.Forms;</code> and use its names.</p>

${Docs.csharp`
using System.Windows.Forms;

if (IsKeyJustPressed(Keys.F5))  { /* ... */ }
if (IsKeyPressed(Keys.W))       { /* ... */ }
if (IsKeyJustReleased(Keys.Space)) { /* ... */ }
`}

<h2>Most used names</h2>
<table>
  <thead><tr><th>Group</th><th>Values</th></tr></thead>
  <tbody>
    <tr><td>Function</td><td><code>F1</code>…<code>F12</code></td></tr>
    <tr><td>Letters</td><td><code>A</code>…<code>Z</code></td></tr>
    <tr><td>Digits</td><td><code>D0</code>…<code>D9</code> (top row), <code>NumPad0</code>…<code>NumPad9</code></td></tr>
    <tr><td>Editing</td><td><code>Enter</code>, <code>Escape</code>, <code>Space</code>, <code>Tab</code>, <code>Back</code>, <code>Insert</code>, <code>Delete</code></td></tr>
    <tr><td>Navigation</td><td><code>Home</code>, <code>End</code>, <code>PageUp</code>, <code>PageDown</code>, <code>Left</code>, <code>Right</code>, <code>Up</code>, <code>Down</code></td></tr>
    <tr><td>Modifiers</td><td><code>ShiftKey</code>, <code>ControlKey</code>, <code>Menu</code> (Alt)</td></tr>
    <tr><td>OEM symbols</td><td><code>OemMinus</code> <code>-</code>, <code>Oemplus</code> <code>+</code>, <code>OemOpenBrackets</code> <code>[</code>, <code>OemCloseBrackets</code> <code>]</code>, <code>OemSemicolon</code> <code>;</code>, <code>OemQuotes</code> <code>'</code>, <code>Oemcomma</code> <code>,</code>, <code>OemPeriod</code> <code>.</code>, <code>OemQuestion</code> <code>/</code>, <code>Oemtilde</code> <code>&#96;</code></td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">F1 / F2 / F3 belong to replay</span>
  Hooking those keys from a plugin freezes the game. Use F4–F12 and <b>reserve one per mod</b>
  so they do not clash between plugins.
</div>

<h2>Detection: state vs transition</h2>
<table>
  <thead><tr><th>Method</th><th>Meaning</th></tr></thead>
  <tbody>
    <tr><td><code>IsKeyPressed</code></td><td>The key is held down (repeats every frame).</td></tr>
    <tr><td><code>IsKeyJustPressed</code></td><td>up → down transition (only once).</td></tr>
    <tr><td><code>IsKeyJustReleased</code></td><td>down → up transition.</td></tr>
  </tbody>
</table>
<p>See <a href="#/ref-input">Input</a> for the details (CPad, gamepad, keyboard snapshots).</p>

<hr>

<h2>Compatibility: Vice City 1.0 EN</h2>
<div class="callout warn">
  <span class="callout-title">The addresses are from VC 1.0 EN</span>
  The whole SDK (classes, functions, globals) uses the <b>hardcoded addresses of
  <code>gta-vc.exe</code> 1.0 EN</b>. On another build (1.1, Steam, translations) the addresses do
  not match and the game <b>crashes</b>. <code>GameInfo</code> detects the build and
  <code>GameEvents</code> only installs if it matches (you will see <code>hooks: N</code> in the
  console; <code>0</code> = it is not 1.0 EN).
</div>
<p>Detection is done by the executable name + byte probe + <i>fingerprint</i>
(size + PE checksum). GTA III and San Andreas are frozen and out of scope.</p>
`
});
