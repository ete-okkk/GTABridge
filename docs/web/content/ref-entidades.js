GTABridgeDocs.page({
  id: 'ref-entidades',
  group: 'referencia',
  title: 'Entidades (peds, vehículos, objetos)',
  order: 2,
  summary: 'Jerarquía CEntity/CPhysical, propiedades comunes, CPed, CVehicle y el jugador.',
  tags: ['entidades', 'entity', 'cphysical', 'cped', 'cvehicle', 'cplayerped', 'cplayerinfo', 'cplaceable', 'posicion', 'health', 'referencia'],
  body: `
<h1>Entidades</h1>
<p class="lead">Todo lo que vive en el mundo (peds, vehículos, objetos, edificios) hereda de
<code>CEntity</code>. Todas las clases son wrappers ligeros: guardan un
<code>BaseAddress</code> y leen/escriben memoria del juego.</p>

<h2>Jerarquía</h2>
${Docs.text`
CEntity
├── CPlaceable  (matriz de posición/rotación; CEntity.Placement)
│   └── CPhysical   (masa, velocidad, colisión)
│       ├── CPed  ──┬── CCivilianPed
│       │           ├── CPlayerPed
│       │           ├── CCopPed
│       │           └── CEmergencyPed
│       ├── CVehicle ──┬── CAutomobile
│       │              ├── CBike
│       │              ├── CBoat
│       │              ├── CHeli
│       │              ├── CPlane
│       │              └── CTrain
│       └── CObject ──┬── CBuilding
│                     ├── CDummy / CDummyObject
│                     └── CProjectile
`}

<h2>Crear un wrapper</h2>
<p>Todos los constructores aceptan un <code>IntPtr</code>. Nunca instancies con
<code>new CPed()</code> sin dirección: estarías apuntando a la dirección 0. Para envolver una entidad
que ya existe, parte de su <code>BaseAddress</code>:</p>
${Docs.csharp`
CPed ped = CPed.FindPlayerPed();                // envuelve el ped del jugador
CPed copia = new CPed((IntPtr)ped.BaseAddress);  // mismo objeto nativo
CVehicle veh = CVehicle.Create(210, 0);         // <- la forma correcta de CREAR una entidad
`}

<h2>CEntity / CPhysical — lo que comparten</h2>
<table>
  <thead><tr><th>Miembro</th><th>Tipo</th><th>Notas</th></tr></thead>
  <tbody>
    <tr><td><code>BaseAddress</code></td><td><code>int</code></td><td>Dirección nativa del objeto.</td></tr>
    <tr><td><code>Placement</code></td><td><code>CPlaceable</code></td><td>Matriz. <code>entity.Placement.pos</code> = posición (<code>CVector</code>).</td></tr>
    <tr><td><code>Type</code>, <code>State</code></td><td><code>byte</code></td><td>Bitfields de <code>CEntity</code>.</td></tr>
    <tr><td><code>SetModelIndex(short)</code></td><td>método</td><td>Cambia el modelo (cárgalo antes con <code>CStreaming</code>).</td></tr>
    <tr><td><code>Mass</code>, <code>MoveSpeed</code>, <code>TurnSpeed</code>, <code>Force</code>, <code>Torque</code></td><td>varios</td><td>De <code>CPhysical</code>.</td></tr>
  </tbody>
</table>

<h2>Mover una entidad</h2>
${Docs.csharp`
CEntity e = CPed.FindPlayerPed();
CVector p = e.Placement.pos;     // leer posición
p.Z += 1.0f;
e.Placement.pos = p;             // escribir posición (teleport)

// Colocar un vehículo y orientarlo
CVehicle v = CVehicle.Create(210, 0);
v.Placement.pos = p;
CVector fwd = v.Placement.at;     // vector "hacia delante" (offset 0x10 de la matriz)
`}

<div class="callout info">
  <span class="callout-title">Placement es la matriz</span>
  <code>CEntity.Placement</code> expone la <code>CMatrix</code> embebida en el offset 0x4. Sus ejes:
  <code>right</code> (0x0), <code>at</code> (0x10) y <code>up</code> (0x20), más <code>pos</code> (0x30).
  El vector <b>hacia delante</b> es el de <b>0x10</b> (en el wrapper, <code>Placement.at</code>).
</div>

<h2>Peds</h2>
<p><code>CPed</code> añade cientos de campos (estado de IA, objetivos, ruta, combate). Los más usados:</p>
<table>
  <thead><tr><th>Miembro</th><th>Notas</th></tr></thead>
  <tbody>
    <tr><td><code>Health</code> / <code>Armour</code></td><td><code>float</code>. Escribibles.</td></tr>
    <tr><td><code>PedState</code>, <code>MoveState</code>, <code>WaitState</code></td><td>Enums de IA.</td></tr>
    <tr><td><code>Objective</code>, <code>ObjectiveEntity</code>, <code>ObjectiveVehicle</code></td><td>Qué está haciendo y hacia qué.</td></tr>
    <tr><td><code>PedType</code></td><td>Tipo (CIVMALE, COP, GANG1…).</td></tr>
    <tr><td><code>AnswerMobile()</code></td><td>Responde al teléfono.</td></tr>
    <tr><td><code>CPed.FindPlayerPed()</code></td><td>Atajo: ped del jugador 1 (equivalente a <code>Common.FindPlayerPed</code>).</td></tr>
  </tbody>
</table>

<h2>Vehículos</h2>
<div class="callout danger">
  <span class="callout-title">Crea siempre la subclase correcta</span>
  Una moto creada como <code>CAutomobile</code> descuadra las ruedas y el juego acaba en
  <code>CMatrix::Attach</code> con puntero nulo → <b>crash silencioso</b>. Un avión
  (<code>deaddodo</code>) creado como <code>CAutomobile</code> hace AV en el constructor. Usa
  <code>CVehicle.Create(modelIndex, createdBy)</code>, que despacha por el tipo del <code>.ide</code>
  (tabla de clases <code>0x6DB7C4</code>) y elige <code>CAutomobile</code>/<code>CBike</code>/<code>CBoat</code>/
  <code>CHeli</code>/<code>CPlane</code>/<code>CTrain</code> según <code>eVehicleType</code>.
</div>
${Docs.csharp`
// 1) cargar el modelo
CStreaming.RequestModel(210, StreamingFlags.PriorityRequest);
CStreaming.LoadAllRequestedModels(true);

// 2) crear el tipo correcto y añadirlo al mundo
CVehicle v = CVehicle.Create(210, 0);
v.Placement.pos = new CVector(x, y, z);
CWorld.Add(v);

// 3) borrar
CWorld.Remove(v);
`}
<p>La clase base <code>CVehicle</code> es <code>partial</code>: la mitad de campos está en
<code>CVehicle.fields.cs</code>. Para propiedades específicas de un subtipo, haz cast:
<code>CBike bike = (CBike)v;</code>.</p>

<h2>El jugador</h2>
<p>El estado del jugador no está en el ped, sino en <code>CPlayerInfo</code> (array de 8 en
<code>CWorld.PlayersAddress</code>, accesible con <code>CWorld.GetPlayer(i)</code>). El ped es un
campo dentro de él.</p>
${Docs.csharp`
CPlayerInfo p = CPlayerInfo.Player1;    // o CWorld.GetPlayer(0)

p.Money += 1000;
p.InfiniteSprint = true;
p.MaxHealth = 200;
p.SkinName = "player";

CPlayerPed ped = p.Ped;                 // el ped asociado
ped.SetWantedLevel(3);                  // búsqueda
int stars = ped.GetWantedLevel();       // OJO: leer por el CWanted (ver abajo)

// Trucos de estado
p.GetOutOfJailFree = true;
p.FireProof = true;
p.CanDoDriveBy = true;

// Estado de juego
if (p.IsPlaying)  { /* ... */ }
if (p.HasDied)    { /* ... */ }
`}

<div class="callout warn">
  <span class="callout-title">GetWantedLevel en CPlayerPed lee basura</span>
  <code>CPlayerPed::GetWantedLevel</code> es en realidad <code>CWanted::GetWantedLevel</code>
  (lee <code>this+0x20</code>). Llamado sobre el ped devuelve <code>0</code> siempre. Lee/escribe la
  búsqueda por el objeto <code>CWanted</code> del ped, no por el ped.
</div>

<h2>Buscar el vehículo del jugador</h2>
${Docs.csharp`
CVehicle v = Common.FindPlayerVehicle();
IntPtr   speedPtr = Common.FindPlayerSpeed();
CVector  speed = Memory.ReadVector(speedPtr.ToInt32());
CVector  coors = Common.FindPlayerCoors();
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-mundo"><h3>Mundo y streaming →</h3><p>CWorld, CStreaming, CModelInfo.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Receta: crear vehículos →</h3><p>Paso a paso.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Punteros, vtables, ABI.</p></a>
</div>
`
});
