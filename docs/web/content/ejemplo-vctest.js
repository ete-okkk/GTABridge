GTABridgeDocs.page({
  id: 'ejemplo-vctest',
  group: 'ejemplos',
  title: 'VCTest',
  order: 5,
  summary: 'Banco de pruebas del SDK: ejercita los bloques de clases y verifica layouts.',
  tags: ['ejemplo', 'mod', 'test', 'vctest', 'f8', 'verificacion', 'smoke test'],
  body: `
<h1>VCTest</h1>
<p class="lead">El banco de pruebas del SDK. Con una sola tecla (<b>F8</b>) ejecuta comprobaciones
sobre los bloques de clases recién wrappeados: tamaños, layouts a offsets nativos y llamadas
reales al juego.</p>

<h2>Qué comprueba</h2>
<ul>
  <li><b>Tamaños exactos</b> de los structs (<code>_Size</code>).</li>
  <li><b>Layouts</b> a offsets nativos crudos (con <code>ReadInt32</code>/<code>ReadFloat</code>), porque <code>Marshal.SizeOf</code> miente con <code>bool</code>.</li>
  <li><b>Round-trips</b>: escribir un campo y volver a leerlo.</li>
  <li><b>Ciclos nativos</b> sobre memoria propia (p. ej. <code>CDamageManager</code>) para no tocar el estado del juego.</li>
</ul>

<h2>Uso</h2>
<ol>
  <li>Compila y despliega <code>VCTest.net.dll</code>.</li>
  <li>Arranca el juego, carga una partida.</li>
  <li>Pulsa <b>F8</b> para ejecutar el siguiente bloque y mira la consola.</li>
</ol>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>F8</b></td><td>Ejecutar el siguiente bloque de comprobaciones.</td></tr>
    <tr><td><b>F2</b></td><td>Releer <code>VCTest.json</code> con <code>Settings.Reload</code>.</td></tr>
    <tr><td><b>F3</b></td><td>Pausar/reanudar <code>VCTrainer</code>/<code>VCGameDemo</code>.</td></tr>
    <tr><td><b>F1</b></td><td><code>Diagnostics.Once</code> (volcar el estado una vez).</td></tr>
  </tbody>
</table>

<h2>Recarga de ajustes en caliente</h2>
<p><code>VCTest</code> lee <code>VCTest.json</code> (en la carpeta de plugins) al arrancar. Si no
existe, créalo con <code>{ "message": "hola", "scale": 1.5 }</code>. Edita el fichero con el juego
abierto y pulsa <b>F2</b>: <code>Settings.Reload</code> vuelve a leerlo sobre la instancia viva y la
consola muestra los valores nuevos. Es la prueba end-to-end de la recarga sin reiniciar.</p>
${Docs.bash`
notepad "C:\\Program Files (x86)\\Grand Theft Auto Vice City\\GTABridge\\VCTest.json"
`}
<div class="callout">
  <span class="callout-title">Solo cambia las claves presentes</span>
  Si borras una clave del JSON, <code>Reload</code> conserva el último valor; vuelve a
  <code>Settings.Get</code> (reiniciar) si quieres los defaults.
</div>

<div class="callout danger">
  <span class="callout-title">El smoke test no basta</span>
  <code>VCTest</code> valida instalación de hooks, direcciones, tamaños y aislamiento, pero <b>no
  crea entidades de cada subtipo</b> ni ejerce todas las rutas. “Compila” ≠ “funciona”: una fase se
  cierra <b>en partida</b>, creando/usando un ejemplar de cada subtipo nuevo.
</div>

<h2>Convención de teclas</h2>
<p><code>VCTest</code> reserva <b>F1</b>/<b>F2</b>/<b>F3</b>/<b>F8</b>; el spawner usa
<b>J</b>/<b>K</b>/<b>L</b>/<b>O</b>, el trainer <b>F12</b>/<b>F4</b>/<b>H</b> y
<code>VCGameplayDemo</code> <b>F9</b>/<b>F10</b>/<b>Y</b>/<b>X</b>/<b>U</b>. Las teclas se declaran
en <code>[PluginInfo(Hotkeys = "...")]</code> y el loader avisa de conflictos.</p>
`
});
