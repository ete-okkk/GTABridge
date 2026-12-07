GTABridgeDocs.page({
  id: 'guia-despliegue',
  lang: 'en',
  group: 'guias',
  title: 'Deployment and troubleshooting',
  order: 3,
  summary: 'How to install, what to look at when something fails and the list of typical symptoms.',
  tags: ['deployment', 'deploy', 'install', 'troubleshooting', 'errors', 'console', 'log', 'missingmethod', 'hooks 0'],
  body: `
<h1>Deployment and troubleshooting</h1>
<p class="lead">Startup has several points where it can fail. This is the guide to
diagnose it quickly.</p>

<h2>What gets deployed and where</h2>
${Docs.text`
Grand Theft Auto Vice City\\
├── GTABridgeLoader.asi                 <- loaded by Ultimate ASI Loader (*.asi in the root); Deploy copies it
└── GTABridge\\
    ├── GTABridge.dll                <- the SDK
    ├── MiPlugin.net.dll             <- EVERY *.net.dll here gets loaded
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.Buffers/Collections.Immutable/Memory/Numerics.Vectors/Runtime.CompilerServices.Unsafe.dll
`}
<p>The plugin can also be a loose <code>.cs</code>/<code>.vb</code> source: the loader
compiles it on the fly (out-of-process Roslyn, modern C#; without a toolchain it falls back to C# 5 and warns).</p>

<h2>Diagnosis order</h2>
<ol>
  <li><b>Does the console exist?</b> <code>Main.Init</code> opens it at the start.</li>
  <li><b>Does <code>%TEMP%\\\\GTABridge.startup.log</code> exist?</b> It is deleted on every startup.
      If it does not exist, <code>Init</code> did not run (loader or CWD problem).</li>
  <li><b>How many hooks?</b> The banner says <code>hooks: N</code>. If N=0, the build is not 1.0 EN.</li>
  <li><b>How many plugins?</b> <code>plugins: N</code> and a <code>loaded X.Y</code> for each one.</li>
</ol>

<h2>Symptoms and causes</h2>
<table>
  <thead><tr><th>Symptom</th><th>Likely cause</th></tr></thead>
  <tbody>
    <tr><td><code>hooks: 0</code></td><td>Build other than VC 1.0 EN. <code>GameEvents</code> does not hook; there will be no events.</td></tr>
    <tr><td>Empty console</td><td>A message written before the console exists leaves all output stuck to a dead handle. Look at the startup log.</td></tr>
    <tr><td>Plugin that “disappears”</td><td>Exception in the ctor (typically <code>MissingMethodException</code>): stale deployed SDK.</td></tr>
    <tr><td>Crash on startup</td><td>The game was not launched from its folder (the CWD does not contain <code>gta-vc.exe</code>).</td></tr>
    <tr><td>Events that do not fire</td><td>N=0 hooks, or a hook nested inside another SDK hook.</td></tr>
    <tr><td><code>0xC0000005</code> crash when creating entities</td><td>Wrong subclass (e.g. a motorbike as <code>CAutomobile</code>). Use <code>CVehicle.Create</code>.</td></tr>
    <tr><td><code>FileLoadException</code> from <code>System.Runtime.CompilerServices.Unsafe</code></td><td>Use of <code>Span&lt;T&gt;</code>/<code>Memory&lt;T&gt;</code> in the game (there are no binding redirects).</td></tr>
  </tbody>
</table>

<h2>Golden rule of deployment</h2>
<div class="callout danger">
  <span class="callout-title">SDK and plugins always as a pair</span>
  An old <code>GTABridge.dll</code> with new plugins blows up in the ctor and the plugin does not
  load (no crash, it is simply not there). Rebuild and copy <b>both</b> at the same time.
</div>

<h2>Development loop</h2>
<p>In the repo, <code>.\dev.ps1</code> replaces the manual cycle: it builds with <code>Deploy</code>,
watches the sources, batches bursts and relaunches <code>gta-vc.exe</code> on save. It reads
<code>GameFolder</code> the same way the build does and derives the executable from the parent folder.</p>
${Docs.bash`
.\\dev.ps1                    # watch, build, deploy and relaunch
.\\dev.ps1 -Once -NoLaunch    # a single pass
.\\dev.ps1 -NoRestart         # you close the game and press Enter
`}
<p>There is no real hot-reload: assemblies live in the default AppDomain and .NET Framework cannot
unload them. Every change is a relaunch.</p>

<h2>Build does not touch the game</h2>
<p><code>dotnet build</code> leaves the output in <code>bin\\Debug\\</code>. Only the
<code>Deploy</code> target copies to the game folder, and it reads <code>GameFolder</code> from
<code>local.props</code> or from <code>GTABRIDGE_GAME_FOLDER</code>:</p>
${Docs.bash`
dotnet build GTABridge.Managed.slnf              # builds; copies nothing to the game
dotnet build GTABridge.Managed.slnf -t:Deploy    # builds and deploys
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Build and deploy from scratch.</p></a>
  <a class="card" href="#/guia-d3d8"><h3>D3D8 overlay →</h3><p>The special case of Windowed Mode.</p></a>
</div>
`
});
