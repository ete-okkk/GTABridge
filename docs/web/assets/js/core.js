/* =====================================================================
   GTABridge — Local documentation
   Core: configuration, page registry and utilities.
   It does not depend on anything external.
   ===================================================================== */
(function () {
  /* Exposed as window.GTABridgeDocs and, in addition, as window.Docs: the content
     files use `${Docs.csharp`...`}` inside templates, and that needs
     `Docs` to be a real global (a local variable is not enough). */
  var Docs = (window.Docs = window.GTABridgeDocs = window.GTABridgeDocs || {});

  Docs.version = '0.2.0';

  /* Language of the page. build-static.js sets it in each HTML with
     window.GTABRIDGE_LANG; in the old SPA it is inferred from <html lang>. */
  Docs.lang = (function () {
    var lang = window.GTABRIDGE_LANG;
    if (!lang && document.documentElement && document.documentElement.lang) {
      lang = document.documentElement.lang;
    }
    return String(lang || 'es').toLowerCase().slice(0, 2) === 'en' ? 'en' : 'es';
  })();

  /* Language prefix inside the site: '' at the root and 'en/' in /en/. */
  Docs.langPrefix = Docs.lang === 'en' ? 'en/' : '';
  Docs.otherLang = Docs.lang === 'en' ? 'es' : 'en';

  /* Page shown when the URL has no hash. A page with this id must exist
     (content/home.js); otherwise app.js falls back to the first registered one. */
  Docs.homeId = 'home';

  /* Order of the groups in the sidebar. Add the ones you need here; a group
     with no pages is not shown. The ids are not translated: they are the key
     shared by the pages of both languages. */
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

  /* Shell texts (shell, navigation and search). The content of each page
     lives in content/ (Spanish) and content/en/ (English). */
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
   * Registers a page.
   * @param {Object} p
   * @param {string} p.id       Unique identifier (shown in the URL: #/id).
   * @param {string} p.group    Group id (Docs.groups).
   * @param {string} p.title    Title in the sidebar and in the tab.
   * @param {string} [p.summary]Short summary (optional).
   * @param {string[]} [p.tags] Keywords for search.
   * @param {number} [p.order]  Order inside the group (lower = earlier).
   * @param {string} p.body     HTML of the content.
   */
  Docs.page = function (p) {
    if (!p || !p.id) throw new Error('GTABridgeDocs.page: missing "id"');
    if (!p.title) throw new Error('GTABridgeDocs.page(' + p.id + '): missing "title"');
    if (!p.lang) p.lang = Docs.lang;
    if (p.lang !== Docs.lang) {
      throw new Error('GTABridgeDocs.page(' + p.id + '): lang "' + p.lang +
        '" does not match the page "' + Docs.lang + '"');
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
   * Returns the markup of a code block. The highlighting is applied by app.js
   * after rendering (it reads the textContent, so the HTML is escaped here).
   */
  Docs.code = function (lang, src) {
    var text = String(src == null ? '' : src)
      .replace(/^\n/, '')
      .replace(/\s+$/, '');
    // In bash/text/xml the backslashes are written doubled for editing convenience;
    // they are collapsed to a single one (in C# NOT, because "\\" is part of the literal).
    if ((lang || 'csharp') !== 'csharp') text = text.replace(/\\\\/g, '\\');
    return '<pre class="code"><code data-lang="' + (lang || 'csharp') + '">' +
      Docs.escapeHtml(text) + '</code></pre>';
  };

  /** Same as Docs.code but without trimming (useful for blocks with intentional indentation). */
  Docs.raw = function (lang, src) {
    return '<pre class="code"><code data-lang="' + (lang || 'text') + '">' +
      Docs.escapeHtml(String(src == null ? '' : src)) + '</code></pre>';
  };

  /**
   * Template helper for code blocks. Usage:
   *   ${Docs.csharp`var x = "C:\path\n";`}
   * It uses String.raw internally, so backslashes and quotes are
   * written as-is (without escapes). It supports ${expr} interpolation.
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

  /** Callout with an optional title. kind = info | tip | warn | danger */
  Docs.callout = function (kind, title, html) {
    return '<div class="callout ' + kind + '">' +
      (title ? '<span class="callout-title">' + Docs.escapeHtml(title) + '</span>' : '') +
      html + '</div>';
  };
})();
