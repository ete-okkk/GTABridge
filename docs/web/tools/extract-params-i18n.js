#!/usr/bin/env node
/* Extrae los textos de parámetros que aún están en español y no tienen
   traducción propia en api.en.json. Escribe un diccionario único
   (texto español → "") para traducir de una vez.

   Uso: node docs/web/tools/extract-params-i18n.js
   Salida: docs/web/i18n/params.todo.json
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const es = JSON.parse(fs.readFileSync(path.join(WEB, 'api.json'), 'utf8'));
const enFile = path.join(WEB, 'api.en.json');
const en = fs.existsSync(enFile) ? JSON.parse(fs.readFileSync(enFile, 'utf8')) : { types: [] };
const paramsFile = path.join(WEB, 'i18n', 'api.en.params.json');
const known = fs.existsSync(paramsFile)
  ? JSON.parse(fs.readFileSync(paramsFile, 'utf8').replace(/^\uFEFF/, ''))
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
    if (!m.params) continue;
    const key = t.id + '|' + String(m.sig || m.kind + ' ' + m.name).replace(/\s+/g, ' ').trim();
    const em = enByKey[key];
    for (const p of m.params) {
      if (!p.summary) continue;
      const ep = em && em.params && em.params.find(function (x) { return x.name === p.name; });
      const already = ep && ep.summary && ep.summary !== p.summary;
      if (already) continue;
      if (known[p.summary]) continue;
      unique.set(p.summary, (unique.get(p.summary) || 0) + 1);
    }
  }
}

const out = {};
for (const text of Array.from(unique.keys()).sort()) out[text] = '';
const file = path.join(WEB, 'i18n', 'params.todo.json');
fs.writeFileSync(file, JSON.stringify(out, null, 1), 'utf8');
console.log('Escrito ' + path.relative(process.cwd(), file) + ': ' + Object.keys(out).length +
  ' textos únicos (' + Array.from(unique.values()).reduce(function (a, b) { return a + b; }, 0) + ' usos)');
