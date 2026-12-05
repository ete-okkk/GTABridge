GTABridgeDocs.page({
  id: 'ejemplo-gameplay',
  group: 'ejemplos',
  title: 'VCGameplayDemo y VCGameDemo',
  order: 4,
  summary: 'Los dos ejemplos vivos: la fachada Game y la capa de comandos GTABridge.Gameplay.',
  tags: ['ejemplo', 'mod', 'gameplay', 'missionscope', 'script', 'ped', 'car', 'blip', 'cutscene', 'territory'],
  body: `
<h1>VCGameplayDemo y VCGameDemo</h1>
<p class="lead">Dos ejemplos complementarios: <code>VCGameDemo</code> enseña el mínimo escrito solo
con la fachada <code>Game</code>, y <code>VCGameplayDemo</code> ejercita la capa
<code>GTABridge.Gameplay</code> (streaming explícito, entidades, blips, texto, esferas, territorio y
limpieza).</p>

<h2>VCGameDemo — fachada Game</h2>
<p>El ejemplo más corto: dinero, blip y curación sin tocar wrappers nativos.</p>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>F6</b></td><td>Suma dinero y pone un blip.</td></tr>
    <tr><td><b>Shift+F6</b></td><td>Cura al jugador.</td></tr>
  </tbody>
</table>
<p>Usa <code>Game.Player</code>, <code>Game.Hud</code>, <code>Game.Input</code> y
<code>Settings</code>. Es la mejor plantilla para un mod pequeño que no necesita secuencias con
esperas.</p>

<h2>VCGameplayDemo — GTABridge.Gameplay</h2>
<p>El arnés de la capa estilo Sanny. Sirve a la vez de ejemplo y de prueba en partida; las teclas
están declaradas con <code>Hotkeys</code> para que el loader avise de conflictos.</p>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>F9</b></td><td>Monta el ejemplo y lo limpia (streaming, ped con arma, coche, blip, texto, esfera).</td></tr>
    <tr><td><b>F10</b></td><td>Arnés de cutscene: carga <code>tax_1</code>, <code>CutsceneObject</code>, <code>AttachTo*</code> y <code>Debugger</code>.</td></tr>
    <tr><td><b>Y</b></td><td>Ciclo de vida de <code>MissionScope</code>: <code>CleanupMode.Delete</code>, <code>MarkAsNoLongerNeeded</code> y <code>Keep</code> por entidad.</td></tr>
    <tr><td><b>X</b></td><td>Alterna <code>UiMode</code> (ratón capturado/visible).</td></tr>
    <tr><td><b>U</b></td><td>Termina el ejemplo y limpia todo.</td></tr>
  </tbody>
</table>

<h2>Qué demuestra</h2>
<ul>
  <li><b>Script</b> con <code>Wait</code> y <code>yield return</code>, sin tocar <code>main.scm</code>.</li>
  <li><b>Streaming explícito</b>: <code>Streaming.RequestModel</code> / <code>LoadModel</code> antes de crear.</li>
  <li><b>Entidades</b>: <code>Ped.Create</code> con <code>WeaponType</code>, <code>Car.Create</code>, <code>Blip</code>, <code>Sphere</code>, <code>Text</code> y <code>World.GroundZ</code>.</li>
  <li><b>MissionScope</b>: borra ped, coche, objetos, blips y modelos al salir; admite
      <code>CleanupMode.MarkAsNoLongerNeeded</code> y <code>Keep</code> por entidad.</li>
  <li><b>Cutscene</b>: <code>Cutscene.Load/Start/Clear</code>, <code>SetAnim</code>,
      <code>AttachToBone</code>/<code>AttachToComponent</code> y <code>Debugger</code>.</li>
  <li><b>Territorio</b>: <code>Territory</code> (área, dueño, captura por permanencia, blip) y
      <code>TerritoryVisual</code> (overlay de radar/mapa con <code>CSprite2d</code>), ya sin el mod
      <code>VCTerritory</code>.</li>
</ul>

<div class="callout info">
  <span class="callout-title">Histórico de validación</span>
  La demo se redujo a ejemplo mínimo en la 0.9.0. Los tours de validación de las fases 0–3 se
  retiraron porque sus teclas (<b>A</b>/<b>W</b>/<b>S</b>) chocaban con el movimiento del jugador. El
  histórico de teclas y logs está en <code>docs/gameplay-implementacion.md</code> §6.14.
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/guia-migracion"><h3>Migración desde Sanny →</h3><p>El mismo script en C#.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Jerarquía y creación.</p></a>
  <a class="card" href="#/ref-mundo"><h3>Mundo y streaming →</h3><p>Modelos, zonas y radar.</p></a>
</div>
`
});
