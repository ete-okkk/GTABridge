GTASDKDocs.page({
  id: 'tutorial-plugin',
  group: 'empezar',
  title: 'Tu primer plugin (tutorial)',
  order: 4,
  summary: 'Tutorial paso a paso: de un proyecto vacío a un plugin que lee el juego y dibuja.',
  tags: ['tutorial', 'primer plugin', 'paso a paso', 'principiante', 'hola mundo', 'proyecto'],
  body: `
<h1>Tu primer plugin (tutorial)</h1>
<p class="lead">Vamos a construir, paso a paso, un plugin que reacciona a una tecla, lee el estado
del juego y dibuja un texto. Al terminar tendrás un <code>X.net.dll</code> funcionando.</p>

<div class="callout info">
  <span class="callout-title">Requisitos</span>
  El SDK y el loader ya desplegados (ver <a href="#/quickstart">Quickstart</a>). El juego debe
  arrancar mostrando <code>hooks: N</code> con N &gt; 0.
</div>

<h2>Paso 1 — Crea el proyecto</h2>
<p>Proyecto <b>independiente</b> (no dentro de <code>GTASDKNET</code>). Biblioteca de clases
<code>.NET Framework 4.8</code>, plataforma <b>x86</b>, salida <code>MiPlugin.net.dll</code>.</p>
<ul>
  <li>Referencia <code>GTASDKNET.dll</code>.</li>
  <li>Referencia <code>System.Windows.Forms</code> (para el enum <code>Keys</code>).</li>
</ul>

<h2>Paso 2 — Escribe el plugin</h2>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

[PluginInfo(Author = "tu nombre", Version = "1.0")]
public class MiPlugin : VCPlugin
{
    private bool _visible = true;

    public MiPlugin(string[] cmdLine)
    {
        GameTicking += OnTick;         // 1x por frame
        GameEvents.DrawHud += OnHud;   // dibujo encima del HUD
        Console.WriteLine("[MiPlugin] listo: F5 alterna el texto");
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5))
            _visible = !_visible;
    }

    private void OnHud()
    {
        if (!_visible) return;

        CPed ped = CPed.FindPlayerPed();
        CPlayerInfo p = CPlayerInfo.Player1;

        float s = CScreen.Height / 448.0f;
        CFont.SetBackgroundOff();
        CFont.SetScale(0.9f * s, 1.7f * s);
        CFont.SetColor(ref new CRGBA(255, 255, 255, 255));
        CFont.PrintString(20, 20 * s, "Dinero: " + p.Money);
        CFont.PrintString(20, 44 * s, "Vida: " + ped.Health);
    }
}
`}

<h2>Paso 3 — Compila y despliega</h2>
<p>Configura un post-build que copie el <code>.dll</code> <b>y</b> <code>GTASDKNET.dll</code> a la
carpeta del juego:</p>
${Docs.text`
<GameDir>\\GTASDK.NET\\
  MiPlugin.net.dll
  GTASDKNET.dll      <- copia SIEMPRE el SDK junto al plugin
`}

<h2>Paso 4 — Prueba</h2>
<ol>
  <li>Arranca <code>gta-vc.exe</code> desde su carpeta.</li>
  <li>En la consola debe aparecer <code>[MiPlugin] listo</code>.</li>
  <li>Entra en partida: verás el texto; <b>F5</b> lo alterna.</li>
</ol>

<div class="callout danger">
  <span class="callout-title">Si el plugin “desaparece”</span>
  Casi siempre es un <code>MissingMethodException</code> en el constructor: el
  <code>GTASDKNET.dll</code> desplegado es viejo respecto al plugin. Vuelve a copiar ambos.
</div>

<h2>Paso 5 — Siguientes pasos</h2>
<div class="card-grid">
  <a class="card" href="#/guia-hooks"><h3>Engancha funciones →</h3><p>Memory.HookEx.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Spawnea vehículos →</h3><p>CModelInfo + CStreaming.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Más eventos →</h3><p>Draw, DrawMenuMap, Keyboard.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Evita los crashes clásicos.</p></a>
</div>
`
});
