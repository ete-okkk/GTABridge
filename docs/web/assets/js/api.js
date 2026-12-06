/* =====================================================================
   GTABridge — Referencia API (renderizador)
   Convierte Docs.apiData (generado por tools/gen-api.js) en una página
   por tipo, más un índice. Sin dependencias.
   ===================================================================== */
(function () {
  var Docs = window.GTABridgeDocs;
  if (!Docs) return;
  if (!Docs.apiData) {
    /* api-data.js es generado y no se commitea: en GitHub Pages lo crea el workflow; en
       local hay que ejecutar tools/gen-api.js. Sin el, la web sigue funcionando salvo la API. */
    Docs.page({
      id: 'api-index',
      group: 'clases',
      title: 'Referencia API',
      order: 0,
      summary: 'Genera content/api-data.js para ver la referencia de clases.',
      tags: ['api', 'referencia', 'generar'],
      body: '<h1>Referencia API</h1>' +
        '<p>Falta <code>docs/web/content/api-data.js</code>. Es un fichero generado y no se ' +
        'commitea: en la web publicada lo crea la CI y en local se genera con:</p>' +
        Docs.bash`node docs/web/tools/gen-api.js` +
        '<p>Despues recarga esta pagina.</p>'
    });
    return;
  }

  var TYPES = Docs.apiData.types;
  var BY_NAME = {};
  for (var bi = 0; bi < TYPES.length; bi++) BY_NAME[TYPES[bi].name] = TYPES[bi];

  /* ------------------------------------------------------------ helpers */
  function esc(s) { return Docs.escapeHtml(s == null ? '' : String(s)); }

  function code(src) { return Docs.code('csharp', src); }

  /* Ejemplos curados para las clases más usadas (se muestran en su página). */
  var EXAMPLES = {
    CFont:
      '// Dibujar texto encima del HUD (desde GameEvents.DrawHud)\n' +
      'CFont.SetBackgroundOff();\n' +
      'CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);\n' +
      'CFont.SetScale(1.0f, 1.8f);\n' +
      'var blanco = new CRGBA(255, 255, 255, 255);\n' +
      'CFont.SetColor(ref blanco);\n' +
      'CFont.PrintString(40, 60, "GTABridge");\n' +
      '\n' +
      '// Medir (sentence: true para la linea completa)\n' +
      'float w = CFont.GetStringWidth("GTABridge", true);\n' +
      'CFont.PrintString((CScreen.Width - w) / 2, 90, "centrado");',
    CSprite2d:
      '// Rectangulo relleno (misma funcion que usa el juego para los subtitulos)\n' +
      'var c = new CRGBA(20, 190, 210, 110);\n' +
      'CSprite2d.DrawRect(100, 100, 200, 60, ref c);   // x, y, ancho, alto\n' +
      '\n' +
      '// Poligono (p. ej. radar rotado)\n' +
      'CSprite2d.DrawConvexPolygon(points, ref c);',
    CScreen:
      'float s = CScreen.Height / 448.0f;     // escala respecto a la referencia de VC\n' +
      'float cx = CScreen.CenterX, cy = CScreen.CenterY;',
    CWorld:
      'CWorld.Add(veh);                        // registrar en el mundo\n' +
      'CWorld.Remove(veh);                     // quitarlo\n' +
      'float z = CWorld.FindGroundZForCoord(x, y);\n' +
      '\n' +
      'CVector a = pedA.Placement.pos, b = pedB.Placement.pos;\n' +
      'bool clear = CWorld.GetIsLineOfSightClear(ref a, ref b,\n' +
      '    true, true, true, true, true, false, false);',
    CVehicle:
      '// Crea SIEMPRE la subclase correcta (coche/moto/barco/heli/avion)\n' +
      'CVehicle v = CVehicle.Create(210, 1);   // 210 = "comet"\n' +
      'v.Placement.pos = new CVector(x, y, z + 1);\n' +
      'CWorld.Add(v);',
    CModelInfo:
      'int id;\n' +
      'CBaseModelInfo mi = CModelInfo.GetModelInfo("comet", out id);\n' +
      'if (mi != null && CModelInfo.IsVehicleModel(id))\n' +
      '{\n' +
      '    var vm = (CVehicleModelInfo)mi;\n' +
      '    Console.WriteLine(vm.GameName + " rueda=" + vm.WheelSize);\n' +
      '}',
    CStreaming:
      'CStreaming.RequestModel(210, StreamingFlags.PriorityRequest);\n' +
      'CStreaming.LoadAllRequestedModels(true);\n' +
      'if (CStreaming.HasModelLoaded(210)) { /* ya se puede crear */ }',
    CPed:
      'CPed ped = CPed.FindPlayerPed();\n' +
      'ped.Health = 100.0f;\n' +
      'ped.Armour = 50.0f;\n' +
      'CVector p = ped.Placement.pos;',
    CPlayerPed:
      'CPlayerPed ped = CPed.FindPlayerPed();\n' +
      'ped.SetWantedLevel(3);\n' +
      'ped.ClearWeaponTarget();',
    CPlayerInfo:
      'CPlayerInfo p = CPlayerInfo.Player1;\n' +
      'p.Money += 1000;\n' +
      'p.InfiniteSprint = true;\n' +
      'p.MaxHealth = 200;\n' +
      'if (p.IsPlaying) { /* en partida */ }',
    CRadar:
      'int blip = CRadar.SetCoordBlip(\n' +
      '    eBlipType.BLIP_COORD, pos,\n' +
      '    (uint)eBlipColour.BLIP_COLOUR_CYAN,\n' +
      '    eBlipDisplay.BLIP_DISPLAY_BOTH);\n' +
      '// ...\n' +
      'CRadar.ClearBlip(blip);',
    CWeather:
      'CWeather.ForceWeatherNow(Weather.Rainy);   // cambio inmediato\n' +
      'CWeather.ForceWeather(Weather.Sunny);      // con transicion',
    CClock:
      'CClock.SetGameClock(20, 0);                  // 20:00\n' +
      'bool night = CClock.GetIsTimeInRange(21, 5);',
    Scripting:
      '// Desde GameTicking (hilo del juego)\n' +
      'Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, x, y, z, 2, false);\n' +
      'Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString("HOLA"), 1500);',
    CTheScripts:
      'int v = CTheScripts.Globals(0x1234);\n' +
      'CTheScripts.Globals(0x1234, v + 1);\n' +
      'foreach (CRunningScript s in CTheScripts.ActiveScripts()) { /* ... */ }',
    GameEvents:
      'GameTicking += OnTick;              // 1x por frame (desde VCPlugin)\n' +
      'GameEvents.Draw += OnDraw;          // antes del HUD\n' +
      'GameEvents.DrawHud += OnHud;        // encima del HUD\n' +
      'GameEvents.DrawMenuMap += OnMap;    // mapa grande del menu\n' +
      'GameEvents.Keyboard += OnKey;       // (keyCode, up)',
    Memory:
      'int addr = Memory.ReadInt32(0x94AD28);\n' +
      'float f  = Memory.ReadFloat(0x97F264);\n' +
      'Memory.WriteFloat(0x97F264, 1.0f);\n' +
      '\n' +
      '// Hook con acceso al original\n' +
      '_h = Memory.HookEx((IntPtr)0x4E2C90, new _Fn(OnCall),\n' +
      '    h => _orig = h.GetOriginal<_Fn>());',
    CPad:
      'CPad pad = CPad.GetPad(0);\n' +
      'short steer = pad.GetSteeringLeftRight();\n' +
      'bool  sprint = pad.GetSprint();',
    CRGBA:
      'var rosa = new CRGBA(255, 45, 149, 255);\n' +
      'CFont.SetColor(ref rosa);',
    C3dMarkers:
      'var pos = new CVector(x, y, z);\n' +
      'C3dMarkers.PlaceMarker(0x1234, (ushort)e3dMarkerType.MARKERTYPE_CYLINDER, ref pos,\n' +
      '    3.0f, 255, 45, 149, 200, 0, 1.0f, 0);',
    CCamera:
      '// CamShake escala con la distancia al punto -> pasa la posicion del jugador\n' +
      'CVector p = CPed.FindPlayerPed().Placement.pos;\n' +
      'CCamera.TheCamera.CamShake(0.5f, p.X, p.Y, p.Z);'
  };

  function truncate(s, n) {
    s = String(s || '').replace(/\s+/g, ' ').trim();
    if (s.length <= n) return s;
    return s.slice(0, n - 1).replace(/\s+\S*$/, '') + '…';
  }

  var KIND_LABEL = {
    'class': 'clase', 'struct': 'struct', 'enum': 'enum',
    'interface': 'interfaz', 'constructor': 'constructor',
    'method': 'método', 'property': 'propiedad', 'field': 'campo',
    'event': 'evento', 'delegate': 'delegado'
  };
  var KIND_BADGE = {
    'class': 'badge', 'struct': 'badge', 'enum': 'badge',
    'constructor': 'badge ok', 'method': 'badge', 'property': 'badge warn',
    'field': 'badge todo', 'event': 'badge', 'delegate': 'badge'
  };

  function typeKindLabel(t) {
    var base = { 'class': 'clase', 'struct': 'struct', 'enum': 'enum', 'interface': 'interfaz' }[t.kind] || t.kind;
    if (t.kind === 'class') {
      if (/\bstatic\b/.test(t.mods)) base = 'clase estática';
      else if (/\babstract\b/.test(t.mods)) base = 'clase abstracta';
    }
    return base;
  }

  function declLine(t) {
    var mods = t.mods ? t.mods + ' ' : '';
    var s = 'public ' + mods + t.kind + ' ' + t.name;
    if (t.base) s += ' : ' + t.base;
    return s;
  }

  /* ---------------------------------------------------- render de un tipo */
  /* Anclas de miembro únicas: contador por kind+nombre (resumen y detalle coinciden). */
  function buildAnchors(t) {
    var counters = {};
    var map = new Map();
    for (var i = 0; i < t.members.length; i++) {
      var m = t.members[i];
      if (!m.name) continue;
      var k = m.kind + '|' + m.name;
      counters[k] = (counters[k] || 0) + 1;
      map.set(m, 'm-' + m.name + (counters[k] > 1 ? '-' + (counters[k] - 1) : ''));
    }
    return map;
  }

  function renderMember(t, m, anchor) {
    var h = '<h3 class="api-member" id="' + esc(anchor) + '">' +
      '<span class="api-member-name">' + esc(m.name || '(anónimo)') + '</span> ' +
      '<span class="' + (KIND_BADGE[m.kind] || 'badge') + '" data-markdown-ignore>' + KIND_LABEL[m.kind] + '</span>' +
      (m.isStatic ? ' <span class="badge todo" data-markdown-ignore>static</span>' : '') +
      '</h3>';
    h += code(m.sig);
    if (m.summary) h += '<p>' + esc(m.summary) + (m.auto ? ' <span class="api-auto" data-markdown-ignore title="Descripción generada automáticamente">auto</span>' : '') + '</p>';
    if (m.returnsDoc) h += '<p class="api-returns"><b>Devuelve:</b> ' + esc(m.returnsDoc) + '</p>';

    if (m.addr || m.offset) {
      h += '<div class="api-meta api-meta-member">';
      if (m.addr) h += '<span class="api-chip">nativo <code>' + esc(m.addr) + '</code></span>';
      if (m.offset) h += '<span class="api-chip">offset <code>' + esc(m.offset) + '</code></span>';
      h += '</div>';
    }

    if (m.params && m.params.length) {
      h += '<table class="api-params"><thead><tr><th>Parámetro</th><th>Tipo</th><th>Descripción</th></tr></thead><tbody>';
      for (var i = 0; i < m.params.length; i++) {
        var p = m.params[i];
        var mods = (p.mods && p.mods.length) ? p.mods.join(' ') + ' ' : '';
        h += '<tr><td><code>' + esc(p.name || '—') + '</code></td><td><code>' + esc(mods + p.type) + '</code></td><td>' +
          esc(p.summary || '') + '</td></tr>';
      }
      h += '</tbody></table>';
    }
    if (m.note) h += '<p class="muted small">' + esc(m.note) + '</p>';
    return h;
  }

  function renderSection(title, members, t, anchors) {
    if (!members.length) return '';
    var h = '<h2>' + title + '</h2>';
    for (var i = 0; i < members.length; i++) h += renderMember(t, members[i], anchors.get(members[i]));
    return h;
  }

  function renderEnumValues(t) {
    if (!t.enumValues.length) return '';
    var h = '<h2>Valores</h2><table><thead><tr><th>Nombre</th><th>Valor</th><th>Descripción</th></tr></thead><tbody>';
    for (var i = 0; i < t.enumValues.length; i++) {
      var v = t.enumValues[i];
      var val = esc(v.value || '');
      if (typeof v.num === 'number') {
        var hex = '0x' + v.num.toString(16).toUpperCase();
        var dec = String(v.num);
        var primary = (v.value && /^0x/i.test(v.value)) ? hex : dec;
        var alt = primary === dec ? hex : dec;
        val = primary + ' <span class="muted small">' + alt + '</span>';
      }
      h += '<tr><td><code>' + esc(v.name) + '</code></td><td><code>' + val + '</code></td><td>' +
        esc(v.summary || '') + '</td></tr>';
    }
    return h + '</tbody></table>';
  }

  function renderSummaryTable(t, anchors) {
    var groups = [
      ['Constructores', 'constructor'],
      ['Propiedades', 'property'],
      ['Métodos', 'method'],
      ['Campos', 'field'],
      ['Eventos', 'event'],
      ['Delegados', 'delegate']
    ];
    var rows = '';
    for (var g = 0; g < groups.length; g++) {
      var list = t.members.filter(function (m) { return m.kind === groups[g][1]; });
      for (var i = 0; i < list.length; i++) {
        var m = list[i];
        if (!m.name) continue;
        rows += '<tr><td><a href="#/' + esc(t.id) + '@' + esc(anchors.get(m)) + '"><code>' + esc(m.name) + '</code></a></td>' +
          '<td><span class="' + (KIND_BADGE[m.kind] || 'badge') + '" data-markdown-ignore>' + KIND_LABEL[m.kind] + '</span></td>' +
          '<td>' + esc(truncate(m.summary, 110)) + '</td></tr>';
      }
    }
    if (!rows) return '';
    return '<h2>Resumen de miembros</h2><table class="api-summary"><thead><tr><th>Miembro</th><th>Tipo</th><th>Descripción</th></tr></thead><tbody>' +
      rows + '</tbody></table>';
  }

  function renderType(t) {
    var anchors = buildAnchors(t);
    var h = '';
    h += '<nav class="api-breadcrumb" data-markdown-ignore><a href="#/api-index">Referencia API</a> <span>/</span> <span>' + esc(t.ns) + '</span></nav>';
    h += '<h1>' + esc(t.name) + ' <span class="' + (KIND_BADGE[t.kind] || 'badge') + '" data-markdown-ignore>' + esc(typeKindLabel(t)) + '</span></h1>';
    h += '<div class="api-meta">';
    h += '<code>' + esc(t.ns) + '</code>';
    if (t.base) {
      var bn = baseName(t);
      var bt = bn && BY_NAME[bn];
      h += ' <span>· hereda de</span> ' + (bt ? '<a href="#/' + esc(bt.id) + '"><code>' + esc(bt.name) + '</code></a>' : '<code>' + esc(t.base) + '</code>');
    }
    if (t.size) h += ' <span>· tamaño</span> <code>' + esc(t.size) + '</code>';
    h += ' <span class="api-src">· fuente <code>' + esc(t.file + ':' + t.line) + '</code></span>';
    h += '</div>';
    if (t.summary) h += '<p class="lead">' + esc(t.summary) + '</p>';
    if (t.remarks) h += '<p class="muted">' + esc(t.remarks) + '</p>';

    h += '<h2>Declaración</h2>' + code(declLine(t));

    if (EXAMPLES[t.id]) h += '<h2>Ejemplo</h2>' + code(EXAMPLES[t.id]);

    if (t.kind === 'enum') {
      h += renderEnumValues(t);
      h += renderRelated(t);
      return h;
    }

    h += renderSummaryTable(t, anchors);
    h += renderSection('Constructores', t.members.filter(function (m) { return m.kind === 'constructor'; }), t, anchors);
    h += renderSection('Propiedades', t.members.filter(function (m) { return m.kind === 'property'; }), t, anchors);
    h += renderSection('Métodos', t.members.filter(function (m) { return m.kind === 'method'; }), t, anchors);
    h += renderSection('Campos', t.members.filter(function (m) { return m.kind === 'field'; }), t, anchors);
    h += renderSection('Eventos', t.members.filter(function (m) { return m.kind === 'event'; }), t, anchors);
    h += renderSection('Delegados', t.members.filter(function (m) { return m.kind === 'delegate'; }), t, anchors);
    h += renderInherited(t);
    h += renderRelated(t);
    return h;
  }

  /* ---------------------------------------------------- herencia / relacionados */
  function baseName(t) {
    if (!t.base) return null;
    var b = t.base.split(',')[0].trim().replace(/<.*$/, '').trim();
    return b || null;
  }

  function ancestors(t) {
    var out = [], cur = t, guard = 0;
    while (guard++ < 12) {
      var bn = baseName(cur);
      var bt = bn && BY_NAME[bn];
      if (!bt) break;
      out.push(bt); cur = bt;
    }
    return out;
  }

  function renderInherited(t) {
    var anc = ancestors(t);
    if (!anc.length) return '';
    var h = '<h2>Miembros heredados</h2>';
    for (var a = 0; a < anc.length; a++) {
      var at = anc[a];
      var aAnchors = buildAnchors(at);
      var list = at.members.filter(function (m) { return m.name; });
      if (!list.length) continue;
      h += '<h3>De <a href="#/' + esc(at.id) + '">' + esc(at.name) + '</a></h3>';
      h += '<ul class="api-inherited">';
      for (var j = 0; j < list.length; j++) {
        var m = list[j];
        h += '<li><a href="#/' + esc(at.id) + '@' + esc(aAnchors.get(m)) + '"><code>' + esc(m.name) + '</code></a> ' +
          '<span class="api-inherited-kind">' + KIND_LABEL[m.kind] + '</span></li>';
      }
      h += '</ul>';
    }
    return h;
  }

  /* Enlaces curados "Ver también" por clase. */
  var RELATED = {
    CFont: [['#/recetas-hud', 'Receta: HUD propio'], ['#/ref-dibujo', 'Guía: dibujo']],
    CSprite2d: [['#/recetas-hud', 'Receta: HUD propio'], ['#/ref-dibujo', 'Guía: dibujo']],
    CScreen: [['#/ref-dibujo', 'Guía: dibujo'], ['#/recetas-hud', 'Receta: HUD propio']],
    CWorld: [['#/recetas-vehiculos', 'Receta: spawnear vehículo'], ['#/ref-mundo', 'Guía: mundo y streaming']],
    CVehicle: [['#/recetas-vehiculos', 'Receta: spawnear vehículo'], ['#/ref-entidades', 'Guía: entidades']],
    CModelInfo: [['#/ref-mundo', 'Guía: mundo y streaming'], ['#/recetas-vehiculos', 'Receta: spawnear vehículo']],
    CStreaming: [['#/ref-mundo', 'Guía: mundo y streaming']],
    CPed: [['#/ref-entidades', 'Guía: entidades'], ['#/recetas-jugador', 'Receta: jugador']],
    CPlayerPed: [['#/recetas-jugador', 'Receta: jugador'], ['#/ref-entidades', 'Guía: entidades']],
    CPlayerInfo: [['#/recetas-jugador', 'Receta: jugador'], ['#/ref-entidades', 'Guía: entidades']],
    CRadar: [['#/ref-mundo', 'Guía: mundo']],
    CWeather: [['#/ref-mundo', 'Guía: mundo']],
    CClock: [['#/ref-mundo', 'Guía: mundo']],
    Scripting: [['#/ref-scripting', 'Guía: scripting'], ['#/recetas-scripting', 'Receta: opcodes']],
    ScriptCommands: [['#/ref-scripting', 'Guía: scripting'], ['#/recetas-scripting', 'Receta: opcodes']],
    GameEvents: [['#/guia-eventos', 'Guía: eventos']],
    Memory: [['#/guia-hooks', 'Guía: hooks']],
    CPad: [['#/ref-input', 'Guía: input']],
    D3D8Overlay: [['#/guia-d3d8', 'Guía: overlay D3D8']],
    CTheZones: [['#/ref-mundo', 'Guía: mundo']]
  };

  function renderRelated(t) {
    var rel = RELATED[t.id];
    if (!rel || !rel.length) return '';
    var h = '<div data-markdown-ignore><h2>Ver también</h2><div class="card-grid">';
    for (var i = 0; i < rel.length; i++) {
      h += '<a class="card" href="' + rel[i][0] + '"><h3>' + esc(rel[i][1]) + '</h3></a>';
    }
    return h + '</div></div>';
  }

  /* --------------------------------------------------- búsqueda de miembros */
  Docs.apiSearch = [];
  for (var ti = 0; ti < TYPES.length; ti++) {
    var t = TYPES[ti];
    var anchors = buildAnchors(t);
    for (var mi = 0; mi < t.members.length; mi++) {
      var m = t.members[mi];
      if (!m.name) continue;
      Docs.apiSearch.push({
        id: t.id,
        anchor: anchors.get(m),
        label: t.name + '.' + m.name,
        kind: KIND_LABEL[m.kind] || m.kind,
        text: (t.name + ' ' + m.name + ' ' + (m.summary || '')).toLowerCase()
      });
    }
  }

  /* ------------------------------------------------------- página por tipo */
  for (var k = 0; k < TYPES.length; k++) {
    (function (t) {
      var cache = null;
      var p = {
        id: t.id,
        group: 'clases',
        title: t.name,
        order: 9999,
        summary: truncate(t.summary, 140),
        tags: [t.name, t.kind, t.ns, 'api', 'clase'].concat(t.members.slice(0, 12).map(function (m) { return m.name; })),
        api: true,
        nav: false,
        searchText: (t.name + ' ' + t.ns + ' ' + t.summary + ' ' +
          t.members.map(function (m) { return m.name; }).join(' ')).toLowerCase()
      };
      Object.defineProperty(p, 'body', { get: function () { return cache || (cache = renderType(t)); } });
      Docs.page(p);
    })(TYPES[k]);
  }

  /* ----------------------------------------------------------- índice API */
  var byNs = {};
  for (var n = 0; n < TYPES.length; n++) {
    var tt = TYPES[n];
    (byNs[tt.ns] = byNs[tt.ns] || []).push(tt);
  }
  var nsNames = Object.keys(byNs).sort();

  function indexSection(ns) {
    var list = byNs[ns].slice().sort(function (a, b) { return a.name.localeCompare(b.name); });
    var h = '<h2 id="ns-' + esc(ns.replace(/\./g, '-')) + '">' + esc(ns) + ' <span class="muted small">(' + list.length + ')</span></h2>';
    h += '<div class="api-index-grid">';
    for (var i = 0; i < list.length; i++) {
      var t = list[i];
      h += '<a class="api-index-item" href="#/' + esc(t.id) + '" data-name="' + esc((t.name + ' ' + t.summary).toLowerCase()) + '">' +
        '<span class="api-index-name">' + esc(t.name) + '</span>' +
        '<span class="api-index-kind" data-markdown-ignore>' + KIND_LABEL[t.kind] + '</span>' +
        '<span class="api-index-desc" data-markdown-ignore>' + esc(truncate(t.summary, 90)) + '</span></a>';
    }
    return h + '</div>';
  }

  var indexBody = '';
  indexBody += '<h1>Referencia API</h1>';
  indexBody += '<p class="lead">' + TYPES.length + ' tipos públicos del SDK (clases, structs y enums), ' +
    'con sus métodos, propiedades, campos, firmas y parámetros. Se genera automáticamente desde el código fuente.</p>';
  indexBody += '<div class="api-filter" data-markdown-ignore><input id="apiFilter" type="search" placeholder="Filtrar por nombre o descripción…" ' +
    'oninput="GTABridgeDocs.apiFilter(this.value)" autocomplete="off" spellcheck="false"></div>';
  indexBody += '<div id="apiList">';
  for (var s = 0; s < nsNames.length; s++) indexBody += indexSection(nsNames[s]);
  indexBody += '</div>';

  Docs.page({
    id: 'api-index',
    group: 'clases',
    title: 'Índice de clases',
    order: 1,
    summary: 'Todas las clases, structs y enums del SDK, por namespace.',
    tags: ['api', 'referencia', 'clases', 'tipos', 'indice', 'indice de clases'],
    api: true,
    body: indexBody
  });

  /* ------------------------------------------------------------- filtro */
  Docs.apiFilter = function (q) {
    q = String(q || '').trim().toLowerCase();
    var items = document.querySelectorAll('#apiList .api-index-item');
    for (var i = 0; i < items.length; i++) {
      var it = items[i];
      var hit = !q || it.getAttribute('data-name').indexOf(q) >= 0;
      it.style.display = hit ? '' : 'none';
    }
    var sections = document.querySelectorAll('#apiList h2');
    for (var j = 0; j < sections.length; j++) {
      var grid = sections[j].nextElementSibling;
      if (!grid) continue;
      var any = false;
      var kids = grid.children;
      for (var c = 0; c < kids.length; c++) if (kids[c].style.display !== 'none') { any = true; break; }
      sections[j].style.display = any ? '' : 'none';
      grid.style.display = any ? '' : 'none';
    }
  };
})();
