using System;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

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
    /// </list>
    ///
    /// <para><b>HUD</b>: se dibuja con <see cref="CFont"/> cada frame desde el evento
    /// <see cref="GameEvents.Draw"/> (ruta validada en la Fase E, Bloque 5).</para>
    ///
    /// <para>Subsistemas usados: <c>CClock</c>, <c>CWeather</c>, <c>CPed</c>/<c>CPlayerPed</c>,
    /// <c>CPlayerInfo</c>, <c>CCamera</c>, <c>CWorld</c> (explosiones), <c>CRadar</c>, <c>CMatrix</c>,
    /// <c>CFont</c>/<c>CRGBA</c> y el input del juego (<c>IsKeyJustPressed</c>).</para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0")]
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

        // Colores del HUD (locales para poder pasarlos por 'ref').
        private CRGBA _colTitle = new CRGBA(255, 220, 60, 255);
        private CRGBA _colNormal = new CRGBA(235, 235, 235, 255);
        private CRGBA _colSel = new CRGBA(120, 255, 120, 255);
        private CRGBA _colStatus = new CRGBA(180, 220, 255, 255);
        private CRGBA _colShadow = new CRGBA(0, 0, 0, 200);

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

            GameTicking += Tick;
            GameEvents.Draw += OnDraw; // HUD por frame

            Console.WriteLine("[VCTrainer] F12 = siguiente | F4 = ejecutar | HUD en 'Draw' (CFont)");
        }

        private void Tick()
        {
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
            int idx = CRadar.SetCoordBlip(eBlipType.BLIP_COORD, ref pos,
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
        // =====================================================================

        private void OnDraw()
        {
            try
            {
                CFont.SetScale(0.42f, 0.9f);
                CFont.SetFontStyle(1);
                CFont.SetDropShadowPosition(1);
                CFont.SetDropColor(ref _colShadow);

                CFont.SetColor(ref _colTitle);
                CFont.PrintString(20f, 28f, "[VCTrainer]  F12 = siguiente   F4 = ejecutar");

                float y = 46f;
                for (int i = 0; i < _options.Length; i++)
                {
                    if (i == _index) CFont.SetColor(ref _colSel);
                    else CFont.SetColor(ref _colNormal);
                    string line = (i == _index ? ">> " : "   ") + (i + 1) + ". " + _options[i].Name;
                    CFont.PrintString(20f, y, line);
                    y += 12f;
                }

                // Línea de estado en vivo.
                string status = BuildStatus();
                CFont.SetColor(ref _colStatus);
                CFont.PrintString(20f, y + 6f, status);
            }
            catch
            {
                // El HUD es opcional; nunca debe tumbar el frame de dibujado del juego.
            }
        }

        private string BuildStatus()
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

            return string.Format(
                "Hora {0:00}:{1:00}   Vida {2}   Chaleco {3}   Busqueda {4}   $ {5}   SprintInf {6}",
                CClock.GameClockHours, CClock.GameClockMinutes, health, armour, wanted, money,
                pi != null && pi.InfiniteSprint ? "ON" : "OFF");
        }
    }
}
