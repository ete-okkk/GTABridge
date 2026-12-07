GTABridgeDocs.page({
  id: 'coordenadas',
  lang: 'en',
  group: 'referencia',
  title: 'Coordinate system',
  order: 7,
  summary: 'Game coordinate spaces: world (X, Y, Z), matrix axes, screen and radar.',
  tags: ['coordinates', 'position', 'vector', 'cvector', 'cmap', 'matrix', 'cmplaceable', 'screen', 'cscreen', 'radar', 'space'],
  body: `
<h1>Coordinate system</h1>
<p class="lead">There are three spaces you should not mix: the <b>world</b> (3D), the <b>screen</b> (2D)
and the <b>radar/map</b>. This page explains each one and how to convert between them.</p>

<h2>World (X, Y, Z)</h2>
<p>It is the 3D space where entities live. It is represented with <code>CVector</code>
(<code>X</code>, <code>Y</code>, <code>Z</code>).</p>
<ul>
  <li><b>X</b> and <b>Y</b> are the horizontal plane; <b>Z</b> is the height (upwards).</li>
  <li>The units are <b>approximately metres</b>.</li>
  <li>The position of any entity is in <code>entity.Placement.pos</code>.</li>
</ul>
${Docs.csharp`
CVector p = new CVector(x, y, z);

// Player position
CVector playerPos = CPed.FindPlayerPed().Placement.pos;

// Ground height at (x, y) -> use it so you do not spawn underground
float z = CWorld.FindGroundZForCoord(x, y);
CVector spawn = new CVector(x, y, z + 1.0f);
`}

<h2>The entity matrix (CMatrix)</h2>
<p>Besides the position, every entity has an <b>orientation matrix</b>
(<code>CEntity.Placement</code>), with three axes and the translation:</p>
<table>
  <thead><tr><th>Field</th><th>Offset</th><th>Meaning</th></tr></thead>
  <tbody>
    <tr><td><code>right</code></td><td>0x0</td><td>Right axis.</td></tr>
    <tr><td><code>at</code></td><td>0x10</td><td><b>Forward</b> of the entity.</td></tr>
    <tr><td><code>up</code></td><td>0x20</td><td>Up axis.</td></tr>
    <tr><td><code>pos</code></td><td>0x30</td><td>Position (translation).</td></tr>
  </tbody>
</table>
${Docs.csharp`
CPlaceable place = CPed.FindPlayerPed().Placement;

CVector pos     = place.pos;    // position
CVector forward = place.at;     // "forward" (offset 0x10)

// Spawn something in front of the player (ignore the Z component of forward)
float fx = forward.X, fy = forward.Y;
float len = (float)Math.Sqrt(fx * fx + fy * fy);
if (len > 0.0001f) { fx /= len; fy /= len; }
CVector spawn = new CVector(pos.X + fx * 5.0f, pos.Y + fy * 5.0f, pos.Z + 1.0f);
`}

<h2>Sectors</h2>
<p>The world is divided into sectors (for collisions and streaming). If you need to know which
sector a point is in or iterate nearby entities:</p>
${Docs.csharp`
CSector sector = CWorld.GetSectorForCoors(pos.X, pos.Y);
int ix = CWorld.GetSectorIndexX(pos.X);
int iy = CWorld.GetSectorIndexY(pos.Y);
`}

<h2>Screen (2D)</h2>
<p>Drawing with <code>CFont</code>/<code>CSprite2d</code> uses a space in <b>pixels</b> whose origin
is the <b>top-left corner</b>. VC's vertical reference is <b>448</b>, so the portable way to scale
is to divide by it.</p>
${Docs.csharp`
int w = CScreen.Width, h = CScreen.Height;   // current resolution
float s = h / 448.0f;                        // scale factor
float cx = CScreen.CenterX, cy = CScreen.CenterY;

CFont.PrintString(20 * s, 20 * s, "top left");
CFont.PrintString(cx, cy, "center");
`}
<div class="callout tip">
  <span class="callout-title">Always scale by resolution</span>
  If you draw with fixed coordinates, the HUD will look wrong at other resolutions. Multiply by
  <code>CScreen.Height / 448.0f</code>.
</div>

<h2>Radar and map</h2>
<p>The radar and the menu map use their <b>own</b> space. To go from the world to the radar:</p>
${Docs.csharp`
CVector2D radar;
CRadar.TransformRealWorldPointToRadarSpace(out radar, new CVector2D(pos.X, pos.Y));
`}
<ul>
  <li>The <b>in-game radar rotates with the camera</b>; the <b>menu map is north-up</b>.</li>
  <li>For the big map, the screen transformation is <code>CMenuManager</code>'s own
      (zoom and base); <code>TerritoryVisual</code> solves it if you need the full case.</li>
</ul>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entities →</h3><p>Placement and CMatrix.</p></a>
  <a class="card" href="#/recetas-hud"><h3>Custom HUD →</h3><p>Scaling by resolution.</p></a>
</div>
`
});
