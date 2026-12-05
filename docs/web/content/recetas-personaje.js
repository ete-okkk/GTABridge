GTABridgeDocs.page({
  id: 'recetas-personaje',
  group: 'recetas',
  title: 'Cambiar el modelo del jugador y darle un arma',
  order: 7,
  summary: 'Cargar un personaje especial (p. ej. Lance) y aplicarlo al jugador, y darle un arma con munición.',
  tags: ['receta', 'snippet', 'skin', 'modelo', 'personaje', 'especial', 'special', 'actor', 'lance',
         'igbuddy', 'arma', 'm4', 'give_weapon', 'opcode', '023c', '0352', '0353', 'dress', 'undress'],
  body: `
<h1>Cambiar el modelo del jugador y darle un arma</h1>
<div class="callout danger">
  <span class="callout-title">Cambiar el modelo del jugador a un PERSONAJE ESPECIAL no funciona limpio</span>
  Probado en partida: cargar un personaje especial (p. ej. Lance) y aplicarlo con
  <code>0352</code>/<code>0353</code> <b>sí</b> intercambia el modelo y el TXD (el modelo cambia), pero
  la <b>animación del jugador</b> (grupo 30) no casa con el esqueleto del personaje especial, así que
  las <b>texturas salen barajadas y el movimiento se rompe</b>. Poner el grupo de animación al del
  personaje rompe del todo la animación del jugador (no dispara, no sprinta, no se agacha).<br>
  Vía limpia: las <b>skins oficiales de Tommy</b> (<code>PLAYER2</code>…<code>PLAY9</code>,
  <code>PLAY10</code>…<code>PLAY12</code>), que <b>sí</b> comparten esqueleto y funcionan con
  <code>0352</code>/<code>0353</code>. Dar armas, en cambio, funciona perfecto (abajo).
</div>
<p class="lead">Dar un arma a Tommy con su munición es un opcode y funciona de forma fiable. Cambiar su
apariencia a un <b>personaje especial</b> (Lance, Diaz…) carga el modelo pero deja el
<i>skinning</i>/animación rotos (ver arriba). Todo se hace desde <code>GameTicking</code> (hilo del juego).</p>

<h2>La secuencia</h2>
<table>
  <thead><tr><th>Paso</th><th>Opcode</th><th>Valor</th><th>Qué hace</th></tr></thead>
  <tbody>
    <tr><td>1</td><td><code>LOAD_SPECIAL_CHARACTER</code></td><td>0x23C</td><td>Carga el modelo (DFF) en un slot (1–21). Equivale a <code>CStreaming.RequestSpecialChar</code>.</td></tr>
    <tr><td>2</td><td><code>HAS_SPECIAL_CHARACTER_LOADED</code></td><td>0x23D</td><td>Espera a que esté cargado (sondea cada frame; <b>no</b> uses 0x38B en bucle).</td></tr>
    <tr><td>3</td><td><code>UNDRESS_CHAR</code></td><td>0x352</td><td><b>set_actor … skin_to 'NOMBRE'</b> — aplica el modelo.</td></tr>
    <tr><td>4</td><td><code>DRESS_CHAR</code></td><td>0x353</td><td><b>refresh_actor</b> — reconstruye el actor con el modelo nuevo.</td></tr>
    <tr><td>5</td><td><code>GIVE_WEAPON_TO_CHAR</code></td><td>0x1B2</td><td>Da arma + munición al actor.</td></tr>
  </tbody>
</table>
<div class="callout danger">
  <span class="callout-title">No llames a 038B en bucle</span>
  <code>038B LOAD_ALL_MODELS_NOW</code> («load all models now») es <b>bloqueante</b>: si el modelo
  aún no está cargado, se queda esperando y el <b>juego va a cámara lenta</b>. En un plugin deja que
  el <i>streaming</i> cargue solo y limítate a sondear <code>CStreaming.HasSpecialCharLoaded</code>.
</div>
<div class="callout warn">
  <span class="callout-title">Los nombres de los opcodes engañan</span>
  En el SDK, <code>UNDRESS_CHAR</code> (0x352) es en realidad <b>set_actor skin_to</b> y
  <code>DRESS_CHAR</code> (0x353) es <b>refresh_actor</b>. Es exactamente lo que hacen los scripts del
  juego: <code>0352: set_actor $PLAYER_ACTOR skin_to 'PLAYER'</code> seguido de
  <code>0353: refresh_actor $PLAYER_ACTOR</code>.
</div>

<h2>Personajes especiales de VC</h2>
<p>El nombre es el del modelo <code>.dff</code> dentro de <code>gta3.img</code>. Hay 21 slots (1–21). Algunos útiles:</p>
<table>
  <thead><tr><th>Nombre (DFF)</th><th>Personaje</th></tr></thead>
  <tbody>
    <tr><td><code>BUDDY</code></td><td><b>Lance Vance</b> (ojo: <b>sin</b> prefijo <code>ig</code>)</td></tr>
    <tr><td><code>IGDIAZ</code></td><td>Ricardo Diaz</td></tr>
    <tr><td><code>IGKEN</code></td><td>Ken Rosenberg</td></tr>
    <tr><td><code>IGPHIL</code></td><td>Phil Cassidy</td></tr>
    <tr><td><code>IGCANDY</code></td><td>Candy Suxxx</td></tr>
    <tr><td><code>IGSONNY</code></td><td>Sonny Forelli</td></tr>
    <tr><td><code>PLAYER2</code>…<code>PLAYER9</code>, <code>PLAY10</code>…<code>PLAY12</code></td><td>Trajes de Tommy</td></tr>
    <tr><td><code>PLAYER</code></td><td>Tommy (modelo por defecto; para volver a él).</td></tr>
  </tbody>
</table>
<div class="callout warn">
  <span class="callout-title">El nombre debe ser el del DFF real</span>
  No todos los personajes usan el prefijo <code>ig</code>. En una instalación verificada,
  <b>Lance es <code>BUDDY</code></b> (<code>buddy.dff</code>) y no <code>IGBUDDY</code>; Diaz sí es
  <code>IGDIAZ</code>. Si el modelo no carga, comprueba el nombre dentro de tu <code>gta3.img</code>.
</div>

<h2>Dar el arma (funciona)</h2>
<p>Al pulsar <b>O</b>: <b>M4 con 60 balas</b>. Es lo que funciona de forma fiable.</p>
${Docs.csharp`
using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "demo", Version = "1.0")]
public class DarM4 : VCPlugin
{
    public DarM4(string[] cmdLine)
    {
        GameTicking += OnTick;
    }

    private void OnTick()
    {
        if (!IsKeyJustPressed(Keys.O)) return;

        // M4 = 26 (eWeaponType.WEAPONTYPE_M4), 60 balas.
        // Cargar el modelo del arma antes de darla.
        int m4Model = CWeaponInfo.GetWeaponInfo(eWeaponType.WEAPONTYPE_M4).ModelId;
        CStreaming.RequestModel(m4Model, (int)StreamingFlags.PriorityRequest);
        CStreaming.LoadAllRequestedModels(false);

        // 0 = handle del jugador 1 ($PLAYER_CHAR en los scripts).
        Scripting.Invoke((short)ScriptCommands.GIVE_WEAPON_TO_PLAYER,
            0, (int)eWeaponType.WEAPONTYPE_M4, 60);
    }
}
`}

<h2>Cambiar la skin (con limitaciones)</h2>
<p>Para cargar un personaje especial y aplicarlo al jugador, la secuencia real del juego es
<code>023C</code> (cargar) + <code>0352</code> (intercambia el modelo y el TXD) + <code>0353</code>
(reconstruye el clump y re-añade el ped), forzando la carga entre medias. <b>Funciona</b> en el sentido
de que el modelo cambia, pero con un personaje especial el <i>skinning</i> queda roto (ver el aviso de
arriba). Con las <b>skins oficiales</b> de Tommy sí queda bien:</p>
${Docs.csharp`
// Ejemplo: skin oficial (comparte esqueleto con Tommy) -> queda bien
int actor = CPools.GetPedRef(CPed.FindPlayerPed());
Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR, actor, new ScriptString("PLAYER2"));
CStreaming.LoadAllRequestedModels(false);
Scripting.Invoke((short)ScriptCommands.DRESS_CHAR, actor);

// Volver a Tommy
Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR, actor, new ScriptString("PLAYER"));
Scripting.Invoke((short)ScriptCommands.DRESS_CHAR, actor);
`}

<h2>Detalles que importan</h2>
<ul>
  <li><b>El nombre es el DFF real:</b> no todos llevan prefijo <code>ig</code>. Lance es
      <code>BUDDY</code>. Si no carga, revisa el nombre en tu <code>gta3.img</code>.</li>
  <li><b>El índice de <code>HasSpecialCharLoaded</code> es 0-based:</b> el slot de <code>023C</code>
      es 1-based, así que el slot 1 se comprueba con <code>HasSpecialCharLoaded(0)</code>.</li>
  <li><b>No uses <code>CStreaming.RequestSpecialChar(string)</code>:</b> el marshaler libera el buffer
      del string al volver de la llamada y el juego guarda el puntero → crash. Usa el opcode
      <code>023C</code>.</li>
  <li><b>El nombre solo resuelve tras cargar:</b> <code>CModelInfo.GetModelInfo("BUDDY")</code> devuelve
      <code>-1</code> hasta que <code>023C</code> lo carga (después, p. ej., 109).</li>
  <li><b>No bloquees con 038B:</b> sondea <code>CStreaming.HasSpecialCharLoaded</code> cada frame;
      llamar a <code>LOAD_ALL_MODELS_NOW</code> (0x38B) en bucle congela el juego.</li>
  <li><b>Handle del actor:</b> los opcodes piden el <b>handle de script</b> (el de
      <code>$PLAYER_ACTOR</code>), no el puntero. <code>CPools.GetPedRef(ped)</code> lo devuelve.</li>
  <li><b>Strings de 7 caracteres:</b> <code>ScriptString</code> son 8 bytes fijos (7 + null).
      <code>BUDDY</code> cabe de sobra; un nombre más largo se trunca.</li>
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
