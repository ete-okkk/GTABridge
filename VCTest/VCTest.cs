using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace VCTest
{
    /// <summary>
    /// Harness de validacion en partida del SDK.
    /// <para>
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 8, vehiculos).
    /// <c>Insert</c> = alternar el dibujado del overlay D3D8; <c>Delete</c> = estado del overlay.
    /// </para>
    /// <para>
    /// Los tests de bloques anteriores ya fueron validados en partida y se han retirado para no
    /// consumir teclas: al cerrar un bloque nuevo, sustituir <see cref="RunCurrentTests"/> por el
    /// del bloque siguiente.
    /// </para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0")]
    public class VCTest : VCPlugin
    {
        // D3D8 overlay test state.
        private bool _overlayDraw;
        private int _endSceneCount;
        private int _presentCount;
        private bool _overlayReported;

        public VCTest(string[] cmdLine)
        {
            AllocConsole();
            GameTicking += GameTick;

            // D3D8 overlay: dibuja un cuadro sobre la escena terminada mientras _overlayDraw este ON.
            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;
            D3D8Overlay.PreReset += OnPreReset;
            D3D8Overlay.PostReset += OnPostReset;
        }

        void GameTick()
        {
            // ===== Bloque actual: F8 lo ejecuta todo =====
            if (IsKeyJustPressed(Keys.F8))
            {
                RunCurrentTests();
            }

            // ===== D3D8 overlay: Insert = toggle dibujo, Delete = estado =====
            if (IsKeyJustPressed(Keys.Insert))
            {
                _overlayDraw = !_overlayDraw;
                Console.WriteLine($"[D3D8] dibujo de overlay = {_overlayDraw}  (installed={D3D8Overlay.Installed}, device=0x{D3D8Overlay.Device.ToInt32():X})");
            }
            if (IsKeyJustPressed(Keys.Delete))
            {
                TestD3DOverlay();
            }
        }

        // =====================================================================
        //  Bloque 8 - Vehiculos (CAutoPilot, CCarGenerator, cTransmission, CCarAI, ...)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 8 (vehiculos) TESTS =====");

            // ---- Tamanos / layout ----
            try
            {
                Console.WriteLine($"sizes: CAutoPilot=0x{Marshal.SizeOf(typeof(CAutoPilot)):X} CWheel=0x{Marshal.SizeOf(typeof(CWheel)):X} CDoor=0x{Marshal.SizeOf(typeof(CDoor)):X} tTransmissionGear=0x{Marshal.SizeOf(typeof(tTransmissionGear)):X}");
                Console.WriteLine($"sizes: cTransmission=0x{cTransmission._Size:X} CCarGenerator=0x{CCarGenerator._Size:X}  (esperado: 0x74 / 0x28 / 0x24 / 0xC / 0x60 / 0x2C)");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- cTransmission: ctor + InitGearRatios + calculo de marcha (sobre memoria propia) ----
            try
            {
                IntPtr tmem = Memory.AllocateZeroed(cTransmission._Size);
                var tr = new cTransmission(tmem);
                tr.Construct();
                tr.InitGearRatios();
                Console.WriteLine($"cTransmission @0x{tmem.ToInt32():X}: nGears={tr.NumberOfGears} driveType={tr.DriveType} engineType={tr.EngineType} maxSpeed={tr.MaxSpeed:F2} maxGearVel={tr.MaxGearVelocity:F2} engineAccel={tr.EngineAcceleration:F3}");
                var g0 = tr.GetGear(0);
                var g5 = tr.GetGear(5);
                Console.WriteLine($"  gear[0]: maxVel={g0.m_fMaxVelocity:F2} up={g0.m_fChangeUpVelocity:F2} down={g0.m_fChangeDownVelocity:F2}");
                Console.WriteLine($"  gear[5]: maxVel={g5.m_fMaxVelocity:F2} up={g5.m_fChangeUpVelocity:F2}");

                byte gear = 0;
                tr.CalculateGearForSimpleCar(20.0f, ref gear);
                Console.WriteLine($"  CalculateGearForSimpleCar(20) -> gear={gear}");

                float gas = 1.0f, a2 = 0f, a3 = 0f;
                byte cg = gear;
                float acc = tr.CalculateDriveAcceleration(ref gas, ref cg, ref a2, ref a3, false);
                Console.WriteLine($"  CalculateDriveAcceleration(gas=1) -> {acc:F3} gear={cg} arg2={a2:F3}");
            }
            catch (Exception ex) { Console.WriteLine($"cTransmission error: {ex.Message}"); }

            // ---- CCarGenerator: array global real (aCarGenerators @ 0xA0DC94) ----
            try
            {
                int n = CCarGenerator.NumCarGenerators;
                Console.WriteLine($"CCarGenerator: array@0x{CCarGenerator.CarGeneratorsAddress:X} count={n}");
                int show = Math.Min(n, 3);
                for (int i = 0; i < show; i++)
                {
                    var gen = CCarGenerator.GetCarGenerator(i);
                    Console.WriteLine($"  gen[{i}]: model={gen.ModelId} pos=({gen.Position.X:F1},{gen.Position.Y:F1},{gen.Position.Z:F1}) angle={gen.Angle:F1} enabled={gen.Enabled} inRange={gen.CheckIfWithinRangeOfAnyPlayers()}");
                }
            }
            catch (Exception ex) { Console.WriteLine($"CCarGenerator error: {ex.Message}"); }

            // ---- CCarGenerator: Setup / SwitchOn / SwitchOff (buffer propio, sin tocar el juego) ----
            try
            {
                IntPtr cmem = Memory.AllocateZeroed(CCarGenerator._Size);
                var gen = new CCarGenerator(cmem);
                uint idx = gen.Setup(100, 200, 10, 90f, 130, 1, 2, 0, 0, 0, 100, 600);
                gen.SwitchOn();
                Console.WriteLine($"CCarGenerator.Setup -> ret={idx} model={gen.ModelId} pos=({gen.Position.X:F0},{gen.Position.Y:F0},{gen.Position.Z:F0}) angle={gen.Angle:F0} prim={gen.PrimaryColor} sec={gen.SecondaryColor} minDelay={gen.MinDelay} maxDelay={gen.MaxDelay} enabled={gen.Enabled}");
                gen.SwitchOff();
                Console.WriteLine($"  SwitchOff -> enabled={gen.Enabled}");
            }
            catch (Exception ex) { Console.WriteLine($"CCarGenerator scratch error: {ex.Message}"); }

            // ---- CAutoPilot / CWheel / CDoor: round-trip por memoria (sin nativos) ----
            try
            {
                var ap = new CAutoPilot();
                ap.m_nCarMission = eCarMission.MISSION_GOTOCOORDS;
                ap.m_nDrivingStyle = eCarDrivingStyle.DRIVINGSTYLE_AVOID_CARS;
                ap.m_nAnimationId = eCarTempAction.TEMPACT_GOFORWARD;
                ap.m_vecDestinationCoors = new CVector(1, 2, 3);
                ap.m_nPathFindNodesCount = 4;
                ap.m_aPathFindNodesInfo0 = new CNodeAddress(2, 7);

                IntPtr amem = Memory.AllocateZeroed(CAutoPilot._Size);
                Memory.WriteStruct(amem.ToInt32(), ap);
                var ap2 = Memory.ReadStruct<CAutoPilot>(amem.ToInt32());
                Console.WriteLine($"CAutoPilot round-trip: mission={ap2.m_nCarMission} style={ap2.m_nDrivingStyle} anim={ap2.m_nAnimationId} dest=({ap2.m_vecDestinationCoors.X},{ap2.m_vecDestinationCoors.Y},{ap2.m_vecDestinationCoors.Z}) count={ap2.m_nPathFindNodesCount} node0=({ap2.m_aPathFindNodesInfo0.m_wAreaId},{ap2.m_aPathFindNodesInfo0.m_wNodeId})");
                Console.WriteLine($"CWheel=0x{CWheel._Size:X} CDoor=0x{CDoor._Size:X}");
            }
            catch (Exception ex) { Console.WriteLine($"CAutoPilot error: {ex.Message}"); }

            // ---- CCarAI (cdecl): seleccion de mision de policia segun nivel de busqueda (puro) ----
            try
            {
                Console.WriteLine($"CCarAI: policeCarMission={CCarAI.FindPoliceCarMissionForWantedLevel()} policeBoatMission={CCarAI.FindPoliceBoatMissionForWantedLevel()}");
                var veh = cAudioManager.FindVehicleOfPlayer();
                if (veh != null)
                    Console.WriteLine($"  (vehiculo del jugador) FindPoliceCarSpeedForWantedLevel={CCarAI.FindPoliceCarSpeedForWantedLevel(veh)}");
                else
                    Console.WriteLine("  (no estas conduciendo: se omite FindPoliceCarSpeedForWantedLevel)");
            }
            catch (Exception ex) { Console.WriteLine($"CCarAI error: {ex.Message}"); }

            // ---- CTrafficLights (cdecl): implementado; no se llama (tiene side effects sobre el mundo) ----
            Console.WriteLine("CTrafficLights: DisplayActualLight/LightForPeds/ScanForLightsOnMap/ShouldCarStopForBridge/ShouldCarStopForLight implementados");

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
            // El overlay guarda/restaura el estado del device alrededor, asi que es seguro
            // llamarlo desde dentro de la escena del juego.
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
