GTABridgeDocs.page({
  id: 'ref-vicecity',
  lang: 'en',
  group: 'referencia',
  title: 'Vice City — Coverage',
  order: 1,
  summary: 'Vice City classes and subsystems already wrapped, and how to locate addresses.',
  tags: ['reference', 'api', 'vice city', 'classes', 'coverage', 'cpeds', 'cvehicle', 'offsets'],
  body: `
<h1>Vice City — Coverage</h1>
<p class="lead">State of the wrapping of <b>Vice City 1.0 EN</b> against plugin-sdk. Practically
every header in <code>plugin_vc/game_vc/</code> has a wrapper.</p>

<h2>Core and entities</h2>
<table>
  <thead><tr><th>Class</th><th>Notes</th></tr></thead>
  <tbody>
    <tr><td><code>CEntity</code>, <code>CPlaceable</code>, <code>CPhysical</code></td><td>Base hierarchy. <code>CPed</code> and <code>CVehicle</code> inherit from here.</td></tr>
    <tr><td><code>CPed</code>, <code>CCivilianPed</code>, <code>CPlayerPed</code>, <code>CCopPed</code>, <code>CEmergencyPed</code></td><td>Peds and subtypes. <code>CPlayerPed</code> = 0x6D8.</td></tr>
    <tr><td><code>CVehicle</code> + <code>CAutomobile</code>/<code>CBike</code>/<code>CBoat</code>/<code>CHeli</code>/<code>CPlane</code>/<code>CTrain</code></td><td>Use <code>CVehicle.Create(model, createdBy)</code>: it picks the right subclass.</td></tr>
    <tr><td><code>CObject</code>, <code>CProjectile</code>, <code>CBuilding</code>, <code>CDummy</code>, <code>CTreadable</code></td><td>World objects.</td></tr>
  </tbody>
</table>

<h2>World, streaming and models</h2>
<ul>
  <li><code>CWorld</code> — add/remove entities, line of sight, <code>FindGroundZ</code>, explosions, sectors.</li>
  <li><code>CStreaming</code> / <code>CStreamingInfo</code> — request/load models, load states.</li>
  <li><code>CModelInfo</code> and subclasses (<code>CVehicleModelInfo</code>, <code>CPedModelInfo</code>…) — the data sheet for each model.</li>
  <li><code>CTxdStore</code>, <code>CVisibilityPlugins</code>, <code>CRenderer</code>.</li>
</ul>

<h2>Player, camera, weapons, HUD</h2>
<ul>
  <li><code>CPlayerInfo</code> / <code>CWorld.GetPlayer(i)</code>, <code>CWanted</code>, <code>CPedStats</code>, <code>CPedType</code>.</li>
  <li><code>CCamera</code> / <code>CCam</code>, <code>CCam</code>, fade, shake, motion blur.</li>
  <li><code>CWeapon</code> / <code>CWeaponInfo</code>, <code>CDamageManager</code>, <code>CBulletInfo</code>, <code>CShotInfo</code>.</li>
  <li><code>CFont</code>, <code>CSprite2d</code>, <code>CText</code> (GXT), <code>CHud</code>, <code>CMenuManager</code>.</li>
</ul>

<h2>Gameplay</h2>
<ul>
  <li><code>CPickups</code>, <code>CGangs</code>, <code>CFireManager</code>, <code>CProjectileInfo</code>, <code>CCoronas</code>, <code>CPointLights</code>.</li>
  <li><code>CTheZones</code> (the game's real zones), <code>CRadar</code> (blips, transformations), <code>CPathFind</code>, <code>CRouteNode</code>.</li>
  <li><code>cHandlingDataMgr</code> and the <code>tHandlingData</code>/<code>tBike</code>/<code>tBoat</code>/<code>tFlying</code>.</li>
  <li><code>CClock</code>, <code>CWeather</code>, <code>CStats</code>, <code>CDarkel</code>, <code>CGameLogic</code>.</li>
</ul>

<h2>Animation, effects and rendering</h2>
<ul>
  <li><code>CAnimManager</code>, <code>CAnimBlendAssociation</code>, <code>CCutsceneMgr</code>.</li>
  <li><code>C3dMarkers</code>, <code>CBulletTraces</code>, <code>CMotionBlurStreaks</code>, <code>CShinyTexts</code>, <code>CWeaponEffects</code>.</li>
  <li><code>CParticle</code> / <code>cParticleSystemMgr</code>, <code>CDraw</code>, <code>CShadowCamera</code>.</li>
  <li><code>D3D8Overlay</code> — Direct3D 8 overlay (see <a href="#/gotchas">Hard rules</a>).</li>
</ul>

<h2>How to locate an address</h2>
<p>Every wrapper documents the <b>address</b> (VC 1.0 EN) and sometimes the <b>offset</b> of each field.
They are taken from the local plugin-sdk and checked against the disassembly of the executable:</p>
${Docs.text`
plugin-sdk:  C:\\Users\\<user>\\plugin-sdk\\plugin-sdk\\plugin_vc\\game_vc\\*.h / *.cpp
disassembly: dumpbin /disasm gta-vc.exe   (or a complete .disasm)
`}

<div class="callout info">
  <span class="callout-title">Template of an entity wrapper</span>
  <code>partial class</code> with <code>public int BaseAddress</code> and constructor <code>(IntPtr)</code>.
  Half written by hand (<code>ViceCity/CPed.fields.cs</code>) and half generated
  (<code>Generated/ViceCity/CPed.Fields.cs</code>), with <code>// Name at offset 0xNN</code> comments.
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
  <span class="callout-title">The plugin-sdk VC headers sometimes lie</span>
  There are wrong sizes and layouts (e.g. <code>CColSphere</code>, <code>CZone</code>). When something does
  not add up, the <b>disassembly</b> is the authority. See <a href="#/gotchas">Hard rules</a>.
</div>
`
});
