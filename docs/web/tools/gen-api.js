'use strict';
/* =====================================================================
   GTABridge — Generador de la referencia API
   Parsea el código C# del SDK y emite docs/web/content/api-data.js con
   la información estructurada de cada tipo público (clase/struct/enum):
   resumen, miembros, firmas, parámetros y docs XML.

   Uso:  node docs/web/tools/gen-api.js
   ===================================================================== */

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const ROOT = path.resolve(WEB, '..', '..');
const OUT = path.join(WEB, 'content', 'api-data.js');
const OUT_EN = path.join(WEB, 'content', 'api-data.en.js');
const API_JSON = path.join(WEB, 'api.json');
const API_JSON_EN = path.join(WEB, 'api.en.json');
const I18N_DIR = path.join(WEB, 'i18n');
const EN_TRANSLATIONS = path.join(I18N_DIR, 'api.en.json');
const EN_PARAMS = path.join(I18N_DIR, 'api.en.params.json');
const EN_RETURNS = path.join(I18N_DIR, 'api.en.returns.json');
const EN_NOTES = path.join(I18N_DIR, 'api.en.notes.json');
const EN_TEMPLATE = path.join(I18N_DIR, 'api.en.template.json');

const SOURCES = [
  { dir: 'GTABridge/Base', ns: 'GTABridge' },
  { dir: 'GTABridge/ViceCity', ns: 'GTABridge.ViceCity' },
  { dir: 'GTABridge/Gameplay', ns: 'GTABridge.Gameplay' },
  { dir: 'GTABridge/Generated/ViceCity', ns: 'GTABridge.ViceCity' }
];

/* ----------------------------------------------------------- utilidades */

function walk(dir, out) {
  out = out || [];
  let entries;
  try { entries = fs.readdirSync(dir, { withFileTypes: true }); }
  catch (e) { return out; }
  for (const e of entries) {
    const p = path.join(dir, e.name);
    if (e.isDirectory()) walk(p, out);
    else if (e.name.endsWith('.cs')) out.push(p);
  }
  return out;
}

/* Quita comentarios y neutraliza cadenas/caracteres para poder contar llaves.
   Conserva el número de líneas. */
function stripCode(src) {
  let out = '';
  let i = 0;
  const n = src.length;
  while (i < n) {
    const c = src[i];
    const c2 = src.substr(i, 2);
    if (c2 === '//') { while (i < n && src[i] !== '\n') i++; continue; }
    if (c2 === '/*') {
      i += 2;
      while (i < n && !(src[i] === '*' && src[i + 1] === '/')) { if (src[i] === '\n') out += '\n'; i++; }
      i += 2; continue;
    }
    if (c === '@' && src[i + 1] === '"') {
      out += '""'; i += 2;
      while (i < n) { if (src[i] === '"') { if (src[i + 1] === '"') { i += 2; continue; } i++; break; } if (src[i] === '\n') out += '\n'; i++; }
      continue;
    }
    if (c === '"') {
      out += '""'; i++;
      while (i < n) { if (src[i] === '\\') { i += 2; continue; } if (src[i] === '"') { i++; break; } i++; }
      continue;
    }
    if (c === "'") {
      out += "''"; i++;
      while (i < n) { if (src[i] === '\\') { i += 2; continue; } if (src[i] === "'") { i++; break; } i++; }
      continue;
    }
    out += c; i++;
  }
  return out;
}

function cleanXml(s) {
  return String(s).replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim();
}

function parseXml(xml) {
  const out = { params: {} };
  if (!xml) return out;
  let m;
  m = /<summary>([\s\S]*?)<\/summary>/.exec(xml); if (m) out.summary = cleanXml(m[1]);
  m = /<remarks>([\s\S]*?)<\/remarks>/.exec(xml); if (m) out.remarks = cleanXml(m[1]);
  m = /<returns>([\s\S]*?)<\/returns>/.exec(xml); if (m) out.returns = cleanXml(m[1]);
  m = /<value>([\s\S]*?)<\/value>/.exec(xml); if (m) out.value = cleanXml(m[1]);
  const re = /<param\s+name="([^"]+)"\s*>([\s\S]*?)<\/param>/g;
  let pm;
  while ((pm = re.exec(xml))) out.params[pm[1]] = cleanXml(pm[2]);
  return out;
}

/* Recoge el bloque de comentarios inmediatamente encima de la línea idx. */
function docsAbove(lines, idx) {
  const xml = [], note = [];
  let j = idx - 1;
  let sawAttr = false;
  while (j >= 0) {
    const t = lines[j].trim();
    if (t === '') { if (sawAttr) { j--; continue; } break; }
    if (t.startsWith('[')) { sawAttr = true; j--; continue; }
    if (t.startsWith('///')) { xml.unshift(t.replace(/^\/\/\/\s?/, '')); j--; continue; }
    if (t.startsWith('//')) { note.unshift(t.replace(/^\/\/\s?/, '')); j--; continue; }
    break;
  }
  return { xml: xml.join('\n'), note: note.join('\n') };
}

/* Acumula una declaración desde la línea start hasta encontrar { ; o => a nivel 0.
   Devuelve { text, term } (text NO incluye el terminador). */
function collectDeclaration(lines, start) {
  let text = '';
  let depth = 0;
  for (let i = start; i < lines.length && i < start + 12; i++) {
    const raw = lines[i];
    for (let k = 0; k < raw.length; k++) {
      const c = raw[k];
      if (c === '(') { depth++; text += c; continue; }
      if (c === ')') { depth--; text += c; continue; }
      if (depth === 0 && (c === '{' || c === ';')) return { text: text.trim(), term: c };
      if (depth === 0 && c === '=' && raw[k + 1] === '>') return { text: text.trim(), term: '=>' };
      text += c;
    }
    text += ' ';
  }
  return { text: text.trim(), term: ';' };
}

/* Divide parámetros por comas de nivel superior. */
function splitParams(s) {
  const out = [];
  let depth = 0, cur = '';
  for (let i = 0; i < s.length; i++) {
    const c = s[i];
    if (c === '<' || c === '(' || c === '[') depth++;
    else if (c === '>' || c === ')' || c === ']') depth--;
    if (c === ',' && depth === 0) { out.push(cur.trim()); cur = ''; continue; }
    cur += c;
  }
  if (cur.trim()) out.push(cur.trim());
  return out.filter(Boolean);
}

/* Quita TODOS los modificadores iniciales. Un solo .replace(/^.../g) solo quita el
   primero (la bandera g no repite anclas '^'), y dejaba tipos como "static int" o
   "new const uint". */
const MODIFIER = /^(?:public|protected|private|internal|static|virtual|override|abstract|sealed|new|unsafe|async|extern|partial|implicit|explicit|readonly|const|volatile)\s+/;

function stripModifiers(s) {
  let previous;
  do {
    previous = s;
    s = s.replace(MODIFIER, '').trim();
  } while (s !== previous);
  return s;
}

function parseParam(p) {
  p = p.replace(/\s*=\s*[^=].*$/, '').trim();          // quita valor por defecto
  const mods = [];
  let rest = p;
  let m;
  while ((m = /^(ref|out|in|params|this)\s+/.exec(rest))) { mods.push(m[1]); rest = rest.slice(m[0].length); }
  const parts = rest.split(/\s+/);
  const name = parts.length > 1 ? parts.pop() : '';
  const type = parts.join(' ');
  return { name, type, mods };
}

/* --------------------------------------------------------------- parser */

/* Captura la declaración completa de un miembro (firma + cuerpo). */
function collectFull(lines, start) {
  let depth = 0, saw = false, text = '';
  for (let i = start; i < lines.length && i < start + 200; i++) {
    const l = lines[i];
    text += l + '\n';
    for (let k = 0; k < l.length; k++) {
      if (l[k] === '{') { depth++; saw = true; }
      else if (l[k] === '}') depth--;
    }
    if (saw && depth === 0) return text;
    if (!saw && depth === 0 && /;\s*$/.test(l)) return text;
  }
  return text;
}

/* Extrae la dirección nativa y el offset de un miembro desde su cuerpo. */
function extractMeta(full) {
  const meta = {};
  let m = /CallFunction<[^>]*>\(\s*(0x[0-9A-Fa-f]+)/.exec(full);
  if (m) meta.addr = m[1].toLowerCase();
  if (!meta.addr) {
    m = /CallVirtualFunction[^;]*?,\s*(0x[0-9A-Fa-f]+)/.exec(full);
    if (m) meta.addr = m[1].toLowerCase();
  }
  if (!meta.addr) {
    m = /Memory\.(?:Read|Write)[A-Za-z0-9_]*\(\s*(0x[0-9A-Fa-f]+)/.exec(full);
    if (m) meta.addr = m[1].toLowerCase();
  }
  const o = /BaseAddress\s*\+\s*(0x[0-9A-Fa-f]+|\d+)/.exec(full);
  if (o) meta.offset = o[1].indexOf('0x') === 0 ? o[1].toLowerCase() : ('0x' + Number(o[1]).toString(16));
  return meta;
}

/* =================================================== descripciones auto */
const VERBS = {
  get: 'Devuelve', set: 'Establece', is: 'Comprueba si', are: 'Comprueba si', has: 'Comprueba si',
  can: 'Comprueba si puede', add: 'Añade', remove: 'Elimina', delete: 'Elimina', clear: 'Limpia',
  create: 'Crea', make: 'Crea', construct: 'Construye', find: 'Busca', load: 'Carga', save: 'Guarda',
  draw: 'Dibuja', render: 'Renderiza', init: 'Inicializa', initialise: 'Inicializa', initialize: 'Inicializa',
  update: 'Actualiza', process: 'Procesa', shutdown: 'Libera', destroy: 'Destruye', release: 'Libera',
  register: 'Registra', start: 'Inicia', stop: 'Detiene', show: 'Muestra', play: 'Reproduce',
  test: 'Comprueba', enable: 'Activa', disable: 'Desactiva', request: 'Solicita', refresh: 'Refresca',
  reset: 'Restablece', apply: 'Aplica', compute: 'Calcula', calculate: 'Calcula', generate: 'Genera',
  choose: 'Elige', stream: 'Transmite', copy: 'Copia', move: 'Mueve', attach: 'Vincula', detach: 'Desvincula',
  sort: 'Ordena', fill: 'Rellena', limit: 'Limita', normalize: 'Normaliza', transform: 'Transforma',
  convert: 'Convierte', addref: 'Incrementa las referencias de', removeref: 'Decrementa las referencias de',
  getnum: 'Devuelve el número de', setnum: 'Establece el número de', getis: 'Comprueba si',
  lock: 'Bloquea', unlock: 'Desbloquea', suspend: 'Suspende', resume: 'Reanuda', toggle: 'Alterna'
};

const TOK = {
  player: 'jugador', ped: 'ped', peds: 'peds', vehicle: 'vehículo', vehicles: 'vehículos', car: 'coche',
  cars: 'coches', bike: 'moto', boat: 'barco', heli: 'helicóptero', plane: 'avión', train: 'tren',
  weapon: 'arma', weapons: 'armas', health: 'salud', armour: 'armadura', armor: 'armadura', money: 'dinero',
  camera: 'cámara', cam: 'cámara', radar: 'radar', world: 'mundo', model: 'modelo', models: 'modelos',
  info: 'información', zone: 'zona', zones: 'zonas', time: 'tiempo', clock: 'reloj', weather: 'clima',
  marker: 'marcador', markers: 'marcadores', particle: 'partícula', particles: 'partículas', color: 'color',
  colour: 'color', colors: 'colores', colours: 'colores', scale: 'escala', position: 'posición',
  pos: 'posición', coors: 'coordenadas', coord: 'coordenada', coords: 'coordenadas', angle: 'ángulo',
  speed: 'velocidad', velocity: 'velocidad', frame: 'frame', frames: 'frames', script: 'script',
  scripts: 'scripts', text: 'texto', game: 'juego', handle: 'handle', index: 'índice', count: 'recuento',
  size: 'tamaño', name: 'nombre', names: 'nombres', state: 'estado', status: 'estado', type: 'tipo',
  flags: 'flags', data: 'datos', file: 'fichero', files: 'ficheros', line: 'línea', lines: 'líneas',
  point: 'punto', points: 'puntos', range: 'rango', radius: 'radio', height: 'altura', width: 'anchura',
  target: 'objetivo', mission: 'misión', sound: 'sonido', radio: 'radio', gang: 'banda', gangs: 'bandas',
  fire: 'fuego', fires: 'incendios', water: 'agua', door: 'puerta', doors: 'puertas', wheel: 'rueda',
  wheels: 'ruedas', engine: 'motor', light: 'luz', lights: 'luces', damage: 'daño', ref: 'referencia',
  refs: 'referencias', references: 'referencias', pool: 'pool', sector: 'sector', sectors: 'sectores',
  node: 'nodo', nodes: 'nodos', path: 'ruta', route: 'ruta', heading: 'rumbo', force: 'fuerza',
  mass: 'masa', turn: 'giro', brake: 'freno', suspension: 'suspensión', gear: 'marcha', gears: 'marchas',
  blip: 'blip', blips: 'blips', sprite: 'sprite', icon: 'icono', map: 'mapa', hud: 'HUD', font: 'fuente',
  fonts: 'fuentes', screen: 'pantalla', rect: 'rectángulo', polygon: 'polígono', texture: 'textura',
  volume: 'volumen', station: 'emisora', track: 'pista', clip: 'cargador', ammo: 'munición',
  reload: 'recarga', shot: 'disparo', bullet: 'bala', effect: 'efecto', effects: 'efectos',
  crosshair: 'mira', wanted: 'búsqueda', level: 'nivel', chaos: 'caos', cop: 'policía', cops: 'policías',
  skin: 'skin', stat: 'estadística', stats: 'estadísticas', clump: 'clump', anim: 'animación',
  animation: 'animación', block: 'bloque', assoc: 'asociación', blend: 'mezcla', cutscene: 'cutscene',
  system: 'sistema', sample: 'muestra', channel: 'canal', audio: 'audio', current: 'actual',
  next: 'siguiente', previous: 'anterior', first: 'primero', last: 'último', max: 'máximo', min: 'mínimo',
  total: 'total', free: 'libre', used: 'usados', active: 'activo', enabled: 'habilitado', visible: 'visible',
  dead: 'muerto', loaded: 'cargado', inuse: 'en uso', num: 'número', number: 'número', id: 'identificador',
  offset: 'offset', address: 'dirección', ptr: 'puntero', line: 'línea', area: 'área', dist: 'distancia',
  distance: 'distancia', dir: 'dirección', matrix: 'matriz', vector: 'vector', result: 'resultado',
  out: 'salida', in: 'entrada', bool: 'booleano', value: 'valor', flag: 'flag', mask: 'máscara',
  level: 'nivel', alpha: 'alfa', red: 'rojo', green: 'verde', blue: 'azul', buffer: 'búfer',
  per: 'por', string: 'cadena', ptr: 'puntero', mask: 'máscara', poly: 'polígono',
  corner: 'esquina', corners: 'esquinas', delta: 'delta', step: 'paso', timer: 'temporizador',
  refresh: 'refresco', update: 'actualización', init: 'inicialización', spawn: 'aparición'
};

const SPECIAL = {
  Update: 'Actualiza el estado del subsistema (se llama una vez por frame).',
  Process: 'Procesa la lógica del subsistema.',
  Init: 'Inicializa el subsistema.',
  Initialise: 'Inicializa el subsistema.',
  Initialize: 'Inicializa el subsistema.',
  Shutdown: 'Libera y apaga el subsistema.',
  Render: 'Renderiza el subsistema.',
  Draw: 'Dibuja el subsistema.',
  Create: 'Crea una nueva instancia.',
  Reset: 'Restablece el estado a los valores por defecto.',
  ReInit: 'Reinicializa el subsistema.',
  InitPerFrame: 'Inicializa el estado por frame.',
  'this[]': 'Acceso indexado: devuelve el elemento del índice indicado.',
  BaseAddress: 'Dirección base del objeto en memoria.',
  _Size: 'Tamaño del tipo en bytes.',
  _vtable: 'Puntero a la tabla de métodos virtuales.',
  Placement: 'Matriz de posición y rotación (CPlaceable).'
};

/* Descripciones curadas por "Tipo.miembro" (tienen prioridad). */
const SPECIAL_M = {
  'CFont.PrintString': 'Dibuja el texto en las coordenadas indicadas (espacio de pantalla).',
  'CFont.PrintStringFromBottom': 'Dibuja el texto desde la parte inferior de la pantalla.',
  'CFont.SetColor': 'Establece el color del texto (recibe el CRGBA por referencia).',
  'CFont.SetDropColor': 'Establece el color de la sombra del texto.',
  'CFont.SetBackgroundColor': 'Establece el color de fondo del recuadro de texto.',
  'CFont.SetScale': 'Establece la escala del texto (anchura, altura).',
  'CFont.SetFontStyle': 'Selecciona el estilo de fuente (FONT_BANK/FONT_STANDARD/FONT_HEADING).',
  'CFont.GetStringWidth': 'Devuelve la anchura del texto en píxeles de pantalla.',
  'CFont.PrintChar': 'Dibuja un único carácter en la posición indicada.',
  'CFont.DrawFonts': 'Vuelca a pantalla el texto acumulado (lo llama el juego al final del frame).',
  'CFont.RenderFontBuffer': 'Renderiza el búfer de glifos acumulado.',
  'CFont.InitPerFrame': 'Reinicia el estado de la fuente al empezar el frame.',
  'CFont.Shutdown': 'Libera los recursos de la fuente.',
  'CFont.GetSprite': 'Devuelve el CSprite2d asociado a la fuente (para dibujar su textura).',
  'CSprite2d.DrawRect': 'Dibuja un rectángulo relleno con el color indicado.',
  'CSprite2d.DrawTriangle': 'Dibuja un triángulo relleno.',
  'CSprite2d.DrawQuad': 'Dibuja un cuadrilátero relleno.',
  'CSprite2d.DrawAnyRect': 'Dibuja un cuadrilátero con los cuatro vértices dados (triangle-strip).',
  'CSprite2d.DrawConvexPolygon': 'Dibuja un polígono convexo relleno.',
  'CWorld.Add': 'Añade la entidad al mundo (la registra en los sectores).',
  'CWorld.Remove': 'Quita la entidad del mundo.',
  'CWorld.FindGroundZForCoord': 'Devuelve la altura (Z) del suelo en las coordenadas (X, Y).',
  'CWorld.GetIsLineOfSightClear': 'Comprueba si hay línea de visión despejada entre dos puntos.',
  'CWorld.TriggerExplosion': 'Crea una explosión que afecta a las entidades dentro del radio.',
  'CVehicle.Create': 'Crea el vehículo del modelo indicado con la SUBCLASE correcta (coche, moto, barco, helicóptero, avión o tren).',
  'CModelInfo.GetModelInfo': 'Busca la información del modelo por id o por nombre.',
  'CModelInfo.IsVehicleModel': 'Comprueba si el id de modelo es un vehículo.',
  'CModelInfo.IsPedModel': 'Comprueba si el id de modelo es un ped.',
  'CModelInfo.GetVehicleModelType': 'Devuelve el tipo de vehículo (eVehicleType) del modelo.',
  'CStreaming.RequestModel': 'Solicita la carga del modelo en el streaming.',
  'CStreaming.HasModelLoaded': 'Comprueba si el modelo ya está cargado en memoria.',
  'CStreaming.LoadAllRequestedModels': 'Procesa la lista de peticiones y carga los modelos solicitados.',
  'CStreaming.RemoveModel': 'Libera el modelo del streaming.',
  'CPed.FindPlayerPed': 'Devuelve el ped del jugador principal.',
  'CPlayerPed.SetWantedLevel': 'Establece el nivel de búsqueda (estrellas) del jugador.',
  'CPlayerPed.SetWantedLevelNoDrop': 'Establece el nivel de búsqueda sin que pueda bajar.',
  'CPlayerPed.GetWantedLevel': 'Devuelve el nivel de búsqueda del jugador.',
  'CPlayerInfo.Player1': 'Estado del jugador 1 (el principal).',
  'CRadar.SetCoordBlip': 'Crea un blip de coordenada persistente (radar y mapa) y devuelve su índice.',
  'CRadar.SetEntityBlip': 'Crea un blip ligado a una entidad (coche, ped, objeto).',
  'CRadar.SetShortRangeCoordBlip': 'Crea un blip de coordenada de corto alcance.',
  'CRadar.ClearBlip': 'Elimina el blip indicado.',
  'CRadar.SetBlipSprite': 'Cambia el icono de un blip.',
  'CRadar.ChangeBlipColour': 'Cambia el color de un blip.',
  'CRadar.ChangeBlipDisplay': 'Cambia dónde se muestra el blip (marcador, radar, ambos o ninguno).',
  'CRadar.ChangeBlipScale': 'Cambia el tamaño de un blip.',
  'CRadar.ChangeBlipBrightness': 'Cambia el brillo de un blip.',
  'CRadar.ShowRadarMarker': 'Dibuja un marcador de mundo (dura un frame; los scripts lo replantan cada frame).',
  'CWeather.ForceWeatherNow': 'Cambia el clima inmediatamente.',
  'CWeather.ForceWeather': 'Cambia el clima con una transición.',
  'CClock.SetGameClock': 'Establece la hora del juego (horas, minutos).',
  'CClock.GetIsTimeInRange': 'Comprueba si la hora actual está dentro del rango dado.',
  'Scripting.Invoke': 'Ejecuta un opcode del motor de scripting desde C# (llamar en el hilo del juego).',
  'Scripting.InvokeVoid': 'Ejecuta un opcode ignorando el resultado.',
  'CTheScripts.Globals': 'Lee o escribe una variable global del script (offset desde ScriptSpace).',
  'CTheScripts.Locals': 'Lee o escribe una variable local de un CRunningScript.',
  'CTheZones.FindInformationZoneForPosition': 'Devuelve un PUNTERO al CZone de información bajo la posición (valida la dirección antes de leer el nombre).',
  'CTheZones.PointLiesWithinZone': 'Comprueba si un punto está dentro de una zona.',
  'C3dMarkers.PlaceMarker': 'Coloca un marcador 3D (flecha, cilindro…) y devuelve el marcador creado.',
  'CCamera.CamShake': 'Sacude la cámara; la fuerza escala con la distancia al punto indicado.',
  'D3D8Overlay.FillRect': 'Rellena un rectángulo con un color ARGB (atajo sobre DrawPrimitiveUP).',
  'Memory.ReadInt32': 'Lee un entero de 32 bits en la dirección indicada.',
  'Memory.WriteInt32': 'Escribe un entero de 32 bits en la dirección indicada.',
  'Memory.ReadFloat': 'Lee un float en la dirección indicada.',
  'Memory.WriteFloat': 'Escribe un float en la dirección indicada.',
  'Memory.ReadByte': 'Lee un byte en la dirección indicada.',
  'Memory.WriteByte': 'Escribe un byte en la dirección indicada.',
  'Memory.ReadString': 'Lee una cadena ASCII de longitud fija.',
  'Memory.HookEx': 'Instala un detour y devuelve un handle con acceso al original (trampolín).',
  'Memory.Hook': 'Instala un detour (sin acceso al original). Guarda el handle para que no se libere.',
  'Memory.CallFunction': 'Obtiene un delegado que invoca la función nativa en la dirección dada.',
  'Memory.Get': 'Lee de memoria un valor de tipo T (struct blittable) desde la dirección dada.',
  'Memory.Set': 'Escribe en memoria un valor de tipo T (struct blittable) en la dirección dada.',
  'Memory.WriteSpan': 'Escribe en memoria un bloque de datos de tipo T.',
  'HookHandle.GetOriginal': 'Devuelve el delegado del original (trampolín) para llamar a la función sin recursión.',
  'HookInstaller.Run': 'Ejecuta un trabajo en el hilo dedicado al instalador de hooks (evita el bloqueo de EasyCLR).',
  'ScriptParam.As': 'Interpreta el parámetro como el tipo T indicado.',
  'CommandResult.GetOutput': 'Devuelve el parámetro de salida (tag 2/3) que el juego escribió tras ejecutar el opcode.',
  'Scripting.Invoke2': 'Ejecuta un opcode del motor de scripting desde C#.',
  'CRGBA.r': 'Componente rojo (0-255).',
  'CRGBA.g': 'Componente verde (0-255).',
  'CRGBA.b': 'Componente azul (0-255).',
  'CRGBA.a': 'Canal alfa: transparencia (0 = transparente, 255 = opaco).',
  'RwTexCoords.U': 'Coordenada de textura U (horizontal, 0..1).',
  'RwTexCoords.V': 'Coordenada de textura V (vertical, 0..1).',
  'RwV3d.x': 'Coordenada X.',
  'RwV3d.y': 'Coordenada Y.',
  'RwV3d.z': 'Coordenada Z.',
  'CVector.X': 'Componente X (coordenada).',
  'CVector.Y': 'Componente Y (coordenada).',
  'CVector.Z': 'Componente Z (altura).',
  'CVector2D.X': 'Componente X (coordenada).',
  'CVector2D.Y': 'Componente Y (coordenada).',
  'CAutoPilot.unknown': 'Bytes reservados (relleno sin uso conocido).',
  'tPickupMessage.fW': 'Anchura del mensaje en píxeles.',
  'tPickupMessage.fH': 'Altura del mensaje en píxeles.'
};

/* ------------------------------------------------------ versión inglesa */
/* Las descripciones automáticas se generan en el idioma del sitio. Las
   curadas (SPECIAL_M) también tienen su copia inglesa; lo que falte se queda
   en español y aparece en el informe de cobertura. */
const VERBS_EN = {
  get: 'Returns', set: 'Sets', is: 'Checks whether', are: 'Checks whether', has: 'Checks whether',
  can: 'Checks whether it can', add: 'Adds', remove: 'Removes', delete: 'Removes', clear: 'Clears',
  create: 'Creates', make: 'Creates', construct: 'Constructs', find: 'Finds', load: 'Loads', save: 'Saves',
  draw: 'Draws', render: 'Renders', init: 'Initializes', initialise: 'Initializes', initialize: 'Initializes',
  update: 'Updates', process: 'Processes', shutdown: 'Shuts down', destroy: 'Destroys', release: 'Releases',
  register: 'Registers', start: 'Starts', stop: 'Stops', show: 'Shows', play: 'Plays',
  test: 'Checks', enable: 'Enables', disable: 'Disables', request: 'Requests', refresh: 'Refreshes',
  reset: 'Resets', apply: 'Applies', compute: 'Computes', calculate: 'Computes', generate: 'Generates',
  choose: 'Chooses', stream: 'Streams', copy: 'Copies', move: 'Moves', attach: 'Attaches', detach: 'Detaches',
  sort: 'Sorts', fill: 'Fills', limit: 'Limits', normalize: 'Normalizes', transform: 'Transforms',
  convert: 'Converts', addref: 'Increments the reference count of', removeref: 'Decrements the reference count of',
  getnum: 'Returns the number of', setnum: 'Sets the number of', getis: 'Checks whether',
  lock: 'Locks', unlock: 'Unlocks', suspend: 'Suspends', resume: 'Resumes', toggle: 'Toggles'
};

const SPECIAL_EN = {
  Update: 'Updates the subsystem state (called once per frame).',
  Process: 'Processes the subsystem logic.',
  Init: 'Initializes the subsystem.',
  Initialise: 'Initializes the subsystem.',
  Initialize: 'Initializes the subsystem.',
  Shutdown: 'Releases and shuts down the subsystem.',
  Render: 'Renders the subsystem.',
  Draw: 'Draws the subsystem.',
  Create: 'Creates a new instance.',
  Reset: 'Resets the state to default values.',
  ReInit: 'Reinitializes the subsystem.',
  InitPerFrame: 'Initializes the per-frame state.',
  'this[]': 'Indexed access: returns the element at the given index.',
  BaseAddress: 'Base address of the object in memory.',
  _Size: 'Size of the type in bytes.',
  _vtable: 'Pointer to the virtual method table.',
  Placement: 'Position and rotation matrix (CPlaceable).'
};

const SPECIAL_M_EN = {
  'CFont.PrintString': 'Draws the text at the given screen coordinates.',
  'CFont.PrintStringFromBottom': 'Draws the text from the bottom of the screen.',
  'CFont.SetColor': 'Sets the text colour (takes the CRGBA by reference).',
  'CFont.SetDropColor': 'Sets the text shadow colour.',
  'CFont.SetBackgroundColor': 'Sets the background colour of the text box.',
  'CFont.SetScale': 'Sets the text scale (width, height).',
  'CFont.SetFontStyle': 'Selects the font style (FONT_BANK/FONT_STANDARD/FONT_HEADING).',
  'CFont.GetStringWidth': 'Returns the text width in screen pixels.',
  'CFont.PrintChar': 'Draws a single character at the given position.',
  'CFont.DrawFonts': 'Flushes the accumulated text to the screen (the game calls it at the end of the frame).',
  'CFont.RenderFontBuffer': 'Renders the accumulated glyph buffer.',
  'CFont.InitPerFrame': 'Resets the font state at the start of the frame.',
  'CFont.Shutdown': 'Releases the font resources.',
  'CFont.GetSprite': 'Returns the CSprite2d associated with the font (to draw its texture).',
  'CSprite2d.DrawRect': 'Draws a filled rectangle with the given colour.',
  'CSprite2d.DrawTriangle': 'Draws a filled triangle.',
  'CSprite2d.DrawQuad': 'Draws a filled quad.',
  'CSprite2d.DrawAnyRect': 'Draws a quad with the four given vertices (triangle strip).',
  'CSprite2d.DrawConvexPolygon': 'Draws a filled convex polygon.',
  'CWorld.Add': 'Adds the entity to the world (registers it in the sectors).',
  'CWorld.Remove': 'Removes the entity from the world.',
  'CWorld.FindGroundZForCoord': 'Returns the ground height (Z) at the given (X, Y) coordinates.',
  'CWorld.GetIsLineOfSightClear': 'Checks whether there is a clear line of sight between two points.',
  'CWorld.TriggerExplosion': 'Creates an explosion that affects entities inside the radius.',
  'CVehicle.Create': 'Creates the vehicle for the given model with the correct SUBCLASS (car, bike, boat, helicopter, plane or train).',
  'CModelInfo.GetModelInfo': 'Looks up the model information by id or name.',
  'CModelInfo.IsVehicleModel': 'Checks whether the model id is a vehicle.',
  'CModelInfo.IsPedModel': 'Checks whether the model id is a ped.',
  'CModelInfo.GetVehicleModelType': 'Returns the vehicle type (eVehicleType) of the model.',
  'CStreaming.RequestModel': 'Requests the model to be loaded by streaming.',
  'CStreaming.HasModelLoaded': 'Checks whether the model is already loaded in memory.',
  'CStreaming.LoadAllRequestedModels': 'Processes the request list and loads the requested models.',
  'CStreaming.RemoveModel': 'Releases the model from streaming.',
  'CPed.FindPlayerPed': 'Returns the main player ped.',
  'CPlayerPed.SetWantedLevel': 'Sets the player wanted level (stars).',
  'CPlayerPed.SetWantedLevelNoDrop': 'Sets the wanted level without allowing it to drop.',
  'CPlayerPed.GetWantedLevel': 'Returns the player wanted level.',
  'CPlayerInfo.Player1': 'State of player 1 (the main player).',
  'CRadar.SetCoordBlip': 'Creates a persistent coordinate blip (radar and map) and returns its index.',
  'CRadar.SetEntityBlip': 'Creates a blip attached to an entity (car, ped, object).',
  'CRadar.SetShortRangeCoordBlip': 'Creates a short-range coordinate blip.',
  'CRadar.ClearBlip': 'Removes the given blip.',
  'CRadar.SetBlipSprite': 'Changes a blip icon.',
  'CRadar.ChangeBlipColour': 'Changes a blip colour.',
  'CRadar.ChangeBlipDisplay': 'Changes where the blip is shown (marker, radar, both or none).',
  'CRadar.ChangeBlipScale': 'Changes a blip size.',
  'CRadar.ChangeBlipBrightness': 'Changes a blip brightness.',
  'CRadar.ShowRadarMarker': 'Draws a world marker (lasts one frame; scripts redraw it every frame).',
  'CWeather.ForceWeatherNow': 'Changes the weather immediately.',
  'CWeather.ForceWeather': 'Changes the weather with a transition.',
  'CClock.SetGameClock': 'Sets the game time (hours, minutes).',
  'CClock.GetIsTimeInRange': 'Checks whether the current time is within the given range.',
  'Scripting.Invoke': 'Executes a scripting engine opcode from C# (call on the game thread).',
  'Scripting.InvokeVoid': 'Executes an opcode and ignores the result.',
  'CTheScripts.Globals': 'Reads or writes a script global variable (offset from ScriptSpace).',
  'CTheScripts.Locals': 'Reads or writes a local variable of a CRunningScript.',
  'CTheZones.FindInformationZoneForPosition': 'Returns a POINTER to the information CZone under the position (validates the address before reading the name).',
  'CTheZones.PointLiesWithinZone': 'Checks whether a point is inside a zone.',
  'C3dMarkers.PlaceMarker': 'Places a 3D marker (arrow, cylinder…) and returns the created marker.',
  'CCamera.CamShake': 'Shakes the camera; strength scales with the distance to the given point.',
  'D3D8Overlay.FillRect': 'Fills a rectangle with an ARGB colour (shortcut over DrawPrimitiveUP).',
  'Memory.ReadInt32': 'Reads a 32-bit integer at the given address.',
  'Memory.WriteInt32': 'Writes a 32-bit integer at the given address.',
  'Memory.ReadFloat': 'Reads a float at the given address.',
  'Memory.WriteFloat': 'Writes a float at the given address.',
  'Memory.ReadByte': 'Reads a byte at the given address.',
  'Memory.WriteByte': 'Writes a byte at the given address.',
  'Memory.ReadString': 'Reads a fixed-length ASCII string.',
  'Memory.HookEx': 'Installs a detour and returns a handle with access to the original (trampoline).',
  'Memory.Hook': 'Installs a detour (without access to the original). Keep the handle alive so it is not released.',
  'Memory.CallFunction': 'Returns a delegate that invokes the native function at the given address.',
  'Memory.Get': 'Reads a value of type T (blittable struct) from the given address.',
  'Memory.Set': 'Writes a value of type T (blittable struct) to the given address.',
  'Memory.WriteSpan': 'Writes a block of type-T data to memory.',
  'HookHandle.GetOriginal': 'Returns the original delegate (trampoline) so you can call the function without recursion.',
  'HookInstaller.Run': 'Runs a job on the dedicated hook-installer thread (avoids the EasyCLR lock).',
  'ScriptParam.As': 'Interprets the parameter as the given type T.',
  'CommandResult.GetOutput': 'Returns the output parameter (tag 2/3) the game wrote after executing the opcode.',
  'Scripting.Invoke2': 'Executes a scripting engine opcode from C#.',
  'CRGBA.r': 'Red component (0-255).',
  'CRGBA.g': 'Green component (0-255).',
  'CRGBA.b': 'Blue component (0-255).',
  'CRGBA.a': 'Alpha channel: transparency (0 = transparent, 255 = opaque).',
  'RwTexCoords.U': 'Texture coordinate U (horizontal, 0..1).',
  'RwTexCoords.V': 'Texture coordinate V (vertical, 0..1).',
  'RwV3d.x': 'X coordinate.',
  'RwV3d.y': 'Y coordinate.',
  'RwV3d.z': 'Z coordinate.',
  'CVector.X': 'X component (coordinate).',
  'CVector.Y': 'Y component (coordinate).',
  'CVector.Z': 'Z component (height).',
  'CVector2D.X': 'X component (coordinate).',
  'CVector2D.Y': 'Y component (coordinate).',
  'CAutoPilot.unknown': 'Reserved bytes (padding with no known use).',
  'tPickupMessage.fW': 'Message width in pixels.',
  'tPickupMessage.fH': 'Message height in pixels.'
};

const PARAM_MAP_EN = {
  x: 'X coordinate.', y: 'Y coordinate.', z: 'Z coordinate.', i: 'Index.', index: 'Index.',
  j: 'Index.', pos: 'Position.', position: 'Position.', color: 'Colour.', colour: 'Colour.',
  radius: 'Radius.', count: 'Number of elements.', modelindex: 'Model index.', entity: 'Entity.',
  ped: 'Ped.', vehicle: 'Vehicle.', angle: 'Angle.', speed: 'Speed.', name: 'Name.',
  type: 'Type.', flags: 'Flags.', handle: 'Handle (pool reference).', health: 'Health.',
  armour: 'Armour.', money: 'Money.', size: 'Size.', time: 'Time.', enabled: 'Enabled or disabled.',
  id: 'Identifier.', ptr: 'Native pointer.', address: 'Native address.', text: 'Text.',
  value: 'Value.', amount: 'Amount.', distance: 'Distance.', force: 'Force.', level: 'Level.',
  target: 'Target.', weapon: 'Weapon.', model: 'Model.', script: 'Script.',
  sentence: 'If true, measures the whole line; if false, stops at the first space.',
  display: 'Display mode.', brightness: 'Brightness.', scale: 'Scale.', wrap: 'Word wrap.',
  style: 'Style.', colour2: 'Colour.', alpha: 'Alpha channel (transparency).', red: 'Red component.',
  green: 'Green component.', blue: 'Blue component.', size2: 'Size.', speed2: 'Speed.'
};

function translateTokensEn(tokens) {
  let i = 0;
  while (i < tokens.length - 1 && PREFIX.test(tokens[i].toLowerCase())) i++;
  return tokens.slice(i).map(function (t) { return t.toLowerCase(); }).join(' ');
}

function describeMemberEn(t, m, force) {
  if (!force && m.summary && m.summary.trim()) return null;
  if (SPECIAL_M_EN[t.name + '.' + m.name]) return SPECIAL_M_EN[t.name + '.' + m.name];
  if (SPECIAL_EN[m.name]) return SPECIAL_EN[m.name];

  if (m.kind === 'constructor') return 'Constructs an instance of ' + t.name + ' over a native address.';
  if (m.kind === 'delegate') return 'Delegate type for binding a native function.';
  if (m.kind === 'event') return 'Event raised when the game reaches that point.';

  const words = humanize(m.name);
  if (!words.length) return null;
  const isProp = m.kind === 'property' || m.kind === 'field';
  const verb = VERBS_EN[words[0].toLowerCase()];

  if (verb) {
    const phrase = translateTokensEn(words.slice(1));
    if (phrase) return verb + ' ' + phrase + '.';
    if (isProp) return verb + ' the value.';
    return verb + ' the state of ' + t.name + '.';
  }

  const phrase = translateTokensEn(words);
  if (isProp) return phrase ? (cap(phrase) + '.') : null;
  if (phrase) return cap(phrase) + '.';
  return null;
}

function describeParamEn(p) {
  const k = p.name.toLowerCase();
  let d = PARAM_MAP_EN[k];
  if (!d) {
    const words = humanize(p.name);
    const phrase = translateTokensEn(words);
    d = phrase ? (cap(phrase) + '.') : '';
  }
  if (!d) return null;
  const mods = p.mods || [];
  if (mods.indexOf('out') >= 0) d = 'Out: ' + d;
  return d;
}

function describeTypeEn(t) {
  const kinds = { class: 'Class', struct: 'Struct', enum: 'Enum', interface: 'Interface' };
  return (kinds[t.kind] || 'Type') + ' ' + t.name +
    (t.base ? ' (derives from ' + t.base + ')' : '') +
    '. Wraps the native game structure (Vice City 1.0 EN).' +
    (t.size ? ' Native size: ' + t.size + ' bytes.' : '');
}

const PREFIX = /^(m|n|b|f|w|dw|u|sz|vec|g|p|s|c|d|i|k|t|r|v|a|l|h|q)$/;

function humanize(name) {
  return String(name)
    .replace(/^_+/, '')
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/_/g, ' ')
    .split(/\s+/)
    .filter(Boolean);
}

function translateTokens(tokens) {
  let i = 0;
  // Salta prefijos húngaros (m, n, b, f...) pero conserva al menos un token.
  while (i < tokens.length - 1 && PREFIX.test(tokens[i].toLowerCase())) i++;
  const out = [];
  for (; i < tokens.length; i++) {
    const lw = tokens[i].toLowerCase();
    out.push(TOK[lw] || lw);
  }
  return out.join(' ');
}

function cap(s) { return s ? s.charAt(0).toUpperCase() + s.slice(1) : s; }

function describeMember(t, m) {
  if (m.summary && m.summary.trim()) return null;
  if (SPECIAL_M[t.name + '.' + m.name]) return SPECIAL_M[t.name + '.' + m.name];
  if (SPECIAL[m.name]) return SPECIAL[m.name];

  if (m.kind === 'constructor') return 'Construye una instancia de ' + t.name + ' sobre una dirección nativa.';
  if (m.kind === 'delegate') return 'Tipo de delegado para enlazar una función nativa.';
  if (m.kind === 'event') return 'Evento que se dispara cuando el juego llega a ese punto.';

  const words = humanize(m.name);
  if (!words.length) return null;
  const isProp = m.kind === 'property' || m.kind === 'field';
  const verb = VERBS[words[0].toLowerCase()];

  if (verb) {
    const phrase = translateTokens(words.slice(1));
    if (phrase) return verb + ' ' + phrase + '.';
    if (isProp) return verb + ' el valor.';
    return verb + ' el estado de ' + t.name + '.';
  }

  const phrase = translateTokens(words);
  if (isProp) return phrase ? (cap(phrase) + '.') : null;
  if (phrase) return cap(phrase) + '.';
  return null;
}

const PARAM_MAP = {
  x: 'Coordenada X.', y: 'Coordenada Y.', z: 'Coordenada Z.', i: 'Índice.', index: 'Índice.',
  j: 'Índice.', pos: 'Posición.', position: 'Posición.', color: 'Color.', colour: 'Color.',
  radius: 'Radio.', count: 'Número de elementos.', modelindex: 'Índice del modelo.', entity: 'Entidad.',
  ped: 'Ped.', vehicle: 'Vehículo.', angle: 'Ángulo.', speed: 'Velocidad.', name: 'Nombre.',
  type: 'Tipo.', flags: 'Flags.', handle: 'Handle (referencia al pool).', health: 'Salud.',
  armour: 'Armadura.', money: 'Dinero.', size: 'Tamaño.', time: 'Tiempo.', enabled: 'Activado o desactivado.',
  id: 'Identificador.', ptr: 'Puntero nativo.', address: 'Dirección nativa.', text: 'Texto.',
  value: 'Valor.', amount: 'Cantidad.', distance: 'Distancia.', force: 'Fuerza.', level: 'Nivel.',
  target: 'Objetivo.', weapon: 'Arma.', model: 'Modelo.', script: 'Script.',
  sentence: 'Si es true mide la línea completa; si es false se detiene en el primer espacio.',
  display: 'Modo de visualización.', brightness: 'Brillo.', scale: 'Escala.', wrap: 'Ajuste de línea.',
  style: 'Estilo.', colour2: 'Color.', alpha: 'Canal alfa (transparencia).', red: 'Componente rojo.',
  green: 'Componente verde.', blue: 'Componente azul.', size2: 'Tamaño.', speed2: 'Velocidad.'
};

function describeParam(p) {
  const k = p.name.toLowerCase();
  let d = PARAM_MAP[k];
  if (!d) {
    const words = humanize(p.name);
    const phrase = translateTokens(words);
    d = phrase ? (cap(phrase) + '.') : '';
  }
  if (!d) return null;
  const mods = p.mods || [];
  if (mods.indexOf('out') >= 0) d = 'Salida: ' + d;
  return d;
}

function describeType(t) {
  if (t.summary && t.summary.trim()) return;
  const kinds = { class: 'Clase', struct: 'Struct', enum: 'Enum', interface: 'Interfaz' };
  t.summary = (kinds[t.kind] || 'Tipo') + ' ' + t.name +
    (t.base ? ' (deriva de ' + t.base + ')' : '') +
    '. Envuelve la estructura nativa del juego (Vice City 1.0 EN).' +
    (t.size ? ' Tamaño nativo: ' + t.size + ' bytes.' : '');
  t.auto = true;
}


function analyzeFile(file, defaultNs) {
  const src = fs.readFileSync(file, 'utf8');
  const lines = src.split(/\r?\n/);
  const stripped = stripCode(src).split(/\r?\n/);
  const relPath = path.relative(ROOT, file).replace(/\\/g, '/');

  const types = [];
  const stack = [];
  let depth = 0;
  let ns = defaultNs;

  const RE_NS = /^\s*namespace\s+([A-Za-z0-9_.]+)/;
  const RE_TYPE = /^\s*((?:public|internal|protected|private)\s+)?((?:(?:static|sealed|abstract|partial|readonly|unsafe)\s+)*)(class|struct|enum|interface)\s+([A-Za-z_]\w*)\s*(?::\s*([^{]+))?/;
  const RE_MEMBER = /^\s*(public|protected)\s+/;

  for (let i = 0; i < stripped.length; i++) {
    const line = stripped[i];

    const mn = RE_NS.exec(line);
    if (mn) ns = mn[1];

    const tm = RE_TYPE.exec(line);
    if (tm) {
      const access = (tm[1] || '').trim();
      const mods = tm[2].trim();
      const kind = tm[3];
      const name = tm[4];
      const base = tm[5] ? tm[5].trim().replace(/\s*where\b.*$/, '') : null;

      // Solo la superficie pública (y protected, para quien herede). Un tipo privado
      // anidado no forma parte de la API que ve un mod.
      if (access !== 'private' && access !== 'internal') {
        const docs = parseXml(docsAbove(lines, i).xml);
        const note = docsAbove(lines, i).note;
        const t = {
          id: name, name, kind, mods, ns,
          base: base && !/^I[A-Z]/.test(base) ? base : (base || null),
          summary: docs.summary || '',
          remarks: docs.remarks || '',
          file: relPath,
          line: i + 1,
          members: [],
          enumValues: [],
          size: null
        };
        types.push(t);
        stack.push({ type: t, depth: depth });
      }
    }

    // Miembro directo de un tipo (profundidad = tipo + 1)
    if (!tm && stack.length && depth === stack[stack.length - 1].depth + 1 && RE_MEMBER.test(line)) {
      const t = stack[stack.length - 1].type;
      const decl = collectDeclaration(stripped, i);
      const d = docsAbove(lines, i);
      const doc = parseXml(d.xml);
      const member = buildMember(decl, t, doc, d.note);
      if (member) {
        if (member.kind === 'property' && decl.term === '{') {
          const hasSet = propertyHasSet(stripped, i);
          member.accessors = hasSet ? 'get; set;' : 'get;';
          member.sig = member.sig.replace(/\{.*\}$/, '{ ' + member.accessors + ' }');
        }
        const full = collectFull(stripped, i);
        const meta = extractMeta(full);
        for (const mm of expandMember(member, decl)) {
          if (meta.addr) mm.addr = meta.addr;
          if (meta.offset) mm.offset = meta.offset;
          if (!mm.offset && mm.note) {
            const nm = /offset\s+(0x[0-9A-Fa-f]+|\d+)/.exec(mm.note);
            if (nm) mm.offset = nm[1].indexOf('0x') === 0 ? nm[1].toLowerCase() : ('0x' + Number(nm[1]).toString(16));
          }
          t.members.push(mm);
          if (mm.kind === 'field' && mm.name === '_Size' && mm.init) t.size = mm.init;
        }
      }
    }

    // enum: valores
    if (stack.length && stack[stack.length - 1].type.kind === 'enum'
        && depth === stack[stack.length - 1].depth + 1) {
      const et = stack[stack.length - 1].type;
      // El valor puede ser decimal, hex (0x1B1) o una expresión. Se captura completo
      // (greedy + anclado a fin de línea) para no truncarlo a su primer carácter.
      const em = /^\s*([A-Za-z_]\w*)\s*(?:=\s*([^,;]+))?\s*[,;]?\s*$/.exec(line);
      if (em && !RE_MEMBER.test(line)) {
        const d = docsAbove(lines, i);
        const raw = em[2] ? em[2].trim() : null;
        let num = null;
        if (raw != null) {
          if (/^0x[0-9a-f]+$/i.test(raw)) num = parseInt(raw, 16);
          else if (/^-?\d+$/.test(raw)) num = parseInt(raw, 10);
        } else if (typeof et._enumPrev === 'number') {
          num = et._enumPrev + 1;   // valor implícito: anterior + 1
        }
        if (typeof num === 'number') et._enumPrev = num;
        et.enumValues.push({
          name: em[1],
          value: raw != null ? raw : (num != null ? String(num) : null),
          num: num,
          summary: parseXml(d.xml).summary || ''
        });
      }
    }

    for (let k = 0; k < line.length; k++) {
      if (line[k] === '{') depth++;
      else if (line[k] === '}') { depth--; if (stack.length && depth <= stack[stack.length - 1].depth) stack.pop(); }
    }
  }

  return types;
}

/* ¿La propiedad (cuyo cuerpo empieza en/después de start) tiene setter? */
function propertyHasSet(lines, start) {
  let depth = 0, seen = false, body = '';
  for (let i = start; i < lines.length && i < start + 25; i++) {
    for (let k = 0; k < lines[i].length; k++) {
      const c = lines[i][k];
      if (c === '{') { depth++; seen = true; continue; }
      if (c === '}') { depth--; if (seen && depth === 0) return /\bset\b/.test(body); continue; }
      if (seen) body += c;
    }
    if (seen) body += ' ';
  }
  return /\bset\b/.test(body);
}

function buildMember(decl, type, doc, note) {  const raw = decl.text;
  const term = decl.term;
  const d = raw.trim();

  if (/\bdelegate\b/.test(d)) {
    return { kind: 'delegate', name: (/([A-Za-z_]\w*)\s*\(/.exec(d) || [, ''])[1], sig: d + ';', isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', note };
  }
  if (/\bevent\b/.test(d)) {
    const m = /\bevent\s+([\w.<>\[\]]+)\s+([A-Za-z_]\w*)/.exec(d);
    return { kind: 'event', name: m ? m[2] : '', type: m ? m[1] : '', sig: d + ';', isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', note };
  }

  const paren = d.indexOf('(');
  // Primer '=' de asignación a nivel 0 (no ==, =>, <=, >=, !=)
  let firstEq = -1;
  for (let k = 0; k < d.length; k++) {
    if (d[k] !== '=') continue;
    const prev = d[k - 1], next = d[k + 1];
    if (next === '=' || next === '>' || prev === '=' || prev === '<' || prev === '>' || prev === '!') continue;
    firstEq = k; break;
  }
  const isMethod = paren >= 0 && (firstEq < 0 || paren < firstEq);
  if (isMethod) {
    let before = d.slice(0, paren).trim();
    before = before.replace(/<[^<>]*>\s*$/, '').trim();   // quita el <T> de un método genérico
    const nm = /([A-Za-z_]\w*)$/.exec(before);
    let name = nm ? nm[1] : '';
    let retType = stripModifiers(before.slice(0, before.length - name.length));

    if (/\boperator\b/.test(before)) {
      const oi = before.indexOf('operator');
      retType = stripModifiers(before.slice(0, oi));
      name = 'operator ' + before.slice(oi + 8).trim();
    } else if (/\bthis\b\s*$/.test(before)) {
      retType = stripModifiers(before.replace(/\bthis\b\s*$/, ''));
      name = 'this[]';
    }

    /* Paréntesis que cierra el de la firma, no el último de la línea: en
       `Ctor(IntPtr x) : base(x)` y en `int F() => G(1)` el último `)` es otro. */
    let close = -1;
    let depth = 0;
    for (let k = paren; k < d.length; k++) {
      if (d[k] === '(') depth++;
      else if (d[k] === ')') {
        depth--;
        if (depth === 0) { close = k; break; }
      }
    }
    const paramStr = close > paren ? d.slice(paren + 1, close) : d.slice(paren + 1);
    const params = splitParams(paramStr).map(parseParam);
    for (const p of params) p.summary = doc.params[p.name] || '';
    const isCtor = name === type.name;
    return {
      kind: isCtor ? 'constructor' : 'method',
      name, returns: isCtor ? '' : retType, params,
      sig: d + (term === ';' ? ';' : ''),
      isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', returnsDoc: doc.returns || '', note
    };
  }

  // Propiedad o campo
  const isProp = term === '=>' || term === '{';
  const nameSrc = isProp ? d : d.replace(/\s*=\s*[\s\S]*$/, '');
  let name = '';
  if (/\bthis\s*\[/.test(d)) name = 'this[]';
  else {
    const m = /([A-Za-z_]\w*)\s*$/.exec(nameSrc);
    if (m) name = m[1];
    else { const fb = /([A-Za-z_]\w*)\s*\[/.exec(nameSrc); if (fb) name = fb[1]; }   // fixed byte x[11]
  }
  const before = name ? d.slice(0, d.lastIndexOf(name)) : d;
  const type2 = stripModifiers(before);

  if (isProp) {
    const hasSet = /\bset\b/.test(d);
    return {
      kind: 'property', name, type: type2,
      accessors: hasSet ? 'get; set;' : 'get;',
      sig: d + ' { ' + (hasSet ? 'get; set;' : 'get;') + ' }',
      isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', valueDoc: doc.value || '', note
    };
  }

  const initM = /=\s*(.+)$/.exec(d);
  return {
    kind: 'field', name, type: type2,
    init: initM ? initM[1].trim() : null,
    sig: d + ';', isStatic: /\bstatic\b/.test(d), isConst: /\bconst\b/.test(d), isReadonly: /\breadonly\b/.test(d),
    summary: doc.summary || '', note
  };
}

/* Desdobla declaraciones con varios nombres: "public float X, Y, Z;" -> X, Y, Z. */
function expandMember(m, decl) {
  if (m.kind !== 'field') return [m];
  const noInit = decl.text.replace(/\s*=\s*[\s\S]*$/, '').trim();
  const mods = /^(?:(?:public|protected|private|internal|static|readonly|const|volatile|unsafe|new|fixed)\s+)*/.exec(noInit)[0];
  const rest = noInit.slice(mods.length).trim();          // "float X, Y, Z"
  const sp = rest.indexOf(' ');
  if (sp < 0) return [m];
  const typeStr = rest.slice(0, sp).trim();               // "float"
  const namesPart = rest.slice(sp + 1).trim();            // "X, Y, Z"
  if (!typeStr || namesPart.indexOf(',') < 0) return [m];
  const names = namesPart.split(',').map(s => s.trim()).filter(Boolean);
  if (names.length < 2) return [m];
  const prefix = mods + typeStr;
  return names.map(n => {
    const c = Object.assign({}, m);
    c.name = n;
    c.type = typeStr;
    c.sig = prefix + ' ' + n + ';';
    return c;
  });
}

/* --------------------------------------------------------------- main */

/* ------------------------------------------------- referencia en inglés */

function memberKey(t, m) {
  return t.id + '|' + String(m.sig || (m.kind + ' ' + m.name)).replace(/\s+/g, ' ').trim();
}

function loadEnTranslations() {
  if (!fs.existsSync(EN_TRANSLATIONS)) return { types: {}, members: {} };
  try {
    const text = fs.readFileSync(EN_TRANSLATIONS, 'utf8').replace(/^\uFEFF/, '');
    const raw = JSON.parse(text);
    return {
      types: raw.types || {},
      members: raw.members || {}
    };
  } catch (e) {
    console.warn('  aviso: no se pudo leer ' + path.relative(ROOT, EN_TRANSLATIONS) + ': ' + e.message);
    return { types: {}, members: {} };
  }
}

function applyMemberTranslation(m, tr) {
  if (!tr) return false;
  let applied = false;
  if (typeof tr.summary === 'string' && tr.summary.trim()) { m.summary = tr.summary; applied = true; }
  if (typeof tr.returns === 'string' && tr.returns.trim()) { m.returnsDoc = tr.returns; applied = true; }
  if (typeof tr.value === 'string' && tr.value.trim()) { m.valueDoc = tr.value; applied = true; }
  if (typeof tr.note === 'string' && tr.note.trim()) { m.note = tr.note; applied = true; }
  if (tr.params && m.params) {
    for (const p of m.params) {
      const text = tr.params[p.name];
      if (typeof text === 'string' && text.trim()) { p.summary = text; applied = true; }
      else if (text && typeof text.text === 'string' && text.text.trim()) { p.summary = text.text; applied = true; }
    }
  }
  return applied;
}

function loadEnParams() {
  if (!fs.existsSync(EN_PARAMS)) return {};
  try {
    return JSON.parse(fs.readFileSync(EN_PARAMS, 'utf8').replace(/^\uFEFF/, ''));
  } catch (e) {
    console.warn('  aviso: no se pudo leer ' + path.relative(ROOT, EN_PARAMS) + ': ' + e.message);
    return {};
  }
}

function loadEnReturns() {
  if (!fs.existsSync(EN_RETURNS)) return {};
  try {
    return JSON.parse(fs.readFileSync(EN_RETURNS, 'utf8').replace(/^\uFEFF/, ''));
  } catch (e) {
    console.warn('  aviso: no se pudo leer ' + path.relative(ROOT, EN_RETURNS) + ': ' + e.message);
    return {};
  }
}

function loadEnNotes() {
  if (!fs.existsSync(EN_NOTES)) return {};
  try {
    return JSON.parse(fs.readFileSync(EN_NOTES, 'utf8').replace(/^\uFEFF/, ''));
  } catch (e) {
    console.warn('  aviso: no se pudo leer ' + path.relative(ROOT, EN_NOTES) + ': ' + e.message);
    return {};
  }
}

function buildEnglish(data, tr, paramTr, returnsTr, notesTr) {
  const en = JSON.parse(JSON.stringify(data));
  en.lang = 'en';
  const meta = {
    types: { total: 0, hand: 0, translated: 0, auto: 0, missing: 0 },
    members: { total: 0, hand: 0, translated: 0, auto: 0, missing: 0 },
    params: { total: 0, translated: 0, auto: 0, missing: 0 },
    returns: { total: 0, translated: 0, missing: 0 }
  };

  for (const t of en.types) {
    meta.types.total++;
    const tt = tr.types[t.id];
    const wasAuto = !!t.auto;
    if (tt) {
      let applied = false;
      if (typeof tt.summary === 'string' && tt.summary.trim()) { t.summary = tt.summary; applied = true; }
      if (typeof tt.remarks === 'string' && tt.remarks.trim()) { t.remarks = tt.remarks; applied = true; }
      if (tt.enumValues && t.enumValues) {
        for (const v of t.enumValues) {
          const text = tt.enumValues[v.name];
          if (typeof text === 'string' && text.trim()) { v.summary = text; applied = true; }
          else if (text && typeof text.text === 'string' && text.text.trim()) { v.summary = text.text; applied = true; }
        }
      }
      if (applied) { meta.types.translated++; }
    }
    if (wasAuto) {
      t.summary = describeTypeEn(t);
      meta.types.auto++;
    } else if (!tt || !(typeof tt.summary === 'string' && tt.summary.trim())) {
      t.untranslated = true;
      meta.types.hand++;
      meta.types.missing++;
    } else if (t.remarks && !(tt && typeof tt.remarks === 'string' && tt.remarks.trim())) {
      t.untranslatedRemarks = true;
    }

    for (const m of t.members || []) {
      meta.members.total++;
      const key = memberKey(t, m);
      const mt = tr.members[key];
      const memberAuto = !!m.auto;
      if (mt) {
        if (applyMemberTranslation(m, mt)) meta.members.translated++;
      }
      if (memberAuto) {
        const d = describeMemberEn(t, m, true);
        if (d) { m.summary = d; m.auto = true; }
        if (m.params) {
          for (const p of m.params) {
            if (p.auto) {
              const pd = describeParamEn(p);
              if (pd) { p.summary = pd; p.auto = true; }
            }
          }
        }
        meta.members.auto++;
      } else if (!mt) {
        m.untranslated = true;
        meta.members.hand++;
        meta.members.missing++;
      }

      /* Parámetros: primero la traducción específica del miembro (mt.params),
         después el diccionario único (api.en.params.json) y, si no hay nada,
         se quedan en español y se marcan. */
      if (m.params) {
        for (const p of m.params) {
          if (!p.summary) continue;
          meta.params.total++;
          const raw = mt && mt.params ? mt.params[p.name] : null;
          const has = (typeof raw === 'string' && raw.trim()) ||
            (raw && typeof raw.text === 'string' && raw.text.trim());
          if (has) { meta.params.translated++; continue; }
          if (p.auto) {
            const pd = describeParamEn(p);
            if (pd) { p.summary = pd; p.auto = true; }
            meta.params.auto++;
            continue;
          }
          const translatedParam = paramTr[p.summary];
          if (typeof translatedParam === 'string' && translatedParam.trim()) {
            p.summary = translatedParam;
            meta.params.translated++;
          } else {
            p.untranslated = true;
            meta.params.missing++;
          }
        }
      }

      /* Retorno y valor: igual que los parámetros, primero la traducción
         específica del miembro y después el diccionario único. */
      for (const field of ['returnsDoc', 'valueDoc']) {
        const text = m[field];
        if (!text) continue;
        meta.returns.total++;
        const specific = mt && (field === 'returnsDoc' ? mt.returns : mt.value);
        if (typeof specific === 'string' && specific.trim()) {
          meta.returns.translated++;
          continue;
        }
        const translated = returnsTr[text];
        if (typeof translated === 'string' && translated.trim()) {
          m[field] = translated;
          meta.returns.translated++;
        } else {
          m.untranslatedReturns = true;
          meta.returns.missing++;
        }
      }

      if (m.note && notesTr[m.note]) m.note = notesTr[m.note];
    }
  }

  en.translation = meta;
  return en;
}

function writeTemplate(data) {
  const tr = loadEnTranslations();
  const out = {
    _note: 'Plantilla de traducción de la referencia API. Rellena los campos de texto y ' +
      'guarda el fichero como api.en.json. Las claves de members son id|firma; no las cambies. ' +
      'Los campos _source son solo contexto.',
    types: {},
    members: {}
  };
  for (const t of data.types) {
    if (!t.auto && !(tr.types[t.id] && tr.types[t.id].summary)) {
      out.types[t.id] = {
        _source: t.summary || '',
        summary: '',
        remarks: t.remarks || ''
      };
    }
    for (const m of t.members || []) {
      if (m.auto) continue;
      const key = memberKey(t, m);
      if (tr.members[key] && tr.members[key].summary) continue;
      const entry = {
        _source: m.summary || '',
        summary: ''
      };
      if (m.returnsDoc) entry.returns = '';
      if (m.valueDoc) entry.value = '';
      if (m.params && m.params.length) {
        entry.params = {};
        for (const p of m.params) {
          if (p.summary) entry.params[p.name] = { _source: p.summary, text: '' };
        }
      }
      out.members[key] = entry;
    }
  }
  fs.mkdirSync(I18N_DIR, { recursive: true });
  fs.writeFileSync(EN_TEMPLATE, JSON.stringify(out, null, 1), 'utf8');
  console.log('Plantilla: ' + path.relative(ROOT, EN_TEMPLATE) +
    ' (' + Object.keys(out.types).length + ' tipos, ' + Object.keys(out.members).length + ' miembros)');
}

function main() {
  const byKey = new Map();
  const all = [];

  for (const s of SOURCES) {
    const dir = path.join(ROOT, s.dir);
    for (const file of walk(dir)) {
      let types;
      try { types = analyzeFile(file, s.ns); }
      catch (e) { console.error('ERROR ' + file + ': ' + e.message); continue; }
      for (const t of types) {
        const key = t.ns + '.' + t.name;
        if (byKey.has(key)) {
          // Clase partial: fusiona miembros y rellena huecos
          const prev = byKey.get(key);
          for (const m of t.members) prev.members.push(m);
          if (!prev.summary && t.summary) prev.summary = t.summary;
          if (!prev.remarks && t.remarks) prev.remarks = t.remarks;
          if (!prev.size && t.size) prev.size = t.size;
          if (!prev.base && t.base) prev.base = t.base;
          if (!prev.file) prev.file = t.file;
          continue;
        }
        byKey.set(key, t);
        all.push(t);
      }
    }
  }

  // Id único por página: nombre simple; si hay colisión entre namespaces, prefijo.
  const byName = new Map();
  for (const t of all) {
    if (!byName.has(t.name)) byName.set(t.name, []);
    byName.get(t.name).push(t);
  }
  for (const [name, list] of byName) {
    if (list.length > 1) {
      for (const t of list) t.id = t.ns.replace(/\./g, '-') + '-' + name;
    }
  }

  all.sort((a, b) => a.name.localeCompare(b.name));

  // Deduplica miembros repetidos entre ficheros partial. La clave es la firma
  // completa, no el número de parámetros: SpawnVehicle(string) y
  // SpawnVehicle(Model) tienen los dos uno y son sobrecargas distintas.
  for (const t of all) {
    const seen = new Set();
    t.members = t.members.filter(m => {
      const k = m.kind + '|' + m.name + '|' +
        String(m.sig || '').replace(/\s+/g, ' ').trim();
      if (seen.has(k)) return false;
      seen.add(k); return true;
    });
  }

  // Orden alfabético dentro del tipo. Los partials se fusionan al final y, sin
  // esto, los miembros de la fachada (Ped.Create, Game.SpawnVehicle…) quedaban
  // detrás de cientos de wrappers y una página partida los escondía en la
  // parte 4. Con orden alfabético, las sobrecargas quedan juntas y localizables.
  for (const t of all) {
    t.members.sort((a, b) =>
      String(a.name).localeCompare(String(b.name), 'en') ||
      String(a.sig || '').localeCompare(String(b.sig || ''), 'en'));
  }

  // Descripciones automáticas para lo que no tenga doc XML
  let autoCount = 0, paramCount = 0;
  for (const t of all) {
    delete t._enumPrev;
    describeType(t);
    for (const m of t.members) {
      const d = describeMember(t, m);
      if (d) { m.summary = d; m.auto = true; autoCount++; }
      if (!m.params) continue;
      for (const p of m.params) {
        if (p.summary) continue;
        const pd = describeParam(p);
        if (pd) { p.summary = pd; p.auto = true; paramCount++; }
      }
    }
  }

  const data = {
    count: all.length,
    types: all
  };

  const translations = loadEnTranslations();
  const paramTranslations = loadEnParams();
  const returnTranslations = loadEnReturns();
  const noteTranslations = loadEnNotes();
  const enData = buildEnglish(data, translations, paramTranslations, returnTranslations, noteTranslations);

  const header = '/* GENERADO por docs/web/tools/gen-api.js — NO editar a mano. */\n' +
    '(function () {\n  var D = (window.GTABridgeDocs = window.GTABridgeDocs || {});\n' +
    '  D.apiData = ' + JSON.stringify(data) + ';\n})();\n';
  fs.writeFileSync(OUT, header, 'utf8');

  const headerEn = '/* GENERADO por docs/web/tools/gen-api.js — NO editar a mano. */\n' +
    '(function () {\n  var D = (window.GTABridgeDocs = window.GTABridgeDocs || {});\n' +
    '  D.apiData = ' + JSON.stringify(enData) + ';\n})();\n';
  fs.writeFileSync(OUT_EN, headerEn, 'utf8');

  // Volcado JSON puro (para herramientas e IA).
  fs.writeFileSync(API_JSON, JSON.stringify(data, null, 1), 'utf8');
  fs.writeFileSync(API_JSON_EN, JSON.stringify(enData, null, 1), 'utf8');

  if (process.argv.indexOf('--template') >= 0) writeTemplate(data);

  const kinds = {};
  let members = 0;
  for (const t of all) { kinds[t.kind] = (kinds[t.kind] || 0) + 1; members += t.members.length; }
  console.log('Tipos: ' + all.length + '  (' + Object.keys(kinds).map(k => kinds[k] + ' ' + k).join(', ') + ')');
  console.log('Miembros: ' + members + '  ·  descripciones auto: ' + autoCount + '  ·  parámetros auto: ' + paramCount);
  console.log('Escrito: ' + path.relative(ROOT, OUT) + ', api.json y sus versiones en inglés');
  const mt = enData.translation.types, mm = enData.translation.members, mp = enData.translation.params, mr = enData.translation.returns;
  const pct = function (n, total) { return total ? (100 * n / total).toFixed(1).replace('.', ',') + '%' : '—'; };
  console.log('Inglés: tipos traducidos ' + mt.translated + '/' + (mt.translated + mt.hand) +
    ' (' + pct(mt.translated, mt.translated + mt.hand) + ', ' + mt.auto + ' auto); miembros ' +
    mm.translated + '/' + (mm.translated + mm.hand) + ' (' + pct(mm.translated, mm.translated + mm.hand) +
    ', ' + mm.auto + ' auto); parámetros ' + (mp.translated + mp.auto) + '/' + mp.total +
    ' (' + pct(mp.translated + mp.auto, mp.total) + '); retornos ' + mr.translated + '/' + mr.total +
    ' (' + pct(mr.translated, mr.total) + ')');
}

main();
