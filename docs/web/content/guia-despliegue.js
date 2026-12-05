GTABridgeDocs.page({
  id: 'guia-despliegue',
  group: 'guias',
  title: 'Despliegue y troubleshooting',
  order: 3,
  summary: 'Cómo instalar, qué mirar cuando algo falla y la lista de síntomas típicos.',
  tags: ['despliegue', 'deploy', 'instalar', 'troubleshooting', 'errores', 'consola', 'log', 'missingmethod', 'hooks 0'],
  body: `
<h1>Despliegue y troubleshooting</h1>
<p class="lead">El arranque tiene varios puntos donde puede fallar. Esta es la guía para
diagnosticarlo rápido.</p>

<h2>Qué se despliega y dónde</h2>
${Docs.text`
Grand Theft Auto Vice City\\
├── GTABridgeLoader.asi                 <- se carga por Ultimate ASI Loader (*.asi en la raiz); lo copia Deploy
└── GTABridge\\
    ├── GTABridge.dll                <- el SDK
    ├── MiPlugin.net.dll             <- TODO *.net.dll de aqui se carga
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.Buffers/Collections.Immutable/Memory/Numerics.Vectors/Runtime.CompilerServices.Unsafe.dll
`}
<p>El plugin también puede ser una fuente <code>.cs</code>/<code>.vb</code> suelta: el loader la
compila en caliente (Roslyn fuera de proceso, C# moderno; sin toolchain cae a C# 5 y lo avisa).</p>

<h2>Orden de diagnóstico</h2>
<ol>
  <li><b>¿Existe la consola?</b> La abre <code>Main.Init</code> al principio.</li>
  <li><b>¿Existe <code>%TEMP%\\\\GTABridge.startup.log</code>?</b> Se borra en cada arranque.
      Si no existe, <code>Init</code> no corrió (problema de loader o de CWD).</li>
  <li><b>¿Cuántos hooks?</b> El banner dice <code>hooks: N</code>. Si N=0, el build no es 1.0 EN.</li>
  <li><b>¿Cuántos plugins?</b> <code>plugins: N</code> y un <code>loaded X.Y</code> por cada uno.</li>
</ol>

<h2>Síntomas y causas</h2>
<table>
  <thead><tr><th>Síntoma</th><th>Causa probable</th></tr></thead>
  <tbody>
    <tr><td><code>hooks: 0</code></td><td>Build distinto de VC 1.0 EN. <code>GameEvents</code> no engancha; no habrá eventos.</td></tr>
    <tr><td>Consola vacía</td><td>Un mensaje escrito antes de que exista la consola deja toda la salida pegada a un handle muerto. Mira el startup log.</td></tr>
    <tr><td>Plugin que “desaparece”</td><td>Excepción en el ctor (típicamente <code>MissingMethodException</code>): SDK desplegado desfasado.</td></tr>
    <tr><td>Crash al arrancar</td><td>El juego no se lanzó desde su carpeta (el CWD no contiene <code>gta-vc.exe</code>).</td></tr>
    <tr><td>Eventos que no se disparan</td><td>N=0 hooks, o un hook anidado dentro de otro hook del SDK.</td></tr>
    <tr><td>Crash <code>0xC0000005</code> al crear entidades</td><td>Subclase incorrecta (p. ej. moto como <code>CAutomobile</code>). Usa <code>CVehicle.Create</code>.</td></tr>
    <tr><td><code>FileLoadException</code> de <code>System.Runtime.CompilerServices.Unsafe</code></td><td>Uso de <code>Span&lt;T&gt;</code>/<code>Memory&lt;T&gt;</code> en el juego (no hay binding redirects).</td></tr>
  </tbody>
</table>

<h2>Regla de oro del despliegue</h2>
<div class="callout danger">
  <span class="callout-title">SDK y plugins siempre en pareja</span>
  Un <code>GTABridge.dll</code> viejo con plugins nuevos revienta en el ctor y el plugin no se
  carga (sin crash, simplemente no está). Recompila y copia <b>ambos</b> a la vez.
</div>

<h2>Bucle de desarrollo</h2>
<p>En el repo, <code>.\dev.ps1</code> sustituye al ciclo manual: compila con <code>Deploy</code>,
vigila los fuentes, agrupa las ráfagas y relanza <code>gta-vc.exe</code> al guardar. Lee
<code>GameFolder</code> igual que el build y deriva el ejecutable de la carpeta padre.</p>
${Docs.bash`
.\\dev.ps1                    # vigila, compila, despliega y relanza
.\\dev.ps1 -Once -NoLaunch    # una sola pasada
.\\dev.ps1 -NoRestart         # cierra tú el juego y pulsa Enter
`}
<p>No hay hot-reload real: los assemblies viven en el AppDomain por defecto y .NET Framework no los
puede descargar. Cada cambio es un relanzamiento.</p>

<h2>Build no toca el juego</h2>
<p><code>dotnet build</code> deja la salida en <code>bin\\Debug\\</code>. Solo el target
<code>Deploy</code> copia a la carpeta del juego, y lee <code>GameFolder</code> de
<code>local.props</code> o de <code>GTABRIDGE_GAME_FOLDER</code>:</p>
${Docs.bash`
dotnet build GTABridge.Managed.slnf              # compila; no copia nada al juego
dotnet build GTABridge.Managed.slnf -t:Deploy    # compila y despliega
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Build y despliegue desde cero.</p></a>
  <a class="card" href="#/guia-d3d8"><h3>Overlay D3D8 →</h3><p>El caso especial de Windowed Mode.</p></a>
</div>
`
});
