GTABridgeDocs.page({
  id: 'guia-eventos',
  group: 'guias',
  title: 'Eventos',
  order: 2,
  summary: 'Catálogo de eventos de GameEvents: ciclo de juego, dibujo y teclado.',
  tags: ['eventos', 'gameevents', 'draw', 'drawhud', 'drawmenumap', 'keyboard', 'initgame', 'exitgame', 'tick'],
  body: `
<h1>Eventos</h1>
<p class="lead">El equivalente a <code>plugin::Events</code> de plugin-sdk. Cada evento está respaldado
por un detour sobre la entrada de una función real del juego.</p>

<h2>Suscribirse</h2>
${Docs.csharp`
public MiPlugin(string[] cmdLine)
{
    GameTicking += OnTick;                 // 1x por frame
    GameEvents.Draw += OnDraw;             // antes del HUD (queda debajo)
    GameEvents.DrawHud += OnHud;           // después del HUD (encima)
    GameEvents.DrawMenuMap += OnMap;       // tras dibujar el mapa grande del menú
    GameEvents.Keyboard += OnKey;          // teclas (keyCode, up)
}

private void OnTick() { /* ... */ }
private void OnDraw() { /* ... */ }
private void OnHud()  { /* ... */ }
private void OnMap()  { /* ... */ }
private void OnKey(int keyCode, bool up) { /* ... */ }
`}

<div class="callout info">
  <span class="callout-title">Aislado por suscriptor</span>
  Los eventos se lanzan con <code>PluginEventsManager.SafeInvoke</code>: si un suscriptor lanza una
  excepción, no tumba a los demás. Los plugins del SDK lo respetan automáticamente.
</div>

<h2>Catálogo</h2>
<table>
  <thead><tr><th>Evento</th><th>Cuándo</th></tr></thead>
  <tbody>
    <tr><td><code>InitGame</code></td><td>Tras <code>InitialiseGame</code> (partida nueva).</td></tr>
    <tr><td><code>ExitGame</code></td><td>Antes de <code>CGame::Shutdown</code>: volver al menú o cerrar. El plugin no se descarga.</td></tr>
    <tr><td><code>GameProcess</code></td><td>Tras <code>CGame::Process</code> (aquí corren los sondeos de teclado/estado).</td></tr>
    <tr><td><code>ProcessScripts</code></td><td>Tras <code>CTheScripts::Process</code>.</td></tr>
    <tr><td><code>InitScripts</code></td><td>Tras <code>CTheScripts::Init</code>.</td></tr>
    <tr><td><code>Draw</code></td><td>Antes de <code>Render2dStuff</code> (queda por debajo del HUD).</td></tr>
    <tr><td><code>DrawHud</code></td><td>Tras <code>CHud::Draw</code> (encima del HUD; el radar va aquí).</td></tr>
    <tr><td><code>DrawAfterFade</code></td><td>Tras <code>CHud::DrawAfterFade</code>.</td></tr>
    <tr><td><code>DrawMenuMap</code></td><td>Tras <code>CMenuManager::PrintMap</code> (mapa grande del menú).</td></tr>
    <tr><td><code>RestartGame</code></td><td>Tras <code>CGame::ReInitGameObjectVariables</code> (cargar/guardar).</td></tr>
    <tr><td><code>MissionStart</code> / <code>MissionEnd</code></td><td>Transiciones por frame (llamada a <code>CTheScripts::IsPlayerOnAMission</code>).</td></tr>
    <tr><td><code>Wasted</code> / <code>Busted</code></td><td>Transiciones de estado del jugador 0→1 / 0→2.</td></tr>
    <tr><td><code>Keyboard(keyCode, up)</code></td><td>Sondeo 1x/frame, solo transiciones (sin repeticiones).</td></tr>
  </tbody>
</table>

<div class="callout warn">
  <span class="callout-title">DrawMenuMap</span>
  El front-end <b>nunca</b> dispara <code>DrawHud</code>. Para dibujar sobre el mapa grande del menú usa
  <code>DrawMenuMap</code> y comprueba <code>CMenuManager.FrontEndMenuManager.CurrentMenuPage == MENUPAGE_MAP</code>.
</div>

<h2>Teclado</h2>
<p><code>VCPlugin</code> expone helpers que delegan en <code>GameEvents</code>:</p>
${Docs.csharp`
if (IsKeyPressed(Keys.F5))      { /* la tecla está pulsada */ }
if (IsKeyJustPressed(Keys.F6))  { /* transición up -> down (una vez) */ }
if (IsKeyJustReleased(Keys.F7)) { /* transición down -> up */ }
`}
<div class="callout danger">
  <span class="callout-title">F1/F2/F3 son del replay en VC</span>
  Engancharlas desde un plugin congela el juego. Usa otras teclas (F4–F12) y reserva cada una.
</div>

<h2>Habilitar / deshabilitar en caliente</h2>
${Docs.csharp`
GameEvents.Enabled = false;                          // interruptor maestro
GameEvents.SetPluginEnabled("MiPlugin.MiPlugin", false);  // omite a ese tipo sin desuscribir
GameEvents.Uninstall();                              // desengancha todo (no llamar desde un handler)
`}
`
});
