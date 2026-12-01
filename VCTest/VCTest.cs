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
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 17, front-end/sistema).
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

            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;
            D3D8Overlay.PreReset += OnPreReset;
            D3D8Overlay.PostReset += OnPostReset;
        }

        void GameTick()
        {
            if (IsKeyJustPressed(Keys.F8))
            {
                RunCurrentTests();
            }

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
        //  Bloque 17 - Front-end / sistema
        //  (CControllerConfigManager, CMouseControllerState, CMousePointerStateHelper,
        //   CRestart, CReplay, CMovie, CPhone, CPhoneInfo, COnscreenTimer, CCurrentVehicle,
        //   CUserDisplay, CDarkel, CSceneEdit, cSampleManager)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 17 (front-end/sistema) TESTS =====");

            // ---- Tamanos ----
            try
            {
                Console.WriteLine($"sizes: CControllerConfigManager=0x{CControllerConfigManager._Size:X} CMouseControllerState=0x{CMouseControllerState._Size:X} " +
                    $"CMousePointerStateHelper=0x{CMousePointerStateHelper._Size:X} CMovie=0x{CMovie._Size:X} CPhone=0x{CPhone._Size:X} " +
                    $"CPhoneInfo=0x{CPhoneInfo._Size:X} COnscreenTimer=0x{COnscreenTimer._Size:X} COnscreenTimerEntry=0x{COnscreenTimerEntry._Size:X} " +
                    $"CCurrentVehicle=0x{CCurrentVehicle._Size:X} cSampleManager=0x{cSampleManager._Size:X} tSample=0x{tSample._Size:X}");
                Console.WriteLine("  esperado: 0x158C/0x10/0x2/0x24/0x34/0xA30/0xF4/0x3C/0x4/0x30D08/0x14");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- CControllerConfigManager (global ControlsManager @ 0x9B491C) ----
            try
            {
                var cm = CControllerConfigManager.Instance;
                Console.WriteLine($"ControlsManager@0x{CControllerConfigManager.InstanceAddress:X} firstCapture@0x0={cm.FirstCapture} mouseAssociated@0x1588={cm.MouseAssociated} " +
                    $"numActions={CControllerConfigManager.NumActions}");
                var act = cm.GetAction((int)e_ControllerAction.PED_FIREWEAPON);
                Console.WriteLine($"  action[PED_FIREWEAPON]@0xFF8: key0=(code=0x{act.Key0.KeyCode:X},prio={act.Key0.Priority}) key1.code=0x{act.Key1.KeyCode:X}");
                Console.WriteLine($"  actionName[3]=\"{cm.GetActionName(3)}\" buttonStates[0]={cm.GetButtonState(0)}");
            }
            catch (Exception ex) { Console.WriteLine($"CControllerConfigManager error: {ex.Message}"); }

            // ---- CMousePointerStateHelper (global @ 0xA10A4C) + GetMouseSetUp ----
            try
            {
                var mph = CMousePointerStateHelper.Instance;
                Console.WriteLine($"MousePointerStateHelper@0x{CMousePointerStateHelper.InstanceAddress:X} invertV={mph.InvertV} invertH={mph.InvertH}");
                var ms = mph.GetMouseSetUp();
                Console.WriteLine($"  GetMouseSetUp: lmb={ms.Lmb} rmb={ms.Rmb} mmb={ms.Mmb} wheelUp={ms.WheelUp} wheelDown={ms.WheelDown} bmx1={ms.Bmx1} bmx2={ms.Bmx2} x={ms.X:F1} y={ms.Y:F1}");
            }
            catch (Exception ex) { Console.WriteLine($"CMousePointerStateHelper error: {ex.Message}"); }

            // ---- CRestart ----
            try
            {
                Console.WriteLine($"CRestart: NumHospitalRestarts@0x{CRestart.NumberOfHospitalRestartsAddress:X}={CRestart.NumberOfHospitalRestarts} " +
                    $"NumPoliceRestarts@0x{CRestart.NumberOfPoliceRestartsAddress:X}={CRestart.NumberOfPoliceRestarts}");
                var hp = CRestart.GetHospitalRestartPoint(0);
                var pp = CRestart.GetPoliceRestartPoint(0);
                Console.WriteLine($"  hospital[0]=({hp.X:F1},{hp.Y:F1},{hp.Z:F1}) heading={CRestart.GetHospitalRestartHeading(0):F2} | police[0]=({pp.X:F1},{pp.Y:F1},{pp.Z:F1})");
                Console.WriteLine($"  override@0x{CRestart.OverridePositionAddress:X}=({CRestart.OverridePosition.X:F1},{CRestart.OverridePosition.Y:F1},{CRestart.OverridePosition.Z:F1}) heading={CRestart.OverrideHeading:F2} bOverride={CRestart.OverrideRestart}");
            }
            catch (Exception ex) { Console.WriteLine($"CRestart error: {ex.Message}"); }

            // ---- CReplay ----
            try { Console.WriteLine($"CReplay.Mode@0x{CReplay.ModeAddress:X}={CReplay.Mode}"); }
            catch (Exception ex) { Console.WriteLine($"CReplay error: {ex.Message}"); }

            // ---- CMovie sobre memoria propia (ctor 0x606720 es trivial) ----
            try
            {
                int m = Memory.AllocateZeroed(CMovie._Size).ToInt32();
                CMovie.Construct((IntPtr)m);
                var mv = new CMovie(m);
                mv.CurrentMovieCommand = 7;
                mv.CurrentPosition = new CVector(1, 2, 3);
                mv.Actor = 5; mv.ModelId = 130;
                Console.WriteLine($"CMovie scratch: cmd@0x0={Memory.ReadInt32(m + 0x0)} pos@0x4=({Memory.ReadVector(m + 0x4).X},{Memory.ReadVector(m + 0x4).Y},{Memory.ReadVector(m + 0x4).Z}) " +
                    $"actor@0x1C={Memory.ReadInt16(m + 0x1C)} modelId@0x22={Memory.ReadInt16(m + 0x22)}");
            }
            catch (Exception ex) { Console.WriteLine($"CMovie error: {ex.Message}"); }

            // ---- CPhone sobre memoria propia ----
            try
            {
                int m = Memory.AllocateZeroed(CPhone._Size).ToInt32();
                CPhone.Construct((IntPtr)m);
                var ph = new CPhone(m);
                ph.Pos = new CVector(10, 20, 30);
                ph.StartTimer = 999;
                ph.State = 2;
                ph.PlayerIsClose = true;
                Memory.WriteInt32(m + 0xC, 0x12345678);
                Console.WriteLine($"CPhone scratch: pos@0x0=({Memory.ReadVector(m + 0x0).X},{Memory.ReadVector(m + 0x0).Y},{Memory.ReadVector(m + 0x0).Z}) " +
                    $"msg0ptr@0xC=0x{Memory.ReadInt32(m + 0xC):X} startTimer@0x24={Memory.ReadInt32(m + 0x24)} state@0x2C={Memory.ReadInt32(m + 0x2C)} close@0x30={Memory.ReadByte(m + 0x30)}");
            }
            catch (Exception ex) { Console.WriteLine($"CPhone error: {ex.Message}"); }

            // ---- CPhoneInfo (globales) ----
            try
            {
                Console.WriteLine($"CPhoneInfo: size=0x{CPhoneInfo._Size:X} phoneEnCtlTimer@0x{CPhoneInfo.PhoneEnableControlsTimerAddress:X}={CPhoneInfo.PhoneEnableControlsTimer} " +
                    $"displaying@0x{CPhoneInfo.DisplayingPhoneMessageAddress:X}={CPhoneInfo.DisplayingPhoneMessage} pickingUp@0x{CPhoneInfo.PickingUpPhoneAddress:X}={CPhoneInfo.PickingUpPhone}");
                Console.WriteLine($"  pPhoneDisplayingMessages@0x{CPhoneInfo.PhoneDisplayingMessagesAddress:X}=0x{(CPhoneInfo.PhoneDisplayingMessages != null ? CPhoneInfo.PhoneDisplayingMessages.BaseAddress : 0):X} " +
                    $"pCallBackPed@0x{CPhoneInfo.CallBackPedAddress:X}=0x{(CPhoneInfo.CallBackPed != null ? CPhoneInfo.CallBackPed.BaseAddress : 0):X}");
            }
            catch (Exception ex) { Console.WriteLine($"CPhoneInfo error: {ex.Message}"); }

            // ---- CUserDisplay / COnscreenTimer (globales) ----
            try
            {
                Console.WriteLine($"CUserDisplay: OnscnTimer@0x{CUserDisplay.OnscnTimerAddress:X} CurrentVehicle@0x{CUserDisplay.CurrentVehicleAddress:X} " +
                    $"curVeh=0x{(CUserDisplay.CurrentVehicle.CurrentVehicle != null ? CUserDisplay.CurrentVehicle.CurrentVehicle.BaseAddress : 0):X}");
                var ot = CUserDisplay.OnscnTimer;
                Console.WriteLine($"  OnscnTimer.display@0xF0={ot.Display} frozen@0xF1={ot.TimerFrozen} clock0.enabled@0x38={ot.GetClock(0).Enabled} counter0.enabled@0x3C+0x3A={ot.GetCounter(0).Enabled}");
            }
            catch (Exception ex) { Console.WriteLine($"CUserDisplay error: {ex.Message}"); }

            // ---- COnscreenTimerEntry / CounterEntry layout sobre memoria propia ----
            try
            {
                int m = Memory.AllocateZeroed(COnscreenTimer._Size).ToInt32();
                var ot = new COnscreenTimer(m);
                ot.Display = true;
                ot.TimerFrozen = true;
                ot.GetClock(0).VarId = 0xAA;
                ot.GetCounter(0).VarId = 0xBB;
                ot.GetCounter(0).Type = 4;
                Console.WriteLine($"COnscreenTimer scratch: display@0xF0={Memory.ReadByte(m + 0xF0)} frozen@0xF1={Memory.ReadByte(m + 0xF1)} " +
                    $"clock0.varId@0x0=0x{Memory.ReadUInt32(m + 0x0):X} counter0.varId@0x3C=0x{Memory.ReadUInt32(m + 0x3C):X} counter0.type@0x3C+0xE={Memory.ReadUInt16(m + 0x3C + 0xE)}");
            }
            catch (Exception ex) { Console.WriteLine($"COnscreenTimer error: {ex.Message}"); }

            // ---- CDarkel ----
            try
            {
                Console.WriteLine($"CDarkel: Status@0x{CDarkel.StatusAddress:X}={CDarkel.Status} ModelToKill@0x{CDarkel.ModelToKillAddress:X}={CDarkel.ModelToKill} " +
                    $"TimeLimit@0x{CDarkel.TimeLimitAddress:X}={CDarkel.TimeLimit} KillsNeeded={CDarkel.KillsNeeded} bProperKillFrenzy={CDarkel.ProperKillFrenzy}");
                Console.WriteLine($"  FrenzyOnGoing()={CDarkel.FrenzyOnGoing()} ReadStatus()={CDarkel.ReadStatus()} (lecturas puras)");
            }
            catch (Exception ex) { Console.WriteLine($"CDarkel error: {ex.Message}"); }

            // ---- CSceneEdit ----
            try
            {
                Console.WriteLine($"CSceneEdit: EditOn@0x{CSceneEdit.EditOnAddress:X}={CSceneEdit.EditOn} Recording={CSceneEdit.Recording} " +
                    $"NumActors@0x{CSceneEdit.NumActorsAddress:X}={CSceneEdit.NumActors} NumVehicles={CSceneEdit.NumVehicles} NumMovieCommands={CSceneEdit.NumMovieCommands}");
                Console.WriteLine($"  m_nWeaponType@0x{CSceneEdit.WeaponTypeAddress:X}={(uint)CSceneEdit.WeaponType} m_nPedmodelId={CSceneEdit.PedModelId}");
            }
            catch (Exception ex) { Console.WriteLine($"CSceneEdit error: {ex.Message}"); }

            // ---- cSampleManager (global @ 0x983B90) ----
            try
            {
                var sm = cSampleManager.Instance;
                Console.WriteLine($"SampleManager@0x{cSampleManager.InstanceAddress:X}: effectsVol={sm.EffectsVolume} musicVol={sm.MusicVolume} mp3Boost={sm.MP3BoostVolume} " +
                    $"mono={sm.MonoMode} initialised@0x56={sm.Initialised} providers@0x57={sm.NumberOfProviders}");
                Console.WriteLine($"  cdRomRootPath=\"{sm.CDRomRootPath}\" mp3FilesPath=\"{sm.MP3FilesPath}\" sample[0].freq={sm.GetSample(0).Frequency}");
                Console.WriteLine($"  IsMP3RadioChannelAvailable()={cSampleManager.IsMP3RadioChannelAvailable()}");
            }
            catch (Exception ex) { Console.WriteLine($"cSampleManager error: {ex.Message}"); }

            Console.WriteLine("CSceneEdit/CPhoneInfo/COnscreenTimer: los metodos que mutan estado NO se invocan.");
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
