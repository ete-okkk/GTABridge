GTABridgeDocs.page({
  id: 'glosario',
  group: 'internals',
  title: 'Glosario',
  order: 2,
  summary: 'Definiciones de los términos que aparecen por toda la documentación.',
  tags: ['glosario', 'definiciones', 'terminos', 'abi', 'vtable', 'hook', 'detour', 'opcode', 'scm', 'gxt', 'renderware'],
  body: `
<h1>Glosario</h1>
<p class="lead">Definiciones cortas de los términos técnicos que se usan en toda la documentación.</p>

<h2>Memoria y binarios</h2>
<table>
  <thead><tr><th>Término</th><th>Definición</th></tr></thead>
  <tbody>
    <tr><td><b>Dirección / offset</b></td><td>Posición de un dato o función en el ejecutable. En VC 1.0 EN, <code>0x4BC120</code> es <code>Common.FindPlayerPed</code>.</td></tr>
    <tr><td><b>RVA</b></td><td><i>Relative Virtual Address</i>: dirección relativa a la base de la imagen.</td></tr>
    <tr><td><b>BaseAddress</b></td><td>En los wrappers, la dirección nativa del objeto al que apuntan.</td></tr>
    <tr><td><b>Layout / stride</b></td><td>Cómo están colocados los campos en memoria y cuánto ocupa cada elemento de un array.</td></tr>
    <tr><td><b>AV (Access Violation)</b></td><td><code>0xC0000005</code>. En .NET 4 <b>no</b> la captura <code>try/catch</code>: es una <i>corrupted state exception</i>.</td></tr>
    <tr><td><b>ABI</b></td><td><i>Application Binary Interface</i>: cómo se pasan argumentos y retornos a nivel binario.</td></tr>
    <tr><td><b>Calling convention</b></td><td><code>thiscall</code> (método, <code>this</code> en <code>ecx</code>), <code>cdecl</code> (función libre), <code>stdcall</code> (COM en Windows).</td></tr>
    <tr><td><b>vtable</b></td><td>Tabla de punteros a métodos virtuales de una clase. Llamar por índice: <code>CallVirtualFunction</code>.</td></tr>
    <tr><td><b>AOB / signature scan</b></td><td>Buscar un patrón de bytes en el binario para localizar una función sin dirección fija.</td></tr>
  </tbody>
</table>

<h2>Hooks</h2>
<table>
  <thead><tr><th>Término</th><th>Definición</th></tr></thead>
  <tbody>
    <tr><td><b>Hook / detour</b></td><td>Interceptar una función para ejecutar código propio (antes o después del original).</td></tr>
    <tr><td><b>Trampolín / original</b></td><td>El puente que te deja llamar a la función original desde tu handler (<code>GetOriginal&lt;T&gt;()</code>).</td></tr>
    <tr><td><b>EasyHook</b></td><td>La librería que instala los detours en GTABridge.</td></tr>
    <tr><td><b>HookHandle</b></td><td>Objeto que representa un hook instalado. Guárdalo en un campo estático.</td></tr>
  </tbody>
</table>

<h2>Juego</h2>
<table>
  <thead><tr><th>Término</th><th>Definición</th></tr></thead>
  <tbody>
    <tr><td><b>Entidad</b></td><td>Cualquier objeto del mundo: ped, vehículo, objeto, edificio. Hereda de <code>CEntity</code>.</td></tr>
    <tr><td><b>Ped</b></td><td>Personaje (<i>pedestrian</i>).</td></tr>
    <tr><td><b>Opcode</b></td><td>Una instrucción del motor de scripting (SCM), p. ej. <code>ADD_EXPLOSION</code>.</td></tr>
    <tr><td><b>SCM</b></td><td>El bytecode de los scripts del juego (<code>main.scm</code>).</td></tr>
    <tr><td><b>GXT</b></td><td>La tabla de textos del juego (clave → cadena).</td></tr>
    <tr><td><b>Streaming</b></td><td>Carga/descarga dinámica de modelos (vehículos, peds, edificios).</td></tr>
    <tr><td><b>Model index / id</b></td><td>El número que identifica un modelo (p. ej. 210 = “comet”).</td></tr>
    <tr><td><b>Blip</b></td><td>Un icono en el radar o el mapa (<code>CRadar</code>).</td></tr>
    <tr><td><b>Marker</b></td><td>Un marcador en el mundo (cilindro, flecha…); en VC dura un frame y los scripts lo replantan.</td></tr>
    <tr><td><b>Pool</b></td><td>Contenedor del juego con slots para un tipo de entidad (<code>CPools</code>).</td></tr>
    <tr><td><b>Handle</b></td><td>Referencia a un slot de pool (índice + flags), no un puntero.</td></tr>
    <tr><td><b>RenderWare</b></td><td>El motor gráfico de VC (<code>Rw*</code>, <code>Rp*</code>, <code>Rs*</code>).</td></tr>
    <tr><td><b>D3D8</b></td><td>Direct3D 8, la API gráfica que usa VC.</td></tr>
    <tr><td><b>State block</b></td><td>Instantánea del estado del device D3D; es un recurso, se libera al <code>Reset</code>.</td></tr>
  </tbody>
</table>

<h2>Proyecto</h2>
<table>
  <thead><tr><th>Término</th><th>Definición</th></tr></thead>
  <tbody>
    <tr><td><b>Plugin</b></td><td>Clase que hereda de <code>VCPlugin</code>/<code>IIIPlugin</code>/<code>SAPlugin</code>.</td></tr>
    <tr><td><b>Loader</b></td><td><code>GTABridgeLoader.asi</code>: arranca el SDK dentro del juego.</td></tr>
    <tr><td><b>Wrapper</b></td><td>Clase C# que envuelve una clase/función nativa del juego.</td></tr>
    <tr><td><b>partial class</b></td><td>Clase repartida en varios ficheros: mitad a mano, mitad generada (offsets).</td></tr>
    <tr><td><b>plugin-sdk</b></td><td>La librería de DK22Pac (C++) que sirve de <i>ground truth</i> para direcciones y layouts.</td></tr>
    <tr><td><b>CWD</b></td><td><i>Current Working Directory</i>. El loader lo necesita para encontrar el juego.</td></tr>
  </tbody>
</table>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/arquitectura"><h3>Arquitectura →</h3><p>Cómo encajan las piezas.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Los términos, en la práctica.</p></a>
</div>
`
});
