GTABridgeDocs.page({
  id: 'recetas-scripting',
  lang: 'en',
  group: 'recetas',
  title: 'Opcodes from C#',
  order: 3,
  summary: 'Explosion, weather, time, message and wanted level using engine opcodes.',
  tags: ['recipe', 'snippet', 'scripting', 'opcode', 'explosion', 'weather', 'time', 'print', 'wanted', 'scm'],
  body: `
<h1>Opcodes from C#</h1>
<p class="lead">Concrete cases. Remember: <b>everything from <code>GameTicking</code></b> (the game
thread).</p>

<h2>Visible explosion</h2>
<p><code>CWorld.TriggerExplosion</code> only affects entities inside the radius; on an empty street
you see nothing. The <code>ADD_EXPLOSION</code> opcode always creates the explosion.</p>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION,
    pos.X, pos.Y, pos.Z, 2, false);
`}

<h2>Weather and time</h2>
${Docs.csharp`
// Immediate weather / with transition
Scripting.Invoke((short)ScriptCommands.FORCE_WEATHER_NOW, (int)Weather.Hurricane);
Scripting.Invoke((short)ScriptCommands.FORCE_WEATHER, (int)Weather.Sunny);

// Time (20:00)
Scripting.Invoke((short)ScriptCommands.SET_TIME_OF_DAY, 20, 0);
`}

<h2>Short on-screen message</h2>
${Docs.csharp`
// PRINT_NOW copies the string. Limit: 7 characters (ScriptString).
Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString("HELLO"), 1500);
`}
<div class="callout warn">
  <span class="callout-title">It must match a GXT key</span>
  If the text is not a GXT key, it is not shown. For arbitrary text use
  <code>CFont.PrintString</code> (see <a href="#/recetas-hud">Custom HUD</a>).
</div>

<h2>Player: health and wanted level</h2>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.SET_PLAYER_HEALTH, 200);
Scripting.Invoke((short)ScriptCommands.SET_PLAYER_NEVER_GETS_TIRED, true);

// Wanted level (optionally through an opcode)
CPlayerInfo.Player1.Ped.SetWantedLevel(3);
`}

<h2>Localised camera shake</h2>
${Docs.csharp`
CVector p = CPed.FindPlayerPed().Placement.pos;
Scripting.Invoke((short)ScriptCommands.SHAKE_CAM_WITH_POINT,
    p.X, p.Y, p.Z, 1.0f, 800);
`}

<h2>Read an opcode's output</h2>
<p>Output parameters (tags 2/3) are written by the game into <code>ScriptParams</code>. The SDK
compares before/after and exposes them:</p>
${Docs.csharp`
var r = new Command((short)ScriptCommands.GET_PLAYER_CHAR).CallResult(new LocalVar(0));
if (r.OutputParams.Count > 0)
{
    int pedHandle = r.GetOutput<int>(0);
}
`}

<h2>Pattern: on-screen notice helper</h2>
${Docs.csharp`
private static void ShowOnScreen(string text)
{
    try
    {
        string t = text.Length > 7 ? text.Substring(0, 7) : text;
        Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString(t), 1500);
    }
    catch { /* the console log is always there */ }
}
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-scripting"><h3>Scripting →</h3><p>Full API and SCM format.</p></a>
  <a class="card" href="#/ref-mundo"><h3>World →</h3><p>Native alternatives.</p></a>
</div>
`
});
