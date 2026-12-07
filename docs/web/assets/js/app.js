/* =====================================================================
   GTABridge — Documentación local
   App: barra lateral, router por hash, render, búsqueda y copiar código.
   ===================================================================== */
(function () {
  var Docs = window.GTABridgeDocs;

  /* En páginas estáticas build-static.js deja el id en GTABRIDGE_STATIC y el
     prefijo hasta la raíz en GTABRIDGE_BASE ('' en la portada, '../' en
     /quickstart/, '../../' en /api/CFont/). En la SPA antigua valen '' y se
     usan las rutas por hash. */
  var STATIC = window.GTABRIDGE_STATIC || '';
  var SITE_BASE = window.GTABRIDGE_BASE || '';
  var LANG = Docs.lang || 'es';
  var LANG_PREFIX = Docs.langPrefix || '';
  var UI = Docs.ui;

  var contentEl, navEl, sidebarEl, searchInput, searchResultsEl, menuBtn;

  /* ---------------------------------------------------------- Navegación */
  function pagesOfGroup(groupId) {
    var list = [];
    for (var i = 0; i < Docs.pages.length; i++) {
      if (Docs.pages[i].group === groupId) list.push(Docs.pages[i]);
    }
    list.sort(function (a, b) {
      var oa = (a.order == null) ? 9999 : a.order;
      var ob = (b.order == null) ? 9999 : b.order;
      return oa - ob;
    });
    return list;
  }

  function groupTitle(id) {
    for (var i = 0; i < Docs.groups.length; i++) {
      if (Docs.groups[i].id === id) return Docs.groups[i].title;
    }
    return id;
  }

  /* Ruta real de una página (build-static.js): /quickstart/, /api/CFont/,
     /api/ y / para la portada. En inglés todo cuelga de /en/. */
  function langPath(page) {
    if (!page || page.id === 'home') return '';
    if (page.api) return page.id === 'api-index' ? 'api/' : 'api/' + page.id + '/';
    return page.id + '/';
  }

  function pagePath(page) {
    return LANG_PREFIX + langPath(page);
  }

  function pageHref(id, anchor) {
    var page = Docs.byId(id);
    if (!page) return null;
    if (STATIC) return SITE_BASE + pagePath(page) + (anchor ? '#' + anchor : '');
    return '#/' + id + (anchor ? '@' + anchor : '');
  }

  /* Enlace a la misma página en el otro idioma. En estático es una ruta real;
     en la SPA obliga a recargar, porque el registro es de un solo idioma. */
  function langHref(id) {
    var page = Docs.byId(id);
    if (!page) return null;
    var other = LANG === 'en' ? '' : 'en/';
    if (STATIC) return SITE_BASE + other + langPath(page);
    return (LANG === 'en' ? '' : 'en/') + (page.id === 'home' ? '' : page.id + '/');
  }

  function markdownHref(page) {
    var path = page.api
      ? (page.id === 'api-index' ? 'api/index.md' : 'api/' + page.id + '.md')
      : (page.id === 'home' ? 'index.md' : page.id + '.md');
    return SITE_BASE + LANG_PREFIX + path;
  }

  /* El body conserva sus enlaces #/id (vienen de content/*.js y api.js). En
     una página estática se reescriben al renderizar para que un usuario con
     JS también navegue por las URLs reales y no vuelva al router por hash. */
  function rewriteInternalLinks(root) {
    if (!STATIC || !root) return;
    var links = root.querySelectorAll('a[href^="#/"]');
    for (var i = 0; i < links.length; i++) {
      var m = /^#\/([^@]*)(?:@(.*))?$/.exec(links[i].getAttribute('href'));
      if (!m) continue;
      var target = pageHref(m[1] || 'home', m[2]);
      if (target) links[i].setAttribute('href', target);
    }
  }

  function buildNav() {
    var html = '';
    for (var g = 0; g < Docs.groups.length; g++) {
      var grp = Docs.groups[g];
      var pages = pagesOfGroup(grp.id);
      if (!pages.length) continue;

      html += '<div class="nav-group"><div class="nav-group-title">' +
        Docs.escapeHtml(grp.title) + '</div><ul class="nav-list">';
      for (var i = 0; i < pages.length; i++) {
        if (pages[i].nav === false) continue;   // páginas de clase: solo por búsqueda/índice
        html += '<li><a class="nav-link" href="' + (pageHref(pages[i].id) || '#/' + pages[i].id) +
          '" data-id="' + pages[i].id + '">' + Docs.escapeHtml(pages[i].title) + '</a></li>';
      }
      html += '</ul></div>';
    }
    navEl.innerHTML = html;
  }

  function setActive(id) {
    var links = navEl.querySelectorAll('.nav-link');
    for (var i = 0; i < links.length; i++) {
      links[i].classList.toggle('active', links[i].getAttribute('data-id') === id);
    }
  }

  /* -------------------------------------------------------------- Render */
  function currentRoute() {
    var h = location.hash.replace(/^#\/?/, '');
    var at = h.indexOf('@');
    var id = at >= 0 ? h.slice(0, at) : h;
    var anchor = at >= 0 ? h.slice(at + 1) : '';
    var fallback = (Docs.homeId && Docs.byId(Docs.homeId)) ? Docs.homeId : (Docs.pages[0] && Docs.pages[0].id);
    return { id: id || fallback, anchor: anchor };
  }

  /* Enlace al espejo en Markdown de la página (tools/gen-text.js). Es lo que
     permite a un chatbot o a un crawler leer la página sin ejecutar JS. */
  function addMarkdownLink(page) {
    if (!page || !page.id) return;
    var href = markdownHref(page);
    var art = contentEl.querySelector('.doc');
    if (!art) return;
    var p = document.createElement('p');
    p.className = 'muted small md-link';
    var a = document.createElement('a');
    a.href = href;
    a.textContent = UI.markdown;
    p.appendChild(a);
    art.appendChild(p);
  }

  function updateLangSwitch(page) {
    var link = document.getElementById('langSwitch');
    if (!link) return;
    var href = page ? langHref(page.id) : null;
    if (href) link.setAttribute('href', href);
    if (STATIC && window.GTABRIDGE_LANG_PAIR === false) {
      link.hidden = true;
    }
  }

  function render(id, anchor) {
    var page = Docs.byId(id) || Docs.pages[0];
    if (!page) {
      contentEl.innerHTML = '<article class="doc"><h1>' + Docs.escapeHtml(UI.noPages) + '</h1>' +
        '<p class="muted">' + Docs.escapeHtml(UI.register) +
        ' <code>GTABridgeDocs.page({...})</code>.</p></article>';
      return;
    }
    contentEl.innerHTML = '<article class="doc">' +
      page.body.replace(/\{\{REL\}\}/g, '') + '</article>';
    rewriteInternalLinks(contentEl);
    addMarkdownLink(page);
    Docs.highlightAll(contentEl);
    wrapTables();
    bindCopyButtons();
    setActive(page.nav === false ? 'api-index' : page.id);
    document.title = page.title + ' — GTABridge';
    updateLangSwitch(page);
    closeMobileNav();

    if (anchor) {
      var el = document.getElementById(anchor);
      if (el) { el.scrollIntoView(); return; }
    }
    window.scrollTo(0, 0);
  }

  function route() {
    var r = currentRoute();
    render(r.id, r.anchor);
  }

  /* ------------------------------------------------------- Copiar código */
  function wrapTables() {
    var tables = contentEl.querySelectorAll('.doc table');
    for (var i = 0; i < tables.length; i++) {
      var t = tables[i];
      if (t.parentNode && t.parentNode.className === 'table-scroll') continue;
      var wrap = document.createElement('div');
      wrap.className = 'table-scroll';
      t.parentNode.insertBefore(wrap, t);
      wrap.appendChild(t);
    }
  }

  function bindCopyButtons() {
    var pres = contentEl.querySelectorAll('pre.code');
    for (var i = 0; i < pres.length; i++) {
      (function (pre) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'copy-btn';
        btn.textContent = UI.copy;
        btn.addEventListener('click', function () {
          var code = pre.querySelector('code');
          copyText(code ? code.textContent : '');
          btn.textContent = UI.copied;
          setTimeout(function () { btn.textContent = UI.copy; }, 1200);
        });
        pre.appendChild(btn);
      })(pres[i]);
    }
  }

  function copyText(text) {
    if (navigator.clipboard && window.isSecureContext) {
      navigator.clipboard.writeText(text);
      return;
    }
    var ta = document.createElement('textarea');
    ta.value = text;
    ta.setAttribute('readonly', '');
    ta.style.position = 'fixed';
    ta.style.top = '-1000px';
    document.body.appendChild(ta);
    ta.select();
    try { document.execCommand('copy'); } catch (e) { /* ignore */ }
    document.body.removeChild(ta);
  }

  /* ------------------------------------------------------------ Búsqueda */
  var index = [];

  function buildIndex() {
    index = [];
    for (var i = 0; i < Docs.pages.length; i++) {
      var p = Docs.pages[i];
      index.push({
        id: p.id,
        title: p.title,
        group: p.group,
        tags: (p.tags || []).join(' '),
        text: p.searchText
          ? p.searchText
          : (Docs.stripTags(p.body) + ' ' + (p.summary || '')).toLowerCase()
      });
    }
  }

  function search(query) {
    query = String(query || '').trim().toLowerCase();
    if (!query) return [];
    var terms = query.split(/\s+/);
    var out = [];

    // Páginas
    for (var i = 0; i < index.length; i++) {
      var it = index[i];
      var title = it.title.toLowerCase();
      var tags = it.tags.toLowerCase();
      var score = 0, ok = true;
      for (var t = 0; t < terms.length; t++) {
        var term = terms[t];
        var inTitle = title.indexOf(term) >= 0;
        var inTags = tags.indexOf(term) >= 0;
        var inText = it.text.indexOf(term) >= 0;
        if (!inTitle && !inTags && !inText) { ok = false; break; }
        score += inTitle ? 6 : 0;
        score += inTags ? 4 : 0;
        score += inText ? 1 : 0;
      }
      if (ok) out.push({ score: score, id: it.id, title: it.title, group: it.group, sub: groupTitle(it.group) });
    }

    // Miembros de clase (CFont.PrintString, etc.)
    if (Docs.apiSearch) {
      for (var a = 0; a < Docs.apiSearch.length; a++) {
        var e = Docs.apiSearch[a];
        var label = e.label.toLowerCase();
        var mscore = 0, mok = true;
        for (var k = 0; k < terms.length; k++) {
          var mt = terms[k];
          var inLabel = label.indexOf(mt) >= 0;
          var inText = e.text.indexOf(mt) >= 0;
          if (!inLabel && !inText) { mok = false; break; }
          mscore += inLabel ? 8 : 1;
        }
        if (mok) out.push({ score: mscore, id: e.id, anchor: e.anchor, title: e.label, group: 'clases', sub: e.kind });
      }
    }

    out.sort(function (a, b) { return b.score - a.score; });
    return out.slice(0, 14);
  }

  function renderSearchResults(list) {
    if (!list.length) {
      searchResultsEl.innerHTML = '<div class="sr-empty">' + Docs.escapeHtml(UI.noResults) + '</div>';
      searchResultsEl.hidden = false;
      return;
    }
    var html = '';
    for (var i = 0; i < list.length; i++) {
      var it = list[i];
      var href = pageHref(it.id, it.anchor);
      if (!href) continue;
      html += '<a class="sr-item" href="' + href + '">' +
        '<span class="sr-title">' + Docs.escapeHtml(it.title) + '</span>' +
        '<span class="sr-group">' + Docs.escapeHtml(it.sub || groupTitle(it.group)) + '</span></a>';
    }
    searchResultsEl.innerHTML = html;
    searchResultsEl.hidden = false;
  }

  function closeSearch() {
    if (searchResultsEl) searchResultsEl.hidden = true;
  }

  /* --------------------------------------------------------- Nav móvil */
  function toggleMobileNav() { document.body.classList.toggle('nav-open'); }
  function closeMobileNav() { document.body.classList.remove('nav-open'); }

  /* ----------------------------------------------------------------- Init */
  function init() {
    contentEl = document.getElementById('content');
    navEl = document.getElementById('nav');
    sidebarEl = document.getElementById('sidebar');
    searchInput = document.getElementById('searchInput');
    searchResultsEl = document.getElementById('searchResults');
    menuBtn = document.getElementById('menuBtn');

    if (searchInput) {
      searchInput.setAttribute('placeholder', UI.search);
      searchInput.setAttribute('aria-label', UI.searchAria);
    }
    if (menuBtn) menuBtn.setAttribute('aria-label', UI.menu);
    if (STATIC && window.GTABRIDGE_LANG_PAIR === false) {
      var switchEl = document.getElementById('langSwitch');
      if (switchEl) switchEl.hidden = true;
    }

    buildIndex();

    /* En una página estática el HTML ya trae contenido y navegación. Se
       hidrata desde el registro (para que el contenido no se quede viejo si
       editas content/*.js) y se respeta un ancla normal (#PrintString). Si la
       URL trae un hash de la aplicación (#/...), se usa el router de siempre. */
    if (STATIC && !/^#\//.test(location.hash)) {
      render(STATIC, location.hash.replace(/^#/, ''));
    } else {
      buildNav();
      route();
    }

    window.addEventListener('hashchange', route);

    if (menuBtn) menuBtn.addEventListener('click', toggleMobileNav);

    if (searchInput) {
      searchInput.addEventListener('input', function () {
        var q = searchInput.value;
        if (!q.trim()) { closeSearch(); return; }
        renderSearchResults(search(q));
      });
      searchInput.addEventListener('focus', function () {
        if (searchInput.value.trim()) renderSearchResults(search(searchInput.value));
      });
    }

    if (searchResultsEl) {
      searchResultsEl.addEventListener('click', function () {
        closeSearch();
        searchInput.value = '';
      });
    }

    document.addEventListener('click', function (e) {
      var el = e.target;
      while (el && el !== document) {
        if (el.className && String(el.className).indexOf('search') >= 0) return;
        el = el.parentNode;
      }
      closeSearch();
    });

    document.addEventListener('keydown', function (e) {
      if (e.key === '/' && document.activeElement !== searchInput) {
        e.preventDefault();
        if (searchInput) searchInput.focus();
      } else if (e.key === 'Escape') {
        closeSearch();
        if (searchInput) searchInput.blur();
      }
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
