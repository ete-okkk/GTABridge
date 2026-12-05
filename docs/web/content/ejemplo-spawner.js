GTABridgeDocs.page({
  id: 'ejemplo-spawner',
  group: 'ejemplos',
  title: 'VCVehicleSpawner',
  order: 2,
  summary: 'Spawner de vehículos por nombre con Game.SpawnVehicle y aviso con Game.Hud.',
  tags: ['ejemplo', 'mod', 'spawner', 'vehiculos', 'game', 'model', 'j', 'k', 'l', 'o'],
  body: `
<h1>VCVehicleSpawner</h1>
<p class="lead">Spawner de vehículos por <b>nombre</b>. Nada de ids hardcodeados: resuelve el modelo,
deja que la fachada cargue y cree la clase correcta delante del jugador, y avisa por el HUD.</p>

<h2>Teclas</h2>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>J</b></td><td>Vehículo anterior.</td></tr>
    <tr><td><b>K</b></td><td>Vehículo siguiente.</td></tr>
    <tr><td><b>L</b></td><td>Spawnear el seleccionado delante del jugador.</td></tr>
    <tr><td><b>O</b></td><td>Mostrar/ocultar el overlay del log.</td></tr>
  </tbody>
</table>

<h2>Flujo</h2>
<ol>
  <li><code>Model.TryFind(nombre, out Model m)</code> resuelve el <code>.ide</code> sin excepción (el
      nombre viene de la config).</li>
  <li><code>Game.SpawnVehicle(m)</code> hace la receta completa: pide el modelo, espera a que cargue,
      crea la subclase correcta, la pinta y la añade al mundo.</li>
  <li><code>Game.Hud.Print</code> muestra el resultado; el log de consola es la fuente fiable.</li>
</ol>
<p>El patrón de bajo nivel (CModelInfo + CStreaming + CVehicle.Create) está en
<a href="#/recetas-vehiculos">Receta: spawnear un vehículo</a>; la fachada existe para no repetirlo.</p>

<div class="callout danger">
  <span class="callout-title">El bug que originó la fábrica</span>
  Spawnear una moto como <code>CAutomobile</code> descuadraba las ruedas y el juego acababa en
  <code>CMatrix::Attach</code> con puntero nulo; un modelo <code>plane</code> como
  <code>CAutomobile</code> hace AV en el constructor. De ahí <code>CVehicle.Create</code> (y
  <code>Game.SpawnVehicle</code>), que usan la tabla de clases del juego (<code>0x6DB7C4</code>) por
  tipo de modelo.
</div>

<h2>Estructura del proyecto</h2>
${Docs.text`
VCVehicleSpawner/
├── VCVehicleSpawner.cs      <- el plugin
└── VCVehicleSpawner.csproj  <- salida VCVehicleSpawner.net.dll + Deploy
`}
`
});
