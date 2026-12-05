GTABridgeDocs.page({
  id: 'recetas-hud',
  group: 'recetas',
  title: 'HUD propio con panel y fuente',
  order: 2,
  summary: 'Dibuja un panel centrado con fondo (CSprite2d) y texto (CFont) adaptado a la resolución.',
  tags: ['receta', 'snippet', 'hud', 'panel', 'cfont', 'csprite2d', 'drawrect', 'drawhud', 'escala', 'overlay'],
  body: `
<h1>HUD propio con panel y fuente</h1>
<p class="lead">Un panel de menú con fondo y texto, dibujado cada frame desde
<code>GameEvents.DrawHud</code> (queda por encima del HUD del juego) y escalado a la resolución.</p>

<h2>Código</h2>
${Docs.csharp`
using GTABridge;
using GTABridge.ViceCity;

private static readonly CRGBA ColBorder = new CRGBA(255, 45, 149, 235);  // rosa
private static readonly CRGBA ColBorder2 = new CRGBA(0, 229, 255, 235);  // cian
private static readonly CRGBA ColPanel  = new CRGBA(30, 12, 60, 200);    // fondo morado
private static readonly CRGBA ColTitle  = new CRGBA(255, 255, 255, 255);
private static readonly CRGBA ColText   = new CRGBA(210, 220, 240, 255);

public MiPlugin(string[] cmdLine)
{
    GameEvents.DrawHud += OnHud;
}

private void OnHud()
{
    float s  = CScreen.Height / 448.0f;        // escala respecto a la referencia de VC
    float x  = 60 * s, y = 60 * s;             // esquina superior izquierda del panel
    float w  = 360 * s, h = 160 * s;

    // --- Fondo en capas (borde rosa, borde cian, relleno) ---
    var outer = new CRect(x,        y,        x + w,        y + h);
    var mid   = new CRect(x + 2*s,  y + 2*s,  x + w - 2*s,  y + h - 2*s);
    var inner = new CRect(x + 4*s,  y + 4*s,  x + w - 4*s,  y + h - 4*s);
    CSprite2d.DrawRect(ref outer, ref ColBorder);
    CSprite2d.DrawRect(ref mid,   ref ColBorder2);
    CSprite2d.DrawRect(ref inner, ref ColPanel);

    // --- Titulo ---
    CFont.SetBackgroundOff();
    CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);
    CFont.SetScale(1.1f * s, 2.0f * s);
    CFont.SetColor(ref ColTitle);
    CFont.PrintString(x + 16 * s, y + 12 * s, "MI MENU");

    // --- Lineas ---
    CFont.SetFontStyle((short)eFontStyle.FONT_STANDARD);
    CFont.SetScale(0.85f * s, 1.6f * s);
    CFont.SetColor(ref ColText);

    string[] items = { "Opcion 1", "Opcion 2", "Opcion 3" };
    for (int i = 0; i < items.Length; i++)
        CFont.PrintString(x + 20 * s, y + (56 + i * 26) * s, items[i]);
}
`}

<h2>Medir para centrar</h2>
${Docs.csharp`
float w = CFont.GetStringWidth("MI MENU", true);   // OJO: sentence = true
CFont.PrintString((CScreen.Width - w) * 0.5f, 40, "centrado");
`}
<div class="callout warn">
  <span class="callout-title">GetStringWidth con false se corta en el primer espacio</span>
  Pasa <code>true</code> para medir la línea completa.
</div>

<h2>Notas</h2>
<ul>
  <li><b>Escala por resolución</b>: <code>CScreen.Height / 448.0f</code> mantiene el aspecto a cualquier resolución.</li>
  <li><b>Fondo</b>: <code>CSprite2d.DrawRect(ref CRect, ref CRGBA)</code> es la misma función que el juego usa para los recuadros de subtítulo.</li>
  <li><b>Fuente</b>: <code>eFontStyle.FONT_HEADING</code> para títulos, <code>FONT_STANDARD</code> para líneas.</li>
  <li><b>Orden</b>: <code>DrawHud</code> va por encima del HUD; <code>Draw</code> queda por debajo.</li>
</ul>

<div class="callout danger">
  <span class="callout-title">CMessages::AddBigMessage con string crashea</span>
  Guarda el puntero al texto y lo lee al renderizar; el buffer temporal de .NET se libera. Usa un
  buffer nativo persistente o <code>CFont</code>.
</div>

<h2>Ver también</h2>
<div class="card-grid">
  <a class="card" href="#/ref-dibujo"><h3>Dibujo →</h3><p>CFont, CSprite2d, D3D8.</p></a>
  <a class="card" href="#/ejemplo-trainer"><h3>Mod ejemplo: trainer →</h3><p>HUD con menú de 12 opciones.</p></a>
</div>
`
});
