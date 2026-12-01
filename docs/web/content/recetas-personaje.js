GTASDKDocs.page({
  id: 'recetas-personaje',
  group: 'recetas',
  title: 'Cambiar el modelo del jugador y darle un arma',
  order: 7,
  summary: 'Cargar un personaje especial (p. ej. Lance) y aplicarlo al jugador, y darle un arma con munición.',
  tags: ['receta', 'snippet', 'skin', 'modelo', 'personaje', 'especial', 'special', 'actor', 'lance',
         'igbuddy', 'arma', 'm4', 'give_weapon', 'opcode', '023c', '0352', '0353', 'dress', 'undress'],
  body: `
<h1>Cambiar el modelo del jugador y darle un arma</h1>
<p class="lead">En Vice City, cambiar la apariencia de Tommy se hace con <b>personajes especiales</b>: se
carga un modelo por nombre en un <i>slot</i> y se aplica al actor del jugador. Dar un arma es un opcode
aparte. Todo se hace desde <code>GameTicking</code> (hilo del juego).</p>

<h2>La secuencia</h2>
<table>
  <thead><tr><th>Paso</th><th>Opcode</th><th>Valor</th><th>Qué hace</th></tr></thead>
  <tbody>
    <tr><td>1</td><td><code>LOAD_SPECIAL_CHARACTER</code></td><td>0x23C</td><td>Carga el modelo (DFF) en un slot (1–21).</td></tr>
    <tr><td>2</td><td><code>LOAD_ALL_MODELS_NOW</code></td><td>0x38B</td><td>Procesa la petición de carga.</td></tr>
    <tr><td>3</td><td><code>HAS_SPECIAL_CHARACTER_LOADED</code></td><td>0x23D</td><td>Espera a que el modelo esté cargado.</td></tr>
    <tr><td>4</td><td><code>UNDRESS_CHAR</code></td><td>0x352</td><td><b>set_actor … skin_to 'NOMBRE'</b> — aplica el modelo.</td></tr>
    <tr><td>5</td><td><code>DRESS_CHAR</code></td><td>0x353</td><td><b>refresh_actor</b> — reconstruye el actor con el modelo nuevo.</td></tr>
    <tr><td>6</td><td><code>GIVE_WEAPON_TO_CHAR</code></td><td>0x1B2</td><td>Da arma + munición al actor.</td></tr>
  </tbody>
</table>
<div class="callout warn">
  <span class="callout-title">Los nombres de los opcodes engañan</span>
  En el SDK, <code>UNDRESS_CHAR</code> (0x352) es en realidad <b>set_actor skin_to</b> y
  <code>DRESS_CHAR</code> (0x353) es <b>refresh_actor</b>. Es exactamente lo que hacen los scripts del
  juego: <code>0352: set_actor $PLAYER_ACTOR skin_to 'PLAYER'</code> seguido de
  <code>0353: refresh_actor $PLAYER_ACTOR</code>.
</div>

<h2>Personajes especiales de VC</h2>
<p>El nombre es el del modelo <code>.dff</code>. Hay 21 slots (1–21). Algunos útiles:</p>
<table>
  <thead><tr><th>Nombre</th><th>Personaje</th></tr></thead>
  <tbody>
    <tr><td><code>IGBUDDY</code></td><td><b>Lance Vance</b></td></tr>
    <tr><td><code>IGDIAZ</code></td><td>Ricardo Diaz</td></tr>
    <tr><td><code>IGKEN</code></td><td>Ken Rosenberg</td></tr>
    <tr><td><code>IGPHIL</code></td><td>Phil Cassidy</td></tr>
    <tr><td><code>IGCANDY</code></td><td>Candy Suxxx</td></tr>
    <tr><td><code>IGSONNY</code></td><td>Sonny Forelli</td></tr>
    <tr><td><code>PLAYER2</code>…<code>PLAYER9</code>, <code>PLAY10</code>…<code>PLAY12</code></td><td>Trajes de Tommy</td></tr>
    <tr><td><code>PLAYER</code></td><td>Tommy (modelo por defecto; para volver a él).</td></tr>
  </tbody>
</table>

<h2>Código completo</h2>
<p>Al pulsar <b>O</b>: carga a Lance, lo aplica al jugador y le da una <b>M4 con 60 balas</b>.</p>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

[PluginInfo(Author = "demo", Version = "1.0")]
public class CambiarSkin : VCPlugin
{
    private bool _loading;
    private int _frames;

    public CambiarSkin(string[] cmdLine)
    {
        GameTicking += OnTick;
    }

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.O))
        {
            // 1) Pedir la carga del modelo de Lance (IGBUDDY) en el slot 1
            Scripting.Invoke((short)ScriptCommands.LOAD_SPECIAL_CHARACTER, 1, new ScriptString("IGBUDDY"));
            _loading = true;
            _frames = 0;
        }

        if (!_loading) return;

        // 2) Procesar la carga (cada frame hasta que esté lista)
        Scripting.Invoke((short)ScriptCommands.LOAD_ALL_MODELS_NOW);
        _frames++;

        if (!CStreaming.HasSpecialCharLoaded(1))
        {
            if (_frames >= 300) { _loading = false; Console.WriteLine("no cargó IGBUDDY; cancelado"); }
            return;   // no aplicar el modelo hasta que esté cargado
        }
        _loading = false;

        // Handle de script del actor del jugador (el mismo que $PLAYER_ACTOR)
        int actor = CPools.GetPedRef(CPed.FindPlayerPed());

        // 4) Aplicar el modelo  5) refrescar el actor
        Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR, actor, new ScriptString("IGBUDDY"));
        Scripting.Invoke((short)ScriptCommands.DRESS_CHAR, actor);

        // 6) Cargar el modelo del arma y darla (M4 = 26) con 60 balas
        int m4Model = CWeaponInfo.GetWeaponInfo(eWeaponType.WEAPONTYPE_M4).ModelId;
        CStreaming.RequestModel(m4Model, (int)StreamingFlags.PriorityRequest);
        CStreaming.LoadAllRequestedModels(false);

        Scripting.Invoke((short)ScriptCommands.GIVE_WEAPON_TO_CHAR, actor,
            (int)eWeaponType.WEAPONTYPE_M4, 60);
    }
}
`}

<h2>Detalles que importan</h2>
<ul>
  <li><b>Handle del actor:</b> los opcodes piden el <b>handle de script</b> (el de
      <code>$PLAYER_ACTOR</code>), no el puntero. <code>CPools.GetPedRef(ped)</code> lo devuelve.</li>
  <li><b>Strings de 7 caracteres:</b> <code>ScriptString</code> son 8 bytes fijos (7 + null). "IGBUDDY"
      cabe justo; un nombre más largo se trunca.</li>
  <li><b>La carga tarda frames:</b> no apliques el modelo en el mismo frame; espera con
      <code>CStreaming.HasSpecialCharLoaded</code> (o el opcode 0x23D).</li>
  <li><b>M4 = 26:</b> el id de arma es <code>eWeaponType.WEAPONTYPE_M4</code>.</li>
  <li><b>El arma necesita su modelo:</b> carga el modelo del arma antes de darla
      (<code>CWeaponInfo.GetWeaponInfo(...).ModelId</code> + <code>CStreaming.RequestModel</code>).</li>
  <li><b>Volver a Tommy:</b> <code>UNDRESS_CHAR</code> con <code>"PLAYER"</code> + <code>DRESS_CHAR</code>.</li>
</ul>

<h2>Alternativa: dar el arma al jugador</h2>
<p>El juego también usa <code>GIVE_WEAPON_TO_PLAYER</code> (0x1B1), que recibe el <b>handle de jugador</b>
(el de <code>$PLAYER_CHAR</code>, que en VC es 0 para el jugador 1) en vez del actor:</p>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.GIVE_WEAPON_TO_PLAYER, 0, (int)eWeaponType.WEAPONTYPE_M4, 60);
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-scripting"><h3>Scripting y opcodes →</h3><p>Invoke, ScriptString, variables.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Peds, handles y pools.</p></a>
  <a class="card" href="#/ScriptCommands"><h3>ScriptCommands →</h3><p>Los 1475 opcodes con su valor.</p></a>
</div>
`
});
