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

  Docs.version = '0.2.0';

  /* Idioma de la página. Lo fija build-static.js en cada HTML con
     window.GTABRIDGE_LANG; en la SPA antigua se deduce de <html lang>. */
  Docs.lang = (function () {
    var lang = window.GTABRIDGE_LANG;
    if (!lang && document.documentElement && document.documentElement.lang) {
      lang = document.documentElement.lang;
    }
    return String(lang || 'es').toLowerCase().slice(0, 2) === 'en' ? 'en' : 'es';
  })();

  /* Prefijo del idioma dentro del sitio: '' en la raíz y 'en/' en /en/. */
  Docs.langPrefix = Docs.lang === 'en' ? 'en/' : '';
  Docs.otherLang = Docs.lang === 'en' ? 'es' : 'en';

  /* Página que se muestra cuando la URL no lleva hash. Debe existir una página
     con este id (content/home.js); si no, app.js cae a la primera registrada. */
  Docs.homeId = 'home';

  /* Orden de los grupos en la barra lateral. Añade aquí los que necesites;
     un grupo sin páginas no se muestra. Los ids no se traducen: son la clave
     que comparten las páginas de ambos idiomas. */
  var GROUPS = {
    es: [
      { id: 'inicio',     title: 'Inicio' },
      { id: 'empezar',    title: 'Empezar' },
      { id: 'guias',      title: 'Guías' },
      { id: 'clases',     title: 'Referencia API' },
      { id: 'referencia', title: 'Guías de subsistema' },
      { id: 'recetas',    title: 'Recetas y snippets' },
      { id: 'internals',  title: 'Internals' }
    ],
    en: [
      { id: 'inicio',     title: 'Home' },
      { id: 'empezar',    title: 'Getting started' },
      { id: 'guias',      title: 'Guides' },
      { id: 'clases',     title: 'API reference' },
      { id: 'referencia', title: 'Subsystem guides' },
      { id: 'recetas',    title: 'Recipes and snippets' },
      { id: 'internals',  title: 'Internals' }
    ]
  };

  Docs.groups = GROUPS[Docs.lang];

  /* Textos del armazón (shell, navegación y búsqueda). El contenido de cada
     página vive en content/ (español) y content/en/ (inglés). */
  Docs.ui = {
    es: {
      menu: 'Mostrar u ocultar menú',
      docs: 'Documentación',
      nav: 'Navegación',
      search: 'Buscar clases, funciones, guías…',
      searchAria: 'Buscar',
      ai: 'Documentación en texto para IA: índice en llms.txt. Versión Markdown de esta página: ',
      noscript: 'Esta página es estática: el contenido se puede leer sin JavaScript. La búsqueda y el filtro de la referencia API necesitan JavaScript.',
      copy: 'Copiar',
      copied: '¡Copiado!',
      noResults: 'Sin resultados',
      markdown: 'Ver esta página como Markdown',
      noPages: 'Sin páginas',
      register: 'Registra páginas con',
      langSwitch: 'English',
      langSwitchAria: 'Ver esta página en inglés'
    },
    en: {
      menu: 'Show or hide menu',
      docs: 'Documentation',
      nav: 'Navigation',
      search: 'Search classes, functions, guides…',
      searchAria: 'Search',
      ai: 'Documentation as text for AI: index in llms.txt. Markdown version of this page: ',
      noscript: 'This page is static: the content can be read without JavaScript. Search and the API reference filter need JavaScript.',
      copy: 'Copy',
      copied: 'Copied!',
      noResults: 'No results',
      markdown: 'View this page as Markdown',
      noPages: 'No pages',
      register: 'Register pages with',
      langSwitch: 'Español',
      langSwitchAria: 'View this page in Spanish'
    }
  }[Docs.lang];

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
    if (!p.lang) p.lang = Docs.lang;
    if (p.lang !== Docs.lang) {
      throw new Error('GTABridgeDocs.page(' + p.id + '): lang "' + p.lang +
        '" no coincide con la página "' + Docs.lang + '"');
    }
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
