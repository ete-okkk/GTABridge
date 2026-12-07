GTABridgeDocs.page({
  id: 'recetas-jugador',
  lang: 'en',
  group: 'recetas',
  title: 'Manipulating the player',
  order: 4,
  summary: 'Money, health, armour, teleport, current vehicle, blips and game state.',
  tags: ['recipe', 'snippet', 'player', 'money', 'health', 'teleport', 'blip', 'cplayerinfo', 'cplayerped'],
  body: `
<h1>Manipulating the player</h1>
<p class="lead">Quick recipes about the player. The global state lives in
<code>CPlayerInfo</code>; the body (health, position) lives in its <code>CPed</code>.</p>

<h2>Money and stats</h2>
${Docs.csharp`
CPlayerInfo p = CPlayerInfo.Player1;
p.Money += 5000;
p.DisplayMoney = p.Money;          // the HUD may lag behind
p.CollectablesCollected += 1;
`}

<h2>Health and armour</h2>
${Docs.csharp`
CPlayerPed ped = CPlayerInfo.Player1.Ped;
ped.Health = 100.0f;
ped.Armour = 100.0f;

CPlayerInfo.Player1.MaxHealth = 200;   // maximum cap (byte 0..255)
CPlayerInfo.Player1.MaxArmour = 200;
`}

<h2>Teleport</h2>
${Docs.csharp`
CVector target = new CVector(-700.0f, 900.0f, 11.0f);
CPlayerPed ped = CPed.FindPlayerPed();
ped.Placement.pos = target;

// If in a car, move the car instead
CVehicle v = Common.FindPlayerVehicle();
if (v != null) v.Placement.pos = target;
`}

<h2>Blip on the radar/map</h2>
${Docs.csharp`
int blip = CRadar.SetCoordBlip(
    eBlipType.BLIP_COORD,
    target,
    (uint)eBlipColour.BLIP_COLOUR_CYAN,
    eBlipDisplay.BLIP_DISPLAY_BOTH);

// ... later
CRadar.ClearBlip(blip);
`}
<div class="callout info">
  <span class="callout-title">Blip vs world marker</span>
  <code>SetCoordBlip</code> creates a persistent blip on the radar and the map.
  <code>ShowRadarMarker</code> draws a world marker that only lasts one frame (scripts re-issue it
  every frame).
</div>

<h2>Cheats / flags</h2>
${Docs.csharp`
p.InfiniteSprint = true;
p.FastReload = true;
p.FireProof = true;
p.GetOutOfJailFree = true;
p.GetOutOfHospitalFree = true;
p.CanDoDriveBy = true;
`}

<h2>Wanted level</h2>
${Docs.csharp`
CPlayerPed ped = CPed.FindPlayerPed();
ped.SetWantedLevel(4);          // raises/lowers with drop
ped.SetWantedLevelNoDrop(4);    // without drop
`}
<div class="callout warn">
  <span class="callout-title">Reading the wanted level</span>
  <code>CPlayerPed.GetWantedLevel()</code> reads garbage (it is really a
  <code>CWanted</code> method). Read the level through the ped's <code>CWanted</code> object.
</div>

<h2>Reacting to death/arrest</h2>
${Docs.csharp`
GameEvents.Wasted += () => Console.WriteLine("The player has died");
GameEvents.Busted += () => Console.WriteLine("Arrested");

// Or by polling the state
CPlayerInfo p = CPlayerInfo.Player1;
if (p.HasDied) { /* ... */ }
if (p.HasBeenArrested) { /* ... */ }
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>CPlayerInfo / CPlayerPed.</p></a>
</div>
`
});
