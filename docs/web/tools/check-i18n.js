#!/usr/bin/env node
/* =====================================================================
   GTABridge — checks the coverage of the English translation.

   It checks:
     1. Every page in content/*.js has its twin in content/en/*.js.
     2. The English page keeps the anchors (id="...") of the Spanish one,
        so that the #/id@anchor links keep working.
     3. Internal links #/id point to a known page.
     4. Coverage of the API reference (api.en.json → translation).
     5. Every docs/*.md has its copy in docs/en/*.md.

   Usage:
     node docs/web/tools/check-i18n.js
     node docs/web/tools/check-i18n.js --strict   (fails if anything is missing)

   Without --strict it only warns, so CI can pass while the translation
   advances. The goal is that --strict passes without warnings.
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
    if (!t) { warnings.push('untranslated page: ' + p.id); continue; }

    const sourceAnchors = anchorsOf(p.body || '');
    const targetAnchors = anchorsOf(t.body || '');
    if (p.group !== t.group) {
      problems.push('en/' + p.id + ': group "' + t.group + '" != "' + p.group + '"');
    }
    if (p.order !== t.order) {
      problems.push('en/' + p.id + ': order ' + t.order + ' != ' + p.order);
    }
    for (const a of sourceAnchors) {
      if (!targetAnchors.has(a)) {
        warnings.push('page ' + p.id + ': missing anchor id="' + a + '"');
      }
    }
    for (const id of internalLinks(p.body || '')) {
      if (!esById[id]) problems.push('page ' + p.id + ': broken link to #/' + id);
    }
    for (const id of internalLinks(t.body || '')) {
      if (!enById[id] && !esById[id]) problems.push('en/' + p.id + ': broken link to #/' + id);
    }
    if (!t.title || !t.summary || !t.body) {
      problems.push('en/' + p.id + ': empty title, summary or body');
    }
  }

  /* API reference */
  const apiEnFile = path.join(WEB, 'api.en.json');
  if (fs.existsSync(apiEnFile)) {
    const apiEn = JSON.parse(read(apiEnFile));
    status.api = apiEn.translation || {};
    const mt = (apiEn.translation && apiEn.translation.types) || {};
    const mm = (apiEn.translation && apiEn.translation.members) || {};
    const mp = (apiEn.translation && apiEn.translation.params) || {};
    const mr = (apiEn.translation && apiEn.translation.returns) || {};
    if (mt.missing) warnings.push('API: ' + mt.missing + ' untranslated types (' + mt.translated + ' done)');
    if (mm.missing) warnings.push('API: ' + mm.missing + ' untranslated members (' + mm.translated + ' done)');
    if (mp.missing) warnings.push('API: ' + mp.missing + ' untranslated parameters (' + mp.translated + ' done)');
    if (mr.missing) warnings.push('API: ' + mr.missing + ' untranslated returns (' + mr.translated + ' done)');
    if (STRICT && (mt.missing || mm.missing || mp.missing || mr.missing)) problems.push('API: untranslated text left');
  } else {
    problems.push('missing docs/web/api.en.json (run gen-api.js)');
  }

  /* Internal guides */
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
    warnings.push('docs/: ' + status.docs.missing.length + ' untranslated guides');
  }
  if (STRICT && status.docs.missing.length) problems.push('docs/: untranslated guides left');

  fs.writeFileSync(path.join(WEB, 'i18n', 'status.json'), JSON.stringify(status, null, 1), 'utf8');

  console.log('GTABridge — translation status');
  console.log('  pages     ' + status.pages.translated + '/' + status.pages.total +
    (status.pages.missing.length ? ' (missing: ' + status.pages.missing.join(', ') + ')' : ''));
  const mt = status.api.types || {}, mm = status.api.members || {}, mp = status.api.params || {}, mr = status.api.returns || {};
  console.log('  API       types ' + (mt.translated || 0) + '/' + ((mt.translated || 0) + (mt.hand || 0)) +
    ' · members ' + (mm.translated || 0) + '/' + ((mm.translated || 0) + (mm.hand || 0)) +
    ' · params ' + ((mp.translated || 0) + (mp.auto || 0)) + '/' + (mp.total || 0) +
    ' · returns ' + (mr.translated || 0) + '/' + (mr.total || 0) +
    ' · auto ' + (mt.auto || 0) + '/' + (mm.auto || 0));
  console.log('  docs      ' + status.docs.translated + '/' + status.docs.total);

  for (const w of warnings) console.warn('  warning: ' + w);
  for (const p of problems) console.error('  ERROR: ' + p);
  if (problems.length) process.exit(1);
  if (STRICT && warnings.length) process.exit(1);
}

main();
