#!/usr/bin/env node
/* Une las partes traducidas de docs/web/i18n/parts/api-*.json en
   docs/web/i18n/api.en.json. Falla si hay una clave duplicada con textos
   distintos. Las claves sin traducir se omiten (quedan en español y con la
   etiqueta ES en la web).

   Uso: node docs/web/tools/merge-api-i18n.js
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const PARTS = path.join(WEB, 'i18n', 'parts');
const OUT = path.join(WEB, 'i18n', 'api.en.json');

if (!fs.existsSync(PARTS)) {
  console.error('No existe ' + PARTS + '; ejecuta split-api-i18n.js primero.');
  process.exit(1);
}

const files = fs.readdirSync(PARTS).filter(function (f) { return /^api-\d+\.en\.json$/.test(f); }).sort();
const out = { types: {}, members: {} };

function merge(kind, key, value, file) {
  if (value == null) return;
  if (Object.prototype.hasOwnProperty.call(out[kind], key)) {
    if (JSON.stringify(out[kind][key]) !== JSON.stringify(value)) {
      throw new Error('Clave duplicada con textos distintos: ' + kind + ' ' + key + ' (' + file + ')');
    }
    return;
  }
  out[kind][key] = value;
}

for (const file of files) {
  const part = JSON.parse(fs.readFileSync(path.join(PARTS, file), 'utf8').replace(/^\uFEFF/, ''));
  for (const id of Object.keys(part.types || {})) {
    const t = part.types[id];
    if (t && typeof t.summary === 'string' && t.summary.trim()) {
      merge('types', id, {
        summary: t.summary,
        remarks: t.remarks || ''
      }, file);
    }
  }
  for (const key of Object.keys(part.members || {})) {
    const m = part.members[key];
    if (m && typeof m.summary === 'string' && m.summary.trim()) {
      merge('members', key, {
        summary: m.summary,
        returns: m.returns || '',
        value: m.value || '',
        note: m.note || '',
        params: m.params || {}
      }, file);
    }
  }
}

fs.writeFileSync(OUT, JSON.stringify(out, null, 1), 'utf8');
console.log('Escrito ' + path.relative(process.cwd(), OUT) + ': ' +
  Object.keys(out.types).length + ' tipos, ' + Object.keys(out.members).length + ' miembros');
