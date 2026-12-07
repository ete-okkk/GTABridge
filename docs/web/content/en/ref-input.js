GTABridgeDocs.page({
  id: 'ref-input',
  lang: 'en',
  group: 'referencia',
  title: 'Input: keyboard and gamepad',
  order: 6,
  summary: 'CPad, CKeyboardState, CControllerState and the VCPlugin keyboard helpers.',
  tags: ['input', 'keyboard', 'cpad', 'ckeys', 'ccontrollerstate', 'iskeyjustpressed', 'keys', 'gamepad', 'reference'],
  body: `
<h1>Input</h1>
<p class="lead">To read player input, GTABridge uses the game's internal state
(<code>CPad</code>), not Windows' <code>GetKeyState</code>. That way input respects the game's
configuration and works with a gamepad.</p>

<h2>Keyboard with VCPlugin (the most convenient way)</h2>
${Docs.csharp`
public MiPlugin(string[] cmdLine) { GameTicking += OnTick; }

private void OnTick()
{
    if (IsKeyPressed(Keys.F5))      { /* pressed (every frame) */ }
    if (IsKeyJustPressed(Keys.F6))  { /* up -> down transition (once) */ }
    if (IsKeyJustReleased(Keys.F7)) { /* down -> up transition */ }
}
`}
<table>
  <thead><tr><th>Method</th><th>Meaning</th></tr></thead>
  <tbody>
    <tr><td><code>IsKeyPressed</code></td><td>Current state (repeats every frame).</td></tr>
    <tr><td><code>IsKeyJustPressed</code></td><td>Just pressed (no repeats).</td></tr>
    <tr><td><code>IsKeyJustReleased</code></td><td>Just released.</td></tr>
  </tbody>
</table>

<div class="callout danger">
  <span class="callout-title">F1/F2/F3 belong to replay in VC</span>
  Hooking those keys from a plugin freezes the game. Use F4–F12 and reserve each one for a mod
  (so they do not clash between plugins).
</div>

<div class="callout info">
  <span class="callout-title">How it works internally</span>
  <code>GameEvents</code> samples once per frame (after <code>CGame::Process</code>, when
  <code>CPad::UpdatePads</code> has already run) and saves the transitions. The source is the game
  keyboard (<code>CPad.IsKeyDown</code>). With no hooks installed,
  <code>IsKeyJustPressed/Released</code> return <code>false</code> (there is no frame to sample) and
  <code>IsKeyDown</code> falls back to <code>GetAsyncKeyState</code>.
</div>

<h2>CPad — direct pad state</h2>
${Docs.csharp`
CPad pad = CPad.GetPad(0);          // player 1 pad

short steer = pad.GetSteeringLeftRight();
short accel = pad.GetAccelerate();
bool  sprint = pad.GetSprint();
bool  target = pad.GetTarget();
bool  jump   = pad.JumpJustDown();

// Keyboard snapshots
CKeyboardState now  = CPad.NewKeyState;
CKeyboardState prev = CPad.OldKeyState;
`}

<h2>CKeyboardState</h2>
<p>The game splits every key across <b>three zones</b>: normal keys
(<code>standardKeys[256]</code>), <code>FKeys[12]</code> and 44 named special keys
(ESC, RETURN, SHIFT…). <code>IsKeyDown</code> checks all three.</p>
${Docs.csharp`
CKeyboardState ks = CPad.NewKeyState;
bool down = ks.IsKeyDown(Keys.W);
bool any  = ks.HasAnyKeyDown();
short f5  = ks.GetFKey(5);
`}

<h2>CControllerState</h2>
<p>Struct of 21 <code>short</code> (<code>0x2A</code> bytes): sticks, triggers, D-Pad and buttons.</p>
${Docs.csharp`
CControllerState cs = new CControllerState();
// The fields are shorts: >0 = pressed on one axis, <0 on the opposite one
short lx = cs.LeftStickX;
short sq = cs.ButtonSquare;
if (cs.CheckForInput()) { /* there is some input */ }
`}

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/guia-eventos"><h3>Keyboard event →</h3><p>(keyCode, up) per transition.</p></a>
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>Move the player, etc.</p></a>
</div>
`
});
