using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace VCTest
{
    /// <summary>
    /// Harness de validacion en partida del SDK.
    /// <para>
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 16, mundo/colision/containers).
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
        //  Bloque 16 - Mundo/colision/containers
        //  (CSector, CRouteNode, COcclusion/COccluder/CActiveOccluder/ActiveOccluderLine,
        //   CTreadable, cBuoyancy, CWindModifiers/CWindModifier, CLink<T>, CLinkList<T>, CProjectile)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 16 (mundo/colision/containers) TESTS =====");

            // ---- Tamanos ----
            try
            {
                Console.WriteLine($"sizes: CSector=0x{CSector._Size:X} CRouteNode=0x{CRouteNode._Size:X} " +
                    $"COccluder=0x{COccluder._Size:X} CActiveOccluder=0x{CActiveOccluder._Size:X} ActiveOccluderLine=0x{ActiveOccluderLine._Size:X} " +
                    $"CTreadable=0x{CTreadable._Size:X} cBuoyancy=0x{cBuoyancy._Size:X} CWindModifier=0x{CWindModifier._Size:X} CProjectile=0x{CProjectile._Size:X}");
                Console.WriteLine($"  esperado: 0x28/0x10/0x10/0x80/0x14/0x64/0xCC/0x10/0x194");
                Console.WriteLine($"CLink<void*>=0x{CLink<IntPtr>._Size:X} CLinkList<void*>=0x{CLinkList<IntPtr>._Size:X}  (esperado: 0xC/0x34)");
                Console.WriteLine($"marshalled: CRouteNode=0x{Marshal.SizeOf(typeof(CRouteNode)):X} CWindModifier=0x{Marshal.SizeOf(typeof(CWindModifier)):X}  (esperado: 0x10/0x10)");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- CRouteNode (global gaRoutes[200] @ 0x708018) ----
            try
            {
                var r0 = CRouteNode.GetRouteNode(0);
                var r1 = CRouteNode.GetRouteNode(1);
                Console.WriteLine($"CRouteNode: gaRoutes@0x{CRouteNode.GaRoutesAddress:X} node0.route@0x0={r0.Route} node0.pos@0x4=({r0.Position.X:F1},{r0.Position.Y:F1},{r0.Position.Z:F1})");
                Console.WriteLine($"  node1.route={r1.Route} node1.pos=({r1.Position.X:F1},{r1.Position.Y:F1},{r1.Position.Z:F1})");
                short pt = 5;
                Console.WriteLine($"  GetPointPosition({pt})=({CRouteNode.GetPointPosition(pt).X:F1},{CRouteNode.GetPointPosition(pt).Y:F1},{CRouteNode.GetPointPosition(pt).Z:F1})");
                Console.WriteLine($"  GetRouteStart(0)={CRouteNode.GetRouteStart(0)} GetRouteThisPointIsOn({pt})={CRouteNode.GetRouteThisPointIsOn(pt)}");
            }
            catch (Exception ex) { Console.WriteLine($"CRouteNode error: {ex.Message}"); }

            // ---- COcclusion globales ----
            try
            {
                Console.WriteLine($"COcclusion: NumOccludersOnMap@0x{COcclusion.NumOccludersOnMapAddress:X}={COcclusion.NumOccludersOnMap} " +
                    $"NumActiveOccluders@0x{COcclusion.NumActiveOccludersAddress:X}={COcclusion.NumActiveOccluders}");
                Console.WriteLine($"  FarAwayList@0x{COcclusion.FarAwayListAddress:X}={COcclusion.FarAwayList} NearbyList@0x{COcclusion.NearbyListAddress:X}={COcclusion.NearbyList} " +
                    $"ListWalkThroughFA@0x{COcclusion.ListWalkThroughFAAddress:X}={COcclusion.ListWalkThroughFA}");
                Console.WriteLine($"  aActiveOccluders@0x{COcclusion.ActiveOccludersAddress:X} aOccluders@0x{COcclusion.OccludersAddress:X}");
                Console.WriteLine($"  gCenterOnScreen@0x{COcclusion.CenterOnScreenAddress:X} gMaxX@0x{COcclusion.MaxXInOccluderAddress:X}={Memory.ReadFloat(COcclusion.MaxXInOccluderAddress):F1} gMinX={Memory.ReadFloat(COcclusion.MinXInOccluderAddress):F1}");
                // Pura matematica sobre floats (no dereferencia nada): segura.
                Console.WriteLine($"  DoesInfiniteLineTouchScreen(0,0,1,0)={COcclusion.DoesInfiniteLineTouchScreen(0f, 0f, 1f, 0f)}");
            }
            catch (Exception ex) { Console.WriteLine($"COcclusion globals error: {ex.Message}"); }

            // ---- COcclusion consultas sobre la posicion del jugador ----
            try
            {
                CPlayerPed ped = CWorld.Player.Ped;
                if (ped != null)
                {
                    CVector pos = ped.Placement.pos;
                    Console.WriteLine($"COcclusion queries @ player ({pos.X:F1},{pos.Y:F1},{pos.Z:F1}): " +
                        $"IsPositionOccluded={COcclusion.IsPositionOccluded(pos, 1.0f)} IsAABoxOccluded={COcclusion.IsAABoxOccluded(pos, 1.0f, 1.0f, 2.0f)}");
                }
                else Console.WriteLine("COcclusion queries: player ped null");
            }
            catch (Exception ex) { Console.WriteLine($"COcclusion queries error: {ex.Message}"); }

            // ---- COccluder / CActiveOccluder layout sobre memoria propia ----
            try
            {
                int m = Memory.AllocateZeroed(CActiveOccluder._Size).ToInt32();
                var ao = new CActiveOccluder(m);
                ao.LinesCount = 3;
                ao.Radius = 12.5f;
                ao.GetLine(1).Length = 4.25f;
                ao.GetLine(1).Origin = new CVector2D(1f, 2f);
                Console.WriteLine($"CActiveOccluder scratch: linesCount@0x78={Memory.ReadInt32(m + 0x78)} radius@0x7C={Memory.ReadFloat(m + 0x7C)} " +
                    $"line1.len@0x24={Memory.ReadFloat(m + 0x14 + 0x10)} line1.origin@0x14=({Memory.ReadVector2D(m + 0x14).X},{Memory.ReadVector2D(m + 0x14).Y})");

                int c = Memory.AllocateZeroed(COccluder._Size).ToInt32();
                var oc = new COccluder(c);
                oc.Length = 100; oc.Width = 20; oc.Height = 30; oc.X = 1; oc.Y = 2; oc.Z = 3; oc.Angle = 90; oc.ListIndex = 7;
                Console.WriteLine($"COccluder scratch: len@0x0={Memory.ReadInt16(c + 0x0)} w@0x2={Memory.ReadInt16(c + 0x2)} h@0x4={Memory.ReadInt16(c + 0x4)} " +
                    $"x@0x6={Memory.ReadInt16(c + 0x6)} angle@0xC={Memory.ReadUInt16(c + 0xC)} listIndex@0xE={Memory.ReadInt16(c + 0xE)}");
            }
            catch (Exception ex) { Console.WriteLine($"COccluder layout error: {ex.Message}"); }

            // ---- cBuoyancy (singleton mod_Buoyancy @ 0x978940) ----
            try
            {
                cBuoyancy b = cBuoyancy.Instance;
                Console.WriteLine($"cBuoyancy: mod_Buoyancy@0x{cBuoyancy.InstanceAddress:X} waterLevel@0x64={b.WaterLevel:F2} buoyancy@0x6C={b.Buoyancy:F3} " +
                    $"haveVolume@0x98={b.HaveVolume} isBoat@0xBA={b.IsBoat} volUnderWater@0xBC={b.VolumeUnderWater:F3} dimMax@0x70=({b.DimMax.X:F2},{b.DimMax.Y:F2},{b.DimMax.Z:F2})");
            }
            catch (Exception ex) { Console.WriteLine($"cBuoyancy error: {ex.Message}"); }

            // ---- CWindModifiers (global Array @ 0x7FFD38, Number @ 0xA0D1F0) ----
            try
            {
                Console.WriteLine($"CWindModifiers: Number@0x{CWindModifiers.NumberAddress:X}={CWindModifiers.Number} Array@0x{CWindModifiers.ArrayAddress:X}");
                for (int i = 0; i < Math.Min(CWindModifiers.Number, 3); i++)
                {
                    var wm = CWindModifiers.GetModifier(i);
                    Console.WriteLine($"  modifier[{i}]: pos@0x0=({wm.Pos.X:F1},{wm.Pos.Y:F1},{wm.Pos.Z:F1}) type@0xC={wm.Type}");
                }
            }
            catch (Exception ex) { Console.WriteLine($"CWindModifiers error: {ex.Message}"); }

            // ---- CSector (CWorld::ms_aSectors[6400] @ 0x792D30) ----
            try
            {
                CPlayerPed ped = CWorld.Player.Ped;
                if (ped != null)
                {
                    CVector pos = ped.Placement.pos;
                    CSector sec = CWorld.GetSectorForCoors(pos.X, pos.Y);
                    Console.WriteLine($"CSector: player coors=({pos.X:F1},{pos.Y:F1}) sector=({CWorld.GetSectorIndexX(pos.X)},{CWorld.GetSectorIndexY(pos.Y)}) @0x{sec.BaseAddress:X}");
                    Console.WriteLine($"  buildingHead={Head(sec.BuildingList)} objectHead={Head(sec.ObjectList)} vehicleHead={Head(sec.VehicleList)} " +
                        $"pedHead={Head(sec.PedList)} dummyHead={Head(sec.DummyList)}");
                }
                else Console.WriteLine("CSector: player ped null");
            }
            catch (Exception ex) { Console.WriteLine($"CSector error: {ex.Message}"); }

            // ---- CLink<T> / CLinkList<T> (templates managed) ----
            try
            {
                int m = Memory.AllocateZeroed(CLinkList<IntPtr>._Size).ToInt32();
                var list = new CLinkList<IntPtr>(m);
                list.UsedListHead.Next = list.UsedListTail;
                list.UsedListTail.Prev = list.UsedListHead;
                Console.WriteLine($"CLink/CLinkList: header@0x0 next@0x8=0x{Memory.ReadInt32(m + 0x8):X} tail.prev@0xC+0x4=0x{Memory.ReadInt32(m + 0xC + 0x4):X} links@0x30=0x{Memory.ReadInt32(m + 0x30):X}");
                var link = new CLink<IntPtr>(m);
                link.Data = (IntPtr)0xDEADBEEF;
                Console.WriteLine($"  CLink data@0x0=0x{Memory.ReadInt32(m + 0x0):X} (esperado 0xDEADBEEF)");
            }
            catch (Exception ex) { Console.WriteLine($"CLink error: {ex.Message}"); }

            Console.WriteLine("CTreadable / CProjectile: implementados; NO se instancian aqui (operator new/cTor mutan el mundo).");
            Console.WriteLine("===== FIN TESTS =====");
        }

        static string Head(CPtrList l)
        {
            try { var n = l.m_pHead; return n != null ? $"0x{n.BaseAddress:X}" : "null"; }
            catch { return "err"; }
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
