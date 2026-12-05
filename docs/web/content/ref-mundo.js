GTABridgeDocs.page({
  id: 'ref-mundo',
  group: 'referencia',
  title: 'Mundo, streaming y modelos',
  order: 3,
  summary: 'CWorld, CStreaming, CModelInfo, CRadar, zonas, reloj, clima y estadísticas.',
  tags: ['mundo', 'world', 'cworld', 'streaming', 'cstreaming', 'cmodelinfo', 'radar', 'cradar', 'zonas', 'cthezones', 'reloj', 'cclock', 'clima', 'cweather', 'referencia'],
  body: `
<h1>Mundo, streaming y modelos</h1>
<p class="lead">Cómo añadir/quitar entidades, cargar modelos, consultar el modelo de cada cosa,
poner blips en el radar y leer el reloj/clima/zonas.</p>

<h2>CWorld — el mundo</h2>
<p>Clase estática. Añade o quita entidades, hace <i>raycasts</i>, busca objetos en un radio y
lanza explosiones.</p>
${Docs.csharp`
CWorld.Add(veh);          // registra la entidad en el mundo
CWorld.Remove(veh);       // la quita

// Altura del suelo en (x,y)
float z = CWorld.FindGroundZForCoord(x, y);

// ¿hay línea de visión despejada?
CVector a = pedA.Placement.pos, b = pedB.Placement.pos;
bool clear = CWorld.GetIsLineOfSightClear(ref a, ref b,
    true, true, true, true, true, false, false);

// Colisión a lo largo de una línea
CColPoint col = new CColPoint();
IntPtr hit;
bool ok = CWorld.ProcessLineOfSight(ref a, ref b, ref col, ref hit,
    true, true, true, true, true, true, true, true, false);

// Explosión visible (mejor por opcode: ver Scripting)
CWorld.TriggerExplosion(ref a, 8.0f, 30.0f, null, false);

// Incendios
CWorld.SetCarsOnFire(x, y, z, 6.0f, null);
`}

<h2>CStreaming — cargar modelos</h2>
<div class="callout warn">
  <span class="callout-title">Los valores de los flags importan</span>
  <code>StreamingFlags</code> (namespace <code>GTABridge.ViceCity</code>) usa los valores reales de
  plugin-sdk: <code>GameRequired=0x2</code>, <code>MissionRequired=0x4</code>,
  <code>KeepInMemory=0x8</code>, <code>PriorityRequest=0x10</code>. Los antiguos (0x1/0x2/0x8/0x10)
  estaban mal.
</div>
${Docs.csharp`
// Pedir y cargar (bloqueante en este frame)
CStreaming.RequestModel(210, StreamingFlags.PriorityRequest);
CStreaming.LoadAllRequestedModels(true);

if (CStreaming.HasModelLoaded(210)) { /* listo para crear la entidad */ }

// Marcar como no borrable (permanente)
CStreaming.SetModelIsDeletable(210);      // permite borrarlo
CStreaming.SetModelTxdIsDeletable(210);
CStreaming.RemoveModel(210);              // liberar

// Precargar una escena alrededor de un punto
CStreaming.LoadScene(ref pos);
`}
<div class="callout tip">
  <span class="callout-title">La carga puede tardar un frame</span>
  <code>RequestModel</code> + <code>LoadAllRequestedModels</code> a veces no termina en el mismo
  frame. Reintenta el spawn si <code>HasModelLoaded</code> sigue devolviendo <code>false</code>.
</div>

<h2>CModelInfo — la ficha de cada modelo</h2>
<p>Permite resolver un nombre (<code>"comet"</code>) a un id y consultar el tipo. Evita hardcodear
ids.</p>
${Docs.csharp`
int id;
CBaseModelInfo mi = CModelInfo.GetModelInfo("comet", out id);
if (mi != null && CModelInfo.IsVehicleModel(id))
{
    CVehicleModelInfo vm = (CVehicleModelInfo)mi;   // cast a la subclase
    string name = vm.GameName;                      // "COMET"
    float wheel = vm.WheelSize;
}

eVehicleType t = CModelInfo.GetVehicleModelType(210);   // VEHICLE_AUTOMOBILE / BIKE / ...
bool isBike = CModelInfo.IsBikeModel(210);
`}
<p><code>GetModelInfo(id)</code> devuelve la subclase correcta
(<code>CVehicleModelInfo</code>, <code>CPedModelInfo</code>, <code>CSimpleModelInfo</code>…) según
el tipo del modelo. Haz cast para acceder a los campos derivados.</p>

<h2>CRadar — blips y marcadores</h2>
${Docs.csharp`
// Blip de coordenada persistente (aparece en radar y mapa)
int blip = CRadar.SetCoordBlip(eBlipType.BLIP_COORD, pos,
    (uint)eBlipColour.BLIP_COLOUR_CYAN, eBlipDisplay.BLIP_DISPLAY_BOTH);

// Blip ligado a una entidad
CRadar.SetEntityBlip(eBlipType.BLIP_CAR, vehHandle, (uint)eBlipColour.BLIP_COLOUR_RED,
    eBlipDisplay.BLIP_DISPLAY_BOTH);

CRadar.ChangeBlipColour(blip, (uint)eBlipColour.BLIP_COLOUR_GREEN);
CRadar.ClearBlip(blip);   // borrar

// Marcador de mundo (no persiste; los scripts lo replantan cada frame)
CRadar.ShowRadarMarker(pos, (uint)eBlipColour.BLIP_COLOUR_YELLOW, 4.0f);
`}
<div class="callout danger">
  <span class="callout-title">ABI: CVector por valor</span>
  <code>SetCoordBlip</code>, <code>SetShortRangeCoordBlip</code> y <code>ShowRadarMarker</code>
  reciben el <code>CVector</code> <b>por valor</b> (12 bytes en la pila), aunque plugin-sdk declare
  <code>CVector const&amp;</code>. Los wrappers ya lo respetan; no los cambies a <code>ref</code>.
</div>

<h2>Zonas, reloj y clima</h2>
${Docs.csharp`
// Zona real del juego bajo un punto
CZone zone = CTheZones.FindInformationZoneForPosition(ref pos);  // CZone*, nunca null
string name = zone.Name;                                         // p.ej. "MIAMIDOW"
CZoneInfo zi = CTheZones.GetZoneInfo(ref pos, 1);                // 1 = día, 0 = noche
eLevelName level = CTheZones.GetLevelFromPosition(ref pos);

// Reloj
byte h = CClock.GameClockHours, m = CClock.GameClockMinutes;
CClock.SetGameClock(20, 0);          // 20:00
bool night = CClock.GetIsTimeInRange(21, 5);

// Clima
CWeather.ForceWeatherNow(Weather.Rainy);   // cambia ya
CWeather.ForceWeather(Weather.Hurricane);  // transición
`}
<div class="callout warn">
  <span class="callout-title">FindInformationZoneForPosition devuelve un CZone*, no un índice</span>
  El wrapper ya devuelve el <code>CZone</code> resuelto, pero internamente es la dirección dentro
  del array de info-zones (stride 0x38): nunca lo trates como índice y valida la dirección antes
  de leer el nombre.
</div>

<h2>Estadísticas y progreso</h2>
${Docs.csharp`
int prog = CStats.GetPercentageProgress();
int cop = (int)PedType.COP;
CStats.SetPedsKilledOfThisType(cop, CStats.GetPedsKilledOfThisType(cop) + 1);   // array en 0x94DB64
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Crear peds, vehículos y objetos.</p></a>
  <a class="card" href="#/ref-scripting"><h3>Scripting →</h3><p>Ejecutar opcodes del juego.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Receta: spawnear →</h3><p>Vehículos por nombre.</p></a>
</div>
`
});
