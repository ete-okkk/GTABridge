GTABridgeDocs.page({
  id: 'home',
  lang: 'en',
  group: 'inicio',
  title: 'Introduction',
  order: 1,
  summary: 'Documentation overview: what GTABridge is, what you can build and where to start.',
  tags: ['gtabridge', 'sdk', 'plugin', 'mod', 'vice city', 'introduction', 'home', 'documentation', 'getting started'],
  body: `
<section class="hero">
  <p class="hero-kicker">// documentation · GTA Vice City 1.0 EN</p>
  <h1>GTABridge</h1>
  <p class="hero-lead">
    A C# SDK for writing plugins and mods for <b>GTA Vice City 1.0 EN</b>. It wraps the game's real
    classes, functions and structures so you can write normal C# —with events, hooks, scripting and
    drawing— instead of fighting pointers and memory addresses.
  </p>
  <p class="hero-sub">
    This site is the complete manual: step-by-step guides, API reference generated from the source,
    the Sanny/CLEO-style command layer, compilable examples and recipes for specific tasks. You do
    not need to know anything about the engine to start; it is worth reading the rules in the
    "Before you start" section, though.
  </p>
  <div class="hero-actions">
    <a class="btn btn-primary" href="#/quickstart">Get started <span aria-hidden="true">→</span></a>
    <a class="btn" href="#/tutorial-plugin">Your first plugin</a>
    <a class="btn" href="#/api-index">API reference</a>
  </div>
</section>

<h2 id="primeros-pasos">First steps</h2>
<p class="section-intro">
  The recommended path for your first time. Each page is independent, but in this order you avoid
  the classic installation, deployment and plugin-loading mistakes.
</p>
<ol class="steps">
  <li class="step">
    <span class="step-num">01</span>
    <div>
      <h3><a href="#/quickstart">Prepare the environment</a></h3>
      <p>Build the SDK, choose the game folder and deploy. It covers what to install, how to check
      that the loader starts and what to look for in the log when something does not load.</p>
    </div>
  </li>
  <li class="step">
    <span class="step-num">02</span>
    <div>
      <h3><a href="#/plantilla-proyecto">Create your project</a></h3>
      <p>The <code>dotnet new</code> template and the minimal <code>.csproj</code> for a precompiled
      plugin: <code>net48</code>, <code>x86</code>, <code>X.net.dll</code> output and automatic
      deployment into the game's <code>GTABridge</code> folder.</p>
    </div>
  </li>
  <li class="step">
    <span class="step-num">03</span>
    <div>
      <h3><a href="#/tutorial-plugin">Write the first plugin</a></h3>
      <p>From zero to running: a key, an on-screen message and a vehicle. It explains the lifecycle,
      <code>GameTicking</code>, <code>GameEvents</code> and how to debug with the loader log.</p>
    </div>
  </li>
</ol>

<h2 id="que-puedes-hacer">What you can build</h2>
<p class="section-intro">
  The SDK covers the 199 plugin-sdk headers for Vice City. These are the most used areas, with the
  page that explains each one and the reference where the exact signature lives.
</p>
<div class="link-grid">
  <a class="link-card" href="#/ref-entidades">
    <span class="link-card-tag">Entities</span>
    <h3>Peds, vehicles and objects</h3>
    <p>Create, move, damage and delete entities with the correct factories. It covers the native
    layouts, the pools and the checks that keep you from holding a dead handle.</p>
  </a>
  <a class="link-card" href="#/ref-scripting">
    <span class="link-card-tag">Scripting</span>
    <h3>Opcodes and scripts</h3>
    <p>Run any Vice City opcode from C# with <code>Scripting.Invoke</code>, read and write global or
    local variables, and wrap whatever has no typed wrapper.</p>
  </a>
  <a class="link-card" href="#/ref-comandos">
    <span class="link-card-tag">Easy layer</span>
    <h3>Sanny-style commands</h3>
    <p><code>Ped</code>, <code>Car</code>, <code>Player</code>, <code>World</code>, <code>Text</code>
    and the rest of the classes, with <code>Script</code>, <code>Wait</code> and automatic cleanup
    through <code>MissionScope</code>.</p>
  </a>
  <a class="link-card" href="#/guia-eventos">
    <span class="link-card-tag">Game loop</span>
    <h3>Events and hooks</h3>
    <p>Subscribe to <code>GameTicking</code>, <code>Draw</code>, <code>DrawHud</code>, keyboard and
    session lifecycle, or hook native functions with <code>Memory.HookEx</code> and its trampoline.</p>
  </a>
  <a class="link-card" href="#/ref-dibujo">
    <span class="link-card-tag">Interface</span>
    <h3>HUD and D3D8 overlay</h3>
    <p>Draw text, sprites, rectangles and menus with <code>CFont</code> and <code>CSprite2d</code>,
    or build your own overlay on Direct3D 8 with drawing events.</p>
  </a>
  <a class="link-card" href="#/ref-mundo">
    <span class="link-card-tag">World</span>
    <h3>Streaming, weather and camera</h3>
    <p>Request models before creating entities, and control weather, time, traffic density, camera,
    radar, blips, zones and 3D markers.</p>
  </a>
</div>

<h2 id="dos-formas">Two ways to write the same mod</h2>
<p class="section-intro">
  You can go down to the engine classes (<code>CPed</code>, <code>CVehicle</code>,
  <code>CWorld</code>…) or use the command layer, which looks like Sanny Builder but with types,
  <code>yield</code> and automatic cleanup. Both can be mixed in the same plugin.
</p>
<div class="code-pair">
  <div class="code-pair-col">
    <h4>Game facade / VC classes</h4>
    ${Docs.csharp`
CPed ped = CPed.FindPlayerPed();
ped.Health = 150.0f;

CVehicle car = CVehicle.Create(210, 1);
car.Placement.pos = ped.Placement.pos;
CWorld.Add(car);
`}
  </div>
  <div class="code-pair-col">
    <h4>GTABridge.Gameplay (Sanny style)</h4>
    ${Docs.csharp`
Ped me = Player.Local.Ped;
me.Health = 150;

yield return Streaming.LoadModel(Model.Infernus);
Car car = Car.Create(Model.Infernus, me.Position, 90f);
Blip.AddForCar(car, BlipColor.Yellow);
`}
  </div>
</div>
<p>
  The first way is the classic SDK: full control and access to the native structure. The second is
  the one used by people coming from CLEO: named commands, safe handles and a <code>Script</code>
  that can pause with <code>Wait</code>. The
  <a href="#/guia-migracion">Sanny → GTABridge migration guide</a> translates both styles side by side.
</p>

<h2 id="referencia">Reference and recipes</h2>
<div class="link-grid link-grid-compact">
  <a class="link-card" href="#/api-index">
    <span class="link-card-tag">API</span>
    <h3>Class index</h3>
    <p>446 types with constructors, methods, properties, fields, signatures and parameters,
    generated from the source code.</p>
  </a>
  <a class="link-card" href="#/tutorial-plugin">
    <span class="link-card-tag">Tutorial</span>
    <h3>Your first plugin</h3>
    <p>A thirty-line plugin, from creating the file to seeing it run in game.</p>
  </a>
  <a class="link-card" href="#/recetas-vehiculos">
    <span class="link-card-tag">Recipes</span>
    <h3>Snippets by task</h3>
    <p>Vehicles, HUD, player, characters, scripting and keyboard: the minimal code to solve each
    case without reading the whole SDK.</p>
  </a>
  <a class="link-card" href="#/glosario">
    <span class="link-card-tag">Help</span>
    <h3>Glossary and errors</h3>
    <p>What every engine term means and the pitfalls that have already cost a crash, explained so
    you do not repeat them.</p>
  </a>
</div>

<h2 id="antes-de-empezar">Before you start</h2>
<div class="callout warn">
  <span class="callout-title">GTA Vice City 1.0 EN only</span>
  The SDK addresses are those of <code>gta-vc.exe</code> <b>1.0 EN</b>. On another build they do not
  match and the game crashes. <code>GameInfo</code> detects it and only installs the events when it
  matches; look at <code>hooks: N</code> in the console. GTA III and San Andreas are frozen.
</div>
<div class="callout info">
  <span class="callout-title">How a plugin is loaded</span>
  The loader (<code>GTABridgeLoader.asi</code>) injects <code>GTABridge.dll</code>, starts
  <code>Main.Init()</code> and loads the <code>*.net.dll</code>, <code>*.cs</code> and <code>*.vb</code>
  files from the game's <code>GTABridge</code> folder. A precompiled plugin <b>must</b> be named
  <code>X.net.dll</code>.
</div>
<div class="callout tip">
  <span class="callout-title">Naming convention</span>
  The namespace is <code>GTABridge</code>; the assembly is <code>GTABridge.dll</code>; the packages
  are <code>GTABridge.VC</code> and <code>GTABridge.VC.Templates</code>. If you come from GTASDK.NET,
  the migration guide explains the rename and the API changes.
</div>

<h2 id="estado">Project status</h2>
<table>
  <thead><tr><th>Game</th><th>Status</th><th>What it includes</th></tr></thead>
  <tbody>
    <tr>
      <td>Vice City (1.0 EN)</td>
      <td><span class="badge ok">Complete</span></td>
      <td>The 199 plugin-sdk VC headers, the <code>GTABridge.Gameplay</code> layer and the API reference.</td>
    </tr>
    <tr>
      <td>GTA III</td>
      <td><span class="badge todo">Frozen</span></td>
      <td>Out of scope until further notice; not built in CI.</td>
    </tr>
    <tr>
      <td>San Andreas</td>
      <td><span class="badge todo">Frozen</span></td>
      <td>Out of scope until further notice; not built in CI.</td>
    </tr>
  </tbody>
</table>

<div class="callout info">
  <span class="callout-title">Keep going</span>
  If you already know the SDK and are looking for something specific, use search (<kbd>/</kbd>) or
  go straight to the <a href="#/api-index">class index</a>. If you come from Sanny/CLEO, start with
  <a href="#/ref-comandos">Easy commands</a> and the
  <a href="#/guia-migracion">migration guide</a>.
</div>
`
});
