GTABridgeDocs.page({
  id: 'guia-eventos',
  lang: 'en',
  group: 'guias',
  title: 'Events',
  order: 2,
  summary: 'Catalogue of GameEvents events: game loop, drawing and keyboard.',
  tags: ['events', 'gameevents', 'draw', 'drawhud', 'drawmenumap', 'keyboard', 'initgame', 'exitgame', 'tick'],
  body: `
<h1>Events</h1>
<p class="lead">The equivalent of plugin-sdk's <code>plugin::Events</code>. Each event is backed by a
detour on the entry of a real game function.</p>

<h2>Subscribing</h2>
${Docs.csharp`
public MiPlugin(string[] cmdLine)
{
    GameTicking += OnTick;                 // once per frame
    GameEvents.Draw += OnDraw;             // before the HUD (ends up underneath)
    GameEvents.DrawHud += OnHud;           // after the HUD (on top)
    GameEvents.DrawMenuMap += OnMap;       // after drawing the menu's big map
    GameEvents.Keyboard += OnKey;          // keys (keyCode, up)
}

private void OnTick() { /* ... */ }
private void OnDraw() { /* ... */ }
private void OnHud()  { /* ... */ }
private void OnMap()  { /* ... */ }
private void OnKey(int keyCode, bool up) { /* ... */ }
`}

<div class="callout info">
  <span class="callout-title">Isolated per subscriber</span>
  Events are raised with <code>PluginEventsManager.SafeInvoke</code>: if one subscriber throws an
  exception, it does not take the others down. SDK plugins respect this automatically.
</div>

<h2>Catalogue</h2>
<table>
  <thead><tr><th>Event</th><th>When</th></tr></thead>
  <tbody>
    <tr><td><code>InitGame</code></td><td>After <code>InitialiseGame</code> (new game).</td></tr>
    <tr><td><code>ExitGame</code></td><td>Before <code>CGame::Shutdown</code>: returning to the menu or closing. The plugin is not unloaded.</td></tr>
    <tr><td><code>GameProcess</code></td><td>After <code>CGame::Process</code> (the keyboard/state polls run here).</td></tr>
    <tr><td><code>ProcessScripts</code></td><td>After <code>CTheScripts::Process</code>.</td></tr>
    <tr><td><code>InitScripts</code></td><td>After <code>CTheScripts::Init</code>.</td></tr>
    <tr><td><code>Draw</code></td><td>Before <code>Render2dStuff</code> (ends up below the HUD).</td></tr>
    <tr><td><code>DrawHud</code></td><td>After <code>CHud::Draw</code> (on top of the HUD; the radar goes here).</td></tr>
    <tr><td><code>DrawAfterFade</code></td><td>After <code>CHud::DrawAfterFade</code>.</td></tr>
    <tr><td><code>DrawMenuMap</code></td><td>After <code>CMenuManager::PrintMap</code> (the menu's big map).</td></tr>
    <tr><td><code>RestartGame</code></td><td>After <code>CGame::ReInitGameObjectVariables</code> (load/save).</td></tr>
    <tr><td><code>MissionStart</code> / <code>MissionEnd</code></td><td>Per-frame transitions (call to <code>CTheScripts::IsPlayerOnAMission</code>).</td></tr>
    <tr><td><code>Wasted</code> / <code>Busted</code></td><td>Player state transitions 0→1 / 0→2.</td></tr>
    <tr><td><code>Keyboard(keyCode, up)</code></td><td>Polled once per frame, transitions only (no repeats).</td></tr>
  </tbody>
</table>

<div class="callout warn">
  <span class="callout-title">DrawMenuMap</span>
  The front-end <b>never</b> fires <code>DrawHud</code>. To draw on top of the menu's big map use
  <code>DrawMenuMap</code> and check <code>CMenuManager.FrontEndMenuManager.CurrentMenuPage == MENUPAGE_MAP</code>.
</div>

<h2>Keyboard</h2>
<p><code>VCPlugin</code> exposes helpers that delegate to <code>GameEvents</code>:</p>
${Docs.csharp`
if (IsKeyPressed(Keys.F5))      { /* the key is held down */ }
if (IsKeyJustPressed(Keys.F6))  { /* up -> down transition (once) */ }
if (IsKeyJustReleased(Keys.F7)) { /* down -> up transition */ }
`}
<div class="callout danger">
  <span class="callout-title">F1/F2/F3 belong to the replay in VC</span>
  Hooking them from a plugin freezes the game. Use other keys (F4–F12) and reserve each one.
</div>

<h2>Enabling / disabling at runtime</h2>
${Docs.csharp`
GameEvents.Enabled = false;                          // master switch
GameEvents.SetPluginEnabled("MiPlugin.MiPlugin", false);  // skips that type without unsubscribing
GameEvents.Uninstall();                              // unhooks everything (do not call from a handler)
`}
`
});
