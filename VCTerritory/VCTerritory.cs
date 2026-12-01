using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace VCTerritory
{
    /// <summary>
    /// Mod de ejemplo "VCTerritory": territorios de pandillas estilo GTA:San Andreas en Vice City.
    ///
    /// <para><b>Qué demuestra del SDK (todo en C# gestionado):</b></para>
    /// <list type="bullet">
    ///   <item><b>Zona en el RADAR</b>: se dibuja el polígono del territorio recortado a la
    ///   circunferencia del radar, con <see cref="CSprite2d.DrawAnyRect"/>, desde el evento
    ///   <see cref="GameEvents.DrawHud"/> (engancha <c>CHud::Draw</c> 0x557320 → encima del radar).</item>
    ///   <item><b>Zona en el MAPA</b> del menú: se engancha <c>CMenuManager::PrintMap</c> 0x49A5B7
    ///   (que pone <c>m_bDrawRadarOrMap=1</c> y dibuja el mapa) con <see cref="Memory.HookEx"/>.</item>
    ///   <item><b>Transformación</b>: <see cref="CRadar.TransformRealWorldPointToRadarSpace"/> + la
    ///   reimplementación en C# de <c>CRadar::TransformRadarPointToScreenSpace</c>.</item>
    ///   <item><b>Zonas del juego</b> (<see cref="CTheZones"/>), <b>borde 3D</b> (<see cref="C3dMarkers"/>),
    ///   <b>partículas</b> (<see cref="CParticle"/>), <b>cámara</b> (<see cref="CCamera.CamShake"/>),
    ///   <b>dinero</b> (<see cref="CPlayerInfo.Money"/>), <b>vehículo</b> (<see cref="CVehicle.Create"/>)
    ///   y <b>HUD</b> (<see cref="CFont"/>/<see cref="CSprite2d"/>).</item>
    /// </list>
    ///
    /// <para><b>Teclas</b>: <c>F9</c> overlay on/off · <c>F10</c> cuadrado en el jugador ·
    /// <c>F11</c> zona real del juego. Entra en un territorio enemigo y quédate dentro 12 s para capturarlo.</para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0")]
    public class VCTerritory : VCPlugin
    {
        // =====================================================================
        //  Territorio
        // =====================================================================
        private sealed class Territory
        {
            public string Name = "VICE CITY";
            public float MinX, MinY, MaxX, MaxY;
            public bool Yours;
            public float Capture;
        }

        private static Territory _territory;
        private static bool _enabled = true;
        private static bool _placedOnce;
        private static bool _wasInside;
        private static bool _entered;          // el jugador ha entrado (transicion fuera->dentro)
        private static int _lastTickMs;

        private static string _message;
        private static int _messageUntilMs;

        private const float TerritoryHalfSize = 90f;
        private const float CaptureSeconds = 12f;

        // =====================================================================
        //  Nativo
        // =====================================================================
        private const int PrintMapAddr = 0x49A5B7; // CMenuManager::PrintMap (thiscall, sin args)

        // FrontEndMenuManager (CMenuManager, 0x869630)
        private const int FeMenuAddr        = 0x869630;
        private const int OffDrawRadarOrMap = 0x35;
        private const int OffMapZoom        = 0x40;
        private const int OffMapBaseX       = 0x44;
        private const int OffMapBaseY       = 0x48;

        // Constantes del layout del radar (.rdata @ 0x68FD00), leidas en runtime.
        private static readonly int[] KAddr =
        {
            0x68FD0C, 0x68FD10, 0x68FD14, 0x68FD18, 0x68FD1C, 0x68FD20,
            0x68FD24, 0x68FD28, 0x68FD2C, 0x68FD30, 0x68FD34
        };
        private static readonly float[] K = new float[11];
        private static bool _kReady;

        // =====================================================================
        //  Colores
        // =====================================================================
        private static CRGBA _enemyFill = new CRGBA(150, 30, 200, 120);
        private static CRGBA _enemyEdge = new CRGBA(210, 120, 255, 235);
        private static CRGBA _yoursFill = new CRGBA(20, 190, 210, 110);
        private static CRGBA _yoursEdge = new CRGBA(120, 245, 255, 235);
        private static CRGBA _colTitle  = new CRGBA(235, 130, 255, 255);
        private static CRGBA _colText   = new CRGBA(236, 244, 255, 255);
        private static CRGBA _colShadow = new CRGBA(0, 0, 0, 220);
        private static CRGBA _colPanel  = new CRGBA(38, 6, 46, 205);
        private static CRGBA _colBorder = new CRGBA(190, 40, 220, 235);
        private static CRGBA _colBarBg  = new CRGBA(20, 8, 26, 220);
        private static CRGBA _colBarFg  = new CRGBA(210, 60, 240, 245);
        private static CRGBA _colGood   = new CRGBA(90, 245, 200, 255);
        private static CRGBA _colBad    = new CRGBA(255, 90, 120, 255);

        // =====================================================================
        //  Hook de PrintMap
        // =====================================================================
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        private static _ThisVoidFn _origPrintMap;
        private static Memory.HookHandle _hPrintMap;
        private static bool _hooksTried;

        private static bool _dbgMapLogged, _dbgRadarLogged, _dbgZoneLogged, _dbgPrintMapLogged;

        // =====================================================================
        //  Vehiculo diferido
        // =====================================================================
        private static string _pendingCar;
        private static int _pendingCarTries;
        private static CVector _pendingCarAt;

        // =====================================================================
        //  Ciclo de vida
        // =====================================================================
        public VCTerritory(string[] cmdLine)
        {
            GameTicking += Tick;
            GameEvents.Draw += OnDraw;        // HUD (debajo del HUD del juego)
            GameEvents.DrawHud += OnDrawHud;  // overlay del radar (encima del HUD)
            Console.WriteLine("[VCTerritory] F9 = overlay radar/mapa | F10 = cuadrado alrededor | F11 = zona real del juego");
        }

        private void Tick()
        {
            if (!_hooksTried)
            {
                _hooksTried = true;
                InstallHooks();
            }

            try { TickCore(); }
            catch (Exception ex) { Console.WriteLine($"[VCTerritory] tick error: {ex.Message}"); }
        }

        private void TickCore()
        {
            CPed ped = CPed.FindPlayerPed();
            if (ped == null || ped.BaseAddress == 0)
                return;

            CVector p = ped.Placement.pos;
            if (!IsFinite(p.X) || !IsFinite(p.Y) || !IsFinite(p.Z))
                return;

            CPlayerInfo player = CPlayerInfo.Player1;
            if (!_placedOnce && player != null && player.IsPlaying)
            {
                _placedOnce = true;
                PlaceSquare(p, true); // centrado en el jugador
            }
            if (!_placedOnce)
                return;

            if (IsKeyJustPressed(Keys.F9))
            {
                _enabled = !_enabled;
                Console.WriteLine($"[VCTerritory] overlay {(_enabled ? "ON" : "OFF")}");
            }
            if (IsKeyJustPressed(Keys.F10))
                PlaceSquare(p, false);
            if (IsKeyJustPressed(Keys.F11))
                PlaceGameZone(p);

            UpdateCapture(p);
            UpdateBorderMarkers(p);
            UpdatePendingCar();
        }

        // =====================================================================
        //  Hooks
        // =====================================================================
        private static void InstallHooks()
        {
            try
            {
                _hPrintMap = Memory.HookEx((IntPtr)PrintMapAddr, new _ThisVoidFn(OnPrintMap),
                    h => _origPrintMap = h.GetOriginal<_ThisVoidFn>());
                Console.WriteLine($"[VCTerritory] hook PrintMap=0x{PrintMapAddr:X} instalado");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCTerritory] no se pudo enganchar PrintMap: {ex.Message}");
            }
        }

        private static void OnPrintMap(IntPtr _this)
        {
            _origPrintMap(_this);
            try
            {
                if (!_dbgPrintMapLogged)
                {
                    _dbgPrintMapLogged = true;
                    Console.WriteLine("[VCTerritory] PrintMap OK (mapa del menu)");
                }
                if (Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
                    DrawOverlayOnce();
            }
            catch { }
        }

        private static int _lastModeLogged = -1;

        private static void OnDrawHud()
        {
            try
            {
                int mode = Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap) ? 1 : 0;
                if (mode != _lastModeLogged)
                {
                    _lastModeLogged = mode;
                    Console.WriteLine($"[VCTerritory] DrawHud modo={(mode == 1 ? "MAPA" : "RADAR")}");
                }
                DrawOverlayOnce();
            }
            catch { }
        }

        private static void DrawOverlayOnce()
        {
            // OJO: NO usar CTimer::FrameCounter como guard de "una vez por frame": al pausar
            // (mapa del menu) el contador se CONGELA y bloquearia el dibujado para siempre.
            // El overlay del radar y el del mapa salen por caminos distintos de todos modos.
            DrawOverlay();
        }

        // =====================================================================
        //  Colocacion
        // =====================================================================
        private static void PlaceSquare(CVector p, bool auto)
        {
            var t = new Territory
            {
                MinX = p.X - TerritoryHalfSize,
                MaxX = p.X + TerritoryHalfSize,
                MinY = p.Y - TerritoryHalfSize,
                MaxY = p.Y + TerritoryHalfSize
            };
            string name = GetZoneName(p);
            t.Name = name ?? "TERRITORIO";
            _territory = t;
            _wasInside = false;
            _entered = false;
            Note($"TERRITORIO: {t.Name}", 2600);
            Console.WriteLine($"[VCTerritory] {(auto ? "auto" : "F10")} territorio '{t.Name}' @ ({p.X:0},{p.Y:0}) [{t.MinX:0},{t.MinY:0} .. {t.MaxX:0},{t.MaxY:0}]");
        }

        private static void PlaceGameZone(CVector p)
        {
            float zx1, zy1, zz1, zx2, zy2, zz2;
            string zname;
            if (!TryGetInfoZone(p, out zx1, out zy1, out zz1, out zx2, out zy2, out zz2, out zname))
            {
                Console.WriteLine("[VCTerritory] F11: el jugador no esta en una info-zone valida");
                return;
            }

            float x1 = Math.Min(zx1, zx2), x2 = Math.Max(zx1, zx2);
            float y1 = Math.Min(zy1, zy2), y2 = Math.Max(zy1, zy2);
            float w = x2 - x1, h = y2 - y1;

            if (w < 40f || h < 40f || w > 1200f || h > 1200f)
            {
                Console.WriteLine($"[VCTerritory] F11: zona '{zname}' con limites no razonables ({w:0}x{h:0}); usando cuadrado");
                PlaceSquare(p, false);
                return;
            }

            var t = new Territory
            {
                Name = string.IsNullOrEmpty(zname) ? "ZONA" : zname,
                MinX = x1, MaxX = x2, MinY = y1, MaxY = y2
            };
            _territory = t;
            _wasInside = false;
            _entered = false;
            Note($"ZONA: {t.Name}", 2600);
            Console.WriteLine($"[VCTerritory] F11 zona real '{t.Name}' ({w:0}x{h:0})");
        }

        // =====================================================================
        //  Captura
        // =====================================================================
        private static void UpdateCapture(CVector p)
        {
            Territory t = _territory;
            if (t == null) return;

            int now = Environment.TickCount;
            float dt = _lastTickMs == 0 ? 0f : (now - _lastTickMs) / 1000f;
            _lastTickMs = now;
            if (dt < 0f || dt > 0.25f) dt = 0.02f;

            bool inside = p.X >= t.MinX && p.X <= t.MaxX && p.Y >= t.MinY && p.Y <= t.MaxY;

            if (inside && !_wasInside)
            {
                _entered = true; // sólo cuenta si has ENTRADO (no si apareces dentro)
                if (!t.Yours)
                {
                    CCamera.TheCamera.CamShake(1.2f, p.X, p.Y, p.Z);
                    Note("ENTRANDO EN TERRITORIO ENEMIGO", 2000);
                }
                else
                {
                    Note("EN TU TERRITORIO", 1500);
                }
                Console.WriteLine($"[VCTerritory] {(t.Yours ? "entras a TU" : "entras a territorio enemigo")} '{t.Name}'");
            }
            _wasInside = inside;

            if (inside && !t.Yours && _entered)
            {
                t.Capture += dt / CaptureSeconds;
                if (t.Capture >= 1f)
                    CaptureTerritory(t, p);
            }
            else if (!inside && t.Capture > 0f)
            {
                t.Capture -= dt / (CaptureSeconds * 1.5f);
                if (t.Capture < 0f) t.Capture = 0f;
            }
        }

        private static void CaptureTerritory(Territory t, CVector p)
        {
            t.Yours = true;
            t.Capture = 0f;

            CPlayerInfo pi = CPlayerInfo.Player1;
            if (pi != null) pi.Money += 3000;

            Note("TERRITORIO CAPTURADO  +$3000", 4000);
            Console.WriteLine($"[VCTerritory] TERRITORIO CAPTURADO: '{t.Name}'");

            float cx = (t.MinX + t.MaxX) * 0.5f;
            float cy = (t.MinY + t.MaxY) * 0.5f;
            float cz = SafeGroundZ(cx, cy);
            try { CCamera.TheCamera.CamShake(2.0f, p.X, p.Y, p.Z); } catch { }
            try { Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, cx, cy, cz + 1f, 0); } catch { }
            try
            {
                CVector pos = new CVector(cx, cy, cz + 1.5f);
                CVector dir = new CVector(0f, 0f, 0.15f);
                for (int i = 0; i < 10; i++)
                {
                    CParticle.AddParticle(tParticleType.PARTICLE_SMOKE, ref pos, ref dir, null, 1.4f, 0, 0, 0, 900);
                    pos.Z += 0.4f;
                }
            }
            catch { }

            _pendingCar = "sentinel";
            _pendingCarTries = 0;
            _pendingCarAt = new CVector(cx, cy, cz + 1.0f);

            try
            {
                CRadar.SetCoordBlip(eBlipType.BLIP_COORD, new CVector(cx, cy, cz),
                    (uint)eBlipColour.BLIP_COLOUR_CYAN, eBlipDisplay.BLIP_DISPLAY_BOTH);
            }
            catch { }
        }

        // =====================================================================
        //  Borde 3D
        // =====================================================================
        private static void UpdateBorderMarkers(CVector player)
        {
            Territory t = _territory;
            if (t == null || !_enabled) return;

            float cx = (t.MinX + t.MaxX) * 0.5f;
            float cy = (t.MinY + t.MaxY) * 0.5f;
            float dx = player.X - cx, dy = player.Y - cy;
            if (dx * dx + dy * dy > 400f * 400f) return;

            byte r = t.Yours ? (byte)90 : (byte)200;
            byte g = 40;
            byte b = t.Yours ? (byte)245 : (byte)255;

            int count = 0;
            const int maxMarkers = 20;
            MarkEdge(t.MinX, t.MinY, t.MaxX, t.MinY, r, g, b, ref count, maxMarkers);
            MarkEdge(t.MaxX, t.MinY, t.MaxX, t.MaxY, r, g, b, ref count, maxMarkers);
            MarkEdge(t.MaxX, t.MaxY, t.MinX, t.MaxY, r, g, b, ref count, maxMarkers);
            MarkEdge(t.MinX, t.MaxY, t.MinX, t.MinY, r, g, b, ref count, maxMarkers);
        }

        private static void MarkEdge(float x1, float y1, float x2, float y2, byte r, byte g, byte b, ref int count, int max)
        {
            float dx = x2 - x1, dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            int n = Math.Max(1, (int)(len / 20f));
            for (int i = 0; i < n && count < max; i++)
            {
                float f = i / (float)n;
                float x = x1 + dx * f, y = y1 + dy * f;
                float z = SafeGroundZ(x, y) + 1.0f;
                CVector pos = new CVector(x, y, z);
                try { C3dMarkers.PlaceMarker(0x7E5700u + (uint)count, (ushort)e3dMarkerType.MARKERTYPE_CYLINDER, ref pos, 1.2f, r, g, b, 200, 0, 0f, 0); }
                catch { }
                count++;
            }
        }

        private static float SafeGroundZ(float x, float y)
        {
            try
            {
                float z = CWorld.FindGroundZForCoord(x, y);
                if (z > -90f && z < 500f) return z;
            }
            catch { }
            return 10f;
        }

        // =====================================================================
        //  Vehiculo
        // =====================================================================
        private static void UpdatePendingCar()
        {
            if (_pendingCar == null) return;
            try
            {
                int id;
                CBaseModelInfo mi = CModelInfo.GetModelInfo(_pendingCar, out id);
                if (mi == null || !CModelInfo.IsVehicleModel(id)) { _pendingCar = null; return; }

                CStreaming.RequestModel(id, StreamingFlags.PriorityRequest);
                CStreaming.LoadAllRequestedModels(false);

                if (CStreaming.GetInfoForModel(id).LoadState == StreamingLoadState.Loaded)
                {
                    CVehicle car = CVehicle.Create(id, 1);
                    if (car != null)
                    {
                        car.State = 4;
                        car.Placement.pos = _pendingCarAt;
                        CWorld.Add(car);
                        Console.WriteLine($"[VCTerritory] coche '{_pendingCar}' (#{id}) @0x{car.BaseAddress:X}");
                    }
                    _pendingCar = null;
                }
                else if (++_pendingCarTries > 200) { _pendingCar = null; }
            }
            catch (Exception ex) { Console.WriteLine($"[VCTerritory] error coche: {ex.Message}"); _pendingCar = null; }
        }

        // =====================================================================
        //  Overlay (radar + mapa)
        // =====================================================================
        private static void DrawOverlay()
        {
            Territory t = _territory;
            if (!_enabled || t == null) return;
            EnsureK();

            float w = CScreen.Width, h = CScreen.Height;
            if (w < 64f || h < 64f) return;

            CRGBA fill = t.Yours ? _yoursFill : _enemyFill;
            CRGBA edge = t.Yours ? _yoursEdge : _enemyEdge;

            if (Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
                DrawMap(t, w, h, ref fill, ref edge);
            else
                DrawRadar(t, ref fill, ref edge);
        }

        /// <summary>Radar in-game. Usa el transform REAL del juego (rx para x, ry para y) y recorta a esa elipse.</summary>
        private static void DrawRadar(Territory t, ref CRGBA fill, ref CRGBA edge)
        {
            float cx, cy, rx, ry;
            RadarCircle(out cx, out cy, out rx, out ry);
            if (rx < 4f || ry < 4f) return;

            float[] wx = { t.MinX, t.MaxX, t.MaxX, t.MinX };
            float[] wy = { t.MinY, t.MinY, t.MaxY, t.MaxY };

            var scr = new List<CVector2D>(4);
            for (int i = 0; i < 4; i++)
            {
                float sx, sy;
                WorldToScreen(wx[i], wy[i], out sx, out sy);
                scr.Add(new CVector2D(sx, sy));
            }

            // Recorta a la elipse del radar (rx, ry) — así encaja con el contenido del mapa.
            var clip = new List<CVector2D>(32);
            for (int i = 0; i < 32; i++)
            {
                double a = 2.0 * Math.PI * i / 32;
                clip.Add(new CVector2D(cx + (float)Math.Cos(a) * rx, cy + (float)Math.Sin(a) * ry));
            }
            scr = ClipConvex(scr, clip, new CVector2D(cx, cy));
            if (scr.Count < 3) return;

            if (!_dbgRadarLogged)
            {
                _dbgRadarLogged = true;
                CVector2D rsC;
                CRadar.TransformRealWorldPointToRadarSpace(out rsC,
                    new CVector2D((t.MinX + t.MaxX) * 0.5f, (t.MinY + t.MaxY) * 0.5f));
                Console.WriteLine($"[VCTerritory] RADAR: screen={CScreen.Width:0}x{CScreen.Height:0} centro=({cx:0},{cy:0}) " +
                    $"rx={rx:0.0} ry={ry:0.0} origen=({CRadar.RadarOrigin.X:0},{CRadar.RadarOrigin.Y:0}) rango={CRadar.RadarRange:0} " +
                    $"sin/cos=({CRadar.CachedSin:F3},{CRadar.CachedCos:F3}) centroRadar=({rsC.X:F3},{rsC.Y:F3})");
            }
            DrawPolyFill(scr, ref fill);
            DrawPolyBorder(scr, ref edge, 2.0f);

            // Calibracion: cruz en el centro calculado del radar + borde de la elipse.
            DrawCross(cx, cy, 7f, ref _calib);
            for (int i = 0; i < clip.Count; i++)
            {
                CVector2D a = clip[i], b = clip[(i + 1) % clip.Count];
                DrawSeg(a, b, 1.0f, ref _calib);
            }
        }

        private static CRGBA _calib = new CRGBA(0, 255, 0, 180);

        private static void DrawCross(float x, float y, float s, ref CRGBA c)
        {
            CRect h = new CRect(x - s, y - 0.75f, x + s, y + 0.75f);
            CRect v = new CRect(x - 0.75f, y - s, x + 0.75f, y + s);
            CSprite2d.DrawRect(ref h, ref c);
            CSprite2d.DrawRect(ref v, ref c);
        }

        private static void DrawSeg(CVector2D a, CVector2D b, float thick, ref CRGBA c)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.5f) return;
            float nx = -dy / len * thick * 0.5f, ny = dx / len * thick * 0.5f;
            CSprite2d.DrawAnyRect(a.X - nx, a.Y - ny, a.X + nx, a.Y + ny,
                b.X + nx, b.Y + ny, b.X - nx, b.Y - ny, ref c, ref c, ref c, ref c);
        }

        /// <summary>Mapa del menú (north-up): rectángulo alineado con la pantalla.</summary>
        private static void DrawMap(Territory t, float w, float h, ref CRGBA fill, ref CRGBA edge)
        {
            float[] wx = { t.MinX, t.MaxX, t.MaxX, t.MinX };
            float[] wy = { t.MinY, t.MinY, t.MaxY, t.MaxY };

            float rx1 = float.MaxValue, ry1 = float.MaxValue, rx2 = float.MinValue, ry2 = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                float sx, sy;
                WorldToScreen(wx[i], wy[i], out sx, out sy);
                rx1 = Math.Min(rx1, sx); ry1 = Math.Min(ry1, sy);
                rx2 = Math.Max(rx2, sx); ry2 = Math.Max(ry2, sy);
            }

            if (!_dbgMapLogged)
            {
                _dbgMapLogged = true;
                Console.WriteLine($"[VCTerritory] MAPA: zoom={Memory.ReadFloat(FeMenuAddr + OffMapZoom):F2} base=({Memory.ReadFloat(FeMenuAddr + OffMapBaseX):F2},{Memory.ReadFloat(FeMenuAddr + OffMapBaseY):F2}) rect=({rx1:0},{ry1:0})-({rx2:0},{ry2:0})");
            }

            if (rx2 < 0f || ry2 < 0f || rx1 > w || ry1 > h) return;
            rx1 = Math.Max(rx1, 0f); ry1 = Math.Max(ry1, 0f);
            rx2 = Math.Min(rx2, w); ry2 = Math.Min(ry2, h);
            if (rx2 - rx1 < 1f || ry2 - ry1 < 1f) return;

            float thick = 3f;
            CRect rb = new CRect(rx1, ry1, rx2, ry2);
            CSprite2d.DrawRect(ref rb, ref edge);
            CRect rf = new CRect(rx1 + thick, ry1 + thick, rx2 - thick, ry2 - thick);
            if (rf.Right > rf.Left && rf.Bottom > rf.Top)
                CSprite2d.DrawRect(ref rf, ref fill);
        }

        private static void DrawPolyFill(List<CVector2D> poly, ref CRGBA c)
        {
            if (poly.Count == 4)
            {
                CSprite2d.DrawAnyRect(poly[0].X, poly[0].Y, poly[1].X, poly[1].Y,
                    poly[2].X, poly[2].Y, poly[3].X, poly[3].Y, ref c, ref c, ref c, ref c);
                return;
            }
            for (int i = 1; i < poly.Count - 1; i++)
            {
                CSprite2d.DrawAnyRect(poly[0].X, poly[0].Y, poly[i].X, poly[i].Y,
                    poly[i + 1].X, poly[i + 1].Y, poly[i + 1].X, poly[i + 1].Y, ref c, ref c, ref c, ref c);
            }
        }

        private static void DrawPolyBorder(List<CVector2D> poly, ref CRGBA c, float thick)
        {
            float half = thick * 0.5f;
            for (int i = 0; i < poly.Count; i++)
            {
                CVector2D a = poly[i];
                CVector2D b = poly[(i + 1) % poly.Count];
                float dx = b.X - a.X, dy = b.Y - a.Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.5f) continue;
                float nx = -dy / len * half, ny = dx / len * half;
                CSprite2d.DrawAnyRect(a.X - nx, a.Y - ny, a.X + nx, a.Y + ny,
                    b.X + nx, b.Y + ny, b.X - nx, b.Y - ny, ref c, ref c, ref c, ref c);
            }
        }

        // =====================================================================
        //  Transformaciones
        // =====================================================================
        private static void EnsureK()
        {
            if (_kReady) return;
            for (int i = 0; i < KAddr.Length; i++)
                K[i] = Memory.ReadFloat(KAddr[i]);
            _kReady = true;
        }

        private static void RadarToScreen(float inX, float inY, out float outX, out float outY)
        {
            float sw = CScreen.Width, sh = CScreen.Height;
            if (Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
            {
                float zoom = Memory.ReadFloat(FeMenuAddr + OffMapZoom);
                float baseX = Memory.ReadFloat(FeMenuAddr + OffMapBaseX);
                float baseY = Memory.ReadFloat(FeMenuAddr + OffMapBaseY);
                outX = (K[0] * zoom * inX + K[1] * zoom + baseX) * (sw * K[2]);
                outY = (baseY - K[4] * zoom - K[3] * zoom * inY) * (sh * K[5]);
            }
            else
            {
                // El disco del radar es un CIRCULO: la escala vertical (R) vale para los DOS ejes.
                // (La formula de plugin-sdk usa screenWidth para X -> rx != ry -> el cuadrado del
                //  territorio se deforma y se desfasa al girar. Ver VCTerritory/ISSUES.md.)
                float R = K[9] * (sh * K[5]) * K[7];
                outX = inX * R + R + K[8];
                outY = R + sh - K[10] * (sh * K[5]) - inY * R;
            }
        }

        /// <summary>Centro y radios (x/y SEPARADOS) del radar in-game, segun el transform real del juego.</summary>
        private static void RadarCircle(out float cx, out float cy, out float rx, out float ry)
        {
            float x1, y1, x2, y2;
            RadarToScreen(0f, 0f, out cx, out cy);
            RadarToScreen(1f, 0f, out x1, out y1);
            RadarToScreen(0f, 1f, out x2, out y2);
            rx = Math.Abs(x1 - cx);
            ry = Math.Abs(y2 - cy);
        }

        private static void WorldToScreen(float wx, float wy, out float sx, out float sy)
        {
            CVector2D rs;
            CRadar.TransformRealWorldPointToRadarSpace(out rs, new CVector2D(wx, wy));
            RadarToScreen(rs.X, rs.Y, out sx, out sy);
        }

        // =====================================================================
        //  Recorte a la circunferencia (Sutherland-Hodgman contra un 32-gono)
        // =====================================================================
        private static List<CVector2D> ClipToCircle(List<CVector2D> poly, int segments, float radius)
        {
            var circle = new List<CVector2D>(segments);
            for (int i = 0; i < segments; i++)
            {
                double a = 2.0 * Math.PI * i / segments;
                circle.Add(new CVector2D((float)(Math.Cos(a) * radius), (float)(Math.Sin(a) * radius)));
            }
            return ClipConvex(poly, circle, new CVector2D(0f, 0f));
        }

        private static List<CVector2D> ClipConvex(List<CVector2D> poly, List<CVector2D> clip, CVector2D insideRef)
        {
            var output = poly;
            int n = clip.Count;
            for (int i = 0; i < n && output.Count > 0; i++)
            {
                CVector2D a = clip[i];
                CVector2D b = clip[(i + 1) % n];
                float refSide = Cross(a, b, insideRef);
                output = ClipHalfPlane(output, a, b, refSide >= 0f);
            }
            return output;
        }

        private static List<CVector2D> ClipHalfPlane(List<CVector2D> poly, CVector2D a, CVector2D b, bool keepPositive)
        {
            var result = new List<CVector2D>();
            int n = poly.Count;
            if (n == 0) return result;
            for (int i = 0; i < n; i++)
            {
                CVector2D cur = poly[i];
                CVector2D prev = poly[(i + n - 1) % n];
                float cs = Cross(a, b, cur);
                float ps = Cross(a, b, prev);
                bool curIn = keepPositive ? cs >= 0f : cs <= 0f;
                bool prevIn = keepPositive ? ps >= 0f : ps <= 0f;
                if (curIn)
                {
                    if (!prevIn) result.Add(LineIntersect(prev, cur, a, b));
                    result.Add(cur);
                }
                else if (prevIn)
                {
                    result.Add(LineIntersect(prev, cur, a, b));
                }
            }
            return result;
        }

        private static float Cross(CVector2D a, CVector2D b, CVector2D p)
            => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);

        private static CVector2D LineIntersect(CVector2D p1, CVector2D p2, CVector2D a, CVector2D b)
        {
            float d1 = Cross(a, b, p1), d2 = Cross(a, b, p2);
            float denom = d1 - d2;
            float t = Math.Abs(denom) < 1e-6f ? 0f : d1 / denom;
            return new CVector2D(p1.X + (p2.X - p1.X) * t, p1.Y + (p2.Y - p1.Y) * t);
        }

        // =====================================================================
        //  Zonas del juego
        // =====================================================================
        private static string GetZoneName(CVector p)
        {
            float x1, y1, z1, x2, y2, z2;
            string name;
            return TryGetInfoZone(p, out x1, out y1, out z1, out x2, out y2, out z2, out name) ? name : null;
        }

        private static bool TryGetInfoZone(CVector p, out float x1, out float y1, out float z1,
            out float x2, out float y2, out float z2, out string name)
        {
            x1 = y1 = z1 = x2 = y2 = z2 = 0f;
            name = null;

            if (!IsFinite(p.X) || !IsFinite(p.Y) || !IsFinite(p.Z)) return false;
            if (p.X < CWorld.WorldMinX - 400f || p.X > CWorld.WorldMaxX + 400f ||
                p.Y < CWorld.WorldMinY - 400f || p.Y > CWorld.WorldMaxY + 400f) return false;

            // OJO: FindInformationZoneForPosition devuelve un PUNTERO al CZone (no un indice).
            int v;
            try { v = CTheZones.FindInformationZoneForPosition(ref p); }
            catch { return false; }

            if (!_dbgZoneLogged)
            {
                _dbgZoneLogged = true;
                Console.WriteLine($"[VCTerritory] zona: pos=({p.X:0},{p.Y:0}) ret=0x{v:X}");
            }

            int addr;
            if (v > 0x10000 && v <= 0x7FFFFFFF) addr = v;
            else if (v >= 0 && v < 8192) addr = CTheZones.InfoZoneArrayAddress + v * CTheZones.ZoneSize;
            else return false;

            if (!IsReadable(addr, CTheZones.ZoneSize)) return false;

            x1 = Memory.ReadFloat(addr + 0x8);
            y1 = Memory.ReadFloat(addr + 0xC);
            z1 = Memory.ReadFloat(addr + 0x10);
            x2 = Memory.ReadFloat(addr + 0x14);
            y2 = Memory.ReadFloat(addr + 0x18);
            z2 = Memory.ReadFloat(addr + 0x1C);
            name = Sanitize(SafeReadString(addr + 0x0, 8));
            return true;
        }

        // =====================================================================
        //  Lectura segura
        // =====================================================================
        private static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_BASIC_INFORMATION
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualQuery(IntPtr lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, IntPtr dwLength);

        private static int _mbiSize = -1;

        private static bool IsReadable(int addr, int size)
        {
            if (addr <= 0) return false;
            try
            {
                if (_mbiSize < 0) _mbiSize = Marshal.SizeOf(typeof(MEMORY_BASIC_INFORMATION));
                MEMORY_BASIC_INFORMATION mbi;
                if (VirtualQuery((IntPtr)addr, out mbi, (IntPtr)_mbiSize) == IntPtr.Zero) return false;
                if (mbi.State != 0x1000) return false;
                const uint PAGE_GUARD = 0x100, PAGE_NOACCESS = 0x01;
                if ((mbi.Protect & PAGE_GUARD) != 0 || (mbi.Protect & PAGE_NOACCESS) != 0) return false;
                return (long)addr + size <= mbi.BaseAddress.ToInt64() + mbi.RegionSize.ToInt64();
            }
            catch { return false; }
        }

        private static string SafeReadString(int addr, int len)
        {
            if (!IsReadable(addr, len)) return null;
            try { return Memory.ReadString(addr, (uint)len); } catch { return null; }
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= ' ' && c < 127) sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        // =====================================================================
        //  HUD
        // =====================================================================
        private static void Note(string text, int ms)
        {
            _message = text;
            _messageUntilMs = Environment.TickCount + ms;
        }

        private static void OnDraw()
        {
            if (!_enabled) return;
            try
            {
                float w = CScreen.MaximumWidth, h = CScreen.MaximumHeight;
                if (w < 64f || h < 64f) { w = 640f; h = 448f; }
                float s = h / 448f;

                CFont.SetFontStyle((short)eFontStyle.FONT_HEADING);
                CFont.SetPropOn();
                CFont.SetJustifyOff();
                CFont.SetRightJustifyOff();
                CFont.SetCentreOff();
                CFont.SetBackgroundOff();
                CFont.SetDropShadowPosition(1);
                CFont.SetDropColor(ref _colShadow);
                CFont.SetScale(0.32f * s, 0.66f * s);

                Territory t = _territory;
                if (t == null) return;

                string l1 = "[ VCTERRITORY ]  " + t.Name;
                string l2 = t.Yours ? "TERRITORIO PROPIO (cian)" : "TERRITORIO ENEMIGO (morado)";
                string l3 = "F9 overlay   F10 cuadrado   F11 zona real";

                float pad = 8f * s, lineH = 13f * s;
                float contentW = Math.Max(TextWidth(l1), Math.Max(TextWidth(l2), TextWidth(l3)));
                contentW = Math.Max(contentW, 150f * s);
                float panelW = contentW + pad * 2f;
                float panelX = (w - panelW) * 0.5f;
                float panelY = 14f * s;
                float panelH = pad * 2f + lineH * 3f + (t.Capture > 0f ? lineH * 1.3f : 0f);

                float bt = Math.Max(2f, 2f * s);
                CRect outer = new CRect(panelX, panelY, panelX + panelW, panelY + panelH);
                CRect mid = new CRect(panelX + bt, panelY + bt, panelX + panelW - bt, panelY + panelH - bt);
                CRect inner = new CRect(panelX + bt * 2f, panelY + bt * 2f, panelX + panelW - bt * 2f, panelY + panelH - bt * 2f);
                CSprite2d.DrawRect(ref outer, ref _colBorder);
                CSprite2d.DrawRect(ref mid, ref _colPanel);
                CSprite2d.DrawRect(ref inner, ref _colPanel);

                float y = panelY + pad;
                CFont.SetColor(ref _colTitle);
                PrintCentered(l1, y, w); y += lineH;
                CRGBA ownerCol = t.Yours ? _colGood : _colBad;
                CFont.SetColor(ref ownerCol);
                PrintCentered(l2, y, w); y += lineH;
                CFont.SetColor(ref _colText);
                PrintCentered(l3, y, w); y += lineH;

                if (t.Capture > 0f)
                {
                    float barW = panelW - pad * 2f, barX = panelX + pad, barY = y + 2f, barH = Math.Max(5f, 7f * s);
                    CRect bg = new CRect(barX, barY, barX + barW, barY + barH);
                    CRect fg = new CRect(barX, barY, barX + barW * Clamp01(t.Capture), barY + barH);
                    CSprite2d.DrawRect(ref bg, ref _colBarBg);
                    CSprite2d.DrawRect(ref fg, ref _colBarFg);
                    CFont.SetColor(ref _colBarFg);
                    PrintCentered($"CAPTURANDO {(int)(t.Capture * 100f)}%", barY + barH + 1f, w);
                }

                if (_message != null && Environment.TickCount < _messageUntilMs)
                {
                    CFont.SetScale(0.42f * s, 0.9f * s);
                    CFont.SetColor(ref _colTitle);
                    PrintCentered(_message, h * 0.32f, w);
                    CFont.SetScale(0.32f * s, 0.66f * s);
                }
            }
            catch { }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        private static float TextWidth(string text)
        {
            float w = CFont.GetStringWidth(text, true);
            return w > 0f ? w : 0f;
        }

        private static void PrintCentered(string text, float y, float screenW)
        {
            CFont.PrintString((screenW - TextWidth(text)) * 0.5f, y, text);
        }
    }
}
