GTASDKDocs.page({
  id: 'ejemplo-territory',
  group: 'ejemplos',
  title: 'VCTerritory',
  order: 4,
  summary: 'Territorios de bandas estilo San Andreas con overlay en radar y mapa.',
  tags: ['ejemplo', 'mod', 'territorio', 'gangs', 'radar', 'mapa', 'overlay', 'd3d8', 'cradar', 'cthezones'],
  body: `
<h1>VCTerritory</h1>
<p class="lead">Territorios de bandas estilo <b>GTA: San Andreas</b> en Vice City: la zona se ve
morada en el radar y el mapa, con borde en el mundo y mecánica de captura.</p>

<h2>Teclas</h2>
<table>
  <thead><tr><th>Tecla</th><th>Acción</th></tr></thead>
  <tbody>
    <tr><td><b>F9</b></td><td>Mostrar/ocultar overlay (radar + mapa).</td></tr>
    <tr><td><b>F10</b></td><td>Recolocar el territorio (180×180) alrededor del jugador.</td></tr>
    <tr><td><b>F11</b></td><td>Usar la <b>zona real</b> del juego (<code>CTheZones</code>) bajo el jugador.</td></tr>
  </tbody>
</table>
<p>Entra en el territorio morado y quédate 12 s → se captura (pasa a cian, +$3000, explosión,
partículas y coche de tu banda).</p>

<h2>Rutas técnicas que demuestra</h2>
<ul>
  <li><b>Transformación radar/mapa</b>: <code>CRadar.TransformRealWorldPointToRadarSpace</code> y la reimplementación de <code>TransformRadarPointToScreenSpace</code>. El radar gira con la cámara; el mapa del menú es <i>north-up</i>.</li>
  <li><b>Polígonos</b>: el radar rotado se recorta con Sutherland-Hodgman y se pinta con <code>CSprite2d.DrawAnyRect</code>/<code>DrawTriangle</code>; el mapa, como rect alineado con <code>DrawRect</code>.</li>
  <li><b>Eventos</b>: dibujo desde <code>GameEvents.DrawHud</code> y <code>GameEvents.DrawMenuMap</code>.</li>
  <li><b>Zonas</b>: nombre y geometría reales vía <code>CTheZones.FindInformationZoneForPosition</code> + bounds del <code>CZone</code> (stride 0x38).</li>
  <li><b>Efectos</b>: <code>C3dMarkers</code>, <code>CParticle</code>, <code>CCamera.CamShake</code>, opcode <code>ADD_EXPLOSION</code>, <code>CRadar.SetCoordBlip</code>, spawn con <code>CVehicle.Create</code>.</li>
</ul>

<h2>Lecciones</h2>
<div class="callout warn">
  <span class="callout-title">Tres gotchas que salieron aquí</span>
  <ul>
    <li><b>Hooks anidados</b>: los hooks propios a funciones llamadas desde dentro de <code>CHud::Draw</code> no se disparaban dentro del hook de <code>CHud::Draw</code> de <code>GameEvents</code>. Usar la infraestructura de eventos es el camino fiable.</li>
    <li><b>CVector por valor</b> en <code>SetCoordBlip</code>/<code>ShowRadarMarker</code> (plugin-sdk miente con <code>const&amp;</code>).</li>
    <li><b>FindInformationZoneForPosition</b> devuelve un <b>puntero</b>, no un índice.</li>
  </ul>
</div>
<div class="callout tip">
  <span class="callout-title">Funciona sin el overlay D3D8</span>
  El mod está pensado para funcionar con el overlay D3D8 desactivado, que es el valor por defecto
  (usa <code>CFont</code>/<code>CSprite2d</code>, no el device).
</div>
`
});
