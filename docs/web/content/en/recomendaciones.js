GTABridgeDocs.page({
  id: 'recomendaciones',
  lang: 'en',
  group: 'guias',
  title: 'Recommendations and good practices',
  order: 6,
  summary: 'Performance, thread safety, hooks, memory and project structure.',
  tags: ['recommendations', 'good practices', 'performance', 'threads', 'hooks', 'memory', 'structure'],
  body: `
<h1>Recommendations and good practices</h1>
<p class="lead">Decisions that prevent subtle bugs and improve performance. Many come from the
project's real pitfalls.</p>

<h2>Threads</h2>
<ul>
  <li><b>Everything that touches the game runs on the game thread</b>, inside <code>GameTicking</code>
      or an event. Do not call opcodes or native functions from your own threads.</li>
  <li><b>Installing hooks is safe from anywhere</b>: <code>Memory.HookEx</code> uses a dedicated
      thread (<code>GTABridge.HookInstaller</code>) and waits for the caller. You do not need to set up
      your own thread.</li>
  <li><b>Do not use <code>Thread.Sleep</code> to “wait for the game to load”</b>: use events
      (<code>InitGame</code>, <code>RestartGame</code>).</li>
</ul>

<h2>Hooks</h2>
<ul>
  <li>Always keep the <code>HookHandle</code> in a <b>static</b> field: EasyHook uninstalls
      from the finalizer if nobody references it.</li>
  <li>Call the original through the trampoline (<code>GetOriginal&lt;T&gt;()</code>), never the
      hooked address.</li>
  <li>Bind the original <b>before</b> activating: <code>HookEx(addr, handler, h =&gt; _orig = h.GetOriginal&lt;T&gt;())</code>.</li>
  <li>Do not nest a hook on a function called from inside another SDK hook: use the events.</li>
</ul>

<h2>Memory and ABI</h2>
<ul>
  <li><b>Validate pointers before dereferencing</b>. A native AV is not caught by
      <code>try/catch</code>.</li>
  <li><b>Native bool</b>: use <code>[return: MarshalAs(UnmanagedType.U1)]</code>.</li>
  <li><b>Functions that keep the text pointer</b>: pass them a persistent native buffer
      (<code>Marshal.AllocHGlobal</code>), not a <code>string</code>.</li>
  <li><b>No <code>Span&lt;T&gt;</code>/<code>Memory&lt;T&gt;</code></b> in the game.</li>
</ul>

<h2>Performance</h2>
<ul>
  <li>The tick runs <b>every frame</b>: keep the work light. Cache what does not change.</li>
  <li>Do not call <code>GetModelInfo(name)</code> every frame: resolve it once and store the id.</li>
  <li>Drawing with <code>CFont</code>/<code>CSprite2d</code> is cheap, but do not measure texts every
      frame if you do not need to.</li>
  <li>Avoid <code>Console.WriteLine</code> per frame (I/O); save it for events.</li>
</ul>

<h3>Allocation budget</h3>
<p>The smoke measures managed allocations over 120 real frames (after 60 of warmup) with
<code>GC.GetAllocatedBytesForCurrentThread()</code> and fails if they exceed <b>64 KB/frame</b>. The
reference figure measured in game with six plugins loaded is <b>3.176 B/frame</b>; the margin exists
to catch a gross regression (an array or a string rebuilt per event), not to tune
micro-optimisations. SDK dispatch and <code>Memory.CallFunction</code> must give
<b>0 B/call</b>.</p>
${Docs.bash`
# In game (GTABRIDGE_SMOKE=1 or F7), at the end of the log:
#   asignaciones en juego: 28560 B en 120 frames (238.0 B/frame, ...)
#   presupuesto: 64 KB/frame (baseline historico: 3176 B/frame con 6 plugins)
#   ok   asignaciones por frame < 64 KB (238)
#   === SMOKE OK ===

# To tighten the budget on a fast machine:
$env:GTABRIDGE_SMOKE_MAX_ALLOC_KB = 32
`}
<p>If the number jumps suddenly, look for a per-frame allocation in your <code>OnTick</code>/<code>OnDraw</code>
(<code>string</code> concatenations, <code>new</code> arrays, LINQ) before touching the SDK.</p>

<h2>Entities</h2>
<ul>
  <li>Create with <b>the right subclass</b> (<code>CVehicle.Create</code>).</li>
  <li>Wait for <code>LoadState == Loaded</code> before creating; retry if not.</li>
  <li>Add to the world with <code>CWorld.Add</code> and remove with <code>CWorld.Remove</code>.</li>
  <li>Test one instance of <b>each subtype</b> before calling a phase closed.</li>
</ul>

<h2>Project structure</h2>
<ul>
  <li><b>One mod = one independent project</b> that comes out as <code>X.net.dll</code>.</li>
  <li>Post-build that copies the <code>.dll</code> <b>and</b> <code>GTABridge.dll</code> to the game folder.</li>
  <li>Reserve a different key per mod.</li>
  <li>Document the addresses (VC 1.0 EN) and the offsets in the wrapper itself.</li>
</ul>

<h2>Verification</h2>
<div class="callout warn">
  <span class="callout-title">“It compiles” ≠ “it works”</span>
  A phase is not closed with a smoke test, it is closed <b>in game</b>, exercising the new path end to
  end (create/use one instance of each subtype, fire each new event…).
</div>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>The specific bugs behind this.</p></a>
  <a class="card" href="#/guia-hooks"><h3>Hooks guide →</h3><p>Detours with the original.</p></a>
</div>
`
});
