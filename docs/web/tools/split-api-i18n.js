#!/usr/bin/env node
/* Divide docs/web/i18n/api.en.template.json en partes para traducir en
   paralelo. Cada parte conserva las claves (id|firma) y los textos fuente;
   el traductor rellena summary/returns/params.

   Uso:
     node docs/web/tools/split-api-i18n.js 6
   Escribe docs/web/i18n/parts/api-01.json … api-06.json.
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const TEMPLATE = path.join(WEB, 'i18n', 'api.en.template.json');
const PARTS = path.join(WEB, 'i18n', 'parts');

const count = Math.max(1, parseInt(process.argv[2] || '6', 10));
const template = JSON.parse(fs.readFileSync(TEMPLATE, 'utf8').replace(/^\uFEFF/, ''));

const typeIds = Object.keys(template.types || {}).sort();
const buckets = [];
for (let i = 0; i < count; i++) buckets.push({ types: {}, members: {}, size: 0 });

/* Los resúmenes de tipo se reparten a partes iguales. Los miembros se reparten
   uno a uno por carga: GxtKey solo tiene 2.400 miembros y no se puede meter
   entero en una parte. El merge no exige que un miembro viva junto a su tipo. */
typeIds.forEach(function (id, i) {
  buckets[i % count].types[id] = template.types[id];
});

for (const key of Object.keys(template.members || {})) {
  let best = 0;
  for (let i = 1; i < count; i++) {
    if (buckets[i].size < buckets[best].size) best = i;
  }
  buckets[best].members[key] = template.members[key];
  buckets[best].size++;
}

fs.mkdirSync(PARTS, { recursive: true });
for (let i = 0; i < count; i++) {
  const file = path.join(PARTS, 'api-' + String(i + 1).padStart(2, '0') + '.json');
  fs.writeFileSync(file, JSON.stringify({
    _note: 'Traduce summary/returns/params. No cambies las claves. Quita _source al terminar.',
    types: buckets[i].types,
    members: buckets[i].members
  }, null, 1), 'utf8');
  console.log(file + '  ' + Object.keys(buckets[i].types).length + ' tipos, ' +
    Object.keys(buckets[i].members).length + ' miembros');
}
