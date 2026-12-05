GTABridgeDocs.page({
  id: 'coordenadas',
  group: 'referencia',
  title: 'Sistema de coordenadas',
  order: 7,
  summary: 'Espacios de coordenadas del juego: mundo (X, Y, Z), ejes de la matriz, pantalla y radar.',
  tags: ['coordenadas', 'posicion', 'vector', 'cvector', 'cmap', 'matriz', 'cmplaceable', 'pantalla', 'cscreen', 'radar', 'espacio'],
  body: `
<h1>Sistema de coordenadas</h1>
<p class="lead">Hay tres espacios que conviene no mezclar: el <b>mundo</b> (3D), la <b>pantalla</b> (2D)
y el <b>radar/mapa</b>. Esta página explica cada uno y cómo convertir entre ellos.</p>

<h2>Mundo (X, Y, Z)</h2>
<p>Es el espacio 3D donde viven las entidades. Se representa con <code>CVector</code>
(<code>X</code>, <code>Y</code>, <code>Z</code>).</p>
<ul>
  <li><b>X</b> e <b>Y</b> son el plano horizontal; <b>Z</b> es la altura (hacia arriba).</li>
  <li>Las unidades equivalen <b>aproximadamente a metros</b>.</li>
  <li>La posición de cualquier entidad está en <code>entidad.Placement.pos</code>.</li>
</ul>
${Docs.csharp`
CVector p = new CVector(x, y, z);

// Posición del jugador
CVector playerPos = CPed.FindPlayerPed().Placement.pos;

// Altura del suelo en (x, y) -> úsala para no aparecer bajo tierra
float z = CWorld.FindGroundZForCoord(x, y);
CVector spawn = new CVector(x, y, z + 1.0f);
`}

<h2>La matriz de la entidad (CMatrix)</h2>
<p>Además de la posición, cada entidad tiene una <b>matriz de orientación</b>
(<code>CEntity.Placement</code>), con tres ejes y la traslación:</p>
<table>
  <thead><tr><th>Campo</th><th>Offset</th><th>Significado</th></tr></thead>
  <tbody>
    <tr><td><code>right</code></td><td>0x0</td><td>Eje derecho.</td></tr>
    <tr><td><code>at</code></td><td>0x10</td><td><b>Hacia delante</b> (forward) de la entidad.</td></tr>
    <tr><td><code>up</code></td><td>0x20</td><td>Eje arriba.</td></tr>
    <tr><td><code>pos</code></td><td>0x30</td><td>Posición (traslación).</td></tr>
  </tbody>
</table>
${Docs.csharp`
CPlaceable place = CPed.FindPlayerPed().Placement;

CVector pos     = place.pos;    // posición
CVector forward = place.at;     // "hacia delante" (offset 0x10)

// Spawnear algo delante del jugador (ignora la componente Z del forward)
float fx = forward.X, fy = forward.Y;
float len = (float)Math.Sqrt(fx * fx + fy * fy);
if (len > 0.0001f) { fx /= len; fy /= len; }
CVector spawn = new CVector(pos.X + fx * 5.0f, pos.Y + fy * 5.0f, pos.Z + 1.0f);
`}

<h2>Sectores</h2>
<p>El mundo se divide en sectores (para colisiones y streaming). Si necesitas saber en qué sector
está un punto o recorrer entidades cercanas:</p>
${Docs.csharp`
CSector sector = CWorld.GetSectorForCoors(pos.X, pos.Y);
int ix = CWorld.GetSectorIndexX(pos.X);
int iy = CWorld.GetSectorIndexY(pos.Y);
`}

<h2>Pantalla (2D)</h2>
<p>El dibujo con <code>CFont</code>/<code>CSprite2d</code> usa un espacio en <b>píxeles</b> cuyo origen
es la <b>esquina superior izquierda</b>. La referencia vertical de VC es <b>448</b>, así que la forma
portable de escalar es dividir por ella.</p>
${Docs.csharp`
int w = CScreen.Width, h = CScreen.Height;   // resolución actual
float s = h / 448.0f;                        // factor de escala
float cx = CScreen.CenterX, cy = CScreen.CenterY;

CFont.PrintString(20 * s, 20 * s, "arriba a la izquierda");
CFont.PrintString(cx, cy, "centro");
`}
<div class="callout tip">
  <span class="callout-title">Escala siempre por resolución</span>
  Si dibujas con coordenadas fijas, el HUD se verá mal a otras resoluciones. Multiplica por
  <code>CScreen.Height / 448.0f</code>.
</div>

<h2>Radar y mapa</h2>
<p>El radar y el mapa del menú usan su <b>propio</b> espacio. Para pasar del mundo al radar:</p>
${Docs.csharp`
CVector2D radar;
CRadar.TransformRealWorldPointToRadarSpace(out radar, new CVector2D(pos.X, pos.Y));
`}
<ul>
  <li>El <b>radar in-game gira con la cámara</b>; el <b>mapa del menú es north-up</b>.</li>
  <li>Para el mapa grande, la transformación a pantalla es propia del <code>CMenuManager</code>
      (zoom y base). Ver <a href="#/ejemplo-gameplay">VCGameplayDemo</a> y <code>TerritoryVisual</code>
      para el caso completo.</li>
</ul>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-entidades"><h3>Entidades →</h3><p>Placement y CMatrix.</p></a>
  <a class="card" href="#/recetas-hud"><h3>HUD propio →</h3><p>Escalado por resolución.</p></a>
  <a class="card" href="#/ejemplo-gameplay"><h3>Gameplay y territorio →</h3><p>Transformaciones de radar/mapa.</p></a>
</div>
`
});
