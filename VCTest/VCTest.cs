using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace VCTest
{
    /// <summary>
    /// Harness de validacion en partida del SDK.
    /// <para>
    /// <b>Teclas</b>: <c>F2</c> = releer <c>VCTest.json</c> (<see cref="Settings.Reload{T}(T)"/>).
    /// <c>F3</c> = activar/desactivar <c>VCTrainer</c> y <c>VCGameDemo</c> en caliente
    /// (<see cref="GameEvents.SetPluginEnabled"/>): deben parar su HUD/teclas y el tick del segundo.
    /// <c>F1</c> = probar <see cref="Diagnostics.Once"/> (el mismo aviso cinco veces).
    /// <c>F8</c> = ejecutar los tests del bloque actual (Bloque 18, particulas/render).
    /// <c>Insert</c> = alternar el dibujado del overlay D3D8; <c>Delete</c> = estado del overlay.
    /// </para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "F1,F2,F3,F8,Insert,Delete")]
    public class VCTest : VCPlugin
    {
        /// <summary>Ajustes de ejemplo para probar la recarga en caliente (VCTest.json).</summary>
        public sealed class Config
        {
            public string Message = "hola desde VCTest.json";
            public float Scale = 1.0f;
        }

        private readonly Config _config;

        private bool _overlayDraw;
        private bool _modsEnabled = true;
        private int _endSceneCount;
        private int _presentCount;
        private bool _overlayReported;

        public VCTest(string[] cmdLine)
        {
            AllocConsole();
            _config = Settings.Get<Config>();
            Diagnostics.Info($"[settings] VCTest.json: message=\"{_config.Message}\" scale={_config.Scale:F2}  (F2 = releer)");
            GameTicking += GameTick;

            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;
            D3D8Overlay.PreReset += OnPreReset;
            D3D8Overlay.PostReset += OnPostReset;
        }

        void GameTick()
        {
            if (IsKeyJustPressed(Keys.F2))
            {
                bool ok = Settings.Reload(_config);
                Diagnostics.Info($"[settings] Reload -> {ok}; message=\"{_config.Message}\" scale={_config.Scale:F2}");
            }

            if (IsKeyJustPressed(Keys.F3))
            {
                _modsEnabled = !_modsEnabled;
                // VCTrainer se apaga por sus suscriptores de eventos; VCGameDemo por el
                // despacho de IPlugin (antes seguia tickeando aunque estuviera "apagado").
                GameEvents.SetPluginEnabled("VCTrainer", _modsEnabled);
                GameEvents.SetPluginEnabled("VCGameDemo", _modsEnabled);
                Diagnostics.Info($"[convivencia] VCTrainer/VCGameDemo enabled={_modsEnabled} (F3 alterna; deben parar las teclas del trainer y la pasta de F6)");
            }

            if (IsKeyJustPressed(Keys.F1))
            {
                for (int i = 0; i < 5; i++)
                    Diagnostics.Once("vctest-once-demo", LogLevel.Warn,
                        "Once demo: este aviso se escribe una sola vez y las repeticiones se cuentan");
                Diagnostics.Info($"[once] count={Diagnostics.OnceCount("vctest-once-demo")} (F1 otra vez tras el reset)");
                Diagnostics.ResetOnce("vctest-once-demo");
            }

            if (IsKeyJustPressed(Keys.F8))
            {
                RunCurrentTests();
            }

            if (IsKeyJustPressed(Keys.Insert))
            {
                _overlayDraw = !_overlayDraw;
                Diagnostics.Info($"[D3D8] dibujo de overlay = {_overlayDraw}  (installed={D3D8Overlay.Installed}, device=0x{D3D8Overlay.Device.ToInt32():X})");
            }
            if (IsKeyJustPressed(Keys.Delete))
            {
                TestD3DOverlay();
            }
        }

        // =====================================================================
        //  Bloque 18 - Particulas + render restante
        //  (CParticle, tParticleType/tParticleSystemData, cParticleSystemMgr, CDraw,
        //   CShadowCamera, CCutsceneShadow, CBrightLights, CPager, NodeName, common)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 18 (particulas/render) TESTS =====");

            // ---- Tamanos ----
            try
            {
                Console.WriteLine($"sizes: CParticle=0x{CParticle._Size:X} tParticleSystemData=0x{tParticleSystemData._Size:X} cParticleSystemMgr=0x{cParticleSystemMgr._Size:X} " +
                    $"CDraw(n/a) CShadowCamera=0x{CShadowCamera._Size:X} CCutsceneShadow=0x{CCutsceneShadow._Size:X} CBrightLight=0x{CBrightLight._Size:X} " +
                    $"RwSphere=0x{RwSphere._Size:X} tCamPathSplines=0x{tCamPathSplines._Size:X} tQueuedMode=0x{tQueuedMode._Size:X} RwObjectNameIdAssocation=0x{RwObjectNameIdAssocation._Size:X}");
                Console.WriteLine("  esperado: 0x58/0x94/0x2FFC/-/0x8/0x58/0x38/0x10/0x4/0xC/0xC");
                Console.WriteLine($"marshalled: RwSphere=0x{Marshal.SizeOf(typeof(RwSphere)):X} tQueuedMode=0x{Marshal.SizeOf(typeof(tQueuedMode)):X} RwObjectNameIdAssocation=0x{Marshal.SizeOf(typeof(RwObjectNameIdAssocation)):X}");
                Console.WriteLine($"tParticleType: PARTICLE_SPARK={(uint)tParticleType.PARTICLE_SPARK} PARTICLE_FLAME={(uint)tParticleType.PARTICLE_FLAME} PARTICLE_HEATHAZE_IN_DIST={(uint)tParticleType.PARTICLE_HEATHAZE_IN_DIST}");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- cParticleSystemMgr (global mod_ParticleSystemManager @ 0x975428) ----
            try
            {
                var mgr = cParticleSystemMgr.Instance;
                Console.WriteLine($"mod_ParticleSystemManager@0x{cParticleSystemMgr.InstanceAddress:X} numSystems={cParticleSystemMgr.NumSystems}");
                for (int i = 0; i < 5; i++)
                {
                    var sys = mgr.GetSystem(i);
                    Console.WriteLine($"  system[{i}]: id={sys.Id} name=\"{sys.Name}\" createRange={sys.ParticleCreateRange:F2} lifeSpan={sys.DefaultLifeSpan} flags=0x{(uint)sys.Flags:X} rgba=({sys.Red},{sys.Green},{sys.Blue},{sys.Alpha})");
                }
            }
            catch (Exception ex) { Console.WriteLine($"cParticleSystemMgr error: {ex.Message}"); }

            // ---- CParticle (global gParticles[750] @ 0x76E4EC) ----
            try
            {
                Console.WriteLine($"CParticle: gParticles@0x{CParticle.ParticlesAddress:X} randTable@0x{CParticle.RandTableAddress:X} pUnusedListHead@0x{CParticle.UnusedListHeadAddress:X}");
                var p0 = CParticle.GetParticle(0);
                Console.WriteLine($"  gParticles[0]: pos@0x0=({p0.Position.X:F1},{p0.Position.Y:F1},{p0.Position.Z:F1}) timeDestroy@0x18={p0.TimeWhenWillBeDestroyed} size@0x3C={p0.Size:F3} next@0x54=0x{p0.Next.ToInt32():X}");
                Console.WriteLine($"  numWaterDropOnScreen@0x{CParticle.NumWaterDropOnScreenAddress:X}={CParticle.NumWaterDropOnScreen}");
            }
            catch (Exception ex) { Console.WriteLine($"CParticle error: {ex.Message}"); }

            // ---- CParticle::AddParticle (ruta end-to-end) ----
            try
            {
                CPlayerPed ped = CWorld.Player.Ped;
                CVector pos = ped != null ? ped.Placement.pos : new CVector(0, 0, 0);
                pos.Z += 1.0f;
                CVector dir = new CVector(0, 0, 0.1f);
                var np = CParticle.AddParticle(tParticleType.PARTICLE_SPARK, ref pos, ref dir, ped, 1.0f, 0, 0, 0, 500);
                Console.WriteLine($"CParticle.AddParticle(SPARK) @ ({pos.X:F1},{pos.Y:F1},{pos.Z:F1}) -> 0x{(np != null ? np.BaseAddress : 0):X} {(np != null ? "(OK)" : "(null)")}");
            }
            catch (Exception ex) { Console.WriteLine($"AddParticle error: {ex.Message}"); }

            // ---- CDraw ----
            try
            {
                Console.WriteLine($"CDraw: FOV@0x{CDraw.FOVAddress:X}={CDraw.FOV:F2} aspectRatio@0x{CDraw.AspectRatioAddress:X}={CDraw.AspectRatio:F4} " +
                    $"nearClip@0x{CDraw.NearClipZAddress:X}={CDraw.NearClipZ:F3} farClip@0x{CDraw.FarClipZAddress:X}={CDraw.FarClipZ:F1} lodDist@0x{CDraw.LODDistanceAddress:X}={CDraw.LODDistance:F1}");
                Console.WriteLine($"  fade rgba=({CDraw.FadeRed},{CDraw.FadeGreen},{CDraw.FadeBlue}) value={CDraw.FadeValue}");
            }
            catch (Exception ex) { Console.WriteLine($"CDraw error: {ex.Message}"); }

            // ---- CBrightLights (global @ 0x818848 / 0x97F2BC) ----
            try
            {
                Console.WriteLine($"CBrightLights: aBrightLights@0x{CBrightLights.BrightLightsAddress:X} NumBrightLights@0x{CBrightLights.NumBrightLightsAddress:X}={CBrightLights.NumBrightLights} max={CBrightLights.MaxNumBrightLights}");
            }
            catch (Exception ex) { Console.WriteLine($"CBrightLights error: {ex.Message}"); }

            // ---- CShadowCamera / CCutsceneShadow (layout) ----
            try
            {
                int m = Memory.AllocateZeroed(CCutsceneShadow._Size).ToInt32();
                CCutsceneShadow.Construct((IntPtr)m);
                var cs = new CCutsceneShadow(m);
                cs.Resample = true; cs.BlurPasses = 3; cs.Gradient = true; cs.RwObjectType = 2;
                cs.BoundingSphere = new RwSphere { Center = new CVector(1, 2, 3), Radius = 4.5f };
                Console.WriteLine($"CCutsceneShadow scratch: resample@0x8={Memory.ReadByte(m + 0x8)} blurPasses@0x14={Memory.ReadInt32(m + 0x14)} gradient@0x20={Memory.ReadByte(m + 0x20)} " +
                    $"rwType@0x30={Memory.ReadInt32(m + 0x30)} boundSphere.center@0x38=({Memory.ReadVector(m + 0x38).X},{Memory.ReadVector(m + 0x38).Y},{Memory.ReadVector(m + 0x38).Z}) radius@0x44={Memory.ReadFloat(m + 0x44)}");
                Console.WriteLine($"  shadowCam.m_pCamera@0x0=0x{Memory.ReadInt32(m + 0x0):X} resampleCam@0xC=0x{Memory.ReadInt32(m + 0xC):X} gradientCam@0x24=0x{Memory.ReadInt32(m + 0x24):X}");
            }
            catch (Exception ex) { Console.WriteLine($"CCutsceneShadow error: {ex.Message}"); }

            // ---- NodeName (global gPluginOffset @ 0x77F470) ----
            try
            {
                Console.WriteLine($"NodeName: gPluginOffset@0x{NodeName.PluginOffsetAddress:X}={NodeName.PluginOffset}");
            }
            catch (Exception ex) { Console.WriteLine($"NodeName error: {ex.Message}"); }

            // ---- common (buscadores del jugador) ----
            try
            {
                Console.WriteLine($"common: FindPlayerHeading={Common.FindPlayerHeading():F3}");
                var coors = Common.FindPlayerCoors();
                Console.WriteLine($"  FindPlayerCoors=({coors.X:F1},{coors.Y:F1},{coors.Z:F1})");
                Console.WriteLine($"  FindPlayerPed=0x{(Common.FindPlayerPed() != null ? Common.FindPlayerPed().BaseAddress : 0):X} " +
                    $"FindPlayerEntity=0x{(Common.FindPlayerEntity() != null ? Common.FindPlayerEntity().BaseAddress : 0):X} " +
                    $"FindPlayerVehicle=0x{(Common.FindPlayerVehicle() != null ? Common.FindPlayerVehicle().BaseAddress : 0):X} " +
                    $"FindPlayerTrain=0x{(Common.FindPlayerTrain() != null ? Common.FindPlayerTrain().BaseAddress : 0):X}");
            }
            catch (Exception ex) { Console.WriteLine($"common error: {ex.Message}"); }

            Console.WriteLine("CParticle.Render/Update, CBrightLights.Render, CPager.*: NO se invocan (requieren contexto de render / mutan estado).");
            Console.WriteLine("===== FIN TESTS =====");
        }

        // ===== D3D8 overlay =====
        void OnEndScene(IntPtr device)
        {
            _endSceneCount++;
            if (!_overlayDraw)
                return;

            try { DrawOverlayQuad(); }
            catch (Exception ex) { Console.WriteLine($"[D3D8] draw error: {ex.Message}"); }

            if (!_overlayReported)
            {
                _overlayReported = true;
                Console.WriteLine($"[D3D8] EndScene OK (device=0x{device.ToInt32():X}): quad magenta dibujado arriba-izquierda");
            }
        }

        void OnPresent(IntPtr device) { _presentCount++; }
        void OnPreReset(IntPtr device) { Console.WriteLine($"[D3D8] PreReset  device=0x{device.ToInt32():X}"); }
        void OnPostReset(IntPtr device) { Console.WriteLine($"[D3D8] PostReset device=0x{device.ToInt32():X}"); }

        void DrawOverlayQuad()
        {
            D3D8Overlay.FillRect(20f, 20f, 200f, 70f, unchecked((int)0xA0FF00FF));
        }

        void TestD3DOverlay()
        {
            Console.WriteLine("===== D3D8 OVERLAY TESTS =====");
            IntPtr dev = D3D8Overlay.GetDevice();
            Console.WriteLine($"installed={D3D8Overlay.Installed} device=0x{dev.ToInt32():X}");
            if (dev != IntPtr.Zero)
            {
                int vt = Memory.ReadInt32(dev.ToInt32());
                Console.WriteLine($"  vtable=0x{vt:X}");
                Console.WriteLine($"  vtbl[14 Reset]=0x{Memory.ReadInt32(vt + 14 * 4):X}  vtbl[15 Present]=0x{Memory.ReadInt32(vt + 15 * 4):X}  vtbl[35 EndScene]=0x{Memory.ReadInt32(vt + 35 * 4):X}");
            }
            Console.WriteLine($"  EndScene calls={_endSceneCount}  Present calls={_presentCount}  (dibujo={_overlayDraw})");
            Console.WriteLine(D3D8Overlay.Describe());
            Console.WriteLine("===== FIN TESTS =====");
        }
    }
}
