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

const WEB = path.resolve(__dirname, '..');
const ROOT = path.resolve(WEB, '..', '..');
const OUT_DOCS = path.join(WEB, 'docs');
const OUT_API = path.join(WEB, 'api');
const OUT_FULL = path.join(WEB, 'llms-full.txt');
const OUT_CORE = path.join(WEB, 'llms-core.txt');
const OUT_LLMS = path.join(WEB, 'llms.txt');

/* Raíz pública del sitio: se usa en los enlaces absolutos de llms.txt y
   llms-full.txt. Se puede sobreescribir para probar en otro alojamiento. */
const BASE = (process.env.GTABRIDGE_DOCS_BASE || 'https://ete-okkk.github.io/GTABridge/')
  .replace(/\/*$/, '/');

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

/* Borra los .md generados en la raíz (index.md, quickstart.md…) sin tocar el
   README. Si una página desaparece, no debe quedar su .md de la vez anterior. */
function clearRootMarkdown() {
  for (const f of fs.readdirSync(WEB)) {
    if (/\.md$/i.test(f) && f.toLowerCase() !== 'readme.md') {
      fs.unlinkSync(path.join(WEB, f));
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
  const re = /<script\s+src="(?:\{\{REL\}\})?(content\/[^"]+\.js)"/g;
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

  /* La lista de scripts vive en la plantilla, no en index.html (que se
     genera). Así el generador de texto no depende de una salida. */
  global.GTABridgeDocs = undefined;
  global.Docs = undefined;
  const shell = read(path.join(WEB, 'tools', 'shell.html'));
  const files = contentFiles(shell);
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
    meta.push('hereda de ' + (bt ? '[' + bt.name + '](' + BASE + 'api/' + bt.id + '.md)' : '`' + bn + '`'));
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

  /* Métodos antes que propiedades: en los wrappers del juego las propiedades
     son acceso a campos (cientos en Ped/Car) y lo que se busca en la
     referencia suele ser la firma de un método. Así las firmas caen en la
     primera parte cuando el tipo se pagina. */
  const sections = [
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
    if (list.length) inherited.push('De [' + bt2.name + '](' + BASE + 'api/' + bt2.id + '.md): ' +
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

/* Ruta del Markdown de una página. Vive en la misma ruta que el HTML:
   /quickstart/ ↔ /quickstart.md, /api/CFont/ ↔ /api/CFont.md,
   /api/ ↔ /api/index.md y la portada ↔ /index.md. */
function mdPath(p, part) {
  const suffix = part ? '-' + (part + 1) : '';
  if (!p || p.id === 'home') return 'index' + suffix + '.md';
  if (p.api) return (p.id === 'api-index' ? 'api/index' : 'api/' + p.id) + suffix + '.md';
  return p.id + suffix + '.md';
}

/* Ruta HTML de una página (con barra final, salvo la portada). */
function pagePath(p) {
  if (!p || p.id === 'home') return '';
  if (p.api) return p.id === 'api-index' ? 'api/' : 'api/' + p.id + '/';
  return p.id + '/';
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
    if (!rest) return BASE + 'index.md';

    const bits = rest.split('@');
    const id = bits[0];
    const anchor = bits[1];
    let target = null;
    if (id === 'home') target = 'index.md';
    else if (id === 'api-index') target = 'api/index.md';
    else if (apiSet.has(id)) target = 'api/' + id + '.md';
    else if (pageSet.has(id)) target = id + '.md';
    if (!target) return null;
    return BASE + target + (anchor ? '#' + anchor.toLowerCase() : '');
  };
}

/* Cabecera de cada .md: dice dónde está el índice y la versión HTML. Es la
   directiva que buscan los agentes (`llms-txt-directive-md`). */
function mdDirective(p, htmlUrl) {
  const html = htmlUrl === undefined ? (p ? BASE + pagePath(p) : null) : htmlUrl;
  /* El primer enlace es un .md válido a propósito: algunos lectores muestrean
     el primer enlace de la página para comprobar que se puede seguir. */
  const line = '> [Índice de la documentación](' + BASE + 'index.md) · ' +
    '[Mapa para agentes](' + BASE + 'llms.txt)' +
    (html ? ' · Versión HTML: ' + html : '') + '\n\n';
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

function main() {
  const { pages, groups } = loadPages();
  const api = loadApi();

  const pageSet = new Set(pages.map(function (p) { return p.id; }));
  const apiSet = new Set(api ? api.types.map(function (t) { return t.id; }) : []);
  const resolve = pageMdLinks(pageSet, apiSet);
  const mdAbs = makeConverter(resolve);
  /* llms-core.txt vive en la raíz: allí los enlaces relativos funcionan y
     ahorran ~40 caracteres por enlace, que es lo que le permite caber. */
  const mdCore = makeConverter(function (href) {
    const abs = resolve(href);
    if (!abs) return null;
    if (/^https?:/i.test(abs) || /^mailto:/i.test(abs)) return abs;
    return abs.slice(BASE.length);
  });

  /* 1. Páginas de contenido → <id>.md en la raíz (home → index.md) */
  removeLegacy();
  clearRootMarkdown();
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
        text += '\n\n_(Este tema sigue en `' + mdPath(p, 1) + '`.)_';
      } else if (i > 0) {
        text = '_(Parte ' + (i + 1) + ' de ' + chunks.length + ' de «' + p.title +
          '». Empieza en `' + mdPath(p, 0) + '`.)_\n\n' + text;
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
          text += '\n\n_(Sigue en ' + BASE + 'api/' + t.id + '-2.md.)_';
        } else if (i > 0) {
          text = '_(Parte ' + (i + 1) + ' de ' + chunks.length + ' de `' + t.name +
            '`. Empieza en ' + BASE + 'api/' + t.id + '.md.)_\n\n' + text;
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
    idx.push('# Referencia API');
    idx.push('');
    idx.push('> ' + api.types.length + ' tipos públicos del SDK (clases, structs y enums). Este ' +
      'índice solo dice qué existe, sin enlaces: cada tipo está en `api/<Tipo>.md`, con la ' +
      'firma, los parámetros y la dirección nativa. Por ejemplo `api/CFont.md` o ' +
      '`api/CVehicle.md`.');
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
  const docsDir = path.join(ROOT, 'docs');
  clearMarkdown(OUT_DOCS);
  const docsFiles = fs.readdirSync(docsDir).filter(function (f) { return /\.md$/i.test(f); }).sort();
  const docsIndex = [];
  for (const f of docsFiles) {
    let text = read(path.join(docsDir, f));
    /* Los enlaces que salen de docs/ (PLAN.md, TASKS.md, AGENTS.md) apuntan al
       repositorio. Los .md que sí se copian se enlazan en el espejo. */
    text = text.replace(/\]\(\.\.\/([A-Za-z0-9_.\-]+)\)/g, '](' + REPO_BLOB + '$1)');
    text = text.replace(/\]\(([A-Za-z0-9_.\-]+\.md)\)/g, '](' + BASE + 'docs/$1)');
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
        part += '\n\n_(Este documento sigue en ' + BASE + 'docs/' + base + '-2.md.)_';
      } else if (i > 0) {
        part = '_(Parte ' + (i + 1) + ' de ' + chunks.length + ' de `docs/' + f +
          '`. Empieza en ' + BASE + 'docs/' + base + '.md.)_\n\n' + part;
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
  const full = [];
  full.push('# GTABridge — Documentación completa');
  full.push('');
  full.push('SDK .NET (net48, x86) para crear plugins y mods de **GTA Vice City 1.0 EN** en C#. ' +
    'Envuelve las clases, funciones y estructuras reales del juego. Solo ese ejecutable: las ' +
    'direcciones son absolutas y otro build crashea a propósito. GTA III y San Andreas están congelados.');
  full.push('');
  full.push('Este fichero contiene toda la guía de la documentación en un solo texto. Es para ' +
    'agentes con acceso al fichero (Cursor, Claude Code, un checkout del repo), no para el ' +
    'lector de URL de un chat: ese corta el fichero. Para un chat, el mapa es ' + BASE + 'llms.txt ' +
    'y cada página está en `' + BASE + '<id>.md`.');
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

  /* 4b. llms-core.txt: lo esencial en una sola lectura.
     Un chatbot con contexto de URL no puede pedir un segundo fichero, así que
     este es el único que tiene que leer para responder lo habitual. */
  const coreById = {};
  for (const r of rendered) coreById[r.page.id] = r;
  const core = [];
  core.push('# GTABridge — lo esencial');
  core.push('');
  core.push('> SDK .NET (net48, x86) para crear plugins y mods de **GTA Vice City 1.0 EN** en C#. ' +
    'Envuelve las clases, funciones y estructuras reales del juego (los wrappers de ' +
    '`GTABridge.ViceCity`) y añade una capa de comandos estilo Sanny (`GTABridge.Gameplay`). Solo ' +
    'gta-vc.exe 1.0 EN: las direcciones son absolutas y otro build crashea a propósito.');
  core.push('');
  core.push('Esto es un resumen para leer de una vez: las **reglas duras** que evitan crasheos y ' +
    'las recetas más pedidas. No es toda la documentación.');
  core.push('');
  core.push('Si vienes de Sanny Builder: **no imites `CREATE_CAR`** con `CAutomobile`. `Car.Create` ' +
    'elige la subclase nativa correcta según el `.ide`; crear el tipo equivocado revienta. Lo ' +
    'mismo con `CVehicle.Create`, que despacha por `eVehicleType`.');
  core.push('');

  core.push('Mapa completo: ' + BASE + 'llms.txt · una página: ' + BASE + '<id>.md · ' +
    'un tipo: ' + BASE + 'api/<Tipo>.md · todo junto (para agentes con fichero): ' + BASE +
    'llms-full.txt');
  core.push('');
  core.push('Las URLs con `#` (`#/gotchas`) son rutas de la aplicación y pueden devolver el shell ' +
    'vacío. Usa las rutas `<id>.md` de este mapa.');
  core.push('');
  core.push('Si tu lector no acepta `text/markdown` (algunos chats rechazan los `.md`), pide la ' +
    'misma página en HTML: `' + BASE + '<id>/`. Este fichero es `text/plain` y se puede pegar ' +
    'entero en la conversación; para un plugin completo, `' + BASE + 'llms-pegado.txt` añade las ' +
    'firmas de Ped, Car, Player, Game y armas.');
  core.push('');

  /* Esqueleto mínimo, después de la guía de lectura y antes del contenido.
     Va aquí porque un chat que solo lee este fichero acaba inventándose el
     arranque del plugin (`GameEvents.GameTicking`, `Script.Start`), que es
     justo lo que no existe: el loader descubre `VCPlugin`/`Script`. */
  core.push('## Esqueleto de un plugin');
  core.push('');
  core.push('Con la capa fácil, hereda de `Script`: el loader lo descubre solo y `Main()` corre ' +
    'como una corrutina, un paso por frame (cada `yield return` espera).');
  core.push('');
  core.push('```csharp');
  core.push('using System.Collections;              // IEnumerator');
  core.push('using System.Windows.Forms;            // Keys');
  core.push('using GTABridge;                       // PluginInfo, Diagnostics');
  core.push('using GTABridge.Gameplay;              // Script, Wait, Streaming, Model, Car, Player, Blip');
  core.push('');
  core.push('[PluginInfo(Id = "SpawnCoche", Game = "VC")]');
  core.push('public sealed class SpawnCoche : Script');
  core.push('{');
  core.push('    protected override IEnumerator Main()');
  core.push('    {');
  core.push('        while (true)');
  core.push('        {');
  core.push('            // Teclas (heredadas de VCPlugin): IsKeyJustPressed, IsKeyPressed,');
  core.push('            // IsKeyJustReleased. Keys es System.Windows.Forms.Keys.');
  core.push('            yield return Wait.Until(() => IsKeyJustPressed(Keys.F5));');
  core.push('');
  core.push('            if (!Player.Local.IsPlaying) continue;   // menú, carga, muerte');
  core.push('');
  core.push('            yield return Streaming.LoadModel(Model.Infernus);  // reintenta cada frame');
  core.push('            Car coche = Car.Create(Model.Infernus, Player.Local.Position, 90f);');
  core.push('            coche.SetColors(1, 1);');
  core.push('            Blip.AddForCar(coche, BlipColor.Yellow);');
  core.push('        }');
  core.push('    }');
  core.push('}');
  core.push('```');
  core.push('');
  core.push('Esperas: `Wait.Until(condición)`, `Wait.While(condición)`, `Wait.Ms(milisegundos)`, ' +
    '`Wait.Frames(n)`. Sin corrutina, hereda de `VCPlugin` y suscríbete a ' +
    '**`VCPlugin.GameTicking`** (no a `GameEvents.GameTicking`, que no existe), o implementa ' +
    '`IPlugin` (`OnTick`/`OnDraw`/`Shutdown`). Un `Script` se reinicia al cargar partida.');
  core.push('');
  core.push('Modelos: `Model` cubre peds y vehículos (`Model.Infernus`); las armas son ' +
    '`WeaponModel` (`WeaponModel.M4`, `WeaponModel.Colt45`, etc.) y también se cargan con ' +
    '`Streaming.LoadModel` antes de `GiveWeapon`. `Ped` es un struct: comprueba `ped.Exists`, ' +
    'no `!= null`; la salud es `Health` y la armadura `Armour` (no `Armor`).');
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
  llms.push('# GTABridge');
  llms.push('');
  llms.push('> SDK .NET (net48, x86) para crear plugins y mods de GTA Vice City 1.0 EN en C#. ' +
    'Envuelve las clases, funciones y estructuras reales del juego. Solo gta-vc.exe 1.0 EN: las ' +
    'direcciones son absolutas y otro build crashea a propósito. GTA III y San Andreas están congelados.');
  llms.push('');
  llms.push('## Cómo leer esta documentación');
  llms.push('');
  llms.push('Este fichero es el mapa, no el contenido. Cada página tiene una URL `.../<id>.md` en ' +
    'la misma ruta que su HTML: pide la que necesites. `llms-core.txt` es un resumen para cuando ' +
    'solo puedes leer una URL; `llms-full.txt` es todo junto, para agentes con acceso al fichero.');
  llms.push('');
  llms.push('| Fichero | Tamaño | Para qué |');
  llms.push('| --- | --- | --- |');
  llms.push('| `llms-core.txt` | ' + bytes(sizeOf(coreText)) + ' | Si solo puedes leer uno: qué es, las reglas duras, coches y HUD. |');
  llms.push('| `llms-pegado.txt` | 17 KB | Autocontenido para **pegar en el chat**: esqueleto, trampas y firmas de Ped, Car, Player, Game, armas y HUD. |');
  llms.push('| `<id>.md` | 2–50 KB | Una página concreta (abajo, con su tamaño). |');
  llms.push('| `api/<Tipo>.md` | 1–50 KB | Un tipo de la API: firmas, parámetros, offsets. |');
  llms.push('| `api/index.md` | ' + bytes(sizeOf(apiIndexText)) + ' | Qué tipos existen (solo nombres). |');
  llms.push('| `docs/<fichero>.md` | 1–50 KB | Guías internas del repositorio, partidas si no caben. |');
  llms.push('| `llms-full.txt` | ' + bytes(sizeOf(fullText)) + ' | Todo junto, para agentes con acceso al fichero. |');
  llms.push('');
  llms.push('Las URLs con `#` (`#/gotchas`) son rutas de la aplicación: usan JavaScript y pueden ' +
    'devolver el shell vacío. Usa siempre las rutas `.md` de este mapa.');
  llms.push('');
  llms.push('GitHub Pages sirve los `.md` como `text/markdown`. Si tu herramienta lo rechaza, la ' +
    'misma página existe en HTML con barra final: `' + BASE + '<id>/`, y cada tipo en `' +
    BASE + 'api/<Tipo>/`. Si no puedes navegar, pega `llms-pegado.txt` (17 KB, esqueleto,');
  llms.push('trampas y firmas de la API) o `llms-core.txt` (más corto).');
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

  llms.push('## Referencia API');
  llms.push('');
  if (api) {
    llms.push('- [' + api.types.length + ' tipos: índice](' + BASE + 'api/index.md)');
    llms.push('- JSON completo (4,2 MB, para herramientas): ' + BASE + 'api.json');
    llms.push('');
    llms.push('Tipos de uso frecuente: ' + ['CFont', 'CVehicle', 'CPed', 'CWorld', 'Scripting',
      'GameEvents', 'Memory', 'CStreaming', 'CRadar', 'CTheScripts']
      .filter(function (n) { return apiSet.has(n); })
      .map(function (n) { return '[' + n + '](' + BASE + 'api/' + n + '.md)'; }).join(', ') + '.');
    if (apiSplit.length) {
      const big = apiSplit.slice().sort(function (a, b) { return b.parts - a.parts; }).slice(0, 5);
      llms.push('');
      llms.push('Los ' + apiSplit.length + ' tipos con más miembros (' +
        big.map(function (x) { return '`' + x.id + '`'; }).join(', ') + '…) van partidos en ' +
        '`<Tipo>.md`, `<Tipo>-2.md`…, porque no caben en una lectura. La primera parte dice ' +
        'cuál es la siguiente.');
    }
    llms.push('');
    llms.push('### Todos los tipos');
    llms.push('');
    const allTypes = api.types.slice().sort(function (a, b) {
      return a.name.localeCompare(b.name) || String(a.id).localeCompare(String(b.id));
    });
    for (const t of allTypes) {
      llms.push('- [' + t.name + '](' + BASE + 'api/' + t.id + '.md)');
    }
  } else {
    llms.push('- (no generado en esta ejecución: falta api.json)');
  }
  llms.push('');

  llms.push('## Guías internas del repositorio');
  llms.push('');
  llms.push('Documentos de trabajo del repositorio, copiados tal cual y partidos si no caben en ' +
    'una lectura.');
  llms.push('');
  for (const d of docsIndex) {
    const size = d.parts.reduce(function (a, p) { return a + p.size; }, 0);
    const more = d.parts.length > 1
      ? ' (' + d.parts.length + ' partes: `' + d.parts[0].file.replace(/\.md$/, '') + '`…`' +
        d.parts[d.parts.length - 1].file.replace(/\.md$/, '') + '`)'
      : '';
    llms.push('- [' + d.title + '](' + BASE + 'docs/' + d.file + ') · ' + bytes(size) + more);
  }
  llms.push('');

  llms.push('## Optional');
  llms.push('');
  llms.push('- [Repositorio](https://github.com/ete-okkk/GTABridge)');
  llms.push('- [Web navegable](' + BASE + ')');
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
    ['<id>.md (páginas)', rendered.reduce(function (a, r) { return a + Buffer.byteLength(r.md, 'utf8'); }, 0)],
    ['api/ (446 tipos)', apiBytes],
    ['docs/ (copia)', docsIndex.reduce(function (a, d) {
      return a + d.parts.reduce(function (x, p) { return x + p.size; }, 0);
    }, 0)]
  ];
  console.log('GTABridge — documentación en texto');
  console.log('  base      ' + BASE);
  console.log('  páginas   ' + rendered.length + ' de contenido');
  console.log('  api       ' + (api ? api.types.length + ' tipos' : 'omitida'));
  console.log('  docs      ' + docsIndex.length + ' guías internas');
  for (const [name, size] of sizes) console.log('  ' + name.padEnd(22) + bytes(size));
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
