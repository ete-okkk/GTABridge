GTABridgeDocs.page({
  id: 'gotchas',
  lang: 'en',
  group: 'internals',
  title: 'Hard rules (gotchas)',
  order: 1,
  summary: 'The pitfalls that have already cost a crash: memory, hooks, ABI, entities and deployment.',
  tags: ['gotchas', 'rules', 'crash', 'bugs', 'abi', 'bool', 'pointers', 'deploy', 'missingmethod'],
  body: `
<h1>Hard rules (gotchas)</h1>
<p class="lead">Every point here is a real bug that has already cost us time. Read them before touching the SDK.</p>

<h2>Hooks and events</h2>
<ol>
  <li><b>Never call the address you just hooked</b> inside the handler → infinite recursion. Use the <code>HookEx</code> trampoline.</li>
  <li><b><code>PluginInit()</code> runs 1× per base type</b>, not per plugin class. Do not break the <code>HashSet</code> + lock protection.</li>
  <li><b>Hooks are live objects</b>: EasyHook uninstalls them from its finalizer. Keep them in a static field.</li>
  <li><b>Raise events with <code>PluginEventsManager.SafeInvoke</code></b>, never <code>?.Invoke()</code> (it isolates exceptions per subscriber).</li>
</ol>

<h2>Memory and ABI</h2>
<ol start="5">
  <li><b>Do not use <code>Span&lt;T&gt;</code>/<code>Memory&lt;T&gt;</code> on critical paths</b>: the game process has no binding redirects and <code>System.Runtime.CompilerServices.Unsafe</code> fails with <code>FileLoadException</code>.</li>
  <li><b>A native <code>bool</code> return is NOT read as 1 byte</b>: .NET marshals it as a 4-byte <code>BOOL</code>. The C++ compiler only sets <code>AL</code>, so with garbage in <code>EAX[31:8]</code> it always comes out <code>true</code>. Use <code>[return: MarshalAs(UnmanagedType.U1)]</code>.</li>
  <li><b>A native access violation (0xC0000005) is NOT caught by <code>try/catch</code></b> in .NET 4. Check the pointers <b>before</b> calling; do not "try to see if it blows up".</li>
  <li><b>Functions that store the text pointer</b> (they do not copy it) and read it later (when rendering) crash with a .NET <code>string</code>: the marshaler frees the temporary buffer. Pass an <code>IntPtr</code> to a persistent native buffer.</li>
  <li><b>Validate pointers in the game's linked lists</b> (user-space range, alignment) and detect cycles with a <code>HashSet</code> before dereferencing.</li>
</ol>

<h2>Entities</h2>
<ol start="10">
  <li><b>Use the correct CLASS for each model.</b> <code>CVehicle</code>, <code>CPed</code>… have subclasses with different layouts and vtables. Creating a bike as <code>CAutomobile</code> misaligns the wheels and the game ends up in <code>CMatrix::Attach</code> with a null pointer → silent crash. Use <code>CVehicle.Create(model, createdBy)</code>.</li>
</ol>

<h2>Scripting</h2>
<ol start="11">
  <li><b><code>Scripting</code> / <code>Command.Call</code> runs on the game thread</b> (inside <code>GameTicking</code>), not on its own threads.</li>
  <li>Supported arguments: <code>int, uint, short, ushort, byte, sbyte, bool, float, double, Enum</code> (and strings/vars). Others throw <code>NotSupportedException</code>.</li>
  <li>Hot <code>.cs</code> sources are <b>C# 5</b> (no interpolation, <code>nameof</code>, expression-bodied). A precompiled <code>X.net.dll</code> plugin can use modern C#.</li>
</ol>

<h2>Deployment and process</h2>
<ol start="14">
  <li><b>The deployed <code>GTABridge.dll</code> must go as a pair with the plugins.</b> Old SDK + new plugin = <code>MissingMethodException</code> in the ctor → the plugin does not load.</li>
  <li><b>Launch the game from its folder</b>: if the CWD does not contain <code>gta-vc.exe</code>, startup blows up.</li>
  <li><b>A phase is not closed with the smoke test, it is closed IN GAME.</b> If you add a class hierarchy, test one instance of <b>each subtype</b>. "It compiles" ≠ "it works".</li>
  <li><b><code>Main.Init</code> opens the console at the beginning</b>. A single message written before the console exists leaves all output tied to a dead handle.</li>
</ol>

<div class="callout tip">
  <span class="callout-title">If the console comes out empty</span>
  Look at <code>%TEMP%\\GTABridge.startup.log</code> (it is deleted on every startup). If it does not
  exist, <code>Init</code> did not run; if it exists, the failure is there.
</div>

<h2>Direct3D 8 and Windowed Mode</h2>
<p>The D3D8 overlay hooks <code>Reset</code>. A <i>Windowed Mode</i> mod that recreates the device on
resize causes an AV in the game's teardown path (<code>0x65D8F9</code>), <b>not</b> in our code.
Mitigations: release/recreate the state block around <code>Reset</code>, refresh the device
pointer, and <b>disable it by default</b> (explicit opt-in):</p>
${Docs.text`
enable:   GTABRIDGE_D3D8_OVERLAY=1        (or on / true)
          d3d8_overlay.on              next to GTABridge.dll
force off:  GTABRIDGE_D3D8_OVERLAY=0      (or d3d8_overlay.off)
`}
`
});
