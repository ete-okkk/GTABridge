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
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloques 13-14,
    /// efectos/render + attractors/IK).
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
        //  Bloques 13-14 - Efectos/render (C3dMarkers, CBulletTraces, CWeaponEffects,
        //  CMotionBlurStreaks, CShinyTexts, CClouds, CTimeCycle, CWaterCannons,
        //  CStinger) + Attractors/IK (CPedAttractor*, CPedIK)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUES 13-14 (efectos/render + attractors/IK) TESTS =====");

            // ---- Tamanos (los structs con bool NO se validan con Marshal.SizeOf) ----
            try
            {
                Console.WriteLine($"sizes: C3dMarker=0x{C3dMarker._Size:X} CBulletTrace=0x{CBulletTrace._Size:X} " +
                    $"CRegisteredMotionBlurStreak=0x{CRegisteredMotionBlurStreak._Size:X} CRegisteredShinyText=0x{CRegisteredShinyText._Size:X} " +
                    $"CWaterCannon=0x{CWaterCannon._Size:X} CWeaponEffects=0x{CWeaponEffects._Size:X} CStinger=0x{CStinger._Size:X}  " +
                    "(esperado: 0x78/0x2C/0x54/0x58/0x19C/0x1C/0x234)");
                Console.WriteLine($"sizes: CPedAttractor=0x{CPedAttractor._Size:X} CPedAttractorManager=0x{CPedAttractorManager._Size:X} " +
                    $"CPedIK=0x{CPedIK._Size:X} LimbOrientation=0x{Marshal.SizeOf(typeof(LimbOrientation)):X} " +
                    $"LimbMovementInfo=0x{Marshal.SizeOf(typeof(LimbMovementInfo)):X}  (esperado: 0x64/0x54/0x28/0x8/0x18)");
                Console.WriteLine($"marshalled (structs sin bool): CRegisteredShinyText=0x{Marshal.SizeOf(typeof(CRegisteredShinyText)):X} " +
                    $"CRegisteredShinyText con 4 CVector + 4 texcoords + CRGBA = 0x58");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- Posicion del jugador para los efectos ----
            CPed ped = CPed.FindPlayerPed();
            CVector pp = ped != null ? ped.Placement.pos : new CVector(0, 0, 0);
            Console.WriteLine($"player: ped={(ped != null)} pos=({pp.X:F1},{pp.Y:F1},{pp.Z:F1})");

            // ---- C3dMarkers: array global + PlaceMarker (crea un marcador visible) ----
            try
            {
                int before = C3dMarkers.NumActiveMarkers;
                CVector mpos = new CVector(pp.X, pp.Y, pp.Z + 1.0f);
                C3dMarker mk = C3dMarkers.PlaceMarker(0x1234, (ushort)e3dMarkerType.MARKERTYPE_ARROW,
                    ref mpos, 3.0f, 255, 60, 180, 255, 0, 0f, 0);
                int after = C3dMarkers.NumActiveMarkers;
                Console.WriteLine($"C3dMarkers: array@0x{C3dMarkers.MarkerArrayAddress:X} clumps@0x{C3dMarkers.RpClumpArray.ToInt32():X} " +
                    $"NumActive {before}->{after} marca={(mk != null)}");
                if (mk != null)
                    Console.WriteLine($"  marker: type@0x50={mk.Type} ident@0x54=0x{mk.Identifier:X} size@0x6C={mk.Size} stdSize@0x68={mk.StdSize} colour={mk.Colour} pos=({mk.Matrix.pos.X:F1},{mk.Matrix.pos.Y:F1},{mk.Matrix.pos.Z:F1})");
                Console.WriteLine("  (nota: los marcadores 3D son one-shot por frame; el juego los re-coloca CADA frame. Un unico PlaceMarker se ve ~1 frame.)");
            }
            catch (Exception ex) { Console.WriteLine($"C3dMarkers error: {ex.Message}"); }

            // ---- CWeaponEffects: MarkTarget escribe gCrossHair (0x9786EC) ----
            try
            {
                CWeaponEffects.MarkTarget(pp, 255, 80, 200, 255, 2.5f);
                CWeaponEffects g = CWeaponEffects.Global;
                Console.WriteLine($"CWeaponEffects: gCrossHair@0x{CWeaponEffects.GlobalAddress:X} active@0x0={g.Active} " +
                    $"posn@0x4=({g.Position.X:F1},{g.Position.Y:F1},{g.Position.Z:F1}) color@0x10={g.Color} size@0x14={g.Size}");
                CWeaponEffects.ClearCrossHair();
                Console.WriteLine($"  tras ClearCrossHair: active={g.Active}");
            }
            catch (Exception ex) { Console.WriteLine($"CWeaponEffects error: {ex.Message}"); }

            // ---- CBulletTraces: AddTrace (crea una trazadora de bala) ----
            try
            {
                CVector from = new CVector(pp.X, pp.Y + 1f, pp.Z + 0.6f);
                CVector to = new CVector(pp.X + 5f, pp.Y + 1f, pp.Z + 0.6f);
                CBulletTraces.AddTrace(ref from, ref to, 0.3f, 1200, 200);
                CBulletTrace t0 = CBulletTraces.GetTrace(0);
                Console.WriteLine($"CBulletTraces: aTraces@0x{CBulletTraces.TracesAddress:X} trace0: exists@0x18={t0.Exists} " +
                    $"origin=({t0.Origin.X:F1},{t0.Origin.Y:F1},{t0.Origin.Z:F1}) target=({t0.Target.X:F1},{t0.Target.Y:F1},{t0.Target.Z:F1}) r@0x24={t0.Radius} life@0x20={t0.LifeTime}");
            }
            catch (Exception ex) { Console.WriteLine($"CBulletTraces error: {ex.Message}"); }

            // ---- CMotionBlurStreaks: RegisterStreak (CVector por valor) ----
            try
            {
                CVector l = new CVector(pp.X, pp.Y, pp.Z);
                CVector r = new CVector(pp.X, pp.Y + 2f, pp.Z + 2f);
                CMotionBlurStreaks.RegisterStreak(0x99, 255, 40, 160, l, r);
                CRegisteredMotionBlurStreak s0 = CMotionBlurStreaks.GetStreak(0);
                Console.WriteLine($"CMotionBlurStreaks: aStreaks@0x{CMotionBlurStreaks.StreaksAddress:X} streak0: id@0x0={s0.Id} " +
                    $"exists@0x50={s0.Exists} color@0x4={s0.Color} L0@0x8=({s0.LeftPoint0.X:F1},{s0.LeftPoint0.Y:F1},{s0.LeftPoint0.Z:F1}) R0@0x2C=({s0.RightPoint0.X:F1},{s0.RightPoint0.Y:F1},{s0.RightPoint0.Z:F1})");
            }
            catch (Exception ex) { Console.WriteLine($"CMotionBlurStreaks error: {ex.Message}"); }

            // ---- Estado de CShinyTexts / CClouds / CTimeCycle / CWaterCannons ----
            try
            {
                Console.WriteLine($"CShinyTexts: aShinyTexts@0x{CShinyTexts.ShinyTextsAddress:X} NumShinyTexts@0x{CShinyTexts.NumShinyTextsAddress:X}={CShinyTexts.NumShinyTexts}");
                Console.WriteLine("CClouds/CTimeCycle: implementados (Init/Render/Update/Initialise); NO se invocan (los llama el juego por frame).");

                CWaterCannon c0 = CWaterCannons.GetCannon(0);
                Console.WriteLine($"CWaterCannons: aCannons@0x{CWaterCannons.CannonsAddress:X} cannon0: creator@0x0=0x{c0.Creator.ToInt32():X} " +
                    $"sections@0x4={c0.SectionsCount} time@0x8={c0.CreationTime} (inactivo -> 0)");
            }
            catch (Exception ex) { Console.WriteLine($"coronas/cannons error: {ex.Message}"); }

            // ---- CStinger sobre memoria propia (layout 0x234) ----
            try
            {
                int m = Memory.AllocateZeroed(CStinger._Size).ToInt32();
                CStinger st = new CStinger(m);
                st.IsDeployed = true;
                st.TimeOfDeploy = 0xAABBCCDD;
                st.SpikeState = 7;
                st.Owner = (IntPtr)0x11223344;
                Console.WriteLine($"CStinger scratch: deployed@0x0={Memory.ReadByte(m + 0x0)} time@0x4=0x{Memory.ReadUInt32(m + 0x4):X} " +
                    $"owner@0x22C=0x{Memory.ReadInt32(m + 0x22C):X} state@0x230={Memory.ReadByte(m + 0x230)}  (esperado: 1/0xAABBCCDD/0x11223344/7)");
            }
            catch (Exception ex) { Console.WriteLine($"CStinger error: {ex.Message}"); }

            // ---- CPedAttractorManager: instancia global + conteos de vectores ----
            try
            {
                CPedAttractorManager mgr = CPedAttractorManager.GetPedAttractorManager();
                Console.WriteLine($"CPedAttractorManager: pedAttrMgr@0x{CPedAttractorManager.PedAttrMgrAddress:X}=0x{CPedAttractorManager.PedAttrMgr.ToInt32():X} mgr={(mgr != null)}");
                if (mgr != null)
                {
                    Console.WriteLine($"  counts: atm={mgr.AtmAttractorCount} seat={mgr.SeatAttractorCount} stop={mgr.StopAttractorCount} " +
                        $"pizza={mgr.PizzaAttractorCount} shelter={mgr.ShelterAttractorCount} icecream={mgr.IceCreamAttractorCount} vehToEffect={mgr.VehicleToEffectCount}");
                    CPedAttractor a = mgr.GetAttractor(0x0, 0) ?? mgr.GetAttractor(0xC, 0) ?? mgr.GetAttractor(0x18, 0)
                        ?? mgr.GetAttractor(0x24, 0) ?? mgr.GetAttractor(0x30, 0) ?? mgr.GetAttractor(0x3C, 0);
                    if (a != null)
                        Console.WriteLine($"  attractor0: type(vtable[2])={a.GetAttractorType()} maxPeds@0x20={a.MaxPedsInAttractor} " +
                            $"queueDist@0x24={a.QueueDistance} waitTime(vtable[0])={a.GetHeadOfQueueWaitTime():F2} regPeds={a.GetNoOfRegisteredPeds()}");
                    else
                        Console.WriteLine("  (ningun attractor activo ahora mismo; estructura del manager verificada)");
                }
            }
            catch (Exception ex) { Console.WriteLine($"CPedAttractorManager error: {ex.Message}"); }

            // ---- CPedIK: globales LimbMovementInfo + layout 0x28 ----
            try
            {
                LimbMovementInfo hi = CPedIK.HeadInfo;
                Console.WriteLine($"CPedIK: ms_headInfo@0x{CPedIK.HeadInfoAddress:X} maxYaw={hi.MaxYaw:F3} minYaw={hi.MinYaw:F3} maxPitch={hi.MaxPitch:F3} minPitch={hi.MinPitch:F3}");
                Console.WriteLine($"  ms_torsoInfo@0x{CPedIK.TorsoInfoAddress:X} maxYaw={CPedIK.TorsoInfo.MaxYaw:F3} " +
                    $"ms_upperArmInfo@0x{CPedIK.UpperArmInfoAddress:X} maxYaw={CPedIK.UpperArmInfo.MaxYaw:F3} " +
                    $"ms_lowerArmInfo@0x{CPedIK.LowerArmInfoAddress:X} maxYaw={CPedIK.LowerArmInfo.MaxYaw:F3}");

                int m = Memory.AllocateZeroed(CPedIK._Size).ToInt32();
                CPedIK ik = new CPedIK(m);
                ik.Head = new LimbOrientation { Yaw = 1.5f, Pitch = -0.25f };
                ik.Flags = 0x5;
                Console.WriteLine($"  CPedIK scratch: head.yaw@0x4={Memory.ReadFloat(m + 0x4):F2} head.pitch@0x8={Memory.ReadFloat(m + 0x8):F2} " +
                    $"flags@0x24=0x{Memory.ReadUInt32(m + 0x24):X} (aimsWithArm={ik.AimsWithArm} gunPointed={ik.GunPointedSuccessfully})");
            }
            catch (Exception ex) { Console.WriteLine($"CPedIK error: {ex.Message}"); }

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
