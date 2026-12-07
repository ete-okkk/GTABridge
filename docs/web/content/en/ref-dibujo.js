GTABridgeDocs.page({
  id: 'ref-dibujo',
  lang: 'en',
  group: 'referencia',
  title: 'Drawing: font, sprites and D3D8',
  order: 5,
  summary: 'CFont, CSprite2d, CScreen, GXT, menu and Direct3D 8 overlay.',
  tags: ['drawing', 'draw', 'hud', 'cfont', 'csprite2d', 'cscreen', 'rgba', 'gxt', 'ctext', 'cmenumanager', 'd3d8', 'overlay', 'reference'],
  body: `
<h1>Drawing</h1>
<p class="lead">Two ways to draw on screen: the game's 2D API
(<code>CFont</code>/<code>CSprite2d</code>, inside the <code>Draw</code>/<code>DrawHud</code> events)
and the <b>Direct3D 8</b> overlay (<code>D3D8Overlay</code>).</p>

<h2>Coordinates and resolution</h2>
<p>The drawing space is not the window's pixel space: use <code>CScreen</code> to read the
resolution and scale.</p>
${Docs.csharp`
int w = CScreen.Width, h = CScreen.Height;   // current resolution
int mw = CScreen.MaximumWidth, mh = CScreen.MaximumHeight; // maximum supported
float scale = h / 448.0f;                    // VC vertical reference
`}

<h2>CFont — text</h2>
${Docs.csharp`
// Subscribe to DrawHud (above the HUD) or Draw (below)
GameEvents.DrawHud += OnHud;

private void OnHud()
{
    CFont.SetScale(0.9f, 1.8f);
    CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);
    var white = new CRGBA(255, 255, 255, 255);
    CFont.SetColor(ref white);
    CFont.PrintString(40, 60, "GTABridge");

    // Measure to center (WATCH OUT: sentence = true to measure the whole line)
    float w = CFont.GetStringWidth("GTABridge", true);
    CFont.PrintString((CScreen.Width - w) / 2, 90, "centered");

    // With background (box)
    CFont.SetBackgroundOn();
    var background = new CRGBA(0, 0, 0, 180);
    CFont.SetBackgroundColor(ref background);
    CFont.SetBackgroundOff();
}
`}
<div class="callout warn">
  <span class="callout-title">GetStringWidth with sentence=false cuts off at the first space</span>
  Pass <code>true</code> to measure the whole line.
</div>

<h2>CSprite2d — rectangles and polygons</h2>
<p>Static method with screen coordinates. It is the same function the game uses for subtitle
boxes.</p>
${Docs.csharp`
// Simple rectangle (CRect is left, top, right, bottom; the rect is inclusive)
var c = new CRGBA(20, 190, 210, 110);
var r = new CRect(100, 100, 400, 260);               // x=100, y=100, width=300, height=160
CSprite2d.DrawRect(ref r, ref c);

// Polygon (for the rotated radar, etc.)
CSprite2d.DrawConvexPolygon(points, ref c);

// Drawing with a texture
CSprite2d sprite = CFont.GetSprite(0);
sprite.SetTexture("radar");
sprite.Draw(10, 10, 64, 64, ref c);
`}
<div class="callout tip">
  <span class="callout-title">Triangles and quads</span>
  <code>DrawTriangle</code>/<code>DrawQuad</code>/<code>DrawConvexPolygon</code> are already in the SDK.
  <code>DrawAnyRect</code> is a triangle-strip: vertices in “bowtie” order do not draw.
  Use <code>DrawTriangle</code>/<code>DrawQuad</code> if in doubt.
</div>

<h2>CText — GXT (game text)</h2>
${Docs.csharp`
string s = CText.TheText.Get("ACCURA");   // -> "Precision"
CKeyEntry e = CText.TheText.FindKey("ACCURA");
`}

<h2>CHud and menu</h2>
${Docs.csharp`
CHud.SetHelpMessage("Press F5 to spawn");

CMenuManager m = CMenuManager.FrontEndMenuManager;
if (m.CurrentMenuPage == MENUPAGE_MAP) { /* map open */ }
float zoom = m.MapZoom;
`}

<h2>D3D8Overlay — drawing with Direct3D 8</h2>
<p>VC is D3D8. The overlay exposes the game's <code>IDirect3DDevice8*</code> and hooks
<code>EndScene</code>/<code>Present</code>. It is <b>disabled by default</b>: enable it with
<code>GTABRIDGE_D3D8_OVERLAY=1</code> or the <code>d3d8_overlay.on</code> marker. From
<code>EndScene</code> the scene is still open: it is the place to draw <b>on top of everything</b>.</p>
${Docs.csharp`
D3D8Overlay.EndScene += () =>
{
    // Rectangle with an UP primitive (FVF: XYZ + diffuse)
    D3D8Overlay.FillRect(20, 20, 200, 40, unchecked((int)0x80FF00FF));
};

// Device state
if (D3D8Overlay.Installed) { IntPtr dev = D3D8Overlay.GetDevice(); }
`}
<table>
  <thead><tr><th>Member</th><th>Notes</th></tr></thead>
  <tbody>
    <tr><td><code>EndScene</code>, <code>Present</code></td><td>Per-frame events.</td></tr>
    <tr><td><code>PreReset</code> / <code>PostReset</code></td><td>When the resolution/video options change.</td></tr>
    <tr><td><code>SetRenderState</code>, <code>SetTexture</code>, <code>SetVertexShader</code>, <code>DrawPrimitiveUP</code></td><td>Helpers with the D3D8 constants.</td></tr>
    <tr><td><code>FillRect(x, y, w, h, argb)</code></td><td>Shortcut for a filled rectangle.</td></tr>
  </tbody>
</table>
<div class="callout danger">
  <span class="callout-title">Overlay + Windowed Mode</span>
  A <i>Windowed Mode</i> mod that recreates the device on resize triggers an AV in the game's
  teardown path. The overlay is <b>disabled by default</b>; it is only enabled with
  <code>GTABRIDGE_D3D8_OVERLAY=1</code> or the <code>d3d8_overlay.on</code> marker next to
  <code>GTABridge.dll</code>. To force it off: <code>=0</code> or <code>d3d8_overlay.off</code>.
</div>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/recetas-hud"><h3>Recipe: custom HUD →</h3><p>Panel with background and font.</p></a>
  <a class="card" href="#/guia-eventos"><h3>Drawing events →</h3><p>Draw, DrawHud, DrawMenuMap.</p></a>
</div>
`
});
