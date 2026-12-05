GTABridgeDocs.page({
  id: 'gotchas',
  group: 'internals',
  title: 'Reglas duras (gotchas)',
  order: 1,
  summary: 'Las trampas que ya costaron un crash: memoria, hooks, ABI, entidades y despliegue.',
  tags: ['gotchas', 'reglas', 'crash', 'bugs', 'abi', 'bool', 'punteros', 'deploy', 'missingmethod'],
  body: `
<h1>Reglas duras (gotchas)</h1>
<p class="lead">Cada punto aquí es un bug real que ya nos costó tiempo. Léelos antes de tocar el SDK.</p>

<h2>Hooks y eventos</h2>
<ol>
  <li><b>Nunca llames a la dirección que acabas de enganchar</b> dentro del handler → recursión infinita. Usa el trampolín de <code>HookEx</code>.</li>
  <li><b><code>PluginInit()</code> corre 1× por tipo base</b>, no por clase de plugin. No rompas la protección con <code>HashSet</code> + lock.</li>
  <li><b>Los hooks son objetos vivos</b>: EasyHook los desinstala desde su finalizer. Guárdalos en un campo estático.</li>
  <li><b>Lanzar eventos con <code>PluginEventsManager.SafeInvoke</code></b>, nunca <code>?.Invoke()</code> (aísla excepciones por suscriptor).</li>
</ol>

<h2>Memoria y ABI</h2>
<ol start="5">
  <li><b>No uses <code>Span&lt;T&gt;</code>/<code>Memory&lt;T&gt;</code> en rutas críticas</b>: el proceso del juego no tiene binding redirects y <code>System.Runtime.CompilerServices.Unsafe</code> falla con <code>FileLoadException</code>.</li>
  <li><b>Un <code>bool</code> de retorno nativo NO se lee como 1 byte</b>: .NET lo marshalea como <code>BOOL</code> de 4 bytes. El compilador C++ solo pone <code>AL</code>, así que con basura en <code>EAX[31:8]</code> sale <code>true</code> siempre. Usa <code>[return: MarshalAs(UnmanagedType.U1)]</code>.</li>
  <li><b>Una violación de acceso nativa (0xC0000005) NO la captura <code>try/catch</code></b> en .NET 4. Comprueba los punteros <b>antes</b> de llamar; no "pruebes a ver si peta".</li>
  <li><b>Funciones que guardan el puntero al texto</b> (no lo copian) y lo leen luego (al renderizar) crashean con un <code>string</code> de .NET: el marshaler libera el buffer temporal. Pasa un <code>IntPtr</code> a un buffer nativo persistente.</li>
  <li><b>Validar punteros en listas enlazadas</b> del juego (rango user-space, alineación) y detectar ciclos con <code>HashSet</code> antes de dereferenciar.</li>
</ol>

<h2>Entidades</h2>
<ol start="10">
  <li><b>Usa la CLASE correcta para cada modelo.</b> <code>CVehicle</code>, <code>CPed</code>… tienen subclases con layouts y vtables distintos. Crear una moto como <code>CAutomobile</code> descuadra las ruedas y el juego acaba en <code>CMatrix::Attach</code> con puntero nulo → crash silencioso. Usa <code>CVehicle.Create(model, createdBy)</code>.</li>
</ol>

<h2>Scripting</h2>
<ol start="11">
  <li><b><code>Scripting</code> / <code>Command.Call</code> corre en el hilo del juego</b> (dentro de <code>GameTicking</code>), no en hilos propios.</li>
  <li>Argumentos soportados: <code>int, uint, short, ushort, byte, sbyte, bool, float, double, Enum</code> (y strings/vars). Otros lanzan <code>NotSupportedException</code>.</li>
  <li>Las fuentes <code>.cs</code> en caliente son <b>C# 5</b> (sin interpolación, <code>nameof</code>, expression-bodied). Un plugin precompilado <code>X.net.dll</code> sí puede usar C# moderno.</li>
</ol>

<h2>Despliegue y proceso</h2>
<ol start="14">
  <li><b>El <code>GTABridge.dll</code> desplegado debe ir en pareja con los plugins.</b> Un SDK viejo + plugin nuevo = <code>MissingMethodException</code> en el ctor → el plugin no se carga.</li>
  <li><b>Lanza el juego desde su carpeta</b>: si el CWD no contiene <code>gta-vc.exe</code>, el arranque revienta.</li>
  <li><b>Una fase no se cierra con el smoke test, se cierra EN PARTIDA.</b> Si añades una jerarquía de clases, prueba un ejemplar de <b>cada subtipo</b>. "Compila" ≠ "funciona".</li>
  <li><b>La consola la abre <code>Main.Init</code> al principio</b>. Un solo mensaje escrito antes de que exista consola deja toda la salida pegada a un handle muerto.</li>
</ol>

<div class="callout tip">
  <span class="callout-title">Si la consola sale vacía</span>
  Mira <code>%TEMP%\\GTABridge.startup.log</code> (se borra en cada arranque). Si no existe,
  <code>Init</code> no corrió; si existe, ahí está el fallo.
</div>

<h2>Direct3D 8 y Windowed Mode</h2>
<p>El overlay D3D8 engancha <code>Reset</code>. Un mod <i>Windowed Mode</i> que recrea el device al
redimensionar provoca un AV en la ruta de teardown del juego (<code>0x65D8F9</code>), <b>no</b> en
código nuestro. Mitigaciones: liberar/recrear el state block alrededor de <code>Reset</code>, refrescar
el puntero del device, y <b>desactivarlo por defecto</b> (opt-in explícito):</p>
${Docs.text`
activar:  GTABRIDGE_D3D8_OVERLAY=1        (o on / true)
          d3d8_overlay.on              junto a GTABridge.dll
forzar off: GTABRIDGE_D3D8_OVERLAY=0      (o d3d8_overlay.off)
`}
`
});
