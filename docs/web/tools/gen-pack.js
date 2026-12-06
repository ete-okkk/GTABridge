/* =====================================================================
   GTABridge — llms-pegado.txt
   Un solo fichero `text/plain` y pequeño (~17 KB) con lo necesario para
   escribir un plugin típico: esqueleto, reglas, recetas y las firmas
   exactas de los miembros que se usan de verdad.

   Existe porque un chat con navegación limitada (límite de peticiones o
   rechazo de `text/markdown`) no llega a las páginas `.md`. Esto se pega
   en la conversación y no depende de ninguna petición.

   Las firmas salen de api.json (no se escriben a mano), así que no
   pueden desviarse de la API. Uso: node docs/web/tools/gen-pack.js
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const OUT = path.join(WEB, 'llms-pegado.txt');
const BASE = (process.env.GTABRIDGE_DOCS_BASE || 'https://ete-okkk.github.io/GTABridge/')
  .replace(/\/?$/, '/');

const BUDGET = 22 * 1024;

/* Miembros que se incluyen por tipo. Solo los que aparecen en las recetas
   y en el 90 % de los plugins; el resto está en api/<Tipo>.md. */
const TYPES = [
  {
    id: 'Ped', note: 'Cualquier personaje: jugador, peatón o actor. Es un struct.',
    members: ['Create', 'CreateInsideCar', 'FromHandle', 'AddArmor', 'GetArmor',
      'SetHealth', 'GetHealth', 'GiveWeapon', 'SetCurrentWeapon', 'SetCoordinates',
      'GetCoordinates', 'SetHeading', 'GetHeading', 'SetObjGotoCoordOnFoot',
      'SetObjEnterCarAsDriver', 'SetObjKillCharOnFoot', 'PlayAnimation', 'SetInvincible',
      'TurnToFaceCoord', 'WarpIntoCar', 'WarpFromCarToCoord', 'Delete',
      'MarkAsNoLongerNeeded', 'Health', 'Armour', 'Position', 'Heading', 'Exists',
      'IsDead', 'CurrentCar']
  },
  {
    id: 'Car', note: 'Un vehículo. Crea con Car.Create: elige la clase nativa correcta.',
    members: ['Create', 'FromHandle', 'SetColors', 'SetHealth', 'GetHealth',
      'SetCoordinates', 'GetCoordinates', 'SetHeading', 'GetHeading', 'SetForwardSpeed',
      'SetCruiseSpeed', 'SetDrivingStyle', 'GotoCoordinates', 'TurnToFaceCoord', 'SetIdle',
      'LockDoors', 'UnlockDoors', 'WarpPedIn', 'Explode', 'Delete', 'MarkAsNoLongerNeeded',
      'Health', 'Position', 'Heading', 'Speed', 'Driver', 'Passenger', 'Model', 'Exists']
  },
  {
    id: 'Player', note: 'El jugador local. Player.Local es el atajo.',
    members: ['Local', 'Ped', 'Position', 'Health', 'Armour', 'WantedLevel', 'Money',
      'IsPlaying', 'InCar', 'CurrentCar', 'IsOnFoot', 'IsDead', 'GiveWeapon',
      'SetCurrentWeapon', 'SetHealth', 'SetCoordinates', 'AddMoney', 'SetWantedLevel',
      'ClearWantedLevel', 'SetControl', 'SetSkin']
  },
  {
    id: 'Game', note: 'Fachada: estado, jugador y atajos de alto nivel.',
    members: ['IsPlaying', 'Player', 'SpawnVehicle', 'Hud', 'Camera', 'World', 'Input',
      'Mouse', 'Radar', 'Script']
  },
  {
    id: 'Streaming', note: 'Carga de modelos. Nada se crea sin pedir su modelo antes.',
    members: ['LoadModel', 'RequestModel', 'HasModelLoaded', 'LoadAllModelsNow',
      'MarkModelAsNoLongerNeeded', 'ReleaseModel', 'RequestCollision']
  },
  {
    id: 'Wait', note: 'Esperas de una corrutina (yield return).',
    members: ['Until', 'While', 'Ms', 'Frames']
  },
  {
    id: 'Text', note: 'Texto en pantalla: GXT, ayuda y estilos.',
    members: ['Print', 'PrintBig', 'PrintHelp', 'PrintNow', 'PrintWithNumber',
      'ClearPrints', 'ClearHelp']
  },
  {
    id: 'Hud', note: 'Radar, contadores, temporizador y dibujo 2D.',
    members: ['DisplayRadar', 'SetRadarVisible', 'ShowCounter', 'ClearCounter',
      'DisplayTimer', 'ClearTimer', 'DrawRect', 'DrawSprite']
  },
  {
    id: 'Blip', note: 'Marcas del radar. Se borran solas con MissionScope.',
    members: ['AddForCoord', 'AddForPed', 'AddForCar', 'AddForObject', 'AddForPickup',
      'SetColor', 'ChangeDisplay', 'Remove', 'Exists', 'Handle']
  },
  {
    id: 'World', note: 'Clima, suelo, áreas, fuego y explosiones.',
    members: ['GetGroundZFor3DCoord', 'GroundZ', 'SetWeather', 'SetWeatherNow',
      'SetTimeScale', 'ClearArea', 'ClearAreaOfCars', 'ClearAreaOfChars', 'CreateFire',
      'Explosion', 'HasLineOfSight']
  },
  {
    id: 'Model', note: 'Modelo de ped, vehículo u objeto (.ide). No cubre armas.',
    members: ['FromId', 'Find', 'TryFind', 'Name', 'Id', 'IsPed', 'IsVehicle', 'IsLoaded',
      'Male01', 'Infernus', 'Admiral', 'Taxi', 'Police', 'Rhino', 'Maverick']
  },
  {
    id: 'MissionScope', note: 'Borra o marca lo creado dentro al salir, aunque falle.',
    members: ['Begin', 'Current', 'Cleanup', 'Keep', 'CleanupMode', 'IsActive']
  }
];

/* WeaponType (id) -> WeaponModel. Solo las filas comprobadas: las que
   tienen alias con el mismo nombre en WeaponModel, o nombre de catálogo
   idéntico. El resto: WeaponModel.Find("nombre") o
   CWeaponInfo.GetWeaponInfo(tipo).ModelId. */
const WEAPONS = [
  ['Unarmed', 0, '', 'sin arma: no hay modelo que cargar'],
  ['BrassKnuckles', 1, 'BrassKnuckle', 'puños'],
  ['GolfClub', 3, 'GolfClub', ''],
  ['NightStick', 4, 'Nightstick', ''],
  ['Knife', 5, 'Knife', 'el modelo es knifecur'],
  ['BaseballBat', 6, 'BaseballBat', ''],
  ['Katana', 10, 'Katana', ''],
  ['Chainsaw', 11, 'Chainsaw', ''],
  ['Grenade', 12, 'Grenade', ''],
  ['Teargas', 14, 'TearGas', ''],
  ['Molotov', 15, 'Molotov', ''],
  ['Rocket', 16, 'Rocket', 'el proyectil, no el lanzador'],
  ['Pistol', 17, 'Pistol', 'el modelo es colt45; NO es WeaponType.Colt45'],
  ['Python', 18, 'Python', 'revólver'],
  ['Shotgun', 19, 'Shotgun', 'el modelo es chromegun'],
  ['Spas12', 20, 'Spas12', 'el modelo es shotgspa'],
  ['Mp5', 25, 'Mp5', 'el modelo es mp5lng; NO es WeaponType.MP5'],
  ['M4', 26, 'M4', ''],
  ['Sniper', 28, 'SniperRifle', 'el modelo es sniper'],
  ['RocketLauncher', 30, 'RocketLauncher', 'el modelo es rocketla'],
  ['Flamethrower', 31, 'Flamethrower', 'el modelo es flame'],
  ['Detonator', 34, 'Detonator', 'el modelo es bomb']
];

function readApi() {
  return JSON.parse(fs.readFileSync(path.join(WEB, 'api.json'), 'utf8'));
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
      warn.push(type.id + '.' + name + ' no existe en api.json');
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

function build() {
  const api = readApi();
  const byId = new Map(api.types.map(function (t) { return [t.id, t]; }));
  const warn = [];
  const out = [];
  const p = function (s) { out.push(s === undefined ? '' : s); };

  p('# GTABridge: paquete para pegar en un chat');
  p('');
  p('> SDK .NET (net48, x86) para plugins y mods de **GTA Vice City 1.0 EN** en C#.');
  p('> Este fichero es autocontenido: pégalo entero y trabaja solo con lo que dice.');
  p('> Si algo no está aquí, está en la documentación completa:');
  p('> ' + BASE + 'llms.txt | una página: ' + BASE + '<id>/ | un tipo: ' + BASE + 'api/<Tipo>/');
  p('');
  p('## Reglas que no se negocian');
  p('');
  p('1. **Un plugin es una clase que hereda de `Script`** y sobrescribe');
  p('   `protected override IEnumerator Main()`. No existe `Run()`.');
  p('2. **Las esperas son `Wait.*`**: `Wait.Frames(n)`, `Wait.Ms(n)`,');
  p('   `Wait.Until(cond)`, `Wait.While(cond)`. No existe `Wait(n)`.');
  p('3. **Las teclas se heredan**: `IsKeyJustPressed(Keys.F5)` dentro de `Script`/');
  p('   `VCPlugin`. `Keys` es `System.Windows.Forms.Keys` (hace falta el `using`).');
  p('   No existe `Input.IsKeyJustPressed`. La alternativa con la capa de comandos es');
  p('   `Pad.IsKeyJustPressed(KeyCode.F5)`.');
  p('4. **Nada se crea sin cargar su modelo antes**:');
  p('   `yield return Streaming.LoadModel(model);`. Si falta, `Ped.Create`,');
  p('   `Car.Create` y `GiveWeapon` lanzan `GameplayException.ModelNotLoaded`.');
  p('5. **`Model` no cubre las armas.** Un arma son dos cosas: `WeaponType.Pistol`');
  p('   (lo que el ped lleva) y `WeaponModel.Pistol` (el objeto visible). Se carga el');
  p('   **modelo** y se entrega el **tipo**. `Model.Colt45` no existe.');
  p('6. **`Ped` es un struct**: `ped != null` siempre es cierto. Usa `ped.Exists`.');
  p('7. **La armadura es `Armour`** (británico) en la fachada: `ped.Armour = 100f;`.');
  p('   Los comandos Sanny conservan `AddArmor`/`GetArmor`. `ped.Armor` no existe.');
  p('8. **Grados, no radianes**: `SetHeading(90)`, `Create(..., heading)` y');
  p('   `GetHeading()` usan la convención de Sanny.');
  p('9. **Lo que creas se limpia**: `MissionScope.Begin("nombre")` marca ped, coche y');
  p('   blip; al salir del `using` los borra aunque haya excepción.');
  p('10. **No inventes miembros.** Si no está en este fichero, dilo y pide');
  p('    `api/<Tipo>.md`; no lo deduzcas de Unity, San Andreas ni Sanny.');
  p('');
  p('## Esqueleto completo');
  p('');
  p('```csharp');
  p('using System.Collections;');
  p('using System.Windows.Forms;      // Keys');
  p('using GTABridge;                 // PluginInfo');
  p('using GTABridge.Gameplay;        // Script, Wait, Streaming, Model, Ped, Car, Player');
  p('');
  p('[PluginInfo(Id = "MiPlugin", Author = "tu nombre", Version = "1.0.0", Game = "VC")]');
  p('public sealed class MiPlugin : Script');
  p('{');
  p('    protected override IEnumerator Main()');
  p('    {');
  p('        yield return Wait.Until(() => Game.IsPlaying);   // menú, carga, muerte');
  p('');
  p('        while (true)');
  p('        {');
  p('            yield return Wait.Frames(1);');
  p('            if (!IsKeyJustPressed(Keys.F5)) continue;');
  p('');
  p('            yield return Streaming.LoadModel(Model.Male01);');
  p('            yield return Streaming.LoadModel(WeaponModel.M4);');
  p('');
  p('            using (MissionScope.Begin("MiPlugin"))');
  p('            {');
  p('                Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);');
  p('                actor.GiveWeapon(WeaponType.M4, 500);');
  p('                Blip.AddForPed(actor, BlipColor.Yellow);');
  p('                Text.PrintHelp("Actor creado.");');
  p('                yield return Wait.Ms(10000);');
  p('            }');
  p('        }');
  p('    }');
  p('}');
  p('```');
  p('');
  p('## Recetas cortas');
  p('');
  p('```csharp');
  p('// Coche en la posición del jugador');
  p('yield return Streaming.LoadModel(Model.Infernus);');
  p('Car coche = Car.Create(Model.Infernus, Player.Local.Position, 90f);');
  p('coche.SetColors(1, 1);');
  p('Blip.AddForCar(coche, BlipColor.Yellow);');
  p('');
  p('// Curar y armar al jugador (los modelos, antes)');
  p('yield return Streaming.LoadModel(WeaponModel.Colt45);');
  p('Ped yo = Player.Local.Ped;');
  p('yo.Health = 100f;');
  p('yo.Armour = 100f;');
  p('yo.GiveWeapon(WeaponType.Pistol, 150);');
  p('yo.SetCurrentWeapon(WeaponType.Pistol);');
  p('');
  p('// HUD y radar');
  p('Hud.DisplayRadar(true);');
  p('Hud.ShowCounter(0, 500);');
  p('Text.Print("Hola", 3000);');
  p('');
  p('// Una sola vez, no cada frame');
  p('if (IsKeyJustPressed(Keys.F6)) { /* acción */ }');
  p('```');
  p('');
  p('## Armamento: WeaponType -> WeaponModel');
  p('');
  p('| WeaponType | id | WeaponModel | nota |');
  p('| --- | --- | --- | --- |');
  for (const w of WEAPONS) {
    p('| `WeaponType.' + w[0] + '` | ' + w[1] + ' | ' +
      (w[2] ? '`WeaponModel.' + w[2] + '`' : '—') + ' | ' + w[3] + ' |');
  }
  p('');
  p('Carga el modelo con `yield return Streaming.LoadModel(WeaponModel.X);` y entrega');
  p('el tipo con `ped.GiveWeapon(WeaponType.X, balas);`. Para un arma que no esté en la');
  p('tabla: `int id = CWeaponInfo.GetWeaponInfo(tipo).ModelId;` (wrapper de ViceCity).');
  p('');

  const wt = byId.get('WeaponType');
  if (wt && wt.enumValues) {
    p('### Todos los valores de `WeaponType`');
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
    p('### Nombres de `WeaponModel`');
    p('');
    p('```');
    for (const line of wrapCsv(wm.members.map(function (m) { return 'WeaponModel.' + m.name; }), 78)) p(line);
    p('```');
    p('');
  }

  p('## API exacta (firmas copiadas de `api.json`)');
  p('');
  for (const spec of TYPES) {
    const type = byId.get(spec.id);
    if (!type) { warn.push('falta el tipo ' + spec.id); continue; }
    p('### `' + spec.id + '`');
    p('');
    p(spec.note);
    p('');
    p('```csharp');
    for (const sig of signatures(type, spec.members, warn)) p(sig);
    p('```');
    p('');
  }

  p('## Si necesitas más');
  p('');
  p('- Mapa: ' + BASE + 'llms.txt');
  p('- Una guía: ' + BASE + 'quickstart/ | ' + BASE + 'recetas-jugador/ | ' + BASE + 'ref-comandos/');
  p('- Un tipo: ' + BASE + 'api/Ped/ | ' + BASE + 'api/Car/ | ' + BASE + 'api/Game/');
  p('- Todo junto (para un agente con fichero): ' + BASE + 'llms-full.txt');
  p('');

  for (const w of warn) console.warn('  aviso: ' + w);
  return out.join('\n').replace(/\s+$/, '') + '\n';
}

function main() {
  const text = build();
  const size = Buffer.byteLength(text, 'utf8');
  fs.writeFileSync(OUT, text, 'utf8');
  console.log('  llms-pegado.txt  ' + (size / 1024).toFixed(1).replace('.', ',') + ' KB');
  if (size > BUDGET) {
    console.warn('  aviso: llms-pegado.txt supera ' + (BUDGET / 1024) + ' KB; recorta miembros');
  }
}

if (require.main === module) main();

module.exports = { main: main, build: build };
