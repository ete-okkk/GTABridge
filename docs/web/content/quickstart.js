GTABridgeDocs.page({
  id: 'quickstart',
  group: 'empezar',
  title: 'Quickstart',
  order: 1,
  summary: 'Compila el SDK, despliega en el juego y arranca tu primer plugin.',
  tags: ['build', 'dotnet', 'deploy', 'instalar', 'loader', 'asi', 'arranque', 'tutorial'],
  body: `
<h1>Quickstart</h1>
<p class="lead">De cero a un plugin corriendo en Vice City. Si solo quieres <b>escribir un mod</b>
(no tocar el SDK), salta a <a href="#/plantilla-proyecto">Plantilla de proyecto</a>: <code>dotnet
new gtabridge-plugin</code> + <code>dotnet build -t:Deploy</code>.</p>

<div class="callout tip">
  <span class="callout-title">¿Prefieres no usar la terminal?</span>
  <b>GTABridge Studio</b> crea, lista, compila, despliega y lanza plugins con botones, con pestaña
  Juego (plugins y tail del log), Dev loop, cambio de versión, galería de ejemplos, comprobación de
  actualizaciones, tema claro/oscuro e idioma castellano/inglés. Se descarga como
  <code>GTABridge.Studio-0.3.1.zip</code> en el release de GitHub y necesita el SDK de .NET 8 o
  superior. La CLI de esta página sigue siendo el camino documentado.
</div>

<h2>Requisitos</h2>
<ul>
  <li><b>Windows</b> (net48 solo compila en Windows).</li>
  <li><b>.NET SDK 6.0 o superior</b> (probado con 11.0). Trae <code>dotnet build</code> y su MSBuild.</li>
  <li><b>Targeting pack de .NET Framework 4.8</b> (lo instala Visual Studio o el
      <i>Developer Pack</i>). Si falta, el build falla con <code>MSB3644</code>.</li>
  <li><b>GTA Vice City 1.0 EN</b> con <i>Ultimate ASI Loader</i> (el juego ya trae <code>vorbisFile.dll</code>).</li>
</ul>

<div class="callout tip">
  <span class="callout-title">¿Solo un mod? Usa el paquete publicado</span>
  No compiles el SDK a mano: instala la plantilla desde nuget.org.
  ${Docs.bash`
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod
`}
  La plantilla ya trae <code>net48</code>/<code>x86</code>, la referencia a
  <code>GTABridge.VC</code> y el despliegue. Ver <a href="#/plantilla-proyecto">Plantilla de proyecto</a>.
</div>

<h2>1. Compilar el SDK</h2>
${Docs.bash`
dotnet build GTABridge.Managed.slnf              # SDK + tools de desarrollo (Debug)
dotnet build GTABridge.Managed.slnf -c Release   # Release
`}
<p><code>GTABridge.Managed.slnf</code> es la solución filtrada sin el loader C++/CLI. El SDK y las
herramientas de desarrollo salen en <code>&lt;proyecto&gt;\\bin\\&lt;Configuración&gt;\\</code>. Las
dependencias (EasyHook, <code>System.Memory</code>…) se restauran con NuGet.</p>

<h2>2. Compilar el loader (solo si cambia el arranque)</h2>
<p>El loader (<code>GTABridgeLoader</code>) se convierte en <code>GTABridgeLoader.asi</code>. Ya hay una
copia versionada en <code>GTABridgeLoader\\prebuilt\\</code> y el paquete NuGet la incluye: no hace falta
compilarlo para usar el SDK. Solo se recompila si cambia el arranque, y <b>no</b> se compila con
<code>dotnet build</code>: es C++/CLI y necesita el MSBuild de Visual Studio.</p>
${Docs.bash`
$MSB = "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe"
& $MSB GTABridgeLoader\\GTABridgeLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 ^
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 ^
  /p:OutDir="$env:TEMP\\opencode\\loader\\" /v:minimal /nologo
`}
<p>El proyecto pide <code>v141</code> y SDK <code>10.0.17763.0</code>; pasa <code>PlatformToolset</code>
y <code>WindowsTargetPlatformVersion</code> con lo que tengas instalado. La salida va a la
<b>raíz</b> del juego (junto a <code>gta-vc.exe</code>), no a <code>GTABridge\\</code>.</p>

<h2>3. Desplegar en el juego</h2>
<p><code>Build</code> <b>no</b> copia nada al juego. El único camino es el target <code>Deploy</code>,
que lee <code>GameFolder</code> de <code>local.props</code> (recomendado, gitignored) o de la variable
de entorno <code>GTABRIDGE_GAME_FOLDER</code>:</p>
${Docs.bash`
Copy-Item local.props.example local.props
notepad local.props        # GTABRIDGE_GAME_FOLDER = ...\\Grand Theft Auto Vice City\\GTABridge\\

dotnet build GTABridge.Managed.slnf -t:Deploy
`}
<p>El SDK copia el runtime completo (<code>GTABridge.dll</code>, <code>.pdb</code>,
<code>EasyHook*.dll</code>, <code>System.*.dll</code>); cada mod copia su <code>X.net.dll</code> y la
copia recién compilada de <code>GTABridge.dll</code>. Además, si <code>gta-vc.exe</code> está en la
carpeta padre, deja <code>GTABridgeLoader.asi</code> a su lado: no hay que descargarlo aparte. Cierra
el juego antes de desplegar o la copia falla con <code>Access denied</code>.</p>
${Docs.text`
Grand Theft Auto Vice City\\
├── GTABridgeLoader.asi                 <- automático (viaja en el paquete)
└── GTABridge\\
    ├── GTABridge.dll                <- runtime del SDK
    ├── MiPlugin.net.dll             <- tu plugin (TODO *.net.dll de aquí se carga)
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.*.dll                 <- Buffers, Collections.Immutable, Memory, ...
`}

<h2>4. Arrancar</h2>
<p>Lanza <code>gta-vc.exe</code> <b>desde su carpeta</b> (doble clic). Si el directorio de trabajo no
contiene <code>gta-vc.exe</code>, el arranque revienta. En la consola deberías ver:</p>
${Docs.text`
[GTABridge] VC 10en | <ruta> | hooks: N | plugins: 1
[GTABridge] loaded MiPlugin
`}
<p>El log completo está en <code>GTABridge\\logs\\gtabridge-&lt;fecha&gt;.log</code>.</p>

<table>
  <thead><tr><th>Señal</th><th>Significado</th></tr></thead>
  <tbody>
    <tr><td><code>hooks: 0</code></td><td>El build no es 1.0 EN: <code>GameEvents</code> no enganchó y no habrá eventos.</td></tr>
    <tr><td>Consola vacía</td><td>Mira <code>%TEMP%\\GTABridge.startup.log</code>. Si no existe, <code>Init</code> no corrió (loader/CWD).</td></tr>
    <tr><td>Plugin que "desaparece"</td><td>Excepción en el ctor. Casi siempre SDK desplegado desfasado.</td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">Versión de API = versión de plugins</span>
  Un <code>GTABridge.dll</code> viejo junto a plugins nuevos provoca
  <code>System.MissingMethodException</code> en el constructor del plugin y el plugin
  <b>no se carga</b>. Recompila y despliega el SDK y los plugins a la vez.
</div>

<h2>Siguiente paso</h2>
<p>Crea un proyecto con la plantilla y escribe tu primer plugin:</p>
<div class="card-grid">
  <a class="card" href="#/plantilla-proyecto"><h3>Plantilla de proyecto →</h3><p><code>dotnet new gtabridge-plugin</code> y <code>dotnet build -t:Deploy</code>.</p></a>
  <a class="card" href="#/tutorial-plugin"><h3>Tu primer plugin →</h3><p>Paso a paso con la fachada <code>Game</code>.</p></a>
  <a class="card" href="#/guia-migracion"><h3>Migración desde Sanny →</h3><p>Traduce tus scripts de Sanny Builder a C#.</p></a>
</div>
`
});
