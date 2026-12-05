GTABridgeDocs.page({
  id: 'guia-d3d8',
  group: 'guias',
  title: 'Overlay Direct3D 8 y Windowed Mode',
  order: 4,
  summary: 'Cómo funciona el overlay, por qué el crash con Windowed Mode no es del SDK, y qué opciones hay.',
  tags: ['d3d8', 'overlay', 'direct3d', 'windowed mode', 'reset', 'crash', '0xc0000005', 'opt-out', 'gtabridge_d3d8_overlay'],
  body: `
<h1>Overlay Direct3D 8 y Windowed Mode</h1>
<p class="lead">Vice City es <b>Direct3D 8</b> (<code>gta-vc.exe</code> importa
<code>Direct3DCreate8</code> de <code>d3d8.dll</code>). El overlay expone el
<code>IDirect3DDevice8*</code> del juego para dibujar y reaccionar a resets.</p>

<h2>Cómo se instala</h2>
<ul>
  <li>El device global está en <b>0x7897A8</b> (RenderWare lo libera por su vtable al apagar).</li>
  <li>Un hilo propio espera a que exista el device y engancha las entradas de su vtable.</li>
  <li>Solo engancha si las entradas caen <b>dentro de <code>d3d8.dll</code></b>: no puede detourar código aleatorio.</li>
</ul>

<table>
  <thead><tr><th>Evento</th><th>Cuándo</th></tr></thead>
  <tbody>
    <tr><td><code>EndScene</code></td><td>Antes del original: la escena sigue abierta → dibuja <b>encima de todo</b>.</td></tr>
    <tr><td><code>Present</code></td><td>Antes del original.</td></tr>
    <tr><td><code>PreReset</code> / <code>PostReset</code></td><td>Al cambiar resolución u opciones de vídeo. Bajo un <i>shim</i> de compatibilidad (slot 14 en <code>apphelp.dll</code>) se omite y no se disparan.</td></tr>
  </tbody>
</table>
<p><b>El overlay está desactivado por defecto</b> (seguro con Windowed Mode y otros mods de
render). Para usarlo hay que activarlo con la variable de entorno o el fichero marcador de más
abajo (ambos leídos una vez al arrancar).</p>
<p>La vtable de <code>d3d8.h</code>: <code>Reset</code>=14, <code>Present</code>=15,
<code>BeginScene</code>=34, <code>EndScene</code>=35, <code>DrawPrimitiveUP</code>=72… El ABI COM
<code>__stdcall</code> pasa <code>this</code> como primer argumento de pila.</p>

<h2>El crash con Windowed Mode</h2>
<p>Un mod <i>Windowed Mode</i> que <b>recrea el device</b> al redimensionar la ventana dispara un AV
en la ruta de <b>teardown</b> del juego:</p>
${Docs.text`
gta-vc.exe 0x65D8F9  ->  mov edx,[eax]   con [0x7897B0] invalido  ->  AV 0xC0000005
`}
<div class="callout danger">
  <span class="callout-title">No es código del SDK</span>
  Esa ruta (<code>0x65D8D0</code>) llama directamente a <code>IDirect3DDevice8::Reset</code>
  (<code>call [device_vtable+0x38]</code>) y luego libera objetos COM globales
  (<code>0x7897A8</code> device, <code>0x7897AC</code>, <code>0x7897B0</code>). El overlay solo
  <b>lee</b> esos globales. Como engancha <code>Reset</code>, el fallo nativo aflora como
  <i>Unhandled Exception</i> gestionada.
</div>

<h2>Mitigaciones ya aplicadas</h2>
<ul>
  <li>El <b>state block</b> <code>D3DSBT_ALL</code> se libera <b>antes</b> de <code>Reset</code> y se recrea <b>después</b> (un state block es un recurso del device).</li>
  <li>Tras <code>Reset</code> se refresca el puntero del device desde la global y se re-bindean los métodos de dibujo.</li>
  <li>Opt-out en runtime sin recompilar (ver abajo).</li>
</ul>

<h2>Activación en runtime</h2>
<p>El overlay <b>no se instala por defecto</b>. Se activa (opt-in) desde
<code>VCPlugin.PluginInit</code> con una de estas dos, leída una vez por proceso:</p>
${Docs.text`
Variable de entorno:  GTABRIDGE_D3D8_OVERLAY=1    (o on / true)
Fichero marcador:     d3d8_overlay.on         junto a GTABridge.dll
`}
<p>Y se fuerza a desactivado con <code>GTABRIDGE_D3D8_OVERLAY=0</code> (o <code>off</code>/<code>false</code>)
o con <code>d3d8_overlay.off</code>; si existen ambos marcadores, gana el <code>.off</code>.</p>

<h2>Alternativas si te afecta el crash</h2>
<ol>
  <li><b>Dejar el overlay desactivado</b> (es lo de por defecto) — solución inmediata. Los mods que
      solo usan <code>CFont</code>/<code>CSprite2d</code> (eventos <code>Draw</code>/<code>DrawHud</code>)
      siguen funcionando; <code>VCGameplayDemo</code> y <code>TerritoryVisual</code> están diseñados
      para ello.</li>
  <li><b>No usar Windowed Mode</b> (o usar uno que no recree el device): es la causa raíz del AV.</li>
  <li><b>Windowed Mode con device estable</b>: algunos forks no llaman a <code>Reset</code> al
      redimensionar (redimensionan la ventana y dejan el backbuffer), y entonces no hay teardown.</li>
  <li><b>Un opt-out del hook de <code>Reset</code></b> (<code>GTABRIDGE_D3D8_RESET=0</code>), que
      deja el overlay activo para dibujo pero no engancha <code>Reset</code> (propuesto, aún no
      implementado).</li>
</ol>

<div class="callout tip">
  <span class="callout-title">Recomendación</span>
  Si juegas con Windowed Mode que recrea el device, deja el overlay desactivado (el valor por
  defecto). Si necesitas el overlay, juega a pantalla completa o con un Windowed Mode que no
  recree el device, y actívalo con <code>GTABRIDGE_D3D8_OVERLAY=1</code>.
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-dibujo"><h3>Dibujo →</h3><p>CFont, CSprite2d, D3D8Overlay.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Más gotchas de render.</p></a>
</div>
`
});
