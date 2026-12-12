GTABridgeDocs.page({
  id: 'ref-comandos',
  group: 'referencia',
  title: 'Comandos fáciles (Char, Car, Game...)',
  order: 9,
  summary: 'La capa estilo Sanny/CLEO de GTABridge.Gameplay: Ped, Car, Player, World, Text, Hud, Streaming y el resto, con sus reglas y los comandos que más se usan.',
  tags: ['gameplay', 'comandos', 'sanny', 'cleo', 'char', 'ped', 'car', 'player', 'game', 'world',
         'text', 'hud', 'streaming', 'missionscope', 'wait', 'referencia', 'wrapper'],
  body: `
<h1>Comandos fáciles (Char, Car, Game...)</h1>
<p class="lead">Vienes de Sanny Builder o CLEO Redux y quieres el mismo resultado sin tocar punteros:
<code>GTABridge.Gameplay</code> traduce los opcodes de Vice City a clases C# con handles seguros,
enums, <code>Wait</code> y limpieza automática.</p>

<div class="callout info">
  <span class="callout-title">Cobertura</span>
  <b>828</b> comandos con clase, <b>810</b> con wrapper (<b>637</b> generados + <b>173</b> curados),
  <b>90</b> marcados <code>Verified</code> con log de partida y <b>18</b> excluidos con motivo. Los
  <b>637</b> wrappers generados tienen descripción propia (resumen de tres o cuatro frases, parámetros
  y retorno) en el IntelliSense y en la <a href="#/api-index">referencia API</a>. El catálogo completo
  está en <code>docs/comandos-vc.md</code>; la guía larga, en
  <a href="https://github.com/ete-okkk/GTABridge/blob/master/docs/comandos-gameplay.md"
     target="_blank" rel="noopener">docs/comandos-gameplay.md</a>.
</div>

<h2>El modelo: un script es una corrutina</h2>
${Docs.csharp`
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Id = "MiMision", Author = "tu nombre", Version = "1.0.0", Game = "VC")]
public sealed class MiMision : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);   // menu, carga, muerte...
        yield return Streaming.LoadModel(Model.Male01);  // pide y espera
        yield return Streaming.LoadModel(WeaponModel.M4);

        using (MissionScope.Begin("MiMision"))
        {
            Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
            actor.GiveWeapon(WeaponType.M4, 500);
            Blip.AddForPed(actor, BlipColor.Yellow);

            yield return Wait.Ms(15000);
            Text.Print("Fin de la escena", 3000);
        }   // borra el ped y el blip, aunque falle
    }
}
`}

<h2>Las reglas que valen para todo</h2>
<ol>
  <li><b>Hilo del juego.</b> <code>Main</code>, <code>OnTick</code> y los eventos corren ahí. Si
  abres un hilo propio (socket, watcher, WinForms), encola la acción y ejecútala en el tick.</li>
  <li><b>El modelo se pide antes.</b> <code>Ped.Create</code>, <code>Car.Create</code> y
  <code>MapObject.Create</code> no piden streaming: usa
  <code>yield return Streaming.LoadModel(model)</code>. Si falta, lanzan
  <code>GameplayException.ModelNotLoaded</code>. Las armas son otro modelo
  (<code>WeaponModel.M4</code>, <code>WeaponModel.Colt45</code>, etc.): cárgalo antes de
  <code>GiveWeapon</code> o el wrapper también lanza en vez de pedirlo por su cuenta.</li>
  <li><b>Grados, no radianes.</b> <code>SetHeading(90)</code>, <code>Create(..., heading)</code> y
  <code>GetHeading()</code> usan la convención de Sanny.</li>
  <li><b>Un handle puede morir.</b> Comprueba <code>Exists</code>; <code>Delete()</code> es
  inmediato, <code>MarkAsNoLongerNeeded()</code> deja que el streaming lo recicle.</li>
  <li><b><code>MissionScope</code></b> borra o marca lo creado dentro, y cierra <code>UiMode</code>
  al cargar o al salir.</li>
  <li><b><code>Native</code></b> es la escotilla: <code>Native.Call</code>,
  <code>Native.Check</code> y <code>Native.Run</code> para lo que no tenga wrapper.</li>
</ol>

<h2>Mapa de clases</h2>
<table>
  <thead><tr><th>Sanny</th><th>C#</th><th>Cómo se obtiene</th><th>Para qué</th></tr></thead>
  <tbody>
    <tr><td><code>Char</code></td><td><code>Ped</code></td><td><code>Ped.Create</code>, <code>Player.Local.Ped</code>, <code>Car.Driver</code></td><td>Personajes, tareas, salud, armas, animaciones.</td></tr>
    <tr><td><code>Car</code></td><td><code>Car</code></td><td><code>Car.Create</code>, <code>Game.SpawnVehicle</code></td><td>Vehículos, conducción, pintura, daños.</td></tr>
    <tr><td><code>Player</code></td><td><code>Player</code></td><td><code>Player.Local</code></td><td>Dinero, salud, buscado, armas, posición.</td></tr>
    <tr><td><code>World</code></td><td><code>World</code></td><td>estático</td><td>Clima, densidad, suelo, explosiones, limpieza.</td></tr>
    <tr><td><code>Text</code></td><td><code>Text</code></td><td>estático</td><td>Mensajes GXT o texto libre.</td></tr>
    <tr><td><code>Hud</code></td><td><code>Hud</code></td><td>estático</td><td>Radar, timers, contadores, rectángulos y sprites.</td></tr>
    <tr><td><code>Streaming</code></td><td><code>Streaming</code></td><td>estático</td><td>Pedir, esperar y liberar modelos, IFP y TXD.</td></tr>
    <tr><td><code>Camera</code></td><td><code>Camera</code></td><td>estático</td><td>Fundidos, miradas, cámaras fijas.</td></tr>
    <tr><td><code>Blip</code></td><td><code>Blip</code></td><td><code>Blip.AddFor...</code></td><td>Marcadores del radar.</td></tr>
    <tr><td><code>Object</code></td><td><code>MapObject</code></td><td><code>MapObject.Create</code></td><td>Objetos del mapa, física y rotación.</td></tr>
    <tr><td><code>Game</code></td><td><code>GameRules</code></td><td>estático</td><td>Reglas globales: buscado, tráfico, versiones.</td></tr>
    <tr><td><code>Stat</code></td><td><code>Stats</code></td><td>estático</td><td>Estadísticas y progreso de la partida.</td></tr>
    <tr><td><code>Cutscene</code></td><td><code>Cutscene</code></td><td>estático</td><td>Cargar y arrancar cutscenes.</td></tr>
  </tbody>
</table>

<h2>Ped (Char)</h2>
<p><code>Ped</code> es cualquier personaje: el jugador, un peatón, un policía o un actor de misión.
Se crea con <code>Ped.Create</code> después de pedir su modelo, o se obtiene de
<code>Player.Local.Ped</code>, de <code>Car.Driver</code> o con <code>Ped.FromHandle</code>. El
handle pertenece al pool de peds y puede morir si el juego lo recicla, así que comprueba
<code>Exists</code> antes de una tanda de llamadas. La clase cubre tareas de IA, salud y armadura,
armas, animaciones, relaciones y condiciones de área o estado.</p>
${Docs.csharp`
yield return Streaming.LoadModel(Model.Male01);
yield return Streaming.LoadModel(WeaponModel.M4);
Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
actor.GiveWeapon(WeaponType.M4, 300);      // el modelo del arma ya está cargado
actor.SetObjGotoCoordOnFoot(x, y);         // tarea: vuelve al instante
if (!actor.Exists) { /* el juego lo reciclo */ }
`}
<div class="callout warn">
  <span class="callout-title">Armour, no Armor; Exists, no null</span>
  <code>Ped</code> es un struct: para saber si sigue vivo usa <code>Exists</code>, no lo compares
  con <code>null</code>. La fachada usa la grafía británica <code>Health</code> y
  <code>Armour</code>; los comandos Sanny conservan <code>SetHealth</code>,
  <code>AddArmor</code>… pero la propiedad es <code>Armour</code>: <code>ped.Armor</code> no
  existe.
</div>
<p>Los comandos que más se usan: <code>Create</code>, <code>CreateInsideCar</code>,
<code>SetCoordinates</code>, <code>SetHealth</code>/<code>GetHealth</code>,
<code>AddArmor</code>/<code>GetArmor</code>, <code>SetIdle</code>,
<code>SetObjGotoCoordOnFoot</code>, <code>SetObjEnterCarAsDriver</code>,
<code>SetObjLeaveCar</code>, <code>SetObjKillCharOnFoot</code>,
<code>SetObjFleePlayerOnFootAlways</code>, <code>TurnToFaceCoord</code>,
<code>WarpFromCarToCoord</code>, <code>StoreCarIsIn</code>, <code>IsInZone</code>,
<code>IsSittingInCar</code>, <code>GetOffsetInWorldCoords</code>.</p>
<div class="callout warn">
  <span class="callout-title">ZoneKey no es NavZoneKey</span>
  <code>Ped.IsInZone</code> toma <code>NavZoneKey</code> (<code>navig.zon</code>). Un
  <code>ZoneKey</code> (<code>info.zon</code>) en un opcode de zona cae en AV en
  <code>0x004DD75A</code>.
</div>

<h2>Car</h2>
<p><code>Car</code> es un vehículo: coche, moto, barco, helicóptero, avión, tanque o RC.
<code>Car.Create</code> elige la subclase nativa correcta según el <code>.ide</code>; no imites
<code>CREATE_CAR</code> con <code>CAutomobile</code> o el juego revienta. El handle es del pool de
vehículos y puede morir si explota o el streaming lo recicla. Aquí están posición y rumbo, salud y
daños, pintura, tareas de conducción, ocupantes, puertas, sirena y variantes del modelo.</p>
${Docs.csharp`
yield return Streaming.LoadModel(Model.Infernus);
Car coche = Car.Create(Model.Infernus, Player.Local.Position, 90f);
coche.SetColors(1, 1);
coche.GotoCoordinates(new CVector(200f, 300f, 10f));
`}
<p><code>Car.Create</code> elige la subclase nativa correcta (coche, barco, avión, heli, moto,
tanque). No imites <code>CREATE_CAR</code> con <code>CAutomobile</code>. Comandos clave:
<code>SetCoordinates</code>/<code>GetCoordinates</code>, <code>SetHealth</code>/<code>GetHealth</code>,
<code>ChangeColor</code>/<code>GetColors</code>, <code>GotoCoordinates</code>,
<code>SetTempAction</code>, <code>SetRamCar</code>, <code>FreezePosition</code>,
<code>SetCanBurstTires</code>/<code>BurstTire</code>, <code>SwitchSiren</code>,
<code>GetDriver</code>, <code>GetNumberOfPassengers</code>.</p>

<h2>Player</h2>
<p><code>Player</code> es el jugador 0 (<code>Player.Local</code>) o el 1 (<code>Player.From(1)</code>).
La mayoría de métodos comprueban <code>Game.IsPlaying</code> y no hacen nada en el menú o durante la
muerte, así que puedes llamarlos desde <code>OnTick</code> sin comprobar el estado a cada frame.
Cubre dinero, salud, armadura, buscado, armas, posición, vehículo actual y los estados que el HUD
muestra del jugador. Para operaciones que no tienen versión de jugador, conviértelo con
<code>Player.Ped</code>.</p>
${Docs.csharp`
Player.Local.AddMoney(5000);
Player.Local.SetWantedLevel(3);
Player.Local.GiveWeapon(WeaponType.M4, 200);
Player.Local.SetPosition(new CVector(198f, -881f, 9f));
`}
<p><code>Player</code> y <code>Ped</code> son <b>structs</b>: <code>Player.Local.Health = 200f</code>
no compila (CS1612) porque <code>Local</code> es una propiedad. Guarda el handle en una variable
local y asigna ahí: <code>Ped yo = Player.Local.Ped; yo.Health = 200f;</code>. Las llamadas a
métodos (<code>AddMoney</code>, <code>SetWantedLevel</code>, <code>SetPosition</code>) sí funcionan
sobre el temporal.</p>
<p>Métodos curados: <code>Health</code>, <code>Armour</code>, <code>Money</code>,
<code>WantedLevel</code>, <code>AddMoney</code>, <code>GiveWeapon</code>, <code>SetAmmo</code>,
<code>SetControl</code>, <code>SetInvincible</code>, <code>WarpIntoCar</code>... Los opcodes:
<code>AlterWantedLevel</code>, <code>StoreWantedLevel</code>, <code>GetChar</code>,
<code>StoreCarIsIn</code>, <code>IsInAnyCar</code>, <code>SetDrunkenness</code>,
<code>MakeFireProof</code>, <code>SetFreeHealthCare</code>.</p>

<h2>World, Text y Hud</h2>
<p><code>World</code> reúne los cambios globales que no pertenecen a una entidad: clima, hora,
densidad de tráfico, altura del suelo, explosiones, fuegos y limpieza de áreas. <code>Text</code> es
el sistema de mensajes del juego y acepta tanto claves GXT de 7 caracteres como texto libre; este
último pasa por un buffer nativo persistente, así que el juego nunca se queda con un puntero a un
<code>string</code> temporal. <code>Hud</code> es el resto de la interfaz: radar, temporizadores,
contadores, ayuda, rectángulos, sprites, widescreen y parpadeos. Los tres son estáticos y se llaman
por tipo, sin crear nada.</p>
${Docs.csharp`
World.SetWeather(Weather.Sunny);
World.Explosion(pos, ExplosionType.Rocket);
Text.Print("Mira el blip", 5000);          // texto libre
Text.Print(GxtKey.M_PASS, 5000);           // clave GXT
Hud.SetRadarVisible(false);
Hud.ShowTimer(1, true);
Hud.DrawRect(20f, 20f, 200f, 40f, 0, 0, 0, 170);
`}
<p><code>Text.Print(string)</code> usa un buffer nativo persistente: el juego nunca se queda con un
puntero a un <code>string</code> temporal. <code>Hud</code> tiene radar, temporizadores,
contadores, rectángulos, sprites, widescreen y parpadeos.</p>

<h2>Streaming: pedir, esperar, crear</h2>
<p>El streaming no es automático en esta capa: pides el modelo, esperas y creas.
<code>Streaming.LoadModel</code> devuelve un <code>Wait</code> que se compone con
<code>yield return</code>, de modo que el script se pausa sin bloquear el juego. Si creas una
entidad sin pedir su modelo antes, <code>Ped.Create</code>, <code>Car.Create</code> o
<code>MapObject.Create</code> lanzan <code>GameplayException.ModelNotLoaded</code>. Además de
modelos, aquí se cargan colisiones, interiores, animaciones IFP y modelos especiales de cutscene;
libera con <code>MarkModelAsNoLongerNeeded</code> o deja que lo haga el <code>MissionScope</code>.</p>
${Docs.csharp`
yield return Streaming.LoadModel(Model.Infernus);   // pide, bombea y espera
var coche = Car.Create(Model.Infernus, pos, 90f);
// ...
Streaming.MarkModelAsNoLongerNeeded(Model.Infernus);
`}
<p>No hay carga implícita: <code>Streaming.LoadModel</code> devuelve un <code>Wait</code>.
<code>Streaming.Pump</code> existe, pero es bloqueante: no lo uses cada frame.</p>

<h2>Un menú con ratón: UiMode</h2>
<p><code>UiMode</code> es un scope que libera el cursor, bloquea la cámara y el disparo y deja que tu
menú reciba clics sin que el jugador se mueva. Es anidable, se cierra solo con
<code>MissionScope</code>, carga, muerte o Busted, y fuera de partida devuelve un scope inerte, así
que puedes usarlo siempre con <code>using</code>. Para leer los clics, combina
<code>Game.Mouse</code> con tu propio dibujo en <code>GameEvents.DrawHud</code>.</p>
${Docs.csharp`
using (UiMode.Begin())   // cursor visible, cámara y disparo bloqueados
{
    if (Game.Mouse.JustPressed(MouseButton.Left))
        Seleccionar(Game.Mouse.Position);
}
// cursor y look restaurados, sin salto de cámara
`}
<p><code>UiMode</code> es anidable y se cierra solo con <code>MissionScope</code>, carga, muerte o
Busted. Fuera de partida devuelve un scope inerte, así que puedes usarlo siempre con
<code>using</code>.</p>

<h2>Una ventana externa: UiWindow</h2>
<p>Si prefieres una ventana real diseñada en Visual Studio (menús, mapas, inventarios) en vez de dibujar
dentro del juego, <code>UiWindow&lt;TForm&gt;</code> aloja un <code>Form</code> normal sobre el juego: su propio
hilo STA, <code>WS_EX_NOACTIVATE</code> para que un clic nunca le quite el foco al juego, la posición anclada
al área cliente de la ventana del juego, <code>UiMode</code> y el control del jugador mientras está abierta,
y la restauración al morir, ser arrestado, cargar partida o volver al menú. El mod solo escribe el
formulario y tres llamadas.</p>
${Docs.csharp`
public void OnTick()
{
    UiWindow<VCMenu>.Tick(Keys.NumPad7);          // la abre y la cierra

    if (UiWindow<VCMenu>.IsOpen)
    {
        int money = Game.PlayerInfo.Money;        // se lee en el hilo del juego...
        UiWindow<VCMenu>.Post(f => f.SetMoney(money));   // ...se pinta en el de la ventana
    }
}

// dentro del formulario: ventana -> juego, encolado al hilo del juego
private void heal_Click(object sender, EventArgs e)
    => UiWindow<VCMenu>.RunInGame(delegate { Player.Local.SetInvincible(true); });
`}
<p><code>ClickThrough = true</code> la convierte en HUD: cada clic va al juego y el jugador conserva el
control. No se ve sobre fullscreen exclusivo, igual que la consola. Hay un ejemplo completo (el
formulario diseñado en Visual Studio y el plugin de tres llamadas) en <code>examples/UiMenu/</code>.</p>

<p>Un formulario de nivel superior no admite <code>BackColor = Color.Transparent</code>; el fondo
transparente es un <code>TransparencyKey</code> igual al <code>BackColor</code> del formulario (el
Designer de GTABridge lo pone con <b>Window &gt; Transparent background</b> y pinta el damero en el
lienzo). Después, <code>UiWindow&lt;TForm&gt;.BackgroundOpacity</code> (0 por defecto) pone detrás una
ventana translúcida y click-through de <code>BackgroundColor</code>, así el juego se ve a través del
fondo atenuado y los controles mantienen su opacidad; la <code>Opacity</code> del formulario, en
cambio, difumina todo, controles incluidos.</p>
<p>El diseñador es opcional: un <code>Form</code> es una clase que agrega sus controles en el
constructor, así que el formulario también se puede escribir a mano en un solo archivo, sin
<code>.Designer.cs</code>, en cualquier editor. <code>examples/UiMenu.Preview</code> lo abre fuera del
juego para probar pestañas y clics sin cargar una partida.</p>

<h2>Estado: Generated, Ported, Verified</h2>
<ul>
  <li><b>Generated</b>: wrapper del generador; firma y opcode, puede no haberse probado en partida.</li>
  <li><b>Ported</b>: lo cubre un miembro curado revisado a mano.</li>
  <li><b>Verified</b>: ejercitado <b>en partida</b> con log en
  <code>tools/CommandGen/spec/verified.json</code>.</li>
</ul>
<p>«Compila» no cuenta. Si usas un <code>Generated</code> nuevo, pruébalo en partida y añade la
evidencia.</p>

<div class="callout tip">
  <span class="callout-title">Sigue por</span>
  <a href="#/guia-migracion">Migración desde Sanny</a> (equivalencias lado a lado),
  <a href="#/ref-scripting">Scripting y opcodes</a> (<code>Native</code>) y
  <a href="#/api-index">Referencia API</a> (firma exacta de cada wrapper).
</div>
`
});
