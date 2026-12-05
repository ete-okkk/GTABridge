GTABridgeDocs.page({
  id: 'ref-vicecity',
  group: 'referencia',
  title: 'Vice City — Cobertura',
  order: 1,
  summary: 'Clases y subsistemas de Vice City ya wrappeados, y cómo localizar direcciones.',
  tags: ['referencia', 'api', 'vice city', 'clases', 'cobertura', 'cpeds', 'cvehicle', 'offsets'],
  body: `
<h1>Vice City — Cobertura</h1>
<p class="lead">Estado del wrappeado de <b>Vice City 1.0 EN</b> respecto a plugin-sdk. Prácticamente
todos los headers de <code>plugin_vc/game_vc/</code> tienen wrapper.</p>

<h2>Núcleo y entidades</h2>
<table>
  <thead><tr><th>Clase</th><th>Notas</th></tr></thead>
  <tbody>
    <tr><td><code>CEntity</code>, <code>CPlaceable</code>, <code>CPhysical</code></td><td>Jerarquía base. <code>CPed</code> y <code>CVehicle</code> heredan de aquí.</td></tr>
    <tr><td><code>CPed</code>, <code>CCivilianPed</code>, <code>CPlayerPed</code>, <code>CCopPed</code>, <code>CEmergencyPed</code></td><td>Peds y subtipos. <code>CPlayerPed</code> = 0x6D8.</td></tr>
    <tr><td><code>CVehicle</code> + <code>CAutomobile</code>/<code>CBike</code>/<code>CBoat</code>/<code>CHeli</code>/<code>CPlane</code>/<code>CTrain</code></td><td>Usa <code>CVehicle.Create(model, createdBy)</code>: elige la subclase correcta.</td></tr>
    <tr><td><code>CObject</code>, <code>CProjectile</code>, <code>CBuilding</code>, <code>CDummy</code>, <code>CTreadable</code></td><td>Objetos del mundo.</td></tr>
  </tbody>
</table>

<h2>Mundo, streaming y modelo</h2>
<ul>
  <li><code>CWorld</code> — añadir/quitar entidades, línea de visión, <code>FindGroundZ</code>, explosiones, sectores.</li>
  <li><code>CStreaming</code> / <code>CStreamingInfo</code> — pedir/cargar modelos, estados de carga.</li>
  <li><code>CModelInfo</code> y subclases (<code>CVehicleModelInfo</code>, <code>CPedModelInfo</code>…) — ficha de cada modelo.</li>
  <li><code>CTxdStore</code>, <code>CVisibilityPlugins</code>, <code>CRenderer</code>.</li>
</ul>

<h2>Jugador, cámara, armas, HUD</h2>
<ul>
  <li><code>CPlayerInfo</code> / <code>CWorld.GetPlayer(i)</code>, <code>CWanted</code>, <code>CPedStats</code>, <code>CPedType</code>.</li>
  <li><code>CCamera</code> / <code>CCam</code>, <code>CCam</code>, fade, shake, motion blur.</li>
  <li><code>CWeapon</code> / <code>CWeaponInfo</code>, <code>CDamageManager</code>, <code>CBulletInfo</code>, <code>CShotInfo</code>.</li>
  <li><code>CFont</code>, <code>CSprite2d</code>, <code>CText</code> (GXT), <code>CHud</code>, <code>CMenuManager</code>.</li>
</ul>

<h2>Gameplay</h2>
<ul>
  <li><code>CPickups</code>, <code>CGangs</code>, <code>CFireManager</code>, <code>CProjectileInfo</code>, <code>CCoronas</code>, <code>CPointLights</code>.</li>
  <li><code>CTheZones</code> (zonas reales del juego), <code>CRadar</code> (blips, transformaciones), <code>CPathFind</code>, <code>CRouteNode</code>.</li>
  <li><code>cHandlingDataMgr</code> y los <code>tHandlingData</code>/<code>tBike</code>/<code>tBoat</code>/<code>tFlying</code>.</li>
  <li><code>CClock</code>, <code>CWeather</code>, <code>CStats</code>, <code>CDarkel</code>, <code>CGameLogic</code>.</li>
</ul>

<h2>Animación, efectos y render</h2>
<ul>
  <li><code>CAnimManager</code>, <code>CAnimBlendAssociation</code>, <code>CCutsceneMgr</code>.</li>
  <li><code>C3dMarkers</code>, <code>CBulletTraces</code>, <code>CMotionBlurStreaks</code>, <code>CShinyTexts</code>, <code>CWeaponEffects</code>.</li>
  <li><code>CParticle</code> / <code>cParticleSystemMgr</code>, <code>CDraw</code>, <code>CShadowCamera</code>.</li>
  <li><code>D3D8Overlay</code> — overlay Direct3D 8 (ver <a href="#/gotchas">Reglas duras</a>).</li>
</ul>

<h2>Cómo localizar una dirección</h2>
<p>Cada wrapper documenta la <b>dirección</b> (VC 1.0 EN) y a veces el <b>offset</b> de cada campo.
Se obtienen del plugin-sdk local y se verifican contra el desensamblado del ejecutable:</p>
${Docs.text`
plugin-sdk:  C:\\Users\\<usuario>\\plugin-sdk\\plugin-sdk\\plugin_vc\\game_vc\\*.h / *.cpp
desensamblado: dumpbin /disasm gta-vc.exe   (o un .disasm completo)
`}

<div class="callout info">
  <span class="callout-title">Plantilla de un wrapper de entidad</span>
  <code>partial class</code> con <code>public int BaseAddress</code> y constructor <code>(IntPtr)</code>.
  Mitad escrita a mano (<code>ViceCity/CPed.fields.cs</code>) y mitad generada
  (<code>Generated/ViceCity/CPed.Fields.cs</code>), con comentarios <code>// Nombre at offset 0xNN</code>.
</div>

${Docs.csharp`
public class CPed : CPhysical
{
    public CPed(IntPtr address) { BaseAddress = address.ToInt32(); }

    [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
    private delegate float _GetHealthFn(IntPtr _this);

    public float Health => Memory.CallFunction<_GetHealthFn>(0x4E2C90)((IntPtr)BaseAddress);
}
`}

<div class="callout warn">
  <span class="callout-title">Los headers de plugin-sdk VC a veces mienten</span>
  Hay tamaños y layouts incorrectos (p.ej. <code>CColSphere</code>, <code>CZone</code>). Cuando algo no
  cuadre, manda el <b>desensamblado</b>. Ver <a href="#/gotchas">Reglas duras</a>.
</div>
`
});
