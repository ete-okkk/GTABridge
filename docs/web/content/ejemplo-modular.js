GTABridgeDocs.page({
  id: 'ejemplo-modular',
  group: 'ejemplos',
  title: 'Plugin modular (varios .cs + NuGet)',
  order: 6,
  summary: 'Un plugin repartido en varios archivos, con Newtonsoft.Json y un menú propio con UiMode: el patrón para crecer sin un Plugin.cs de 2.000 líneas.',
  tags: ['ejemplo', 'modular', 'multiples', 'cs', 'nuget', 'newtonsoft', 'winforms', 'uimode',
         'menu', 'mouse', 'pluginmodular'],
  body: `
<h1>PluginModular</h1>
<p class="lead">Plugin de ejemplo en <code>examples/PluginModular/</code>. Demuestra que un plugin
puede repartirse en varios archivos, usar una librería NuGet de terceros y abrir un menú propio
con ratón, sin salir de un único <code>PluginModular.net.dll</code>.</p>

<div class="callout info">
  <span class="callout-title">Qué no es</span>
  No es una ventana WinForms: la UI se dibuja <b>dentro</b> del juego con el HUD y se maneja con
  <code>UiMode</code> + <code>Game.Mouse</code>. Es la ruta validada en partida. Abajo hay notas
  para una ventana real.
</div>

<h2>Archivos</h2>
<table>
  <thead><tr><th>Archivo</th><th>Qué hace</th></tr></thead>
  <tbody>
    <tr><td><code>Plugin.cs</code></td><td>Entrada (<code>Script</code>): espera a que haya partida y avanza el menú cada frame.</td></tr>
    <tr><td><code>Logica/Contador.cs</code></td><td>Persistencia con <code>Newtonsoft.Json</code>; el JSON vive junto al <code>.net.dll</code>.</td></tr>
    <tr><td><code>UI/Menu.cs</code></td><td>Menú con <code>Hud.DrawRect</code>/<code>Game.Hud</code>, <code>UiMode</code> y <code>Game.Mouse</code>.</td></tr>
  </tbody>
</table>

<h2>Varios .cs, un solo DLL</h2>
<p>El <code>.csproj</code> es SDK-style: compila todos los <code>*.cs</code> de la carpeta y
subcarpetas en un único <code>PluginModular.net.dll</code>. No hay que editar el <code>.csproj</code>
al añadir archivos. <code>dev.ps1</code> vigila <code>*.cs</code> recursivamente y reconstruye al
guardar.</p>

<div class="callout warn">
  <span class="callout-title">Un assembly puede tener varios plugins</span>
  El loader instancia <b>cada</b> clase concreta que derive de <code>VCPlugin</code>. Si un archivo
  auxiliar deriva de <code>VCPlugin</code>, se carga como un plugin aparte. Deja la entrada en una
  sola clase y usa clases normales para el resto.
</div>

<h2>La dependencia NuGet</h2>
<pre><code>&lt;PackageReference Include="Newtonsoft.Json" Version="13.0.3" /&gt;</code></pre>
<p>El target <code>Deploy</code> del paquete copia <b>todo</b> el output del proyecto:
<code>PluginModular.net.dll</code>, <code>GTABridge.dll</code>, EasyHook, los
<code>System.*.dll</code> y <code>Newtonsoft.Json.dll</code>. El CLR resuelve la dependencia desde
la carpeta del plugin; no hay que registrar nada.</p>
<ul>
  <li>Compatible con .NET Framework 4.8 (<code>net48</code> o <code>netstandard2.0</code>).</li>
  <li>El proyecto es x86; una librería nativa debe ser de 32 bits.</li>
  <li>No llames a una dependencia <code>Algo.net.dll</code>: el loader la trataría como plugin.</li>
</ul>

<h2>El menú con UiMode</h2>
${Docs.csharp`
// Se abre con B; el clic izquierdo elige una opción.
using (UiMode.Begin())
{
    if (Game.Mouse.JustPressed(MouseButton.Left))
        Seleccionar(Game.Mouse.Position);
}
// Al cerrar: cursor y cámara restaurados, sin salto de look.
`}
<p><code>UiMode</code> muestra el cursor y pone a cero el estado del pad: mover el ratón no gira la
cámara ni dispara. Se puede anidar y lo cierran <code>MissionScope</code>, la carga, Wasted y
Busted. Fuera de partida devuelve un scope inerte, así que siempre puedes usar <code>using</code>.</p>

<h2>Compilar y probar</h2>
<pre><code>copy local.props.example local.props   # pon &lt;juego&gt;\\GTABridge
dotnet build -t:Deploy</code></pre>
<p>Arranca el juego y pulsa <b>B</b>. En el log debe aparecer
<code>PluginModular: menu abierto</code>. Las opciones dan dinero, curan, crean un Infernus y
cierran. El contador se guarda en <code>PluginModular.json</code> junto al DLL.</p>

<h2>¿Y una ventana WinForms?</h2>
<p>También es posible, pero necesita un <b>hilo STA propio</b> con <code>Application.Run</code> y
<i>marshalear</i> al hilo del juego: los botones encolan la acción y la ejecuta el tick.</p>
${Docs.csharp`
private readonly ConcurrentQueue<Action> _pendiente = new ConcurrentQueue<Action>();

public void OnTick()
{
    Action accion;
    while (_pendiente.TryDequeue(out accion)) accion();
}

private void BotonDinero_Click(object sender, EventArgs e)
{
    _pendiente.Enqueue(() => { if (Game.IsPlaying) Player.Local.AddMoney(1000); });
}
`}
<p>Una ventana real roba el foco al juego y en pantalla completa el dispositivo D3D8 puede taparla:
usa modo ventana, <code>TopMost</code> y valora <code>ShowWithoutActivation</code>. Para UI
<i>dentro</i> del juego, quédate con <code>UiMode</code> + HUD u overlay D3D8.</p>

<div class="callout tip">
  <span class="callout-title">Código y más</span>
  <a href="https://github.com/ete-okkk/GTABridge/tree/master/examples/PluginModular"
     target="_blank" rel="noopener">examples/PluginModular</a> ·
  <a href="#/ref-comandos">Comandos fáciles</a> ·
  <a href="#/guia-migracion">Migración desde Sanny</a>
</div>
`
});
