GTABridgeDocs.page({
  id: 'recetas-vehiculos',
  lang: 'en',
  group: 'recetas',
  title: 'Spawn a vehicle by name',
  order: 1,
  summary: 'Resolve the model by name, load it and create it in front of the player with a colour.',
  tags: ['recipe', 'snippet', 'vehicle', 'spawn', 'cvehicle', 'cstreaming', 'cmodelinfo', 'colour', 'spawner'],
  body: `
<h1>Spawn a vehicle by name</h1>
<p class="lead">The whole pattern: resolve the id by name (nothing hardcoded), load the model,
create the <b>correct type</b> and place it in front of the player.</p>

<h2>Code</h2>
${Docs.csharp`
using System;
using GTABridge;
using GTABridge.ViceCity;

private const int ForwardOffset = 0x10;       // CMatrix::up (forward) in VC
private const float SpawnDistance = 5.0f;

public bool Spawn(string name)
{
    // 1) Resolve the id by name (nothing hardcoded)
    int id;
    CBaseModelInfo mi = CModelInfo.GetModelInfo(name, out id);
    if (mi == null || !CModelInfo.IsVehicleModel(id))
        return false;

    // 2) Load the model
    CStreaming.RequestModel(id, StreamingFlags.PriorityRequest);
    CStreaming.LoadAllRequestedModels(false);
    if (CStreaming.GetInfoForModel(id).LoadState != StreamingLoadState.Loaded)
        return false;                          // retry next frame

    // 3) Create the correct TYPE (car/bike/boat/heli/plane)
    CVehicle car = CVehicle.Create(id, 1);
    car.State = 4;

    // 4) Place it IN FRONT OF the player
    CPlaceable place = CPed.FindPlayerPed().Placement;
    CVector fwd = Memory.ReadVector(place.BaseAddress + ForwardOffset);
    float fx = fwd.X, fy = fwd.Y;
    float len = (float)Math.Sqrt(fx * fx + fy * fy);
    if (len < 0.0001f) { fx = 0f; fy = 1f; }   // degenerate matrix -> north
    else { fx /= len; fy /= len; }

    CVector pos = place.pos;
    pos.X += fx * SpawnDistance;
    pos.Y += fy * SpawnDistance;
    pos.Z += 1.0f;
    car.Placement.pos = pos;

    // 5) Valid colour for THIS model
    byte prim = 0, sec = 0;
    var vmi = mi as CVehicleModelInfo;
    if (vmi != null && vmi.NumColorVariations > 0)
        vmi.ChooseVehicleColour(ref prim, ref sec);
    Memory.WriteByte(car.BaseAddress + 0x1A0, prim);
    Memory.WriteByte(car.BaseAddress + 0x1A1, sec);

    // 6) Add to the world
    CWorld.Add(car);
    return true;
}
`}

<h2>Why it is done this way</h2>
<table>
  <thead><tr><th>Step</th><th>Reason</th></tr></thead>
  <tbody>
    <tr><td>Resolve by name</td><td><code>CModelInfo.GetModelInfo(name, out id)</code> avoids hardcoded ids; <code>IsVehicleModel</code> validates.</td></tr>
    <tr><td>Check <code>LoadState</code></td><td><code>LoadAllRequestedModels</code> can take more than one frame; retry.</td></tr>
    <tr><td><code>CVehicle.Create</code></td><td>Picks the subclass by <code>eVehicleType</code>. Creating a bike as <code>CAutomobile</code> crashes.</td></tr>
    <tr><td><code>car.State = 4</code></td><td>"Placed" state; stops the game from repositioning it oddly.</td></tr>
    <tr><td>Forward at 0x10</td><td>In VC the matrix <i>forward</i> is field 0x10 (in the wrapper, <code>Placement.at</code>).</td></tr>
    <tr><td><code>CWorld.Add</code></td><td>Without this the entity exists but never enters the world.</td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">Always create the correct subclass</span>
  A bike as <code>CAutomobile</code> → <code>CMatrix::Attach</code> with a null pointer → silent crash
  <code>0xC0000005</code>. See <a href="#/gotchas">Hard rules</a>.
</div>

<h2>Removing</h2>
${Docs.csharp`
CWorld.Remove(car);   // remove from the world (the pool is freed by the game)
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>Hierarchy and creation.</p></a>
  <a class="card" href="#/ref-mundo"><h3>World and streaming →</h3><p>CStreaming, CModelInfo.</p></a>
</div>
`
});
