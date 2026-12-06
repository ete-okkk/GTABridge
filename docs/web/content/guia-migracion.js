GTABridgeDocs.page({
  id: 'guia-migracion',
  group: 'guias',
  title: 'Migración Sanny → GTABridge',
  order: 5,
  summary: 'Traduce un script de Sanny Builder a C#: equivalencias, ejemplos lado a lado y las trampas que ya nos costaron un crash.',
  tags: ['migracion', 'sanny', 'scm', 'cleo', 'opcode', 'equivalencias', 'ped', 'car', 'blip',
         'mission', 'missionscope', 'streaming', 'scriptstring', 'zonekey', 'navzonekey', 'wait',
         'model', 'gxt', 'tutorial'],
  body: `
<h1>Migración de Sanny Builder a GTABridge</h1>
<p class="lead">Vienes de Sanny Builder, sabes lo que hace <code>CREATE_CHAR</code> y quieres el
mismo resultado en C#. Esta guía traduce las construcciones habituales, muestra el mismo script en
los dos lenguajes y reúne las trampas que en este proyecto ya costaron un crash.</p>

<div class="callout info">
  <span class="callout-title">No hay transpilador</span>
  GTABridge <b>no interpreta</b> <code>.scm</code> ni ejecuta scripts de Sanny: reescribes el
  script con clases de C# que llaman a los mismos opcodes del motor. La ventaja es que tienes
  compilador, depurador, IntelliSense y el resto de .NET; el precio es que el flujo de control
  (<code>if</code>, <code>while</code>, <code>goto</code>) se escribe en C#, no con saltos.
</div>

<div class="callout tip">
  <span class="callout-title">La referencia de la capa fácil</span>
  Si ya sabes qué comando quieres, <a href="#/ref-comandos">Comandos fáciles</a> documenta
  <code>Ped</code>, <code>Car</code>, <code>Player</code>, <code>World</code>, <code>Text</code>,
  <code>Hud</code>, <code>Streaming</code> y el resto de clases, con sus reglas y los comandos que
  más se usan. La lista completa está en la <a href="#/api-index">referencia API</a>.
</div>

<h2>1. El cambio de modelo mental</h2>
<p>Un script de Sanny es una lista de líneas que el motor ejecuta y salta con <code>GOTO</code>. En
GTABridge el equivalente es una <b>corrutina</b>: un método <code>IEnumerator Main()</code> que
cede el turno con <code>yield return</code>. El motor del SDK la avanza una vez por frame, igual
que un script de <code>main.scm</code>.</p>

<table>
  <thead><tr><th>En Sanny</th><th>En GTABridge</th><th>Por qué</th></tr></thead>
  <tbody>
    <tr><td>Script lineal con <code>wait</code></td><td><code>class MiScript : Script</code></td><td>El SDK lo descubre como un plugin normal (<code>*.net.dll</code>).</td></tr>
    <tr><td><code>0001: wait 1000 ms</code></td><td><code>yield return Wait.Ms(1000);</code></td><td>La corrutina se reanuda cuando se cumple la espera.</td></tr>
    <tr><td><code>0002: jump @label</code> / <code>004D: jump_if_false</code></td><td><code>if</code>, <code>else</code>, <code>for</code>, <code>while</code></td><td>No hay etiquetas ni <code>GOTO</code>: el compilador estructura el flujo.</td></tr>
    <tr><td><code>0050: gosub @sub</code> / <code>0051: return</code></td><td>Un método normal o un <code>IEnumerator</code> anidado</td><td>Se compone con <code>yield return OtroMetodo();</code>.</td></tr>
    <tr><td><code>$GLOBAL</code></td><td>Un campo o propiedad de la clase</td><td>El estado del script vive en el objeto, no en la tabla global del SCM.</td></tr>
    <tr><td><code>0@</code>, <code>1@</code>, <code>var</code></td><td>Variables locales de C#</td><td>El compilador comprueba tipos y ámbitos.</td></tr>
    <tr><td><code>$PLAYER_CHAR</code> / <code>$PLAYER_ACTOR</code></td><td><code>Player.Local</code> / <code>Player.Local.Ped</code></td><td>El jugador 0 es el protagonista de una partida normal.</td></tr>
    <tr><td>Handle <code>0@</code> de un ped o coche</td><td><code>Ped</code>, <code>Car</code>, <code>Blip</code>…</td><td>Estructuras con <code>Exists</code>, no enteros sueltos.</td></tr>
    <tr><td><code>#MALE01</code>, <code>#INFERNUS</code></td><td><code>Model.Male01</code>, <code>Model.Infernus</code></td><td>El nombre se resuelve contra el <code>.ide</code>; no hay ids cableados.</td></tr>
    <tr><td>Limpiar a mano al final</td><td><code>using (MissionScope.Begin(...))</code></td><td>El scope borra o marca lo creado dentro, aunque el script falle.</td></tr>
  </tbody>
</table>

<h2>2. Tabla de equivalencias</h2>
<p>Los opcodes que más se usan. La segunda columna es el miembro curado (o el wrapper generado) que
llama al mismo nativo; si algo no está, <code>Native.Call</code> sigue disponible.</p>

<table>
  <thead><tr><th>Sanny</th><th>GTABridge</th><th>Nota</th></tr></thead>
  <tbody>
    <tr><td><code>0247: request_model</code></td><td><code>Streaming.RequestModel(model)</code></td><td>Pide; no carga. Dentro de un <code>Script</code>: <code>yield return Streaming.LoadModel(model);</code></td></tr>
    <tr><td><code>0248: has_model_loaded</code></td><td><code>Streaming.HasModelLoaded(model)</code> / <code>model.IsLoaded</code></td><td>Hay que bombear la cola; <code>LoadModel</code> lo hace por ti.</td></tr>
    <tr><td><code>038B: load_all_models_now</code></td><td><code>Streaming.Pump()</code></td><td>Bloqueante. <b>Nunca en bucle</b>: usa <code>LoadModel</code>.</td></tr>
    <tr><td><code>009A: create_char</code></td><td><code>Ped.Create(model, pos, heading)</code></td><td>El modelo debe estar cargado; si no, lanza una excepción con la llamada que falta.</td></tr>
    <tr><td><code>00A5: create_car</code></td><td><code>Car.Create(model, pos, heading)</code></td><td>Elige la subclase nativa correcta (coche, barco, avión…).</td></tr>
    <tr><td><code>00A1: set_char_coordinates</code></td><td><code>ped.Position = pos;</code></td><td>También <code>ped.SetPosition(pos)</code>.</td></tr>
    <tr><td><code>0173: set_char_heading</code></td><td><code>ped.SetHeading(grados)</code></td><td>Grados, como Sanny. La API nativa usa radianes.</td></tr>
    <tr><td><code>01B2: give_weapon_to_char</code></td><td><code>ped.GiveWeapon(WeaponType.M4, 60)</code></td><td>El modelo del arma (<code>WeaponModel.M4</code>) debe estar cargado o el arma no se ve.</td></tr>
    <tr><td><code>01B1: give_weapon_to_player</code></td><td><code>Player.Local.GiveWeapon(WeaponType.M4, 200)</code></td><td>Mismo requisito de streaming para verla.</td></tr>
    <tr><td><code>0187: add_blip_for_char</code></td><td><code>Blip.AddForPed(ped, BlipColor.Yellow)</code></td><td>El blip sigue al ped.</td></tr>
    <tr><td><code>0186: add_blip_for_car</code></td><td><code>Blip.AddForCar(car, ...)</code> / <code>car.AddBlip(...)</code></td><td>El blip sigue al coche.</td></tr>
    <tr><td><code>018A: add_blip_for_coord</code></td><td><code>Blip.AddForCoord(pos, ...)</code></td><td>Un punto fijo del mapa, no una entidad.</td></tr>
    <tr><td><code>0164: remove_blip</code></td><td><code>blip.Remove()</code></td><td>El handle <code>0</code> es válido; no lo trates como “no hay blip”.</td></tr>
    <tr><td><code>009B: delete_char</code> / <code>00A6: delete_car</code></td><td><code>ped.Delete()</code> / <code>car.Delete()</code></td><td>Borrado inmediato. La alternativa de misión es <code>MarkAsNoLongerNeeded()</code>.</td></tr>
    <tr><td><code>01C2/01C3/01C4: MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED</code></td><td><code>ped.MarkAsNoLongerNeeded()</code>, <code>car.MarkAsNoLongerNeeded()</code> o <code>MissionScope.Begin(nombre, CleanupMode.MarkAsNoLongerNeeded)</code></td><td>Deja la entidad y que el streaming la recicle al alejarse.</td></tr>
    <tr><td><code>0222: set_player_health</code></td><td><code>Ped yo = Player.Local.Ped; yo.Health = 200f;</code></td><td><code>Player</code>/<code>Ped</code> son structs: guarda el handle en una variable local antes de asignar una propiedad.</td></tr>
    <tr><td><code>0109: add_score</code></td><td><code>Player.Local.AddMoney(5000);</code></td><td>Dinero del jugador.</td></tr>
    <tr><td><code>010D: alter_wanted_level</code></td><td><code>Player.Local.AlterWantedLevel(3)</code> / <code>SetWantedLevel(3)</code></td><td><code>AlterWantedLevel</code> no aplica la bajada normal.</td></tr>
    <tr><td><code>00BB/00BC: print / print_now</code></td><td><code>Text.Print(GxtKey.M_PASS, 5000)</code></td><td>Clave GXT. El wrapper curado usa <code>PRINT</code> (0xBB); si necesitas el matiz exacto de <code>PRINT_NOW</code>, <code>Native.Call("PRINT_NOW", ...)</code>.</td></tr>
    <tr><td><code>00BA: print_big</code></td><td><code>Text.PrintBig(GxtKey.M_PASS, TextStyle.Middle, 5000)</code></td><td>Estilo y duración explícitos.</td></tr>
    <tr><td><code>03E5: print_help</code></td><td><code>Text.PrintHelp(GxtKey.M_PASS)</code></td><td>La caja de ayuda del juego.</td></tr>
    <tr><td>Texto arbitrario (CLEO)</td><td><code>Text.Print("Mira el blip", 5000)</code></td><td>No es una clave GXT y no tiene el límite de 7 caracteres.</td></tr>
    <tr><td><code>00C0: set_time_of_day</code></td><td><code>Clock.Set(horas, minutos)</code></td><td>Reloj del juego, no del sistema.</td></tr>
    <tr><td><code>01B5/01B6: force_weather</code></td><td><code>World.SetWeather(Weather.Sunny)</code> / <code>World.SetWeatherNow(...)</code></td><td>Con transición o inmediato.</td></tr>
    <tr><td><code>020C: add_explosion</code></td><td><code>World.Explosion(pos, ExplosionType.Rocket)</code></td><td>Explosión visible; no uses el nativo de daño en calle vacía.</td></tr>
    <tr><td><code>0121: is_player_in_zone</code></td><td><code>Zone.IsPlayerIn(NavZoneKey.Beach1)</code></td><td><b>NavZoneKey</b>, no <code>ZoneKey</code>: son tablas distintas.</td></tr>
    <tr><td>Zona informativa de una posición</td><td><code>Zone.At(pos)</code> / <code>Zone.NameAt(pos)</code></td><td>Ahí sí se usa <code>ZoneKey</code> (tabla de <code>info.zon</code>).</td></tr>
    <tr><td>Diccionario y sprite de textura</td><td><code>Txd.LoadDictionary(nombre)</code>, <code>Txd.LoadSprite(slot, nombre)</code>, <code>Txd.Remove()</code></td><td>Nombres de 7 caracteres como máximo.</td></tr>
    <tr><td><code>0581: display_radar</code></td><td><code>Hud.SetRadarVisible(true)</code></td><td>—</td></tr>
    <tr><td>Temporizador / contador</td><td><code>Hud.ShowTimer(id, cuentaAtras, etiqueta)</code>, <code>Hud.ShowCounter(...)</code></td><td>Se ocultan con <code>HideTimer</code>/<code>HideCounter</code>.</td></tr>
    <tr><td>Cualquier opcode sin wrapper</td><td><code>Native.Call("NOMBRE", args...)</code></td><td>También <code>Native.Check</code> para condiciones y <code>Native.Run</code> para salidas.</td></tr>
  </tbody>
</table>

<h2>3. El esqueleto de un script</h2>
<p>Todo lo demás son detalles. Un script con <code>wait</code> es una clase que hereda de
<code>Script</code> y sobreescribe <code>Main</code>:</p>
${Docs.csharp`
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Author = "tu nombre", Version = "1.0.0", Id = "MiScript", Game = "VC")]
public sealed class MiScript : Script
{
    protected override IEnumerator Main()
    {
        // El menú no tiene mundo: espera a que haya partida.
        yield return Wait.Until(() => Game.IsPlaying);

        // ... aquí va el script ...
    }
}
`}
<p>El loader lo descubre igual que cualquier plugin: compilas a <code>MiScript.net.dll</code> y lo
copias a <code>GTABridge\</code>. No hay que tocar <code>main.scm</code> ni instalar CLEO.</p>

<div class="callout tip">
  <span class="callout-title">¿Script o plugin?</span>
  Si el mod es una secuencia con esperas (una misión, un tour, un spawn temporizado), usa
  <code>Script</code>. Si es lógica que corre cada frame, un hook o un overlay, usa
  <code>VCPlugin</code> y suscríbete a <code>GameTicking</code>. Puedes tener los dos en el mismo
  assembly.
</div>

<h2>4. El mismo script, lado a lado</h2>

<h3>4.1 Ped con arma, blip y texto</h3>
<div class="code-pair">
  <div class="code-pair-col">
    <h4>Sanny Builder</h4>
    ${Docs.text`
// Sanny Builder (VC)
thread 'DEMO'

0247: request_model #MALE01
0247: request_model #M4
038B: load_all_models_now

009A: 0@ = create_char 4 #MALE01 at 100.0 100.0 10.0
01B2: give_weapon_to_char 0@ 26 60
0187: 1@ = add_blip_for_char 0@
00BC: print_now 'M_PASS' 5000 1

0001: wait 15000 ms

0164: remove_blip 1@
009B: delete_char 0@
end_thread
`}
  </div>
  <div class="code-pair-col">
    <h4>GTABridge</h4>
    ${Docs.csharp`
[PluginInfo(Author = "tu nombre", Version = "1.0.0",
    Id = "Demo", Game = "VC")]
public sealed class Demo : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);

        using (MissionScope.Begin("Demo"))
        {
            yield return Streaming.LoadModel(Model.Male01);
            yield return Streaming.LoadModel(WeaponModel.M4);

            Ped ped = Ped.Create(Model.Male01,
                new CVector(100f, 100f, 10f));
            ped.GiveWeapon(WeaponType.M4, 60);

            Blip blip = Blip.AddForPed(ped,
                BlipColor.Yellow);
            Text.Print(GxtKey.M_PASS, 5000);

            yield return Wait.Ms(15000);
        }
        // ped, blip y modelos se limpian solos.
    }
}
`}
  </div>
</div>

<ul>
  <li>El <code>038B</code> de Sanny desaparece: <code>Streaming.LoadModel</code> pide el modelo y
      bombea la cola cada frame hasta que está cargado, con tiempo máximo y error claro.</li>
  <li><code>Ped.Create</code> no pide el modelo por ti. Si falta, la excepción te dice exactamente
      qué <code>LoadModel</code> añadir; es la misma regla explícita que en Sanny.</li>
  <li>El handle <code>0@</code> pasa a ser un <code>Ped</code>: tiene <code>Exists</code>,
      <code>Position</code>, <code>Health</code> y métodos con nombre en vez de opcodes sueltos.</li>
  <li>No hay líneas de limpieza: <code>MissionScope</code> registra el ped, el blip y los modelos
      pedidos dentro del bloque y los libera al salir, incluso si el script falla o se cancela.</li>
</ul>

<h3>4.2 Coche con conductor y limpieza de misión</h3>
<p>El patrón clásico de misión: crear el coche, meter al conductor, poner el blip y dejar que el
juego recicle las entidades cuando el jugador se aleje.</p>
${Docs.csharp`
using (MissionScope scope = MissionScope.Begin("Taxi",
    CleanupMode.MarkAsNoLongerNeeded))
{
    yield return Streaming.LoadModel(Model.Taxi);
    yield return Streaming.LoadModel(Model.Male01);

    Car taxi = Car.Create(Model.Taxi, Player.Local.Position, 90f);
    Ped driver = Ped.Create(Model.Male01, taxi.Position);

    taxi.WarpPedIn(driver);
    Blip blip = taxi.AddBlip(BlipColor.Yellow);

    // La misión termina cuando el coche o el conductor desaparecen.
    yield return Wait.Until(() => !taxi.Exists || !driver.Exists);
}
`}
<p>Con <code>CleanupMode.MarkAsNoLongerNeeded</code> el coche y el conductor se quedan en el mundo y
el juego los recicla al alejarse, igual que <code>MARK_CAR_AS_NO_LONGER_NEEDED</code>. Los modelos
siempre se marcan; los blips se borran porque no tienen equivalente de “marcar”.</p>

<h3>4.3 Jugador: vida, dinero, arma y nivel de búsqueda</h3>
<table>
  <thead><tr><th>Sanny Builder</th><th>GTABridge</th></tr></thead>
  <tbody>
    <tr>
      <td>${Docs.text`
0222: set_player_health 0 200
0109: add_score 0 5000
01B1: give_weapon_to_player 0 26 200
010D: alter_wanted_level 0 3
`}</td>
      <td>${Docs.csharp`
yield return Streaming.LoadModel(WeaponModel.M4);

Player tommy = Player.Local;
tommy.Health = 200f;
tommy.AddMoney(5000);
tommy.GiveWeapon(WeaponType.M4, 200);
tommy.SetWantedLevel(3);
`}</td>
    </tr>
  </tbody>
</table>

<h2>5. Condiciones, bucles y variables</h2>
<p>Lo que en Sanny es <code>00D6</code> + <code>004D</code> + etiquetas, en C# es un
<code>if</code>. Un bucle con <code>wait 0</code> es un <code>while</code> que cede el turno cada
vuelta; <b>si no cede, el juego se congela</b>.</p>

<table>
  <thead><tr><th>Sanny Builder</th><th>GTABridge</th></tr></thead>
  <tbody>
    <tr>
      <td>${Docs.text`
00D6: if 0
8118:   not is_char_dead 0@
004D: jump_if_false @FIN
// ...
:FIN
`}</td>
      <td>${Docs.csharp`
if (!ped.Exists)
{
    // ...
}
`}</td>
    </tr>
    <tr>
      <td>${Docs.text`
:LOOP
0001: wait 0 ms
00D6: if 0
8118:   not is_char_dead 0@
004D: jump_if_false @END
// ...
0002: jump @LOOP
:END
`}</td>
      <td>${Docs.csharp`
while (ped.Exists)
{
    // ...
    yield return null;   // wait 0: obligatorio dentro del bucle
}
`}</td>
    </tr>
    <tr>
      <td>${Docs.text`
0050: gosub @MIFUNC
:MIFUNC
// ...
0051: return
`}</td>
      <td>${Docs.csharp`
private IEnumerator MIFunc()
{
    // ...
    yield return Wait.Frames(1);
}

// En Main:
yield return MIFunc();
`}</td>
    </tr>
  </tbody>
</table>

<p>Las variables también son las de C#: un campo de la clase si dura todo el script, una local si
solo vive en un bloque. Los números aleatorios, las listas y las cadenas son los de .NET
(<code>Random</code>, <code>List&lt;T&gt;</code>, <code>string</code>); no hace falta portar los
comandos de matemáticas del SCM.</p>

<div class="callout warn">
  <span class="callout-title">Un bucle largo siempre lleva yield</span>
  El runtime limita a 256 continuaciones por frame y lanza una excepción si encadenas corrutinas sin
  esperar, pero no puede interrumpir un <code>while (true) { }</code> síncrono: eso cuelga el juego.
  La regla es la misma que en Sanny: cada vuelta de un bucle de juego necesita su <code>wait 0</code>.
</div>

<h2>6. Las trampas que ya nos costaron un crash</h2>

<h3>6.1 Streaming explícito: pedir, cargar, crear</h3>
<p>El orden es el de Sanny, sin magia detrás:</p>
${Docs.csharp`
Streaming.RequestModel(Model.Male01);
Streaming.Pump();                         // LOAD_ALL_MODELS_NOW
Ped ped = Ped.Create(Model.Male01, pos);
`}
<p>Dentro de un <code>Script</code> la forma corta es
<code>yield return Streaming.LoadModel(Model.Male01);</code>. <code>LoadModel</code> no esconde el
streaming: pide el modelo y devuelve una espera que bombea la cola cada frame hasta que está en
memoria. Si el modelo no llega en 15 s, lanza una excepción con el estado del streaming en vez de
esperar para siempre.</p>

<h3>6.2 <code>ScriptString</code>: 7 caracteres, no un <code>string</code> crudo</h3>
<p>Los argumentos de texto que viajan a un opcode son <code>ScriptString</code> (8 bytes fijos: 7
caracteres + terminador). Pasar un <code>string</code> crudo lanza
<code>NotSupportedException</code>; un nombre de 8 caracteres se truncaría. Las clases curadas
(<code>Text</code>, <code>Txd</code>, <code>Zone</code>, <code>GxtKey</code>) envuelven y validan
por ti; si llamas a <code>Scripting.Invoke</code> a mano, envuelve tú:</p>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR,
    actor, new ScriptString("PLAYER2"));
`}
<div class="callout warn">
  <span class="callout-title">Texto on-screen ≠ clave GXT</span>
  <code>PRINT_NOW</code> resuelve el texto contra <code>american.gxt</code>: si no es una clave, no
  se ve. Para texto libre usa <code>Text.Print("...")</code>, que pasa por el buffer nativo
  persistente de <code>CMessages</code> y no tiene el límite de 7 caracteres.
</div>

<h3>6.3 <code>ZoneKey</code> no es <code>NavZoneKey</code></h3>
<p>Hay dos tablas de zonas y dos tipos:</p>
<ul>
  <li><code>ZoneKey</code> sale de <code>data/info.zon</code> y se usa con
      <code>Zone.At(pos)</code> para saber en qué zona informativa estás.</li>
  <li><code>NavZoneKey</code> sale de <code>data/navig.zon</code> y es lo que aceptan
      <code>IS_PLAYER_IN_ZONE</code>, <code>IS_CHAR_IN_ZONE</code>,
      <code>GET_RANDOM_CHAR_IN_ZONE</code> y los <code>SET_ZONE_*</code>.</li>
</ul>
<p>Pasar un <code>ZoneKey</code> a un opcode de zona no devuelve <code>false</code>: el juego busca
la etiqueta en la tabla equivocada, obtiene <code>0xFFFF</code> y acaba leyendo una dirección no
mapeada (<b>AV</b> en <code>0x004DD75A</code>). El tipo impide el error en compilación; con la
sobrecarga de <code>string</code>, la etiqueta se valida antes de llamar al juego.</p>
${Docs.csharp`
if (Zone.IsPlayerIn(NavZoneKey.Beach1))
    Text.Print("Estás en la playa");

ZoneInfo info = Zone.At(Player.Local.Position);   // tabla de info.zon
`}

<h3>6.4 El reloj de <code>Wait.Ms</code> al cargar partida</h3>
<p><code>Game.IsPlaying</code> se pone a <code>true</code> durante la carga, antes de que el mundo
esté listo. El reloj de milisegundos del juego (<code>CTimer</code>) se reinicia a 0 al cargar, así
que una espera anclada al valor anterior podía quedarse colgada durante minutos. El runtime usa un
reloj monotónico: <code>Wait.Ms</code>, <code>Streaming.LoadModel</code> y
<code>World.GameTimeMs</code> nunca ven el tiempo hacia atrás.</p>
<p>Aun así, si el script no debe tocar el mundo hasta que haya jugador, espera explícitamente:</p>
${Docs.csharp`
yield return Wait.Until(() => Game.IsPlaying && Game.Player != null);
`}

<h3>6.5 Modelos tipados, no cadenas sueltas</h3>
<p>Los ejemplos usan <code>Model.Male01</code> y <code>Model.Taxi</code>. El nombre se resuelve
contra el <code>.ide</code> y se cachea, así que una conversión total que reescriba los ids sigue
funcionando. Un <code>string</code> se convierte implícitamente, útil cuando el nombre viene de un
archivo de configuración, pero en código normal usa el catálogo tipado:</p>
${Docs.csharp`
Ped.Create(Model.Male01, pos);        // bien
Ped.Create("male01", pos);            // funciona, pero no lo uses en código fijo
Model.Find("male01");                 // resuelve y lanza si no existe
Model.TryFind(nombreDeConfig, out Model m);   // sin excepción para datos externos
`}

<h3>6.6 Handles: <code>Exists</code>, no comparaciones con 0</h3>
<p><code>default(Ped)</code> no es “el ped 0”: es un handle sin asignar. Comprueba
<code>Exists</code>, que valida puntero y pool, y detecta un slot reciclado tras cargar partida.</p>
${Docs.csharp`
if (ped.Exists)
    ped.SetHealth(100f);

// Mal: el slot 0 de la pool puede ser un ped vivo.
if (ped.Handle != 0) { /* ... */ }
`}

<h3>6.7 Todo en el hilo del juego</h3>
<p>Los opcodes tocan estado global del motor. <code>Script.Main</code>, <code>GameTicking</code> y
los eventos ya corren en el hilo del juego; no lances un <code>Thread</code> ni un
<code>Task</code> que llame a la API. Si necesitas trabajo pesado, calcula fuera y aplica el
resultado en el siguiente tick.</p>

<h3>6.8 Limpieza y reinicio</h3>
<p><code>MissionScope</code> limpia las entidades que se crean dentro mientras hay un script activo.
Al cargar partida o empezar una nueva, los handles viejos dejan de valer: el runtime reinicia la
corrutina y vuelve a llamar a <code>Main</code>. Guarda tu estado propio en campos y resetéalo en
<code>OnRestart</code>; no intentes reutilizar un <code>Ped</code> de la partida anterior.</p>
${Docs.csharp`
protected override void OnRestart()
{
    _miPed = default(Ped);   // el mundo anterior ya no existe
}
`}

<h2>7. Lo que no se traduce 1:1</h2>
<ul>
  <li><b>Etiquetas y <code>GOTO</code></b>: no existen. Usa <code>if</code>, <code>while</code>,
      métodos y corrutinas.</li>
  <li><b>Tabla de variables globales del SCM</b>: no la necesitas. El estado vive en campos de la
      clase. Si de verdad tienes que leer una global del juego, está
      <code>CTheScripts.Globals(offset)</code>.</li>
  <li><b>Opcodes sin wrapper</b>: usa <code>Native.Call</code>/<code>Native.Check</code> o el
      wrapper generado de la clase (<code>Generated/Commands</code>). El catálogo completo está en
      la <a href="#/api-index">referencia API</a>.</li>
  <li><b>Cambiar el modelo del jugador a un personaje especial</b>: el modelo cambia, pero la
      animación y las texturas se rompen. Usa las skins oficiales de Tommy
      (<code>PLAYER2</code>…<code>PLAY12</code>) y mira la
      <a href="#/recetas-personaje">receta de personaje</a>.</li>
  <li><b>Texto GXT</b>: GTABridge guarda la clave, no el texto. No copies cadenas de
      <code>american.gxt</code>; usa <code>GxtKey.*</code> o <code>Text.Print(string)</code> para
      texto propio.</li>
  <li><b>CLEO y <code>.cleo</code> ajenos</b>: el proyecto no implementa la ABI de CLEO ni ejecuta
      scripts de terceros. Si el mod depende de un plugin CLEO, hay que portar esa parte.</li>
</ul>

<h2>8. Receta: portar un script paso a paso</h2>
<ol>
  <li><b>Decide el tipo.</b> ¿Secuencia con esperas? <code>Script</code>. ¿Lógica por frame o hook?
      <code>VCPlugin</code>.</li>
  <li><b>Saca la lista de modelos.</b> Cada <code>#MODELO</code> pasa a <code>Model.X</code> (o
      <code>WeaponModel.X</code> si es un arma). Añade un <code>yield return
      Streaming.LoadModel(...)</code> por cada uno antes de crear la entidad.</li>
  <li><b>Saca la lista de entidades.</b> Peds, coches, objetos, blips. Todo lo que se cree dentro
      de la misión va dentro de un <code>using (MissionScope.Begin(...))</code>.</li>
  <li><b>Traduce condiciones.</b> <code>00D6</code> + <code>004D</code> → <code>if</code>;
      <code>IS_CHAR_DEAD</code> → <code>!ped.Exists</code> o el wrapper correspondiente.</li>
  <li><b>Traduce esperas.</b> <code>wait 0</code> → <code>yield return null</code>;
      <code>wait N</code> → <code>yield return Wait.Ms(N)</code>.</li>
  <li><b>Borra la limpieza manual.</b> Quita <code>delete_char</code>, <code>delete_car</code>,
      <code>remove_blip</code> y <code>mark_*</code>: el scope lo hace. Si quieres el comportamiento
      de “marcar”, elige <code>CleanupMode.MarkAsNoLongerNeeded</code>.</li>
  <li><b>Prueba en partida.</b> Compila a <code>X.net.dll</code>, copia a
      <code>GTABridge\</code> y mira el log. Los errores de streaming y de modelo salen con el
      nombre exacto y la llamada que falta.</li>
</ol>

<div class="callout tip">
  <span class="callout-title">Criterio de cierre de la fase</span>
  Un script de 30 líneas que crea un ped con arma, un blip y un texto, y lo limpia, debería salir
  de esta guía y de la <a href="#/recetas-vehiculos">receta de vehículos</a> en menos de 15 minutos.
  Si algo de eso no está claro, la documentación tiene un fallo, no tú.
</div>

<h2>9. Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/quickstart"><h3>Quickstart →</h3><p>Compilar, desplegar y arrancar el primer plugin.</p></a>
  <a class="card" href="#/ref-scripting"><h3>Scripting y opcodes →</h3><p>Invoke, Command, ScriptString y variables.</p></a>
  <a class="card" href="#/recetas-scripting"><h3>Opcodes desde C# →</h3><p>Casos concretos: explosión, clima, hora.</p></a>
  <a class="card" href="#/recetas-vehiculos"><h3>Receta: vehículos →</h3><p>Spawnear un coche con streaming explícito.</p></a>
  <a class="card" href="#/ref-mundo"><h3>Mundo y streaming →</h3><p>Modelos, clima, zonas y reloj.</p></a>
  <a class="card" href="#/gotchas"><h3>Reglas duras →</h3><p>Las trampas que ya nos costaron un crash.</p></a>
</div>
`
});
