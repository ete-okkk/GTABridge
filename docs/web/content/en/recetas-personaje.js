GTABridgeDocs.page({
  id: 'recetas-personaje',
  lang: 'en',
  group: 'recetas',
  title: 'Change the player model and give them a weapon',
  order: 7,
  summary: 'Load a special character (e.g. Lance) and apply it to the player, and give them a weapon with ammo.',
  tags: ['recipe', 'snippet', 'skin', 'model', 'character', 'special', 'actor', 'lance',
         'igbuddy', 'weapon', 'm4', 'give_weapon', 'opcode', '023c', '0352', '0353', 'dress', 'undress'],
  body: `
<h1>Change the player model and give them a weapon</h1>
<div class="callout danger">
  <span class="callout-title">Changing the player model to a SPECIAL CHARACTER does not work cleanly</span>
  Tested in game: loading a special character (e.g. Lance) and applying it with
  <code>0352</code>/<code>0353</code> <b>does</b> swap the model and the TXD (the model changes), but
  the <b>player animation</b> (group 30) does not match the special character's skeleton, so the
  <b>textures come out scrambled and movement breaks</b>. Setting the animation group to the
  character's breaks the player animation completely (no shooting, no sprinting, no crouching).<br>
  Clean route: the <b>official Tommy skins</b> (<code>PLAYER2</code>…<code>PLAY9</code>,
  <code>PLAY10</code>…<code>PLAY12</code>), which <b>do</b> share the skeleton and work with
  <code>0352</code>/<code>0353</code>. Giving weapons, on the other hand, works perfectly (below).
</div>
<p class="lead">Giving Tommy a weapon with its ammo is one opcode and works reliably. Changing his
appearance to a <b>special character</b> (Lance, Diaz…) loads the model but leaves the
<i>skinning</i>/animation broken (see above). Everything runs from <code>GameTicking</code> (the game
thread).</p>

<h2>The sequence</h2>
<table>
  <thead><tr><th>Step</th><th>Opcode</th><th>Value</th><th>What it does</th></tr></thead>
  <tbody>
    <tr><td>1</td><td><code>LOAD_SPECIAL_CHARACTER</code></td><td>0x23C</td><td>Loads the model (DFF) into a slot (1–21). Equivalent to <code>CStreaming.RequestSpecialChar</code>.</td></tr>
    <tr><td>2</td><td><code>HAS_SPECIAL_CHARACTER_LOADED</code></td><td>0x23D</td><td>Waits until it is loaded (poll every frame; <b>do not</b> use 0x38B in a loop).</td></tr>
    <tr><td>3</td><td><code>UNDRESS_CHAR</code></td><td>0x352</td><td><b>set_actor … skin_to 'NAME'</b> — applies the model.</td></tr>
    <tr><td>4</td><td><code>DRESS_CHAR</code></td><td>0x353</td><td><b>refresh_actor</b> — rebuilds the actor with the new model.</td></tr>
    <tr><td>5</td><td><code>GIVE_WEAPON_TO_CHAR</code></td><td>0x1B2</td><td>Gives weapon + ammo to the actor.</td></tr>
  </tbody>
</table>
<div class="callout danger">
  <span class="callout-title">Do not call 038B in a loop</span>
  <code>038B LOAD_ALL_MODELS_NOW</code> («load all models now») is <b>blocking</b>: if the model is
  not loaded yet, it sits there waiting and the <b>game goes into slow motion</b>. In a plugin, let
  <i>streaming</i> load on its own and just poll <code>CStreaming.HasSpecialCharLoaded</code>.
</div>
<div class="callout warn">
  <span class="callout-title">The opcode names lie</span>
  In the SDK, <code>UNDRESS_CHAR</code> (0x352) is really <b>set_actor skin_to</b> and
  <code>DRESS_CHAR</code> (0x353) is <b>refresh_actor</b>. It is exactly what the game scripts do:
  <code>0352: set_actor $PLAYER_ACTOR skin_to 'PLAYER'</code> followed by
  <code>0353: refresh_actor $PLAYER_ACTOR</code>.
</div>

<h2>VC special characters</h2>
<p>The name is the one of the <code>.dff</code> model inside <code>gta3.img</code>. There are 21 slots (1–21). Some useful ones:</p>
<table>
  <thead><tr><th>Name (DFF)</th><th>Character</th></tr></thead>
  <tbody>
    <tr><td><code>BUDDY</code></td><td><b>Lance Vance</b> (careful: <b>no</b> <code>ig</code> prefix)</td></tr>
    <tr><td><code>IGDIAZ</code></td><td>Ricardo Diaz</td></tr>
    <tr><td><code>IGKEN</code></td><td>Ken Rosenberg</td></tr>
    <tr><td><code>IGPHIL</code></td><td>Phil Cassidy</td></tr>
    <tr><td><code>IGCANDY</code></td><td>Candy Suxxx</td></tr>
    <tr><td><code>IGSONNY</code></td><td>Sonny Forelli</td></tr>
    <tr><td><code>PLAYER2</code>…<code>PLAYER9</code>, <code>PLAY10</code>…<code>PLAY12</code></td><td>Tommy's outfits</td></tr>
    <tr><td><code>PLAYER</code></td><td>Tommy (default model; to go back to him).</td></tr>
  </tbody>
</table>
<div class="callout warn">
  <span class="callout-title">The name must be the real DFF's</span>
  Not every character uses the <code>ig</code> prefix. On a verified installation,
  <b>Lance is <code>BUDDY</code></b> (<code>buddy.dff</code>), not <code>IGBUDDY</code>; Diaz is
  <code>IGDIAZ</code>. If the model does not load, check the name inside your <code>gta3.img</code>.
</div>

<h2>Giving the weapon (works)</h2>
<p>Press <b>O</b>: <b>M4 with 60 rounds</b>. This is what works reliably.</p>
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

        // M4 = 26 (eWeaponType.WEAPONTYPE_M4), 60 rounds.
        // Load the weapon model before giving it.
        int m4Model = CWeaponInfo.GetWeaponInfo(eWeaponType.WEAPONTYPE_M4).ModelId;
        CStreaming.RequestModel(m4Model, (int)StreamingFlags.PriorityRequest);
        CStreaming.LoadAllRequestedModels(false);

        // 0 = player 1 handle ($PLAYER_CHAR in the scripts).
        Scripting.Invoke((short)ScriptCommands.GIVE_WEAPON_TO_PLAYER,
            0, (int)eWeaponType.WEAPONTYPE_M4, 60);
    }
}
`}

<h2>Changing the skin (with limits)</h2>
<p>To load a special character and apply it to the player, the real sequence in the game is
<code>023C</code> (load) + <code>0352</code> (swaps the model and the TXD) + <code>0353</code>
(rebuilds the clump and re-adds the ped), forcing the load in between. It <b>works</b> in the sense
that the model changes, but with a special character the <i>skinning</i> ends up broken (see the
warning above). With Tommy's <b>official skins</b> it does come out right:</p>
${Docs.csharp`
// Example: official skin (shares Tommy's skeleton) -> looks right
int actor = CPools.GetPedRef(CPed.FindPlayerPed());
Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR, actor, new ScriptString("PLAYER2"));
CStreaming.LoadAllRequestedModels(false);
Scripting.Invoke((short)ScriptCommands.DRESS_CHAR, actor);

// Back to Tommy
Scripting.Invoke((short)ScriptCommands.UNDRESS_CHAR, actor, new ScriptString("PLAYER"));
Scripting.Invoke((short)ScriptCommands.DRESS_CHAR, actor);
`}

<h2>Details that matter</h2>
<ul>
  <li><b>The name is the real DFF:</b> not all of them have the <code>ig</code> prefix. Lance is
      <code>BUDDY</code>. If it does not load, check the name in your <code>gta3.img</code>.</li>
  <li><b>The index of <code>HasSpecialCharLoaded</code> is 0-based:</b> the <code>023C</code> slot
      is 1-based, so slot 1 is checked with <code>HasSpecialCharLoaded(0)</code>.</li>
  <li><b>Do not use <code>CStreaming.RequestSpecialChar(string)</code>:</b> the marshaler frees the
      string buffer when the call returns and the game keeps the pointer → crash. Use the
      <code>023C</code> opcode.</li>
  <li><b>The name only resolves after loading:</b> <code>CModelInfo.GetModelInfo("BUDDY")</code> returns
      <code>-1</code> until <code>023C</code> loads it (afterwards, e.g., 109).</li>
  <li><b>Do not block with 038B:</b> poll <code>CStreaming.HasSpecialCharLoaded</code> every frame;
      calling <code>LOAD_ALL_MODELS_NOW</code> (0x38B) in a loop freezes the game.</li>
  <li><b>Actor handle:</b> the opcodes want the <b>script handle</b> (the one of
      <code>$PLAYER_ACTOR</code>), not the pointer. <code>CPools.GetPedRef(ped)</code> returns it.</li>
  <li><b>7-character strings:</b> <code>ScriptString</code> is a fixed 8 bytes (7 + null).
      <code>BUDDY</code> fits easily; a longer name is truncated.</li>
  <li><b>M4 = 26:</b> the weapon id is <code>eWeaponType.WEAPONTYPE_M4</code>.</li>
  <li><b>The weapon needs its model:</b> load the weapon model before giving it
      (<code>CWeaponInfo.GetWeaponInfo(...).ModelId</code> + <code>CStreaming.RequestModel</code>).</li>
  <li><b>Back to Tommy:</b> <code>UNDRESS_CHAR</code> with <code>"PLAYER"</code> + <code>DRESS_CHAR</code>.</li>
</ul>

<h2>Alternative: give the weapon to the player</h2>
<p>The game also uses <code>GIVE_WEAPON_TO_PLAYER</code> (0x1B1), which takes the <b>player handle</b>
(the one of <code>$PLAYER_CHAR</code>, which in VC is 0 for player 1) instead of the actor:</p>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.GIVE_WEAPON_TO_PLAYER, 0, (int)eWeaponType.WEAPONTYPE_M4, 60);
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-scripting"><h3>Scripting and opcodes →</h3><p>Invoke, ScriptString, variables.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>Peds, handles and pools.</p></a>
  <a class="card" href="#/ScriptCommands"><h3>ScriptCommands →</h3><p>The 1475 opcodes with their value.</p></a>
</div>
`
});
