/* =====================================================================
   GTABridge — Documentación local
   Núcleo: configuración, registro de páginas y utilidades.
   No depende de nada externo.
   ===================================================================== */
(function () {
  /* Se expone como window.GTABridgeDocs y, además, como window.Docs: los ficheros
     de contenido usan `${Docs.csharp`...`}` dentro de plantillas, y eso necesita
     que `Docs` sea un global real (no basta con la variable local). */
  var Docs = (window.Docs = window.GTABridgeDocs = window.GTABridgeDocs || {});

  Docs.version = '0.1.0';

  /* Página que se muestra cuando la URL no lleva hash. Debe existir una página
     con este id (content/home.js); si no, app.js cae a la primera registrada. */
  Docs.homeId = 'home';

  /* Orden de los grupos en la barra lateral. Añade aquí los que necesites;
     un grupo sin páginas no se muestra. */
  Docs.groups = [
    { id: 'inicio',     title: 'Inicio' },
    { id: 'empezar',    title: 'Empezar' },
    { id: 'guias',      title: 'Guías' },
    { id: 'clases',     title: 'Referencia API' },
    { id: 'referencia', title: 'Guías de subsistema' },
    { id: 'ejemplos',   title: 'Ejemplos' },
    { id: 'recetas',    title: 'Recetas y snippets' },
    { id: 'internals',  title: 'Internals' }
  ];

  Docs.pages = [];

  /**
   * Registra una página.
   * @param {Object} p
   * @param {string} p.id       Identificador único (aparece en la URL: #/id).
   * @param {string} p.group    id de grupo (Docs.groups).
   * @param {string} p.title    Título en la barra lateral y en la pestaña.
   * @param {string} [p.summary]Resumen corto (opcional).
   * @param {string[]} [p.tags] Palabras clave para la búsqueda.
   * @param {number} [p.order]  Orden dentro del grupo (menor = antes).
   * @param {string} p.body     HTML del contenido.
   */
  Docs.page = function (p) {
    if (!p || !p.id) throw new Error('GTABridgeDocs.page: falta "id"');
    if (!p.title) throw new Error('GTABridgeDocs.page(' + p.id + '): falta "title"');
    Docs.pages.push(p);
    return p;
  };

  Docs.byId = function (id) {
    for (var i = 0; i < Docs.pages.length; i++) {
      if (Docs.pages[i].id === id) return Docs.pages[i];
    }
    return null;
  };

  Docs.escapeHtml = function (s) {
    return String(s)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;');
  };

  Docs.stripTags = function (html) {
    var d = document.createElement('div');
    d.innerHTML = html || '';
    return (d.textContent || d.innerText || '').replace(/\s+/g, ' ').trim();
  };

  /**
   * Devuelve el markup de un bloque de código. El resaltado lo aplica app.js
   * tras renderizar (lee el textContent, así que aquí se escapa el HTML).
   */
  Docs.code = function (lang, src) {
    var text = String(src == null ? '' : src)
      .replace(/^\n/, '')
      .replace(/\s+$/, '');
    // En bash/text/xml las barras invertidas se escriben dobles por comodidad de edición;
    // se colapsan a una sola (en C# NO, porque "\\" es parte del literal).
    if ((lang || 'csharp') !== 'csharp') text = text.replace(/\\\\/g, '\\');
    return '<pre class="code"><code data-lang="' + (lang || 'csharp') + '">' +
      Docs.escapeHtml(text) + '</code></pre>';
  };

  /** Igual que Docs.code pero sin recortar (útil para bloques con sangría intencionada). */
  Docs.raw = function (lang, src) {
    return '<pre class="code"><code data-lang="' + (lang || 'text') + '">' +
      Docs.escapeHtml(String(src == null ? '' : src)) + '</code></pre>';
  };

  /**
   * Helper de plantilla para bloques de código. Uso:
   *   ${Docs.csharp`var x = "C:\ruta\n";`}
   * Usa String.raw internamente, así que las barras invertidas y comillas se
   * escriben tal cual (sin escapes). Admite interpolación ${expr}.
   */
  function makeCodeTag(lang) {
    return function (strings) {
      var raw = strings.raw || strings;
      var src = '';
      for (var i = 0; i < raw.length; i++) {
        src += raw[i];
        if (i + 1 < arguments.length) src += arguments[i + 1];
      }
      return Docs.code(lang, src);
    };
  }
  Docs.csharp = makeCodeTag('csharp');
  Docs.bash   = makeCodeTag('bash');
  Docs.text   = makeCodeTag('text');
  Docs.xml    = makeCodeTag('xml');

  /** Callout con título opcional. kind = info | tip | warn | danger */
  Docs.callout = function (kind, title, html) {
    return '<div class="callout ' + kind + '">' +
      (title ? '<span class="callout-title">' + Docs.escapeHtml(title) + '</span>' : '') +
      html + '</div>';
  };
})();
