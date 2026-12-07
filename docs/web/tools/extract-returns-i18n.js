#!/usr/bin/env node
/* Extrae los textos de retorno/valor que aún están en español. Escribe un
   diccionario único (texto español → "") para traducir de una vez.

   Uso: node docs/web/tools/extract-returns-i18n.js
   Salida: docs/web/i18n/returns.todo.json
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const es = JSON.parse(fs.readFileSync(path.join(WEB, 'api.json'), 'utf8'));
const enFile = path.join(WEB, 'api.en.json');
const en = fs.existsSync(enFile) ? JSON.parse(fs.readFileSync(enFile, 'utf8')) : { types: [] };
const returnsFile = path.join(WEB, 'i18n', 'api.en.returns.json');
const known = fs.existsSync(returnsFile)
  ? JSON.parse(fs.readFileSync(returnsFile, 'utf8').replace(/^\uFEFF/, ''))
  : {};

const enByKey = {};
for (const t of en.types) {
  for (const m of t.members || []) {
    enByKey[t.id + '|' + String(m.sig || m.kind + ' ' + m.name).replace(/\s+/g, ' ').trim()] = m;
  }
}

const unique = new Map();
for (const t of es.types) {
  for (const m of t.members || []) {
    const key = t.id + '|' + String(m.sig || m.kind + ' ' + m.name).replace(/\s+/g, ' ').trim();
    const em = enByKey[key];
    for (const [field, text] of [['returnsDoc', m.returnsDoc], ['valueDoc', m.valueDoc]]) {
      if (!text) continue;
      const current = em && em[field];
      if (current && current !== text) continue;
      if (known[text]) continue;
      unique.set(text, (unique.get(text) || 0) + 1);
    }
  }
}

const out = {};
for (const text of Array.from(unique.keys()).sort()) out[text] = '';
const file = path.join(WEB, 'i18n', 'returns.todo.json');
fs.writeFileSync(file, JSON.stringify(out, null, 1), 'utf8');
console.log('Escrito ' + path.relative(process.cwd(), file) + ': ' + Object.keys(out).length +
  ' textos únicos (' + Array.from(unique.values()).reduce(function (a, b) { return a + b; }, 0) + ' usos)');
