GTABridgeDocs.page({
  id: 'recetas-vehiculos',
  group: 'recetas',
  title: 'Spawnear un vehículo por nombre',
  order: 1,
  summary: 'Resolver el modelo por nombre, cargarlo y crearlo delante del jugador con color.',
  tags: ['receta', 'snippet', 'vehiculo', 'spawn', 'cvehicle', 'cstreaming', 'cmodelinfo', 'color', 'spawner'],
  body: `
<h1>Spawnear un vehículo por nombre</h1>
<p class="lead">El patrón completo: resolver el id por nombre (nada hardcodeado), cargar el modelo,
crear el <b>tipo correcto</b> y colocarlo delante del jugador.</p>

<h2>Código</h2>
${Docs.csharp`
using System;
using GTABridge;
using GTABridge.ViceCity;

private const int ForwardOffset = 0x10;       // CMatrix::up (forward) en VC
private const float SpawnDistance = 5.0f;

public bool Spawn(string name)
{
    // 1) Resolver el id por nombre (nada hardcodeado)
    int id;
    CBaseModelInfo mi = CModelInfo.GetModelInfo(name, out id);
    if (mi == null || !CModelInfo.IsVehicleModel(id))
        return false;

    // 2) Cargar el modelo
    CStreaming.RequestModel(id, StreamingFlags.PriorityRequest);
    CStreaming.LoadAllRequestedModels(false);
    if (CStreaming.GetInfoForModel(id).LoadState != StreamingLoadState.Loaded)
        return false;                          // reintenta otro frame

    // 3) Crear el TIPO correcto (coche/moto/barco/heli/avion)
    CVehicle car = CVehicle.Create(id, 1);
    car.State = 4;

    // 4) Colocarlo DELANTE del jugador
    CPlaceable place = CPed.FindPlayerPed().Placement;
    CVector fwd = Memory.ReadVector(place.BaseAddress + ForwardOffset);
    float fx = fwd.X, fy = fwd.Y;
    float len = (float)Math.Sqrt(fx * fx + fy * fy);
    if (len < 0.0001f) { fx = 0f; fy = 1f; }   // matriz degenerada -> norte
    else { fx /= len; fy /= len; }

    CVector pos = place.pos;
    pos.X += fx * SpawnDistance;
    pos.Y += fy * SpawnDistance;
    pos.Z += 1.0f;
    car.Placement.pos = pos;

    // 5) Color valido para ESTE modelo
    byte prim = 0, sec = 0;
    var vmi = mi as CVehicleModelInfo;
    if (vmi != null && vmi.NumColorVariations > 0)
        vmi.ChooseVehicleColour(ref prim, ref sec);
    Memory.WriteByte(car.BaseAddress + 0x1A0, prim);
    Memory.WriteByte(car.BaseAddress + 0x1A1, sec);

    // 6) Anadir al mundo
    CWorld.Add(car);
    return true;
}
`}

<h2>Por qué así</h2>
<table>
  <thead><tr><th>Paso</th><th>Motivo</th></tr></thead>
  <tbody>
    <tr><td>Resolver por nombre</td><td><code>CModelInfo.GetModelInfo(name, out id)</code> evita ids hardcodeados; <code>IsVehicleModel</code> valida.</td></tr>
    <tr><td>Comprobar <code>LoadState</code></td><td><code>LoadAllRequestedModels</code> puede tardar más de un frame; reintenta.</td></tr>
    <tr><td><code>CVehicle.Create</code></td><td>Elige la subclase por <code>eVehicleType</code>. Crear una moto como <code>CAutomobile</code> crashea.</td></tr>
    <tr><td><code>car.State = 4</code></td><td>Estado “colocado”; evita que el juego lo recoloque raro.</td></tr>
    <tr><td>Forward en 0x10</td><td>En VC el <i>forward</i> de la matriz es el campo 0x10 (en el wrapper, <code>Placement.at</code>).</td></tr>
    <tr><td><code>CWorld.Add</code></td><td>Sin esto, la entidad existe pero no entra en el mundo.</td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">Crea siempre la subclase correcta</span>
  Una moto como <code>CAutomobile</code> → <code>CMatrix::Attach</code> con puntero nulo → crash
  silencioso <code>0xC0000005</code>. Ver <a href="#/gotchas">Reglas duras</a>.
</div>

<h2>Borrar</h2>
${Docs.csharp`
CWorld.Remove(car);   // quita del mundo (el pool lo libera el juego)
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Jerarquía y creación.</p></a>
  <a class="card" href="#/ref-mundo"><h3>Mundo y streaming →</h3><p>CStreaming, CModelInfo.</p></a>
  <a class="card" href="#/ejemplo-spawner"><h3>Mod ejemplo: spawner →</h3><p>El mod real.</p></a>
</div>
`
});
