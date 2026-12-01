GTASDKDocs.page({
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
  <li>Pulsa <b>F8</b> y mira la consola.</li>
</ol>

<div class="callout danger">
  <span class="callout-title">El smoke test no basta</span>
  <code>VCTest</code> valida instalación de hooks, direcciones, tamaños y aislamiento, pero <b>no
  crea entidades de cada subtipo</b> ni ejerce todas las rutas. “Compila” ≠ “funciona”: una fase se
  cierra <b>en partida</b>, creando/usando un ejemplar de cada subtipo nuevo.
</div>

<h2>Convención de teclas</h2>
<p>Para no chocar con los otros mods, <code>VCTest</code> solo usa <b>F8–F11</b> y liberó F5–F7 para
el spawner.</p>
`
});
