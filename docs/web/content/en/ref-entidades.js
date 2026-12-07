GTABridgeDocs.page({
  id: 'ref-entidades',
  lang: 'en',
  group: 'referencia',
  title: 'Entities (peds, vehicles, objects)',
  order: 2,
  summary: 'CEntity/CPhysical hierarchy, shared properties, CPed, CVehicle and the player.',
  tags: ['entities', 'entity', 'cphysical', 'cped', 'cvehicle', 'cplayerped', 'cplayerinfo', 'cplaceable', 'position', 'health', 'reference'],
  body: `
<h1>Entities</h1>
<p class="lead">Everything that lives in the world (peds, vehicles, objects, buildings) inherits from
<code>CEntity</code>. All the classes are light wrappers: they hold a
<code>BaseAddress</code> and read/write game memory.</p>

<h2>Hierarchy</h2>
${Docs.text`
CEntity
├── CPlaceable  (position/rotation matrix; CEntity.Placement)
│   └── CPhysical   (mass, speed, collision)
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

<h2>Creating a wrapper</h2>
<p>All constructors take an <code>IntPtr</code>. Never instantiate with
<code>new CPed()</code> and no address: you would be pointing at address 0. To wrap an entity
that already exists, start from its <code>BaseAddress</code>:</p>
${Docs.csharp`
CPed ped = CPed.FindPlayerPed();                // wraps the player's ped
CPed copy = new CPed((IntPtr)ped.BaseAddress);   // same native object
CVehicle veh = CVehicle.Create(210, 0);         // <- the right way to CREATE an entity
`}

<h2>CEntity / CPhysical — what they share</h2>
<table>
  <thead><tr><th>Member</th><th>Type</th><th>Notes</th></tr></thead>
  <tbody>
    <tr><td><code>BaseAddress</code></td><td><code>int</code></td><td>Native address of the object.</td></tr>
    <tr><td><code>Placement</code></td><td><code>CPlaceable</code></td><td>Matrix. <code>entity.Placement.pos</code> = position (<code>CVector</code>).</td></tr>
    <tr><td><code>Type</code>, <code>State</code></td><td><code>byte</code></td><td><code>CEntity</code> bitfields.</td></tr>
    <tr><td><code>SetModelIndex(short)</code></td><td>method</td><td>Changes the model (load it first with <code>CStreaming</code>).</td></tr>
    <tr><td><code>Mass</code>, <code>MoveSpeed</code>, <code>TurnSpeed</code>, <code>Force</code>, <code>Torque</code></td><td>various</td><td>From <code>CPhysical</code>.</td></tr>
  </tbody>
</table>

<h2>Moving an entity</h2>
${Docs.csharp`
CEntity e = CPed.FindPlayerPed();
CVector p = e.Placement.pos;     // read position
p.Z += 1.0f;
e.Placement.pos = p;             // write position (teleport)

// Place a vehicle and orient it
CVehicle v = CVehicle.Create(210, 0);
v.Placement.pos = p;
CVector fwd = v.Placement.at;     // "forward" vector (offset 0x10 of the matrix)
`}

<div class="callout info">
  <span class="callout-title">Placement is the matrix</span>
  <code>CEntity.Placement</code> exposes the <code>CMatrix</code> embedded at offset 0x4. Its axes:
  <code>right</code> (0x0), <code>at</code> (0x10) and <code>up</code> (0x20), plus <code>pos</code> (0x30).
  The <b>forward</b> vector is the one at <b>0x10</b> (in the wrapper, <code>Placement.at</code>).
</div>

<h2>Peds</h2>
<p><code>CPed</code> adds hundreds of fields (AI state, objectives, path, combat). The most used ones:</p>
<table>
  <thead><tr><th>Member</th><th>Notes</th></tr></thead>
  <tbody>
    <tr><td><code>Health</code> / <code>Armour</code></td><td><code>float</code>. Writable.</td></tr>
    <tr><td><code>PedState</code>, <code>MoveState</code>, <code>WaitState</code></td><td>AI enums.</td></tr>
    <tr><td><code>Objective</code>, <code>ObjectiveEntity</code>, <code>ObjectiveVehicle</code></td><td>What it is doing and towards what.</td></tr>
    <tr><td><code>PedType</code></td><td>Type (CIVMALE, COP, GANG1…).</td></tr>
    <tr><td><code>AnswerMobile()</code></td><td>Answers the phone.</td></tr>
    <tr><td><code>CPed.FindPlayerPed()</code></td><td>Shortcut: player 1's ped (same as <code>Common.FindPlayerPed</code>).</td></tr>
  </tbody>
</table>

<h2>Vehicles</h2>
<div class="callout danger">
  <span class="callout-title">Always create the right subclass</span>
  A bike created as <code>CAutomobile</code> misaligns the wheels and the game ends up in
  <code>CMatrix::Attach</code> with a null pointer → <b>silent crash</b>. A plane
  (<code>deaddodo</code>) created as <code>CAutomobile</code> causes an AV in the constructor. Use
  <code>CVehicle.Create(modelIndex, createdBy)</code>, which dispatches by the <code>.ide</code> type
  (class table <code>0x6DB7C4</code>) and picks <code>CAutomobile</code>/<code>CBike</code>/<code>CBoat</code>/
  <code>CHeli</code>/<code>CPlane</code>/<code>CTrain</code> according to <code>eVehicleType</code>.
</div>
${Docs.csharp`
// 1) load the model
CStreaming.RequestModel(210, StreamingFlags.PriorityRequest);
CStreaming.LoadAllRequestedModels(true);

// 2) create the right type and add it to the world
CVehicle v = CVehicle.Create(210, 0);
v.Placement.pos = new CVector(x, y, z);
CWorld.Add(v);

// 3) delete
CWorld.Remove(v);
`}
<p>The base class <code>CVehicle</code> is <code>partial</code>: half of the fields are in
<code>CVehicle.fields.cs</code>. For properties specific to a subtype, cast:
<code>CBike bike = (CBike)v;</code>.</p>

<h2>The player</h2>
<p>The player state is not in the ped, but in <code>CPlayerInfo</code> (an array of 8 at
<code>CWorld.PlayersAddress</code>, reachable with <code>CWorld.GetPlayer(i)</code>). The ped is a
field inside it.</p>
${Docs.csharp`
CPlayerInfo p = CPlayerInfo.Player1;    // or CWorld.GetPlayer(0)

p.Money += 1000;
p.InfiniteSprint = true;
p.MaxHealth = 200;
p.SkinName = "player";

CPlayerPed ped = p.Ped;                 // the associated ped
ped.SetWantedLevel(3);                  // wanted level
int stars = ped.GetWantedLevel();       // CAREFUL: read it through CWanted (see below)

// State cheats
p.GetOutOfJailFree = true;
p.FireProof = true;
p.CanDoDriveBy = true;

// Game state
if (p.IsPlaying)  { /* ... */ }
if (p.HasDied)    { /* ... */ }
`}

<div class="callout warn">
  <span class="callout-title">GetWantedLevel on CPlayerPed reads garbage</span>
  <code>CPlayerPed::GetWantedLevel</code> is actually <code>CWanted::GetWantedLevel</code>
  (it reads <code>this+0x20</code>). Called on the ped it always returns <code>0</code>. Read/write the
  wanted level through the ped's <code>CWanted</code> object, not through the ped.
</div>

<h2>Finding the player's vehicle</h2>
${Docs.csharp`
CVehicle v = Common.FindPlayerVehicle();
IntPtr   speedPtr = Common.FindPlayerSpeed();
CVector  speed = Memory.ReadVector(speedPtr.ToInt32());
CVector  coors = Common.FindPlayerCoors();
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-mundo"><h3>World and streaming →</h3><p>CWorld, CStreaming, CModelInfo.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Recipe: creating vehicles →</h3><p>Step by step.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>Pointers, vtables, ABI.</p></a>
</div>
`
});
