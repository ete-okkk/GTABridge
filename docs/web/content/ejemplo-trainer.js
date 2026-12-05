GTABridgeDocs.page({
  id: 'ejemplo-trainer',
  group: 'ejemplos',
  title: 'VCTrainer',
  order: 3,
  summary: 'Trainer con HUD propio (CFont/CSprite2d) y 12 acciones sobre subsistemas distintos.',
  tags: ['ejemplo', 'mod', 'trainer', 'hud', 'cfont', 'csprite2d', 'menu', 'f4', 'f12'],
  body: `
<h1>VCTrainer</h1>
<p class="lead">Trainer con un <b>HUD propio</b> dibujado con <code>CFont</code> y
<code>CSprite2d</code> cada frame, y un menú de 12 opciones que ejercitan subsistemas distintos.</p>

<h2>Teclas</h2>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>F12</b></td><td>Siguiente opción del menú.</td></tr>
    <tr><td><b>F4</b></td><td>Ejecutar la opción seleccionada.</td></tr>
    <tr><td><b>H</b></td><td>Mostrar/ocultar el HUD.</td></tr>
  </tbody>
</table>

<h2>Las 12 opciones</h2>
<table>
  <thead><tr><th>#</th><th>Acción</th><th>API</th></tr></thead>
  <tbody>
    <tr><td>1</td><td>Hora</td><td><code>CClock.SetGameClock</code></td></tr>
    <tr><td>2</td><td>Clima</td><td><code>CWeather.ForceWeatherNow</code></td></tr>
    <tr><td>3</td><td>Salud + chaleco</td><td><code>CPed.Health</code>/<code>Armour</code></td></tr>
    <tr><td>4</td><td>Búsqueda</td><td><code>CPlayerPed.SetWantedLevel</code></td></tr>
    <tr><td>5</td><td>Dinero</td><td><code>CPlayerInfo.Money</code></td></tr>
    <tr><td>6</td><td>Vibración de cámara</td><td><code>CCamera.CamShake</code></td></tr>
    <tr><td>7</td><td>Explosión</td><td>opcode <code>ADD_EXPLOSION</code></td></tr>
    <tr><td>8</td><td>Blip</td><td><code>CRadar.SetCoordBlip</code></td></tr>
    <tr><td>9</td><td>Sprint infinito</td><td><code>CPlayerInfo.InfiniteSprint</code></td></tr>
    <tr><td>10</td><td>Teletransporte</td><td><code>CPlaceable.pos</code></td></tr>
    <tr><td>11</td><td>…</td><td>…</td></tr>
    <tr><td>12</td><td>…</td><td>…</td></tr>
  </tbody>
</table>

<h2>HUD estilo Vice City</h2>
<ul>
  <li>Panel centrado con doble borde <b>rosa + cian</b> sobre fondo morado semitransparente
      (<code>CSprite2d.DrawRect</code>), dibujado desde <code>GameEvents.Draw</code>.</li>
  <li>Título con <code>eFontStyle.FONT_HEADING</code>.</li>
  <li>Geometría escalada por <code>CScreen.Height / 448</code>.</li>
  <li>Centrado calculado con <code>CFont.GetStringWidth(text, true)</code>.</li>
</ul>
<p>El patrón está en <a href="#/recetas-hud">Receta: HUD propio</a>.</p>

<h2>Correcciones tras probar en partida</h2>
<div class="callout warn">
  <span class="callout-title">Tres cosas que se arreglaron probando de verdad</span>
  <ul>
    <li><b>Búsqueda</b>: <code>CPlayerPed::GetWantedLevel</code> es en realidad de <code>CWanted</code>; leído del ped devolvía 0.</li>
    <li><b>Blip</b>: <code>ShowRadarMarker</code> dibuja un marcador de mundo; para un blip persistente se usa <code>SetCoordBlip</code> (que además recibe el <code>CVector</code> por valor).</li>
    <li><b>Explosión</b>: <code>CWorld.TriggerExplosion</code> solo afecta a entidades dentro del radio; el opcode crea la explosión visible.</li>
  </ul>
</div>
`
});
