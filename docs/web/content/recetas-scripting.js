GTABridgeDocs.page({
  id: 'recetas-scripting',
  group: 'recetas',
  title: 'Opcodes desde C#',
  order: 3,
  summary: 'Explosión, clima, hora, mensaje y búsqueda usando opcodes del motor.',
  tags: ['receta', 'snippet', 'scripting', 'opcode', 'explosion', 'clima', 'hora', 'print', 'wanted', 'scm'],
  body: `
<h1>Opcodes desde C#</h1>
<p class="lead">Casos concretos. Recuerda: <b>todo desde <code>GameTicking</code></b> (hilo del
juego).</p>

<h2>Explosión visible</h2>
<p><code>CWorld.TriggerExplosion</code> solo afecta a entidades dentro del radio; en una calle vacía
no se ve nada. El opcode <code>ADD_EXPLOSION</code> siempre crea la explosión.</p>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION,
    pos.X, pos.Y, pos.Z, 2, false);
`}

<h2>Clima y hora</h2>
${Docs.csharp`
// Clima inmediato / con transicion
Scripting.Invoke((short)ScriptCommands.FORCE_WEATHER_NOW, (int)Weather.Hurricane);
Scripting.Invoke((short)ScriptCommands.FORCE_WEATHER, (int)Weather.Sunny);

// Hora (20:00)
Scripting.Invoke((short)ScriptCommands.SET_TIME_OF_DAY, 20, 0);
`}

<h2>Mensaje breve en pantalla</h2>
${Docs.csharp`
// PRINT_NOW copia la cadena. Limite: 7 caracteres (ScriptString).
Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString("HOLA"), 1500);
`}
<div class="callout warn">
  <span class="callout-title">Debe coincidir con una clave GXT</span>
  Si el texto no es una clave del GXT, no se muestra. Para texto arbitrario usa
  <code>CFont.PrintString</code> (ver <a href="#/recetas-hud">HUD propio</a>).
</div>

<h2>Jugador: vida y búsqueda</h2>
${Docs.csharp`
Scripting.Invoke((short)ScriptCommands.SET_PLAYER_HEALTH, 200);
Scripting.Invoke((short)ScriptCommands.SET_PLAYER_NEVER_GETS_TIRED, true);

// Búsqueda (opcionalmente por opcode)
CPlayerInfo.Player1.Ped.SetWantedLevel(3);
`}

<h2>Vibración de cámara localizada</h2>
${Docs.csharp`
CVector p = CPed.FindPlayerPed().Placement.pos;
Scripting.Invoke((short)ScriptCommands.SHAKE_CAM_WITH_POINT,
    p.X, p.Y, p.Z, 1.0f, 800);
`}

<h2>Leer la salida de un opcode</h2>
<p>Los parámetros de salida (tags 2/3) los escribe el juego en <code>ScriptParams</code>. El SDK
compara antes/después y los expone:</p>
${Docs.csharp`
var r = new Command((short)ScriptCommands.GET_PLAYER_CHAR).CallResult(new LocalVar(0));
if (r.OutputParams.Count > 0)
{
    int pedHandle = r.GetOutput<int>(0);
}
`}

<h2>Patrón: helper de aviso en pantalla</h2>
${Docs.csharp`
private static void ShowOnScreen(string text)
{
    try
    {
        string t = text.Length > 7 ? text.Substring(0, 7) : text;
        Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString(t), 1500);
    }
    catch { /* el log de consola siempre queda */ }
}
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-scripting"><h3>Scripting →</h3><p>API completa y formato SCM.</p></a>
  <a class="card" href="#/ref-mundo"><h3>Mundo →</h3><p>Alternativas nativas.</p></a>
</div>
`
});
