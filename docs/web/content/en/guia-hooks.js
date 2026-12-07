GTABridgeDocs.page({
  id: 'guia-hooks',
  lang: 'en',
  group: 'guias',
  title: 'Hooks guide',
  order: 1,
  summary: 'Hook native game functions with Memory.HookEx and call the original.',
  tags: ['hook', 'hookex', 'detour', 'easyhook', 'trampoline', 'original', 'memory'],
  body: `
<h1>Hooks guide</h1>
<p class="lead">A <i>hook</i> (detour) intercepts a game function to run your code before or after.
GTABridge uses EasyHook and gives you access to the <b>original</b> through a trampoline.</p>

<h2>Basic hook with HookEx</h2>
${Docs.csharp`
[UnmanagedFunctionPointer(CallingConvention.ThisCall)]
private delegate void _SetHealthFn(IntPtr _this, float health);

private static _SetHealthFn _origSetHealth;
private static Memory.HookHandle _hSetHealth;

// In the plugin ctor (or at any time):
_hSetHealth = Memory.HookEx((IntPtr)0x4E2C90, new _SetHealthFn(OnSetHealth),
    h => _origSetHealth = h.GetOriginal<_SetHealthFn>());

private static void OnSetHealth(IntPtr _this, float health)
{
    Console.WriteLine($"setHealth({health})");
    _origSetHealth(_this, health);   // call the original (trampoline)
}
`}

<div class="callout tip">
  <span class="callout-title">Always keep the handle</span>
  EasyHook uninstalls the hook from its <i>finalizer</i> if nobody references the <code>LocalHook</code>.
  Keep the <code>HookHandle</code> in a <b>static</b> field (or use <code>Memory.Hook</code>, which
  retains it in <code>RetainedHooks</code>).
</div>

<h2>Calling conventions</h2>
<table>
  <thead><tr><th>Case</th><th>Convention</th></tr></thead>
  <tbody>
    <tr><td>Class method (<code>ecx = this</code>)</td><td><code>CallingConvention.ThisCall</code>, first parameter <code>IntPtr _this</code></td></tr>
    <tr><td>Free / static function</td><td><code>CallingConvention.Cdecl</code></td></tr>
  </tbody>
</table>

<h2>HookEx is safe from any context</h2>
<p>Installing a detour from <b>inside another hook</b> (for example from the <code>Tick</code> or the
<code>ctor</code> of a plugin that runs inside the game's hook) made EasyHook block on its
<i>ACL barrier</i> and the hook stayed inert. The SDK solves it: <code>HookEx</code> builds and
activates the detour on a <b>dedicated thread</b> (<code>GTABridge.HookInstaller</code>) and waits for
the caller, so it is synchronous and safe from anywhere.</p>

<div class="callout info">
  <span class="callout-title">You do not need your own thread</span>
  Before, every mod had to install its hooks on a separate thread with a <code>Sleep</code>. Not any
  more: call <code>Memory.HookEx</code> directly.
</div>

<h2>Reading / writing memory and calling functions</h2>
${Docs.csharp`
// Reads
int addr  = Memory.ReadInt32(0x94AD28);
float f   = Memory.ReadFloat(0x97F264);
byte b    = Memory.ReadByte(0x94AD28 + 0xCC);
bool flag = Memory.Read1bBool(0x869668);

// Writes
Memory.WriteFloat(0x97F264, 1.0f);

// Call a native function (cdecl) that returns a pointer
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
private delegate IntPtr _FindPlayerFn();
IntPtr ped = Memory.CallFunction<_FindPlayerFn>(0x4BC120)();
`}

<div class="callout danger">
  <span class="callout-title">Never call the address you just hooked</span>
  Inside the handler, <b>always</b> call the original through the trampoline
  (<code>_origFn</code>), never the hooked address: infinite recursion.
</div>

<h2>Rules that prevent crashes</h2>
<ul>
  <li>A native access violation (<code>0xC0000005</code>) is <b>not caught by <code>try/catch</code></b>:
      it is a <i>corrupted state exception</i>. Check the pointers before calling.</li>
  <li>A native <code>bool</code> return is <b>not</b> read as 1 byte: mark it with
      <code>[return: MarshalAs(UnmanagedType.U1)]</code> or the value will always come out
      <code>true</code>.</li>
  <li>Watch out for functions that <b>keep</b> the text pointer (they do not copy it): pass them a
      persistent native buffer (<code>Marshal.AllocHGlobal</code>), not a .NET <code>string</code>.</li>
</ul>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/guia-eventos"><h3>Events →</h3><p>There are already events for the most common hooks.</p></a>
  <a class="card" href="#/gotchas"><h3>Hard rules →</h3><p>The complete list of pitfalls.</p></a>
</div>
`
});
