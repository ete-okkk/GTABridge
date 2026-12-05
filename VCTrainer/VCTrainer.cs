using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace VCTrainer
{
    /// <summary>
    /// Mod de ejemplo "VCTrainer": un trainer con HUD propio que ejercita muchos
    /// subsistemas del SDK ya wrappeados.
    ///
    /// <para><b>Teclas</b> (F1-F3 son replay en VC y F5-F11 las usan VCVehicleSpawner/VCTest):</para>
    /// <list type="bullet">
    ///   <item><c>F12</c> — siguiente opción del menú</item>
    ///   <item><c>F4</c> — ejecutar la opción seleccionada</item>
    ///   <item><c>H</c> — mostrar / ocultar el HUD</item>
    /// </list>
    ///
    /// <para><b>HUD</b>: se dibuja con <see cref="CFont"/> cada frame desde el evento
    /// <see cref="GameEvents.Draw"/> (ruta validada en la Fase E, Bloque 5).</para>
    ///
    /// <para>Subsistemas usados: <c>CClock</c>, <c>CWeather</c>, <c>CPed</c>/<c>CPlayerPed</c>,
    /// <c>CPlayerInfo</c>, <c>CCamera</c>, <c>CWorld</c> (explosiones), <c>CRadar</c>, <c>CMatrix</c>,
    /// <c>CFont</c>/<c>CRGBA</c> y el input del juego (<c>IsKeyJustPressed</c>).</para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "F4,F12,H")]
    public class VCTrainer : VCPlugin
    {
        /// <summary>Una opción del menú: nombre + acción.</summary>
        private sealed class Option
        {
            public readonly string Name;
            public readonly Action Run;
            public Option(string name, Action run) { Name = name; Run = run; }
        }

        /// <summary>Offset del vector "hacia delante" dentro de CMatrix (campo <c>up</c>).</summary>
        private const int ForwardOffset = 0x10;

        private readonly Option[] _options;
        private int _index;

        // Estado de los "cheats" de tipo toggle.
        private Weather _weather = Weather.Sunny;

        // Colores del HUD (campos para poder pasarlos por 'ref' a los setters de CFont/CSprite2d).
        // Paleta "Vice City": rosa/magenta + cian sobre morado oscuro.
        private CRGBA _colTitle = new CRGBA(255, 90, 190, 255);   // rosa fuerte (titulo)
        private CRGBA _colNormal = new CRGBA(236, 244, 255, 255); // blanco azulado
        private CRGBA _colSel = new CRGBA(90, 240, 255, 255);     // cian (seleccion)
        private CRGBA _colStatus = new CRGBA(255, 150, 215, 255); // rosa claro
        private CRGBA _colShadow = new CRGBA(0, 0, 0, 210);
        private CRGBA _colPanel = new CRGBA(46, 4, 58, 200);      // morado oscuro (fondo)
        private CRGBA _colBorder = new CRGBA(255, 40, 160, 235);  // rosa (borde exterior)
        private CRGBA _colBorder2 = new CRGBA(90, 240, 255, 200); // cian (borde interior)
        private CRGBA _colSelBar = new CRGBA(255, 40, 160, 130);  // rosa translucido (seleccion)
        private CRGBA _colSep = new CRGBA(255, 40, 160, 180);     // rosa (separador)

        /// <summary>Altura de referencia del HUD de Vice City (RsGlobal se inicializa a 640x448).</summary>
        private const float BaseHeight = 448f;

        // Escala del HUD (multiplicada por H/448). Ajusta aquí el tamaño del panel/texto.
        private const float HudScaleX = 0.34f;
        private const float HudScaleY = 0.70f;
        private const float HudPad = 9f;     // padding del panel (x H/448)
        private const float HudLineH = 13f;  // alto de linea (x H/448)

        private bool _hudLoggedOnce;
        private bool _hudVisible = true;

        // =====================================================================
        //  Cache del HUD
        //  El HUD se dibuja desde el evento Draw, en el hilo del juego: cada string que se
        //  construye por frame es basura que el GC recoge a mitad de frame. Solo cambia al
        //  cambiar de opcion (F12), de resolucion o de un valor del estado, asi que se cachea.
        // =====================================================================
        private static readonly string Title =
            "[ VCTRAINER ]   F12 = siguiente   F4 = ejecutar   H = ocultar";

        private string[] _optionLines;
        private int _optionLinesIndex = -1;

        private string _statusText;
        private int _statusHours = -1, _statusMinutes = -1, _statusHealth = -1,
                    _statusArmour = -1, _statusWanted = -1, _statusMoney = int.MinValue;
        private bool _statusSprint;

        private float _layoutScale = -1f;
        private float _layoutWidth, _layoutHeight;
        private float _layoutPad, _layoutLineH;
        private float _layoutPanelX, _layoutPanelY, _layoutPanelW, _layoutPanelH, _layoutTextW;
        private int _layoutIndex = -1;
        private string _layoutStatus;

        public VCTrainer(string[] cmdLine)
        {
            _options = new[]
            {
                new Option("Hora +1",                       OpTime),
                new Option("Clima: siguiente",              OpWeather),
                new Option("Salud al maximo",               OpHealth),
                new Option("Chaleco al maximo",             OpArmour),
                new Option("+1 nivel de busqueda",          OpWantedUp),
                new Option("Quitar busqueda",               OpWantedClear),
                new Option("+$ 25.000",                     OpMoney),
                new Option("Sacudir camara",                OpCamShake),
                new Option("Explosion delante",             OpExplode),
                new Option("Blip en el radar",              OpBlip),
                new Option("Sprint infinito (toggle)",      OpSprint),
                new Option("Teletransporte aereo (+40 Z)",  OpTeleportUp),
            };
            _optionLines = new string[_options.Length];

            GameTicking += Tick;
            GameEvents.Draw += OnDraw; // HUD por frame

            Console.WriteLine("[VCTrainer] F12 = siguiente | F4 = ejecutar | H = mostrar/ocultar HUD");
        }

        private void Tick()
        {
            if (IsKeyJustPressed(Keys.H))
            {
                _hudVisible = !_hudVisible;
                Console.WriteLine($"[VCTrainer] HUD {(_hudVisible ? "ON" : "OFF")}");
            }

            if (IsKeyJustPressed(Keys.F12))
            {
                _index = (_index + 1) % _options.Length;
                Console.WriteLine($"[VCTrainer] opcion {_index + 1}/{_options.Length}: {_options[_index].Name}");
            }

            if (IsKeyJustPressed(Keys.F4))
            {
                string name = _options[_index].Name;
                try
                {
                    _options[_index].Run();
                    Console.WriteLine($"[VCTrainer] ejecutado: {name}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[VCTrainer] ERROR en '{name}': {ex.Message}");
                }
            }
        }

        // =====================================================================
        //  Acciones (cada una ejercita un subsistema distinto del SDK)
        // =====================================================================

        private void OpTime()
        {
            byte h = (byte)((CClock.GameClockHours + 1) % 24);
            CClock.SetGameClock(h, CClock.GameClockMinutes);
            Console.WriteLine($"[VCTrainer]   hora -> {h:00}:{CClock.GameClockMinutes:00}");
        }

        private void OpWeather()
        {
            _weather = (Weather)(((int)_weather + 1) % 6);
            CWeather.ForceWeatherNow(_weather);
            Console.WriteLine($"[VCTrainer]   clima -> {_weather}");
        }

        private void OpHealth()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            ped.Health = 100f;
            Console.WriteLine($"[VCTrainer]   salud -> {ped.Health:0}");
        }

        private void OpArmour()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            ped.Armour = 100f;
            Console.WriteLine($"[VCTrainer]   chaleco -> {ped.Armour:0}");
        }

        private void OpWantedUp()
        {
            CPlayerPed ped = CPlayerInfo.Player1.Ped;
            if (ped == null || ped.BaseAddress == 0) return;
            CWanted w = ped.Wanted;
            int cur = w != null ? (int)w.WantedLevel : 0;
            int lvl = Math.Min(6, cur + 1);
            ped.SetWantedLevel(lvl);
            Console.WriteLine($"[VCTrainer]   busqueda -> {lvl}");
        }

        private void OpWantedClear()
        {
            CPlayerPed ped = CPlayerInfo.Player1.Ped;
            if (ped == null || ped.BaseAddress == 0) return;
            ped.SetWantedLevel(0);
            Console.WriteLine("[VCTrainer]   busqueda -> 0");
        }

        private void OpMoney()
        {
            CPlayerInfo pi = CPlayerInfo.Player1;
            pi.Money += 25000;
            Console.WriteLine($"[VCTrainer]   dinero -> {pi.Money}");
        }

        private void OpCamShake()
        {
            // CamShake escala la sacudida segun la DISTANCIA al punto (x,y,z): hay que pasar una
            // posicion cercana (la del jugador), no el origen.
            CPed ped = CPed.FindPlayerPed();
            float x = 0f, y = 0f, z = 0f;
            if (ped != null)
            {
                CVector p = ped.Placement.pos;
                x = p.X; y = p.Y; z = p.Z;
            }
            CCamera.TheCamera.CamShake(1.0f, x, y, z);
            Console.WriteLine("[VCTrainer]   camara: CamShake");
        }

        private void OpExplode()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;

            CVector pos = ped.Placement.pos;
            CVector fwd = Memory.ReadVector(ped.Placement.BaseAddress + ForwardOffset);
            float len = (float)Math.Sqrt(fwd.X * fwd.X + fwd.Y * fwd.Y);
            if (len > 0.0001f) { fwd.X /= len; fwd.Y /= len; } else { fwd.X = 0f; fwd.Y = 1f; }
            pos.X += fwd.X * 6f;
            pos.Y += fwd.Y * 6f;

            // ADD_EXPLOSION (opcode 0x20C) crea una explosion VISIBLE en el punto. CWorld::TriggerExplosion
            // solo afecta a entidades dentro del radio (en una calle vacia no se ve nada).
            Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, pos.X, pos.Y, pos.Z, 0);
            Console.WriteLine($"[VCTrainer]   explosion @ ({pos.X:0},{pos.Y:0},{pos.Z:0})");
        }

        private void OpBlip()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            CVector pos = ped.Placement.pos;
            // SetCoordBlip asigna un tRadarTrace persistente (visible en radar/mapa);
            // ShowRadarMarker solo dibuja un marcador de mundo.
            int idx = CRadar.SetCoordBlip(eBlipType.BLIP_COORD, pos,
                (uint)eBlipColour.BLIP_COLOUR_YELLOW, eBlipDisplay.BLIP_DISPLAY_BOTH);
            Console.WriteLine($"[VCTrainer]   blip idx={idx} @ ({pos.X:0},{pos.Y:0})");
        }

        private void OpSprint()
        {
            CPlayerInfo pi = CPlayerInfo.Player1;
            pi.InfiniteSprint = !pi.InfiniteSprint;
            Console.WriteLine($"[VCTrainer]   sprint infinito -> {pi.InfiniteSprint}");
        }

        private void OpTeleportUp()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            CPlaceable placement = ped.Placement;
            CVector pos = placement.pos;
            pos.Z += 40f;
            placement.pos = pos;
            Console.WriteLine($"[VCTrainer]   teletransporte Z -> {pos.Z:0}");
        }

        // =====================================================================
        //  HUD (se dibuja cada frame desde el evento Draw)
        //
        //  Estilo "GTA Vice City": panel centrado en pantalla, con fondo y borde
        //  dorado, y la fuente HEADING (FONT_HEADING) para los titulos.
        //
        //  Geometria: el HUD de VC vive en un espacio de 640x448 (RsGlobal). Se lee
        //  la resolucion real (CScreen.MaximumWidth/Height) y se escala todo por
        //  'H / 448' para que el tamano sea proporcional a la resolucion.
        // =====================================================================

        private void OnDraw()
        {
            if (!_hudVisible) return; // H = mostrar/ocultar
            try
            {
                float w = CScreen.MaximumWidth;
                float h = CScreen.MaximumHeight;
                if (w < 64f || h < 64f) { w = 640f; h = 448f; } // fallback seguro
                float s = h / BaseHeight;                       // factor de resolucion

                // --- fuente HEADING (la de los titulos de GTA VC) ---
                CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);
                CFont.SetPropOn();
                CFont.SetJustifyOff();
                CFont.SetRightJustifyOff();
                CFont.SetCentreOff();
                CFont.SetBackgroundOff();
                CFont.SetScale(HudScaleX * s, HudScaleY * s);
                CFont.SetDropShadowPosition(1);
                CFont.SetDropColor(ref _colShadow);

                string title = Title;
                string status = StatusText();

                EnsureOptionLines();
                EnsureLayout(w, h, s, status);

                int n = _options.Length;
                float pad = _layoutPad;
                float lineH = _layoutLineH;

                float panelH = _layoutPanelH;
                float panelY = _layoutPanelY;
                float contentW = _layoutTextW;
                float panelW = _layoutPanelW;
                float panelX = _layoutPanelX;

                if (!_hudLoggedOnce)
                {
                    _hudLoggedOnce = true;
                    Console.WriteLine(
                        $"[VCTrainer] HUD: max {w:0}x{h:0}, screen {CScreen.Width}x{CScreen.Height}, " +
                        $"escala {s:0.###}, texto {contentW:0}, panel {panelX:0}+{panelW:0}");
                }

                // --- panel: doble borde (rosa + cian) + fondo (morado) ---
                float bt = Math.Max(2f, 2f * s); // grosor del borde
                CRect outer = new CRect(panelX, panelY, panelX + panelW, panelY + panelH);
                CRect mid = new CRect(panelX + bt, panelY + bt, panelX + panelW - bt, panelY + panelH - bt);
                CRect inner = new CRect(panelX + bt * 2f, panelY + bt * 2f, panelX + panelW - bt * 2f, panelY + panelH - bt * 2f);
                CSprite2d.DrawRect(ref outer, ref _colBorder);   // rosa
                CSprite2d.DrawRect(ref mid, ref _colBorder2);    // cian
                CSprite2d.DrawRect(ref inner, ref _colPanel);    // fondo morado

                // --- titulo (centrado) ---
                CFont.SetColor(ref _colTitle);
                DrawCentered(title, panelY + pad, w);

                float sepY = panelY + pad + lineH * 1.35f;
                DrawSeparator(panelX + pad * 0.5f, panelX + panelW - pad * 0.5f, sepY, s);

                // --- opciones ---
                float y = sepY + lineH * 0.55f;
                for (int i = 0; i < n; i++)
                {
                    string line = _optionLines[i];
                    float tx = (w - TextWidth(line)) * 0.5f;

                    if (i == _index)
                    {
                        CRect sel = new CRect(panelX + 4f, y - 1f, panelX + panelW - 4f, y + lineH - 2f);
                        CSprite2d.DrawRect(ref sel, ref _colSelBar);
                        CFont.SetColor(ref _colSel);
                    }
                    else
                    {
                        CFont.SetColor(ref _colNormal);
                    }

                    CFont.PrintString(tx, y, line);
                    y += lineH;
                }

                // --- separador + estado (centrado) ---
                float sepY2 = y + lineH * 0.15f;
                DrawSeparator(panelX + pad * 0.5f, panelX + panelW - pad * 0.5f, sepY2, s);

                CFont.SetColor(ref _colStatus);
                DrawCentered(status, sepY2 + lineH * 0.55f, w);
            }
            catch
            {
                // El HUD es opcional; nunca debe tumbar el frame de dibujado del juego.
            }
        }

        /// <summary>
        /// Rebuilds the option lines only when the selection changes (F12): the prefix and the
        /// geometry depend on the selected index, nothing else.
        /// </summary>
        private void EnsureOptionLines()
        {
            if (_optionLines != null && _optionLinesIndex == _index)
                return;

            _optionLinesIndex = _index;
            for (int i = 0; i < _options.Length; i++)
            {
                string prefix = (i == _index) ? "> " : "  ";
                _optionLines[i] = prefix + (i + 1) + ". " + _options[i].Name;
            }
        }

        /// <summary>
        /// Recomputes the panel geometry only when the inputs it depends on change: the
        /// resolution, the selected option (its "&gt; " prefix is wider than "  ") or the status
        /// text. Measuring every line with <c>CFont.GetStringWidth</c> on every frame was the
        /// other half of the per-frame cost of the HUD.
        /// </summary>
        private void EnsureLayout(float w, float h, float s, string status)
        {
            if (s == _layoutScale && w == _layoutWidth && h == _layoutHeight &&
                _index == _layoutIndex && ReferenceEquals(status, _layoutStatus))
                return;

            _layoutScale = s;
            _layoutWidth = w;
            _layoutHeight = h;
            _layoutIndex = _index;
            _layoutStatus = status;

            int n = _options.Length;
            _layoutPad = HudPad * s;
            _layoutLineH = HudLineH * s;

            // altura = pad + titulo + separador + n opciones + separador + estado + pad
            _layoutPanelH = _layoutPad * 2f + _layoutLineH * (n + 4);
            _layoutPanelY = (h - _layoutPanelH) * 0.5f;

            // ancho = el texto mas largo + padding
            float contentW = TextWidth(Title);
            for (int i = 0; i < n; i++)
                contentW = Math.Max(contentW, TextWidth(_optionLines[i]));
            contentW = Math.Max(contentW, TextWidth(status));

            _layoutTextW = contentW;
            _layoutPanelW = contentW + _layoutPad * 2f;
            _layoutPanelX = (w - _layoutPanelW) * 0.5f;
        }

        /// <summary>Ancho del texto en el espacio del HUD (CFont::GetStringWidth).</summary>
        private static float TextWidth(string text)
        {
            // OJO: el 2º argumento debe ser TRUE; con FALSE GetStringWidth (0x550650) se detiene
            // en el primer espacio (mide solo la primera palabra) -> panel demasiado estrecho.
            float w = CFont.GetStringWidth(text, true);
            return w > 0f ? w : 0f;
        }

        private static void DrawCentered(string text, float y, float screenW)
        {
            float x = (screenW - TextWidth(text)) * 0.5f;
            CFont.PrintString(x, y, text);
        }

        private void DrawSeparator(float x1, float x2, float y, float scale)
        {
            CRect r = new CRect(x1, y, x2, y + Math.Max(1f, scale));
            CSprite2d.DrawRect(ref r, ref _colSep);
        }

        /// <summary>
        /// Status line of the HUD. It is rebuilt only when one of the values it shows changes
        /// (health, money, clock...), so a steady frame reuses the same string instance.
        /// </summary>
        private string StatusText()
        {
            int health = 0, armour = 0, wanted = 0;
            CPed ped = CPed.FindPlayerPed();
            if (ped != null)
            {
                health = (int)ped.Health;
                armour = (int)ped.Armour;
                CPlayerPed pp = ped as CPlayerPed;
                if (pp != null)
                {
                    CWanted w = pp.Wanted;
                    if (w != null) wanted = (int)w.WantedLevel;
                }
            }

            CPlayerInfo pi = CPlayerInfo.Player1;
            int money = pi != null ? pi.Money : 0;
            bool sprint = pi != null && pi.InfiniteSprint;

            int hours = CClock.GameClockHours;
            int minutes = CClock.GameClockMinutes;

            if (_statusText != null &&
                hours == _statusHours && minutes == _statusMinutes &&
                health == _statusHealth && armour == _statusArmour &&
                wanted == _statusWanted && money == _statusMoney && sprint == _statusSprint)
                return _statusText;

            _statusHours = hours;
            _statusMinutes = minutes;
            _statusHealth = health;
            _statusArmour = armour;
            _statusWanted = wanted;
            _statusMoney = money;
            _statusSprint = sprint;

            _statusText = string.Format(
                "Hora {0:00}:{1:00}   Vida {2}   Chaleco {3}   Busqueda {4}   $ {5}   SprintInf {6}",
                hours, minutes, health, armour, wanted, money, sprint ? "ON" : "OFF");
            return _statusText;
        }
    }
}
