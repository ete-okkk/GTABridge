GTABridgeDocs.page({
  id: 'recetas-jugador',
  group: 'recetas',
  title: 'Manipular al jugador',
  order: 4,
  summary: 'Dinero, vida, armadura, teleport, vehículo actual, blips y estado de juego.',
  tags: ['receta', 'snippet', 'jugador', 'player', 'dinero', 'vida', 'teleport', 'blip', 'cplayerinfo', 'cplayerped'],
  body: `
<h1>Manipular al jugador</h1>
<p class="lead">Recetas rápidas sobre el jugador. El estado global está en
<code>CPlayerInfo</code>; el cuerpo (vida, posición) en su <code>CPed</code>.</p>

<h2>Dinero y estadísticas</h2>
${Docs.csharp`
CPlayerInfo p = CPlayerInfo.Player1;
p.Money += 5000;
p.DisplayMoney = p.Money;          // el HUD puede ir retrasado
p.CollectablesCollected += 1;
`}

<h2>Vida y armadura</h2>
${Docs.csharp`
CPlayerPed ped = CPlayerInfo.Player1.Ped;
ped.Health = 100.0f;
ped.Armour = 100.0f;

CPlayerInfo.Player1.MaxHealth = 200;   // tope maximo (byte 0..255)
CPlayerInfo.Player1.MaxArmour = 200;
`}

<h2>Teleport</h2>
${Docs.csharp`
CVector target = new CVector(-700.0f, 900.0f, 11.0f);
CPlayerPed ped = CPed.FindPlayerPed();
ped.Placement.pos = target;

// Si va en coche, mueve el coche en su lugar
CVehicle v = Common.FindPlayerVehicle();
if (v != null) v.Placement.pos = target;
`}

<h2>Blip en el radar/mapa</h2>
${Docs.csharp`
int blip = CRadar.SetCoordBlip(
    eBlipType.BLIP_COORD,
    target,
    (uint)eBlipColour.BLIP_COLOUR_CYAN,
    eBlipDisplay.BLIP_DISPLAY_BOTH);

// ... mas tarde
CRadar.ClearBlip(blip);
`}
<div class="callout info">
  <span class="callout-title">Blip vs marcador de mundo</span>
  <code>SetCoordBlip</code> crea un blip persistente en el radar y el mapa.
  <code>ShowRadarMarker</code> dibuja un marcador de mundo que solo dura un frame (los scripts lo
  replantan cada frame).
</div>

<h2>Trucos / flags</h2>
${Docs.csharp`
p.InfiniteSprint = true;
p.FastReload = true;
p.FireProof = true;
p.GetOutOfJailFree = true;
p.GetOutOfHospitalFree = true;
p.CanDoDriveBy = true;
`}

<h2>Búsqueda (wanted level)</h2>
${Docs.csharp`
CPlayerPed ped = CPed.FindPlayerPed();
ped.SetWantedLevel(4);          // sube/baja con drop
ped.SetWantedLevelNoDrop(4);    // sin drop
`}
<div class="callout warn">
  <span class="callout-title">Leer el wanted level</span>
  <code>CPlayerPed.GetWantedLevel()</code> lee basura (es en realidad un método de
  <code>CWanted</code>). Lee el nivel por el objeto <code>CWanted</code> del ped.
</div>

<h2>Reaccionar a muerte/arresto</h2>
${Docs.csharp`
GameEvents.Wasted += () => Console.WriteLine("El jugador ha muerto");
GameEvents.Busted += () => Console.WriteLine("Arrestado");

// O por sondeo de estado
CPlayerInfo p = CPlayerInfo.Player1;
if (p.HasDied) { /* ... */ }
if (p.HasBeenArrested) { /* ... */ }
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>CPlayerInfo / CPlayerPed.</p></a>
  <a class="card" href="#/ejemplo-trainer"><h3>Mod ejemplo: trainer →</h3><p>Todo esto junto.</p></a>
</div>
`
});
