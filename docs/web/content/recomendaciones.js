GTABridgeDocs.page({
  id: 'recomendaciones',
  group: 'guias',
  title: 'Recomendaciones y buenas prácticas',
  order: 6,
  summary: 'Rendimiento, seguridad de hilos, hooks, memoria y estructura de proyectos.',
  tags: ['recomendaciones', 'buenas practicas', 'rendimiento', 'performance', 'hilos', 'hooks', 'memoria', 'estructura'],
  body: `
<h1>Recomendaciones y buenas prácticas</h1>
<p class="lead">Decisiones que evitan bugs sutiles y mejoran el rendimiento. Muchas vienen de los
gotchas reales del proyecto.</p>

<h2>Hilos</h2>
<ul>
  <li><b>Todo lo que toca el juego corre en el hilo del juego</b>, dentro de <code>GameTicking</code>
      o de un evento. No llames a opcodes ni a funciones nativas desde hilos propios.</li>
  <li><b>Instalar hooks es seguro desde cualquier sitio</b>: <code>Memory.HookEx</code> usa un hilo
      dedicado (<code>GTABridge.HookInstaller</code>) y espera al llamante. No hace falta montar tu
      propio hilo.</li>
  <li><b>No uses <code>Thread.Sleep</code> para “esperar a que el juego cargue”</b>: usa eventos
      (<code>InitGame</code>, <code>RestartGame</code>).</li>
</ul>

<h2>Hooks</h2>
<ul>
  <li>Guarda siempre el <code>HookHandle</code> en un campo <b>estático</b>: EasyHook desinstala
      desde el finalizer si nadie lo referencia.</li>
  <li>Llama al original por el trampolín (<code>GetOriginal&lt;T&gt;()</code>), nunca a la dirección
      enganchada.</li>
  <li>Ata el original <b>antes</b> de activar: <code>HookEx(addr, handler, h =&gt; _orig = h.GetOriginal&lt;T&gt;())</code>.</li>
  <li>No anides un hook a una función llamada desde dentro de otro hook del SDK: usa los eventos.</li>
</ul>

<h2>Memoria y ABI</h2>
<ul>
  <li><b>Valida los punteros antes de dereferenciar</b>. Una AV nativa no la captura
      <code>try/catch</code>.</li>
  <li><b>Bool nativo</b>: usa <code>[return: MarshalAs(UnmanagedType.U1)]</code>.</li>
  <li><b>Funciones que guardan el puntero al texto</b>: pásales un buffer nativo persistente
      (<code>Marshal.AllocHGlobal</code>), no un <code>string</code>.</li>
  <li><b>Nada de <code>Span&lt;T&gt;</code>/<code>Memory&lt;T&gt;</code></b> en el juego.</li>
</ul>

<h2>Rendimiento</h2>
<ul>
  <li>El tick corre <b>cada frame</b>: mantén el trabajo ligero. Cachea lo que no cambia.</li>
  <li>No hagas <code>GetModelInfo(name)</code> cada frame: resuélvelo una vez y guarda el id.</li>
  <li>Dibujar con <code>CFont</code>/<code>CSprite2d</code> es barato, pero no midas textos cada
      frame si no hace falta.</li>
  <li>Evita <code>Console.WriteLine</code> por frame (I/O); resérvalo para eventos.</li>
</ul>

<h3>Presupuesto de asignaciones</h3>
<p>El smoke mide las asignaciones gestionadas de 120 frames reales (tras 60 de warmup) con
<code>GC.GetAllocatedBytesForCurrentThread()</code> y falla si pasan de <b>64 KB/frame</b>. La cifra
de referencia medida en partida con seis plugins cargados es <b>3.176 B/frame</b>; el margen existe
para cazar una regresión gruesa (un array o una cadena reconstruida por evento), no para ajustar
microoptimizaciones. El dispatch del SDK y <code>Memory.CallFunction</code> deben dar
<b>0 B/llamada</b>.</p>
${Docs.bash`
# En partida (GTABRIDGE_SMOKE=1 o F7), al final del log:
#   asignaciones en juego: 28560 B en 120 frames (238.0 B/frame, ...)
#   presupuesto: 64 KB/frame (baseline historico: 3176 B/frame con 6 plugins)
#   ok   asignaciones por frame < 64 KB (238)
#   === SMOKE OK ===

# Para apretar el presupuesto en una máquina rápida:
$env:GTABRIDGE_SMOKE_MAX_ALLOC_KB = 32
`}
<p>Si el número sube de golpe, busca una asignación por frame en tu <code>OnTick</code>/<code>OnDraw</code>
(concatenaciones de <code>string</code>, <code>new</code> arrays, LINQ) antes de tocar el SDK.</p>

<h2>Entidades</h2>
<ul>
  <li>Crea con <b>la subclase correcta</b> (<code>CVehicle.Create</code>).</li>
  <li>Espera a <code>LoadState == Loaded</code> antes de crear; reintenta si no.</li>
  <li>Añade al mundo con <code>CWorld.Add</code> y quita con <code>CWorld.Remove</code>.</li>
  <li>Prueba un ejemplar de <b>cada subtipo</b> antes de dar una fase por cerrada.</li>
</ul>

<h2>Estructura de proyectos</h2>
<ul>
  <li><b>Un mod = un proyecto independiente</b> que sale como <code>X.net.dll</code>.</li>
  <li>Post-build que copie el <code>.dll</code> <b>y</b> <code>GTABridge.dll</code> a la carpeta del juego.</li>
  <li>Reserva una tecla distinta por mod.</li>
  <li>Documenta las direcciones (VC 1.0 EN) y los offsets en el propio wrapper.</li>
</ul>

<h2>Verificación</h2>
<div class="callout warn">
  <span class="callout-title">“Compila” ≠ “funciona”</span>
  Una fase no se cierra con un smoke test, se cierra <b>en partida</b>, ejerciendo la ruta nueva de
  punta a punta (crear/usar un ejemplar de cada subtipo, disparar cada evento nuevo…).
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Los bugs concretos detrás de esto.</p></a>
  <a class="card" href="#/guia-hooks"><h3>Guía de hooks →</h3><p>Detours con original.</p></a>
</div>
`
});
