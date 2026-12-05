GTABridgeDocs.page({
  id: 'arquitectura',
  group: 'empezar',
  title: 'Arquitectura',
  order: 3,
  summary: 'Mapa del repositorio y flujo de arranque del loader hasta los plugins.',
  tags: ['arquitectura', 'estructura', 'repo', 'loader', 'pluginsloader', 'main', 'flujo', 'iplugin'],
  body: `
<h1>Arquitectura</h1>
<p class="lead">Cómo está organizado el repositorio y cómo arranca todo, del <code>.asi</code> al primer tick de tu plugin.</p>

<h2>Mapa del repositorio</h2>
${Docs.text`
GTABridge.sln / GTABridge.Managed.slnf   <- lo que se construye con dotnet (sin el loader)
GTABridge/                 <- el SDK (SDK-style, net48, x86, C# 7.3, globs)
  Base/                    <- Memory, PluginsLoader, SourceCompiler, Game, eventos, Settings
  ViceCity/                <- wrappers VC escritos a mano
  Gameplay/                <- capa de comandos y scripts: Script, Ped, Car, Model, MissionScope...
  Generated/ViceCity/      <- partial classes generadas (offsets, campos)
  III/  SanAndreas/        <- congelados (no tocar)
GTABridgeLoader/              <- C++/CLI: DllMain -> hilo -> GTABridge.Main.Init
GTABridge.Tests/           <- xUnit fuera del juego
GTABridge.Smoke/           <- plugin de verificación en partida
VCGameDemo/                <- ejemplo mínimo con la fachada Game
VCGameplayDemo/            <- ejemplo mínimo de GTABridge.Gameplay
VCTest/ VCVehicleSpawner/ VCTrainer/   <- mods de ejemplo
tools/                     <- Generator (offsets) y CommandGen (catálogo de Gameplay)
templates/                 <- plantilla dotnet new gtabridge-plugin
docs/                      <- documentación (esta web y notas)
`}
<p>Los proyectos son <b>SDK-style</b>: cualquier <code>.cs</code> que añadas a
<code>GTABridge\\</code> entra en el build sin tocar el <code>.csproj</code>.</p>

<h2>Flujo de arranque</h2>
<ol>
  <li>El juego carga <b><code>GTABridgeLoader.asi</code></b> (vía Ultimate ASI Loader, que busca <code>*.asi</code> en la raíz).</li>
  <li>El loader hace <code>Assembly.LoadFrom("GTABridge\\\\GTABridge.dll")</code> relativo al directorio de trabajo.</li>
  <li>Llama a <b><code>GTABridge.Main.Init()</code></b> desde un hilo propio.</li>
  <li><code>Main.Init</code> abre la consola (<code>EnsureConsole</code>) y pasa la misma carpeta a <b><code>PluginsLoader</code></b>.</li>
  <li><code>PluginsLoader</code> busca <code>*.net.dll</code>, <code>*.cs</code> y <code>*.vb</code> en la carpeta.</li>
  <li><code>PluginInit()</code> corre <b>una vez por tipo base</b> (engancha el tick, instala eventos).</li>
  <li>Se construye el constructor de cada plugin y se engancha el tick del juego.</li>
  <li>Cada frame se lanza <code>GameTicking</code> (y el resto de eventos).</li>
</ol>

${Docs.text`
GTABridgeLoader.asi  ->  Main.Init()  ->  PluginsLoader  ->  PluginInit()  ->  ctor plugin  ->  GameTicking
`}

<h2>Tipos base</h2>
<table>
  <thead><tr><th>Tipo base</th><th>Juego</th><th>Estado</th></tr></thead>
  <tbody>
    <tr><td><code>GTABridge.ViceCity.VCPlugin</code> + <code>IPlugin</code></td><td>Vice City 1.0 EN</td><td><span class="badge ok">Funcional</span></td></tr>
    <tr><td><code>GTABridge.III.IIIPlugin</code></td><td>GTA III</td><td><span class="badge todo">Congelado</span></td></tr>
    <tr><td><code>GTABridge.SanAndreas.SAPlugin</code></td><td>San Andreas</td><td><span class="badge todo">Congelado</span></td></tr>
  </tbody>
</table>
<p>Un plugin puede heredar de <code>VCPlugin</code> y suscribirse a <code>GameTicking</code>, o
implementar <code>IPlugin</code> y recibir <code>OnTick</code>/<code>OnDraw</code>/<code>Shutdown</code>
del loader sin suscripciones manuales. Un <code>Script</code> es un plugin más: el runtime avanza su
<code>IEnumerator Main()</code> una vez por frame.</p>

<h2>Carpeta de plugins</h2>
<p>La carpeta de plugins es la que contiene <code>GTABridge.dll</code>. En el despliegue real:</p>
${Docs.text`
Vice City:  <juego>\\GTABridge\\
`}

<div class="callout info">
  <span class="callout-title">Convención</span>
  El plugin precompilado debe llamarse <code>X.net.dll</code>. Todo <code>*.net.dll</code> de esa
  carpeta se carga automáticamente.
</div>

<h2>Atributos de plugin</h2>
${Docs.csharp`
[PluginInfo(
    Id = "MiMod",
    Name = "MiMod",
    Author = "tu nombre",
    Version = "1.0",
    Game = "VC",
    Hotkeys = "F5,F6",
    Description = "Qué hace el mod")]
[PluginOptions(OwnThread = false)]   // sin atributo = hilo propio
public class MiPlugin : VCPlugin, IPlugin
{
    public void OnTick() { /* ... */ }
    public void OnDraw() { /* ... */ }
    public void Shutdown() { }
}
`}
<p>El constructor puede recibir <code>string[] cmdLine</code> o no recibir parámetros. Declara las
teclas en <code>Hotkeys</code>: el loader avisa si dos mods usan la misma.</p>

<div class="callout tip">
  <span class="callout-title">No toques el loader</span>
  <code>GTABridgeLoader/</code> es C++/CLI y solo se recompila si cambia el arranque. Para el día a día
  basta <code>dotnet build GTABridge.Managed.slnf</code>.
</div>
`
});
