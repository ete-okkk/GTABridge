'use strict';
/* =====================================================================
   GTASDK.NET — Generador de la referencia API
   Parsea el código C# del SDK y emite docs/web/content/api-data.js con
   la información estructurada de cada tipo público (clase/struct/enum):
   resumen, miembros, firmas, parámetros y docs XML.

   Uso:  node docs/web/tools/gen-api.js
   ===================================================================== */

const fs = require('fs');
const path = require('path');

const WEB = path.resolve(__dirname, '..');
const ROOT = path.resolve(WEB, '..', '..');
const OUT = path.join(WEB, 'content', 'api-data.js');

const SOURCES = [
  { dir: 'GTASDKNET/Base', ns: 'GTASDK' },
  { dir: 'GTASDKNET/ViceCity', ns: 'GTASDK.ViceCity' },
  { dir: 'GTASDKNET/Generated/ViceCity', ns: 'GTASDK.ViceCity' }
];

/* ----------------------------------------------------------- utilidades */

function walk(dir, out) {
  out = out || [];
  let entries;
  try { entries = fs.readdirSync(dir, { withFileTypes: true }); }
  catch (e) { return out; }
  for (const e of entries) {
    const p = path.join(dir, e.name);
    if (e.isDirectory()) walk(p, out);
    else if (e.name.endsWith('.cs')) out.push(p);
  }
  return out;
}

/* Quita comentarios y neutraliza cadenas/caracteres para poder contar llaves.
   Conserva el número de líneas. */
function stripCode(src) {
  let out = '';
  let i = 0;
  const n = src.length;
  while (i < n) {
    const c = src[i];
    const c2 = src.substr(i, 2);
    if (c2 === '//') { while (i < n && src[i] !== '\n') i++; continue; }
    if (c2 === '/*') {
      i += 2;
      while (i < n && !(src[i] === '*' && src[i + 1] === '/')) { if (src[i] === '\n') out += '\n'; i++; }
      i += 2; continue;
    }
    if (c === '@' && src[i + 1] === '"') {
      out += '""'; i += 2;
      while (i < n) { if (src[i] === '"') { if (src[i + 1] === '"') { i += 2; continue; } i++; break; } if (src[i] === '\n') out += '\n'; i++; }
      continue;
    }
    if (c === '"') {
      out += '""'; i++;
      while (i < n) { if (src[i] === '\\') { i += 2; continue; } if (src[i] === '"') { i++; break; } i++; }
      continue;
    }
    if (c === "'") {
      out += "''"; i++;
      while (i < n) { if (src[i] === '\\') { i += 2; continue; } if (src[i] === "'") { i++; break; } i++; }
      continue;
    }
    out += c; i++;
  }
  return out;
}

function cleanXml(s) {
  return String(s).replace(/<[^>]+>/g, ' ').replace(/\s+/g, ' ').trim();
}

function parseXml(xml) {
  const out = { params: {} };
  if (!xml) return out;
  let m;
  m = /<summary>([\s\S]*?)<\/summary>/.exec(xml); if (m) out.summary = cleanXml(m[1]);
  m = /<remarks>([\s\S]*?)<\/remarks>/.exec(xml); if (m) out.remarks = cleanXml(m[1]);
  m = /<returns>([\s\S]*?)<\/returns>/.exec(xml); if (m) out.returns = cleanXml(m[1]);
  m = /<value>([\s\S]*?)<\/value>/.exec(xml); if (m) out.value = cleanXml(m[1]);
  const re = /<param\s+name="([^"]+)"\s*>([\s\S]*?)<\/param>/g;
  let pm;
  while ((pm = re.exec(xml))) out.params[pm[1]] = cleanXml(pm[2]);
  return out;
}

/* Recoge el bloque de comentarios inmediatamente encima de la línea idx. */
function docsAbove(lines, idx) {
  const xml = [], note = [];
  let j = idx - 1;
  let sawAttr = false;
  while (j >= 0) {
    const t = lines[j].trim();
    if (t === '') { if (sawAttr) { j--; continue; } break; }
    if (t.startsWith('[')) { sawAttr = true; j--; continue; }
    if (t.startsWith('///')) { xml.unshift(t.replace(/^\/\/\/\s?/, '')); j--; continue; }
    if (t.startsWith('//')) { note.unshift(t.replace(/^\/\/\s?/, '')); j--; continue; }
    break;
  }
  return { xml: xml.join('\n'), note: note.join('\n') };
}

/* Acumula una declaración desde la línea start hasta encontrar { ; o => a nivel 0.
   Devuelve { text, term } (text NO incluye el terminador). */
function collectDeclaration(lines, start) {
  let text = '';
  let depth = 0;
  for (let i = start; i < lines.length && i < start + 12; i++) {
    const raw = lines[i];
    for (let k = 0; k < raw.length; k++) {
      const c = raw[k];
      if (c === '(') { depth++; text += c; continue; }
      if (c === ')') { depth--; text += c; continue; }
      if (depth === 0 && (c === '{' || c === ';')) return { text: text.trim(), term: c };
      if (depth === 0 && c === '=' && raw[k + 1] === '>') return { text: text.trim(), term: '=>' };
      text += c;
    }
    text += ' ';
  }
  return { text: text.trim(), term: ';' };
}

/* Divide parámetros por comas de nivel superior. */
function splitParams(s) {
  const out = [];
  let depth = 0, cur = '';
  for (let i = 0; i < s.length; i++) {
    const c = s[i];
    if (c === '<' || c === '(' || c === '[') depth++;
    else if (c === '>' || c === ')' || c === ']') depth--;
    if (c === ',' && depth === 0) { out.push(cur.trim()); cur = ''; continue; }
    cur += c;
  }
  if (cur.trim()) out.push(cur.trim());
  return out.filter(Boolean);
}

function parseParam(p) {
  p = p.replace(/\s*=\s*[^=].*$/, '').trim();          // quita valor por defecto
  const mods = [];
  let rest = p;
  let m;
  while ((m = /^(ref|out|in|params|this)\s+/.exec(rest))) { mods.push(m[1]); rest = rest.slice(m[0].length); }
  const parts = rest.split(/\s+/);
  const name = parts.length > 1 ? parts.pop() : '';
  const type = parts.join(' ');
  return { name, type, mods };
}

/* --------------------------------------------------------------- parser */

function analyzeFile(file, defaultNs) {
  const src = fs.readFileSync(file, 'utf8');
  const lines = src.split(/\r?\n/);
  const stripped = stripCode(src).split(/\r?\n/);
  const relPath = path.relative(ROOT, file).replace(/\\/g, '/');

  const types = [];
  const stack = [];
  let depth = 0;
  let ns = defaultNs;

  const RE_NS = /^\s*namespace\s+([A-Za-z0-9_.]+)/;
  const RE_TYPE = /^\s*(?:(?:public|internal|protected|private)\s+)?((?:(?:static|sealed|abstract|partial|readonly|unsafe)\s+)*)(class|struct|enum|interface)\s+([A-Za-z_]\w*)\s*(?::\s*([^{]+))?/;
  const RE_MEMBER = /^\s*(public|protected)\s+/;

  for (let i = 0; i < stripped.length; i++) {
    const line = stripped[i];

    const mn = RE_NS.exec(line);
    if (mn) ns = mn[1];

    const tm = RE_TYPE.exec(line);
    if (tm) {
      const mods = tm[1].trim();
      const kind = tm[2];
      const name = tm[3];
      const base = tm[4] ? tm[4].trim().replace(/\s*where\b.*$/, '') : null;
      const docs = parseXml(docsAbove(lines, i).xml);
      const note = docsAbove(lines, i).note;
      const t = {
        id: name, name, kind, mods, ns,
        base: base && !/^I[A-Z]/.test(base) ? base : (base || null),
        summary: docs.summary || '',
        remarks: docs.remarks || '',
        file: relPath,
        line: i + 1,
        members: [],
        enumValues: [],
        size: null
      };
      types.push(t);
      stack.push({ type: t, depth: depth });
    }

    // Miembro directo de un tipo (profundidad = tipo + 1)
    if (!tm && stack.length && depth === stack[stack.length - 1].depth + 1 && RE_MEMBER.test(line)) {
      const t = stack[stack.length - 1].type;
      const decl = collectDeclaration(stripped, i);
      const d = docsAbove(lines, i);
      const doc = parseXml(d.xml);
      const member = buildMember(decl, t, doc, d.note);
      if (member) {
        if (member.kind === 'property' && decl.term === '{') {
          const hasSet = propertyHasSet(stripped, i);
          member.accessors = hasSet ? 'get; set;' : 'get;';
          member.sig = member.sig.replace(/\{.*\}$/, '{ ' + member.accessors + ' }');
        }
        t.members.push(member);
        if (member.kind === 'field' && member.name === '_Size' && member.init) t.size = member.init;
      }
    }

    // enum: valores
    if (stack.length && stack[stack.length - 1].type.kind === 'enum'
        && depth === stack[stack.length - 1].depth + 1) {
      const em = /^\s*([A-Za-z_]\w*)\s*(?:=\s*([^,;]+?))?\s*[,;]?/.exec(line);
      if (em && !RE_MEMBER.test(line)) {
        const d = docsAbove(lines, i);
        stack[stack.length - 1].type.enumValues.push({
          name: em[1],
          value: em[2] ? em[2].trim() : null,
          summary: parseXml(d.xml).summary || ''
        });
      }
    }

    for (let k = 0; k < line.length; k++) {
      if (line[k] === '{') depth++;
      else if (line[k] === '}') { depth--; if (stack.length && depth <= stack[stack.length - 1].depth) stack.pop(); }
    }
  }

  return types;
}

/* ¿La propiedad (cuyo cuerpo empieza en/después de start) tiene setter? */
function propertyHasSet(lines, start) {
  let depth = 0, seen = false, body = '';
  for (let i = start; i < lines.length && i < start + 25; i++) {
    for (let k = 0; k < lines[i].length; k++) {
      const c = lines[i][k];
      if (c === '{') { depth++; seen = true; continue; }
      if (c === '}') { depth--; if (seen && depth === 0) return /\bset\b/.test(body); continue; }
      if (seen) body += c;
    }
    if (seen) body += ' ';
  }
  return /\bset\b/.test(body);
}

function buildMember(decl, type, doc, note) {
  const raw = decl.text;
  const term = decl.term;
  const d = raw.trim();

  if (/\bdelegate\b/.test(d)) {
    return { kind: 'delegate', name: (/([A-Za-z_]\w*)\s*\(/.exec(d) || [, ''])[1], sig: d + ';', isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', note };
  }
  if (/\bevent\b/.test(d)) {
    const m = /\bevent\s+([\w.<>\[\]]+)\s+([A-Za-z_]\w*)/.exec(d);
    return { kind: 'event', name: m ? m[2] : '', type: m ? m[1] : '', sig: d + ';', isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', note };
  }

  const paren = d.indexOf('(');
  // Primer '=' de asignación a nivel 0 (no ==, =>, <=, >=, !=)
  let firstEq = -1;
  for (let k = 0; k < d.length; k++) {
    if (d[k] !== '=') continue;
    const prev = d[k - 1], next = d[k + 1];
    if (next === '=' || next === '>' || prev === '=' || prev === '<' || prev === '>' || prev === '!') continue;
    firstEq = k; break;
  }
  const isMethod = paren >= 0 && (firstEq < 0 || paren < firstEq);
  if (isMethod) {
    const before = d.slice(0, paren).trim();
    const nm = /([A-Za-z_]\w*)$/.exec(before);
    let name = nm ? nm[1] : '';
    let retType = before.slice(0, before.length - name.length)
      .replace(/^(?:public|protected|private|internal|static|virtual|override|abstract|sealed|new|unsafe|async|extern|partial|implicit|explicit)\s+/g, '').trim();

    if (/\boperator\b/.test(before)) {
      const oi = before.indexOf('operator');
      retType = before.slice(0, oi).replace(/^(?:public|protected|private|internal|static|virtual|override|abstract|sealed|new|unsafe|async|extern|partial|implicit|explicit)\s+/g, '').trim();
      name = 'operator ' + before.slice(oi + 8).trim();
    } else if (/\bthis\b\s*$/.test(before)) {
      retType = before.replace(/\bthis\b\s*$/, '').replace(/^(?:public|protected|private|internal|static|virtual|override|abstract|sealed|new|unsafe|readonly|extern|partial)\s+/g, '').trim();
      name = 'this[]';
    }

    const close = d.lastIndexOf(')');
    const paramStr = close > paren ? d.slice(paren + 1, close) : d.slice(paren + 1);
    const params = splitParams(paramStr).map(parseParam);
    for (const p of params) p.summary = doc.params[p.name] || '';
    const isCtor = name === type.name;
    return {
      kind: isCtor ? 'constructor' : 'method',
      name, returns: isCtor ? '' : retType, params,
      sig: d + (term === ';' ? ';' : ''),
      isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', returnsDoc: doc.returns || '', note
    };
  }

  // Propiedad o campo
  const isProp = term === '=>' || term === '{';
  const m = /([A-Za-z_]\w*)\s*$/.exec(d);
  const name = m ? m[1] : '';
  const before = name ? d.slice(0, d.lastIndexOf(name)) : d;
  const type2 = before.replace(/^(?:public|protected|private|internal|static|virtual|override|abstract|sealed|new|readonly|const|unsafe|volatile)\s+/g, '').trim();

  if (isProp) {
    const hasSet = /\bset\b/.test(d);
    return {
      kind: 'property', name, type: type2,
      accessors: hasSet ? 'get; set;' : 'get;',
      sig: d + ' { ' + (hasSet ? 'get; set;' : 'get;') + ' }',
      isStatic: /\bstatic\b/.test(d), summary: doc.summary || '', valueDoc: doc.value || '', note
    };
  }

  const initM = /=\s*(.+)$/.exec(d);
  return {
    kind: 'field', name, type: type2,
    init: initM ? initM[1].trim() : null,
    sig: d + ';', isStatic: /\bstatic\b/.test(d), isConst: /\bconst\b/.test(d), isReadonly: /\breadonly\b/.test(d),
    summary: doc.summary || '', note
  };
}

/* --------------------------------------------------------------- main */

function main() {
  const byKey = new Map();
  const all = [];

  for (const s of SOURCES) {
    const dir = path.join(ROOT, s.dir);
    for (const file of walk(dir)) {
      let types;
      try { types = analyzeFile(file, s.ns); }
      catch (e) { console.error('ERROR ' + file + ': ' + e.message); continue; }
      for (const t of types) {
        const key = t.ns + '.' + t.name;
        if (byKey.has(key)) {
          // Clase partial: fusiona miembros y rellena huecos
          const prev = byKey.get(key);
          for (const m of t.members) prev.members.push(m);
          if (!prev.summary && t.summary) prev.summary = t.summary;
          if (!prev.remarks && t.remarks) prev.remarks = t.remarks;
          if (!prev.size && t.size) prev.size = t.size;
          if (!prev.base && t.base) prev.base = t.base;
          if (!prev.file) prev.file = t.file;
          continue;
        }
        byKey.set(key, t);
        all.push(t);
      }
    }
  }

  // Id único por página: nombre simple; si hay colisión entre namespaces, prefijo.
  const byName = new Map();
  for (const t of all) {
    if (!byName.has(t.name)) byName.set(t.name, []);
    byName.get(t.name).push(t);
  }
  for (const [name, list] of byName) {
    if (list.length > 1) {
      for (const t of list) t.id = t.ns.replace(/\./g, '-') + '-' + name;
    }
  }

  all.sort((a, b) => a.name.localeCompare(b.name));

  // Deduplica miembros repetidos (mismo tipo + nombre + nº de parámetros)
  for (const t of all) {
    const seen = new Set();
    t.members = t.members.filter(m => {
      const k = m.kind + '|' + m.name + '|' + ((m.params && m.params.length) || 0);
      if (seen.has(k)) return false;
      seen.add(k); return true;
    });
  }

  const data = {
    generatedAt: new Date().toISOString(),
    count: all.length,
    types: all
  };

  const header = '/* GENERADO por docs/web/tools/gen-api.js — NO editar a mano. */\n' +
    '(function () {\n  var D = (window.GTASDKDocs = window.GTASDKDocs || {});\n' +
    '  D.apiData = ' + JSON.stringify(data) + ';\n})();\n';
  fs.writeFileSync(OUT, header, 'utf8');

  const kinds = {};
  let members = 0;
  for (const t of all) { kinds[t.kind] = (kinds[t.kind] || 0) + 1; members += t.members.length; }
  console.log('Tipos: ' + all.length + '  (' + Object.keys(kinds).map(k => kinds[k] + ' ' + k).join(', ') + ')');
  console.log('Miembros: ' + members);
  console.log('Escrito: ' + path.relative(ROOT, OUT));
}

main();
