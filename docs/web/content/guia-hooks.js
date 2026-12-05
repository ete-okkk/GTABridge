GTABridgeDocs.page({
  id: 'guia-hooks',
  group: 'guias',
  title: 'Guía de hooks',
  order: 1,
  summary: 'Engancha funciones nativas del juego con Memory.HookEx y llama al original.',
  tags: ['hook', 'hookex', 'detour', 'easyhook', 'trampoline', 'original', 'memory'],
  body: `
<h1>Guía de hooks</h1>
<p class="lead">Un <i>hook</i> (detour) intercepta una función del juego para ejecutar tu código
antes o después. GTABridge usa EasyHook y te da acceso al <b>original</b> mediante un trampolín.</p>

<h2>Hook básico con HookEx</h2>
${Docs.csharp`
[UnmanagedFunctionPointer(CallingConvention.ThisCall)]
private delegate void _SetHealthFn(IntPtr _this, float health);

private static _SetHealthFn _origSetHealth;
private static Memory.HookHandle _hSetHealth;

// En el ctor del plugin (o en cualquier momento):
_hSetHealth = Memory.HookEx((IntPtr)0x4E2C90, new _SetHealthFn(OnSetHealth),
    h => _origSetHealth = h.GetOriginal<_SetHealthFn>());

private static void OnSetHealth(IntPtr _this, float health)
{
    Console.WriteLine($"setHealth({health})");
    _origSetHealth(_this, health);   // llama al original (trampolín)
}
`}

<div class="callout tip">
  <span class="callout-title">Siempre guarda el handle</span>
  EasyHook desinstala el hook desde su <i>finalizer</i> si nadie referencia el <code>LocalHook</code>.
  Guarda el <code>HookHandle</code> en un campo <b>estático</b> (o usa <code>Memory.Hook</code>, que lo
  retiene en <code>RetainedHooks</code>).
</div>

<h2>Convenciones de llamada</h2>
<table>
  <thead><tr><th>Situación</th><th>Convención</th></tr></thead>
  <tbody>
    <tr><td>Método de clase (<code>ecx = this</code>)</td><td><code>CallingConvention.ThisCall</code>, primer parámetro <code>IntPtr _this</code></td></tr>
    <tr><td>Función libre / estática</td><td><code>CallingConvention.Cdecl</code></td></tr>
  </tbody>
</table>

<h2>HookEx es seguro desde cualquier contexto</h2>
<p>Instalar un detour desde <b>dentro de otro hook</b> (por ejemplo desde el <code>Tick</code> o el
<code>ctor</code> de un plugin que corre dentro del hook del juego) hacía que EasyHook se bloqueara en su
<i>barrera ACL</i> y el hook quedara inerte. El SDK lo resuelve: <code>HookEx</code> construye y activa el
detour en un <b>hilo dedicado</b> (<code>GTABridge.HookInstaller</code>) y espera al llamante, así que es
síncrono y seguro desde cualquier sitio.</p>

<div class="callout info">
  <span class="callout-title">No hace falta hilo propio</span>
  Antes cada mod tenía que instalar sus hooks en un hilo aparte con un <code>Sleep</code>. Ya no:
  llama a <code>Memory.HookEx</code> directamente.
</div>

<h2>Leer / escribir memoria y llamar funciones</h2>
${Docs.csharp`
// Lecturas
int addr  = Memory.ReadInt32(0x94AD28);
float f   = Memory.ReadFloat(0x97F264);
byte b    = Memory.ReadByte(0x94AD28 + 0xCC);
bool flag = Memory.Read1bBool(0x869668);

// Escritura
Memory.WriteFloat(0x97F264, 1.0f);

// Llamar a una función nativa (cdecl) que devuelve un puntero
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
private delegate IntPtr _FindPlayerFn();
IntPtr ped = Memory.CallFunction<_FindPlayerFn>(0x4BC120)();
`}

<div class="callout danger">
  <span class="callout-title">Nunca llames a la dirección que acabas de enganchar</span>
  Dentro del handler, llama <b>siempre</b> al original por el trampolín
  (<code>_origFn</code>), nunca a la dirección enganchada: recursión infinita.
</div>

<h2>Reglas que evitan crashes</h2>
<ul>
  <li>Una violación de acceso nativa (<code>0xC0000005</code>) <b>no la captura <code>try/catch</code></b>:
      es una <i>corrupted state exception</i>. Comprueba los punteros antes de llamar.</li>
  <li>Un <code>bool</code> de retorno nativo <b>no</b> se lee como 1 byte: márcalo con
      <code>[return: MarshalAs(UnmanagedType.U1)]</code> o el valor saldrá <code>true</code> siempre.</li>
  <li>Ojo con funciones que <b>guardan</b> el puntero al texto (no lo copian): pásales un buffer nativo
      persistente (<code>Marshal.AllocHGlobal</code>), no un <code>string</code> de .NET.</li>
</ul>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/guia-eventos"><h3>Eventos →</h3><p>Ya hay eventos para los hooks más comunes.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>La lista completa de trampas.</p></a>
</div>
`
});
