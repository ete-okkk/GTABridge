GTABridgeDocs.page({
  id: 'tutorial-plugin',
  group: 'empezar',
  title: 'Tu primer plugin (tutorial)',
  order: 4,
  summary: 'Tutorial paso a paso: de un proyecto vacío a un plugin que lee el juego y dibuja.',
  tags: ['tutorial', 'primer plugin', 'paso a paso', 'principiante', 'hola mundo', 'proyecto', 'missionscope'],
  body: `
<h1>Tu primer plugin (tutorial)</h1>
<p class="lead">Vamos a construir, paso a paso, un plugin que reacciona a una tecla, muestra estado
en pantalla y, en un segundo paso, un script de 30 líneas que crea un ped con arma, un blip y un
texto y lo limpia solo.</p>

<div class="callout info">
  <span class="callout-title">Requisitos</span>
  .NET SDK 6+ y el juego desplegado con el runtime del SDK (ver <a href="#/quickstart">Quickstart</a>).
  El juego debe arrancar mostrando <code>hooks: N</code> con N &gt; 0.
</div>

<h2>Paso 1 — Crea el proyecto</h2>
<p>Lo más rápido es la plantilla oficial. Genera un proyecto <code>net48</code>/<code>x86</code> con
salida <code>MiPlugin.net.dll</code> y el despliegue ya configurado:</p>
${Docs.bash`
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiPlugin --Author "tu nombre"
cd MiPlugin
Copy-Item local.props.example local.props   # edita la carpeta GTABridge del juego
`}
<p>Desde un clon del SDK puedes usar los paquetes locales de <code>artifacts\</code> con
<code>.\pack.ps1</code> y <code>--Artifacts C:\ruta\al\SDK\artifacts</code>.</p>
<p>Si prefieres hacerlo a mano, el <code>.csproj</code> completo está en
<a href="#/plantilla-proyecto">Plantilla de proyecto</a>.</p>

<h2>Paso 2 — Un plugin de tick y HUD</h2>
<p>Un plugin es una clase que implementa <code>IPlugin</code>. El loader la construye y le llama a
<code>OnTick</code> (cada frame), <code>OnDraw</code> (después del HUD) y <code>Shutdown</code>. La
fachada <code>Game</code> evita tocar opcodes para lo común.</p>
${Docs.csharp`
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Id = "MiPlugin", Author = "tu nombre", Version = "1.0", Game = "VC")]
public class MiPlugin : VCPlugin, IPlugin
{
    private bool _visible = true;

    public void OnTick()
    {
        if (!Game.IsPlaying) return;                 // menú, carga, muerte...

        if (Game.Input.IsKeyJustPressed(Keys.F5))
            _visible = !_visible;
    }

    public void OnDraw()
    {
        if (!_visible) return;

        Game.Hud.Print("F5: mostrar/ocultar", 20f, 20f);
        Game.Hud.Print("Dinero: " + Game.Player.Money, 20f, 44f);
        Game.Hud.Print("Vida: " + Game.Player.Health, 20f, 68f);
    }

    public void Shutdown() { }
}
`}
<p>El tick corre <b>cada frame</b>: no hagas trabajo pesado ahí (ni <code>Console.WriteLine</code>
por frame). El estado que no cambia se cachea.</p>

<h2>Paso 3 — El script de 30 líneas</h2>
<p>Para una secuencia con esperas (una misión, un tour, un spawn temporizado) usa <code>Script</code>:
el runtime avanza un <code>IEnumerator</code> por frame, igual que un hilo de <code>main.scm</code>.
<code>MissionScope</code> borra lo creado al salir, aunque el script falle.</p>
<p>Crea <code>Demo.cs</code> junto a <code>Plugin.cs</code> y pega esto:</p>
${Docs.csharp`
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Id = "Demo", Author = "tu nombre", Version = "1.0", Game = "VC")]
public sealed class Demo : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);   // espera a que haya partida

        using (MissionScope.Begin("Demo"))
        {
            yield return Streaming.LoadModel(Model.Male01);
            yield return Streaming.LoadModel(WeaponModel.M4);

            Ped ped = Ped.Create(Model.Male01, Player.Local.Position);   // junto al jugador
            ped.GiveWeapon(WeaponType.M4, 60);

            Blip blip = Blip.AddForPed(ped, BlipColor.Yellow);
            Text.Print("Demo: mira al ped", 5000);

            yield return Wait.Ms(15000);
        }
        // ped, blip y modelos se limpian solos.
    }
}
`}
<p>El script se compila en el mismo <code>X.net.dll</code> y el loader lo descubre como cualquier
plugin. No hay que tocar <code>main.scm</code> ni instalar CLEO. El texto va como cadena literal a
propósito: las claves GXT con marcadores (por ejemplo <code>M_PASS</code>, que lleva <code>$H</code>)
se imprimen con el marcador tal cual.</p>

<h2>Paso 4 — Compila y despliega</h2>
${Docs.bash`
dotnet build -t:Deploy
`}
<p><code>Deploy</code> copia el <code>MiPlugin.net.dll</code> <b>y</b> el <code>GTABridge.dll</code>
recién compilado a la carpeta de plugins. Cierra el juego antes de desplegar.</p>

<h2>Paso 5 — Prueba</h2>
<ol>
  <li>Arranca <code>gta-vc.exe</code> desde su carpeta.</li>
  <li>En el log (<code>GTABridge\\logs\\</code>) debe aparecer <code>loaded MiPlugin</code>.</li>
  <li>Entra en partida: verás el HUD; <b>F5</b> lo alterna. El <code>Demo</code> crea el ped a los
      pocos segundos y lo limpia a los 15.</li>
</ol>

<p>Al arrancar se abre una consola negra con el log. Es normal, pero tapa el juego un momento y le
roba el foco: ciérrala o arrástrala, o arráncalo con <code>GTABRIDGE_CONSOLE=0</code> para no
crearla (el log sigue en <code>GTABridge\\logs\\</code>).</p>

<div class="callout danger">
  <span class="callout-title">Si el plugin “desaparece”</span>
  Casi siempre es un <code>MissingMethodException</code> en el constructor: el
  <code>GTABridge.dll</code> desplegado es viejo respecto al plugin. Vuelve a desplegar ambos.
</div>

<h2>Paso 6 — Sin la fachada (API nativa)</h2>
<p>Si necesitas dibujar con la fuente del juego o leer estado que la fachada no expone, puedes usar
las clases de <code>GTABridge.ViceCity</code> directamente desde un <code>VCPlugin</code> clásico:</p>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "tu nombre", Version = "1.0")]
public class MiPlugin : VCPlugin
{
    public MiPlugin(string[] cmdLine)
    {
        GameTicking += OnTick;         // 1x por frame
        GameEvents.DrawHud += OnHud;   // dibujo encima del HUD
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5))
            Console.WriteLine("vida = " + CPed.FindPlayerPed().Health);
    }

    private void OnHud()
    {
        float s = CScreen.Height / 448.0f;
        CFont.SetBackgroundOff();
        CFont.SetScale(0.9f * s, 1.7f * s);
        var blanco = new CRGBA(255, 255, 255, 255);
        CFont.SetColor(ref blanco);
        CFont.PrintString(20, 20 * s, "Dinero: " + CPlayerInfo.Player1.Money);
    }
}
`}

<h2>Paso 7 — Siguientes pasos</h2>
<div class="card-grid">
  <a class="card" href="#/guia-migracion"><h3>Migración desde Sanny →</h3><p>Scripts con esperas, modelos y limpieza.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Spawnea vehículos →</h3><p>Modelo, streaming y clase correcta.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Más eventos →</h3><p>Draw, DrawHud, DrawMenuMap, Keyboard.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Evita los crashes clásicos.</p></a>
</div>
`
});
