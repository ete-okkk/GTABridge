GTABridgeDocs.page({
  id: 'home',
  group: 'inicio',
  title: 'Introducción',
  order: 1,
  summary: 'Qué es GTABridge, qué ofrece y por dónde empezar.',
  tags: ['gtabridge', 'sdk', 'plugin', 'mod', 'vice city', 'introduccion', 'overview'],
  body: `
<h1>GTABridge</h1>
<p class="lead">
  SDK en C# para crear <b>plugins y mods</b> de <b>GTA Vice City 1.0 EN</b>. Es un wrapper de
  <a href="https://github.com/DK22Pac/plugin-sdk" target="_blank" rel="noopener">plugin-sdk</a>
  (DK22Pac) que expone las clases, funciones y estructuras internas del juego a .NET,
  con eventos por frame, hooks, scripting y overlay Direct3D.
</p>

<div class="callout info">
  <span class="callout-title">GTABridge (antes GTASDK.NET)</span>
  Este proyecto es la continuación de GTASDK.NET (2020). Se renombró en diciembre de 2026 para
  tener identidad propia y un nombre que valga también para GTA III y San Andreas. La licencia
  sigue siendo MIT y el historial se conserva.
</div>

<div class="callout info">
  <span class="callout-title">Referencia API por clase</span>
  Busca cualquier tipo en la barra superior (p. ej. <code>CFont</code>, <code>CWorld</code> o
  <code>PrintString</code>) o entra al <a href="#/api-index">índice de clases</a>. Cada clase, struct y
  enum tiene <b>su propia página</b> con constructores, métodos, propiedades, campos, firmas y
  parámetros, generada desde el código fuente.
</div>

<div class="callout info">
  <span class="callout-title">Estado del proyecto</span>
  El objetivo del proyecto es dejar <b>Vice City 1.0 EN</b> completamente wrappeado respecto a
  plugin-sdk. GTA III y San Andreas están <b>congelados</b>: no son parte del alcance.
</div>

<div class="callout warn">
  <span class="callout-title">Requiere GTA Vice City 1.0 EN</span>
  Las direcciones del SDK son las de <code>gta-vc.exe</code> <b>1.0 EN</b>. En otro build las
  direcciones no coinciden y el juego crashea. <code>GameInfo</code> lo detecta y solo instala los
  eventos si coincide (mira <code>hooks: N</code> en la consola). Ver
  <a href="#/ref-teclas">versiones</a>.
</div>

<h2>Empieza por aquí</h2>
<div class="card-grid">
  <a class="card" href="#/api-index"><h3>Referencia API</h3><p>446 clases, structs y enums con sus miembros.</p></a>
  <a class="card" href="#/quickstart"><h3>Quickstart</h3><p>Compila el SDK, despliega y arranca tu primer plugin.</p></a>
  <a class="card" href="#/plantilla-proyecto"><h3>Plantilla de proyecto</h3><p>El .csproj listo para copiar y pegar.</p></a>
  <a class="card" href="#/tutorial-plugin"><h3>Tu primer plugin</h3><p>Tutorial paso a paso, de cero a funcionar.</p></a>
  <a class="card" href="#/guia-migracion"><h3>Migración desde Sanny</h3><p>Traduce tus scripts de Sanny Builder a C#.</p></a>
  <a class="card" href="#/ref-comandos"><h3>Comandos fáciles</h3><p>Ped, Car, Player, World... con wrappers seguros.</p></a>
  <a class="card" href="#/arquitectura"><h3>Arquitectura</h3><p>Mapa del repo y flujo de arranque del loader.</p></a>
  <a class="card" href="#/guia-hooks"><h3>Guía de hooks</h3><p>Cómo enganchar funciones nativas con HookEx.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Eventos</h3><p>InitGame, Draw, DrawHud, teclado y más.</p></a>
</div>

<h2>Para resolver cosas concretas</h2>
<div class="card-grid">
  <a class="card" href="#/recetas-vehiculos"><h3>Recetas y snippets</h3><p>Spawnear vehículos, HUD, opcodes, jugador…</p></a>
  <a class="card" href="#/ejemplos"><h3>Mods de ejemplo</h3><p>Seis mods completos como plantilla.</p></a>
  <a class="card" href="#/ejemplo-modular"><h3>Plugin modular</h3><p>Varios .cs, NuGet y menú con UiMode.</p></a>
  <a class="card" href="#/recomendaciones"><h3>Recomendaciones</h3><p>Rendimiento, hilos, hooks y estructura.</p></a>
  <a class="card" href="#/guia-despliegue"><h3>Despliegue</h3><p>Instalar y diagnosticar fallos.</p></a>
  <a class="card" href="#/guia-d3d8"><h3>Overlay D3D8</h3><p>El crash con Windowed Mode y sus salidas.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras</h3><p>Las trampas que ya nos costaron un crash.</p></a>
  <a class="card" href="#/glosario"><h3>Glosario</h3><p>Definiciones de los términos técnicos.</p></a>
</div>

<h2>¿Qué puedes hacer con él?</h2>
<ul>
  <li><b>Leer y escribir el estado del juego</b>: entidades, jugador, vehículos, armas, clima, reloj, estadísticas, zonas, radar…</li>
  <li><b>Enganchar funciones nativas</b> (detours) y llamar al original, con <code>Memory.HookEx</code>.</li>
  <li><b>Suscribirte a eventos</b> por frame y de ciclo de juego (<code>GameEvents</code>).</li>
  <li><b>Ejecutar opcodes de script</b> desde .NET (<code>Scripting.Invoke</code>) y manipular variables globales/locales.</li>
  <li><b>Escribir scripts estilo Sanny</b> con <code>GTABridge.Gameplay</code>: <code>Script</code>, <code>Wait</code>, <code>Ped</code>, <code>Car</code>, <code>Model</code>, <code>Streaming</code>, <code>Text</code> y limpieza con <code>MissionScope</code>.</li>
  <li><b>Crear entidades</b> (vehículos, objetos, peds) usando las fábricas correctas.</li>
  <li><b>Dibujar</b> HUD propio con <code>CFont</code>/<code>CSprite2d</code> o un overlay <b>Direct3D 8</b>.</li>
</ul>

<h2>Un vistazo rápido</h2>
${Docs.csharp`
using GTABridge;
using GTABridge.ViceCity;

public class MiPlugin : VCPlugin
{
    public MiPlugin(string[] cmdLine)
    {
        GameTicking += OnTick;
        GameEvents.DrawHud += OnHud;
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5))
        {
            CPed ped = CPed.FindPlayerPed();
            Console.WriteLine($"vida = {ped.Health}");
        }
    }

    private void OnHud()
    {
        CFont.PrintString(40, 60, "Hola desde GTABridge");
    }
}
`}

<div class="callout tip">
  <span class="callout-title">Convención de nombre</span>
  Un plugin precompilado debe llamarse <code>X.net.dll</code> y colocarse en la carpeta
  <code>GTABridge</code> del juego. El loader también compila fuentes <code>.cs</code>/<code>.vb</code>
  en caliente (C# moderno con Roslyn; si no hay toolchain, C# 5).
</div>

<h2>Cobertura actual</h2>
<table>
  <thead><tr><th>Juego</th><th>Estado</th></tr></thead>
  <tbody>
    <tr><td>Vice City (1.0 EN)</td><td><span class="badge ok">Completo</span> — los 199 headers de plugin-sdk VC (bloques 1–18)</td></tr>
    <tr><td>GTA III</td><td><span class="badge todo">Congelado</span></td></tr>
    <tr><td>San Andreas</td><td><span class="badge todo">Congelado</span></td></tr>
  </tbody>
</table>
`
});
