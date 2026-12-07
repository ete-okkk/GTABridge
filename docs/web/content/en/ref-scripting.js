GTABridgeDocs.page({
  id: 'ref-scripting',
  lang: 'en',
  group: 'referencia',
  title: 'Scripting and opcodes',
  order: 4,
  summary: 'Run the game\'s opcodes from C#, global/local variables and the SCM format.',
  tags: ['scripting', 'opcode', 'scm', 'command', 'globalvar', 'localvar', 'scriptstring', 'cthescripts', 'reference'],
  body: `
<h1>Scripting and opcodes</h1>
<p class="lead">GTABridge can run any opcode of the scripting engine (SCM) from C#:
create cars, change the weather, trigger explosions, read/write global variables…</p>

<h2>Calling an opcode</h2>
<p>There are two equivalent ways. The opcode is a <code>short</code> (or the
<code>ScriptCommands</code> enum, with ~1300 entries).</p>
${Docs.csharp`
using GTABridge;
using GTABridge.ViceCity;

// 1) Direct
Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, x, y, z, 2, false);

// 2) With the Command helper (more readable)
var cmd = new Command((short)ScriptCommands.SET_TIME_OF_DAY);
cmd.Call(20, 0);

// With a result: condition + output parameters
CommandResult r = new Command((short)ScriptCommands.ADD_EXPLOSION).CallResult(x, y, z, 2, false);
bool ok = r.ConditionResult;
`}

<div class="callout danger">
  <span class="callout-title">Game thread only</span>
  The opcode touches global game state. Call it <b>inside <code>GameTicking</code></b>
  (or another event), never from a thread of your own. The SDK uses static buffers with <code>lock</code>.
</div>

<h2>Supported argument types</h2>
<table>
  <thead><tr><th>C# type</th><th>SCM tag</th><th>Size</th></tr></thead>
  <tbody>
    <tr><td><code>int</code>, <code>uint</code>, <code>Enum</code></td><td>0x01</td><td>4</td></tr>
    <tr><td><code>GlobalVar</code></td><td>0x02</td><td>2 (offset from ScriptSpace)</td></tr>
    <tr><td><code>LocalVar</code></td><td>0x03</td><td>2 (index 0..15)</td></tr>
    <tr><td><code>byte</code>, <code>sbyte</code>, <code>bool</code></td><td>0x04</td><td>1</td></tr>
    <tr><td><code>short</code>, <code>ushort</code></td><td>0x05</td><td>2</td></tr>
    <tr><td><code>float</code>, <code>double</code></td><td>0x06</td><td>4</td></tr>
    <tr><td><code>ScriptString</code></td><td>—</td><td>8 (no tag, 7 characters + NUL)</td></tr>
  </tbody>
</table>
<p>Any other type throws <code>NotSupportedException</code>.</p>

<h2>Global and local variables</h2>
${Docs.csharp`
// Global: 16-bit offset from ScriptSpace (0x821280)
int money = CTheScripts.Globals(0x1234);
CTheScripts.Globals(0x1234, money + 500);
float f = CTheScripts.GlobalsFloat(0x1234);

// Pass a global as an opcode ARGUMENT
Scripting.Invoke((short)ScriptCommands.SET_PLAYER_HEALTH,
    new GlobalVar(0x1234), 200);

// Locals: they belong to a specific CRunningScript
CRunningScript script = CTheScripts.ActiveScriptsHead;
int lv = CTheScripts.Locals(script, 3);
`}

<div class="callout info">
  <span class="callout-title">GlobalVar / LocalVar / ScriptString</span>
  They are <code>struct</code>s with an implicit conversion from <code>int</code>/<code>string</code>, so
  you can pass <code>0x1234</code> directly when the context asks for it. A
  <code>ScriptString</code> is <b>8 fixed bytes</b> (7 characters + null), with no tag.
</div>

<h2>Strings</h2>
<p>An opcode's text arguments are <code>ScriptString</code> (8 fixed bytes: 7 characters +
NUL). A raw <code>string</code> is <b>not</b> supported: <code>WriteArgument</code> throws
<code>NotSupportedException</code>. Always wrap the text:</p>
${Docs.csharp`
// 3 arguments: GXT key, duration and flag (PRINT_NOW = 0xBC)
Scripting.Invoke((short)ScriptCommands.PRINT_NOW,
    new ScriptString("M_PASS"), 1000, 1);
`}
<div class="callout warn">
  <span class="callout-title">On-screen text must be a GXT key</span>
  <code>PRINT_NOW</code> resolves the text against the GXT table; if it does not match a key, nothing
  is shown. For arbitrary text use <code>Text.Print("...", 5000)</code> (persistent native buffer) or
  draw with <code>CFont</code>.
</div>

<h2>CRunningScript — script threads</h2>
${Docs.csharp`
// Enumerate active scripts (with pointer validation and cycle protection)
foreach (CRunningScript s in CTheScripts.ActiveScripts())
{
    string name = s.Name;
    int ip = s.IP;
}

// Create a new script from a main.scm entry point
CRunningScript s2 = CTheScripts.StartNewScript(0x1000);
`}
<div class="callout danger">
  <span class="callout-title">StartNewScript with arbitrary offsets is dangerous</span>
  <code>0x1000</code> falls inside <code>main.scm</code>: it would run real bytecode and could
  spawn entities. Use offsets of known entry points.
</div>

<h2>Useful opcodes</h2>
<table>
  <thead><tr><th>Opcode</th><th>Value</th><th>Use</th></tr></thead>
  <tbody>
    <tr><td><code>ADD_EXPLOSION</code></td><td>0x20C</td><td>Visible explosion (better than <code>CWorld.TriggerExplosion</code> on an empty street).</td></tr>
    <tr><td><code>PRINT_NOW</code></td><td>0xBC</td><td>Short on-screen text.</td></tr>
    <tr><td><code>SET_TIME_OF_DAY</code></td><td>0xC0</td><td>Game time.</td></tr>
    <tr><td><code>FORCE_WEATHER_NOW</code></td><td>0x1B6</td><td>Immediate weather.</td></tr>
    <tr><td><code>SET_PLAYER_HEALTH</code></td><td>0x222</td><td>Player health.</td></tr>
    <tr><td><code>SHAKE_CAM_WITH_POINT</code></td><td>0x136</td><td>Localised camera shake.</td></tr>
  </tbody>
</table>
<p>The <code>ScriptCommands</code> enum has ~1300 entries; search by name.</p>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/recetas-scripting"><h3>Recipe: opcodes →</h3><p>Specific cases.</p></a>
  <a class="card" href="#/recetas-personaje"><h3>Recipe: special character →</h3><p>Change the player model and give weapons.</p></a>
  <a class="card" href="#/ref-mundo"><h3>World →</h3><p>Native alternatives to the opcodes.</p></a>
</div>
`
});
