#!/usr/bin/env node
/* =====================================================================
   GTABridge — genera la web estática a partir de las mismas fuentes.

   La web era una SPA con rutas por hash: un crawler o un lector de URL
   recibía el shell vacío. Este script reutiliza el registro de páginas
   (content/*.js + api.js + api.json) y escribe, para cada página:

     <id>/index.html      HTML completo con el contenido y la navegación
     <id>.md              el mismo contenido en Markdown (gen-text.js)
     api/<Tipo>/index.html
     api/<Tipo>.md
     api/index.html

   Además genera sitemap.xml y robots.txt, y deja en cada HTML:
     - <link rel="alternate" type="text/markdown" href="...">
     - una directiva oculta hacia llms.txt

   No hay framework ni dependencias: el HTML ya existe en page.body; esto
   solo lo envuelve. Los .md y llms*.txt los genera gen-text.js, que se
   llama al principio para que un solo comando construya todo.

   Uso:
     node docs/web/tools/build-static.js
     GTABRIDGE_DOCS_BASE=https://ejemplo/docs/ node docs/web/tools/build-static.js
   ===================================================================== */
'use strict';

const fs = require('fs');
const path = require('path');
const vm = require('vm');
const genText = require('./gen-text');

const WEB = path.resolve(__dirname, '..');
const SHELL = path.join(WEB, 'tools', 'shell.html');
const BASE = genText.BASE;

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

function pagePath(page) {
  if (!page || page.id === 'home') return '';
  if (page.api) return page.id === 'api-index' ? 'api/' : 'api/' + page.id + '/';
  return page.id + '/';
}

function mdPath(page) {
  if (!page || page.id === 'home') return 'index.md';
  if (page.api) return page.id === 'api-index' ? 'api/index.md' : 'api/' + page.id + '.md';
  return page.id + '.md';
}

/* Prefijo relativo desde la página hasta la raíz del sitio. Sirve para
   `file://` y para GitHub Pages sin depender del subpath. */
function relativePrefix(page) {
  const depth = pagePath(page).split('/').filter(Boolean).length;
  return '../'.repeat(depth);
}

function loadRegistry() {
  /* gen-text.main() ya ejecutó core.js + content/*.js en este proceso. Se
     reinicia el registro y se cargan también api-data.js + api.js para tener
     el HTML de los 446 tipos. */
  global.GTABridgeDocs = undefined;
  global.Docs = undefined;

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

  const files = genText.contentFiles(read(SHELL));
  const run = function (relative) {
    const file = path.join(WEB, relative);
    vm.runInThisContext(read(file), { filename: file });
  };

  run('assets/js/core.js');
  if (fs.existsSync(path.join(WEB, 'content', 'api-data.js'))) {
    run('content/api-data.js');
  }
  run('assets/js/api.js');
  for (const file of files) run(file);

  const Docs = sandboxGlobal.GTABridgeDocs;
  if (!Docs || !Docs.pages || !Docs.pages.length) {
    throw new Error('No se cargaron páginas: revisa assets/js/core.js y content/');
  }
  return { pages: Docs.pages.slice(), groups: Docs.groups };
}

function loadApiTypes() {
  const file = path.join(WEB, 'api.json');
  if (!fs.existsSync(file)) return {};
  const api = JSON.parse(read(file));
  const map = {};
  for (const type of api.types) map[type.id] = type;
  return map;
}

const KIND_LABEL = {
  class: 'clase', struct: 'struct', enum: 'enum', interface: 'interfaz',
  constructor: 'constructor', method: 'método', property: 'propiedad',
  field: 'campo', event: 'evento', delegate: 'delegado'
};

/* Unos pocos tipos (GxtKey) tienen cientos de miembros y el HTML completo pasa
   de 1 MB. Para esos se genera un índice compacto con todos los nombres y un
   enlace al Markdown, que conserva firmas, parámetros y offsets. El resto de
   la web sigue igual. */
function compactApiBody(page, prefix, type) {
  if (!type) return page.body;
  const markdown = prefix + mdPath(page);
  let html = '<nav class="api-breadcrumb" data-markdown-ignore><a href="' + prefix +
    'api/">Referencia API</a> <span>/</span> <span>' + esc(type.ns) + '</span></nav>';
  html += '<h1>' + esc(type.name) + ' <span class="badge" data-markdown-ignore>' +
    esc(KIND_LABEL[type.kind] || type.kind) + '</span></h1>';
  html += '<div class="api-meta"><code>' + esc(type.ns) + '</code>';
  if (type.file) {
    html += ' <span class="api-src">· fuente <code>' + esc(type.file + ':' + type.line) + '</code></span>';
  }
  html += '</div>';
  if (type.summary) html += '<p class="lead">' + esc(type.summary) + '</p>';
  html += '<p>Este tipo tiene <b>' + type.members.length + ' miembros</b>. La referencia completa, ' +
    'con firmas, parámetros y offsets, está en <a href="' + markdown + '">' + esc(page.id) +
    '.md</a>. Abajo está la lista para localizar el nombre.</p>';
  html += '<table><thead><tr><th>Miembro</th><th>Tipo</th></tr></thead><tbody>';
  for (const member of type.members) {
    if (!member.name) continue;
    html += '<tr><td><code>' + esc(member.name) + '</code></td><td>' +
      esc(KIND_LABEL[member.kind] || member.kind) + (member.isStatic ? ' static' : '') + '</td></tr>';
  }
  html += '</tbody></table>';
  return html;
}

/* `#/id` y `#/id@ancla` → ruta real de la página. En HTML estático los
   enlaces internos dejan de ser rutas de la aplicación. */
function rewriteLinks(html, prefix, api) {
  return String(html || '').replace(/href="#\/([^"@]*)(?:@([^"]*))?"/g, function (match, id, anchor) {
    let target;
    if (!id || id === 'home') target = prefix;
    else if (id === 'api-index') target = prefix + 'api/';
    else if (api.has(id)) target = prefix + 'api/' + id + '/';
    else target = prefix + id + '/';
    return 'href="' + target + (anchor ? '#' + anchor : '') + '"';
  });
}

function renderNav(pages, groups, prefix, activeId) {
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
        '" href="' + prefix + pagePath(page) + '" data-id="' + esc(page.id) + '">' +
        esc(page.title) + '</a></li>';
    }
    html += '</ul></div>';
  }
  return html;
}

function renderPage(page, pages, groups, api, apiTypes) {
  const prefix = relativePrefix(page);
  const htmlPath = pagePath(page);
  const markdown = mdPath(page);
  const title = page.id === 'home' ? 'GTABridge — Documentación' : page.title + ' — GTABridge';
  const description = page.summary ||
    'Documentación del SDK GTABridge para crear mods de GTA Vice City 1.0 EN en C#.';

  let body = page.body;
  if (page.api && page.id !== 'api-index' && Buffer.byteLength(body, 'utf8') > 500000) {
    body = compactApiBody(page, prefix, apiTypes[page.id]);
  }

  const html = read(SHELL)
    .replace(/\{\{TITLE\}\}/g, esc(title))
    .replace(/\{\{DESCRIPTION\}\}/g, esc(description))
    .replace(/\{\{CANONICAL\}\}/g, esc(BASE + htmlPath))
    .replace(/\{\{MARKDOWN\}\}/g, esc(prefix + markdown))
    .replace(/\{\{LLMS\}\}/g, esc(prefix + 'llms.txt'))
    .replace(/\{\{REL_JSON\}\}/g, JSON.stringify(prefix))
    .replace(/\{\{STATIC_JSON\}\}/g, JSON.stringify(page.id))
    .replace(/\{\{BODY_ATTR\}\}/g, ' data-page="' + esc(page.id) + '"')
    .replace(/\{\{CONTENT\}\}/g, rewriteLinks(body, prefix, api))
    .replace(/\{\{NAV\}\}/g, renderNav(pages, groups, prefix, page.id))
    .replace(/\{\{REL\}\}/g, prefix);

  const out = path.join(WEB, htmlPath, 'index.html');
  genText.write(out, html);
  return Buffer.byteLength(html, 'utf8');
}

function main() {
  /* Primero el espejo de texto: .md en la misma ruta, llms.txt, llms-full.txt
     y el paquete para pegar en un chat (llms-pegado.txt). */
  genText.main();
  require('./gen-pack').main();

  const { pages, groups } = loadRegistry();
  const apiTypes = loadApiTypes();
  const api = new Set(Object.keys(apiTypes));

  let bytes = 0;
  for (const page of pages) bytes += renderPage(page, pages, groups, api, apiTypes);

  const urls = pages.map(function (page) { return BASE + pagePath(page); });

  /* Las guías internas solo existen en Markdown: se anuncian en el sitemap
     para que llms.txt y el sitemap cubran el mismo conjunto. */
  const docsDir = path.join(WEB, 'docs');
  if (fs.existsSync(docsDir)) {
    for (const file of fs.readdirSync(docsDir).filter(function (f) { return /\.md$/i.test(f); })) {
      urls.push(BASE + 'docs/' + file);
    }
  }
  const sitemap = ['<?xml version="1.0" encoding="UTF-8"?>',
    '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">']
    .concat(urls.map(function (url) { return '  <url><loc>' + esc(url) + '</loc></url>'; }))
    .concat(['</urlset>', '']).join('\n');
  genText.write(path.join(WEB, 'sitemap.xml'), sitemap);
  genText.write(path.join(WEB, 'robots.txt'),
    'User-agent: *\nAllow: /\n\nSitemap: ' + BASE + 'sitemap.xml');

  console.log('GTABridge — documentación estática');
  console.log('  páginas   ' + pages.length + ' HTML (' + (bytes / 1024).toFixed(1) + ' KB)');
  console.log('  sitemap   ' + urls.length + ' URLs');
}

main();
