GTASDKDocs.page({
  id: 'ejemplo-spawner',
  group: 'ejemplos',
  title: 'VCVehicleSpawner',
  order: 2,
  summary: 'Spawner de vehículos por nombre: CModelInfo + CStreaming + CVehicle.Create.',
  tags: ['ejemplo', 'mod', 'spawner', 'vehiculos', 'cvehicle', 'cstreaming', 'f5', 'f6', 'f7'],
  body: `
<h1>VCVehicleSpawner</h1>
<p class="lead">Spawner de vehículos por <b>nombre</b>. Nada de ids hardcodeados: resuelve el modelo,
lo carga y crea el tipo correcto delante del jugador con un color aleatorio válido.</p>

<h2>Teclas</h2>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>F5</b></td><td>Vehículo anterior.</td></tr>
    <tr><td><b>F6</b></td><td>Vehículo siguiente.</td></tr>
    <tr><td><b>F7</b></td><td>Spawnear el seleccionado delante del jugador.</td></tr>
  </tbody>
</table>

<h2>Flujo</h2>
<ol>
  <li><code>CModelInfo.GetModelInfo(name, out id)</code> + <code>IsVehicleModel(id)</code>.</li>
  <li><code>CStreaming.RequestModel(id, StreamingFlags.PriorityRequest)</code> y esperar a <code>Loaded</code>.</li>
  <li><code>CVehicle.Create(id, 1)</code> (elige la subclase por tipo).</li>
  <li>Posición = jugador + forward × 5, con Z + 1.</li>
  <li><code>CVehicleModelInfo.ChooseVehicleColour</code> → campos 0x1A0/0x1A1.</li>
  <li><code>CWorld.Add(car)</code>.</li>
</ol>
<p>El código completo está en <a href="#/recetas-vehiculos">Receta: spawnear un vehículo</a>.</p>

<div class="callout danger">
  <span class="callout-title">El bug que originó la fábrica</span>
  Spawnear una moto como <code>CAutomobile</code> descuadraba las ruedas y el juego acababa en
  <code>CMatrix::Attach</code> con puntero nulo; un modelo <code>plane</code> como
  <code>CAutomobile</code> hace AV en el constructor. De ahí <code>CVehicle.Create</code>, que usa la
  tabla de clases del juego (<code>0x6DB7C4</code>) por tipo de modelo.
</div>

<h2>Estructura del proyecto</h2>
${Docs.text`
VCVehicleSpawner/
├── VCVehicleSpawner.cs      <- el plugin
└── VCVehicleSpawner.csproj  <- salida VCVehicleSpawner.net.dll + copia a la carpeta del juego
`}

<div class="callout info">
  <span class="callout-title">Aviso on-screen</span>
  Usa el opcode <code>PRINT_NOW</code> con <code>ScriptString</code> (7 caracteres máx.). El texto
  debe ser una clave GXT; el log de consola es la fuente fiable.
</div>
`
});
