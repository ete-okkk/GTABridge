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
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 10, handling).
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
        //  Bloque 10 - Handling (cHandlingDataMgr, tHandlingData, tBikeHandlingData,
        //  tBoatHandlingData, tFlyingHandlingData)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 10 (handling) TESTS =====");

            // ---- Tamanos / layout ----
            try
            {
                Console.WriteLine($"sizes: tHandlingData=0x{tHandlingData._Size:X} tBikeHandlingData=0x{tBikeHandlingData._Size:X} tBoatHandlingData=0x{tBoatHandlingData._Size:X} tFlyingHandlingData=0x{tFlyingHandlingData._Size:X} cHandlingDataMgr=0x{cHandlingDataMgr._Size:X}  (esperado: 0xDC/0x40/0x3C/0x4C/0x61FC)");
                Console.WriteLine($"marshalled: tBike=0x{Marshal.SizeOf(typeof(tBikeHandlingData)):X} tBoat=0x{Marshal.SizeOf(typeof(tBoatHandlingData)):X} tFlying=0x{Marshal.SizeOf(typeof(tFlyingHandlingData)):X}");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- gHandlingDataMgr: escalares ----
            try
            {
                var mgr = cHandlingDataMgr.Instance;
                Console.WriteLine($"gHandlingDataMgr @0x{cHandlingDataMgr.InstanceAddress:X}: field0={mgr.Field0:F4} field4={mgr.Field4:F4} field8={mgr.Field8:F4} fieldC={mgr.FieldC:F4} field10={mgr.Field10:F4}");
            }
            catch (Exception ex) { Console.WriteLine($"mgr scalars error: {ex.Message}"); }

            // ---- Vehicle handling: GetHandlingId(nombre) -> indice -> datos ----
            try
            {
                var mgr = cHandlingDataMgr.Instance;
                int id = mgr.GetHandlingId("LANDSTAL");
                Console.WriteLine($"GetHandlingId(\"LANDSTAL\") -> {id}");
                int[] probar = (id >= 0 && id < cHandlingDataMgr.VehicleHandlingCount) ? new[] { id } : new[] { 0, 1 };
                foreach (int i in probar)
                {
                    var h = mgr.GetVehicleHandling(i);
                    var t = h.TransmissionData;
                    Console.WriteLine($"  vehHandling[{i}]: id={h.VehicleId} mass={h.Mass:F0} turnMass={h.TurnMass:F0} dim=({h.Dimensions.X:F2},{h.Dimensions.Y:F2},{h.Dimensions.Z:F2}) comZ={h.CentreOfMass.Z:F3} sub={h.PercentSubmerged} buoy={h.BuoyancyForce:F2}");
                    Console.WriteLine($"    transmission: nGears={t.NumberOfGears} driveType={t.DriveType} engineType={t.EngineType} maxSpeed={t.MaxSpeed:F1} engineAccel={t.EngineAcceleration:F3}");
                    Console.WriteLine($"    misc: brakeDecel={h.BrakeDeceleration:F2} brakeBias={h.BrakeBias:F2} steerLock={h.SteeringLock:F2} tractionLoss={h.TractionLoss:F3} collDmgMult={h.CollisionDamageMultiplier:F3} monetary={h.MonetaryValue} frontLights={h.FrontLights} rearLights={h.RearLights}");
                }
            }
            catch (Exception ex) { Console.WriteLine($"vehicle handling error: {ex.Message}"); }

            // ---- Bike / Flying / Boat ----
            try
            {
                var mgr = cHandlingDataMgr.Instance;
                var b = mgr.GetBikeHandling(0);
                Console.WriteLine($"bikeHandling[0]: id={b.VehicleId} maxLean={b.MaxLean:F2} desLean={b.DesLean:F2} wheelieAng={b.WheelieAng:F2} stoppieAng={b.StoppieAng:F2}");
                var fl = mgr.GetFlyingHandling(0);
                Console.WriteLine($"flyingHandling[0]: id={fl.VehicleId} thrust={fl.Thrust:F2} yaw={fl.Yaw:F4} roll={fl.Roll:F4} pitch={fl.Pitch:F4} moveRes={fl.MoveRes:F2}");
                var bo = mgr.GetBoatHandling(0);
                Console.WriteLine($"boatHandling[0]: id={bo.VehicleId} thrustY={bo.ThrustY:F2} thrustZ={bo.ThrustZ:F2} aqPlaneForce={bo.AqPlaneForce:F2} waveAudioMult={bo.WaveAudioMult:F2}");
            }
            catch (Exception ex) { Console.WriteLine($"bike/flying/boat error: {ex.Message}"); }

            // ---- GetFlyingPointer / GetBoatPointer: punteros dentro del array ----
            try
            {
                var mgr = cHandlingDataMgr.Instance;
                IntPtr fp = mgr.GetFlyingPointer(0);
                IntPtr bp = mgr.GetBoatPointer(0);
                int expF = cHandlingDataMgr.InstanceAddress + cHandlingDataMgr.FlyingHandlingOffset;
                int expB = cHandlingDataMgr.InstanceAddress + cHandlingDataMgr.BoatHandlingOffset;
                Console.WriteLine($"GetFlyingPointer(0)=0x{fp.ToInt32():X} (esperado 0x{expF:X})");
                Console.WriteLine($"GetBoatPointer(0)=0x{bp.ToInt32():X} (esperado 0x{expB:X})");
                if (fp != IntPtr.Zero)
                {
                    var fl2 = Memory.ReadStruct<tFlyingHandlingData>(fp.ToInt32());
                    Console.WriteLine($"  flying[0] via ptr: id={fl2.VehicleId} thrust={fl2.Thrust:F2}");
                }
            }
            catch (Exception ex) { Console.WriteLine($"pointer error: {ex.Message}"); }

            // ---- ConvertDataToGameUnits sobre memoria propia stock ----
            try
            {
                var mgr = cHandlingDataMgr.Instance;
                IntPtr mem = Memory.AllocateZeroed(tHandlingData._Size);
                var h = new tHandlingData(mem);
                h.Mass = 2000f; h.TurnMass = 5000f; h.BrakeDeceleration = 8f; h.CollisionDamageMultiplier = 1f; h.SeatOffsetDistance = 0.5f;
                mgr.ConvertDataToGameUnits(h);
                Console.WriteLine($"ConvertDataToGameUnits(scratch): mass={h.Mass:F1} turnMass={h.TurnMass:F1} brakeDecel={h.BrakeDeceleration:F2} collDmgMult={h.CollisionDamageMultiplier:F4} seatOffset={h.SeatOffsetDistance:F3}");
            }
            catch (Exception ex) { Console.WriteLine($"ConvertDataToGameUnits error: {ex.Message}"); }

            // ---- Round-trip de structs (bike/flying/boat) por memoria ----
            try
            {
                IntPtr mem = Memory.AllocateZeroed(tBikeHandlingData._Size);
                Memory.WriteStruct(mem.ToInt32(), new tBikeHandlingData { VehicleId = 77, MaxLean = 0.5f, DesLean = 0.1f });
                var b2 = Memory.ReadStruct<tBikeHandlingData>(mem.ToInt32());
                Console.WriteLine($"tBikeHandlingData round-trip: id={b2.VehicleId} maxLean={b2.MaxLean} desLean={b2.DesLean}");
            }
            catch (Exception ex) { Console.WriteLine($"struct round-trip error: {ex.Message}"); }

            Console.WriteLine("cHandlingDataMgr: Initialise/LoadHandlingData/FindExactWord NO se invocan (side effects / recarga de fichero)");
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
