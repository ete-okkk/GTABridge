GTABridgeDocs.page({
  id: 'home',
  group: 'inicio',
  title: 'Introducción',
  order: 1,
  summary: 'Presentación de la documentación: qué es GTABridge, qué puedes hacer y por dónde empezar.',
  tags: ['gtabridge', 'sdk', 'plugin', 'mod', 'vice city', 'introduccion', 'inicio', 'documentacion'],
  body: `
<section class="hero">
  <p class="hero-kicker">// documentación · GTA Vice City 1.0 EN</p>
  <h1>GTABridge</h1>
  <p class="hero-lead">
    Un SDK en C# para crear plugins y mods de <b>GTA Vice City 1.0 EN</b>. Envuelve las clases,
    funciones y estructuras reales del juego para que puedas escribir C# normal —con eventos,
    hooks, scripting y dibujo— en vez de pelear con punteros y direcciones de memoria.
  </p>
  <p class="hero-sub">
    Esta web es el manual completo: guías paso a paso, referencia de la API generada desde el
    código, la capa de comandos estilo Sanny/CLEO, ejemplos que se compilan y recetas para resolver
    casos concretos. No hace falta saber nada del motor para empezar; sí conviene leer las reglas
    de la sección «Antes de empezar».
  </p>
  <div class="hero-actions">
    <a class="btn btn-primary" href="#/quickstart">Empezar <span aria-hidden="true">→</span></a>
    <a class="btn" href="#/tutorial-plugin">Tu primer plugin</a>
    <a class="btn" href="#/api-index">Referencia API</a>
  </div>
</section>

<h2 id="primeros-pasos">Primeros pasos</h2>
<p class="section-intro">
  El recorrido recomendado si es tu primera vez. Cada página es independiente, pero en este orden
  evitas los errores clásicos de instalación, despliegue y carga de plugins.
</p>
<ol class="steps">
  <li class="step">
    <span class="step-num">01</span>
    <div>
      <h3><a href="#/quickstart">Prepara el entorno</a></h3>
      <p>Compila el SDK, elige la carpeta del juego y despliega. Incluye qué instalar, cómo
      comprobar que el loader arranca y qué mirar en el log cuando algo no carga.</p>
    </div>
  </li>
  <li class="step">
    <span class="step-num">02</span>
    <div>
      <h3><a href="#/plantilla-proyecto">Crea tu proyecto</a></h3>
      <p>La plantilla <code>dotnet new</code> y el <code>.csproj</code> mínimo para un plugin
      precompilado: <code>net48</code>, <code>x86</code>, salida <code>X.net.dll</code> y despliegue
      automático en la carpeta <code>GTABridge</code> del juego.</p>
    </div>
  </li>
  <li class="step">
    <span class="step-num">03</span>
    <div>
      <h3><a href="#/tutorial-plugin">Escribe el primer plugin</a></h3>
      <p>De cero a funcionar: una tecla, un mensaje en pantalla y un vehículo. Explica el ciclo de
      vida, <code>GameTicking</code>, <code>GameEvents</code> y cómo depurar con el log del loader.</p>
    </div>
  </li>
</ol>

<h2 id="que-puedes-hacer">Qué puedes hacer</h2>
<p class="section-intro">
  El SDK cubre los 199 headers de plugin-sdk para Vice City. Estas son las áreas que más se usan,
  con la página que explica cada una y la referencia donde está la firma exacta.
</p>
<div class="link-grid">
  <a class="link-card" href="#/ref-entidades">
    <span class="link-card-tag">Entidades</span>
    <h3>Peds, vehículos y objetos</h3>
    <p>Crea, mueve, daña y elimina entidades con las fábricas correctas. Incluye los layouts
    nativos, los pools y las comprobaciones para no quedarte con un handle muerto.</p>
  </a>
  <a class="link-card" href="#/ref-scripting">
    <span class="link-card-tag">Scripting</span>
    <h3>Opcodes y scripts</h3>
    <p>Ejecuta cualquier opcode de Vice City desde C# con <code>Scripting.Invoke</code>, lee y
    escribe variables globales o locales, y encapsula lo que no tenga wrapper tipado.</p>
  </a>
  <a class="link-card" href="#/ref-comandos">
    <span class="link-card-tag">Capa fácil</span>
    <h3>Comandos estilo Sanny</h3>
    <p><code>Ped</code>, <code>Car</code>, <code>Player</code>, <code>World</code>, <code>Text</code>
    y el resto de clases, con <code>Script</code>, <code>Wait</code> y limpieza automática con
    <code>MissionScope</code>.</p>
  </a>
  <a class="link-card" href="#/guia-eventos">
    <span class="link-card-tag">Ciclo de juego</span>
    <h3>Eventos y hooks</h3>
    <p>Suscríbete a <code>GameTicking</code>, <code>Draw</code>, <code>DrawHud</code>, teclado y
    ciclo de partida, o engancha funciones nativas con <code>Memory.HookEx</code> y su trampolín.</p>
  </a>
  <a class="link-card" href="#/ref-dibujo">
    <span class="link-card-tag">Interfaz</span>
    <h3>HUD y overlay D3D8</h3>
    <p>Dibuja texto, sprites, rectángulos y menús con <code>CFont</code> y <code>CSprite2d</code>,
    o monta un overlay propio sobre Direct3D 8 con eventos de dibujo.</p>
  </a>
  <a class="link-card" href="#/ref-mundo">
    <span class="link-card-tag">Mundo</span>
    <h3>Streaming, clima y cámara</h3>
    <p>Pide modelos antes de crear entidades, controla clima, hora, densidad de tráfico, cámara,
    radar, blips, zonas y marcadores 3D.</p>
  </a>
</div>

<h2 id="dos-formas">Dos formas de escribir el mismo mod</h2>
<p class="section-intro">
  Puedes bajar al detalle con las clases del motor (<code>CPed</code>, <code>CVehicle</code>,
  <code>CWorld</code>…) o usar la capa de comandos, que se parece a Sanny Builder pero con tipos,
  <code>yield</code> y limpieza automática. Las dos se pueden mezclar en el mismo plugin.
</p>
<div class="code-pair">
  <div class="code-pair-col">
    <h4>Fachada Game / clases VC</h4>
    ${Docs.csharp`
CPed ped = CPed.FindPlayerPed();
ped.Health = 150.0f;

CVehicle coche = CVehicle.Create(210, 1);
coche.Placement.pos = ped.Placement.pos;
CWorld.Add(coche);
`}
  </div>
  <div class="code-pair-col">
    <h4>GTABridge.Gameplay (estilo Sanny)</h4>
    ${Docs.csharp`
Ped yo = Player.Local.Ped;
yo.Health = 150;

yield return Streaming.LoadModel(Model.Infernus);
Car coche = Car.Create(Model.Infernus, yo.Position, 90f);
Blip.AddForCar(coche, BlipColor.Yellow);
`}
  </div>
</div>
<p>
  La primera forma es la del SDK clásico: control total y acceso a la estructura nativa. La segunda
  es la que usa quien viene de CLEO: comandos con nombre, handles seguros y un <code>Script</code>
  que se puede pausar con <code>Wait</code>. La guía
  <a href="#/guia-migracion">Migración Sanny → GTABridge</a> traduce los dos estilos lado a lado.
</p>

<h2 id="referencia">Referencia y ejemplos</h2>
<div class="link-grid link-grid-compact">
  <a class="link-card" href="#/api-index">
    <span class="link-card-tag">API</span>
    <h3>Índice de clases</h3>
    <p>446 tipos con constructores, métodos, propiedades, campos, firmas y parámetros, generados
    desde el código fuente.</p>
  </a>
  <a class="link-card" href="#/ejemplos">
    <span class="link-card-tag">Ejemplos</span>
    <h3>Mods completos</h3>
    <p>Seis proyectos que se compilan y se prueban en partida, desde un spawner hasta un plugin
    modular con NuGet y menú propio.</p>
  </a>
  <a class="link-card" href="#/recetas-vehiculos">
    <span class="link-card-tag">Recetas</span>
    <h3>Snippets por tarea</h3>
    <p>Vehículos, HUD, jugador, personajes, scripting y teclado: el código mínimo para resolver
    cada caso sin leer el SDK entero.</p>
  </a>
  <a class="link-card" href="#/glosario">
    <span class="link-card-tag">Ayuda</span>
    <h3>Glosario y errores</h3>
    <p>Qué significa cada término del motor y las trampas que ya han costado un crash, explicadas
    para que no las repitas.</p>
  </a>
</div>

<h2 id="antes-de-empezar">Antes de empezar</h2>
<div class="callout warn">
  <span class="callout-title">Solo GTA Vice City 1.0 EN</span>
  Las direcciones del SDK son las de <code>gta-vc.exe</code> <b>1.0 EN</b>. En otro build no
  coinciden y el juego crashea. <code>GameInfo</code> lo detecta y solo instala los eventos si
  coincide; mira <code>hooks: N</code> en la consola. GTA III y San Andreas están congelados.
</div>
<div class="callout info">
  <span class="callout-title">Cómo se carga un plugin</span>
  El loader (<code>GTABridgeLoader.asi</code>) inyecta <code>GTABridge.dll</code>, arranca
  <code>Main.Init()</code> y carga los <code>*.net.dll</code>, <code>*.cs</code> y <code>*.vb</code>
  de la carpeta <code>GTABridge</code> del juego. Un plugin precompilado <b>debe</b> llamarse
  <code>X.net.dll</code>.
</div>
<div class="callout tip">
  <span class="callout-title">Convención de nombre</span>
  El espacio de nombres es <code>GTABridge</code>; el assembly, <code>GTABridge.dll</code>; los
  paquetes, <code>GTABridge.VC</code> y <code>GTABridge.VC.Templates</code>. Si vienes de
  GTASDK.NET, la guía de migración explica el renombre y los cambios de API.
</div>

<h2 id="estado">Estado del proyecto</h2>
<table>
  <thead><tr><th>Juego</th><th>Estado</th><th>Qué incluye</th></tr></thead>
  <tbody>
    <tr>
      <td>Vice City (1.0 EN)</td>
      <td><span class="badge ok">Completo</span></td>
      <td>Los 199 headers de plugin-sdk VC, la capa <code>GTABridge.Gameplay</code> y la referencia API.</td>
    </tr>
    <tr>
      <td>GTA III</td>
      <td><span class="badge todo">Congelado</span></td>
      <td>Fuera del alcance hasta nuevo aviso; no se compila en CI.</td>
    </tr>
    <tr>
      <td>San Andreas</td>
      <td><span class="badge todo">Congelado</span></td>
      <td>Fuera del alcance hasta nuevo aviso; no se compila en CI.</td>
    </tr>
  </tbody>
</table>

<div class="callout info">
  <span class="callout-title">Sigue por</span>
  Si ya conoces el SDK y buscas algo concreto, usa la búsqueda (<kbd>/</kbd>) o entra directamente
  al <a href="#/api-index">índice de clases</a>. Si vienes de Sanny/CLEO, empieza por
  <a href="#/ref-comandos">Comandos fáciles</a> y la
  <a href="#/guia-migracion">guía de migración</a>.
</div>
`
});
