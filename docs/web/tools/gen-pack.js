/* =====================================================================
   GTABridge — llms-pegado.txt
   A single `text/plain` file and small (~17 KB) with what is needed to
   write a typical plugin: skeleton, rules, recipes and the exact
   signatures of the members that are actually used.

   It exists because a chat with limited browsing (request limit or
   rejection of `text/markdown`) does not reach the `.md` pages. This is pasted
   into the conversation and does not depend on any request.

   The signatures come from api.json (they are not written by hand), so they
   cannot drift from the API. Usage: node docs/web/tools/gen-pack.js
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const BASE = (process.env.GTABRIDGE_DOCS_BASE || 'https://ete-okkk.github.io/GTABridge/')
  .replace(/\/?$/, '/');

const BUDGET = 22 * 1024;

/* Members included per type. Only those that appear in the recipes
   and in 90 % of the plugins; the rest is in api/<Type>.md. */
const TYPES = [
  { id: 'Ped', members: ['Create', 'CreateInsideCar', 'FromHandle', 'AddArmor', 'GetArmor',
    'SetHealth', 'GetHealth', 'GiveWeapon', 'SetCurrentWeapon', 'SetCoordinates',
    'GetCoordinates', 'SetHeading', 'GetHeading', 'SetObjGotoCoordOnFoot',
    'SetObjEnterCarAsDriver', 'SetObjKillCharOnFoot', 'PlayAnimation', 'SetInvincible',
    'TurnToFaceCoord', 'WarpIntoCar', 'WarpFromCarToCoord', 'Delete',
    'MarkAsNoLongerNeeded', 'Health', 'Armour', 'Position', 'Heading', 'Exists',
    'IsDead', 'CurrentCar'] },
  { id: 'Car', members: ['Create', 'FromHandle', 'SetColors', 'SetHealth', 'GetHealth',
    'SetCoordinates', 'GetCoordinates', 'SetHeading', 'GetHeading', 'SetForwardSpeed',
    'SetCruiseSpeed', 'SetDrivingStyle', 'GotoCoordinates', 'TurnToFaceCoord', 'SetIdle',
    'LockDoors', 'UnlockDoors', 'WarpPedIn', 'Explode', 'Delete', 'MarkAsNoLongerNeeded',
    'Health', 'Position', 'Heading', 'Speed', 'Driver', 'Passenger', 'Model', 'Exists'] },
  { id: 'Player', members: ['Local', 'Ped', 'Position', 'Health', 'Armour', 'WantedLevel', 'Money',
    'IsPlaying', 'InCar', 'CurrentCar', 'IsOnFoot', 'IsDead', 'GiveWeapon',
    'SetCurrentWeapon', 'SetHealth', 'SetCoordinates', 'AddMoney', 'SetWantedLevel',
    'ClearWantedLevel', 'SetControl', 'SetSkin'] },
  { id: 'Game', members: ['IsPlaying', 'Player', 'SpawnVehicle', 'Hud', 'Camera', 'World', 'Input',
    'Mouse', 'Radar', 'Script'] },
  { id: 'Streaming', members: ['LoadModel', 'RequestModel', 'HasModelLoaded', 'LoadAllModelsNow',
    'MarkModelAsNoLongerNeeded', 'ReleaseModel', 'RequestCollision'] },
  { id: 'Wait', members: ['Until', 'While', 'Ms', 'Frames'] },
  { id: 'Text', members: ['Print', 'PrintBig', 'PrintHelp', 'PrintNow', 'PrintWithNumber',
    'ClearPrints', 'ClearHelp'] },
  { id: 'Hud', members: ['DisplayRadar', 'SetRadarVisible', 'ShowCounter', 'ClearCounter',
    'DisplayTimer', 'ClearTimer', 'DrawRect', 'DrawSprite'] },
  { id: 'Blip', members: ['AddForCoord', 'AddForPed', 'AddForCar', 'AddForObject', 'AddForPickup',
    'SetColor', 'ChangeDisplay', 'Remove', 'Exists', 'Handle'] },
  { id: 'World', members: ['GetGroundZFor3DCoord', 'GroundZ', 'SetWeather', 'SetWeatherNow',
    'SetTimeScale', 'ClearArea', 'ClearAreaOfCars', 'ClearAreaOfChars', 'CreateFire',
    'Explosion', 'HasLineOfSight'] },
  { id: 'Model', members: ['FromId', 'Find', 'TryFind', 'Name', 'Id', 'IsPed', 'IsVehicle', 'IsLoaded',
    'Male01', 'Infernus', 'Admiral', 'Taxi', 'Police', 'Rhino', 'Maverick'] },
  { id: 'MissionScope', members: ['Begin', 'Current', 'Cleanup', 'Keep', 'CleanupMode', 'IsActive'] }
];

/* WeaponType (id) -> WeaponModel. Only the verified rows: those that
   have an alias with the same name in WeaponModel, or an identical catalog
   name. The rest: WeaponModel.Find("name") or
   CWeaponInfo.GetWeaponInfo(type).ModelId. */
const WEAPONS = [
  ['Unarmed', 0, '', 'unarmedNote'],
  ['BrassKnuckles', 1, 'BrassKnuckle', 'fistsNote'],
  ['GolfClub', 3, 'GolfClub', ''],
  ['NightStick', 4, 'Nightstick', ''],
  ['Knife', 5, 'Knife', 'knifeNote'],
  ['BaseballBat', 6, 'BaseballBat', ''],
  ['Katana', 10, 'Katana', ''],
  ['Chainsaw', 11, 'Chainsaw', ''],
  ['Grenade', 12, 'Grenade', ''],
  ['Teargas', 14, 'TearGas', ''],
  ['Molotov', 15, 'Molotov', ''],
  ['Rocket', 16, 'Rocket', 'rocketNote'],
  ['Pistol', 17, 'Pistol', 'pistolNote'],
  ['Python', 18, 'Python', 'pythonNote'],
  ['Shotgun', 19, 'Shotgun', 'shotgunNote'],
  ['Spas12', 20, 'Spas12', 'spasNote'],
  ['Mp5', 25, 'Mp5', 'mp5Note'],
  ['M4', 26, 'M4', ''],
  ['Sniper', 28, 'SniperRifle', 'sniperNote'],
  ['RocketLauncher', 30, 'RocketLauncher', 'launcherNote'],
  ['Flamethrower', 31, 'Flamethrower', 'flameNote'],
  ['Detonator', 34, 'Detonator', 'detonatorNote']
];

const T = {
  es: {
    title: '# GTABridge: paquete para pegar en un chat',
    subtitle: '> SDK .NET (net48, x86) para plugins y mods de **GTA Vice City 1.0 EN** en C#.',
    selfContained: '> Este fichero es autocontenido: pégalo entero y trabaja solo con lo que dice.',
    ifNotHere: '> Si algo no está aquí, está en la documentación completa:',
    links: '> {base}llms.txt | una página: {base}<id>/ | un tipo: {base}api/<Tipo>/',
    rulesTitle: '## Reglas que no se negocian',
    rules: [
      '1. **Un plugin es una clase que hereda de `Script`** y sobrescribe\n' +
        '   `protected override IEnumerator Main()`. No existe `Run()`.',
      '2. **Las esperas son `Wait.*`**: `Wait.Frames(n)`, `Wait.Ms(n)`,\n' +
        '   `Wait.Until(cond)`, `Wait.While(cond)`. No existe `Wait(n)`.',
      '3. **Las teclas se heredan**: `IsKeyJustPressed(Keys.F5)` dentro de `Script`/\n' +
        '   `VCPlugin`. `Keys` es `System.Windows.Forms.Keys` (hace falta el `using`).\n' +
        '   No existe `Input.IsKeyJustPressed`. La alternativa con la capa de comandos es\n' +
        '   `Pad.IsKeyJustPressed(KeyCode.F5)`.',
      '4. **Nada se crea sin cargar su modelo antes**:\n' +
        '   `yield return Streaming.LoadModel(model);`. Si falta, `Ped.Create`,\n' +
        '   `Car.Create` y `GiveWeapon` lanzan `GameplayException.ModelNotLoaded`.',
      '5. **`Model` no cubre las armas.** Un arma son dos cosas: `WeaponType.Pistol`\n' +
        '   (lo que el ped lleva) y `WeaponModel.Pistol` (el objeto visible). Se carga el\n' +
        '   **modelo** y se entrega el **tipo**. `Model.Colt45` no existe.',
      '6. **`Ped` es un struct**: `ped != null` siempre es cierto. Usa `ped.Exists`.',
      '7. **La armadura es `Armour`** (británico) en la fachada: `ped.Armour = 100f;`.\n' +
        '   Los comandos Sanny conservan `AddArmor`/`GetArmor`. `ped.Armor` no existe.',
      '8. **Grados, no radianes**: `SetHeading(90)`, `Create(..., heading)` y\n' +
        '   `GetHeading()` usan la convención de Sanny.',
      '9. **Lo que creas se limpia**: `MissionScope.Begin("nombre")` marca ped, coche y\n' +
        '   blip; al salir del `using` los borra aunque haya excepción.',
      '10. **No inventes miembros.** Si no está en este fichero, dilo y pide\n' +
        '    `api/<Tipo>.md`; no lo deduzcas de Unity, San Andreas ni Sanny.'
    ],
    skeletonTitle: '## Esqueleto completo',
    skeleton: [
      'using System.Collections;',
      'using System.Windows.Forms;      // Keys',
      'using GTABridge;                 // PluginInfo',
      'using GTABridge.Gameplay;        // Script, Wait, Streaming, Model, Ped, Car, Player',
      '',
      '[PluginInfo(Id = "MiPlugin", Author = "tu nombre", Version = "1.0.0", Game = "VC")]',
      'public sealed class MiPlugin : Script',
      '{',
      '    protected override IEnumerator Main()',
      '    {',
      '        yield return Wait.Until(() => Game.IsPlaying);   // menú, carga, muerte',
      '',
      '        while (true)',
      '        {',
      '            yield return Wait.Frames(1);',
      '            if (!IsKeyJustPressed(Keys.F5)) continue;',
      '',
      '            yield return Streaming.LoadModel(Model.Male01);',
      '            yield return Streaming.LoadModel(WeaponModel.M4);',
      '',
      '            using (MissionScope.Begin("MiPlugin"))',
      '            {',
      '                Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);',
      '                actor.GiveWeapon(WeaponType.M4, 500);',
      '                Blip.AddForPed(actor, BlipColor.Yellow);',
      '                Text.PrintHelp("Actor creado.");',
      '                yield return Wait.Ms(10000);',
      '            }',
      '        }',
      '    }',
      '}'
    ],
    recipesTitle: '## Recetas cortas',
    recipes: [
      '// Coche en la posición del jugador',
      'yield return Streaming.LoadModel(Model.Infernus);',
      'Car coche = Car.Create(Model.Infernus, Player.Local.Position, 90f);',
      'coche.SetColors(1, 1);',
      'Blip.AddForCar(coche, BlipColor.Yellow);',
      '',
      '// Curar y armar al jugador (los modelos, antes)',
      'yield return Streaming.LoadModel(WeaponModel.Colt45);',
      'Ped yo = Player.Local.Ped;',
      'yo.Health = 100f;',
      'yo.Armour = 100f;',
      'yo.GiveWeapon(WeaponType.Pistol, 150);',
      'yo.SetCurrentWeapon(WeaponType.Pistol);',
      '',
      '// HUD y radar',
      'Hud.DisplayRadar(true);',
      'Hud.ShowCounter(0, 500);',
      'Text.Print("Hola", 3000);',
      '',
      '// Una sola vez, no cada frame',
      'if (IsKeyJustPressed(Keys.F6)) { /* acción */ }'
    ],
    weaponsTitle: '## Armamento: WeaponType -> WeaponModel',
    weaponsTable: ['| WeaponType | id | WeaponModel | nota |', '| --- | --- | --- | --- |'],
    weaponsIntro: 'Carga el modelo con `yield return Streaming.LoadModel(WeaponModel.X);` y entrega\n' +
      'el tipo con `ped.GiveWeapon(WeaponType.X, balas);`. Para un arma que no esté en la\n' +
      'tabla: `int id = CWeaponInfo.GetWeaponInfo(tipo).ModelId;` (wrapper de ViceCity).',
    weaponTypeTitle: '### Todos los valores de `WeaponType`',
    weaponModelTitle: '### Nombres de `WeaponModel`',
    exactApiTitle: '## API exacta (firmas copiadas de `api.json`)',
    moreTitle: '## Si necesitas más',
    moreLinks: [
      '- Mapa: {base}llms.txt',
      '- Una guía: {base}quickstart/ | {base}recetas-jugador/ | {base}ref-comandos/',
      '- Un tipo: {base}api/Ped/ | {base}api/Car/ | {base}api/Game/',
      '- Todo junto (para un agente con fichero): {base}llms-full.txt'
    ],
    typeNotes: {
      Ped: 'Cualquier personaje: jugador, peatón o actor. Es un struct.',
      Car: 'Un vehículo. Crea con Car.Create: elige la clase nativa correcta.',
      Player: 'El jugador local. Player.Local es el atajo.',
      Game: 'Fachada: estado, jugador y atajos de alto nivel.',
      Streaming: 'Carga de modelos. Nada se crea sin pedir su modelo antes.',
      Wait: 'Esperas de una corrutina (yield return).',
      Text: 'Texto en pantalla: GXT, ayuda y estilos.',
      Hud: 'Radar, contadores, temporizador y dibujo 2D.',
      Blip: 'Marcas del radar. Se borran solas con MissionScope.',
      World: 'Clima, suelo, áreas, fuego y explosiones.',
      Model: 'Modelo de ped, vehículo u objeto (.ide). No cubre armas.',
      MissionScope: 'Borra o marca lo creado dentro al salir, aunque falle.'
    },
    weaponNotes: {
      unarmedNote: 'sin arma: no hay modelo que cargar',
      fistsNote: 'puños',
      knifeNote: 'el modelo es knifecur',
      rocketNote: 'el proyectil, no el lanzador',
      pistolNote: 'el modelo es colt45; NO es WeaponType.Colt45',
      pythonNote: 'revólver',
      shotgunNote: 'el modelo es chromegun',
      spasNote: 'el modelo es shotgspa',
      mp5Note: 'el modelo es mp5lng; NO es WeaponType.MP5',
      sniperNote: 'el modelo es sniper',
      launcherNote: 'el modelo es rocketla',
      flameNote: 'el modelo es flame',
      detonatorNote: 'el modelo es bomb'
    },
    out: 'llms-pegado.txt',
    warnBudget: 'warning: llms-pegado.txt exceeds ',
    warnBudgetTail: ' KB; trim members'
  },
  en: {
    title: '# GTABridge: paste pack for a chat',
    subtitle: '> .NET SDK (net48, x86) for plugins and mods for **GTA Vice City 1.0 EN** in C#.',
    selfContained: '> This file is self-contained: paste it whole and work only with what it says.',
    ifNotHere: '> If something is not here, it is in the full documentation:',
    links: '> {base}llms.txt | one page: {base}<id>/ | one type: {base}api/<Type>/',
    rulesTitle: '## Non-negotiable rules',
    rules: [
      '1. **A plugin is a class that inherits from `Script`** and overrides\n' +
        '   `protected override IEnumerator Main()`. There is no `Run()`.',
      '2. **Waits are `Wait.*`**: `Wait.Frames(n)`, `Wait.Ms(n)`,\n' +
        '   `Wait.Until(cond)`, `Wait.While(cond)`. There is no `Wait(n)`.',
      '3. **Keys are inherited**: `IsKeyJustPressed(Keys.F5)` inside `Script`/\n' +
        '   `VCPlugin`. `Keys` is `System.Windows.Forms.Keys` (the `using` is required).\n' +
        '   There is no `Input.IsKeyJustPressed`. With the command layer, use\n' +
        '   `Pad.IsKeyJustPressed(KeyCode.F5)`.',
      '4. **Nothing is created without loading its model first**:\n' +
        '   `yield return Streaming.LoadModel(model);`. Otherwise `Ped.Create`,\n' +
        '   `Car.Create` and `GiveWeapon` throw `GameplayException.ModelNotLoaded`.',
      '5. **`Model` does not cover weapons.** A weapon is two things: `WeaponType.Pistol`\n' +
        '   (what the ped carries) and `WeaponModel.Pistol` (the visible object). You load the\n' +
        '   **model** and give the **type**. `Model.Colt45` does not exist.',
      '6. **`Ped` is a struct**: `ped != null` is always true. Use `ped.Exists`.',
      '7. **Armour is `Armour`** (British spelling) on the facade: `ped.Armour = 100f;`.\n' +
        '   Sanny commands keep `AddArmor`/`GetArmor`. `ped.Armor` does not exist.',
      '8. **Degrees, not radians**: `SetHeading(90)`, `Create(..., heading)` and\n' +
        '   `GetHeading()` use the Sanny convention.',
      '9. **What you create is cleaned up**: `MissionScope.Begin("name")` marks ped, car and\n' +
        '   blip; leaving the `using` deletes them even if there is an exception.',
      '10. **Do not invent members.** If it is not in this file, say so and ask for\n' +
        '    `api/<Type>.md`; do not infer it from Unity, San Andreas or Sanny.'
    ],
    skeletonTitle: '## Full skeleton',
    skeleton: [
      'using System.Collections;',
      'using System.Windows.Forms;      // Keys',
      'using GTABridge;                 // PluginInfo',
      'using GTABridge.Gameplay;        // Script, Wait, Streaming, Model, Ped, Car, Player',
      '',
      '[PluginInfo(Id = "MyPlugin", Author = "your name", Version = "1.0.0", Game = "VC")]',
      'public sealed class MyPlugin : Script',
      '{',
      '    protected override IEnumerator Main()',
      '    {',
      '        yield return Wait.Until(() => Game.IsPlaying);   // menu, loading, death',
      '',
      '        while (true)',
      '        {',
      '            yield return Wait.Frames(1);',
      '            if (!IsKeyJustPressed(Keys.F5)) continue;',
      '',
      '            yield return Streaming.LoadModel(Model.Male01);',
      '            yield return Streaming.LoadModel(WeaponModel.M4);',
      '',
      '            using (MissionScope.Begin("MyPlugin"))',
      '            {',
      '                Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);',
      '                actor.GiveWeapon(WeaponType.M4, 500);',
      '                Blip.AddForPed(actor, BlipColor.Yellow);',
      '                Text.PrintHelp("Actor created.");',
      '                yield return Wait.Ms(10000);',
      '            }',
      '        }',
      '    }',
      '}'
    ],
    recipesTitle: '## Short recipes',
    recipes: [
      '// Car at the player position',
      'yield return Streaming.LoadModel(Model.Infernus);',
      'Car car = Car.Create(Model.Infernus, Player.Local.Position, 90f);',
      'car.SetColors(1, 1);',
      'Blip.AddForCar(car, BlipColor.Yellow);',
      '',
      '// Heal and arm the player (models first)',
      'yield return Streaming.LoadModel(WeaponModel.Colt45);',
      'Ped me = Player.Local.Ped;',
      'me.Health = 100f;',
      'me.Armour = 100f;',
      'me.GiveWeapon(WeaponType.Pistol, 150);',
      'me.SetCurrentWeapon(WeaponType.Pistol);',
      '',
      '// HUD and radar',
      'Hud.DisplayRadar(true);',
      'Hud.ShowCounter(0, 500);',
      'Text.Print("Hello", 3000);',
      '',
      '// Once, not every frame',
      'if (IsKeyJustPressed(Keys.F6)) { /* action */ }'
    ],
    weaponsTitle: '## Weapons: WeaponType -> WeaponModel',
    weaponsTable: ['| WeaponType | id | WeaponModel | note |', '| --- | --- | --- | --- |'],
    weaponsIntro: 'Load the model with `yield return Streaming.LoadModel(WeaponModel.X);` and give\n' +
      'the type with `ped.GiveWeapon(WeaponType.X, ammo);`. For a weapon that is not in the\n' +
      'table: `int id = CWeaponInfo.GetWeaponInfo(type).ModelId;` (ViceCity wrapper).',
    weaponTypeTitle: '### All `WeaponType` values',
    weaponModelTitle: '### `WeaponModel` names',
    exactApiTitle: '## Exact API (signatures copied from `api.json`)',
    moreTitle: '## If you need more',
    moreLinks: [
      '- Map: {base}llms.txt',
      '- A guide: {base}quickstart/ | {base}recetas-jugador/ | {base}ref-comandos/',
      '- A type: {base}api/Ped/ | {base}api/Car/ | {base}api/Game/',
      '- Everything (for an agent with file access): {base}llms-full.txt'
    ],
    typeNotes: {
      Ped: 'Any character: player, pedestrian or actor. It is a struct.',
      Car: 'A vehicle. Create with Car.Create: it picks the correct native class.',
      Player: 'The local player. Player.Local is the shortcut.',
      Game: 'Facade: state, player and high-level shortcuts.',
      Streaming: 'Model loading. Nothing is created without requesting its model first.',
      Wait: 'Coroutine waits (yield return).',
      Text: 'On-screen text: GXT, help and styles.',
      Hud: 'Radar, counters, timer and 2D drawing.',
      Blip: 'Radar markers. MissionScope removes them automatically.',
      World: 'Weather, ground, areas, fire and explosions.',
      Model: 'Ped, vehicle or object model (.ide). It does not cover weapons.',
      MissionScope: 'Deletes or marks what was created inside on exit, even on failure.'
    },
    weaponNotes: {
      unarmedNote: 'unarmed: there is no model to load',
      fistsNote: 'fists',
      knifeNote: 'the model is knifecur',
      rocketNote: 'the projectile, not the launcher',
      pistolNote: 'the model is colt45; it is NOT WeaponType.Colt45',
      pythonNote: 'revolver',
      shotgunNote: 'the model is chromegun',
      spasNote: 'the model is shotgspa',
      mp5Note: 'the model is mp5lng; it is NOT WeaponType.MP5',
      sniperNote: 'the model is sniper',
      launcherNote: 'the model is rocketla',
      flameNote: 'the model is flame',
      detonatorNote: 'the model is bomb'
    },
    out: 'en/llms-pegado.txt',
    warnBudget: 'warning: llms-pegado.txt exceeds ',
    warnBudgetTail: ' KB; trim members'
  }
};

function readApi(lang) {
  const file = path.join(WEB, lang === 'en' ? 'api.en.json' : 'api.json');
  return JSON.parse(fs.readFileSync(file, 'utf8'));
}

function stripMods(sig) {
  return String(sig || '')
    .replace(/^(public|private|protected|internal)\s+(static\s+)?/, function (_, a, s) {
      return s ? 'static ' : '';
    })
    .replace(/\s+/g, ' ')
    .trim();
}

function signatures(type, names, warn) {
  const lines = [];
  for (const name of names) {
    const found = type.members.filter(function (m) { return m.name === name; });
    if (!found.length) {
      warn.push(type.id + '.' + name + ' does not exist in api.json');
      continue;
    }
    const seen = new Set();
    for (const m of found) {
      const sig = stripMods(m.sig);
      if (!sig || seen.has(sig)) continue;
      seen.add(sig);
      lines.push(sig);
    }
  }
  return lines;
}

function wrapCsv(items, width) {
  const lines = [];
  let line = '';
  for (const item of items) {
    if (line && line.length + item.length + 2 > width) {
      lines.push(line.replace(/,$/, ''));
      line = '';
    }
    line += item + ', ';
  }
  if (line) lines.push(line.replace(/,\s*$/, ''));
  return lines;
}

function build(lang) {
  lang = lang || 'es';
  const T0 = T[lang];
  const base = BASE + (lang === 'en' ? 'en/' : '');
  const fill = function (s) { return String(s).replace(/\{base\}/g, base); };
  const api = readApi(lang);
  const byId = new Map(api.types.map(function (t) { return [t.id, t]; }));
  const warn = [];
  const out = [];
  const p = function (s) { out.push(s === undefined ? '' : s); };

  p(T0.title);
  p('');
  p(T0.subtitle);
  p(T0.selfContained);
  p(T0.ifNotHere);
  p(fill(T0.links));
  p('');
  p(T0.rulesTitle);
  p('');
  for (const rule of T0.rules) p(rule);
  p('');
  p(T0.skeletonTitle);
  p('');
  p('```csharp');
  for (const line of T0.skeleton) p(line);
  p('```');
  p('');
  p(T0.recipesTitle);
  p('');
  p('```csharp');
  for (const line of T0.recipes) p(line);
  p('```');
  p('');
  p(T0.weaponsTitle);
  p('');
  for (const line of T0.weaponsTable) p(line);
  for (const w of WEAPONS) {
    const note = w[3] ? (T0.weaponNotes[w[3]] || '') : '';
    p('| `WeaponType.' + w[0] + '` | ' + w[1] + ' | ' +
      (w[2] ? '`WeaponModel.' + w[2] + '`' : '—') + ' | ' + note + ' |');
  }
  p('');
  p(T0.weaponsIntro);
  p('');

  const wt = byId.get('WeaponType');
  if (wt && wt.enumValues) {
    p(T0.weaponTypeTitle);
    p('');
    p('```');
    for (const line of wrapCsv(wt.enumValues.map(function (v) {
      return v.name + '=' + v.value;
    }), 78)) p(line);
    p('```');
    p('');
  }

  const wm = byId.get('WeaponModel');
  if (wm) {
    p(T0.weaponModelTitle);
    p('');
    p('```');
    for (const line of wrapCsv(wm.members.map(function (m) { return 'WeaponModel.' + m.name; }), 78)) p(line);
    p('```');
    p('');
  }

  p(T0.exactApiTitle);
  p('');
  for (const spec of TYPES) {
    const type = byId.get(spec.id);
    if (!type) { warn.push('missing type ' + spec.id); continue; }
    p('### `' + spec.id + '`');
    p('');
    p(T0.typeNotes[spec.id] || '');
    p('');
    p('```csharp');
    for (const sig of signatures(type, spec.members, warn)) p(sig);
    p('```');
    p('');
  }

  p(T0.moreTitle);
  p('');
  for (const line of T0.moreLinks) p(fill(line));
  p('');

  for (const w of warn) console.warn('  warning: ' + w);
  return out.join('\n').replace(/\s+$/, '') + '\n';
}

function main() {
  for (const lang of ['es', 'en']) {
    const text = build(lang);
    const size = Buffer.byteLength(text, 'utf8');
    const out = path.join(WEB, T[lang].out);
    fs.mkdirSync(path.dirname(out), { recursive: true });
    fs.writeFileSync(out, text, 'utf8');
    console.log('  ' + T[lang].out + '  ' + (size / 1024).toFixed(1).replace('.', ',') + ' KB');
    if (size > BUDGET) {
      console.warn('  ' + T[lang].warnBudget + (BUDGET / 1024) + T[lang].warnBudgetTail);
    }
  }
}

if (require.main === module) main();

module.exports = { main: main, build: build };
