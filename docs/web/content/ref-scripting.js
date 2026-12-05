GTABridgeDocs.page({
  id: 'ref-scripting',
  group: 'referencia',
  title: 'Scripting y opcodes',
  order: 4,
  summary: 'Ejecuta opcodes del juego desde C#, variables globales/locales y el formato SCM.',
  tags: ['scripting', 'opcode', 'scm', 'command', 'globalvar', 'localvar', 'scriptstring', 'cthescripts', 'referencia'],
  body: `
<h1>Scripting y opcodes</h1>
<p class="lead">GTABridge puede ejecutar cualquier opcode del motor de scripting (SCM) desde C#:
crear coches, cambiar el clima, lanzar explosiones, leer/escribir variables globales…</p>

<h2>Llamar a un opcode</h2>
<p>Hay dos formas equivalentes. El opcode es un <code>short</code> (o el enum
<code>ScriptCommands</code>, con ~1300 entradas).</p>
${Docs.csharp`
using GTABridge;
using GTABridge.ViceCity;

// 1) Directo
Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, x, y, z, 2, false);

// 2) Con el helper Command (más legible)
var cmd = new Command((short)ScriptCommands.SET_TIME_OF_DAY);
cmd.Call(20, 0);

// Con resultado: condición + parámetros de salida
CommandResult r = new Command((short)ScriptCommands.ADD_EXPLOSION).CallResult(x, y, z, 2, false);
bool ok = r.ConditionResult;
`}

<div class="callout danger">
  <span class="callout-title">Solo desde el hilo del juego</span>
  El opcode toca estado global del juego. Llámalo <b>dentro de <code>GameTicking</code></b>
  (o de otro evento), nunca desde un hilo propio. El SDK usa buffers estáticos con <code>lock</code>.
</div>

<h2>Tipos de argumento admitidos</h2>
<table>
  <thead><tr><th>Tipo C#</th><th>Tag SCM</th><th>Tamaño</th></tr></thead>
  <tbody>
    <tr><td><code>int</code>, <code>uint</code>, <code>Enum</code></td><td>0x01</td><td>4</td></tr>
    <tr><td><code>GlobalVar</code></td><td>0x02</td><td>2 (offset desde ScriptSpace)</td></tr>
    <tr><td><code>LocalVar</code></td><td>0x03</td><td>2 (índice 0..15)</td></tr>
    <tr><td><code>byte</code>, <code>sbyte</code>, <code>bool</code></td><td>0x04</td><td>1</td></tr>
    <tr><td><code>short</code>, <code>ushort</code></td><td>0x05</td><td>2</td></tr>
    <tr><td><code>float</code>, <code>double</code></td><td>0x06</td><td>4</td></tr>
    <tr><td><code>ScriptString</code></td><td>—</td><td>8 (sin tag, 7 caracteres + NUL)</td></tr>
  </tbody>
</table>
<p>Cualquier otro tipo lanza <code>NotSupportedException</code>.</p>

<h2>Variables globales y locales</h2>
${Docs.csharp`
// Global: offset de 16 bits desde ScriptSpace (0x821280)
int money = CTheScripts.Globals(0x1234);
CTheScripts.Globals(0x1234, money + 500);
float f = CTheScripts.GlobalsFloat(0x1234);

// Pasar una global como ARGUMENTO de un opcode
Scripting.Invoke((short)ScriptCommands.SET_PLAYER_HEALTH,
    new GlobalVar(0x1234), 200);

// Locales: pertenecen a un CRunningScript concreto
CRunningScript script = CTheScripts.ActiveScriptsHead;
int lv = CTheScripts.Locals(script, 3);
`}

<div class="callout info">
  <span class="callout-title">GlobalVar / LocalVar / ScriptString</span>
  Son <code>struct</code>s con conversión implícita desde <code>int</code>/<code>string</code>, así
  que puedes pasar <code>0x1234</code> directamente cuando el contexto lo pida. Una
  <code>ScriptString</code> es <b>8 bytes fijos</b> (7 caracteres + null), sin tag.
</div>

<h2>Strings</h2>
<p>Los argumentos de texto de un opcode son <code>ScriptString</code> (8 bytes fijos: 7 caracteres +
NUL). Un <code>string</code> crudo <b>no</b> está admitido: <code>WriteArgument</code> lanza
<code>NotSupportedException</code>. Envuelve siempre el texto:</p>
${Docs.csharp`
// 3 argumentos: clave GXT, duración y flag (PRINT_NOW = 0xBC)
Scripting.Invoke((short)ScriptCommands.PRINT_NOW,
    new ScriptString("M_PASS"), 1000, 1);
`}
<div class="callout warn">
  <span class="callout-title">El texto on-screen debe ser una clave GXT</span>
  <code>PRINT_NOW</code> resuelve el texto contra la tabla GXT; si no coincide con una clave, no se
  ve. Para texto arbitrario usa <code>Text.Print("...", 5000)</code> (buffer nativo persistente) o
  dibuja con <code>CFont</code>.
</div>

<h2>CRunningScript — hilos de script</h2>
${Docs.csharp`
// Enumerar scripts activos (con validación de punteros y anti-ciclos)
foreach (CRunningScript s in CTheScripts.ActiveScripts())
{
    string name = s.Name;
    int ip = s.IP;
}

// Crear un script nuevo a partir de un entry point de main.scm
CRunningScript s2 = CTheScripts.StartNewScript(0x1000);
`}
<div class="callout danger">
  <span class="callout-title">StartNewScript con offsets arbitrarios es peligroso</span>
  <code>0x1000</code> cae dentro de <code>main.scm</code>: ejecutaría bytecode real y podría
  spawnear entidades. Usa offsets de entry points conocidos.
</div>

<h2>Opcodes útiles</h2>
<table>
  <thead><tr><th>Opcode</th><th>Valor</th><th>Uso</th></tr></thead>
  <tbody>
    <tr><td><code>ADD_EXPLOSION</code></td><td>0x20C</td><td>Explosión visible (mejor que <code>CWorld.TriggerExplosion</code> en calle vacía).</td></tr>
    <tr><td><code>PRINT_NOW</code></td><td>0xBC</td><td>Texto breve en pantalla.</td></tr>
    <tr><td><code>SET_TIME_OF_DAY</code></td><td>0xC0</td><td>Hora del juego.</td></tr>
    <tr><td><code>FORCE_WEATHER_NOW</code></td><td>0x1B6</td><td>Clima inmediato.</td></tr>
    <tr><td><code>SET_PLAYER_HEALTH</code></td><td>0x222</td><td>Vida del jugador.</td></tr>
    <tr><td><code>SHAKE_CAM_WITH_POINT</code></td><td>0x136</td><td>Vibración de cámara localizada.</td></tr>
  </tbody>
</table>
<p>El enum <code>ScriptCommands</code> tiene ~1300 entradas; busca por nombre.</p>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/recetas-scripting"><h3>Receta: opcodes →</h3><p>Casos concretos.</p></a>
  <a class="card" href="#/recetas-personaje"><h3>Receta: personaje especial →</h3><p>Cambiar el modelo del jugador y dar armas.</p></a>
  <a class="card" href="#/ref-mundo"><h3>Mundo →</h3><p>Alternativas nativas a los opcodes.</p></a>
</div>
`
});
