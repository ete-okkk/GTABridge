GTASDKDocs.page({
  id: 'ejemplos',
  group: 'ejemplos',
  title: 'Mods de ejemplo',
  order: 1,
  summary: 'Cuatro mods completos que sirven de plantilla: test, spawner, trainer y territorios.',
  tags: ['ejemplos', 'mods', 'vctest', 'spawner', 'trainer', 'territory', 'plantilla', 'proyectos'],
  body: `
<h1>Mods de ejemplo</h1>
<p class="lead">El repositorio incluye varios mods <b>completos y funcionales</b> que cubren rutas
distintas del SDK. Úsalos como plantilla: cada uno es un proyecto independiente que sale como
<code>X.net.dll</code>.</p>

<div class="card-grid">
  <a class="card" href="#/ejemplo-spawner"><h3>VCVehicleSpawner</h3><p>Spawnea vehículos por nombre delante del jugador (F5/F6/F7).</p></a>
  <a class="card" href="#/ejemplo-trainer"><h3>VCTrainer</h3><p>Menú con HUD propio y 12 acciones (F12/F4).</p></a>
  <a class="card" href="#/ejemplo-territory"><h3>VCTerritory</h3><p>Territorios de bandas estilo SA con overlay de radar/mapa (F9/F10/F11).</p></a>
  <a class="card" href="#/ejemplo-vctest"><h3>VCTest</h3><p>Banco de pruebas del SDK (F8): ejercita cada bloque de clases.</p></a>
</div>

<h2>Qué demuestra cada uno</h2>
<table>
  <thead><tr><th>Mod</th><th>Rutas que ejercita</th></tr></thead>
  <tbody>
    <tr><td>VCVehicleSpawner</td><td>CModelInfo, CStreaming, CVehicle.Create, CWorld, teclado, opcode PRINT_NOW.</td></tr>
    <tr><td>VCTrainer</td><td>CFont/CSprite2d (HUD), CClock, CWeather, CPlayerInfo, CWanted, CCamera, scripting.</td></tr>
    <tr><td>VCTerritory</td><td>CRadar + transformaciones, CTheZones, CSprite2d polígonos, D3D8, eventos Draw/DrawHud/DrawMenuMap.</td></tr>
    <tr><td>VCTest</td><td>Verificación de tamaños/layouts de casi todos los bloques de la Fase E.</td></tr>
  </tbody>
</table>

<div class="callout tip">
  <span class="callout-title">Todos se cargan a la vez</span>
  El SDK carga todos los <code>*.net.dll</code> de la carpeta. Los mods reservan teclas distintas
  para no chocar.
</div>
`
});
