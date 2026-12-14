GTABridgeDocs.page({
  id: 'recetas-entidades',
  group: 'recetas',
  title: 'Iterar entidades y encontrar la más cercana',
  order: 6,
  summary: 'Recorre los pools de vehículos/peds y busca entidades por distancia o en un radio.',
  tags: ['receta', 'pools', 'cpools', 'cpool', 'iterar', 'entidades', 'vehiculos', 'peds', 'findobjectsinrange', 'cercana'],
  body: `
<h1>Iterar entidades y encontrar la más cercana</h1>
<p class="lead">Dos formas: recorrer el <b>pool</b> (todas las entidades de un tipo) o pedir al mundo
las que están en un <b>radio</b>.</p>

<h2>Recorrer un pool</h2>
<p>Cada tipo de entidad tiene un pool en <code>CPools</code>. Se itera por índice y se descartan los
slots libres con <code>IsFreeSlotAtIndex</code>.</p>
${Docs.csharp`
using GTABridge.ViceCity;

// Todos los vehículos del juego
CPool pool = CPools.VehiclePool;
for (int i = 0; i < pool.m_nSize; i++)
{
    if (pool.IsFreeSlotAtIndex(i)) continue;

    IntPtr addr = pool.GetAt(i);
    if (addr == IntPtr.Zero) continue;

    CVehicle v = new CVehicle(addr);
    Console.WriteLine("vehículo #" + i + " modelo " + v.BaseAddress);
}
`}
<p>Pools disponibles: <code>CPools.VehiclePool</code>, <code>CPools.PedPool</code>,
<code>CPools.ObjectPool</code>, <code>CPools.BuildingPool</code>, <code>CPools.DummyPool</code>…</p>
<div class="callout warn">
  <span class="callout-title">Valida siempre el puntero</span>
  Una lectura sobre un puntero inválido es una AV nativa (<code>0xC0000005</code>) que
  <b>no</b> captura <code>try/catch</code>. Comprueba <code>addr != IntPtr.Zero</code> (y, si dudas,
  la región con <code>VirtualQuery</code>) antes de tocar nada.
</div>

<h2>Encontrar el vehículo más cercano</h2>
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

// uso
CVector me = CPed.FindPlayerPed().Placement.pos;
CVehicle closest = FindClosestVehicle(me, 50.0f);
`}

<h2>Entidades en un radio (el propio juego)</h2>
<p>Si no quieres recorrer el pool entero, el juego puede darte las entidades de un radio. Se pasan
punteros a un contador y a un array nativos:</p>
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
  <span class="callout-title">¿Cuándo usar cada uno?</span>
  <b>Pool</b>: quieres todas las entidades de un tipo (contar, listar, actuar sobre todas).
  <b>Radio</b>: quieres las cercanas a un punto (más barato si el radio es pequeño).
</div>

<h2>Con la capa fácil (Phase 10)</h2>
<p>No hace falta tocar <code>CPools</code>: <code>Entity</code> envuelve un ped, un coche o un
objeto, las consultas por frame no reservan arrays si usas <code>ForEach</code>/<code>Nearest*</code>,
y cada handle recuerda el mundo en que se creó.</p>
${Docs.csharp`
using GTABridge.Gameplay;

// Una entidad sin saber la familia
Entity entity = Entity.FromPed(Ped.FromHandle(handle));
if (entity.Exists)
{
    Console.WriteLine(entity.Kind + " #" + entity.Handle + " " + entity.Position);
    entity.Delete();
}

// Consulta por frame sin arrays
Ped nearest = World.NearestPed(Player.Local.Position, 50f);
Car.ForEach(car => { if (car.Exists) { /* ... */ } return true; });

// Tras cargar partida, el handle viejo ya no existe
Ped resolved;
if (!entity.Exists && World.TryGetPed(handle, out resolved))
    Console.WriteLine("nuevo handle " + resolved.Handle);
`}
<div class="callout warn">
  <span class="callout-title">No guardes handles entre partidas</span>
  Una carga reconstruye los pools y puede reutilizar el mismo slot y la misma dirección. Los
  wrappers llevan la generación del mundo, así que <code>Exists</code> devuelve <code>false</code>
  y una acción lanza <code>GameplayException</code> con la solución; vuelve a resolver el handle
  con <code>World.TryGet*</code>.
</div>
<div class="callout tip">
  <span class="callout-title">Presupuesto por frame</span>
  Una pasada completa (los tres pools, <code>Count</code>, <code>Nearest*</code>,
  <code>Random*</code> y el estado del ped/coche/objeto) se mide en partida en
  <code>10.8-quality</code> contra el tope de 64 KB/frame. Usa <code>ForEach</code>, evita LINQ y
  no llames a <code>All()</code>/<code>InSphere()</code> cada frame: reservan un array.
</div>

<h2>Jugador y su vehículo</h2>
${Docs.csharp`
CVehicle v = Common.FindPlayerVehicle();   // null si va a pie
IntPtr   speedPtr = Common.FindPlayerSpeed();
CVector  speed = Memory.ReadVector(speedPtr.ToInt32());
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-mundo"><h3>Mundo y streaming →</h3><p>CWorld, sectores, raycasts.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Jerarquía y creación.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Punteros y AV.</p></a>
</div>
`
});
