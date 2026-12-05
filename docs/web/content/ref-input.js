GTABridgeDocs.page({
  id: 'ref-input',
  group: 'referencia',
  title: 'Input: teclado y mando',
  order: 6,
  summary: 'CPad, CKeyboardState, CControllerState y los helpers de teclado de VCPlugin.',
  tags: ['input', 'teclado', 'keyboard', 'cpad', 'ckeys', 'ccontrollerstate', 'iskeyjustpressed', 'keys', 'mando', 'referencia'],
  body: `
<h1>Input</h1>
<p class="lead">Para leer input del jugador, GTABridge usa el estado interno del juego
(<code>CPad</code>), no <code>GetKeyState</code> de Windows. Así el input respeta la configuración
del juego y funciona con mando.</p>

<h2>Teclado con VCPlugin (lo más cómodo)</h2>
${Docs.csharp`
public MiPlugin(string[] cmdLine) { GameTicking += OnTick; }

private void OnTick()
{
    if (IsKeyPressed(Keys.F5))      { /* pulsada (cada frame) */ }
    if (IsKeyJustPressed(Keys.F6))  { /* transición up -> down (una vez) */ }
    if (IsKeyJustReleased(Keys.F7)) { /* transición down -> up */ }
}
`}
<table>
  <thead><tr><th>Método</th><th>Significado</th></tr></thead>
  <tbody>
    <tr><td><code>IsKeyPressed</code></td><td>Estado actual (se repite cada frame).</td></tr>
    <tr><td><code>IsKeyJustPressed</code></td><td>Acaba de pulsarse (sin repeticiones).</td></tr>
    <tr><td><code>IsKeyJustReleased</code></td><td>Acaba de soltarse.</td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">F1/F2/F3 son del replay en VC</span>
  Enganchar esas teclas desde un plugin congela el juego. Usa F4–F12 y reserva cada una para un mod
  (así no chocan entre plugins).
</div>

<div class="callout info">
  <span class="callout-title">Cómo funciona por dentro</span>
  <code>GameEvents</code> muestrea 1×/frame (tras <code>CGame::Process</code>, cuando
  <code>CPad::UpdatePads</code> ya corrió) y guarda las transiciones. La fuente es el teclado del
  juego (<code>CPad.IsKeyDown</code>). Sin hooks instalados, <code>IsKeyJustPressed/Released</code>
  devuelven <code>false</code> (no hay frame que muestrear) y <code>IsKeyDown</code> cae a
  <code>GetAsyncKeyState</code>.
</div>

<h2>CPad — estado directo del pad</h2>
${Docs.csharp`
CPad pad = CPad.GetPad(0);          // pad del jugador 1

short steer = pad.GetSteeringLeftRight();
short accel = pad.GetAccelerate();
bool  sprint = pad.GetSprint();
bool  target = pad.GetTarget();
bool  jump   = pad.JumpJustDown();

// Snapshots de teclado
CKeyboardState now  = CPad.NewKeyState;
CKeyboardState prev = CPad.OldKeyState;
`}

<h2>CKeyboardState</h2>
<p>El juego reparte cada tecla entre <b>tres zonas</b>: teclas normales
(<code>standardKeys[256]</code>), <code>FKeys[12]</code> y 44 teclas especiales con nombre
(ESC, RETURN, SHIFT…). <code>IsKeyDown</code> mira las tres.</p>
${Docs.csharp`
CKeyboardState ks = CPad.NewKeyState;
bool down = ks.IsKeyDown(Keys.W);
bool any  = ks.HasAnyKeyDown();
short f5  = ks.GetFKey(5);
`}

<h2>CControllerState</h2>
<p>Struct de 21 <code>short</code> (<code>0x2A</code> bytes): sticks, gatillos, D-Pad y botones.</p>
${Docs.csharp`
CControllerState cs = new CControllerState();
// Los campos son shorts: >0 = pulsado en un eje, <0 en el contrario
short lx = cs.LeftStickX;
short sq = cs.ButtonSquare;
if (cs.CheckForInput()) { /* hay algún input */ }
`}

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/guia-eventos"><h3>Evento Keyboard →</h3><p>(keyCode, up) por transición.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Mover al jugador, etc.</p></a>
</div>
`
});
