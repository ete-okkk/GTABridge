GTABridgeDocs.page({
  id: 'ref-dibujo',
  group: 'referencia',
  title: 'Dibujo: fuente, sprites y D3D8',
  order: 5,
  summary: 'CFont, CSprite2d, CScreen, GXT, menú y overlay Direct3D 8.',
  tags: ['dibujo', 'draw', 'hud', 'cfont', 'csprite2d', 'cscreen', 'rgba', 'gxt', 'ctext', 'cmenumanager', 'd3d8', 'overlay', 'referencia'],
  body: `
<h1>Dibujo</h1>
<p class="lead">Dos caminos para dibujar en pantalla: la API 2D del juego
(<code>CFont</code>/<code>CSprite2d</code>, dentro de los eventos <code>Draw</code>/<code>DrawHud</code>)
y el overlay <b>Direct3D 8</b> (<code>D3D8Overlay</code>).</p>

<h2>Coordenadas y resolución</h2>
<p>El espacio de dibujo no es el de píxeles de la ventana: usa <code>CScreen</code> para leer la
resolución y escalar.</p>
${Docs.csharp`
int w = CScreen.Width, h = CScreen.Height;   // resolución actual
int mw = CScreen.MaximumWidth, mh = CScreen.MaximumHeight; // máximo soportado
float scale = h / 448.0f;                    // referencia vertical de VC
`}

<h2>CFont — texto</h2>
${Docs.csharp`
// Suscríbete a DrawHud (encima del HUD) o Draw (debajo)
GameEvents.DrawHud += OnHud;

private void OnHud()
{
    CFont.SetScale(0.9f, 1.8f);
    CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);
    var blanco = new CRGBA(255, 255, 255, 255);
    CFont.SetColor(ref blanco);
    CFont.PrintString(40, 60, "GTABridge");

    // Medir para centrar (OJO: sentence = true para medir la línea completa)
    float w = CFont.GetStringWidth("GTABridge", true);
    CFont.PrintString((CScreen.Width - w) / 2, 90, "centrado");

    // Con fondo (recuadro)
    CFont.SetBackgroundOn();
    var fondo = new CRGBA(0, 0, 0, 180);
    CFont.SetBackgroundColor(ref fondo);
    CFont.SetBackgroundOff();
}
`}
<div class="callout warn">
  <span class="callout-title">GetStringWidth con sentence=false se corta en el primer espacio</span>
  Pasa <code>true</code> para medir la línea completa.
</div>

<h2>CSprite2d — rectángulos y polígonos</h2>
<p>Método estático con coordenadas de pantalla. Es la misma función que usa el juego para los
recuadros de subtítulo.</p>
${Docs.csharp`
// Rectángulo simple (CRect es left, top, right, bottom; el rect es inclusivo)
var c = new CRGBA(20, 190, 210, 110);
var r = new CRect(100, 100, 400, 260);               // x=100, y=100, ancho=300, alto=160
CSprite2d.DrawRect(ref r, ref c);

// Polígono (para el radar rotado, etc.)
CSprite2d.DrawConvexPolygon(points, ref c);

// Dibujo con textura
CSprite2d sprite = CFont.GetSprite(0);
sprite.SetTexture("radar");
sprite.Draw(10, 10, 64, 64, ref c);
`}
<div class="callout tip">
  <span class="callout-title">Triángulos y quads</span>
  <code>DrawTriangle</code>/<code>DrawQuad</code>/<code>DrawConvexPolygon</code> ya están en el SDK.
  <code>DrawAnyRect</code> es un triangle-strip: los vértices en orden “lazo” (bowtie) no pintan.
  Usa <code>DrawTriangle</code>/<code>DrawQuad</code> si tienes dudas.
</div>

<h2>CText — GXT (texto del juego)</h2>
${Docs.csharp`
string s = CText.TheText.Get("ACCURA");   // -> "Precision"
CKeyEntry e = CText.TheText.FindKey("ACCURA");
`}

<h2>CHud y menú</h2>
${Docs.csharp`
CHud.SetHelpMessage("Pulsa F5 para spawnear");

CMenuManager m = CMenuManager.FrontEndMenuManager;
if (m.CurrentMenuPage == MENUPAGE_MAP) { /* mapa abierto */ }
float zoom = m.MapZoom;
`}

<h2>D3D8Overlay — dibujo con Direct3D 8</h2>
<p>VC es D3D8. El overlay expone el <code>IDirect3DDevice8*</code> del juego y engancha
<code>EndScene</code>/<code>Present</code>. Está <b>desactivado por defecto</b>: actívalo con
<code>GTABRIDGE_D3D8_OVERLAY=1</code> o con el marcador <code>d3d8_overlay.on</code>. Desde
<code>EndScene</code> la escena sigue abierta: es el sitio para dibujar <b>encima de todo</b>.</p>
${Docs.csharp`
D3D8Overlay.EndScene += () =>
{
    // Rectángulo con un primitivo UP (FVF: XYZ + difuso)
    D3D8Overlay.FillRect(20, 20, 200, 40, unchecked((int)0x80FF00FF));
};

// Estado del device
if (D3D8Overlay.Installed) { IntPtr dev = D3D8Overlay.GetDevice(); }
`}
<table>
  <thead><tr><th>Miembro</th><th>Notas</th></tr></thead>
  <tbody>
    <tr><td><code>EndScene</code>, <code>Present</code></td><td>Eventos por frame.</td></tr>
    <tr><td><code>PreReset</code> / <code>PostReset</code></td><td>Al cambiar resolución/opciones de vídeo.</td></tr>
    <tr><td><code>SetRenderState</code>, <code>SetTexture</code>, <code>SetVertexShader</code>, <code>DrawPrimitiveUP</code></td><td>Helpers con las constantes D3D8.</td></tr>
    <tr><td><code>FillRect(x, y, w, h, argb)</code></td><td>Atajo para un rectángulo relleno.</td></tr>
  </tbody>
</table>
<div class="callout danger">
  <span class="callout-title">Overlay + Windowed Mode</span>
  Un mod <i>Windowed Mode</i> que recrea el device al redimensionar dispara un AV en la ruta de
  teardown del juego. El overlay está <b>desactivado por defecto</b>; solo se activa con
  <code>GTABRIDGE_D3D8_OVERLAY=1</code> o el marcador <code>d3d8_overlay.on</code> junto a
  <code>GTABridge.dll</code>. Para forzarlo off: <code>=0</code> o <code>d3d8_overlay.off</code>.
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/recetas-hud"><h3>Receta: HUD propio →</h3><p>Panel con fondo y fuente.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Eventos de dibujo →</h3><p>Draw, DrawHud, DrawMenuMap.</p></a>
</div>
`
});
