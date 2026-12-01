GTASDKDocs.page({
  id: 'arquitectura',
  group: 'empezar',
  title: 'Arquitectura',
  order: 3,
  summary: 'Mapa del repositorio y flujo de arranque del loader hasta los plugins.',
  tags: ['arquitectura', 'estructura', 'repo', 'loader', 'pluginsloader', 'main', 'flujo'],
  body: `
<h1>Arquitectura</h1>
<p class="lead">Cómo está organizado el repositorio y cómo arranca todo, del <code>.asi</code> al primer tick de tu plugin.</p>

<h2>Mapa del repositorio</h2>
${Docs.text`
GTASDK.NET.sln
GTASDKNET/                 <- el SDK (net48, csproj estilo antiguo)
  Base/                    <- Memory, PluginsLoader, SourceCompiler, *Plugin, eventos, math
  ViceCity/                <- clases VC escritas a mano
  SanAndreas/  III/        <- casi vacíos (no tocar todavía)
  Generated/ViceCity/      <- partial classes de offsets (CEntity, CPed, CVehicle...)
  GTASDKNET.csproj
GTASDKLoader/              <- C++/CLI: DllMain -> hilo -> GTASDK.Main.Init
VCTest/ IIIExample/ SAExample/ VCVBExample/   <- plugins de ejemplo
VCVehicleSpawner/          <- mod de ejemplo: spawner por nombre (F5/F6/F7)
VCTrainer/                 <- mod de ejemplo: trainer con HUD propio (F12/F4)
VCTerritory/               <- mod de ejemplo: territorios de bandas (F9/F10/F11)
docs/                      <- documentación (esta web y notas)
`}

<h2>Flujo de arranque</h2>
<ol>
  <li>El juego carga <b><code>GTASDKLoader.asi</code></b> (vía Ultimate ASI Loader, que busca <code>*.asi</code> en la raíz).</li>
  <li>El loader hace <code>Assembly.LoadFrom("GTASDK.NET\\\\GTASDKNET.dll")</code> relativo al directorio de trabajo.</li>
  <li>Llama a <b><code>GTASDK.Main.Init()</code></b> desde un hilo propio.</li>
  <li><code>Main.Init</code> abre la consola (<code>EnsureConsole</code>) y pasa la misma carpeta a <b><code>PluginsLoader</code></b>.</li>
  <li><code>PluginsLoader</code> busca <code>*.net.dll</code>, <code>*.cs</code> y <code>*.vb</code> en la carpeta.</li>
  <li><code>PluginInit()</code> corre <b>una vez por tipo base</b> (engancha el tick, instala eventos).</li>
  <li>Se construye el constructor de cada plugin y se engancha el tick del juego.</li>
  <li>Cada frame se lanza el evento <code>GameTicking</code> (y el resto de eventos).</li>
</ol>

${Docs.text`
GTASDKLoader.asi  ->  Main.Init()  ->  PluginsLoader  ->  PluginInit()  ->  ctor plugin  ->  GameTicking
`}

<h2>Los tres tipos base</h2>
<table>
  <thead><tr><th>Tipo base</th><th>Juego</th><th>Estado</th></tr></thead>
  <tbody>
    <tr><td><code>GTASDK.ViceCity.VCPlugin</code></td><td>Vice City</td><td><span class="badge ok">Funcional</span></td></tr>
    <tr><td><code>GTASDK.III.IIIPlugin</code></td><td>GTA III</td><td><span class="badge todo">Pendiente</span></td></tr>
    <tr><td><code>GTASDK.SanAndreas.SAPlugin</code></td><td>San Andreas</td><td><span class="badge todo">Pendiente</span></td></tr>
  </tbody>
</table>
<p>Tu plugin hereda de uno de ellos y se suscribe a sus eventos estáticos.</p>

<h2>Carpeta de plugins</h2>
<p>La carpeta de plugins es la que contiene <code>GTASDKNET.dll</code>. En el despliegue real:</p>
${Docs.text`
Vice City:  C:\\Users\\<usuario>\\Documents\\gtasdk\\GTAVC\\GTASDK.NET\\
GTA III:    ...\\GTA III\\mss\\GTASDK.NET\\
`}

<div class="callout info">
  <span class="callout-title">Convención</span>
  El plugin precompilado debe llamarse <code>X.net.dll</code>. Todo <code>*.net.dll</code> de esa
  carpeta se carga automáticamente.
</div>

<h2>Atributos de plugin</h2>
${Docs.csharp`
[PluginInfo(Author = "tu nombre", Version = "1.0")]
[PluginOptions(OwnThread = false)]   // sin atributo = hilo propio
public class MiPlugin : VCPlugin
{
    public MiPlugin(string[] cmdLine) { /* ... */ }
}
`}
<p>El constructor puede recibir <code>string[] cmdLine</code> o no recibir parámetros.</p>

<div class="callout warn">
  <span class="callout-title">csproj estilo antiguo</span>
  <code>GTASDKNET.csproj</code> no usa globs: al añadir un <code>.cs</code> hay que meter su
  <code>&lt;Compile Include="..." /&gt;</code> a mano o no se compila.
</div>
`
});
