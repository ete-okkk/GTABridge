GTABridgeDocs.page({
  id: 'ref-mundo',
  lang: 'en',
  group: 'referencia',
  title: 'World, streaming and models',
  order: 3,
  summary: 'CWorld, CStreaming, CModelInfo, CRadar, zones, clock, weather and stats.',
  tags: ['world', 'cworld', 'streaming', 'cstreaming', 'cmodelinfo', 'radar', 'cradar', 'zones', 'cthezones', 'clock', 'cclock', 'weather', 'cweather', 'reference'],
  body: `
<h1>World, streaming and models</h1>
<p class="lead">How to add/remove entities, load models, query the model of each thing, place blips
on the radar and read the clock/weather/zones.</p>

<h2>CWorld — the world</h2>
<p>Static class. It adds or removes entities, does <i>raycasts</i>, finds objects within a radius and
triggers explosions.</p>
${Docs.csharp`
CWorld.Add(veh);          // registers the entity in the world
CWorld.Remove(veh);       // removes it

// Ground height at (x,y)
float z = CWorld.FindGroundZForCoord(x, y);

// is there a clear line of sight?
CVector a = pedA.Placement.pos, b = pedB.Placement.pos;
bool clear = CWorld.GetIsLineOfSightClear(ref a, ref b,
    true, true, true, true, true, false, false);

// Collision along a line
CColPoint col = new CColPoint();
IntPtr hit;
bool ok = CWorld.ProcessLineOfSight(ref a, ref b, ref col, ref hit,
    true, true, true, true, true, true, true, true, false);

// Visible explosion (better through an opcode: see Scripting)
CWorld.TriggerExplosion(ref a, 8.0f, 30.0f, null, false);

// Fires
CWorld.SetCarsOnFire(x, y, z, 6.0f, null);
`}

<h2>CStreaming — loading models</h2>
<div class="callout warn">
  <span class="callout-title">The flag values matter</span>
  <code>StreamingFlags</code> (namespace <code>GTABridge.ViceCity</code>) uses the real plugin-sdk
  values: <code>GameRequired=0x2</code>, <code>MissionRequired=0x4</code>,
  <code>KeepInMemory=0x8</code>, <code>PriorityRequest=0x10</code>. The old ones (0x1/0x2/0x8/0x10)
  were wrong.
</div>
${Docs.csharp`
// Request and load (blocking on this frame)
CStreaming.RequestModel(210, StreamingFlags.PriorityRequest);
CStreaming.LoadAllRequestedModels(true);

if (CStreaming.HasModelLoaded(210)) { /* ready to create the entity */ }

// Mark as not deletable (permanent)
CStreaming.SetModelIsDeletable(210);      // allows deleting it
CStreaming.SetModelTxdIsDeletable(210);
CStreaming.RemoveModel(210);              // release

// Preload a scene around a point
CStreaming.LoadScene(ref pos);
`}
<div class="callout tip">
  <span class="callout-title">Loading may take a frame</span>
  <code>RequestModel</code> + <code>LoadAllRequestedModels</code> sometimes does not finish in the same
  frame. Retry the spawn if <code>HasModelLoaded</code> still returns <code>false</code>.
</div>

<h2>CModelInfo — the data sheet of each model</h2>
<p>It resolves a name (<code>"comet"</code>) to an id and queries the type. Avoid hardcoding
ids.</p>
${Docs.csharp`
int id;
CBaseModelInfo mi = CModelInfo.GetModelInfo("comet", out id);
if (mi != null && CModelInfo.IsVehicleModel(id))
{
    CVehicleModelInfo vm = (CVehicleModelInfo)mi;   // cast to the subclass
    string name = vm.GameName;                      // "COMET"
    float wheel = vm.WheelSize;
}

eVehicleType t = CModelInfo.GetVehicleModelType(210);   // VEHICLE_AUTOMOBILE / BIKE / ...
bool isBike = CModelInfo.IsBikeModel(210);
`}
<p><code>GetModelInfo(id)</code> returns the right subclass
(<code>CVehicleModelInfo</code>, <code>CPedModelInfo</code>, <code>CSimpleModelInfo</code>…) according
to the model type. Cast to access the derived fields.</p>

<h2>CRadar — blips and markers</h2>
${Docs.csharp`
// Persistent coordinate blip (shows on radar and map)
int blip = CRadar.SetCoordBlip(eBlipType.BLIP_COORD, pos,
    (uint)eBlipColour.BLIP_COLOUR_CYAN, eBlipDisplay.BLIP_DISPLAY_BOTH);

// Blip attached to an entity
CRadar.SetEntityBlip(eBlipType.BLIP_CAR, vehHandle, (uint)eBlipColour.BLIP_COLOUR_RED,
    eBlipDisplay.BLIP_DISPLAY_BOTH);

CRadar.ChangeBlipColour(blip, (uint)eBlipColour.BLIP_COLOUR_GREEN);
CRadar.ClearBlip(blip);   // delete

// World marker (does not persist; scripts redraw it every frame)
CRadar.ShowRadarMarker(pos, (uint)eBlipColour.BLIP_COLOUR_YELLOW, 4.0f);
`}
<div class="callout danger">
  <span class="callout-title">ABI: CVector by value</span>
  <code>SetCoordBlip</code>, <code>SetShortRangeCoordBlip</code> and <code>ShowRadarMarker</code>
  take the <code>CVector</code> <b>by value</b> (12 bytes on the stack), even though plugin-sdk declares
  <code>CVector const&amp;</code>. The wrappers already respect it; do not change them to <code>ref</code>.
</div>

<h2>Zones, clock and weather</h2>
${Docs.csharp`
// Real game zone under a point
CZone zone = CTheZones.FindInformationZoneForPosition(ref pos);  // CZone*, never null
string name = zone.Name;                                         // e.g. "MIAMIDOW"
CZoneInfo zi = CTheZones.GetZoneInfo(ref pos, 1);                // 1 = day, 0 = night
eLevelName level = CTheZones.GetLevelFromPosition(ref pos);

// Clock
byte h = CClock.GameClockHours, m = CClock.GameClockMinutes;
CClock.SetGameClock(20, 0);          // 20:00
bool night = CClock.GetIsTimeInRange(21, 5);

// Weather
CWeather.ForceWeatherNow(Weather.Rainy);   // changes now
CWeather.ForceWeather(Weather.Hurricane);  // transition
`}
<div class="callout warn">
  <span class="callout-title">FindInformationZoneForPosition returns a CZone*, not an index</span>
  The wrapper already returns the resolved <code>CZone</code>, but internally it is the address inside
  the info-zone array (stride 0x38): never treat it as an index and validate the address before
  reading the name.
</div>

<h2>Stats and progress</h2>
${Docs.csharp`
int prog = CStats.GetPercentageProgress();
int cop = (int)PedType.COP;
CStats.SetPedsKilledOfThisType(cop, CStats.GetPedsKilledOfThisType(cop) + 1);   // array at 0x94DB64
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>Create peds, vehicles and objects.</p></a>
  <a class="card" href="#/ref-scripting"><h3>Scripting →</h3><p>Run the game's opcodes.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Recipe: spawning →</h3><p>Vehicles by name.</p></a>
</div>
`
});
