GTABridgeDocs.page({
  id: 'quickstart',
  lang: 'en',
  group: 'empezar',
  title: 'Quickstart',
  order: 1,
  summary: 'Build the SDK, deploy to the game and start your first plugin.',
  tags: ['build', 'dotnet', 'deploy', 'install', 'loader', 'asi', 'startup', 'tutorial'],
  body: `
<h1>Quickstart</h1>
<p class="lead">From zero to a plugin running in Vice City. If you only want to <b>write a mod</b>
(without touching the SDK), skip to <a href="#/plantilla-proyecto">Project template</a>:
<code>dotnet new gtabridge-plugin</code> + <code>dotnet build -t:Deploy</code>.</p>

<div class="callout tip">
  <span class="callout-title">Would you rather not use the terminal?</span>
  <b>GTABridge Studio</b> creates, lists, builds, deploys and launches plugins with buttons, with a
  Game tab (plugins and log tail), dev loop, version switching, example gallery, update check,
  light/dark theme and Spanish/English language. It is downloaded as
  <code>GTABridge.Studio-0.3.1.zip</code> in the GitHub release and needs the .NET 8 SDK or later.
  The CLI on this page is still the documented path.
</div>

<h2>Requirements</h2>
<ul>
  <li><b>Windows</b> (net48 only builds on Windows).</li>
  <li><b>.NET SDK 6.0 or later</b> (tested with 11.0). It brings <code>dotnet build</code> and its MSBuild.</li>
  <li><b>.NET Framework 4.8 targeting pack</b> (installed by Visual Studio or the
      <i>Developer Pack</i>). If it is missing, the build fails with <code>MSB3644</code>.</li>
  <li><b>GTA Vice City 1.0 EN</b> with <i>Ultimate ASI Loader</i> (the game already ships <code>vorbisFile.dll</code>).</li>
</ul>

<div class="callout tip">
  <span class="callout-title">Just one mod? Use the published package</span>
  Do not build the SDK by hand: install the template from nuget.org.
  ${Docs.bash`
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod
`}
  The template already brings <code>net48</code>/<code>x86</code>, the reference to
  <code>GTABridge.VC</code> and deployment. See <a href="#/plantilla-proyecto">Project template</a>.
</div>

<h2>1. Build the SDK</h2>
${Docs.bash`
dotnet build GTABridge.Managed.slnf              # SDK + development tools (Debug)
dotnet build GTABridge.Managed.slnf -c Release   # Release
`}
<p><code>GTABridge.Managed.slnf</code> is the filtered solution without the C++/CLI loader. The SDK and
the development tools end up in <code>&lt;project&gt;\\bin\\&lt;Configuration&gt;\\</code>. The
dependencies (EasyHook, <code>System.Memory</code>…) are restored with NuGet.</p>

<h2>2. Build the loader (only if the startup changes)</h2>
<p>The loader (<code>GTABridgeLoader</code>) becomes <code>GTABridgeLoader.asi</code>. There is already a
versioned copy in <code>GTABridgeLoader\\prebuilt\\</code> and the NuGet package includes it: you do not
need to build it to use the SDK. It is only rebuilt if the startup changes, and it is <b>not</b> built
with <code>dotnet build</code>: it is C++/CLI and needs Visual Studio's MSBuild.</p>
${Docs.bash`
$MSB = "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe"
& $MSB GTABridgeLoader\\GTABridgeLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 ^
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 ^
  /p:OutDir="$env:TEMP\\opencode\\loader\\" /v:minimal /nologo
`}
<p>The project asks for <code>v141</code> and SDK <code>10.0.17763.0</code>; pass
<code>PlatformToolset</code> and <code>WindowsTargetPlatformVersion</code> with whatever you have
installed. The output goes to the game's <b>root</b> (next to <code>gta-vc.exe</code>), not to
<code>GTABridge\\</code>.</p>

<h2>3. Deploy to the game</h2>
<p><code>Build</code> does <b>not</b> copy anything to the game. The only path is the <code>Deploy</code>
target, which reads <code>GameFolder</code> from <code>local.props</code> (recommended, gitignored) or
from the <code>GTABRIDGE_GAME_FOLDER</code> environment variable:</p>
${Docs.bash`
Copy-Item local.props.example local.props
notepad local.props        # GTABRIDGE_GAME_FOLDER = ...\\Grand Theft Auto Vice City\\GTABridge\\

dotnet build GTABridge.Managed.slnf -t:Deploy
`}
<p>The SDK copies the full runtime (<code>GTABridge.dll</code>, <code>.pdb</code>,
<code>EasyHook*.dll</code>, <code>System.*.dll</code>); each mod copies its <code>X.net.dll</code> and the
freshly built copy of <code>GTABridge.dll</code>. In addition, if <code>gta-vc.exe</code> is in the
parent folder, it leaves <code>GTABridgeLoader.asi</code> next to it: you do not need to download it
separately. Close the game before deploying or the copy fails with <code>Access denied</code>.</p>
${Docs.text`
Grand Theft Auto Vice City\\
├── GTABridgeLoader.asi                 <- automatic (ships with the package)
└── GTABridge\\
    ├── GTABridge.dll                <- SDK runtime
    ├── MiPlugin.net.dll             <- your plugin (EVERY *.net.dll here is loaded)
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.*.dll                 <- Buffers, Collections.Immutable, Memory, ...
`}

<h2>4. Start it</h2>
<p>Launch <code>gta-vc.exe</code> <b>from its folder</b> (double click). If the working directory does
not contain <code>gta-vc.exe</code>, startup blows up. In the console you should see:</p>
${Docs.text`
[GTABridge] VC 10en | <path> | hooks: N | plugins: 1
[GTABridge] loaded MiPlugin
`}
<p>The full log is in <code>GTABridge\\logs\\gtabridge-&lt;date&gt;.log</code>.</p>

<table>
  <thead><tr><th>Signal</th><th>Meaning</th></tr></thead>
  <tbody>
    <tr><td><code>hooks: 0</code></td><td>The build is not 1.0 EN: <code>GameEvents</code> did not hook and there will be no events.</td></tr>
    <tr><td>Empty console</td><td>Check <code>%TEMP%\\GTABridge.startup.log</code>. If it does not exist, <code>Init</code> did not run (loader/CWD).</td></tr>
    <tr><td>Plugin that “disappears”</td><td>Exception in the ctor. Almost always an outdated deployed SDK.</td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">API version = plugin version</span>
  An old <code>GTABridge.dll</code> next to new plugins causes
  <code>System.MissingMethodException</code> in the plugin constructor and the plugin
  <b>does not load</b>. Rebuild and deploy the SDK and the plugins at the same time.
</div>

<h2>Next step</h2>
<p>Create a project with the template and write your first plugin:</p>
<div class="card-grid">
  <a class="card" href="#/plantilla-proyecto"><h3>Project template →</h3><p><code>dotnet new gtabridge-plugin</code> and <code>dotnet build -t:Deploy</code>.</p></a>
  <a class="card" href="#/tutorial-plugin"><h3>Your first plugin →</h3><p>Step by step with the <code>Game</code> facade.</p></a>
  <a class="card" href="#/guia-migracion"><h3>Migrating from Sanny →</h3><p>Translate your Sanny Builder scripts to C#.</p></a>
</div>
`
});
