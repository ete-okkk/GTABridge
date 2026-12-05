GTABridgeDocs.page({
  id: 'ref-teclas',
  group: 'referencia',
  title: 'Teclas (Keys) y versiones del juego',
  order: 8,
  summary: 'El enum Keys de .NET y la nota de compatibilidad (Vice City 1.0 EN).',
  tags: ['teclas', 'keys', 'keyboard', 'input', 'windows.forms', 'version', '1.0 en', 'compatibilidad'],
  body: `
<h1>Teclas (Keys)</h1>
<p class="lead">Las teclas se expresan con el enum <b><code>System.Windows.Forms.Keys</code></b>
de .NET. Añade <code>using System.Windows.Forms;</code> y usa sus nombres.</p>

${Docs.csharp`
using System.Windows.Forms;

if (IsKeyJustPressed(Keys.F5))  { /* ... */ }
if (IsKeyPressed(Keys.W))       { /* ... */ }
if (IsKeyJustReleased(Keys.Space)) { /* ... */ }
`}

<h2>Nombres más usados</h2>
<table>
  <thead><tr><th>Grupo</th><th>Valores</th></tr></thead>
  <tbody>
    <tr><td>Función</td><td><code>F1</code>…<code>F12</code></td></tr>
    <tr><td>Letras</td><td><code>A</code>…<code>Z</code></td></tr>
    <tr><td>Dígitos</td><td><code>D0</code>…<code>D9</code> (fila superior), <code>NumPad0</code>…<code>NumPad9</code></td></tr>
    <tr><td>Edición</td><td><code>Enter</code>, <code>Escape</code>, <code>Space</code>, <code>Tab</code>, <code>Back</code>, <code>Insert</code>, <code>Delete</code></td></tr>
    <tr><td>Navegación</td><td><code>Home</code>, <code>End</code>, <code>PageUp</code>, <code>PageDown</code>, <code>Left</code>, <code>Right</code>, <code>Up</code>, <code>Down</code></td></tr>
    <tr><td>Modificadores</td><td><code>ShiftKey</code>, <code>ControlKey</code>, <code>Menu</code> (Alt)</td></tr>
    <tr><td>Símbolos OEM</td><td><code>OemMinus</code> <code>-</code>, <code>Oemplus</code> <code>+</code>, <code>OemOpenBrackets</code> <code>[</code>, <code>OemCloseBrackets</code> <code>]</code>, <code>OemSemicolon</code> <code>;</code>, <code>OemQuotes</code> <code>'</code>, <code>Oemcomma</code> <code>,</code>, <code>OemPeriod</code> <code>.</code>, <code>OemQuestion</code> <code>/</code>, <code>Oemtilde</code> <code>&#96;</code></td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">F1 / F2 / F3 son del replay</span>
  Enganchar esas teclas desde un plugin congela el juego. Usa F4–F12 y <b>reserva una por mod</b>
  para que no choquen entre plugins.
</div>

<h2>Reserva de teclas de los mods de ejemplo</h2>
<table>
  <thead><tr><th>Mod</th><th>Teclas</th></tr></thead>
  <tbody>
    <tr><td>VCTest</td><td><b>F1</b> (Diagnostics.Once), <b>F2</b> (recargar JSON), <b>F3</b> (pausar otros), <b>F8</b> (siguiente bloque).</td></tr>
    <tr><td>VCTrainer</td><td><b>F12</b> (siguiente opción), <b>F4</b> (ejecutar), <b>H</b> (HUD).</td></tr>
    <tr><td>VCVehicleSpawner</td><td><b>J</b> anterior, <b>K</b> siguiente, <b>L</b> spawnear, <b>O</b> overlay del log.</td></tr>
    <tr><td>VCGameplayDemo</td><td><b>F9</b> montar/limpiar, <b>F10</b> cutscene, <b>Y</b> ciclo de <code>MissionScope</code>, <b>X</code> <code>UiMode</code>, <b>U</b> terminar.</td></tr>
    <tr><td>VCGameDemo</td><td><b>F6</b> dinero + blip, <b>Shift+F6</b> curar.</td></tr>
  </tbody>
</table>

<h2>Detección: estado vs transición</h2>
<table>
  <thead><tr><th>Método</th><th>Significado</th></tr></thead>
  <tbody>
    <tr><td><code>IsKeyPressed</code></td><td>La tecla está pulsada (se repite cada frame).</td></tr>
    <tr><td><code>IsKeyJustPressed</code></td><td>Transición up → down (una sola vez).</td></tr>
    <tr><td><code>IsKeyJustReleased</code></td><td>Transición down → up.</td></tr>
  </tbody>
</table>
<p>Ver <a href="#/ref-input">Input</a> para el detalle (CPad, mando, snapshots del teclado).</p>

<hr>

<h2>Compatibilidad: Vice City 1.0 EN</h2>
<div class="callout warn">
  <span class="callout-title">Las direcciones son de VC 1.0 EN</span>
  Todo el SDK (clases, funciones, globales) usa las <b>direcciones hardcodeadas de
  <code>gta-vc.exe</code> 1.0 EN</b>. En otro build (1.1, Steam, traducciones) las direcciones no
  coinciden y el juego <b>crashea</b>. <code>GameInfo</code> detecta el build y <code>GameEvents</code>
  solo se instala si coincide (verás <code>hooks: N</code> en la consola; <code>0</code> = no es 1.0 EN).
</div>
<p>La detección se hace por el nombre del ejecutable + sonda de bytes + <i>fingerprint</i>
(tamaño + PE checksum). GTA III y San Andreas están congelados y no forman parte del alcance.</p>
`
});
