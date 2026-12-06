#!/usr/bin/env node
/* =====================================================================
   GTABridge — genera la versión en texto de la documentación.

   La web es una SPA con rutas por hash: un lector que no ejecuta JavaScript
   (un chatbot con búsqueda, un crawler, `curl`) recibe el shell vacío. Este
   script produce la misma documentación en formatos que sí se pueden leer
   tal cual:

     llms.txt          índice corto con enlaces (convención llms.txt)
     llms-full.txt     toda la guía en un solo fichero (~120 KB)
     md/<id>.md        una página por tema
     md/api-index.md   los 446 tipos, con una línea cada uno
     md/api/<Tipo>.md  un tipo por fichero (firmas, parámetros, offsets)
     md/docs/*.md      copia de docs/*.md (guías internas del repo)

   Las fuentes son las de la web (index.html + content/*.js), no una segunda
   copia: la lista de ficheros de contenido se lee de index.html, así que si
   añades una página allí aparece aquí sin tocar nada.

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

const WEB = path.resolve(__dirname, '..');
const ROOT = path.resolve(WEB, '..', '..');
const OUT_MD = path.join(WEB, 'md');
const OUT_DOCS = path.join(OUT_MD, 'docs');
const OUT_API = path.join(OUT_MD, 'api');
const OUT_FULL = path.join(WEB, 'llms-full.txt');
const OUT_LLMS = path.join(WEB, 'llms.txt');

/* Raíz pública del sitio: se usa en los enlaces absolutos de llms.txt y
   llms-full.txt. Se puede sobreescribir para probar en otro alojamiento. */
const BASE = (process.env.GTABRIDGE_DOCS_BASE || 'https://ete-okkk.github.io/GTABridge/')
  .replace(/\/*$/, '/');

/* Origen de las guías internas (docs/*.md) para que "Ver también" y las
   referencias que salen de la carpeta docs/ no se rompan al copiarlas. */
const REPO_BLOB = 'https://github.com/ete-okkk/GTABridge/blob/master/';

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
        const src = node.attrs.src || '';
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
    const label = { info: 'Nota', tip: 'Consejo', warn: 'Aviso', danger: 'Cuidado' }[kind] || kind;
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
  const files = [];
  const re = /<script\s+src="(content\/[^"]+\.js)"/g;
  let m;
  while ((m = re.exec(indexHtml))) {
    if (m[1] === 'content/api-data.js') continue;
    files.push(m[1]);
  }
  return files;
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

  const index = read(path.join(WEB, 'index.html'));
  const files = contentFiles(index);
  const run = function (file) {
    vm.runInThisContext(read(path.join(WEB, file)), { filename: path.join(WEB, file) });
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

function loadApi() {
  const file = path.join(WEB, 'api.json');
  if (!fs.existsSync(file)) {
    console.warn('  aviso: falta docs/web/api.json; se omite la referencia API');
    return null;
  }
  return JSON.parse(read(file));
}

const KIND_LABEL = {
  'class': 'clase', 'struct': 'struct', 'enum': 'enum', 'interface': 'interfaz',
  'constructor': 'constructor', 'method': 'método', 'property': 'propiedad',
  'field': 'campo', 'event': 'evento', 'delegate': 'delegado'
};

function kindLabel(t) {
  let base = KIND_LABEL[t.kind] || t.kind;
  if (t.kind === 'class') {
    if (/\bstatic\b/.test(t.mods || '')) base = 'clase estática';
    else if (/\babstract\b/.test(t.mods || '')) base = 'clase abstracta';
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
  const kind = kindLabel(t);
  out.push('# ' + t.name + ' (' + kind + ')');
  out.push('');

  const meta = [];
  meta.push('`' + t.ns + '`');
  const bn = baseName(t);
  if (bn) {
    const bt = byName[bn];
    meta.push('hereda de ' + (bt ? '[' + bt.name + '](' + bt.id + '.md)' : '`' + bn + '`'));
  }
  if (t.size) meta.push('tamaño `' + t.size + '`');
  if (t.file) meta.push('fuente `' + t.file + ':' + t.line + '`');
  out.push(meta.join(' · '));
  out.push('');

  if (t.summary) { out.push('> ' + plain(t.summary)); out.push(''); }
  if (t.remarks) { out.push(plain(t.remarks)); out.push(''); }

  out.push('## Declaración');
  out.push('');
  out.push(mdCode('csharp', declLine(t)));
  out.push('');

  if (t.kind === 'enum') {
    if (t.enumValues && t.enumValues.length) {
      out.push('## Valores');
      out.push('');
      out.push('| Nombre | Valor | Descripción |');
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
    out.push('## Resumen de miembros');
    out.push('');
    out.push('| Miembro | Tipo | Descripción |');
    out.push('| --- | --- | --- |');
    for (const m of members) {
      out.push('| `' + mdCell(m.name) + '` | ' + mdCell(KIND_LABEL[m.kind] || m.kind) + ' | ' +
        mdCell(truncate(m.summary, 110)) + ' |');
    }
    out.push('');
  }

  const sections = [
    ['Constructores', 'constructor'],
    ['Propiedades', 'property'],
    ['Métodos', 'method'],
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
      out.push('### ' + m.name + ' (' + (KIND_LABEL[m.kind] || m.kind) + (m.isStatic ? ', static' : '') + ')');
      out.push('');
      if (m.sig) { out.push(mdCode('csharp', m.sig)); out.push(''); }
      if (m.summary) { out.push(plain(m.summary)); out.push(''); }
      if (m.returnsDoc) { out.push('**Devuelve:** ' + plain(m.returnsDoc)); out.push(''); }
      if (m.params && m.params.length) {
        out.push('| Parámetro | Tipo | Descripción |');
        out.push('| --- | --- | --- |');
        for (const p of m.params) {
          const mods = p.mods && p.mods.length ? p.mods.join(' ') + ' ' : '';
          out.push('| `' + mdCell(p.name || '—') + '` | `' + mdCell(mods + p.type) + '` | ' + mdCell(plain(p.summary)) + ' |');
        }
        out.push('');
      }
      const extra = [];
      if (m.addr) extra.push('nativo `' + m.addr + '`');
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
    if (list.length) inherited.push('De [' + bt2.name + '](' + bt2.id + '.md): ' +
      list.map(function (m) { return '`' + m.name + '`'; }).join(', '));
    cur = bt2;
  }
  if (inherited.length) {
    out.push('## Miembros heredados');
    out.push('');
    for (const line of inherited) out.push('- ' + line);
    out.push('');
  }

  return out.join('\n');
}

/* ------------------------------------------------------------- salida md */

function pageRelativeLinks(pageSet, apiSet) {
  return function (href) {
    if (!href) return null;
    const h = href.trim();
    if (/^https?:/i.test(h) || /^mailto:/i.test(h)) return h;
    if (h.charAt(0) === '#') {
      const rest = h.slice(1).replace(/^\//, '');
      if (!rest) return null;
      const bits = rest.split('@');
      const id = bits[0];
      const anchor = bits[1];
      let target = null;
      if (pageSet.has(id)) target = id + '.md';
      else if (id === 'api-index') target = 'api-index.md';
      else if (apiSet.has(id)) target = 'api/' + id + '.md';
      if (!target) return null;
      return anchor ? target + '#' + anchor.toLowerCase() : target;
    }
    return h;
  };
}

function absoluteLinks(resolveRel) {
  return function (href) {
    const rel = resolveRel(href);
    if (!rel) return null;
    if (/^https?:/i.test(rel) || /^mailto:/i.test(rel)) return rel;
    return BASE + 'md/' + rel.replace(/^\.\//, '');
  };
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

function main() {
  const { pages, groups } = loadPages();
  const api = loadApi();

  const pageSet = new Set(pages.map(function (p) { return p.id; }));
  const apiSet = new Set(api ? api.types.map(function (t) { return t.id; }) : []);
  const relResolve = pageRelativeLinks(pageSet, apiSet);
  const absResolve = absoluteLinks(relResolve);

  const mdRel = makeConverter(relResolve);
  const mdAbs = makeConverter(absResolve);

  /* 1. Páginas de contenido → md/<id>.md */
  const rendered = [];
  for (const p of pages) {
    let body = mdRel.convert(p.body || '');
    if (!/^# /m.test(body)) body = '# ' + p.title + '\n\n' + body;
    /* En llms-full.txt el fichero vive en la raíz del sitio, así que los enlaces
       internos tienen que ser absolutos (md/quickstart.md desde la raíz no es
       la misma ruta que desde md/). */
    let fullBody = mdAbs.convert(p.body || '');
    if (!/^# /m.test(fullBody)) fullBody = '# ' + p.title + '\n\n' + fullBody;
    rendered.push({ page: p, md: body, full: fullBody });
    write(path.join(OUT_MD, p.id + '.md'), body);
  }

  /* 2. Referencia API → md/api/<Tipo>.md + md/api-index.md */
  let apiBytes = 0;
  if (api) {
    const byName = {};
    for (const t of api.types) byName[t.name] = t;
    for (const t of api.types) {
      const md = renderApiType(t, byName);
      write(path.join(OUT_API, t.id + '.md'), md);
      apiBytes += Buffer.byteLength(md, 'utf8');
    }

    const byNs = {};
    for (const t of api.types) (byNs[t.ns] = byNs[t.ns] || []).push(t);
    const idx = [];
    idx.push('# Referencia API');
    idx.push('');
    idx.push('> ' + api.types.length + ' tipos públicos del SDK (clases, structs y enums) con sus ' +
      'métodos, propiedades, campos, firmas, parámetros y direcciones nativas. Se genera desde el ' +
      'código fuente. Un fichero por tipo: el nombre enlaza a `md/api/<Tipo>.md`.');
    idx.push('');
    idx.push('Para una duda concreta pide el fichero del tipo (por ejemplo `md/api/CFont.md`); ' +
      'este índice solo sirve para saber qué existe.');
    idx.push('');
    for (const ns of Object.keys(byNs).sort()) {
      idx.push('## ' + ns + ' (' + byNs[ns].length + ')');
      idx.push('');
      const list = byNs[ns].slice().sort(function (a, b) { return a.name.localeCompare(b.name); });
      for (const t of list) {
        idx.push('- [' + t.name + '](api/' + t.id + '.md) — ' + kindLabel(t) +
          (t.summary ? ': ' + truncate(t.summary, 110) : ''));
      }
      idx.push('');
    }
    write(path.join(OUT_MD, 'api-index.md'), idx.join('\n'));
  }

  /* 3. Guías internas del repo → md/docs/<fichero>.md */
  const docsDir = path.join(ROOT, 'docs');
  const docsFiles = fs.readdirSync(docsDir).filter(function (f) { return /\.md$/i.test(f); }).sort();
  const docsIndex = [];
  for (const f of docsFiles) {
    let text = read(path.join(docsDir, f));
    /* Los enlaces que salen de docs/ (PLAN.md, TASKS.md, AGENTS.md) apuntan al
       repositorio; el resto son relativos y siguen funcionando al copiarse. */
    text = text.replace(/\]\(\.\.\/([A-Za-z0-9_.\-]+)\)/g, '](' + REPO_BLOB + '$1)');
    write(path.join(OUT_DOCS, f), text);
    const titleMatch = text.match(/^#\s+(.+)$/m);
    const title = (titleMatch ? titleMatch[1].trim() : f.replace(/\.md$/i, '')).replace(/[`*_]/g, '');
    docsIndex.push({ file: f, title: title, size: Buffer.byteLength(text, 'utf8') });
  }

  /* 4. llms-full.txt: toda la guía en un fichero */
  const full = [];
  full.push('# GTABridge — Documentación completa');
  full.push('');
  full.push('SDK .NET (net48, x86) para crear plugins y mods de **GTA Vice City 1.0 EN** en C#. ' +
    'Envuelve las clases, funciones y estructuras reales del juego. Solo ese ejecutable: las ' +
    'direcciones son absolutas y otro build crashea a propósito. GTA III y San Andreas están congelados.');
  full.push('');
  full.push('Este fichero contiene toda la guía de la documentación. La versión por páginas está en ' +
    '`md/<id>.md`, la referencia API (446 tipos) en `md/api-index.md` y las guías internas del ' +
    'repositorio en `md/docs/`.');
  full.push('');
  full.push('## Contenido');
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

  /* 5. llms.txt: índice corto con enlaces absolutos */
  const llms = [];
  llms.push('# GTABridge');
  llms.push('');
  llms.push('> SDK .NET (net48, x86) para crear plugins y mods de GTA Vice City 1.0 EN en C#. ' +
    'Envuelve las clases, funciones y estructuras reales del juego. Solo gta-vc.exe 1.0 EN: las ' +
    'direcciones son absolutas y otro build crashea a propósito. GTA III y San Andreas están congelados.');
  llms.push('');
  llms.push('## Cómo leer esta documentación');
  llms.push('');
  llms.push('- Una sola URL con todo (recomendado si no puedes seguir enlaces): ' + BASE + 'llms-full.txt');
  llms.push('- Una página concreta: ' + BASE + 'md/<id>.md (los ids están abajo)');
  llms.push('- Referencia API: ' + BASE + 'md/api-index.md, un tipo: ' + BASE + 'md/api/<Tipo>.md');
  llms.push('- Guías internas del repositorio: ' + BASE + 'md/docs/<fichero>.md');
  llms.push('');
  llms.push('Las URLs con `#` (por ejemplo `#/gotchas`) no devuelven contenido: son rutas de la ' +
    'aplicación, no ficheros. Usa siempre las rutas `md/...`.');
  llms.push('');

  for (const g of groups) {
    const list = rendered.filter(function (r) { return r.page.group === g.id; });
    if (!list.length) continue;
    llms.push('## ' + g.title);
    llms.push('');
    for (const r of list) {
      const summary = r.page.summary ? ' — ' + String(r.page.summary).replace(/\s+/g, ' ').trim() : '';
      llms.push('- [' + r.page.title + '](' + BASE + 'md/' + r.page.id + '.md)' + summary);
    }
    llms.push('');
  }

  llms.push('## Referencia API');
  llms.push('');
  if (api) {
    llms.push('- [' + api.types.length + ' tipos: índice](' + BASE + 'md/api-index.md)');
    llms.push('- JSON completo (4,2 MB, para herramientas): ' + BASE + 'api.json');
    llms.push('');
    llms.push('Tipos de uso frecuente: ' + ['CFont', 'CVehicle', 'CPed', 'CWorld', 'Scripting',
      'GameEvents', 'Memory', 'CStreaming', 'CRadar', 'CTheScripts']
      .filter(function (n) { return apiSet.has(n); })
      .map(function (n) { return '[' + n + '](' + BASE + 'md/api/' + n + '.md)'; }).join(', ') + '.');
  } else {
    llms.push('- (no generado en esta ejecución: falta api.json)');
  }
  llms.push('');

  llms.push('## Guías internas del repositorio');
  llms.push('');
  for (const d of docsIndex) {
    llms.push('- [' + d.title + '](' + BASE + 'md/docs/' + d.file + ')');
  }
  llms.push('');

  llms.push('## Optional');
  llms.push('');
  llms.push('- [Repositorio](https://github.com/ete-okkk/GTABridge)');
  llms.push('- [Web navegable](' + BASE + ')');
  llms.push('');
  const llmsText = llms.join('\n');
  write(OUT_LLMS, llmsText);

  /* Resumen */
  const sizes = [
    ['llms.txt', Buffer.byteLength(llmsText, 'utf8')],
    ['llms-full.txt', Buffer.byteLength(fullText, 'utf8')],
    ['md/ (páginas)', rendered.reduce(function (a, r) { return a + Buffer.byteLength(r.md, 'utf8'); }, 0)],
    ['md/api/ (446 tipos)', apiBytes],
    ['md/docs/ (copia)', docsIndex.reduce(function (a, d) { return a + d.size; }, 0)]
  ];
  console.log('GTABridge — documentación en texto');
  console.log('  base      ' + BASE);
  console.log('  páginas   ' + rendered.length + ' de contenido');
  console.log('  api       ' + (api ? api.types.length + ' tipos' : 'omitida'));
  console.log('  docs      ' + docsIndex.length + ' guías internas');
  for (const [name, size] of sizes) console.log('  ' + name.padEnd(22) + bytes(size));
}

main();
