#!/usr/bin/env node
/* =====================================================================
   GTABridge — genera la versión en texto de la documentación.

   La web es una SPA con rutas por hash: un lector que no ejecuta JavaScript
   (un chatbot con búsqueda, un crawler, `curl`) recibe el shell vacío. Este
   script produce la misma documentación en formatos que sí se pueden leer
   tal cual:

     llms.txt          mapa de la documentación (convención llms.txt)
     llms-core.txt     lo esencial en un fichero que cabe en una lectura
     llms-full.txt     toda la guía en un solo fichero (para agentes con fichero)
     <id>.md           la página <id> en Markdown, en la misma ruta que el HTML
     api/index.md      los 446 tipos, solo nombres
     api/<Tipo>.md     un tipo por fichero (firmas, parámetros, offsets)
     docs/*.md         copia de docs/*.md (guías internas del repo)

   Los lectores de URL no leen un fichero entero: cortan por su cuenta. Medido
   con Gemini en 2026-12 sobre llms-full.txt: entregó 13.472 caracteres y paró.
   De ahí llms-core.txt (una sola lectura corta). Para las páginas el umbral
   realista es 50.000 caracteres (AFDocs); solo se parte lo que lo supera.

   Las fuentes son las de la web (tools/shell.html + content/*.js), no una
   segunda copia: la lista de ficheros de contenido se lee de la plantilla, así
   que si añades una página allí aparece aquí sin tocar nada.

   Uso:
     node docs/web/tools/gen-text.js
     GTABRIDGE_DOCS_BASE=https://ejemplo/docs/ node docs/web/tools/gen-text.js

   Los ficheros generados no se commitean: los reconstruye la CI antes de
   publicar en GitHub Pages (ver .github/workflows/pages.yml).
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');
const vm = require('vm');
const content = require('./content');

const WEB = path.resolve(__dirname, '..');
const ROOT = path.resolve(WEB, '..', '..');

/* Idioma y rutas de salida de la ejecución actual. `run(lang)` los fija; el
   resto de funciones los leen para no duplicar el generador. */
let LANG = 'es';
let L = null;
let OUT_DIR = WEB;
let OUT_DOCS = path.join(WEB, 'docs');
let OUT_API = path.join(WEB, 'api');
let OUT_FULL = path.join(WEB, 'llms-full.txt');
let OUT_CORE = path.join(WEB, 'llms-core.txt');
let OUT_LLMS = path.join(WEB, 'llms.txt');

/* Raíz pública del sitio: se usa en los enlaces absolutos de llms.txt y
   llms-full.txt. Se puede sobreescribir para probar en otro alojamiento. */
const BASE = (process.env.GTABRIDGE_DOCS_BASE || 'https://ete-okkk.github.io/GTABridge/')
  .replace(/\/*$/, '/');

let BASE_LANG = BASE;

/* Origen de las guías internas (docs/*.md) para que "Ver también" y las
   referencias que salen de la carpeta docs/ no se rompan al copiarlas. */
const REPO_BLOB = 'https://github.com/ete-okkk/GTABridge/blob/master/';

/* Presupuesto de una página. AFDocs (el estándar de facto para documentación
   que consumen agentes) considera aceptable hasta 50.000 caracteres y
   problemático por encima de 100.000. 50 KB deja enteras las páginas normales
   y solo parte las guías enormes (comandos-vc, cobertura-vc,
   gameplay-implementacion). */
const FETCH_BUDGET = 50000;

/* Presupuesto de llms-core.txt: un chat con contexto de URL puede leer una
   sola URL y muchos cortan alrededor de 13 KB. Se queda pequeño a propósito. */
const CORE_BUDGET = 13200;

/* Tope del índice llms.txt. */
const LLMS_BUDGET = 50000;

/* Páginas que forman llms-core.txt: lo que un chat sin acceso a ficheros
   necesita para responder la mayoría de preguntas leyendo una sola URL. Se
   escriben en este orden y se recortan por presupuesto, así que lo primero es
   lo imprescindible. */
const CORE_PAGES = ['gotchas', 'recetas-vehiculos', 'recetas-hud'];

/* Textos fijos del generador en cada idioma. El contenido de las páginas sale
   de content/ y content/en/; esto solo es el andamiaje (índices, directivas y
   cabeceras de llms*.txt). */
const T = {
  es: {
    apiReference: 'Referencia API',
    inherits: 'hereda de',
    size: 'tamaño',
    source: 'fuente',
    declaration: 'Declaración',
    values: 'Valores',
    name: 'Nombre',
    value: 'Valor',
    description: 'Descripción',
    summaryTitle: 'Resumen de miembros',
    member: 'Miembro',
    type: 'Tipo',
    parameter: 'Parámetro',
    returns: 'Devuelve',
    native: 'nativo',
    inherited: 'Miembros heredados',
    from: 'De',
    continues: 'Este tema sigue en',
    part: 'Parte',
    of: 'de',
    starts: 'Empieza en',
    docContinues: 'Este documento sigue en',
    directiveIndex: 'Índice de la documentación',
    directiveMap: 'Mapa para agentes',
    directiveHtml: 'Versión HTML',
    apiIndexTitle: 'Referencia API',
    apiIndexLead: function (n) {
      return n + ' tipos públicos del SDK (clases, structs y enums). Este índice solo dice qué ' +
        'existe, sin enlaces: cada tipo está en `api/<Tipo>.md`, con la firma, los parámetros y la ' +
        'dirección nativa. Por ejemplo `api/CFont.md` o `api/CVehicle.md`.';
    },
    fullTitle: '# GTABridge — Documentación completa',
    fullIntro: 'SDK .NET (net48, x86) para crear plugins y mods de **GTA Vice City 1.0 EN** en C#. ' +
      'Envuelve las clases, funciones y estructuras reales del juego. Solo ese ejecutable: las ' +
      'direcciones son absolutas y otro build crashea a propósito. GTA III y San Andreas están congelados.',
    fullNote: 'Este fichero contiene toda la guía de la documentación en un solo texto. Es para ' +
      'agentes con acceso al fichero (Cursor, Claude Code, un checkout del repo), no para el ' +
      'lector de URL de un chat: ese corta el fichero. Para un chat, el mapa es {base}llms.txt ' +
      'y cada página está en `{base}<id>.md`.',
    coreTitle: '# GTABridge — lo esencial',
    coreIntro: '> SDK .NET (net48, x86) para crear plugins y mods de **GTA Vice City 1.0 EN** en C#. ' +
      'Envuelve las clases, funciones y estructuras reales del juego (los wrappers de ' +
      '`GTABridge.ViceCity`) y añade una capa de comandos estilo Sanny (`GTABridge.Gameplay`). Solo ' +
      'gta-vc.exe 1.0 EN: las direcciones son absolutas y otro build crashea a propósito.',
    coreNote: 'Esto es un resumen para leer de una vez: las **reglas duras** que evitan crasheos y ' +
      'las recetas más pedidas. No es toda la documentación.',
    coreSanny: 'Si vienes de Sanny Builder: **no imites `CREATE_CAR`** con `CAutomobile`. `Car.Create` ' +
      'elige la subclase nativa correcta según el `.ide`; crear el tipo equivocado revienta. Lo ' +
      'mismo con `CVehicle.Create`, que despacha por `eVehicleType`.',
    coreMap: 'Mapa completo: {base}llms.txt · una página: {base}<id>.md · un tipo: ' +
      '{base}api/<Tipo>.md · todo junto (para agentes con fichero): {base}llms-full.txt',
    coreUrls: 'Las URLs con `#` (`#/gotchas`) son rutas de la aplicación y pueden devolver el shell ' +
      'vacío. Usa las rutas `<id>.md` de este mapa.',
    coreHtml: 'Si tu lector no acepta `text/markdown` (algunos chats rechazan los `.md`), pide la ' +
      'misma página en HTML: `{base}<id>/`. Este fichero es `text/plain` y se puede pegar ' +
      'entero en la conversación; para un plugin completo, `{base}llms-pegado.txt` añade las ' +
      'firmas de Ped, Car, Player, Game y armas.',
    coreSkeletonTitle: '## Esqueleto de un plugin',
    coreSkeletonIntro: 'Con la capa fácil, hereda de `Script`: el loader lo descubre solo y `Main()` corre ' +
      'como una corrutina, un paso por frame (cada `yield return` espera).',
    coreWaits: 'Esperas: `Wait.Until(condición)`, `Wait.While(condición)`, `Wait.Ms(milisegundos)`, ' +
      '`Wait.Frames(n)`. Sin corrutina, hereda de `VCPlugin` y suscríbete a ' +
      '**`VCPlugin.GameTicking`** (no a `GameEvents.GameTicking`, que no existe), o implementa ' +
      '`IPlugin` (`OnTick`/`OnDraw`/`Shutdown`). Un `Script` se reinicia al cargar partida.',
    coreModels: 'Modelos: `Model` cubre peds y vehículos (`Model.Infernus`); las armas son ' +
      '`WeaponModel` (`WeaponModel.M4`, `WeaponModel.Colt45`, etc.) y también se cargan con ' +
      '`Streaming.LoadModel` antes de `GiveWeapon`. `Ped` es un struct: comprueba `ped.Exists`, ' +
      'no `!= null`; la salud es `Health` y la armadura `Armour` (no `Armor`).',
    llmsTitle: '# GTABridge',
    llmsIntro: '> SDK .NET (net48, x86) para crear plugins y mods de GTA Vice City 1.0 EN en C#. ' +
      'Envuelve las clases, funciones y estructuras reales del juego. Solo gta-vc.exe 1.0 EN: las ' +
      'direcciones son absolutas y otro build crashea a propósito. GTA III y San Andreas están congelados.',
    llmsHowTitle: '## Cómo leer esta documentación',
    llmsHowText: 'Este fichero es el mapa, no el contenido. Cada página tiene una URL `.../<id>.md` en ' +
      'la misma ruta que su HTML: pide la que necesites. `llms-core.txt` es un resumen para cuando ' +
      'solo puedes leer una URL; `llms-full.txt` es todo junto, para agentes con acceso al fichero.',
    llmsTable: ['| Fichero | Tamaño | Para qué |', '| --- | --- | --- |'],
    llmsCoreRow: '| `llms-core.txt` | {size} | Si solo puedes leer uno: qué es, las reglas duras, coches y HUD. |',
    llmsPasteRow: '| `llms-pegado.txt` | 17 KB | Autocontenido para **pegar en el chat**: esqueleto, trampas y firmas de Ped, Car, Player, Game, armas y HUD. |',
    llmsPageRow: '| `<id>.md` | 2–50 KB | Una página concreta (abajo, con su tamaño). |',
    llmsApiRow: '| `api/<Tipo>.md` | 1–50 KB | Un tipo de la API: firmas, parámetros, offsets. |',
    llmsApiIndexRow: '| `api/index.md` | {size} | Qué tipos existen (solo nombres). |',
    llmsDocsRow: '| `docs/<fichero>.md` | 1–50 KB | Guías internas del repositorio, partidas si no caben. |',
    llmsFullRow: '| `llms-full.txt` | {size} | Todo junto, para agentes con acceso al fichero. |',
    llmsHash: 'Las URLs con `#` (`#/gotchas`) son rutas de la aplicación: usan JavaScript y pueden ' +
      'devolver el shell vacío. Usa siempre las rutas `.md` de este mapa.',
    llmsMarkdown: 'GitHub Pages sirve los `.md` como `text/markdown`. Si tu herramienta lo rechaza, la ' +
      'misma página existe en HTML con barra final: `{base}<id>/`, y cada tipo en `' +
      '{base}api/<Tipo>/`. Si no puedes navegar, pega `llms-pegado.txt` (17 KB, esqueleto,\n' +
      'trampas y firmas de la API) o `llms-core.txt` (más corto).',
    llmsApiTitle: '## Referencia API',
    llmsApiCount: function (n) { return '- [' + n + ' tipos: índice](' + BASE_LANG + 'api/index.md)'; },
    llmsApiJson: function (size) { return '- JSON completo (' + size + ', para herramientas): ' + BASE_LANG + 'api.json'; },
    llmsApiCommon: 'Tipos de uso frecuente: ',
    llmsApiSplit: function (n, list) {
      return 'Los ' + n + ' tipos con más miembros (' + list + '…) van partidos en ' +
        '`<Tipo>.md`, `<Tipo>-2.md`…, porque no caben en una lectura. La primera parte dice ' +
        'cuál es la siguiente.';
    },
    llmsAllTypes: '### Todos los tipos',
    llmsNotGenerated: '- (no generado en esta ejecución: falta api.json)',
    llmsInternalTitle: '## Guías internas del repositorio',
    llmsInternalText: 'Documentos de trabajo del repositorio, copiados tal cual y partidos si no caben en ' +
      'una lectura.',
    llmsOptional: '## Optional',
    llmsRepo: '- [Repositorio](https://github.com/ete-okkk/GTABridge)',
    llmsWeb: '- [Web navegable]({base})',
    consoleTitle: 'GTABridge — documentación en texto',
    consolePages: 'páginas',
    consoleOfContent: 'de contenido',
    consoleApi: 'api',
    consoleTypes: 'tipos',
    consoleOmitted: 'omitida',
    consoleDocs: 'docs',
    consoleGuides: 'guías internas',
    consoleApiDir: 'api/ (446 tipos)',
    consoleDocsDir: 'docs/ (copia)'
  },
  en: {
    apiReference: 'API reference',
    inherits: 'inherits from',
    size: 'size',
    source: 'source',
    declaration: 'Declaration',
    values: 'Values',
    name: 'Name',
    value: 'Value',
    description: 'Description',
    summaryTitle: 'Member summary',
    member: 'Member',
    type: 'Type',
    parameter: 'Parameter',
    returns: 'Returns',
    native: 'native',
    inherited: 'Inherited members',
    from: 'From',
    continues: 'This topic continues in',
    part: 'Part',
    of: 'of',
    starts: 'Start at',
    docContinues: 'This document continues in',
    directiveIndex: 'Documentation index',
    directiveMap: 'Map for agents',
    directiveHtml: 'HTML version',
    apiIndexTitle: 'API reference',
    apiIndexLead: function (n) {
      return n + ' public types in the SDK (classes, structs and enums). This index only lists what ' +
        'exists, without links: each type is in `api/<Type>.md`, with its signature, parameters and ' +
        'native address. For example `api/CFont.md` or `api/CVehicle.md`.';
    },
    fullTitle: '# GTABridge — Complete documentation',
    fullIntro: '.NET SDK (net48, x86) for writing plugins and mods for **GTA Vice City 1.0 EN** in C#. ' +
      'It wraps the real game classes, functions and structures. Only that executable: the ' +
      'addresses are absolute and another build crashes on purpose. GTA III and San Andreas are frozen.',
    fullNote: 'This file contains the whole documentation guide in a single text. It is for ' +
      'agents with file access (Cursor, Claude Code, a repo checkout), not for a chat URL ' +
      'reader: that one truncates the file. For a chat, the map is {base}llms.txt and each page ' +
      'is at `{base}<id>.md`.',
    coreTitle: '# GTABridge — the essentials',
    coreIntro: '> .NET SDK (net48, x86) for writing plugins and mods for **GTA Vice City 1.0 EN** in C#. ' +
      'It wraps the real game classes, functions and structures (the `GTABridge.ViceCity` wrappers) ' +
      'and adds a Sanny-style command layer (`GTABridge.Gameplay`). Only gta-vc.exe 1.0 EN: the ' +
      'addresses are absolute and another build crashes on purpose.',
    coreNote: 'This is a one-read summary: the **hard rules** that prevent crashes and the most ' +
      'requested recipes. It is not the whole documentation.',
    coreSanny: 'Coming from Sanny Builder: **do not imitate `CREATE_CAR`** with `CAutomobile`. ' +
      '`Car.Create` picks the correct native subclass from the `.ide`; creating the wrong type ' +
      'crashes. The same goes for `CVehicle.Create`, which dispatches on `eVehicleType`.',
    coreMap: 'Full map: {base}llms.txt · one page: {base}<id>.md · one type: ' +
      '{base}api/<Type>.md · everything (for agents with file access): {base}llms-full.txt',
    coreUrls: 'URLs with `#` (`#/gotchas`) are application routes and may return the empty shell. ' +
      'Use the `<id>.md` routes in this map.',
    coreHtml: 'If your reader does not accept `text/markdown` (some chats reject `.md` files), request ' +
      'the same page as HTML: `{base}<id>/`. This file is `text/plain` and can be pasted whole ' +
      'into the conversation; for a complete plugin, `{base}llms-pegado.txt` adds the ' +
      'Ped, Car, Player, Game and weapon signatures.',
    coreSkeletonTitle: '## Plugin skeleton',
    coreSkeletonIntro: 'With the easy layer, inherit from `Script`: the loader discovers it and `Main()` ' +
      'runs as a coroutine, one step per frame (each `yield return` waits).',
    coreWaits: 'Waits: `Wait.Until(condition)`, `Wait.While(condition)`, `Wait.Ms(milliseconds)`, ' +
      '`Wait.Frames(n)`. Without a coroutine, inherit from `VCPlugin` and subscribe to ' +
      '**`VCPlugin.GameTicking`** (not `GameEvents.GameTicking`, which does not exist), or implement ' +
      '`IPlugin` (`OnTick`/`OnDraw`/`Shutdown`). A `Script` restarts when a save is loaded.',
    coreModels: 'Models: `Model` covers peds and vehicles (`Model.Infernus`); weapons are ' +
      '`WeaponModel` (`WeaponModel.M4`, `WeaponModel.Colt45`, etc.) and are also loaded with ' +
      '`Streaming.LoadModel` before `GiveWeapon`. `Ped` is a struct: check `ped.Exists`, not ' +
      '`!= null`; health is `Health` and armour is `Armour` (not `Armor`).',
    llmsTitle: '# GTABridge',
    llmsIntro: '> .NET SDK (net48, x86) for writing plugins and mods for GTA Vice City 1.0 EN in C#. ' +
      'It wraps the real game classes, functions and structures. Only gta-vc.exe 1.0 EN: the ' +
      'addresses are absolute and another build crashes on purpose. GTA III and San Andreas are frozen.',
    llmsHowTitle: '## How to read this documentation',
    llmsHowText: 'This file is the map, not the content. Each page has a `.../<id>.md` URL at the same ' +
      'path as its HTML: request the one you need. `llms-core.txt` is a summary for when you can ' +
      'only read one URL; `llms-full.txt` is everything together, for agents with file access.',
    llmsTable: ['| File | Size | Purpose |', '| --- | --- | --- |'],
    llmsCoreRow: '| `llms-core.txt` | {size} | If you can only read one: what it is, hard rules, cars and HUD. |',
    llmsPasteRow: '| `llms-pegado.txt` | 17 KB | Self-contained for **pasting into the chat**: skeleton, pitfalls, and Ped, Car, Player, Game, weapon and HUD signatures. |',
    llmsPageRow: '| `<id>.md` | 2–50 KB | One specific page (below, with its size). |',
    llmsApiRow: '| `api/<Type>.md` | 1–50 KB | One API type: signatures, parameters, offsets. |',
    llmsApiIndexRow: '| `api/index.md` | {size} | Which types exist (names only). |',
    llmsDocsRow: '| `docs/<file>.md` | 1–50 KB | Internal repository guides, split when needed. |',
    llmsFullRow: '| `llms-full.txt` | {size} | Everything together, for agents with file access. |',
    llmsHash: 'URLs with `#` (`#/gotchas`) are application routes: they use JavaScript and may return ' +
      'the empty shell. Always use the `.md` routes in this map.',
    llmsMarkdown: 'GitHub Pages serves `.md` as `text/markdown`. If your tool rejects that, the same ' +
      'page exists as HTML with a trailing slash: `{base}<id>/`, and each type at ' +
      '`{base}api/<Type>/`. If you cannot browse, paste `llms-pegado.txt` (17 KB, skeleton,\n' +
      'pitfalls and API signatures) or `llms-core.txt` (shorter).',
    llmsApiTitle: '## API reference',
    llmsApiCount: function (n) { return '- [' + n + ' types: index](' + BASE_LANG + 'api/index.md)'; },
    llmsApiJson: function (size) { return '- Full JSON (' + size + ', for tools): ' + BASE + 'api.en.json'; },
    llmsApiCommon: 'Commonly used types: ',
    llmsApiSplit: function (n, list) {
      return 'The ' + n + ' types with the most members (' + list + '…) are split into ' +
        '`<Type>.md`, `<Type>-2.md`…, because they do not fit in one read. The first part says ' +
        'which one comes next.';
    },
    llmsAllTypes: '### All types',
    llmsNotGenerated: '- (not generated in this run: api.json is missing)',
    llmsInternalTitle: '## Internal repository guides',
    llmsInternalText: 'Repository working documents, copied as-is and split when they do not fit in ' +
      'one read.',
    llmsOptional: '## Optional',
    llmsRepo: '- [Repository](https://github.com/ete-okkk/GTABridge)',
    llmsWeb: '- [Browsable site]({base}en/)',
    consoleTitle: 'GTABridge — text documentation',
    consolePages: 'pages',
    consoleOfContent: 'of content',
    consoleApi: 'api',
    consoleTypes: 'types',
    consoleOmitted: 'omitted',
    consoleDocs: 'docs',
    consoleGuides: 'internal guides',
    consoleApiDir: 'api/ (446 types)',
    consoleDocsDir: 'docs/ (copy)'
  }
};

const SKELETON = {
  es: [
    'using System.Collections;              // IEnumerator',
    'using System.Windows.Forms;            // Keys',
    'using GTABridge;                       // PluginInfo, Diagnostics',
    'using GTABridge.Gameplay;              // Script, Wait, Streaming, Model, Car, Player, Blip',
    '',
    '[PluginInfo(Id = "SpawnCoche", Game = "VC")]',
    'public sealed class SpawnCoche : Script',
    '{',
    '    protected override IEnumerator Main()',
    '    {',
    '        while (true)',
    '        {',
    '            // Teclas (heredadas de VCPlugin): IsKeyJustPressed, IsKeyPressed,',
    '            // IsKeyJustReleased. Keys es System.Windows.Forms.Keys.',
    '            yield return Wait.Until(() => IsKeyJustPressed(Keys.F5));',
    '',
    '            if (!Player.Local.IsPlaying) continue;   // menú, carga, muerte',
    '',
    '            yield return Streaming.LoadModel(Model.Infernus);  // reintenta cada frame',
    '            Car coche = Car.Create(Model.Infernus, Player.Local.Position, 90f);',
    '            coche.SetColors(1, 1);',
    '            Blip.AddForCar(coche, BlipColor.Yellow);',
    '        }',
    '    }',
    '}'
  ],
  en: [
    'using System.Collections;              // IEnumerator',
    'using System.Windows.Forms;            // Keys',
    'using GTABridge;                       // PluginInfo, Diagnostics',
    'using GTABridge.Gameplay;              // Script, Wait, Streaming, Model, Car, Player, Blip',
    '',
    '[PluginInfo(Id = "SpawnCar", Game = "VC")]',
    'public sealed class SpawnCar : Script',
    '{',
    '    protected override IEnumerator Main()',
    '    {',
    '        while (true)',
    '        {',
    '            // Keys (inherited from VCPlugin): IsKeyJustPressed, IsKeyPressed,',
    '            // IsKeyJustReleased. Keys is System.Windows.Forms.Keys.',
    '            yield return Wait.Until(() => IsKeyJustPressed(Keys.F5));',
    '',
    '            if (!Player.Local.IsPlaying) continue;   // menu, loading, death',
    '',
    '            yield return Streaming.LoadModel(Model.Infernus);  // retries every frame',
    '            Car car = Car.Create(Model.Infernus, Player.Local.Position, 90f);',
    '            car.SetColors(1, 1);',
    '            Blip.AddForCar(car, BlipColor.Yellow);',
    '        }',
    '    }',
    '}'
  ]
};


/* ------------------------------------------------------------------ utils */

function read(file) {
  return fs.readFileSync(file, 'utf8');
}

function write(file, text) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, text.replace(/\r\n/g, '\n').replace(/\s+$/, '') + '\n', 'utf8');
}

function bytes(n) {
  if (n < 1024) return n + ' B';
  if (n < 1024 * 1024) return (n / 1024).toFixed(1).replace('.', ',') + ' KB';
  return (n / 1024 / 1024).toFixed(2).replace('.', ',') + ' MB';
}

function sizeOf(text) {
  return Buffer.byteLength(text, 'utf8');
}

/* Borra los .md de un directorio antes de regenerarlo: si una página deja de
   partirse, no debe quedar su md/<id>-2.md de la ejecución anterior. */
function clearMarkdown(dir) {
  if (!fs.existsSync(dir)) return;
  for (const f of fs.readdirSync(dir)) {
    if (/\.md$/i.test(f)) fs.unlinkSync(path.join(dir, f));
  }
}

/* Borra el espejo antiguo (docs/web/md/). Ahora los .md viven en la misma
   ruta que su página y no queremos que el artefacto arrastre una copia. */
function removeLegacy() {
  const legacy = path.join(WEB, 'md');
  if (fs.existsSync(legacy)) fs.rmSync(legacy, { recursive: true, force: true });
}

/* Borra los .md generados en la raíz del idioma (index.md, quickstart.md…)
   sin tocar el README. Si una página desaparece, no debe quedar su .md de la
   vez anterior. */
function clearRootMarkdown(dir) {
  fs.mkdirSync(dir, { recursive: true });
  for (const f of fs.readdirSync(dir)) {
    if (/\.md$/i.test(f) && f.toLowerCase() !== 'readme.md') {
      fs.unlinkSync(path.join(dir, f));
    }
  }
}

/* Parte un Markdown en trozos que quepan en una lectura. Corta entre
   secciones y, si una sigue siendo grande, baja un nivel de encabezado
   (## → ### → …). Si el trozo es una tabla, reparte las filas repitiendo la
   cabecera. Nunca parte un bloque de código: si uno solo pasa del límite, se
   queda entero y el llamador avisa. */
function splitMarkdown(md, limit) {
  if (md.length <= limit) return [md];
  return splitByHeading(md, limit, 2);
}

function splitByHeading(md, limit, level) {
  if (md.length <= limit) return [md];
  if (level > 6) return splitTable(md, limit);

  const prefix = '#'.repeat(level) + ' ';
  const blocks = [];
  let cur = [];
  let fence = null;
  for (const line of md.split('\n')) {
    const marker = line.match(/^(`{3,})/);
    if (!fence && line.indexOf(prefix) === 0 && cur.length) {
      blocks.push(cur.join('\n'));
      cur = [];
    }
    cur.push(line);
    if (marker) {
      if (!fence) fence = marker[1];
      else if (marker[1] === fence) fence = null;
    }
  }
  if (cur.length) blocks.push(cur.join('\n'));
  if (blocks.length < 2) return splitByHeading(md, limit, level + 1);

  const out = [];
  let chunk = '';
  const flush = function () {
    if (chunk) out.push(chunk.replace(/\n+$/, ''));
    chunk = '';
  };
  for (const b of blocks) {
    if (chunk && sizeOf(chunk) + 1 + sizeOf(b) > limit) flush();
    if (sizeOf(b) > limit) {
      flush();
      for (const sub of splitByHeading(b, limit, level + 1)) out.push(sub);
      continue;
    }
    chunk = chunk ? chunk + '\n\n' + b : b;
  }
  flush();
  return out;
}

function splitTable(md, limit) {
  const lines = md.split('\n');
  const out = [];
  let cur = [];
  let size = 0;
  const flush = function () {
    if (cur.length) out.push(cur.join('\n').replace(/\n+$/, ''));
    cur = [];
    size = 0;
  };
  const push = function (line) {
    if (cur.length && size + line.length + 1 > limit) flush();
    cur.push(line);
    size += line.length + 1;
  };

  for (let i = 0; i < lines.length; i++) {
    if (!/^\|/.test(lines[i])) { push(lines[i]); continue; }
    const rows = [];
    while (i < lines.length && /^\|/.test(lines[i])) { rows.push(lines[i]); i++; }
    i--;

    /* Una tabla que cabe se deja tal cual. */
    if (sizeOf(rows.join('\n')) <= limit) {
      for (const row of rows) push(row);
      continue;
    }

    /* Las dos primeras líneas son los títulos y el separador: cada trozo las
       repite para que el Markdown siga siendo una tabla válida. La tabla
       continúa el trozo actual: no se separa de su encabezado. */
    const head = rows.slice(0, 2);
    if (cur.length && cur[cur.length - 1].trim() !== '') push('');
    for (const l of head) { cur.push(l); size += l.length + 1; }
    for (const row of rows.slice(2)) {
      if (size + row.length + 1 > limit) {
        out.push(cur.join('\n').replace(/\n+$/, ''));
        cur = head.slice();
        size = head.reduce(function (a, l) { return a + l.length + 1; }, 0);
      }
      cur.push(row);
      size += row.length + 1;
    }
  }
  flush();
  return out;
}

const ENTITIES = {
  amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: '\u00a0',
  hellip: '…', mdash: '—', ndash: '–', rarr: '→', larr: '←', uarr: '↑', darr: '↓',
  harr: '↔', rArr: '⇒', times: '×', divide: '÷', laquo: '«', raquo: '»',
  ldquo: '“', rdquo: '”', lsquo: '‘', rsquo: '’', deg: '°', middot: '·',
  bull: '•', copy: '©', reg: '®', trade: '™', euro: '€', pound: '£',
  sect: '§', para: '¶', dagger: '†', plusmn: '±', frac12: '½', frac14: '¼',
  sup2: '²', sup3: '³', ne: '≠', le: '≤', ge: '≥', check: '✓', shy: ''
};

function decodeEntities(s) {
  return String(s).replace(/&(?:#(\d+)|#x([0-9a-fA-F]+)|([a-zA-Z][a-zA-Z0-9]*));/g, function (m, dec, hex, name) {
    if (dec) return String.fromCharCode(parseInt(dec, 10));
    if (hex) return String.fromCharCode(parseInt(hex, 16));
    const v = ENTITIES[name];
    return v === undefined ? m : v;
  });
}

/* --------------------------------------------------------- parser de HTML */

const VOID = new Set(['br', 'hr', 'img', 'input', 'meta', 'link', 'source', 'col', 'wbr', 'area', 'base']);
const ATTR_RE = /([^\s"'<>\/=]+)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>`]+)))?/g;
const TAG_RE = /<!--[\s\S]*?-->|<\/([a-zA-Z][\w:-]*)\s*>|<([a-zA-Z][\w:-]*)((?:"[^"]*"|'[^']*'|[^>"'])*?)(\/?)>/g;

function parseAttrs(src) {
  const attrs = {};
  ATTR_RE.lastIndex = 0;
  let m;
  while ((m = ATTR_RE.exec(src || ''))) {
    attrs[m[1].toLowerCase()] = decodeEntities(m[2] !== undefined ? m[2] : (m[3] !== undefined ? m[3] : (m[4] || '')));
  }
  return attrs;
}

function parseHtml(html) {
  const root = { tag: '#root', attrs: {}, children: [] };
  const stack = [root];
  let last = 0;
  let m;
  TAG_RE.lastIndex = 0;
  while ((m = TAG_RE.exec(html))) {
    if (m.index > last) {
      stack[stack.length - 1].children.push({ tag: '#text', text: decodeEntities(html.slice(last, m.index)) });
    }
    last = TAG_RE.lastIndex;
    if (m[0].slice(0, 4) === '<!--') continue;
    if (m[1]) {
      const tag = m[1].toLowerCase();
      for (let i = stack.length - 1; i > 0; i--) {
        if (stack[i].tag === tag) { stack.length = i; break; }
      }
    } else {
      const tag = m[2].toLowerCase();
      const node = { tag: tag, attrs: parseAttrs(m[3] || ''), children: [] };
      stack[stack.length - 1].children.push(node);
      if (!VOID.has(tag) && !m[4]) stack.push(node);
    }
  }
  if (last < html.length) {
    stack[stack.length - 1].children.push({ tag: '#text', text: decodeEntities(html.slice(last)) });
  }
  return root;
}

/* ------------------------------------------------------------ HTML → MD */

const BLOCK = new Set([
  'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'p', 'ul', 'ol', 'pre', 'table', 'div',
  'section', 'blockquote', 'hr', 'nav', 'figure', 'figcaption', 'details', 'summary', 'dl', 'dt', 'dd'
]);

function hasClass(node, name) {
  return (' ' + (node.attrs.class || '') + ' ').indexOf(' ' + name + ' ') >= 0;
}

function textOf(node) {
  if (!node) return '';
  if (node.tag === '#text') return node.text;
  if (node.tag === 'br') return ' ';
  return (node.children || []).map(textOf).join('');
}

/* Busca el primer descendiente que cumpla el predicado (incluye al propio nodo
   solo en sus hijos, que es lo que necesitan los li con divs intermedios). */
function findDeep(node, pred) {
  for (const c of node.children || []) {
    if (typeof c === 'string') continue;
    if (pred(c)) return c;
    const found = findDeep(c, pred);
    if (found) return found;
  }
  return null;
}

function collapse(s) {
  return String(s).replace(/\s+/g, ' ');
}

function escapeText(s) {
  return s.replace(/([*_`\[\]])/g, '\\$1');
}

/* Junta piezas inline sin duplicar espacios en las costuras. */
function joinInline(parts) {
  let out = '';
  for (let i = 0; i < parts.length; i++) {
    let p = parts[i];
    if (!p) continue;
    if (out && /\s$/.test(out) && /^\s/.test(p)) p = p.replace(/^\s+/, '');
    out += p;
  }
  return out;
}

function fenceFor(code) {
  let n = 3;
  const re = /`{3,}/g;
  let m;
  while ((m = re.exec(code))) n = Math.max(n, m[0].length + 1);
  return '`'.repeat(n);
}

function makeConverter(resolveLink) {
  function inlineNodes(nodes) {
    const parts = [];
    for (const node of nodes) parts.push(inline(node));
    return joinInline(parts);
  }

  function inline(node) {
    if (typeof node === 'string') return escapeText(collapse(node));
    switch (node.tag) {
      case '#text':
        return escapeText(collapse(node.text));
      case 'br':
        return '\n';
      case 'a': {
        const label = inlineNodes(node.children).trim();
        const href = resolveLink(node.attrs.href);
        if (!href) return label;
        return '[' + (label || href) + '](' + href + ')';
      }
      case 'code': {
        const t = textOf(node).replace(/\n/g, ' ');
        const fence = '`'.repeat(Math.max(1, (t.match(/`+/g) || []).map(function (x) { return x.length + 1; }).reduce(function (a, b) { return Math.max(a, b); }, 0)));
        return fence + t + fence;
      }
      case 'kbd':
        return '`' + textOf(node) + '`';
      case 'b':
      case 'strong': {
        const t = inlineNodes(node.children).trim();
        return t ? '**' + t + '**' : '';
      }
      case 'i':
      case 'em': {
        const t = inlineNodes(node.children).trim();
        return t ? '*' + t + '*' : '';
      }
      case 'img': {
        const alt = node.attrs.alt || '';
        const src = (node.attrs.src || '').replace(/\{\{REL\}\}/g, '');
        return src ? '![' + alt + '](' + src + ')' : alt;
      }
      case 'span':
      case 'small':
      case 'u':
      case 'sub':
      case 'sup':
      case 'abbr':
      case 'time':
      case 'mark':
        return inlineNodes(node.children);
      default:
        if (BLOCK.has(node.tag)) return '\n' + blocks(node) + '\n';
        return inlineNodes(node.children);
    }
  }

  function inlineOf(node) {
    return inlineNodes(node.children).trim();
  }

  function blocks(node) {
    return renderChildren(node.children);
  }

  function renderChildren(nodes) {
    const out = [];
    let buf = [];
    const flush = function () {
      if (!buf.length) return;
      const t = joinInline(buf).replace(/[ \t]+$/g, '');
      if (t.trim()) out.push(t.trim());
      buf = [];
    };
    for (const child of nodes) {
      if (typeof child === 'string') { buf.push(escapeText(collapse(child))); continue; }
      if (child.tag === '#text') { buf.push(escapeText(collapse(child.text))); continue; }
      if (BLOCK.has(child.tag) || child.tag === 'li') { flush(); const b = block(child); if (b && b.trim()) out.push(b); }
      else buf.push(inline(child));
    }
    flush();
    return out.filter(function (x) { return x && x.trim(); }).join('\n\n');
  }

  function block(node) {
    /* Rótulo decorativo de la portada: no aporta nada al texto. */
    if (hasClass(node, 'hero-kicker')) return '';
    switch (node.tag) {
      case 'h1': case 'h2': case 'h3': case 'h4': case 'h5': case 'h6': {
        const level = parseInt(node.tag.slice(1), 10);
        const t = inlineOf(node).replace(/\n+/g, ' ');
        return t ? ' '.repeat(0) + '#'.repeat(level) + ' ' + t : '';
      }
      case 'p': {
        const t = renderChildren(node.children);
        return t;
      }
      case 'hr':
        return '---';
      case 'pre':
        return renderCode(node);
      case 'ul':
      case 'ol':
        return renderList(node);
      case 'table':
        return renderTable(node);
      case 'blockquote':
        return prefixQuote(renderChildren(node.children));
      case 'div':
      case 'section':
      case 'nav':
      case 'figure':
      case 'details':
      case 'dl': {
        if (hasClass(node, 'callout')) return renderCallout(node);
        if (hasClass(node, 'card-grid') || hasClass(node, 'link-grid')) return renderCards(node);
        if (hasClass(node, 'hero')) return renderChildren(node.children);
        if (hasClass(node, 'steps')) return renderList({ tag: 'ol', attrs: {}, children: node.children });
        return renderChildren(node.children);
      }
      default:
        return renderChildren(node.children);
    }
  }

  function renderCode(node) {
    const codeNode = (node.children || []).find(function (c) { return c.tag === 'code'; });
    const lang = ((codeNode && codeNode.attrs['data-lang']) || node.attrs['data-lang'] || '').trim();
    const code = (codeNode ? textOf(codeNode) : textOf(node)).replace(/^\n/, '').replace(/\s+$/, '');
    const fence = fenceFor(code);
    return fence + lang + '\n' + code + '\n' + fence;
  }

  function renderList(node) {
    const ordered = node.tag === 'ol';
    const lines = [];
    let i = 0;
    for (const li of node.children) {
      if (typeof li === 'string' || li.tag !== 'li') continue;
      i++;
      const marker = ordered ? (i + '. ') : '- ';
      const content = renderListItem(li);
      const indent = ' '.repeat(marker.length);
      lines.push(marker + content.split('\n').join('\n' + indent));
    }
    return lines.join('\n');
  }

  function renderListItem(li) {
    /* Los pasos numerados del inicio meten un h3 dentro del li: en Markdown un
       encabezado dentro de una lista se lee mal, así que va en negrita. */
    if (hasClass(li, 'step')) {
      const head = findDeep(li, function (c) { return /^h[1-6]$/.test(c.tag); });
      const para = findDeep(li, function (c) { return c.tag === 'p'; });
      const title = head ? inlineOf(head) : '';
      const desc = para ? inlineOf(para) : '';
      return (title ? '**' + title + '**' : '') + (title && desc ? ' — ' : '') + desc;
    }
    const chunks = [];
    let buf = '';
    const pushInline = function (s) {
      if (!s) return;
      if (buf && /\s$/.test(buf) && /^\s/.test(s)) s = s.replace(/^\s+/, '');
      buf += s;
    };
    for (const child of li.children || []) {
      if (typeof child === 'string' || child.tag === '#text') {
        pushInline(escapeText(collapse(typeof child === 'string' ? child : child.text)));
        continue;
      }
      if (child.tag === 'span' && (hasClass(child, 'step-num') || child.attrs['aria-hidden'] === 'true')) continue;
      if (BLOCK.has(child.tag)) {
        const b = block(child);
        if (buf.trim()) { chunks.push(buf.trim()); buf = ''; }
        if (b && b.trim()) chunks.push(b);
      } else {
        pushInline(inline(child));
      }
    }
    if (buf.trim()) chunks.push(buf.trim());
    return chunks.join('\n\n').trim();
  }

  function cellMd(node) {
    const t = inlineOf(node).replace(/\n+/g, ' ').replace(/\|/g, '\\|');
    return t.trim();
  }

  function renderTable(node) {
    const rows = [];
    (function walk(n) {
      for (const c of n.children || []) {
        if (typeof c === 'string') continue;
        if (c.tag === 'tr') rows.push(c);
        else walk(c);
      }
    })(node);
    if (!rows.length) return '';
    const head = rows[0];
    const headCells = (head.children || []).filter(function (c) { return c.tag === 'th' || c.tag === 'td'; });
    const header = headCells.map(cellMd);
    const body = rows.slice(1).map(function (tr) {
      return (tr.children || []).filter(function (c) { return c.tag === 'td' || c.tag === 'th'; }).map(cellMd);
    });
    const cols = Math.max(header.length, body.reduce(function (a, r) { return Math.max(a, r.length); }, 0));
    const line = function (cells) {
      const out = [];
      for (let i = 0; i < cols; i++) out.push(cells[i] || '');
      return '| ' + out.join(' | ') + ' |';
    };
    const sep = [];
    for (let i = 0; i < cols; i++) sep.push('---');
    const out = [line(header), '| ' + sep.join(' | ') + ' |'];
    for (const r of body) out.push(line(r));
    return out.join('\n');
  }

  function renderCallout(node) {
    const cls = (node.attrs.class || '').split(/\s+/);
    const kind = cls.filter(function (c) { return c && c !== 'callout'; })[0] || 'info';
    const label = (LANG === 'en'
      ? { info: 'Note', tip: 'Tip', warn: 'Warning', danger: 'Caution' }
      : { info: 'Nota', tip: 'Consejo', warn: 'Aviso', danger: 'Cuidado' })[kind] || kind;
    const titleNode = (node.children || []).find(function (c) { return c.tag === 'span' && hasClass(c, 'callout-title'); });
    const title = titleNode ? inlineOf(titleNode) : '';
    const rest = { tag: 'div', attrs: {}, children: (node.children || []).filter(function (c) { return c !== titleNode; }) };
    const body = renderChildren(rest.children);
    const head = '**' + label + (title ? ' · ' + title : '') + '**';
    return prefixQuote(head + (body ? '\n\n' + body : ''));
  }

  function renderCards(node) {
    const items = [];
    for (const c of node.children || []) {
      if (typeof c === 'string' || (c.tag !== 'a' && c.tag !== 'div')) continue;
      const heading = (c.children || []).find(function (x) { return x && /^h[1-6]$/.test(x.tag); });
      const title = (heading ? inlineOf(heading) : textOf(c).trim()).replace(/[↗→]\s*$/, '').trim();
      const para = (c.children || []).find(function (x) { return x && x.tag === 'p'; });
      const desc = para ? inlineOf(para) : '';
      const href = resolveLink(c.attrs.href);
      const link = href && c.tag === 'a' ? '[' + title + '](' + href + ')' : '**' + title + '**';
      items.push('- ' + link + (desc ? ' — ' + desc : ''));
    }
    return items.join('\n');
  }

  function prefixQuote(md) {
    return md.split('\n').map(function (l) { return l ? '> ' + l : '>'; }).join('\n');
  }

  return {
    convert: function (html) {
      const tree = parseHtml(html || '');
      return tidy(renderChildren(tree.children));
    }
  };
}

/* Limpia el resultado: sin más de una línea en blanco seguida y sin espacios
   finales. Respeta el interior de los bloques de código. */
function tidy(md) {
  const lines = String(md).replace(/\r\n/g, '\n').split('\n');
  const out = [];
  let fence = null;
  let blank = 0;
  for (const raw of lines) {
    const line = fence ? raw : raw.replace(/[ \t]+$/, '');
    const m = line.match(/^(`{3,})/);
    if (m) {
      if (!fence) fence = m[1];
      else if (m[1] === fence) fence = null;
      out.push(line);
      blank = 0;
      continue;
    }
    if (!fence && line === '') {
      blank++;
      if (blank > 1) continue;
    } else {
      blank = 0;
    }
    out.push(line);
  }
  return out.join('\n').replace(/^\n+/, '').replace(/\n+$/, '');
}

/* ------------------------------------------------- carga de content/*.js */

function contentFiles(indexHtml) {
  /* La lista vive en los bloques <!-- lang:xx --> de shell.html. */
  return content.contentFiles(indexHtml, LANG);
}

function loadPages() {
  const sandboxGlobal = global;
  sandboxGlobal.window = sandboxGlobal;
  sandboxGlobal.document = {
    createElement: function () {
      return {
        _html: '',
        set innerHTML(v) { this._html = v; this._text = decodeEntities(String(v).replace(/<[^>]*>/g, ' ')); },
        get textContent() { return this._text || ''; }
      };
    }
  };

  /* La lista de scripts vive en la plantilla, no en index.html (que se
     genera). Así el generador de texto no depende de una salida. */
  global.GTABridgeDocs = undefined;
  global.Docs = undefined;
  global.GTABRIDGE_LANG = LANG;
  global.GTABRIDGE_STATIC = '';
  global.GTABRIDGE_BASE = '';
  const shell = read(path.join(WEB, 'tools', 'shell.html'));
  const files = contentFiles(shell);
  const run = function (file) {
    const full = path.join(WEB, file);
    if (!fs.existsSync(full)) {
      console.warn('  aviso: falta ' + file + ' (página sin traducir)');
      return;
    }
    vm.runInThisContext(read(full), { filename: full });
  };
  run('assets/js/core.js');
  for (const f of files) run(f);

  const Docs = sandboxGlobal.GTABridgeDocs;
  if (!Docs || !Docs.pages) throw new Error('No se cargaron páginas: revisa assets/js/core.js');

  const groups = Docs.groups.map(function (g) { return g.id; });
  const pages = Docs.pages.slice().sort(function (a, b) {
    const ga = groups.indexOf(a.group), gb = groups.indexOf(b.group);
    if (ga !== gb) return ga - gb;
    const oa = a.order == null ? 9999 : a.order, ob = b.order == null ? 9999 : b.order;
    if (oa !== ob) return oa - ob;
    return String(a.title).localeCompare(String(b.title));
  });
  return { pages: pages, groups: Docs.groups, homeId: Docs.homeId };
}

/* -------------------------------------------------------- referencia API */

function loadApi(lang) {
  const file = path.join(WEB, lang === 'en' ? 'api.en.json' : 'api.json');
  if (!fs.existsSync(file)) {
    console.warn('  aviso: falta docs/web/' + path.basename(file) + '; se omite la referencia API');
    return null;
  }
  return JSON.parse(read(file));
}

const KIND_LABEL = {
  es: {
    'class': 'clase', 'struct': 'struct', 'enum': 'enum', 'interface': 'interfaz',
    'constructor': 'constructor', 'method': 'método', 'property': 'propiedad',
    'field': 'campo', 'event': 'evento', 'delegate': 'delegado'
  },
  en: {
    'class': 'class', 'struct': 'struct', 'enum': 'enum', 'interface': 'interface',
    'constructor': 'constructor', 'method': 'method', 'property': 'property',
    'field': 'field', 'event': 'event', 'delegate': 'delegate'
  }
};

function kindLabel(t) {
  const labels = KIND_LABEL[LANG] || KIND_LABEL.es;
  let base = labels[t.kind] || t.kind;
  if (t.kind === 'class') {
    if (/\bstatic\b/.test(t.mods || '')) base = LANG === 'en' ? 'static class' : 'clase estática';
    else if (/\babstract\b/.test(t.mods || '')) base = LANG === 'en' ? 'abstract class' : 'clase abstracta';
  }
  return base;
}

function truncate(s, n) {
  s = plain(s);
  if (s.length <= n) return s;
  return s.slice(0, n - 1).replace(/\s+\S*$/, '') + '…';
}

/* Los resúmenes de api.json vienen con entidades HTML (de los comentarios XML):
   `&lt;&lt;` es `<<`. Se decodifican al pasarlas a texto plano. */
function plain(s) {
  return decodeEntities(String(s == null ? '' : s)).replace(/\s+/g, ' ').trim();
}

function mdCell(s) {
  return String(s == null ? '' : s).replace(/\|/g, '\\|').replace(/\s+/g, ' ').trim();
}

function mdCode(lang, src) {
  const code = String(src == null ? '' : src).replace(/\s+$/, '');
  const fence = fenceFor(code);
  return fence + (lang || '') + '\n' + code + '\n' + fence;
}

function declLine(t) {
  const mods = t.mods ? t.mods + ' ' : '';
  let s = 'public ' + mods + t.kind + ' ' + t.name;
  if (t.base) s += ' : ' + t.base;
  return s;
}

function baseName(t) {
  if (!t.base) return null;
  const b = t.base.split(',')[0].trim().replace(/<.*$/, '').trim();
  return b || null;
}

function renderApiType(t, byName) {
  const out = [];
  const labels = KIND_LABEL[LANG] || KIND_LABEL.es;
  const kind = kindLabel(t);
  out.push('# ' + t.name + ' (' + kind + ')');
  out.push('');

  const meta = [];
  meta.push('`' + t.ns + '`');
  const bn = baseName(t);
  if (bn) {
    const bt = byName[bn];
    meta.push(T[LANG].inherits + ' ' + (bt ? '[' + bt.name + '](' + BASE_LANG + 'api/' + bt.id + '.md)' : '`' + bn + '`'));
  }
  if (t.size) meta.push(T[LANG].size + ' `' + t.size + '`');
  if (t.file) meta.push(T[LANG].source + ' `' + t.file + ':' + t.line + '`');
  out.push(meta.join(' · '));
  out.push('');

  if (t.summary) { out.push('> ' + plain(t.summary)); out.push(''); }
  if (t.remarks) { out.push(plain(t.remarks)); out.push(''); }

  out.push('## ' + T[LANG].declaration);
  out.push('');
  out.push(mdCode('csharp', declLine(t)));
  out.push('');

  if (t.kind === 'enum') {
    if (t.enumValues && t.enumValues.length) {
      out.push('## ' + T[LANG].values);
      out.push('');
      out.push('| ' + T[LANG].name + ' | ' + T[LANG].value + ' | ' + T[LANG].description + ' |');
      out.push('| --- | --- | --- |');
      for (const v of t.enumValues) {
        let val = v.value || '';
        if (typeof v.num === 'number') {
          const hex = '0x' + v.num.toString(16).toUpperCase();
          val = val + ' (' + (val === String(v.num) ? hex : String(v.num)) + ')';
        }
        out.push('| `' + mdCell(v.name) + '` | `' + mdCell(val) + '` | ' + mdCell(plain(v.summary)) + ' |');
      }
      out.push('');
    }
    return out.join('\n');
  }

  const members = (t.members || []).filter(function (m) { return m.name; });
  if (members.length) {
    out.push('## ' + T[LANG].summaryTitle);
    out.push('');
    out.push('| ' + T[LANG].member + ' | ' + T[LANG].type + ' | ' + T[LANG].description + ' |');
    out.push('| --- | --- | --- |');
    for (const m of members) {
      out.push('| `' + mdCell(m.name) + '` | ' + mdCell(labels[m.kind] || m.kind) + ' | ' +
        mdCell(truncate(m.summary, 110)) + ' |');
    }
    out.push('');
  }

  /* Métodos antes que propiedades: en los wrappers del juego las propiedades
     son acceso a campos (cientos en Ped/Car) y lo que se busca en la
     referencia suele ser la firma de un método. Así las firmas caen en la
     primera parte cuando el tipo se pagina. */
  const sections = LANG === 'en'
    ? [
      ['Constructors', 'constructor'],
      ['Methods', 'method'],
      ['Properties', 'property'],
      ['Fields', 'field'],
      ['Events', 'event'],
      ['Delegates', 'delegate']
    ]
    : [
      ['Constructores', 'constructor'],
      ['Métodos', 'method'],
      ['Propiedades', 'property'],
      ['Campos', 'field'],
      ['Eventos', 'event'],
      ['Delegados', 'delegate']
    ];
  for (const [title, kindId] of sections) {
    const list = members.filter(function (m) { return m.kind === kindId; });
    if (!list.length) continue;
    out.push('## ' + title);
    out.push('');
    for (const m of list) {
      out.push('### ' + m.name + ' (' + (labels[m.kind] || m.kind) + (m.isStatic ? ', static' : '') + ')');
      out.push('');
      if (m.sig) { out.push(mdCode('csharp', m.sig)); out.push(''); }
      if (m.summary) { out.push(plain(m.summary)); out.push(''); }
      if (m.returnsDoc) { out.push('**' + T[LANG].returns + ':** ' + plain(m.returnsDoc)); out.push(''); }
      if (m.params && m.params.length) {
        out.push('| ' + T[LANG].parameter + ' | ' + T[LANG].type + ' | ' + T[LANG].description + ' |');
        out.push('| --- | --- | --- |');
        for (const p of m.params) {
          const mods = p.mods && p.mods.length ? p.mods.join(' ') + ' ' : '';
          out.push('| `' + mdCell(p.name || '—') + '` | `' + mdCell(mods + p.type) + '` | ' + mdCell(plain(p.summary)) + ' |');
        }
        out.push('');
      }
      const extra = [];
      if (m.addr) extra.push(T[LANG].native + ' `' + m.addr + '`');
      if (m.offset) extra.push('offset `' + m.offset + '`');
      if (extra.length) { out.push(extra.join(' · ')); out.push(''); }
      if (m.note) { out.push('> ' + plain(m.note)); out.push(''); }
    }
  }

  /* Miembros heredados: enlace a la clase base en vez de repetirlos. */
  const inherited = [];
  let cur = t, guard = 0;
  while (guard++ < 12) {
    const bn2 = baseName(cur);
    const bt2 = bn2 && byName[bn2];
    if (!bt2) break;
    const list = (bt2.members || []).filter(function (m) { return m.name; });
    if (list.length) inherited.push(T[LANG].from + ' [' + bt2.name + '](' + BASE_LANG + 'api/' + bt2.id + '.md): ' +
      list.map(function (m) { return '`' + m.name + '`'; }).join(', '));
    cur = bt2;
  }
  if (inherited.length) {
    out.push('## ' + T[LANG].inherited);
    out.push('');
    for (const line of inherited) out.push('- ' + line);
    out.push('');
  }

  return out.join('\n');
}

/* ------------------------------------------------------------- salida md */

/* Ruta del Markdown de una página. Vive en la misma ruta que el HTML:
   /quickstart/ ↔ /quickstart.md, /api/CFont/ ↔ /api/CFont.md,
   /api/ ↔ /api/index.md y la portada ↔ /index.md. */
function mdPath(p, part) {
  const suffix = part ? '-' + (part + 1) : '';
  const prefix = LANG === 'en' ? 'en/' : '';
  if (!p || p.id === 'home') return prefix + 'index' + suffix + '.md';
  if (p.api) return prefix + (p.id === 'api-index' ? 'api/index' : 'api/' + p.id) + suffix + '.md';
  return prefix + p.id + suffix + '.md';
}

/* Ruta HTML de una página (con barra final, salvo la portada). */
function pagePath(p) {
  const prefix = LANG === 'en' ? 'en/' : '';
  if (!p || p.id === 'home') return prefix;
  if (p.api) return prefix + (p.id === 'api-index' ? 'api/' : 'api/' + p.id + '/');
  return prefix + p.id + '/';
}

/* Convierte un enlace interno de la web (`#/id`, `#/id@ancla`) en la URL
   absoluta de su Markdown. Los enlaces absolutos son los que un agente puede
   seguir sin conocer la ruta del fichero (check de portabilidad de AFDocs). */
function pageMdLinks(pageSet, apiSet) {
  return function (href) {
    if (!href) return null;
    const h = href.trim();
    if (/^https?:/i.test(h) || /^mailto:/i.test(h)) return h;
    if (h.charAt(0) !== '#') return h;

    const rest = h.slice(1).replace(/^\//, '');
    if (!rest) return BASE_LANG + 'index.md';

    const bits = rest.split('@');
    const id = bits[0];
    const anchor = bits[1];
    let target = null;
    let translated = true;
    if (id === 'home') target = 'index.md';
    else if (id === 'api-index') target = 'api/index.md';
    else if (apiSet.has(id)) target = 'api/' + id + '.md';
    else if (pageSet.has(id)) target = id + '.md';
    else {
      /* Una página aún sin traducir: el .md inglés no existe, pero el español
         sí. El enlace apunta al español en vez de desaparecer. */
      translated = false;
      target = (apiSet.size && /^C[A-Z]/.test(id) ? 'api/' + id + '.md' : id + '.md');
    }
    if (!target) return null;
    const base = translated ? BASE_LANG : BASE;
    return base + target + (anchor ? '#' + anchor.toLowerCase() : '');
  };
}

/* Cabecera de cada .md: dice dónde está el índice y la versión HTML. Es la
   directiva que buscan los agentes (`llms-txt-directive-md`). */
function mdDirective(p, htmlUrl) {
  const html = htmlUrl === undefined ? (p ? BASE + pagePath(p) : null) : htmlUrl;
  /* El primer enlace es un .md válido a propósito: algunos lectores muestrean
     el primer enlace de la página para comprobar que se puede seguir. */
  const line = '> [' + T[LANG].directiveIndex + '](' + BASE_LANG + 'index.md) · ' +
    '[' + T[LANG].directiveMap + '](' + BASE_LANG + 'llms.txt)' +
    (html ? ' · ' + T[LANG].directiveHtml + ': ' + html : '') + '\n\n';
  return line;
}

/* ---------------------------------------------------------- llms-full.txt */

function demoteHeadings(md) {
  const lines = md.split('\n');
  const out = [];
  let fence = null;
  for (const line of lines) {
    const m = line.match(/^(`{3,})/);
    if (m) {
      if (!fence) fence = m[1];
      else if (m[1] === fence) fence = null;
      out.push(line);
      continue;
    }
    if (!fence && /^#{1,5} /.test(line)) out.push('#' + line);
    else out.push(line);
  }
  return out.join('\n');
}

/* ------------------------------------------------------------------- main */

function run(lang) {
  LANG = lang;
  const prefix = lang === 'en' ? 'en/' : '';
  OUT_DIR = lang === 'en' ? path.join(WEB, 'en') : WEB;
  OUT_DOCS = path.join(OUT_DIR, 'docs');
  OUT_API = path.join(OUT_DIR, 'api');
  OUT_FULL = path.join(OUT_DIR, 'llms-full.txt');
  OUT_CORE = path.join(OUT_DIR, 'llms-core.txt');
  OUT_LLMS = path.join(OUT_DIR, 'llms.txt');
  BASE_LANG = BASE + prefix;

  const { pages, groups } = loadPages();
  const api = loadApi(lang);

  const pageSet = new Set(pages.map(function (p) { return p.id; }));
  const apiSet = new Set(api ? api.types.map(function (t) { return t.id; }) : []);
  const resolve = pageMdLinks(pageSet, apiSet);
  const mdAbs = makeConverter(resolve);
  /* llms-core.txt vive en la raíz del idioma: allí los enlaces relativos
     funcionan y ahorran ~40 caracteres por enlace, que es lo que le permite
     caber. */
  const mdCore = makeConverter(function (href) {
    const abs = resolve(href);
    if (!abs) return null;
    if (/^https?:/i.test(abs) || /^mailto:/i.test(abs)) return abs;
    return abs.slice(BASE_LANG.length);
  });

  /* 1. Páginas de contenido → <id>.md en la raíz (home → index.md) */
  if (lang === 'es') removeLegacy();
  clearRootMarkdown(OUT_DIR);
  clearMarkdown(OUT_API);
  const rendered = [];
  for (const p of pages) {
    let body = mdAbs.convert(p.body || '');
    if (!/^# /m.test(body)) body = '# ' + p.title + '\n\n' + body;
    let coreBody = mdCore.convert(p.body || '');
    if (!/^# /m.test(coreBody)) coreBody = '# ' + p.title + '\n\n' + coreBody;
    const fullBody = body;

    const chunks = splitMarkdown(body, FETCH_BUDGET - 500);
    const parts = [];
    for (let i = 0; i < chunks.length; i++) {
      const file = mdPath(p, i);
      let text = chunks[i];
      if (chunks.length > 1 && i === 0) {
        text += '\n\n_(' + T[LANG].continues + ' `' + mdPath(p, 1) + '`.)_';
      } else if (i > 0) {
        text = '_(' + T[LANG].part + ' ' + (i + 1) + ' ' + T[LANG].of + ' ' + chunks.length +
          ' ' + T[LANG].of + ' «' + p.title + '». ' + T[LANG].starts + ' `' + mdPath(p, 0) + '`.)_\n\n' + text;
      }
      text = mdDirective(p) + text;
      if (sizeOf(text) > FETCH_BUDGET) {
        console.warn('  aviso: ' + file + ' pasa del presupuesto (' + bytes(sizeOf(text)) + ')');
      }
      write(path.join(WEB, file), text);
      parts.push({ file: file, size: sizeOf(text) });
    }
    rendered.push({ page: p, md: body, full: fullBody, core: coreBody, parts: parts });
  }

  /* 2. Referencia API → api/<Tipo>.md + api/index.md */
  let apiBytes = 0;
  let apiIndexText = '';
  const apiSplit = [];
  if (api) {
    const byName = {};
    for (const t of api.types) byName[t.name] = t;
    for (const t of api.types) {
      const md = renderApiType(t, byName);
      const chunks = splitMarkdown(md, FETCH_BUDGET - 500);
      for (let i = 0; i < chunks.length; i++) {
        const file = t.id + (i === 0 ? '' : '-' + (i + 1)) + '.md';
        let text = chunks[i];
        if (chunks.length > 1 && i === 0) {
          text += '\n\n_(' + T[LANG].continues + ' ' + BASE_LANG + 'api/' + t.id + '-2.md.)_';
        } else if (i > 0) {
          text = '_(' + T[LANG].part + ' ' + (i + 1) + ' ' + T[LANG].of + ' ' + chunks.length +
            ' ' + T[LANG].of + ' `' + t.name + '`. ' + T[LANG].starts + ' ' +
            BASE_LANG + 'api/' + t.id + '.md.)_\n\n' + text;
        }
        text = mdDirective({ id: t.id, api: true }) + text;
        write(path.join(OUT_API, file), text);
        apiBytes += sizeOf(text);
      }
      if (chunks.length > 1) apiSplit.push({ id: t.id, parts: chunks.length });
    }

    const byNs = {};
    for (const t of api.types) (byNs[t.ns] = byNs[t.ns] || []).push(t);
    /* Solo nombres: con los resúmenes el índice pasaba de 59 KB y ningún lector
       de URL lo entrega entero. El resumen y los miembros están en
       api/<Tipo>.md. */
    const idx = [];
    idx.push('# ' + T[LANG].apiIndexTitle);
    idx.push('');
    idx.push('> ' + T[LANG].apiIndexLead(api.types.length));
    idx.push('');
    for (const ns of Object.keys(byNs).sort()) {
      idx.push('## ' + ns + ' (' + byNs[ns].length + ')');
      idx.push('');
      const list = byNs[ns].slice().sort(function (a, b) { return a.name.localeCompare(b.name); });
      idx.push(list.map(function (t) { return t.name; }).join(' · '));
      idx.push('');
    }
    const idxText = idx.join('\n');
    if (sizeOf(idxText) > FETCH_BUDGET) {
      console.warn('  aviso: api/index.md pasa del presupuesto (' + bytes(sizeOf(idxText)) + ')');
    }
    write(path.join(OUT_API, 'index.md'), mdDirective({ id: 'api-index', api: true }) + idxText);
    apiIndexText = idxText;
  }

  /* 3. Guías internas del repo → docs/<fichero>.md */
  const docsDir = path.join(ROOT, 'docs', lang === 'en' ? 'en' : '');
  clearMarkdown(OUT_DOCS);
  const docsFiles = fs.existsSync(docsDir)
    ? fs.readdirSync(docsDir).filter(function (f) { return /\.md$/i.test(f); }).sort()
    : [];
  const docsIndex = [];
  for (const f of docsFiles) {
    let text = read(path.join(docsDir, f));
    /* Los enlaces que salen de docs/ (PLAN.md, TASKS.md, AGENTS.md) apuntan al
       repositorio. Los .md que sí se copian se enlazan en el espejo. */
    text = text.replace(/\]\(\.\.\/([A-Za-z0-9_.\-]+)\)/g, '](' + REPO_BLOB + '$1)');
    text = text.replace(/\]\(([A-Za-z0-9_.\-]+\.md)\)/g, '](' + BASE_LANG + 'docs/$1)');
    /* Los enlaces a ficheros que no se copian (coverage.json, imágenes) se
       apuntan al repositorio, igual que los que salen de docs/. */
    text = text.replace(
      /\]\(([A-Za-z0-9_.\-]+\.(?:json|png|svg|jpe?g|gif|yml|yaml|ps1|txt))\)/g,
      '](' + REPO_BLOB + 'docs/$1)');
    const base = f.replace(/\.md$/i, '');
    const chunks = splitMarkdown(text, FETCH_BUDGET - 500);
    const parts = [];
    for (let i = 0; i < chunks.length; i++) {
      const file = base + (i === 0 ? '' : '-' + (i + 1)) + '.md';
      let part = chunks[i];
      if (chunks.length > 1 && i === 0) {
        part += '\n\n_(' + T[LANG].docContinues + ' ' + BASE_LANG + 'docs/' + base + '-2.md.)_';
      } else if (i > 0) {
        part = '_(' + T[LANG].part + ' ' + (i + 1) + ' ' + T[LANG].of + ' ' + chunks.length +
          ' ' + T[LANG].of + ' `docs/' + f + '`. ' + T[LANG].starts + ' ' +
          BASE_LANG + 'docs/' + base + '.md.)_\n\n' + part;
      }
      part = mdDirective(null, null) + part;
      write(path.join(OUT_DOCS, file), part);
      parts.push({ file: file, size: sizeOf(part) });
    }
    const titleMatch = text.match(/^#\s+(.+)$/m);
    const title = (titleMatch ? titleMatch[1].trim() : base).replace(/[`*_]/g, '');
    docsIndex.push({ file: f, title: title, parts: parts });
  }

  /* 4. llms-full.txt: toda la guía en un fichero */
  const fill = function (s) { return String(s).replace(/\{base\}/g, BASE_LANG); };
  const full = [];
  full.push(T[LANG].fullTitle);
  full.push('');
  full.push(T[LANG].fullIntro);
  full.push('');
  full.push(fill(T[LANG].fullNote));
  full.push('');
  full.push('## ' + (LANG === 'en' ? 'Contents' : 'Contenido'));
  full.push('');
  for (const r of rendered) full.push('- ' + r.page.title);
  full.push('');
  for (const r of rendered) {
    full.push('---');
    full.push('');
    full.push(demoteHeadings(r.full));
    full.push('');
  }
  const fullText = full.join('\n');
  write(OUT_FULL, fullText);

  /* 4b. llms-core.txt: lo esencial en una sola lectura.
     Un chatbot con contexto de URL no puede pedir un segundo fichero, así que
     este es el único que tiene que leer para responder lo habitual. */
  const coreById = {};
  for (const r of rendered) coreById[r.page.id] = r;
  const core = [];
  core.push(T[LANG].coreTitle);
  core.push('');
  core.push(T[LANG].coreIntro);
  core.push('');
  core.push(T[LANG].coreNote);
  core.push('');
  core.push(T[LANG].coreSanny);
  core.push('');

  core.push(fill(T[LANG].coreMap));
  core.push('');
  core.push(T[LANG].coreUrls);
  core.push('');
  core.push(fill(T[LANG].coreHtml));
  core.push('');

  /* Esqueleto mínimo, después de la guía de lectura y antes del contenido.
     Va aquí porque un chat que solo lee este fichero acaba inventándose el
     arranque del plugin (`GameEvents.GameTicking`, `Script.Start`), que es
     justo lo que no existe: el loader descubre `VCPlugin`/`Script`. */
  core.push(T[LANG].coreSkeletonTitle);
  core.push('');
  core.push(T[LANG].coreSkeletonIntro);
  core.push('');
  core.push('```csharp');
  for (const line of SKELETON[LANG]) core.push(line);
  core.push('```');
  core.push('');
  core.push(T[LANG].coreWaits);
  core.push('');
  core.push(T[LANG].coreModels);
  core.push('');

  for (const id of CORE_PAGES) {
    const r = coreById[id];
    if (!r) { console.warn('  aviso: llms-core.txt: no existe la página "' + id + '"'); continue; }
    const md = demoteHeadings(r.core);
    if (sizeOf(core.join('\n')) + sizeOf(md) > CORE_BUDGET) {
      console.warn('  aviso: llms-core.txt: "' + id + '" no cabe en el presupuesto y se omite');
      continue;
    }
    core.push(md);
    core.push('');
  }
  const coreText = core.join('\n');
  write(OUT_CORE, coreText);

  /* 5. llms.txt: índice corto con enlaces absolutos */
  const llms = [];
  llms.push(T[LANG].llmsTitle);
  llms.push('');
  llms.push(T[LANG].llmsIntro);
  llms.push('');
  llms.push(T[LANG].llmsHowTitle);
  llms.push('');
  llms.push(T[LANG].llmsHowText);
  llms.push('');
  for (const line of T[LANG].llmsTable) llms.push(line);
  llms.push(T[LANG].llmsCoreRow.replace('{size}', bytes(sizeOf(coreText))));
  llms.push(T[LANG].llmsPasteRow);
  llms.push(T[LANG].llmsPageRow);
  llms.push(T[LANG].llmsApiRow);
  llms.push(T[LANG].llmsApiIndexRow.replace('{size}', bytes(sizeOf(apiIndexText))));
  llms.push(T[LANG].llmsDocsRow);
  llms.push(T[LANG].llmsFullRow.replace('{size}', bytes(sizeOf(fullText))));
  llms.push('');
  llms.push(T[LANG].llmsHash);
  llms.push('');
  llms.push(fill(T[LANG].llmsMarkdown));
  llms.push('');

  for (const g of groups) {
    const list = rendered.filter(function (r) { return r.page.group === g.id; });
    if (!list.length) continue;
    llms.push('## ' + g.title);
    llms.push('');
    for (const r of list) {
      const summary = r.page.summary ? ' — ' + String(r.page.summary).replace(/\s+/g, ' ').trim() : '';
      const size = r.parts.reduce(function (a, p) { return a + p.size; }, 0);
      const more = r.parts.length > 1
        ? ' (' + r.parts.length + ' partes: ' +
          r.parts.map(function (p) { return '`' + p.file.replace(/\.md$/, '') + '`'; }).join(', ') + ')'
        : '';
      llms.push('- [' + r.page.title + '](' + BASE + mdPath(r.page, 0) + ') · ' + bytes(size) + more + summary);
    }
    llms.push('');
  }

  llms.push(T[LANG].llmsApiTitle);
  llms.push('');
  if (api) {
    llms.push(T[LANG].llmsApiCount(api.types.length));
    llms.push(T[LANG].llmsApiJson('4,2 MB'));
    llms.push('');
    llms.push(T[LANG].llmsApiCommon + ['CFont', 'CVehicle', 'CPed', 'CWorld', 'Scripting',
      'GameEvents', 'Memory', 'CStreaming', 'CRadar', 'CTheScripts']
      .filter(function (n) { return apiSet.has(n); })
      .map(function (n) { return '[' + n + '](' + BASE_LANG + 'api/' + n + '.md)'; }).join(', ') + '.');
    if (apiSplit.length) {
      const big = apiSplit.slice().sort(function (a, b) { return b.parts - a.parts; }).slice(0, 5);
      llms.push('');
      llms.push(T[LANG].llmsApiSplit(apiSplit.length,
        big.map(function (x) { return '`' + x.id + '`'; }).join(', ')));
    }
    llms.push('');
    llms.push(T[LANG].llmsAllTypes);
    llms.push('');
    const allTypes = api.types.slice().sort(function (a, b) {
      return a.name.localeCompare(b.name) || String(a.id).localeCompare(String(b.id));
    });
    for (const t of allTypes) {
      llms.push('- [' + t.name + '](' + BASE_LANG + 'api/' + t.id + '.md)');
    }
  } else {
    llms.push(T[LANG].llmsNotGenerated);
  }
  llms.push('');

  llms.push(T[LANG].llmsInternalTitle);
  llms.push('');
  llms.push(T[LANG].llmsInternalText);
  llms.push('');
  for (const d of docsIndex) {
    const size = d.parts.reduce(function (a, p) { return a + p.size; }, 0);
    const more = d.parts.length > 1
      ? ' (' + d.parts.length + ' ' + (LANG === 'en' ? 'parts' : 'partes') + ': `' + d.parts[0].file.replace(/\.md$/, '') + '`…`' +
        d.parts[d.parts.length - 1].file.replace(/\.md$/, '') + '`)'
      : '';
    llms.push('- [' + d.title + '](' + BASE_LANG + 'docs/' + d.file + ') · ' + bytes(size) + more);
  }
  llms.push('');

  llms.push(T[LANG].llmsOptional);
  llms.push('');
  llms.push(T[LANG].llmsRepo);
  llms.push(T[LANG].llmsWeb.replace('{base}', BASE));
  llms.push('');
  const llmsText = llms.join('\n');
  if (sizeOf(llmsText) > LLMS_BUDGET) {
    console.warn('  aviso: llms.txt pasa del presupuesto (' + bytes(sizeOf(llmsText)) + ')');
  }
  write(OUT_LLMS, llmsText);

  /* Resumen */
  const sizes = [
    ['llms.txt', Buffer.byteLength(llmsText, 'utf8')],
    ['llms-core.txt', sizeOf(coreText)],
    ['llms-full.txt', Buffer.byteLength(fullText, 'utf8')],
    [T[LANG].consolePages + ' <id>.md', rendered.reduce(function (a, r) { return a + Buffer.byteLength(r.md, 'utf8'); }, 0)],
    [T[LANG].consoleApiDir, apiBytes],
    [T[LANG].consoleDocsDir, docsIndex.reduce(function (a, d) {
      return a + d.parts.reduce(function (x, p) { return x + p.size; }, 0);
    }, 0)]
  ];
  console.log(T[LANG].consoleTitle + ' [' + LANG + ']');
  console.log('  base      ' + BASE_LANG);
  console.log('  ' + T[LANG].consolePages + '   ' + rendered.length + ' ' + T[LANG].consoleOfContent);
  console.log('  ' + T[LANG].consoleApi + '       ' + (api ? api.types.length + ' ' + T[LANG].consoleTypes : T[LANG].consoleOmitted));
  console.log('  ' + T[LANG].consoleDocs + '      ' + docsIndex.length + ' ' + T[LANG].consoleGuides);
  for (const [name, size] of sizes) console.log('  ' + name.padEnd(22) + bytes(size));
}

function main() {
  run('es');
  run('en');
}

if (require.main === module) main();

module.exports = {
  main: main,
  loadPages: loadPages,
  loadApi: loadApi,
  makeConverter: makeConverter,
  renderApiType: renderApiType,
  splitMarkdown: splitMarkdown,
  contentFiles: contentFiles,
  write: write,
  bytes: bytes,
  sizeOf: sizeOf,
  mdPath: mdPath,
  pagePath: pagePath,
  BASE: BASE,
  FETCH_BUDGET: FETCH_BUDGET,
  CORE_BUDGET: CORE_BUDGET
};
