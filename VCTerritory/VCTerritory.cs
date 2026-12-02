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
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "F9,F10,F11")]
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
        // FrontEndMenuManager (CMenuManager, 0x869630). Es una REFERENCIA (el objeto vive en 0x869630),
        // no un puntero: se lee/usa directamente con `FeMenuAddr + offset`.
        private const int FeMenuAddr         = 0x869630;
        private const int OffDrawRadarOrMap  = 0x35; // m_bDrawRadarOrMap (solo 1 mientras se dibuja el mapa)
        private const int OffCurrentMenuPage = 0xF8; // m_nCurrentMenuPage
        private const int OffMapZoom         = 0x40; // m_fMapZoom
        private const int OffMapBaseX        = 0x44; // m_fMapBaseX
        private const int OffMapBaseY        = 0x48; // m_fMapBaseY
        /// <summary>MENUPAGE_MAP: la página del mapa grande del menú.</summary>
        private const int MenuPageMap = 6;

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

        /// <summary>
        /// Dibuja (true) o no (false) el borde del territorio. Con false, radar y mapa grande
        /// muestran SÓLO el relleno (<see cref="_enemyFill"/> / <see cref="_yoursFill"/>), y ambos
        /// quedan idénticos en color y alpha.
        /// </summary>
        private static bool _drawBorder = false;

        /// <summary>
        /// Grosor del borde del territorio en píxeles. Lo comparten las TRES rutas de dibujo
        /// (radar in-game, mapa por CSprite2d y mapa por D3D8) para que el radar y el mapa no se
        /// vean distintos. Sólo se usa cuando <see cref="_drawBorder"/> es true.
        /// </summary>
        private static float _borderThick = 2.0f;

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
        //  Hooks nativos
        // =====================================================================
        // CRadar::DrawYouAreHereSprite (0x4C2980): el juego dibuja el marcador "estas aqui" del
        // jugador (tanto en el radar in-game como en el MAPA del menu, llamado desde DrawBlips).
        // Recibe las coordenadas de PANTALLA ya transformadas por la MISMA formula que usamos, asi
        // que engancharlo nos da la posicion EXACTA del jugador en el mapa segun el propio juego.
        // Se usa como punto de ANCLAJE para corregir cualquier desfase del overlay.
        private static int YouAreHereAddr = 0x4C2980;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _YouAreHereFn(float x, float y);

        private static _YouAreHereFn _origYouAreHere;
        private static Memory.HookHandle _hYouAreHere;

        // Posicion (pantalla) del jugador en el mapa, calculada por el propio juego este frame.
        private static float _gamePlayerSX, _gamePlayerSY;
        private static bool _hasGamePlayerPos;
        private static bool _dbgYouAreHereLogged;

        private static bool _hooksInstalled;

        private static bool _dbgRadarDetailLogged, _dbgZoneLogged, _dbgPrintMapLogged;
        private static bool _dbgPrintMapRectLogged, _dbgD3DRectLogged;

        // Guard anti-doble-dibujo: PrintMap corre ANTES del EndScene del mismo frame, así que
        // marca esta bandera y EndScene (fallback D3D) la consume y la limpia.
        private static bool _mapDrawnSinceEndScene;

        // Parámetros del espacio radar del MAPA del menú, capturados en OnPrintMap (después del
        // original, cuando CRadar::InitFrontEndMap ya corrió): origin=(0,0), range=1190, sin=0,
        // cos=1 (north-up). NO se leen los globals en vivo al dibujar: fuera de PrintMap ya
        // contienen los del radar in-game (origin=jugador, range=180..350) y el rect sale enorme
        // y desfasado. Se inicializan con los valores de InitFrontEndMap por si el hook aún no
        // ha corrido la primera vez.
        private static float _mapRange = 1190.0f;   // CRadar::InitFrontEndMap (0x4C5B42 = 0x4494C000)
        private static CVector2D _mapOrigin = new CVector2D(0f, 0f);
        private static float _mapSin, _mapCos = 1.0f;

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
            GameEvents.DrawMenuMap += OnDrawMenuMap; // overlay del mapa grande del menú (front-end)

            // Fallback: EndScene dispara siempre (frontend y partida) y permite dibujar el mapa
            // por si el evento del mapa no llegase a dispararse.
            D3D8Overlay.EndScene += OnD3DEndScene;

            // Los hooks nativos se instalan directamente: Memory.HookEx ya es seguro desde cualquier
            // contexto (el SDK los construye y activa en un hilo dedicado, evitando la barrera ACL de
            // EasyHook que hacía que un detour instalado desde dentro de otro hook no interceptase).
            InstallHooks();

            Console.WriteLine("[VCTerritory] F9 = overlay radar/mapa | F10 = cuadrado alrededor | F11 = zona real del juego");
        }

        private void Tick()
        {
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
            if (_hooksInstalled)
                return;
            _hooksInstalled = true;

            // El mapa grande del menú se dibuja desde GameEvents.DrawMenuMap (el SDK ya engancha
            // CMenuManager::PrintMap); aquí sólo queda el marcador "estás aquí", que se usa como
            // ancla del overlay del mapa.
            try
            {
                _hYouAreHere = Memory.HookEx((IntPtr)YouAreHereAddr, new _YouAreHereFn(OnYouAreHere),
                    h => _origYouAreHere = h.GetOriginal<_YouAreHereFn>());
                Console.WriteLine($"[VCTerritory] hook DrawYouAreHereSprite=0x{YouAreHereAddr:X} instalado");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCTerritory] no se pudo enganchar DrawYouAreHereSprite: {ex.Message}");
            }
        }

        /// <summary>
        /// Hook de CRadar::DrawYouAreHereSprite(x,y): el juego nos pasa la posicion en PANTALLA del
        /// jugador (radar o mapa) ya transformada. La guardamos como ancla del overlay del mapa.
        /// </summary>
        private static void OnYouAreHere(float x, float y)
        {
            try
            {
                _origYouAreHere(x, y);

                int page = Memory.ReadByte(FeMenuAddr + OffCurrentMenuPage);
                if (page != MenuPageMap)
                    return;

                _gamePlayerSX = x;
                _gamePlayerSY = y;
                _hasGamePlayerPos = true;

                float fx = 0f, fy = 0f, px = 0f, py = 0f;
                try
                {
                    CPed ped = CPed.FindPlayerPed();
                    if (ped != null && ped.BaseAddress != 0)
                    {
                        CVector p = ped.Placement.pos;
                        px = p.X; py = p.Y;
                        WorldToScreenMap(px, py, out fx, out fy);
                    }
                }
                catch { }

                if (!_dbgYouAreHereLogged)
                {
                    _dbgYouAreHereLogged = true;
                    Console.WriteLine(
                        $"[VCTerritory] AQUI juego=({x:0},{y:0}) formula=({fx:0},{fy:0}) " +
                        $"delta=({x - fx:0},{y - fy:0}) jugador=({px:0},{py:0})");
                }
            }
            catch { }
        }

        /// <summary>
        /// Overlay del mapa grande del menú: se dibuja desde el evento <see cref="GameEvents.DrawMenuMap"/>
        /// (el SDK lo dispara DESPUÉS de <c>CMenuManager::PrintMap</c>, con el mapa ya dibujado y los
        /// render states 2D listos). Captura el espacio radar que dejó <c>CRadar::InitFrontEndMap</c>
        /// (origen (0,0), rango 1190, sin=0, cos=1) para transformar el territorio.
        /// </summary>
        private static void OnDrawMenuMap()
        {
            try
            {
                CaptureMapTransform();

                if (!_dbgPrintMapLogged)
                {
                    _dbgPrintMapLogged = true;
                    Console.WriteLine("[VCTerritory] mapa del menú: dibujando overlay");
                }

                DrawMapOverlay();
                _mapDrawnSinceEndScene = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCTerritory] OnDrawMenuMap error: {ex.Message}");
            }
        }

        private static void OnDrawHud()
        {
            try
            {
                // CHud::Draw solo corre en partida, nunca en el frontend: aquí va el radar.
                DrawOverlay();
            }
            catch { }
        }

        private static int _d3dEndSceneFrame;
        private static int _lastPage = -1;

        private static void OnD3DEndScene(IntPtr device)
        {
            try
            {
                _d3dEndSceneFrame++;

                // Detección fiable del mapa: m_nCurrentMenuPage == MENUPAGE_MAP (6).
                // (m_bDrawRadarOrMap solo está a 1 DURANTE PrintMap, ya resuelto al llegar a EndScene.)
                int page = Memory.ReadByte(FeMenuAddr + OffCurrentMenuPage);

                if (page != _lastPage)
                {
                    _lastPage = page;
                    Console.WriteLine($"[VCTerritory] menu page={page}{(page == MenuPageMap ? " (MAPA)" : "")} device=0x{device.ToInt32():X}");
                }

                // Fallback: si el hook de PrintMap no dibujó el mapa este frame, píntalo por D3D.
                // (PrintMap corre antes que EndScene; su bandera la consumimos y limpiamos aquí.)
                if (page == MenuPageMap && !_mapDrawnSinceEndScene)
                    DrawMapOverlayD3D(device);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCTerritory] OnD3DEndScene error: {ex.Message}");
            }
            finally
            {
                _mapDrawnSinceEndScene = false;
            }
        }

        /// <summary>Dibuja el overlay del mapa usando D3D8Overlay.FillRect (directo al device).</summary>
        private static void DrawMapOverlayD3D(IntPtr device)
        {
            Territory t = _territory;
            if (!_enabled || t == null) return;
            EnsureK();

            float w = CScreen.Width, h = CScreen.Height;
            if (w < 64f || h < 64f) return;

            CRGBA fill = t.Yours ? _yoursFill : _enemyFill;
            CRGBA edge = t.Yours ? _yoursEdge : _enemyEdge;

            float rx1, ry1, rx2, ry2;
            MapScreenRect(t, out rx1, out ry1, out rx2, out ry2);

            if (rx2 < 0f || ry2 < 0f || rx1 > w || ry1 > h) return;
            rx1 = Math.Max(rx1, 0f); ry1 = Math.Max(ry1, 0f);
            rx2 = Math.Min(rx2, w); ry2 = Math.Min(ry2, h);
            if (rx2 - rx1 < 1f || ry2 - ry1 < 1f) return;

            float thick = _drawBorder ? _borderThick : 0f;
            int edgeColor = (edge.a << 24) | (edge.r << 16) | (edge.g << 8) | edge.b;
            int fillColor = (fill.a << 24) | (fill.r << 16) | (fill.g << 8) | fill.b;

            // Borde (4 rectángulos) + relleno interior.
            if (_drawBorder)
            {
                D3D8Overlay.FillRect(rx1, ry1, rx2 - rx1, thick, edgeColor);
                D3D8Overlay.FillRect(rx1, ry2 - thick, rx2 - rx1, thick, edgeColor);
                D3D8Overlay.FillRect(rx1, ry1, thick, ry2 - ry1, edgeColor);
                D3D8Overlay.FillRect(rx2 - thick, ry1, thick, ry2 - ry1, edgeColor);
            }
            if (rx2 - rx1 > thick * 2 && ry2 - ry1 > thick * 2)
                D3D8Overlay.FillRect(rx1 + thick, ry1 + thick, rx2 - rx1 - thick * 2, ry2 - ry1 - thick * 2, fillColor);

            if (!_dbgD3DRectLogged)
            {
                _dbgD3DRectLogged = true;
                LogMapTransform("D3D", rx1, ry1, rx2, ry2);
            }
        }

        /// <summary>
        /// World -> screen para el MAPA del menú. Usa el espacio radar capturado en
        /// <see cref="CaptureMapTransform"/> (origin=(0,0), range=1190, sin=0, cos=1), que es el
        /// que <c>CRadar::InitFrontEndMap</c> prepara y el que usan los blips del mapa vía
        /// <c>CRadar::DrawCoordBlip</c>. NO depende de los globals en vivo (fuera de PrintMap
        /// valen los del radar in-game) ni de <c>m_bDrawRadarOrMap</c> (transitorio).
        /// </summary>
        private static void WorldToScreenMap(float wx, float wy, out float sx, out float sy)
        {
            float x = (wx - _mapOrigin.X) / _mapRange;
            float y = (wy - _mapOrigin.Y) / _mapRange;
            float ix = _mapSin * y + _mapCos * x;
            float iy = _mapCos * y - _mapSin * x;
            RadarToScreenMap(ix, iy, out sx, out sy);
        }

        /// <summary>Rama "map" de CRadar::TransformRadarPointToScreenSpace (VC 1.0 EN).</summary>
        private static void RadarToScreenMap(float inX, float inY, out float outX, out float outY)
        {
            float sh = CScreen.Height;
            float zoom = Memory.ReadFloat(FeMenuAddr + OffMapZoom);
            float baseX = Memory.ReadFloat(FeMenuAddr + OffMapBaseX);
            float baseY = Memory.ReadFloat(FeMenuAddr + OffMapBaseY);
            // OJO: medido en partida (27 niveles de zoom), la X del mapa del menu usa el MISMO
            // factor de escala que la Y: sh*K5 (= 715/448), NO sw*K2 (= 1366/640). El ratio
            // gameX/nuestraX era exactamente (sh*K5)/(sw*K2) = 0.74775 en TODOS los zooms.
            // Con sw*K2 la X salia ~34% mas ancha y desplazada a la derecha.
            float scale = sh * K[5];
            outX = (K[0] * zoom * inX + K[1] * zoom + baseX) * scale;
            outY = (baseY - K[4] * zoom - K[3] * zoom * inY) * scale;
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
            // Solo se llama desde OnDrawHud (radar in-game).
            Territory t = _territory;
            if (!_enabled || t == null) return;
            EnsureK();

            float w = CScreen.Width, h = CScreen.Height;
            if (w < 64f || h < 64f) return;

            CRGBA fill = t.Yours ? _yoursFill : _enemyFill;
            CRGBA edge = t.Yours ? _yoursEdge : _enemyEdge;

            DrawRadar(t, ref fill, ref edge);
        }

        /// <summary>Overlay del mapa grande (menú). Se llama desde OnPrintMap ANTES del original,
        /// donde m_bDrawRadarOrMap == 1 garantizado. No chequea la bandera.</summary>
        private static void DrawMapOverlay()
        {
            Territory t = _territory;
            if (!_enabled || t == null) return;
            EnsureK();

            float w = CScreen.Width, h = CScreen.Height;
            if (w < 64f || h < 64f) return;

            CRGBA fill = t.Yours ? _yoursFill : _enemyFill;
            CRGBA edge = t.Yours ? _yoursEdge : _enemyEdge;

            DrawMap(t, w, h, ref fill, ref edge);
        }

        /// <summary>Radar in-game. Recorta el territorio al circulo del radar y lo dibuja.</summary>
        private static void DrawRadar(Territory t, ref CRGBA fill, ref CRGBA edge)
        {
            float cx, cy, rx, ry;
            RadarCircle(out cx, out cy, out rx, out ry);
            if (rx < 4f || ry < 4f) return;

            if (!_dbgRadarDetailLogged)
            {
                _dbgRadarDetailLogged = true;
                CVector2D rsC;
                CRadar.TransformRealWorldPointToRadarSpace(out rsC,
                    new CVector2D((t.MinX + t.MaxX) * 0.5f, (t.MinY + t.MaxY) * 0.5f));
                Console.WriteLine(
                    $"[VCTerritory] RADAR centro=({cx:0},{cy:0}) r={rx:0.0} " +
                    $"origen=({CRadar.RadarOrigin.X:0},{CRadar.RadarOrigin.Y:0}) " +
                    $"rango={CRadar.RadarRange:0} sin/cos=({CRadar.CachedSin:F3},{CRadar.CachedCos:F3}) " +
                    $"centroTerr=({rsC.X:F3},{rsC.Y:F3})");
            }

            float[] wx = { t.MinX, t.MaxX, t.MaxX, t.MinX };
            float[] wy = { t.MinY, t.MinY, t.MaxY, t.MaxY };

            var scr = new List<CVector2D>(4);
            for (int i = 0; i < 4; i++)
            {
                float sx, sy;
                WorldToScreen(wx[i], wy[i], out sx, out sy);
                scr.Add(new CVector2D(sx, sy));
            }

            // Recorta al circulo del radar (radio r uniforme).
            float r = (rx + ry) * 0.5f; // rx == ry tras el fix; promedio por robustez
            var clip = new List<CVector2D>(32);
            for (int i = 0; i < 32; i++)
            {
                double a = 2.0 * Math.PI * i / 32;
                clip.Add(new CVector2D(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r));
            }
            scr = ClipConvex(scr, clip, new CVector2D(cx, cy));
            if (scr.Count < 3) return;

            DrawPolyFill(scr, ref fill);
            if (_drawBorder)
                DrawPolyBorder(scr, ref edge, _borderThick);
        }

        /// <summary>Mapa del menú (north-up): rectángulo alineado con la pantalla.</summary>
        private static void DrawMap(Territory t, float w, float h, ref CRGBA fill, ref CRGBA edge)
        {
            float rx1, ry1, rx2, ry2;
            MapScreenRect(t, out rx1, out ry1, out rx2, out ry2);

            if (rx2 < 0f || ry2 < 0f || rx1 > w || ry1 > h) return;
            rx1 = Math.Max(rx1, 0f); ry1 = Math.Max(ry1, 0f);
            rx2 = Math.Min(rx2, w); ry2 = Math.Min(ry2, h);
            if (rx2 - rx1 < 1f || ry2 - ry1 < 1f) return;

            float thick = _drawBorder ? _borderThick : 0f;
            if (_drawBorder)
            {
                CRect rb = new CRect(rx1, ry1, rx2, ry2);
                CSprite2d.DrawRect(ref rb, ref edge);
            }
            CRect rf = new CRect(rx1 + thick, ry1 + thick, rx2 - thick, ry2 - thick);
            if (rf.Right > rf.Left && rf.Bottom > rf.Top)
                CSprite2d.DrawRect(ref rf, ref fill);

            if (!_dbgPrintMapRectLogged)
            {
                _dbgPrintMapRectLogged = true;
                LogMapTransform("PrintMap", rx1, ry1, rx2, ry2);
            }
        }

        /// <summary>Guarda el espacio radar que CRadar::InitFrontEndMap deja para el mapa del menú.</summary>
        private static void CaptureMapTransform()
        {
            try
            {
                float range = CRadar.RadarRange;
                if (range > 1f)
                {
                    _mapRange = range;
                    _mapOrigin = CRadar.RadarOrigin;
                    _mapSin = CRadar.CachedSin;
                    _mapCos = CRadar.CachedCos;
                }
            }
            catch { }
        }

        private static void LogMapTransform(string tag, float rx1, float ry1, float rx2, float ry2)
        {
            float zoom = Memory.ReadFloat(FeMenuAddr + OffMapZoom);
            float baseX = Memory.ReadFloat(FeMenuAddr + OffMapBaseX);
            float baseY = Memory.ReadFloat(FeMenuAddr + OffMapBaseY);
            CVector2D origin = CRadar.RadarOrigin;
            float range = CRadar.RadarRange;

            float px = 0f, py = 0f, psx = 0f, psy = 0f;
            try
            {
                CPed ped = CPed.FindPlayerPed();
                if (ped != null && ped.BaseAddress != 0)
                {
                    CVector p = ped.Placement.pos;
                    px = p.X; py = p.Y;
                    WorldToScreenMap(px, py, out psx, out psy);
                }
            }
            catch { }

            Console.WriteLine(
                $"[VCTerritory] MAPA[{tag}] rect=({rx1:0},{ry1:0})-({rx2:0},{ry2:0}) " +
                $"zoom={zoom:F1} base=({baseX:F1},{baseY:F1}) range={range:F1} " +
                $"origin=({origin.X:F1},{origin.Y:F1}) sin/cos=({CRadar.CachedSin:F2},{CRadar.CachedCos:F2}) " +
                $"K0..K5=({K[0]:F4},{K[1]:F4},{K[2]:F5},{K[3]:F4},{K[4]:F4},{K[5]:F6}) " +
                $"player=({px:0},{py:0})->({psx:0},{psy:0}) sw/sh=({CScreen.Width:0},{CScreen.Height:0})");
        }

        /// <summary>Rectángulo en pantalla (clamped a la pantalla) del territorio sobre el mapa del menú.</summary>
        private static void MapScreenRect(Territory t, out float rx1, out float ry1, out float rx2, out float ry2)
        {
            // Correccion de anclaje: el juego dibuja el marcador del jugador en
            // (_gamePlayerSX,_gamePlayerSY) (capturado en OnYouAreHere). Si nuestra formula da otra
            // posicion para el MISMO jugador, aplicamos ese delta a todo el rect: corrige cualquier
            // desfase del layout del mapa (constante por frame) sin tocar la escala.
            float offX = 0f, offY = 0f;
            if (_hasGamePlayerPos)
            {
                try
                {
                    CPed ped = CPed.FindPlayerPed();
                    if (ped != null && ped.BaseAddress != 0)
                    {
                        CVector p = ped.Placement.pos;
                        float fx, fy;
                        WorldToScreenMap(p.X, p.Y, out fx, out fy);
                        offX = _gamePlayerSX - fx;
                        offY = _gamePlayerSY - fy;
                    }
                }
                catch { }
            }

            float[] wx = { t.MinX, t.MaxX, t.MaxX, t.MinX };
            float[] wy = { t.MinY, t.MinY, t.MaxY, t.MaxY };

            rx1 = float.MaxValue; ry1 = float.MaxValue; rx2 = float.MinValue; ry2 = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                float sx, sy;
                WorldToScreenMap(wx[i], wy[i], out sx, out sy);
                sx += offX; sy += offY;
                rx1 = Math.Min(rx1, sx); ry1 = Math.Min(ry1, sy);
                rx2 = Math.Max(rx2, sx); ry2 = Math.Max(ry2, sy);
            }
        }

        /// <summary>
        /// Rellena un poligono convexo. IMPORTANTE: <c>CSprite2d::DrawAnyRect</c> renderiza un
        /// <b>triangle strip</b> de 4 vertices y su 2o triangulo se forma como <c>(v2,v1,v3)</c>:
        /// pasar un quad en orden perimetral produce un "bowtie" (un triangulo invertido) -&gt; una
        /// zona queda transparente y la opuesta con doble alpha. Por eso aqui se dibuja un abanico
        /// explicito desde el centroide, con cada triangulo como quad <c>(a,b,c,c)</c> (4o vertice
        /// repetido) -&gt; exactamente UN triangulo, sin solape ni hueco.
        /// </summary>
        private static void DrawPolyFill(List<CVector2D> poly, ref CRGBA c)
        {
            int n = poly.Count;
            if (n < 3) return;

            float cx = 0f, cy = 0f;
            for (int i = 0; i < n; i++) { cx += poly[i].X; cy += poly[i].Y; }
            cx /= n; cy /= n;

            // Orden perimetral garantizado (por angulo alrededor del centroide).
            var pts = new List<CVector2D>(poly);
            pts.Sort((p, q) =>
                Math.Atan2(p.Y - cy, p.X - cx).CompareTo(Math.Atan2(q.Y - cy, q.X - cx)));

            for (int i = 0; i < n; i++)
            {
                CVector2D a = pts[i];
                CVector2D b = pts[(i + 1) % n];
                CSprite2d.DrawAnyRect(cx, cy, a.X, a.Y, b.X, b.Y, b.X, b.Y, ref c, ref c, ref c, ref c);
            }
        }

        private static void DrawPolyBorder(List<CVector2D> poly, ref CRGBA c, float thick)
        {
            float half = thick * 0.5f;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                CVector2D a = poly[i];
                CVector2D b = poly[(i + 1) % n];
                float dx = b.X - a.X, dy = b.Y - a.Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.5f) continue;
                float nx = -dy / len * half, ny = dx / len * half;
                float x1 = a.X - nx, y1 = a.Y - ny;
                float x2 = a.X + nx, y2 = a.Y + ny;
                float x3 = b.X + nx, y3 = b.Y + ny;
                float x4 = b.X - nx, y4 = b.Y - ny;
                // Quad del borde (a-n, a+n, b+n, b-n) como 2 triangulos exactos (ver DrawPolyFill).
                CSprite2d.DrawAnyRect(x1, y1, x2, y2, x3, y3, x3, y3, ref c, ref c, ref c, ref c);
                CSprite2d.DrawAnyRect(x1, y1, x3, y3, x4, y4, x4, y4, ref c, ref c, ref c, ref c);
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
            bool isMap = Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap);
            if (isMap)
            {
                // Mapa del menú: north-up, transformación lineal simple desde world a radar space
                // El radar space del mapa del menú tiene origen en el centro del mapa, 
                // X+ = este, Y+ = norte (o sur, según convención). 
                // Usamos la misma fórmula que RadarToScreen para mapa pero inversa.
                float zoom = Memory.ReadFloat(FeMenuAddr + OffMapZoom);
                float baseX = Memory.ReadFloat(FeMenuAddr + OffMapBaseX);
                float baseY = Memory.ReadFloat(FeMenuAddr + OffMapBaseY);
                // Radar space coords (aprox): mundo centrado en (0,0) -> radar space (0,0)
                // El juego usa: worldX * zoom + baseX, worldY * zoom + baseY (con signos)
                // Basado en RadarToScreen mapa: outX = (K[0]*zoom*inX + K[1]*zoom + baseX) * (sw*K[2])
                // Para ir de world a radar space (inX, inY), asumimos que radar space = world * escala
                // La escala del radar space a world es 1/zoom aproximadamente.
                // Pero más simple: el radar space del menú usa coordenadas donde 1 unidad = 1 metro mundo * zoom
                float rsX = wx * zoom;
                float rsY = wy * zoom;
                RadarToScreen(rsX, rsY, out sx, out sy);
            }
            else
            {
                // Radar in-game: usa la transformación del juego (rota con cámara)
                CVector2D rs;
                CRadar.TransformRealWorldPointToRadarSpace(out rs, new CVector2D(wx, wy));
                RadarToScreen(rs.X, rs.Y, out sx, out sy);
            }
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
