#!/usr/bin/env node
/* =====================================================================
   GTABridge — comprueba la cobertura de la traducción al inglés.

   Comprueba:
     1. Cada página de content/*.js tiene su gemela en content/en/*.js.
     2. La página inglesa conserva los anclas (id="...") de la española,
        para que los enlaces #/id@ancla sigan funcionando.
     3. Los enlaces internos #/id apuntan a una página conocida.
     4. Cobertura de la referencia API (api.en.json → translation).
     5. Cada docs/*.md tiene su copia en docs/en/*.md.

   Uso:
     node docs/web/tools/check-i18n.js
     node docs/web/tools/check-i18n.js --strict   (falla si falta algo)

   Sin --strict solo avisa: así la CI puede pasar mientras la traducción
   avanza. La meta de la fase C es que --strict pase sin avisos.
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');
const vm = require('vm');
const content = require('./content');

const WEB = path.resolve(__dirname, '..');
const ROOT = path.resolve(WEB, '..', '..');
const SHELL = path.join(WEB, 'tools', 'shell.html');
const STRICT = process.argv.indexOf('--strict') >= 0;

function read(file) {
  return fs.readFileSync(file, 'utf8');
}

function loadRegistry(lang) {
  global.GTABridgeDocs = undefined;
  global.Docs = undefined;
  global.GTABRIDGE_LANG = lang;
  global.GTABRIDGE_STATIC = '';
  global.GTABRIDGE_BASE = '';
  global.window = global;
  global.document = {
    createElement: function () {
      return {
        _html: '',
        set innerHTML(v) { this._html = v; this._text = String(v).replace(/<[^>]*>/g, ' '); },
        get textContent() { return this._text || ''; }
      };
    }
  };

  const files = content.contentFiles(read(SHELL), lang);
  const run = function (relative) {
    const file = path.join(WEB, relative);
    if (!fs.existsSync(file)) return;
    vm.runInThisContext(read(file), { filename: file });
  };
  run('assets/js/core.js');
  const data = path.join(WEB, 'content', lang === 'en' ? 'api-data.en.js' : 'api-data.js');
  if (fs.existsSync(data)) {
    run('content/' + (lang === 'en' ? 'api-data.en.js' : 'api-data.js'));
    run('assets/js/api.js');
  }
  for (const f of files) run(f);
  return global.GTABridgeDocs;
}

function anchorsOf(html) {
  const out = new Set();
  const re = /\sid="([^"]+)"/g;
  let m;
  while ((m = re.exec(html))) out.add(m[1]);
  return out;
}

function internalLinks(html) {
  const out = new Set();
  const re = /href="#\/([^"@]+)/g;
  let m;
  while ((m = re.exec(html))) out.add(m[1]);
  return out;
}

function main() {
  const problems = [];
  const warnings = [];
  const status = { pages: {}, api: {}, docs: {}, generatedAt: new Date().toISOString() };

  const es = loadRegistry('es');
  const en = loadRegistry('en');
  const esById = {};
  for (const p of es.pages) esById[p.id] = p;
  const enById = {};
  for (const p of en.pages) enById[p.id] = p;

  const contentPages = es.pages.filter(function (p) { return !p.api; });
  const translatedPages = en.pages.filter(function (p) { return !p.api; });
  status.pages = {
    total: contentPages.length,
    translated: translatedPages.length,
    missing: contentPages.filter(function (p) { return !enById[p.id]; }).map(function (p) { return p.id; })
  };

  for (const p of contentPages) {
    const t = enById[p.id];
    if (!t) { warnings.push('página sin traducir: ' + p.id); continue; }

    const sourceAnchors = anchorsOf(p.body || '');
    const targetAnchors = anchorsOf(t.body || '');
    if (p.group !== t.group) {
      problems.push('página en/' + p.id + ': group "' + t.group + '" != "' + p.group + '"');
    }
    if (p.order !== t.order) {
      problems.push('página en/' + p.id + ': order ' + t.order + ' != ' + p.order);
    }
    for (const a of sourceAnchors) {
      if (!targetAnchors.has(a)) {
        warnings.push('página ' + p.id + ': falta el ancla id="' + a + '"');
      }
    }
    for (const id of internalLinks(p.body || '')) {
      if (!esById[id]) problems.push('página ' + p.id + ': enlace roto a #/' + id);
    }
    for (const id of internalLinks(t.body || '')) {
      if (!enById[id] && !esById[id]) problems.push('página en/' + p.id + ': enlace roto a #/' + id);
    }
    if (!t.title || !t.summary || !t.body) {
      problems.push('página en/' + p.id + ': title, summary o body vacío');
    }
  }

  /* Referencia API */
  const apiEnFile = path.join(WEB, 'api.en.json');
  if (fs.existsSync(apiEnFile)) {
    const apiEn = JSON.parse(read(apiEnFile));
    status.api = apiEn.translation || {};
    const mt = (apiEn.translation && apiEn.translation.types) || {};
    const mm = (apiEn.translation && apiEn.translation.members) || {};
    const mp = (apiEn.translation && apiEn.translation.params) || {};
    const mr = (apiEn.translation && apiEn.translation.returns) || {};
    if (mt.missing) warnings.push('API: ' + mt.missing + ' tipos sin traducir (' + mt.translated + ' hechos)');
    if (mm.missing) warnings.push('API: ' + mm.missing + ' miembros sin traducir (' + mm.translated + ' hechos)');
    if (mp.missing) warnings.push('API: ' + mp.missing + ' parámetros sin traducir (' + mp.translated + ' hechos)');
    if (mr.missing) warnings.push('API: ' + mr.missing + ' retornos sin traducir (' + mr.translated + ' hechos)');
    if (STRICT && (mt.missing || mm.missing || mp.missing || mr.missing)) problems.push('API: quedan textos sin traducir');
  } else {
    problems.push('falta docs/web/api.en.json (ejecuta gen-api.js)');
  }

  /* Guías internas */
  const esDocs = fs.readdirSync(path.join(ROOT, 'docs'))
    .filter(function (f) { return /\.md$/i.test(f); }).sort();
  const enDocsDir = path.join(ROOT, 'docs', 'en');
  const enDocs = fs.existsSync(enDocsDir)
    ? fs.readdirSync(enDocsDir).filter(function (f) { return /\.md$/i.test(f); }).sort()
    : [];
  status.docs = {
    total: esDocs.length,
    translated: enDocs.length,
    missing: esDocs.filter(function (f) { return enDocs.indexOf(f) < 0; })
  };
  if (status.docs.missing.length) {
    warnings.push('docs/: ' + status.docs.missing.length + ' guías sin traducir');
  }
  if (STRICT && status.docs.missing.length) problems.push('docs/: quedan guías sin traducir');

  fs.writeFileSync(path.join(WEB, 'i18n', 'status.json'), JSON.stringify(status, null, 1), 'utf8');

  console.log('GTABridge — estado de la traducción');
  console.log('  páginas   ' + status.pages.translated + '/' + status.pages.total +
    (status.pages.missing.length ? ' (faltan: ' + status.pages.missing.join(', ') + ')' : ''));
  const mt = status.api.types || {}, mm = status.api.members || {}, mp = status.api.params || {}, mr = status.api.returns || {};
  console.log('  API       tipos ' + (mt.translated || 0) + '/' + ((mt.translated || 0) + (mt.hand || 0)) +
    ' · miembros ' + (mm.translated || 0) + '/' + ((mm.translated || 0) + (mm.hand || 0)) +
    ' · parámetros ' + ((mp.translated || 0) + (mp.auto || 0)) + '/' + (mp.total || 0) +
    ' · retornos ' + (mr.translated || 0) + '/' + (mr.total || 0) +
    ' · auto ' + (mt.auto || 0) + '/' + (mm.auto || 0));
  console.log('  docs      ' + status.docs.translated + '/' + status.docs.total);

  for (const w of warnings) console.warn('  aviso: ' + w);
  for (const p of problems) console.error('  ERROR: ' + p);
  if (problems.length) process.exit(1);
  if (STRICT && warnings.length) process.exit(1);
}

main();
