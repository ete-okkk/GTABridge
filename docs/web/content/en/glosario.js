GTABridgeDocs.page({
  id: 'glosario',
  lang: 'en',
  group: 'internals',
  title: 'Glossary',
  order: 2,
  summary: 'Definitions of the terms that appear throughout the documentation.',
  tags: ['glossary', 'definitions', 'terms', 'abi', 'vtable', 'hook', 'detour', 'opcode', 'scm', 'gxt', 'renderware'],
  body: `
<h1>Glossary</h1>
<p class="lead">Short definitions of the technical terms used throughout the documentation.</p>

<h2>Memory and binaries</h2>
<table>
  <thead><tr><th>Term</th><th>Definition</th></tr></thead>
  <tbody>
    <tr><td><b>Address / offset</b></td><td>Position of a piece of data or a function in the executable. In VC 1.0 EN, <code>0x4BC120</code> is <code>Common.FindPlayerPed</code>.</td></tr>
    <tr><td><b>RVA</b></td><td><i>Relative Virtual Address</i>: address relative to the image base.</td></tr>
    <tr><td><b>BaseAddress</b></td><td>In the wrappers, the native address of the object they point to.</td></tr>
    <tr><td><b>Layout / stride</b></td><td>How the fields are laid out in memory and how much each element of an array takes.</td></tr>
    <tr><td><b>AV (Access Violation)</b></td><td><code>0xC0000005</code>. In .NET 4 <code>try/catch</code> does <b>not</b> catch it: it is a <i>corrupted state exception</i>.</td></tr>
    <tr><td><b>ABI</b></td><td><i>Application Binary Interface</i>: how arguments and returns are passed at the binary level.</td></tr>
    <tr><td><b>Calling convention</b></td><td><code>thiscall</code> (method, <code>this</code> in <code>ecx</code>), <code>cdecl</code> (free function), <code>stdcall</code> (COM on Windows).</td></tr>
    <tr><td><b>vtable</b></td><td>Table of pointers to a class's virtual methods. Calling by index: <code>CallVirtualFunction</code>.</td></tr>
    <tr><td><b>AOB / signature scan</b></td><td>Searching for a byte pattern in the binary to locate a function without a fixed address.</td></tr>
  </tbody>
</table>

<h2>Hooks</h2>
<table>
  <thead><tr><th>Term</th><th>Definition</th></tr></thead>
  <tbody>
    <tr><td><b>Hook / detour</b></td><td>Intercept a function to run your own code (before or after the original).</td></tr>
    <tr><td><b>Trampoline / original</b></td><td>The bridge that lets you call the original function from your handler (<code>GetOriginal&lt;T&gt;()</code>).</td></tr>
    <tr><td><b>EasyHook</b></td><td>The library that installs the detours in GTABridge.</td></tr>
    <tr><td><b>HookHandle</b></td><td>Object that represents an installed hook. Keep it in a static field.</td></tr>
  </tbody>
</table>

<h2>Game</h2>
<table>
  <thead><tr><th>Term</th><th>Definition</th></tr></thead>
  <tbody>
    <tr><td><b>Entity</b></td><td>Any object in the world: ped, vehicle, object, building. It inherits from <code>CEntity</code>.</td></tr>
    <tr><td><b>Ped</b></td><td>Character (<i>pedestrian</i>).</td></tr>
    <tr><td><b>Opcode</b></td><td>An instruction of the scripting engine (SCM), e.g. <code>ADD_EXPLOSION</code>.</td></tr>
    <tr><td><b>SCM</b></td><td>The bytecode of the game scripts (<code>main.scm</code>).</td></tr>
    <tr><td><b>GXT</b></td><td>The game's text table (key → string).</td></tr>
    <tr><td><b>Streaming</b></td><td>Dynamic loading/unloading of models (vehicles, peds, buildings).</td></tr>
    <tr><td><b>Model index / id</b></td><td>The number that identifies a model (e.g. 210 = "comet").</td></tr>
    <tr><td><b>Blip</b></td><td>An icon on the radar or the map (<code>CRadar</code>).</td></tr>
    <tr><td><b>Marker</b></td><td>A marker in the world (cylinder, arrow…); in VC it lasts one frame and scripts re-place it.</td></tr>
    <tr><td><b>Pool</b></td><td>Game container with slots for one entity type (<code>CPools</code>).</td></tr>
    <tr><td><b>Handle</b></td><td>Reference to a pool slot (index + flags), not a pointer.</td></tr>
    <tr><td><b>RenderWare</b></td><td>VC's graphics engine (<code>Rw*</code>, <code>Rp*</code>, <code>Rs*</code>).</td></tr>
    <tr><td><b>D3D8</b></td><td>Direct3D 8, the graphics API VC uses.</td></tr>
    <tr><td><b>State block</b></td><td>Snapshot of the D3D device state; it is a resource, released on <code>Reset</code>.</td></tr>
  </tbody>
</table>

<h2>Project</h2>
<table>
  <thead><tr><th>Term</th><th>Definition</th></tr></thead>
  <tbody>
    <tr><td><b>Plugin</b></td><td>Class that inherits from <code>VCPlugin</code>/<code>IIIPlugin</code>/<code>SAPlugin</code>.</td></tr>
    <tr><td><b>Loader</b></td><td><code>GTABridgeLoader.asi</code>: starts the SDK inside the game.</td></tr>
    <tr><td><b>Wrapper</b></td><td>C# class that wraps a native game class/function.</td></tr>
    <tr><td><b>partial class</b></td><td>Class split across several files: half hand-written, half generated (offsets).</td></tr>
    <tr><td><b>plugin-sdk</b></td><td>The DK22Pac library (C++) that serves as <i>ground truth</i> for addresses and layouts.</td></tr>
    <tr><td><b>CWD</b></td><td><i>Current Working Directory</i>. The loader needs it to find the game.</td></tr>
  </tbody>
</table>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/arquitectura"><h3>Architecture →</h3><p>How the pieces fit together.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>The terms, in practice.</p></a>
</div>
`
});
