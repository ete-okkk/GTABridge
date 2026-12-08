#!/usr/bin/env node
/* =====================================================================
   GTABridge — generates the static site from the same sources.

   The site used to be an SPA with hash routes: a crawler or a URL reader
   got the empty shell. This script reuses the page registry
   (content/*.js + api.js + api.json) and writes, for each page:

     <id>/index.html      full HTML with the content and the navigation
     <id>.md              the same content in Markdown (gen-text.js)
     en/<id>/index.html   the English version (content/en/*.js)
     en/<id>.md
     api/<Type>/index.html
     api/<Type>.md

   It also generates sitemap.xml (with hreflang) and robots.txt, and leaves in
   each HTML:
     - <link rel="alternate" type="text/markdown" href="...">
     - <link rel="alternate" hreflang="es|en" href="...">
     - a hidden directive towards llms.txt

   There is no framework and no dependencies: the HTML already exists in
   page.body; this only wraps it. gen-text.js generates the .md and llms*.txt
   files and is called first so that a single command builds everything.

   Usage:
     node docs/web/tools/build-static.js
     GTABRIDGE_DOCS_BASE=https://example/docs/ node docs/web/tools/build-static.js
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');
const vm = require('vm');
const genText = require('./gen-text');
const genPack = require('./gen-pack');
const content = require('./content');

const WEB = path.resolve(__dirname, '..');
const SHELL = path.join(WEB, 'tools', 'shell.html');
const BASE = genText.BASE;

const LANGS = [
  { code: 'es', prefix: '', apiData: 'api-data.js', apiJson: 'api.json' },
  { code: 'en', prefix: 'en/', apiData: 'api-data.en.js', apiJson: 'api.en.json' }
];

function read(file) {
  return fs.readFileSync(file, 'utf8');
}

function esc(value) {
  return String(value == null ? '' : value)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function langOf(code) {
  return LANGS.filter(function (l) { return l.code === code; })[0];
}

function pagePath(page, lang) {
  const prefix = langOf(lang).prefix;
  if (!page || page.id === 'home') return prefix;
  if (page.api) return prefix + (page.id === 'api-index' ? 'api/' : 'api/' + page.id + '/');
  return prefix + page.id + '/';
}

function mdPath(page, lang) {
  const prefix = langOf(lang).prefix;
  if (!page || page.id === 'home') return prefix + 'index.md';
  if (page.api) return prefix + (page.id === 'api-index' ? 'api/index.md' : 'api/' + page.id + '.md');
  return prefix + page.id + '.md';
}

/* Relative prefix from the page up to the site root. It works for
   `file://` and for GitHub Pages without depending on the subpath. */
function relativePrefix(htmlPath) {
  const depth = htmlPath.split('/').filter(Boolean).length;
  return '../'.repeat(depth);
}

function loadRegistry(lang) {
  /* gen-text.main() has already executed core.js + content/*.js in this process.
     The registry is reset and api-data.js + api.js are also loaded to have
     the HTML of all 449 types. */
  global.GTABridgeDocs = undefined;
  global.Docs = undefined;
  global.GTABRIDGE_LANG = lang;
  global.GTABRIDGE_STATIC = '';
  global.GTABRIDGE_BASE = '';

  const sandboxGlobal = global;
  sandboxGlobal.window = sandboxGlobal;
  sandboxGlobal.document = {
    createElement: function () {
      return {
        _html: '',
        set innerHTML(value) {
          this._html = value;
          this._text = String(value).replace(/<[^>]*>/g, ' ');
        },
        get textContent() {
          return this._text || '';
        }
      };
    }
  };

  const shell = read(SHELL);
  const files = content.contentFiles(shell, lang);
  const run = function (relative) {
    const file = path.join(WEB, relative);
    vm.runInThisContext(read(file), { filename: file });
  };

  run('assets/js/core.js');
  const dataFile = path.join(WEB, 'content', langOf(lang).apiData);
  if (fs.existsSync(dataFile)) {
    run('content/' + langOf(lang).apiData);
    run('assets/js/api.js');
  }
  for (const file of files) {
    if (!fs.existsSync(path.join(WEB, file))) {
      console.warn('  warning: missing ' + file + ' (untranslated page)');
      continue;
    }
    run(file);
  }

  const Docs = sandboxGlobal.GTABridgeDocs;
  if (!Docs || !Docs.pages || !Docs.pages.length) {
    throw new Error('No pages loaded for "' + lang + '": check assets/js/core.js and shell.html');
  }
  return { pages: Docs.pages.slice(), groups: Docs.groups, ui: Docs.ui, homeId: Docs.homeId };
}

function loadApiTypes(lang) {
  const file = path.join(WEB, langOf(lang).apiJson);
  if (!fs.existsSync(file)) return {};
  const api = JSON.parse(read(file));
  const map = {};
  for (const type of api.types) map[type.id] = type;
  return map;
}

const KIND_LABEL = {
  es: {
    class: 'clase', struct: 'struct', enum: 'enum', interface: 'interfaz',
    constructor: 'constructor', method: 'método', property: 'propiedad',
    field: 'campo', event: 'evento', delegate: 'delegado'
  },
  en: {
    class: 'class', struct: 'struct', enum: 'enum', interface: 'interface',
    constructor: 'constructor', method: 'method', property: 'property',
    field: 'field', event: 'event', delegate: 'delegate'
  }
};

/* A few types (GxtKey) have hundreds of members and the full HTML goes
   past 1 MB. For those, a compact index is generated with all the names and a
   link to the Markdown, which keeps the signatures, parameters and offsets. The rest of
   the site stays the same. */
function compactApiBody(page, prefix, type, lang) {
  if (!type) return page.body;
  const labels = KIND_LABEL[lang] || KIND_LABEL.es;
  const markdown = prefix + mdPath(page, lang);
  const text = lang === 'en'
    ? {
      api: 'API reference',
      source: 'source',
      has: 'This type has',
      members: 'members',
      full: 'The full reference, with signatures, parameters and offsets, is in',
      below: 'Below is the list so you can find the name.'
    }
    : {
      api: 'Referencia API',
      source: 'fuente',
      has: 'Este tipo tiene',
      members: 'miembros',
      full: 'La referencia completa, con firmas, parámetros y offsets, está en',
      below: 'Abajo está la lista para localizar el nombre.'
    };
  let html = '<nav class="api-breadcrumb" data-markdown-ignore><a href="' + prefix +
    (lang === 'en' ? 'en/' : '') + 'api/">' + text.api + '</a> <span>/</span> <span>' + esc(type.ns) + '</span></nav>';
  html += '<h1>' + esc(type.name) + ' <span class="badge" data-markdown-ignore>' +
    esc(labels[type.kind] || type.kind) + '</span></h1>';
  html += '<div class="api-meta"><code>' + esc(type.ns) + '</code>';
  if (type.file) {
    html += ' <span class="api-src">· ' + text.source + ' <code>' + esc(type.file + ':' + type.line) + '</code></span>';
  }
  html += '</div>';
  if (type.summary) html += '<p class="lead">' + esc(type.summary) + '</p>';
  html += '<p>' + text.has + ' <b>' + type.members.length + ' ' + text.members + '</b>. ' +
    text.full + ' <a href="' + markdown + '">' + esc(page.id) +
    '.md</a>. ' + text.below + '</p>';
  html += '<table><thead><tr><th>' + (lang === 'en' ? 'Member' : 'Miembro') + '</th><th>' +
    (lang === 'en' ? 'Type' : 'Tipo') + '</th></tr></thead><tbody>';
  for (const member of type.members) {
    if (!member.name) continue;
    html += '<tr><td><code>' + esc(member.name) + '</code></td><td>' +
      esc(labels[member.kind] || member.kind) + (member.isStatic ? ' static' : '') + '</td></tr>';
  }
  html += '</tbody></table>';
  return html;
}

/* `#/id` and `#/id@anchor` → real path of the page. In static HTML the
   internal links are no longer application routes. */
function rewriteLinks(html, prefix, api, lang) {
  return String(html || '').replace(/href="#\/([^"@]*)(?:@([^"]*))?"/g, function (match, id, anchor) {
    let target;
    if (!id || id === 'home') target = prefix + langOf(lang).prefix;
    else if (id === 'api-index') target = prefix + langOf(lang).prefix + 'api/';
    else if (api.has(id)) target = prefix + langOf(lang).prefix + 'api/' + id + '/';
    else target = prefix + langOf(lang).prefix + id + '/';
    return 'href="' + target + (anchor ? '#' + anchor : '') + '"';
  });
}

function renderNav(pages, groups, prefix, activeId, lang) {
  let html = '';
  for (const group of groups) {
    const list = pages.filter(function (page) { return page.group === group.id; }).sort(function (a, b) {
      const oa = a.order == null ? 9999 : a.order;
      const ob = b.order == null ? 9999 : b.order;
      return oa - ob || String(a.title).localeCompare(String(b.title));
    });
    if (!list.length) continue;

    html += '<div class="nav-group"><div class="nav-group-title">' + esc(group.title) +
      '</div><ul class="nav-list">';
    for (const page of list) {
      if (page.nav === false) continue;
      html += '<li><a class="nav-link' + (page.id === activeId ? ' active' : '') +
        '" href="' + prefix + pagePath(page, lang) + '" data-id="' + esc(page.id) + '">' +
        esc(page.title) + '</a></li>';
    }
    html += '</ul></div>';
  }
  return html;
}

function otherPath(page, lang) {
  const other = lang === 'en' ? 'es' : 'en';
  return pagePath(page, other);
}

function renderPage(page, ctx) {
  const lang = ctx.lang;
  const htmlPath = pagePath(page, lang);
  const prefix = relativePrefix(htmlPath);
  const markdown = mdPath(page, lang);
  const isHome = page.id === 'home';
  const title = isHome
    ? (lang === 'en' ? 'GTABridge — Documentation' : 'GTABridge — Documentación')
    : page.title + ' — GTABridge';
  const description = page.summary || (lang === 'en'
    ? 'GTABridge SDK documentation for writing GTA Vice City 1.0 EN mods in C#.'
    : 'Documentación del SDK GTABridge para crear mods de GTA Vice City 1.0 EN en C#.');

  let body = page.body;
  if (page.api && page.id !== 'api-index' && Buffer.byteLength(body, 'utf8') > 500000) {
    body = compactApiBody(page, prefix, ctx.apiTypes[page.id], lang);
  }

  const ui = ctx.ui;
  const other = lang === 'en' ? 'es' : 'en';
  const hasPair = ctx.otherPages.has(page.id);
  const switchHref = hasPair ? (prefix + otherPath(page, lang)) : '#';
  const altSelf = BASE + htmlPath;
  const altOther = hasPair ? (BASE + otherPath(page, lang)) : altSelf;
  const altEs = lang === 'es' ? altSelf : altOther;
  const altEn = lang === 'en' ? altSelf : altOther;

  const shell = content.pruneMissingScripts(content.stripLangBlocks(read(SHELL), lang), WEB);
  const html = shell
    .replace(/\{\{TITLE\}\}/g, esc(title))
    .replace(/\{\{DESCRIPTION\}\}/g, esc(description))
    .replace(/\{\{CANONICAL\}\}/g, esc(altSelf))
    .replace(/\{\{MARKDOWN\}\}/g, esc(prefix + markdown))
    .replace(/\{\{LLMS\}\}/g, esc(prefix + (lang === 'en' ? 'en/' : '') + 'llms.txt'))
    .replace(/\{\{ALT_ES\}\}/g, esc(altEs))
    .replace(/\{\{ALT_EN\}\}/g, esc(altEn))
    .replace(/\{\{LANG\}\}/g, esc(lang))
    .replace(/\{\{LANG_JSON\}\}/g, JSON.stringify(lang))
    .replace(/\{\{LANG_PAIR_JSON\}\}/g, JSON.stringify(hasPair))
    .replace(/\{\{OTHER_LANG\}\}/g, esc(other))
    .replace(/\{\{LANG_SWITCH\}\}/g, esc(switchHref))
    .replace(/\{\{REL_JSON\}\}/g, JSON.stringify(prefix))
    .replace(/\{\{STATIC_JSON\}\}/g, JSON.stringify(page.id))
    .replace(/\{\{BODY_ATTR\}\}/g, ' data-page="' + esc(page.id) + '"')
    .replace(/\{\{UI_MENU\}\}/g, esc(ui.menu))
    .replace(/\{\{UI_DOCS\}\}/g, esc(ui.docs))
    .replace(/\{\{UI_SEARCH\}\}/g, esc(ui.search))
    .replace(/\{\{UI_SEARCH_ARIA\}\}/g, esc(ui.searchAria))
    .replace(/\{\{UI_NAV\}\}/g, esc(ui.nav))
    .replace(/\{\{UI_AI\}\}/g, esc(ui.ai))
    .replace(/\{\{UI_NOSCRIPT\}\}/g, esc(ui.noscript))
    .replace(/\{\{UI_LANG_SWITCH\}\}/g, esc(ui.langSwitch))
    .replace(/\{\{UI_LANG_SWITCH_ARIA\}\}/g, esc(ui.langSwitchAria))
    .replace(/\{\{API_DATA\}\}/g, esc(langOf(lang).apiData))
    /* The wrapper matters: `.content` is a flex container, so the sections of
       a page must live inside a single `.doc` child (exactly what app.js
       renders on hydration). Without it the first paint lays every section
       out in a row until the script replaces the content. */
    .replace(/\{\{CONTENT\}\}/g,
      '<article class="doc">' + rewriteLinks(body, prefix, ctx.api, lang) + '</article>')
    .replace(/\{\{NAV\}\}/g, renderNav(ctx.pages, ctx.groups, prefix, page.id, lang))
    .replace(/\{\{REL\}\}/g, prefix);

  const out = path.join(WEB, htmlPath, 'index.html');
  genText.write(out, html);
  return Buffer.byteLength(html, 'utf8');
}

function sitemapUrl(url, alternates) {
  let out = '  <url><loc>' + esc(url) + '</loc>';
  for (const alt of alternates) {
    out += '<xhtml:link rel="alternate" hreflang="' + alt.lang + '" href="' + esc(alt.url) + '"/>';
  }
  out += '</url>';
  return out;
}

function main() {
  /* First the text mirror: .md at the same path, llms.txt, llms-full.txt
     and the pack to paste into a chat (llms-pegado.txt). */
  genText.main();
  genPack.main();

  const registries = {};
  for (const lang of LANGS) {
    try {
      registries[lang.code] = loadRegistry(lang.code);
    } catch (e) {
      console.warn('  warning: could not load "' + lang.code + '": ' + e.message);
      registries[lang.code] = { pages: [], groups: [], ui: {}, homeId: 'home' };
    }
  }

  let bytes = 0;
  const urls = [];
  const pageSets = {};
  for (const lang of LANGS) {
    pageSets[lang.code] = new Set(registries[lang.code].pages.map(function (p) { return p.id; }));
  }

  for (const lang of LANGS) {
    const reg = registries[lang.code];
    if (!reg.pages.length) continue;
    const apiTypes = loadApiTypes(lang.code);
    const ctx = {
      lang: lang.code,
      pages: reg.pages,
      groups: reg.groups,
      ui: reg.ui,
      api: new Set(Object.keys(apiTypes)),
      apiTypes: apiTypes,
      otherPages: pageSets[lang.code === 'en' ? 'es' : 'en']
    };
    for (const page of reg.pages) bytes += renderPage(page, ctx);

    for (const page of reg.pages) {
      const self = BASE + pagePath(page, lang.code);
      const otherLang = lang.code === 'en' ? 'es' : 'en';
      const otherUrl = BASE + pagePath(page, otherLang);
      const alts = pageSets[otherLang].has(page.id)
        ? [
          { lang: 'es', url: lang.code === 'es' ? self : otherUrl },
          { lang: 'en', url: lang.code === 'en' ? self : otherUrl },
          { lang: 'x-default', url: lang.code === 'es' ? self : otherUrl }
        ]
        : [{ lang: lang.code, url: self }];
      urls.push({ url: self, alts: alts });
    }
  }

  /* The internal guides only exist in Markdown: they are announced in the sitemap
     so that llms.txt and the sitemap cover the same set. */
  const docsDir = path.join(WEB, 'docs');
  if (fs.existsSync(docsDir)) {
    for (const file of fs.readdirSync(docsDir).filter(function (f) { return /\.md$/i.test(f); })) {
      urls.push({ url: BASE + 'docs/' + file, alts: [] });
    }
  }
  const docsEnDir = path.join(WEB, 'en', 'docs');
  if (fs.existsSync(docsEnDir)) {
    for (const file of fs.readdirSync(docsEnDir).filter(function (f) { return /\.md$/i.test(f); })) {
      urls.push({ url: BASE + 'en/docs/' + file, alts: [] });
    }
  }

  const sitemap = ['<?xml version="1.0" encoding="UTF-8"?>',
    '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" ' +
    'xmlns:xhtml="http://www.w3.org/1999/xhtml">']
    .concat(urls.map(function (u) { return sitemapUrl(u.url, u.alts); }))
    .concat(['</urlset>', '']).join('\n');
  genText.write(path.join(WEB, 'sitemap.xml'), sitemap);
  genText.write(path.join(WEB, 'robots.txt'),
    'User-agent: *\nAllow: /\n\nSitemap: ' + BASE + 'sitemap.xml');

  console.log('GTABridge — static documentation');
  for (const lang of LANGS) {
    const reg = registries[lang.code];
    if (reg.pages.length) console.log('  ' + lang.code + '        ' + reg.pages.length + ' content pages');
  }
  console.log('  pages     ' + (bytes ? (bytes / 1024).toFixed(1) + ' KB' : '0 KB'));
  console.log('  sitemap   ' + urls.length + ' URLs');
}

main();
