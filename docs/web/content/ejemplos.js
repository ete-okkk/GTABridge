GTABridgeDocs.page({
  id: 'ejemplos',
  group: 'ejemplos',
  title: 'Mods de ejemplo',
  order: 1,
  summary: 'Seis mods completos que sirven de plantilla: test, spawner, trainer, Game, Gameplay y modular.',
  tags: ['ejemplos', 'mods', 'vctest', 'spawner', 'trainer', 'gameplay', 'plantilla', 'proyectos'],
  body: `
<h1>Mods de ejemplo</h1>
<p class="lead">El repositorio incluye varios mods <b>completos y funcionales</b> que cubren rutas
distintas del SDK. Úsalos como plantilla: cada uno es un proyecto independiente que sale como
<code>X.net.dll</code>.</p>

<div class="card-grid">
  <a class="card" href="#/ejemplo-spawner"><h3>VCVehicleSpawner</h3><p>Spawner por nombre con <code>Game.SpawnVehicle</code> (J/K/L/O).</p></a>
  <a class="card" href="#/ejemplo-trainer"><h3>VCTrainer</h3><p>Menú con HUD propio y 12 acciones (F12/F4/H).</p></a>
  <a class="card" href="#/ejemplo-gameplay"><h3>VCGameplayDemo</h3><p>Streaming, ped/coche, blip, territorio, cutscene y <code>MissionScope</code> (F9/F10/Y/X/U).</p></a>
  <a class="card" href="#/ejemplo-gameplay"><h3>VCGameDemo</h3><p>Ejemplo mínimo con la fachada <code>Game</code> (F6 / Shift+F6).</p></a>
  <a class="card" href="#/ejemplo-vctest"><h3>VCTest</h3><p>Banco de pruebas del SDK (F8) y recarga de settings (F2).</p></a>
  <a class="card" href="#/ejemplo-modular"><h3>PluginModular</h3><p>Varios .cs, dependencia NuGet y menú con <code>UiMode</code> (B).</p></a>
</div>

<h2>Qué demuestra cada uno</h2>
<table>
  <thead><tr><th>Mod</th><th>Rutas que ejercita</th></tr></thead>
  <tbody>
    <tr><td>VCVehicleSpawner</td><td><code>Game.SpawnVehicle</code>, <code>Model</code>, <code>Game.Hud</code>, teclado y overlay del log.</td></tr>
    <tr><td>VCTrainer</td><td>CFont/CSprite2d (HUD), CClock, CWeather, CPlayerInfo, CWanted, CCamera y scripting.</td></tr>
    <tr><td>VCGameplayDemo</td><td><code>Script</code>/<code>Wait</code>, streaming explícito, <code>Ped</code>, <code>Car</code>, <code>Blip</code>, <code>Sphere</code>, <code>Text</code>, territorio, cutscene y <code>MissionScope</code> con sus modos de limpieza.</td></tr>
    <tr><td>VCGameDemo</td><td>Fachada <code>Game</code>, <code>Settings</code>, <code>Game.Input</code> y <code>Game.Hud</code>.</td></tr>
    <tr><td>VCTest</td><td>Verificación de tamaños/layouts de casi todos los bloques y recarga de <code>VCTest.json</code>.</td></tr>
    <tr><td>PluginModular</td><td>Varios <code>.cs</code> en un <code>.net.dll</code>, <code>PackageReference</code> de terceros, persistencia con JSON y menú con <code>UiMode</code> + <code>Game.Mouse</code>.</td></tr>
  </tbody>
</table>

<div class="callout tip">
  <span class="callout-title">Todos se cargan a la vez</span>
  El SDK carga todos los <code>*.net.dll</code> de la carpeta. Los mods reservan teclas distintas
  con <code>Hotkeys</code> para no chocar (el loader avisa si hay conflicto).
</div>

<div class="callout info">
  <span class="callout-title">VCTerritory se retiró</span>
  Su mecánica vive en <code>GTABridge.Gameplay.Territory</code>/<code>TerritoryManager</code> y su
  overlay en <code>TerritoryVisual</code>. La demo lo ejercitó con <b>T</b> hasta la 0.8.1; desde la
  0.9.0 la demo es mínima y ya no incluye ese tour.
</div>
`
});
