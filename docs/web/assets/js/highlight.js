/* =====================================================================
   GTABridge — Documentación local
   Resaltado de código C# (tokenizador mínimo, sin dependencias).
   ===================================================================== */
(function () {
  var Docs = window.GTABridgeDocs;

  var KEYWORDS = {};
  ('abstract as base bool break byte case catch char checked class const continue ' +
   'decimal default delegate do double else enum event explicit extern false finally ' +
   'fixed float for foreach goto if implicit in int interface internal is lock long ' +
   'namespace new null object operator out override params private protected public ' +
   'readonly ref return sbyte sealed short sizeof stackalloc static string struct ' +
   'switch this throw true try typeof uint ulong unchecked unsafe ushort using ' +
   'virtual void volatile while var get set value partial async await yield nameof')
    .split(' ').forEach(function (k) { KEYWORDS[k] = 1; });

  function esc(s) {
    return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  }
  function span(cls, t) { return '<span class="tok-' + cls + '">' + esc(t) + '</span>'; }

  function highlight(src) {
    var out = '';
    var i = 0, n = src.length;

    while (i < n) {
      var c = src[i];
      var c2 = src.substr(i, 2);

      // Block comment
      if (c2 === '/*') {
        var j = src.indexOf('*/', i + 2);
        j = (j < 0) ? n : j + 2;
        out += span('com', src.slice(i, j)); i = j; continue;
      }
      // Line comment
      if (c2 === '//') {
        var j = src.indexOf('\n', i);
        j = (j < 0) ? n : j;
        out += span('com', src.slice(i, j)); i = j; continue;
      }
      // Cadena verbatim @"..."
      if (c === '@' && src[i + 1] === '"') {
        var j = i + 2;
        while (j < n) {
          if (src[j] === '"') { if (src[j + 1] === '"') { j += 2; continue; } j++; break; }
          j++;
        }
        out += span('str', src.slice(i, j)); i = j; continue;
      }
      // Cadena normal
      if (c === '"') {
        var j = i + 1;
        while (j < n) {
          if (src[j] === '\\') { j += 2; continue; }
          if (src[j] === '"') { j++; break; }
          j++;
        }
        out += span('str', src.slice(i, j)); i = j; continue;
      }
      // Character literal
      if (c === "'") {
        var j = i + 1;
        while (j < n) {
          if (src[j] === '\\') { j += 2; continue; }
          if (src[j] === "'") { j++; break; }
          j++;
        }
        out += span('str', src.slice(i, j)); i = j; continue;
      }
      // Number (hex or decimal)
      if (c >= '0' && c <= '9') {
        var m = /^(0[xX][0-9a-fA-F]+|[0-9]+(\.[0-9]+)?([eE][+-]?[0-9]+)?[fFdDmMuUlL]*)/.exec(src.slice(i));
        out += span('num', m[0]); i += m[0].length; continue;
      }
      // Identificador / palabra clave / tipo
      if (/[A-Za-z_]/.test(c)) {
        var m = /^[A-Za-z_][A-Za-z0-9_]*/.exec(src.slice(i));
        var w = m[0];
        if (KEYWORDS[w]) out += span('kw', w);
        else if (/^[A-Z]/.test(w)) out += span('type', w);
        else out += span('ident', w);
        i += w.length; continue;
      }
      // Resto
      out += esc(c); i++;
    }
    return out;
  }

  Docs.highlight = highlight;

  Docs.highlightAll = function (root) {
    var nodes = (root || document).querySelectorAll('pre.code > code[data-lang="csharp"]');
    for (var k = 0; k < nodes.length; k++) {
      var el = nodes[k];
      // Skip re-highlighting if it was already done.
      if (el.getAttribute('data-hl') === '1') continue;
      el.innerHTML = highlight(el.textContent);
      el.setAttribute('data-hl', '1');
    }
  };
})();
