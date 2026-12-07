GTABridgeDocs.page({
  id: 'recetas-hud',
  lang: 'en',
  group: 'recetas',
  title: 'Custom HUD with a panel and a font',
  order: 2,
  summary: 'Draw a centred panel with a background (CSprite2d) and text (CFont) scaled to the resolution.',
  tags: ['recipe', 'snippet', 'hud', 'panel', 'cfont', 'csprite2d', 'drawrect', 'drawhud', 'scale', 'overlay'],
  body: `
<h1>Custom HUD with a panel and a font</h1>
<p class="lead">A menu panel with a background and text, drawn every frame from
<code>GameEvents.DrawHud</code> (so it stays above the game HUD) and scaled to the resolution.</p>

<h2>Code</h2>
${Docs.csharp`
using GTABridge;
using GTABridge.ViceCity;

private static readonly CRGBA ColBorder = new CRGBA(255, 45, 149, 235);  // pink
private static readonly CRGBA ColBorder2 = new CRGBA(0, 229, 255, 235);  // cyan
private static readonly CRGBA ColPanel  = new CRGBA(30, 12, 60, 200);    // purple background
private static readonly CRGBA ColTitle  = new CRGBA(255, 255, 255, 255);
private static readonly CRGBA ColText   = new CRGBA(210, 220, 240, 255);

public MiPlugin(string[] cmdLine)
{
    GameEvents.DrawHud += OnHud;
}

private void OnHud()
{
    float s  = CScreen.Height / 448.0f;        // scale relative to the VC reference
    float x  = 60 * s, y = 60 * s;             // top-left corner of the panel
    float w  = 360 * s, h = 160 * s;

    // --- Layered background (pink border, cyan border, fill) ---
    var outer = new CRect(x,        y,        x + w,        y + h);
    var mid   = new CRect(x + 2*s,  y + 2*s,  x + w - 2*s,  y + h - 2*s);
    var inner = new CRect(x + 4*s,  y + 4*s,  x + w - 4*s,  y + h - 4*s);
    CSprite2d.DrawRect(ref outer, ref ColBorder);
    CSprite2d.DrawRect(ref mid,   ref ColBorder2);
    CSprite2d.DrawRect(ref inner, ref ColPanel);

    // --- Title ---
    CFont.SetBackgroundOff();
    CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);
    CFont.SetScale(1.1f * s, 2.0f * s);
    CFont.SetColor(ref ColTitle);
    CFont.PrintString(x + 16 * s, y + 12 * s, "MY MENU");

    // --- Lines ---
    CFont.SetFontStyle((short)eFontStyle.FONT_STANDARD);
    CFont.SetScale(0.85f * s, 1.6f * s);
    CFont.SetColor(ref ColText);

    string[] items = { "Option 1", "Option 2", "Option 3" };
    for (int i = 0; i < items.Length; i++)
        CFont.PrintString(x + 20 * s, y + (56 + i * 26) * s, items[i]);
}
`}

<h2>Measuring to centre</h2>
${Docs.csharp`
float w = CFont.GetStringWidth("MY MENU", true);   // NOTE: sentence = true
CFont.PrintString((CScreen.Width - w) * 0.5f, 40, "centred");
`}
<div class="callout warn">
  <span class="callout-title">GetStringWidth with false stops at the first space</span>
  Pass <code>true</code> to measure the whole line.
</div>

<h2>Notes</h2>
<ul>
  <li><b>Scale by resolution</b>: <code>CScreen.Height / 448.0f</code> keeps the aspect ratio at any resolution.</li>
  <li><b>Background</b>: <code>CSprite2d.DrawRect(ref CRect, ref CRGBA)</code> is the same function the game uses for subtitle boxes.</li>
  <li><b>Font</b>: <code>eFontStyle.FONT_HEADING</code> for titles, <code>FONT_STANDARD</code> for lines.</li>
  <li><b>Order</b>: <code>DrawHud</code> draws above the HUD; <code>Draw</code> draws below it.</li>
</ul>

<div class="callout danger">
  <span class="callout-title">CMessages::AddBigMessage with a string crashes</span>
  It stores the pointer to the text and reads it while rendering; the .NET temporary buffer is
  already freed. Use a persistent native buffer or <code>CFont</code>.
</div>

<h2>See also</h2>
<div class="card-grid">
  <a class="card" href="#/ref-dibujo"><h3>Drawing →</h3><p>CFont, CSprite2d, D3D8.</p></a>
</div>
`
});
