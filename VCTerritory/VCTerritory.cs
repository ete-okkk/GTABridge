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
    ///   <item><b>Zona morada en el RADAR y en el MAPA</b> (como los territorios de SA): se dibuja el
    ///   polígono real del territorio usando las mismas transformaciones que el juego
    ///   (<see cref="CRadar.TransformRealWorldPointToRadarSpace"/> + la reimplementación de
    ///   <c>CRadar::TransformRadarPointToScreenSpace</c>), enganchando las funciones nativas
    ///   <c>CRadar::DrawRadarMap</c> (0x4C17C0) y <c>CRadar::DrawMap</c> (0x4C5C60) con
    ///   <see cref="Memory.HookEx"/>. Se recorta el polígono (Sutherland-Hodgman) a la ventana del
    ///   radar / pantalla y se rellena con <see cref="CSprite2d.DrawAnyRect"/> (soporta cuadriláteros
    ///   rotados: el radar gira con la cámara, el mapa no).</item>
    ///   <item><b>Borde luminoso en el mundo</b> con <see cref="C3dMarkers.PlaceMarker"/> replantado cada
    ///   frame (los marcadores son one-shot por frame) y con la altura real del suelo
    ///   (<see cref="CWorld.FindGroundZForCoord"/>).</item>
    ///   <item><b>Zonas reales del juego</b>: <see cref="CTheZones.FindInformationZoneForPosition"/> +
    ///   <see cref="CTheZones.GetInfoZoneByIndex"/> para nombrar el territorio y poder usar la geometría
    ///   real de una zona.</item>
    ///   <item><b>Partículas</b> (<see cref="CParticle.AddParticle"/>), <b>cámara</b> (<see cref="CCamera.CamShake"/>),
    ///   <b>dinero</b> (<see cref="CPlayerInfo.Money"/>), <b>spawn de vehículo</b> (<see cref="CVehicle.Create"/> +
    ///   <see cref="CStreaming"/>) y <b>HUD propio</b> con <see cref="CFont"/>/<see cref="CSprite2d"/> dibujado
    ///   cada frame desde el evento <see cref="GameEvents.Draw"/>.</item>
    /// </list>
    ///
    /// <para><b>Teclas</b> (F1-F3 replay, F4/F12/H VCTrainer, F5-F7 VCVehicleSpawner, F8/Insert/Delete VCTest):</para>
    /// <list type="bullet">
    ///   <item><c>F9</c> — mostrar / ocultar el overlay de territorios (radar + mapa)</item>
    ///   <item><c>F10</c> — recolocar el territorio como un cuadrado alrededor del jugador (nombre = zona actual)</item>
    ///   <item><c>F11</c> — usar como territorio la ZONA REAL del juego (CTheZones) en la que está el jugador</item>
    /// </list>
    /// <para>Entra en el territorio morado (enemigo) y quédate dentro: se captura y pasa a ser tuyo (cian).</para>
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
            public bool Yours;      // false = enemigo (morado), true = tuyo (cian)
            public float Capture;   // 0..1 progreso de captura
        }

        private static Territory _territory;
        private static bool _enabled = true;
        private static bool _placedOnce;

        private static bool _wasInside;
        private static int _lastTickMs;

        private static string _message;
        private static int _messageUntilMs;

        private const float TerritoryHalfSize = 90f;   // radio (unidades del mundo) del cuadrado
        private const float CaptureSeconds = 12f;      // segundos dentro para capturar

        // =====================================================================
        //  Constantes nativas
        // =====================================================================
        private const int DrawRadarMapAddr = 0x4C17C0; // CRadar::DrawRadarMap (radar in-game)
        private const int DrawMapAddr      = 0x4C5C60; // CRadar::DrawMap      (mapa del menu)

        // FrontEndMenuManager (CMenuManager, 0x869630)
        private const int FeMenuAddr          = 0x869630;
        private const int OffDrawRadarOrMap   = 0x35; // bool m_bDrawRadarOrMap
        private const int OffMapZoom          = 0x40; // float m_fMapZoom
        private const int OffMapBaseX         = 0x44; // float m_fMapBaseX
        private const int OffMapBaseY         = 0x48; // float m_fMapBaseY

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
        private static CRGBA _enemyFill  = new CRGBA(150, 30, 200, 120);   // morado translucido
        private static CRGBA _enemyEdge  = new CRGBA(210, 120, 255, 235);  // morado brillante
        private static CRGBA _yoursFill  = new CRGBA(20, 190, 210, 110);   // cian translucido
        private static CRGBA _yoursEdge  = new CRGBA(120, 245, 255, 235);  // cian brillante
        private static CRGBA _colTitle   = new CRGBA(235, 130, 255, 255);
        private static CRGBA _colText    = new CRGBA(236, 244, 255, 255);
        private static CRGBA _colShadow  = new CRGBA(0, 0, 0, 220);
        private static CRGBA _colPanel   = new CRGBA(38, 6, 46, 205);
        private static CRGBA _colBorder  = new CRGBA(190, 40, 220, 235);
        private static CRGBA _colBarBg   = new CRGBA(20, 8, 26, 220);
        private static CRGBA _colBarFg   = new CRGBA(210, 60, 240, 245);
        private static CRGBA _colGood    = new CRGBA(90, 245, 200, 255);
        private static CRGBA _colBad     = new CRGBA(255, 90, 120, 255);

        // =====================================================================
        //  Hooks a funciones nativas de dibujo
        // =====================================================================
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclVoid();

        private static _CdeclVoid _origDrawRadarMap;
        private static _CdeclVoid _origDrawMap;
        private static Memory.HookHandle _hDrawRadarMap;
        private static Memory.HookHandle _hDrawMap;
        private static bool _hooksTried;
        private static bool _dbgMapLogged;
        private static bool _dbgRadarLogged;
        private static bool _dbgHudLogged;
        private static bool _zoneDiagLogged;

        // =====================================================================
        //  Spawn diferido de vehiculo (streaming)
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
            GameEvents.Draw += OnDraw;
            GameEvents.DrawHud += OnDrawHud; // overlay ENCIMA del HUD/radar (infra GameEvents, probada)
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

            // No auto-colocar hasta estar REALMENTE en partida: en el menu el ped existe pero la
            // posicion puede ser basura y las busquedas de zona devuelven indices invalidos.
            CPlayerInfo player = CPlayerInfo.Player1;
            if (!_placedOnce && player != null && player.IsPlaying)
            {
                _placedOnce = true;
                // Auto: coloca el territorio DELANTE del jugador (asi no lo captura nada mas
                // aparecer). F10 lo recoloca a tus pies para probar la captura.
                CVector fwd = Memory.ReadVector(ped.Placement.BaseAddress + 0x10);
                float fx = fwd.X, fy = fwd.Y;
                float len = (float)Math.Sqrt(fx * fx + fy * fy);
                if (len > 0.001f) { fx /= len; fy /= len; } else { fx = 0f; fy = 1f; }
                CVector center = new CVector(p.X + fx * 140f, p.Y + fy * 140f, p.Z);
                PlaceSquare(center, true);
            }
            if (!_placedOnce)
                return;

            if (IsKeyJustPressed(Keys.F9))
            {
                _enabled = !_enabled;
                Console.WriteLine($"[VCTerritory] overlay {(_enabled ? "ON" : "OFF")}");
            }
            if (IsKeyJustPressed(Keys.F10))
            {
                PlaceSquare(p, false);
            }
            if (IsKeyJustPressed(Keys.F11))
            {
                PlaceGameZone(p);
            }

            UpdateCapture(p);
            UpdateBorderMarkers(p);
            UpdatePendingCar();
        }

        // =====================================================================
        //  Instalacion de hooks
        // =====================================================================
        private static void InstallHooks()
        {
            try
            {
                _hDrawRadarMap = Memory.HookEx((IntPtr)DrawRadarMapAddr, new _CdeclVoid(OnDrawRadarMap),
                    h => _origDrawRadarMap = h.GetOriginal<_CdeclVoid>());
                _hDrawMap = Memory.HookEx((IntPtr)DrawMapAddr, new _CdeclVoid(OnDrawMap),
                    h => _origDrawMap = h.GetOriginal<_CdeclVoid>());
                Console.WriteLine($"[VCTerritory] hooks instalados: DrawRadarMap=0x{DrawRadarMapAddr:X} DrawMap=0x{DrawMapAddr:X}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCTerritory] no se pudieron instalar los hooks: {ex.Message}");
            }
        }

        private static void OnDrawRadarMap()
        {
            _origDrawRadarMap();
            // Solo superponer cuando realmente toca el radar in-game.
            try
            {
                if (!Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
                    DrawOverlayOnce();
            }
            catch { /* el HUD nunca debe tumbar el frame */ }
        }

        private static void OnDrawMap()
        {
            _origDrawMap();
            try
            {
                if (Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
                    DrawOverlayOnce();
            }
            catch { }
        }

        /// <summary>
        /// Camino PRINCIPAL del overlay: se dibuja desde <see cref="GameEvents.DrawHud"/> (que engancha
        /// <c>CHud::Draw</c> 0x557320 y se lanza DESPUES del HUD) → queda por encima del radar/mapa.
        /// </summary>
        private static void OnDrawHud()
        {
            try
            {
                if (!_dbgHudLogged)
                {
                    _dbgHudLogged = true;
                    Console.WriteLine("[VCTerritory] DrawHud OK (dibujando overlay encima del HUD)");
                }
                DrawOverlayOnce();
            }
            catch { }
        }

        private static int _lastDrawnFrame = -1;

        /// <summary>Dibuja como mucho una vez por frame (lo pueden invocar varios caminos).</summary>
        private static void DrawOverlayOnce()
        {
            int frame;
            try { frame = Memory.ReadInt32(0xA0D898); } // CTimer::FrameCounter
            catch { frame = Environment.TickCount; }
            if (frame == _lastDrawnFrame) return;
            _lastDrawnFrame = frame;
            DrawOverlay();
        }

        // =====================================================================
        //  Colocacion del territorio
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

            // Valida unos limites razonables; si no, cae al cuadrado.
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
            Note($"ZONA: {t.Name}", 2600);
            Console.WriteLine($"[VCTerritory] F11 zona real '{t.Name}' ({w:0}x{h:0})");
        }

        // =====================================================================
        //  Logica de captura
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
                // Entrada al territorio enemigo: aviso + sacudida de camara.
                if (!t.Yours)
                {
                    CCamera.TheCamera.CamShake(1.2f, p.X, p.Y, p.Z);
                    Note($"ENTRANDO EN TERRITORIO ENEMIGO", 2000);
                }
                else
                {
                    Note($"EN TU TERRITORIO", 1500);
                }
                Console.WriteLine($"[VCTerritory] {(t.Yours ? "entras a TU" : "entras a territorio enemigo")} '{t.Name}'");
            }
            _wasInside = inside;

            if (inside && !t.Yours)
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

            // Sacudida de camara + explosion visible en el centro (opcode ADD_EXPLOSION).
            float cx = (t.MinX + t.MaxX) * 0.5f;
            float cy = (t.MinY + t.MaxY) * 0.5f;
            float cz = SafeGroundZ(cx, cy);
            try { CCamera.TheCamera.CamShake(2.0f, p.X, p.Y, p.Z); } catch { }
            try { Scripting.Invoke((short)ScriptCommands.ADD_EXPLOSION, cx, cy, cz + 1f, 0); } catch { }

            // Nube de particulas en el centro.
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

            // Coche de tu banda aparcado en el centro (spawn diferido con streaming).
            _pendingCar = "sentinel";
            _pendingCarTries = 0;
            _pendingCarAt = new CVector(cx, cy, cz + 1.0f);

            // Blip en el centro del territorio (visible en radar/mapa).
            try
            {
                CRadar.SetCoordBlip(eBlipType.BLIP_COORD, new CVector(cx, cy, cz),
                    (uint)eBlipColour.BLIP_COLOUR_CYAN, eBlipDisplay.BLIP_DISPLAY_BOTH);
            }
            catch { }
        }

        // =====================================================================
        //  Borde luminoso con marcadores 3D (recolocados cada frame)
        // =====================================================================
        private static void UpdateBorderMarkers(CVector player)
        {
            Territory t = _territory;
            if (t == null || !_enabled) return;

            float cx = (t.MinX + t.MaxX) * 0.5f;
            float cy = (t.MinY + t.MaxY) * 0.5f;

            // Solo cuando el jugador esta cerca (los marcadores del mundo son caros).
            float dx = player.X - cx, dy = player.Y - cy;
            if (dx * dx + dy * dy > 400f * 400f)
                return;

            byte r = t.Yours ? (byte)90 : (byte)200;
            byte g = 40;
            byte b = t.Yours ? (byte)245 : (byte)255;

            int count = 0;
            const int maxMarkers = 20;

            // Recorre el perimetro y coloca un marcador cada ~20 unidades.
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
                try
                {
                    C3dMarkers.PlaceMarker(0x7E57C0u + (uint)count, (ushort)e3dMarkerType.MARKERTYPE_CYLINDER,
                        ref pos, 1.2f, r, g, b, 200, 0, 0f, 0);
                }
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
        //  Spawn diferido de vehiculo
        // =====================================================================
        private static void UpdatePendingCar()
        {
            if (_pendingCar == null) return;

            try
            {
                int id;
                CBaseModelInfo mi = CModelInfo.GetModelInfo(_pendingCar, out id);
                if (mi == null || !CModelInfo.IsVehicleModel(id))
                {
                    _pendingCar = null;
                    return;
                }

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
                else if (++_pendingCarTries > 200)
                {
                    Console.WriteLine("[VCTerritory] el coche no termino de cargar; se cancela");
                    _pendingCar = null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCTerritory] error al spawnear coche: {ex.Message}");
                _pendingCar = null;
            }
        }

        // =====================================================================
        //  Dibujo del overlay (radar + mapa)
        // =====================================================================
        private static void DrawOverlay()
        {
            Territory t = _territory;
            if (!_enabled || t == null) return;

            EnsureK();

            float w = CScreen.Width, h = CScreen.Height;
            if (w < 64f || h < 64f) return;

            bool mapMode = Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap);

            // Esquinas del territorio en el mundo (min,min)(max,min)(max,max)(min,max)
            float[] wx = { t.MinX, t.MaxX, t.MaxX, t.MinX };
            float[] wy = { t.MinY, t.MinY, t.MaxY, t.MaxY };

            var poly = new List<CVector2D>(4);
            for (int i = 0; i < 4; i++)
            {
                CVector2D rs;
                CRadar.TransformRealWorldPointToRadarSpace(out rs, new CVector2D(wx[i], wy[i]));
                float sx, sy;
                RadarToScreen(rs.X, rs.Y, out sx, out sy);
                poly.Add(new CVector2D(sx, sy));
            }

            // Rect de recorte del radar (marco) — solo se usa en la rama del radar.
            float ax2, ay2, bx3, by3;
            RadarToScreen(-1f, -1f, out ax2, out ay2);
            RadarToScreen(1f, 1f, out bx3, out by3);
            float cminX = Math.Min(ax2, bx3), cmaxX = Math.Max(ax2, bx3);
            float cminY = Math.Min(ay2, by3), cmaxY = Math.Max(ay2, by3);

            CRGBA fill = t.Yours ? _yoursFill : _enemyFill;
            CRGBA edge = t.Yours ? _yoursEdge : _enemyEdge;
            float thick = mapMode ? 3.0f : 2.0f;

            if (mapMode)
            {
                // El mapa del menu es "north-up" (CalculateCachedSinCos 0x4C3D80 pone sin=0/cos=1),
                // asi que el territorio ya sale alineado con la pantalla -> se puede usar el
                // CSprite2d.DrawRect ya probado (mas fiable que el cuadrilatero generico).
                float rx1 = float.MaxValue, ry1 = float.MaxValue, rx2 = float.MinValue, ry2 = float.MinValue;
                for (int i = 0; i < poly.Count; i++)
                {
                    rx1 = Math.Min(rx1, poly[i].X); ry1 = Math.Min(ry1, poly[i].Y);
                    rx2 = Math.Max(rx2, poly[i].X); ry2 = Math.Max(ry2, poly[i].Y);
                }

                if (!_dbgMapLogged)
                {
                    _dbgMapLogged = true;
                    Console.WriteLine($"[VCTerritory] MAP: zoom={Memory.ReadFloat(FeMenuAddr + OffMapZoom):F1} base=({Memory.ReadFloat(FeMenuAddr + OffMapBaseX):F2},{Memory.ReadFloat(FeMenuAddr + OffMapBaseY):F2}) screen={w:0}x{h:0} rect=({rx1:0},{ry1:0})-({rx2:0},{ry2:0})");
                }

                if (rx2 < 0f || ry2 < 0f || rx1 > w || ry1 > h) return;
                rx1 = Math.Max(rx1, 0f); ry1 = Math.Max(ry1, 0f);
                rx2 = Math.Min(rx2, w); ry2 = Math.Min(ry2, h);
                if (rx2 - rx1 < 1f || ry2 - ry1 < 1f) return;

                CRect rb = new CRect(rx1, ry1, rx2, ry2);
                CSprite2d.DrawRect(ref rb, ref edge);
                CRect rf = new CRect(rx1 + thick, ry1 + thick, rx2 - thick, ry2 - thick);
                if (rf.Right > rf.Left && rf.Bottom > rf.Top)
                    CSprite2d.DrawRect(ref rf, ref fill);
                return;
            }

            // --- RADAR in-game (gira con la camara): poligono rotado recortado al marco ---
            if (!_dbgRadarLogged)
            {
                _dbgRadarLogged = true;
                Console.WriteLine($"[VCTerritory] RADAR: screen={w:0}x{h:0} marco=({cminX:0},{cminY:0})-({cmaxX:0},{cmaxY:0}) origen=({CRadar.RadarOrigin.X:0},{CRadar.RadarOrigin.Y:0}) rango={CRadar.RadarRange:0} sin/cos=({CRadar.CachedSin:F3},{CRadar.CachedCos:F3})");
            }

            poly = ClipPoly(poly, cminX, cminY, cmaxX, cmaxY);
            if (poly.Count < 3) return;

            DrawPolyFill(poly, ref fill);
            DrawPolyBorder(poly, ref edge, thick);

            // Marca del centro tipo "bandera" (un pequeno cuadro).
            try
            {
                float mx, my;
                WorldToScreen((t.MinX + t.MaxX) * 0.5f, (t.MinY + t.MaxY) * 0.5f, out mx, out my);
                if (mx > cminX - 20f && mx < cmaxX + 20f && my > cminY - 20f && my < cmaxY + 20f)
                {
                    CRect dot = new CRect(mx - 3f, my - 3f, mx + 3f, my + 3f);
                    CSprite2d.DrawRect(ref dot, ref edge);
                }
            }
            catch { }
        }

        private static void DrawPolyFill(List<CVector2D> poly, ref CRGBA c)        {
            if (poly.Count == 4)
            {
                CSprite2d.DrawAnyRect(
                    poly[0].X, poly[0].Y, poly[1].X, poly[1].Y,
                    poly[2].X, poly[2].Y, poly[3].X, poly[3].Y,
                    ref c, ref c, ref c, ref c);
                return;
            }
            // Abanico de triangulos (poligono convexo).
            for (int i = 1; i < poly.Count - 1; i++)
            {
                CSprite2d.DrawAnyRect(
                    poly[0].X, poly[0].Y, poly[i].X, poly[i].Y, poly[i + 1].X, poly[i + 1].Y, poly[i + 1].X, poly[i + 1].Y,
                    ref c, ref c, ref c, ref c);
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
                float nx = -dy / len * half;
                float ny = dx / len * half;
                CSprite2d.DrawAnyRect(
                    a.X - nx, a.Y - ny,
                    a.X + nx, a.Y + ny,
                    b.X + nx, b.Y + ny,
                    b.X - nx, b.Y - ny,
                    ref c, ref c, ref c, ref c);
            }
        }

        // =====================================================================
        //  Transformaciones del radar (reimplementa CRadar::TransformRadarPointToScreenSpace)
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
            float sw = CScreen.Width;
            float sh = CScreen.Height;

            if (Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
            {
                // Rama MAPA (m_bDrawRadarOrMap != 0). El mapa es "north-up".
                float zoom = Memory.ReadFloat(FeMenuAddr + OffMapZoom);
                float baseX = Memory.ReadFloat(FeMenuAddr + OffMapBaseX);
                float baseY = Memory.ReadFloat(FeMenuAddr + OffMapBaseY);
                outX = (K[0] * zoom * inX + K[1] * zoom + baseX) * (sw * K[2]);
                outY = (baseY - K[4] * zoom - K[3] * zoom * inY) * (sh * K[5]);
            }
            else
            {
                // Rama RADAR in-game (gira con la camara: la rotacion va en TransformRealWorldPointToRadarSpace).
                float w = sw * K[2] * K[6];
                outX = inX * w * K[7] + w * K[7] + K[8];
                outY = K[9] * (sh * K[5]) * K[7] + sh - K[10] * (sh * K[5]) - inY * (K[9] * (sh * K[5])) * K[7];
            }
        }

        private static void WorldToScreen(float wx, float wy, out float sx, out float sy)
        {
            CVector2D rs;
            CRadar.TransformRealWorldPointToRadarSpace(out rs, new CVector2D(wx, wy));
            RadarToScreen(rs.X, rs.Y, out sx, out sy);
        }

        // =====================================================================
        //  Recorte de poligono (Sutherland-Hodgman) contra un rect
        // =====================================================================
        private static List<CVector2D> ClipPoly(List<CVector2D> input, float minX, float minY, float maxX, float maxY)
        {
            List<CVector2D> p = input;
            p = ClipSingle(p, 0, minX, true);
            p = ClipSingle(p, 0, maxX, false);
            p = ClipSingle(p, 1, minY, true);
            p = ClipSingle(p, 1, maxY, false);
            return p;
        }

        private static List<CVector2D> ClipSingle(List<CVector2D> poly, int axis, float value, bool keepGreater)
        {
            var result = new List<CVector2D>();
            int n = poly.Count;
            if (n == 0) return result;

            for (int i = 0; i < n; i++)
            {
                CVector2D cur = poly[i];
                CVector2D prev = poly[(i + n - 1) % n];
                float curV = axis == 0 ? cur.X : cur.Y;
                float prevV = axis == 0 ? prev.X : prev.Y;
                bool curIn = keepGreater ? curV >= value : curV <= value;
                bool prevIn = keepGreater ? prevV >= value : prevV <= value;

                if (curIn)
                {
                    if (!prevIn) result.Add(Intersect(prev, cur, axis, value));
                    result.Add(cur);
                }
                else if (prevIn)
                {
                    result.Add(Intersect(prev, cur, axis, value));
                }
            }
            return result;
        }

        private static CVector2D Intersect(CVector2D a, CVector2D b, int axis, float value)
        {
            float av = axis == 0 ? a.X : a.Y;
            float bv = axis == 0 ? b.X : b.Y;
            float denom = bv - av;
            float t = Math.Abs(denom) < 1e-6f ? 0f : (value - av) / denom;
            return new CVector2D(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        // =====================================================================
        //  Zonas del juego (nombre + geometria)
        // =====================================================================
        private static string GetZoneName(CVector p)
        {
            float x1, y1, z1, x2, y2, z2;
            string name;
            if (!TryGetInfoZone(p, out x1, out y1, out z1, out x2, out y2, out z2, out name))
                return null;
            return name;
        }

        /// <summary>
        /// Devuelve limites y nombre de la info-zone del juego que contiene <paramref name="p"/>.
        /// TODO va validado (indice + rango + VirtualQuery): una AV nativa NO la captura try/catch
        /// (regla dura 13), asi que hay que comprobar la direccion ANTES de leer.
        /// Array de info-zones = 0x862508, stride 0x38 (verificado contra el binario).
        /// </summary>
        private static bool TryGetInfoZone(CVector p, out float x1, out float y1, out float z1,
            out float x2, out float y2, out float z2, out string name)
        {
            x1 = y1 = z1 = x2 = y2 = z2 = 0f;
            name = null;

            if (!IsFinite(p.X) || !IsFinite(p.Y) || !IsFinite(p.Z))
                return false;
            if (p.X < CWorld.WorldMinX - 400f || p.X > CWorld.WorldMaxX + 400f ||
                p.Y < CWorld.WorldMinY - 400f || p.Y > CWorld.WorldMaxY + 400f)
                return false;

            // OJO: FindInformationZoneForPosition devuelve un PUNTERO al CZone (no un indice):
            // p.ej. 0x862658 = 0x862508 + 6*0x38 = &InfoZoneArray[6]. Se soportan las dos
            // interpretaciones y se valida la direccion ANTES de leer (una AV nativa no se captura).
            int v;
            try { v = CTheZones.FindInformationZoneForPosition(ref p); }
            catch { return false; }

            if (!_zoneDiagLogged)
            {
                _zoneDiagLogged = true;
                Console.WriteLine($"[VCTerritory] zona: pos=({p.X:0},{p.Y:0}) ret=0x{v:X} ({v})");
            }

            int addr;
            if (v > 0x10000 && v <= 0x7FFFFFFF)
                addr = v;                                                       // puntero al CZone
            else if (v >= 0 && v < 8192)
                addr = CTheZones.InfoZoneArrayAddress + v * CTheZones.ZoneSize;  // indice
            else
                return false;

            if (!IsReadable(addr, CTheZones.ZoneSize))
                return false;

            x1 = Memory.ReadFloat(addr + 0x8);
            y1 = Memory.ReadFloat(addr + 0xC);
            z1 = Memory.ReadFloat(addr + 0x10);
            x2 = Memory.ReadFloat(addr + 0x14);
            y2 = Memory.ReadFloat(addr + 0x18);
            z2 = Memory.ReadFloat(addr + 0x1C);
            name = Sanitize(SafeReadString(addr + 0x0, 8));
            return true;
        }

        // ---------------------------------------------------------------------
        //  Lectura segura de memoria (guarda contra punteros invalidos)
        // ---------------------------------------------------------------------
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

        /// <summary>¿Es seguro leer <paramref name="size"/> bytes a partir de <paramref name="addr"/>?</summary>
        private static bool IsReadable(int addr, int size)
        {
            if (addr <= 0) return false;
            try
            {
                if (_mbiSize < 0)
                    _mbiSize = Marshal.SizeOf(typeof(MEMORY_BASIC_INFORMATION));

                MEMORY_BASIC_INFORMATION mbi;
                if (VirtualQuery((IntPtr)addr, out mbi, (IntPtr)_mbiSize) == IntPtr.Zero)
                    return false;
                if (mbi.State != 0x1000) // MEM_COMMIT
                    return false;
                const uint PAGE_GUARD = 0x100;
                const uint PAGE_NOACCESS = 0x01;
                if ((mbi.Protect & PAGE_GUARD) != 0 || (mbi.Protect & PAGE_NOACCESS) != 0)
                    return false;

                long end = (long)addr + size;
                long regionEnd = mbi.BaseAddress.ToInt64() + mbi.RegionSize.ToInt64();
                return end <= regionEnd;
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
        //  HUD (evento Draw)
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
                float w = CScreen.MaximumWidth;
                float h = CScreen.MaximumHeight;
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

                float pad = 8f * s;
                float lineH = 13f * s;
                float contentW = Math.Max(TextWidth(l1), Math.Max(TextWidth(l2), TextWidth(l3)));
                contentW = Math.Max(contentW, 150f * s);
                float panelW = contentW + pad * 2f;
                float panelX = (w - panelW) * 0.5f;
                float panelY = 14f * s;
                float panelH = pad * 2f + lineH * 3f + (t.Capture > 0f ? lineH * 1.3f : 0f);

                CRect outer = new CRect(panelX, panelY, panelX + panelW, panelY + panelH);
                float bt = Math.Max(2f, 2f * s);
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
                    float barW = panelW - pad * 2f;
                    float barX = panelX + pad;
                    float barY = y + 2f;
                    float barH = Math.Max(5f, 7f * s);
                    CRect bg = new CRect(barX, barY, barX + barW, barY + barH);
                    CRect fg = new CRect(barX, barY, barX + barW * Clamp01(t.Capture), barY + barH);
                    CSprite2d.DrawRect(ref bg, ref _colBarBg);
                    CSprite2d.DrawRect(ref fg, ref _colBarFg);
                    CFont.SetColor(ref _colBarFg);
                    string pct = $"CAPTURANDO {(int)(t.Capture * 100f)}%";
                    PrintCentered(pct, barY + barH + 1f, w);
                }

                // Mensaje transitorio centrado en pantalla.
                if (_message != null && Environment.TickCount < _messageUntilMs)
                {
                    CFont.SetScale(0.42f * s, 0.9f * s);
                    CFont.SetColor(ref _colTitle);
                    float my = h * 0.32f;
                    PrintCentered(_message, my, w);
                    CFont.SetScale(0.32f * s, 0.66f * s);
                }
            }
            catch { }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        private static float TextWidth(string text)
        {
            float w = CFont.GetStringWidth(text, true); // OJO: TRUE mide la linea completa
            return w > 0f ? w : 0f;
        }

        private static void PrintCentered(string text, float y, float screenW)
        {
            float x = (screenW - TextWidth(text)) * 0.5f;
            CFont.PrintString(x, y, text);
        }
    }
}
