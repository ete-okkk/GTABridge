GTABridgeDocs.page({
  id: 'recetas-entidades',
  lang: 'en',
  group: 'recetas',
  title: 'Iterating entities and finding the closest one',
  order: 6,
  summary: 'Walk the vehicle/ped pools and look up entities by distance or within a radius.',
  tags: ['recipe', 'pools', 'cpools', 'cpool', 'iterate', 'entities', 'vehicles', 'peds', 'findobjectsinrange', 'closest'],
  body: `
<h1>Iterating entities and finding the closest one</h1>
<p class="lead">Two ways: walk the <b>pool</b> (every entity of one type) or ask the world for the
ones inside a <b>radius</b>.</p>

<h2>Walking a pool</h2>
<p>Every entity type has a pool in <code>CPools</code>. You iterate by index and skip the free slots
with <code>IsFreeSlotAtIndex</code>.</p>
${Docs.csharp`
using GTABridge.ViceCity;

// Every vehicle in the game
CPool pool = CPools.VehiclePool;
for (int i = 0; i < pool.m_nSize; i++)
{
    if (pool.IsFreeSlotAtIndex(i)) continue;

    IntPtr addr = pool.GetAt(i);
    if (addr == IntPtr.Zero) continue;

    CVehicle v = new CVehicle(addr);
    Console.WriteLine("vehicle #" + i + " model " + v.BaseAddress);
}
`}
<p>Available pools: <code>CPools.VehiclePool</code>, <code>CPools.PedPool</code>,
<code>CPools.ObjectPool</code>, <code>CPools.BuildingPool</code>, <code>CPools.DummyPool</code>…</p>
<div class="callout warn">
  <span class="callout-title">Always validate the pointer</span>
  A read through an invalid pointer is a native AV (<code>0xC0000005</code>) that <code>try/catch</code>
  <b>does not</b> catch. Check <code>addr != IntPtr.Zero</code> (and, if in doubt, the region with
  <code>VirtualQuery</code>) before touching anything.
</div>

<h2>Finding the closest vehicle</h2>
${Docs.csharp`
private static CVehicle FindClosestVehicle(CVector from, float maxDist)
{
    CVehicle best = null;
    float bestSqr = maxDist * maxDist;

    CPool pool = CPools.VehiclePool;
    for (int i = 0; i < pool.m_nSize; i++)
    {
        if (pool.IsFreeSlotAtIndex(i)) continue;
        IntPtr addr = pool.GetAt(i);
        if (addr == IntPtr.Zero) continue;

        var v = new CVehicle(addr);
        CVector p = v.Placement.pos;
        float dx = p.X - from.X, dy = p.Y - from.Y, dz = p.Z - from.Z;
        float d2 = dx * dx + dy * dy + dz * dz;
        if (d2 < bestSqr) { bestSqr = d2; best = v; }
    }
    return best;
}

// usage
CVector me = CPed.FindPlayerPed().Placement.pos;
CVehicle closest = FindClosestVehicle(me, 50.0f);
`}

<h2>Entities in a radius (the game itself)</h2>
<p>If you do not want to walk the whole pool, the game can give you the entities in a radius. You pass
pointers to a native counter and array:</p>
${Docs.csharp`
int countPtr = Memory.Allocate(4).ToInt32();          // int
int maxCount = 16;
IntPtr results = Memory.Allocate((uint)(maxCount * 4)); // CVehicle*[16]

CVector center = CPed.FindPlayerPed().Placement.pos;
CWorld.FindObjectsInRange(ref center, 20.0f, true,
    (IntPtr)countPtr, (short)maxCount, results,
    true, true, true, true, true, true);

int found = Memory.ReadInt32(countPtr);
for (int i = 0; i < found; i++)
{
    IntPtr v = (IntPtr)Memory.ReadInt32(results.ToInt32() + i * 4);
    // ...
}
`}
<div class="callout tip">
  <span class="callout-title">When to use each one?</span>
  <b>Pool</b>: you want every entity of one type (count, list, act on all of them).
  <b>Radius</b>: you want the ones near a point (cheaper if the radius is small).
</div>

<h2>With the easy layer (Phase 10)</h2>
<p>You do not need to touch <code>CPools</code>: <code>Entity</code> wraps a ped, a car or an
object, the per-frame queries allocate no arrays when you use <code>ForEach</code>/<code>Nearest*</code>,
and every handle remembers the world it was created in.</p>
${Docs.csharp`
using GTABridge.Gameplay;

// One entity without knowing its family
Entity entity = Entity.FromPed(Ped.FromHandle(handle));
if (entity.Exists)
{
    Console.WriteLine(entity.Kind + " #" + entity.Handle + " " + entity.Position);
    entity.Delete();
}

// Per-frame query without arrays
Ped nearest = World.NearestPed(Player.Local.Position, 50f);
Car.ForEach(car => { if (car.Exists) { /* ... */ } return true; });

// After a save load the old handle no longer exists
Ped resolved;
if (!entity.Exists && World.TryGetPed(handle, out resolved))
    Console.WriteLine("new handle " + resolved.Handle);
`}
<div class="callout warn">
  <span class="callout-title">Do not keep handles across saves</span>
  A load rebuilds the pools and can reuse the same slot and address. The wrappers carry the world
  generation, so <code>Exists</code> returns <code>false</code> and an action throws
  <code>GameplayException</code> with the fix; re-resolve the handle with
  <code>World.TryGet*</code>.
</div>
<div class="callout tip">
  <span class="callout-title">Per-frame budget</span>
  A complete sweep (the three pools, <code>Count</code>, <code>Nearest*</code>, <code>Random*</code>
  and the ped/car/object state) is measured in game by <code>10.8-quality</code> against the
  64 KB/frame gate. Use <code>ForEach</code>, avoid LINQ, and do not call
  <code>All()</code>/<code>InSphere()</code> every frame: they allocate an array.
</div>

<h2>The player and their vehicle</h2>
${Docs.csharp`
CVehicle v = Common.FindPlayerVehicle();   // null if on foot
IntPtr   speedPtr = Common.FindPlayerSpeed();
CVector  speed = Memory.ReadVector(speedPtr.ToInt32());
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-mundo"><h3>World and streaming →</h3><p>CWorld, sectors, raycasts.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>Hierarchy and creation.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>Pointers and AVs.</p></a>
</div>
`
});
