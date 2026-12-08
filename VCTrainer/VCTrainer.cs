using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace VCTrainer
{
    /// <summary>
    /// "VCTrainer" sample mod: a trainer with its own HUD that exercises many SDK subsystems
    /// that are already wrapped.
    ///
    /// <para><b>Keys</b> (F1-F3 are replay in VC and F5-F11 are used by VCVehicleSpawner/VCTest):</para>
    /// <list type="bullet">
    ///   <item><c>F12</c> — next menu option</item>
    ///   <item><c>F4</c> — run the selected option</item>
    ///   <item><c>H</c> — show / hide the HUD</item>
    /// </list>
    ///
    /// <para><b>HUD</b>: drawn with <see cref="CFont"/> every frame from the
    /// <see cref="GameEvents.Draw"/> event (path validated in Phase E, Block 5).</para>
    ///
    /// <para>Subsystems used: <c>CClock</c>, <c>CWeather</c>, <c>CPed</c>/<c>CPlayerPed</c>,
    /// <c>CPlayerInfo</c>, <c>CCamera</c>, <c>CWorld</c> (explosions), <c>CRadar</c>, <c>CMatrix</c>,
    /// <c>CFont</c>/<c>CRGBA</c> and game input (<c>IsKeyJustPressed</c>).</para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "F4,F12,H")]
    public class VCTrainer : VCPlugin
    {
        /// <summary>A menu option: name + action.</summary>
        private sealed class Option
        {
            public readonly string Name;
            public readonly Action Run;
            public Option(string name, Action run) { Name = name; Run = run; }
        }

        /// <summary>Offset of the "forward" vector inside CMatrix (the <c>up</c> field).</summary>
        private const int ForwardOffset = 0x10;

        private readonly Option[] _options;
        private int _index;

        // State of the toggle-style "cheats".
        private Weather _weather = Weather.Sunny;

        // HUD colours (fields so they can be passed by 'ref' to the CFont/CSprite2d setters).
        // "Vice City" palette: pink/magenta + cyan over dark purple.
        private CRGBA _colTitle = new CRGBA(255, 90, 190, 255);   // hot pink (title)
        private CRGBA _colNormal = new CRGBA(236, 244, 255, 255); // bluish white
        private CRGBA _colSel = new CRGBA(90, 240, 255, 255);     // cyan (selection)
        private CRGBA _colStatus = new CRGBA(255, 150, 215, 255); // light pink
        private CRGBA _colShadow = new CRGBA(0, 0, 0, 210);
        private CRGBA _colPanel = new CRGBA(46, 4, 58, 200);      // dark purple (background)
        private CRGBA _colBorder = new CRGBA(255, 40, 160, 235);  // pink (outer border)
        private CRGBA _colBorder2 = new CRGBA(90, 240, 255, 200); // cyan (inner border)
        private CRGBA _colSelBar = new CRGBA(255, 40, 160, 130);  // translucent pink (selection)
        private CRGBA _colSep = new CRGBA(255, 40, 160, 180);     // pink (separator)

        /// <summary>Reference height of the Vice City HUD (RsGlobal is initialised to 640x448).</summary>
        private const float BaseHeight = 448f;

        // HUD scale (multiplied by H/448). Adjust the panel/text size here.
        private const float HudScaleX = 0.34f;
        private const float HudScaleY = 0.70f;
        private const float HudPad = 9f;     // panel padding (x H/448)
        private const float HudLineH = 13f;  // line height (x H/448)

        private bool _hudLoggedOnce;
        private bool _hudVisible = true;

        // =====================================================================
        //  HUD cache
        //  The HUD is drawn from the Draw event, on the game thread: every string built per
        //  frame is garbage that the GC collects mid-frame. It only changes when the option
        //  (F12), the resolution or a state value changes, so it is cached.
        // =====================================================================
        private static readonly string Title =
            "[ VCTRAINER ]   F12 = next   F4 = run   H = hide";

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
                new Option("Time +1",                       OpTime),
                new Option("Weather: next",                 OpWeather),
                new Option("Health to max",                 OpHealth),
                new Option("Armour to max",                 OpArmour),
                new Option("+1 wanted level",               OpWantedUp),
                new Option("Clear wanted level",            OpWantedClear),
                new Option("+$ 25,000",                     OpMoney),
                new Option("Shake camera",                  OpCamShake),
                new Option("Explosion ahead",               OpExplode),
                new Option("Blip on radar",                 OpBlip),
                new Option("Infinite sprint (toggle)",      OpSprint),
                new Option("Air teleport (+40 Z)",          OpTeleportUp),
            };
            _optionLines = new string[_options.Length];

            GameTicking += Tick;
            GameEvents.Draw += OnDraw; // per-frame HUD

            Console.WriteLine("[VCTrainer] F12 = next | F4 = run | H = show/hide HUD");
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
                Console.WriteLine($"[VCTrainer] option {_index + 1}/{_options.Length}: {_options[_index].Name}");
            }

            if (IsKeyJustPressed(Keys.F4))
            {
                string name = _options[_index].Name;
                try
                {
                    _options[_index].Run();
                    Console.WriteLine($"[VCTrainer] executed: {name}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[VCTrainer] ERROR in '{name}': {ex.Message}");
                }
            }
        }

        // =====================================================================
        //  Actions (each one exercises a different SDK subsystem)
        // =====================================================================

        private void OpTime()
        {
            byte h = (byte)((CClock.GameClockHours + 1) % 24);
            CClock.SetGameClock(h, CClock.GameClockMinutes);
            Console.WriteLine($"[VCTrainer]   time -> {h:00}:{CClock.GameClockMinutes:00}");
        }

        private void OpWeather()
        {
            _weather = (Weather)(((int)_weather + 1) % 6);
            CWeather.ForceWeatherNow(_weather);
            Console.WriteLine($"[VCTrainer]   weather -> {_weather}");
        }

        private void OpHealth()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            ped.Health = 100f;
            Console.WriteLine($"[VCTrainer]   health -> {ped.Health:0}");
        }

        private void OpArmour()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            ped.Armour = 100f;
            Console.WriteLine($"[VCTrainer]   armour -> {ped.Armour:0}");
        }

        private void OpWantedUp()
        {
            CPlayerPed ped = CPlayerInfo.Player1.Ped;
            if (ped == null || ped.BaseAddress == 0) return;
            CWanted w = ped.Wanted;
            int cur = w != null ? (int)w.WantedLevel : 0;
            int lvl = Math.Min(6, cur + 1);
            ped.SetWantedLevel(lvl);
            Console.WriteLine($"[VCTrainer]   wanted -> {lvl}");
        }

        private void OpWantedClear()
        {
            CPlayerPed ped = CPlayerInfo.Player1.Ped;
            if (ped == null || ped.BaseAddress == 0) return;
            ped.SetWantedLevel(0);
            Console.WriteLine("[VCTrainer]   wanted -> 0");
        }

        private void OpMoney()
        {
            CPlayerInfo pi = CPlayerInfo.Player1;
            pi.Money += 25000;
            Console.WriteLine($"[VCTrainer]   money -> {pi.Money}");
        }

        private void OpCamShake()
        {
            // CamShake scales the shake according to the DISTANCE to the point (x,y,z): you must pass a
            // nearby position (the player's), not the origin.
            CPed ped = CPed.FindPlayerPed();
            float x = 0f, y = 0f, z = 0f;
            if (ped != null)
            {
                CVector p = ped.Placement.pos;
                x = p.X; y = p.Y; z = p.Z;
            }
            CCamera.TheCamera.CamShake(1.0f, x, y, z);
            Console.WriteLine("[VCTrainer]   camera: CamShake");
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

            // ADD_EXPLOSION (opcode 0x20C) creates a VISIBLE explosion at the point. CWorld::TriggerExplosion
            // only affects entities inside the radius (on an empty street nothing is seen).
            Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, pos.X, pos.Y, pos.Z, 0);
            Console.WriteLine($"[VCTrainer]   explosion @ ({pos.X:0},{pos.Y:0},{pos.Z:0})");
        }

        private void OpBlip()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            CVector pos = ped.Placement.pos;
            // SetCoordBlip assigns a persistent tRadarTrace (visible on radar/map);
            // ShowRadarMarker only draws a world marker.
            int idx = CRadar.SetCoordBlip(eBlipType.BLIP_COORD, pos,
                (uint)eBlipColour.BLIP_COLOUR_YELLOW, eBlipDisplay.BLIP_DISPLAY_BOTH);
            Console.WriteLine($"[VCTrainer]   blip idx={idx} @ ({pos.X:0},{pos.Y:0})");
        }

        private void OpSprint()
        {
            CPlayerInfo pi = CPlayerInfo.Player1;
            pi.InfiniteSprint = !pi.InfiniteSprint;
            Console.WriteLine($"[VCTrainer]   infinite sprint -> {pi.InfiniteSprint}");
        }

        private void OpTeleportUp()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null) return;
            CPlaceable placement = ped.Placement;
            CVector pos = placement.pos;
            pos.Z += 40f;
            placement.pos = pos;
            Console.WriteLine($"[VCTrainer]   teleport Z -> {pos.Z:0}");
        }

        // =====================================================================
        //  HUD (drawn every frame from the Draw event)
        //
        //  "GTA Vice City" style: panel centred on screen, with background and golden
        //  border, and the HEADING font (FONT_HEADING) for the titles.
        //
        //  Geometry: the VC HUD lives in a 640x448 space (RsGlobal). The real resolution
        //  (CScreen.MaximumWidth/Height) is read and everything is scaled by
        //  'H / 448' so the size is proportional to the resolution.
        // =====================================================================

        private void OnDraw()
        {
            if (!_hudVisible) return; // H = show/hide
            try
            {
                float w = CScreen.MaximumWidth;
                float h = CScreen.MaximumHeight;
                if (w < 64f || h < 64f) { w = 640f; h = 448f; } // safe fallback
                float s = h / BaseHeight;                       // resolution factor

                // --- HEADING font (the one for GTA VC titles) ---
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
                        $"scale {s:0.###}, text {contentW:0}, panel {panelX:0}+{panelW:0}");
                }

                // --- panel: double border (pink + cyan) + background (purple) ---
                float bt = Math.Max(2f, 2f * s); // border thickness
                CRect outer = new CRect(panelX, panelY, panelX + panelW, panelY + panelH);
                CRect mid = new CRect(panelX + bt, panelY + bt, panelX + panelW - bt, panelY + panelH - bt);
                CRect inner = new CRect(panelX + bt * 2f, panelY + bt * 2f, panelX + panelW - bt * 2f, panelY + panelH - bt * 2f);
                CSprite2d.DrawRect(ref outer, ref _colBorder);   // pink
                CSprite2d.DrawRect(ref mid, ref _colBorder2);    // cyan
                CSprite2d.DrawRect(ref inner, ref _colPanel);    // purple background

                // --- title (centred) ---
                CFont.SetColor(ref _colTitle);
                DrawCentered(title, panelY + pad, w);

                float sepY = panelY + pad + lineH * 1.35f;
                DrawSeparator(panelX + pad * 0.5f, panelX + panelW - pad * 0.5f, sepY, s);

                // --- options ---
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

                // --- separator + status (centred) ---
                float sepY2 = y + lineH * 0.15f;
                DrawSeparator(panelX + pad * 0.5f, panelX + panelW - pad * 0.5f, sepY2, s);

                CFont.SetColor(ref _colStatus);
                DrawCentered(status, sepY2 + lineH * 0.55f, w);
            }
            catch
            {
                // The HUD is optional; it must never bring down the game's draw frame.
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

            // height = pad + title + separator + n options + separator + status + pad
            _layoutPanelH = _layoutPad * 2f + _layoutLineH * (n + 4);
            _layoutPanelY = (h - _layoutPanelH) * 0.5f;

            // width = the longest text + padding
            float contentW = TextWidth(Title);
            for (int i = 0; i < n; i++)
                contentW = Math.Max(contentW, TextWidth(_optionLines[i]));
            contentW = Math.Max(contentW, TextWidth(status));

            _layoutTextW = contentW;
            _layoutPanelW = contentW + _layoutPad * 2f;
            _layoutPanelX = (w - _layoutPanelW) * 0.5f;
        }

        /// <summary>Text width in HUD space (CFont::GetStringWidth).</summary>
        private static float TextWidth(string text)
        {
            // WARNING: the 2nd argument must be TRUE; with FALSE GetStringWidth (0x550650) stops
            // at the first space (it measures only the first word) -> panel too narrow.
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
                "Time {0:00}:{1:00}   Health {2}   Armour {3}   Wanted {4}   $ {5}   InfSprint {6}",
                hours, minutes, health, armour, wanted, money, sprint ? "ON" : "OFF");
            return _statusText;
        }
    }
}
