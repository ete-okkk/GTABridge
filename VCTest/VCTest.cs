using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;
using System.Runtime.InteropServices;
using System.Diagnostics;


namespace VCTest
{

    [PluginInfo(Author = "EightyVice", Version = "1.0")]
    public class VCTest : VCPlugin
    {
        private readonly Scripting _scripting = new Scripting();
        private bool _drawBloque5Text;

        // D3D8 overlay test state.
        private bool _overlayDraw;
        private int _endSceneCount;
        private int _presentCount;
        private bool _overlayReported;

        public VCTest(string[] cmdLine)
        {
            AllocConsole();
            GameTicking += GameTick;
            GameEvents.Draw += OnDraw;

            // D3D8 overlay: draw a quad over the finished scene while _overlayDraw is on.
            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;
            D3D8Overlay.PreReset += OnPreReset;
            D3D8Overlay.PostReset += OnPostReset;
        }

        void GameTick()
        {
            // (F5-F7 los usa el plugin VCVehicleSpawner; aquí quedan los tests de fase F8-F12.)

            // ===== Fase D test keys =====
            if (IsKeyJustPressed(Keys.F8))
            {
                TestFaseDScripting();
            }

            // ===== Fase E Bloque 1 test keys =====
            if (IsKeyJustPressed(Keys.F9))
            {
                TestFaseEBloque1();
            }

            // ===== Fase E Bloque 2 test keys =====
            if (IsKeyJustPressed(Keys.F10))
            {
                TestFaseEBloque2();
            }

            // ===== Fase E Bloque 3 test keys =====
            if (IsKeyJustPressed(Keys.F11))
            {
                TestFaseEBloque3();
            }

            // ===== Fase E Bloque 4 test keys =====
            if (IsKeyJustPressed(Keys.F12))
            {
                TestFaseEBloque4();
            }

            // ===== Fase E Bloque 5 test keys ===== (F8-F12 ya ocupadas -> F4)
            if (IsKeyJustPressed(Keys.F4))
            {
                TestFaseEBloque5();
            }

            // ===== Completar CStreaming / CWorld ===== (Home)
            if (IsKeyJustPressed(Keys.Home))
            {
                TestStreamingWorld();
            }

            // ===== Fase E Bloque 6 (gameplay) ===== (End)
            if (IsKeyJustPressed(Keys.End))
            {
                TestFaseEBloque6();
            }

            // ===== Fase E Bloque 7 (fundacional) ===== (PageUp)
            if (IsKeyJustPressed(Keys.PageUp))
            {
                TestFaseEBloque7();
            }

            // ===== D3D8 overlay ===== (Insert = toggle dibujo, Delete = estado)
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
            // The overlay saves/restores the device state around this, so it is safe to call
            // from inside the game's scene.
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

        void TestFaseEBloque7()
        {
            Console.WriteLine("===== FASE E BLOQUE 7 (fundacional) TESTS =====");

            var player = CPed.FindPlayerPed();
            CVector ppos = player.Placement.pos;

            // ---- CVector operators (fix: antes usaban l.X en las 3 componentes) ----
            try {
                CVector a = new CVector(1, 2, 3);
                CVector b = new CVector(10, 20, 30);
                CVector sum = a + b;
                CVector scaled = a * 2f;
                Console.WriteLine($"CVector: (1,2,3)+(10,20,30)=({sum.X},{sum.Y},{sum.Z})  (1,2,3)*2=({scaled.X},{scaled.Y},{scaled.Z})");
            } catch (Exception ex) { Console.WriteLine($"CVector error: {ex.Message}"); }

            // ---- CGeneral (matemáticas) ----
            try {
                Console.WriteLine($"CGeneral: GetATanOfXY(0,1)={CGeneral.GetATanOfXY(0, 1):F4} LimitAngle(370)={CGeneral.LimitAngle(370f):F2} LimitRadianAngle(7)={CGeneral.LimitRadianAngle(7f):F4}");
                Console.WriteLine($"  GetAngleBetweenPoints((0,0),(1,1))={CGeneral.GetAngleBetweenPoints(0, 0, 1, 1):F2} GetRadianAngleBetweenPoints((0,0),(1,1))={CGeneral.GetRadianAngleBetweenPoints(0, 0, 1, 1):F4}");
                Console.WriteLine($"  GetNodeHeadingFromVector(0,1)={CGeneral.GetNodeHeadingFromVector(0, 1)} (1,0)={CGeneral.GetNodeHeadingFromVector(1, 0)} (1,1)={CGeneral.GetNodeHeadingFromVector(1, 1)}");
                float r1 = 0, r2 = 0;
                byte roots = CGeneral.SolveQuadratic(1, -3, 2, ref r1, ref r2); // x^2-3x+2 -> roots 1,2
                Console.WriteLine($"  SolveQuadratic(1,-3,2) roots={roots} x1={r1:F3} x2={r2:F3}");
            } catch (Exception ex) { Console.WriteLine($"CGeneral error: {ex.Message}"); }

            // ---- CQuaternion ----
            try {
                IntPtr qmem = Memory.AllocateZeroed(0x10);
                var q = new CQuaternion(qmem);
                q.imag = new CVector(0, 0, 0);
                q.real = 0;
                q.Normalise();
                Console.WriteLine($"CQuaternion @0x{qmem.ToInt32():X}: tras Normalise() imag=({q.imag.X},{q.imag.Y},{q.imag.Z}) real={q.real}  size=0x{CQuaternion._Size:X}");
                var qa = new CQuaternion(Memory.AllocateZeroed(0x10));
                qa.imag = new CVector(0, 0, 0); qa.real = 1; // identity
                var qb = new CQuaternion(Memory.AllocateZeroed(0x10));
                qb.imag = new CVector(0, 0, 0); qb.real = 1;
                var qr = new CQuaternion(Memory.AllocateZeroed(0x10));
                qr.Multiply(qa, qb);
                Console.WriteLine($"  Multiply(identity,identity) -> imag=({qr.imag.X},{qr.imag.Y},{qr.imag.Z}) real={qr.real}");
                CVector axis; float angle;
                qr.GetAxisAngle(out axis, out angle);
                Console.WriteLine($"  GetAxisAngle -> axis=({axis.X:F2},{axis.Y:F2},{axis.Z:F2}) angle={angle:F3}");
            } catch (Exception ex) { Console.WriteLine($"CQuaternion error: {ex.Message}"); }

            // ---- CSprite ----
            try {
                CVector world = new CVector(ppos.X, ppos.Y, ppos.Z + 1.0f);
                CVector screen; float sw, sh;
                bool ok = CSprite.CalcScreenCoors(ref world, out screen, out sw, out sh, true);
                Console.WriteLine($"CSprite.CalcScreenCoors(player+1Z)={ok} screen=({screen.X:F1},{screen.Y:F1},{screen.Z:F1}) w={sw:F3} h={sh:F3}");
            } catch (Exception ex) { Console.WriteLine($"CSprite error: {ex.Message}"); }

            // ---- CClock ----
            try {
                Console.WriteLine($"CClock: {CClock.GameClockHours:D2}:{CClock.GameClockMinutes:D2}:{CClock.GameClockSeconds:D2} msPerMin={CClock.MillisecondsPerGameMinute} stored={CClock.ClockHasBeenStored}");
                Console.WriteLine($"  GetIsTimeInRange(0,12)={CClock.GetIsTimeInRange(0, 12)} GetGameClockMinutesUntil(0,0)={CClock.GetGameClockMinutesUntil(0, 0)}");
            } catch (Exception ex) { Console.WriteLine($"CClock error: {ex.Message}"); }

            // ---- CStats ----
            try {
                Console.WriteLine($"CStats: peopleKilledByPlayer={CStats.PeopleKilledByPlayer} carsExploded={CStats.CarsExploded} missionsPassed={CStats.MissionsPassed} progress={CStats.GetPercentageProgress():F2}%");
                Console.WriteLine($"  FindCriminalRatingNumber()={CStats.FindCriminalRatingNumber()} rating='{CStats.ReadAnsiString(CStats.FindCriminalRatingStringPtr())}'");
                Console.WriteLine($"  FavoriteRadioStation(0)={CStats.GetFavoriteRadioStation(0):F3} PedsKilledOfThisType(0)={CStats.GetPedsKilledOfThisType(0)}");
            } catch (Exception ex) { Console.WriteLine($"CStats error: {ex.Message}"); }

            // ---- CPools ----
            try {
                var pedPool = CPools.PedPool;
                var vehPool = CPools.VehiclePool;
                Console.WriteLine($"CPools: pedPool@0x{CPools.PedPoolAddress:X} size={pedPool?.m_nSize} used={pedPool?.GetNoOfUsedSpaces()}");
                Console.WriteLine($"  vehPool@0x{CPools.VehiclePoolAddress:X} size={vehPool?.m_nSize} used={vehPool?.GetNoOfUsedSpaces()}");
                int pedRef = CPools.GetPedRef(player);
                var back = CPools.GetPed(pedRef);
                Console.WriteLine($"  GetPedRef(player)=0x{pedRef:X} GetPed(ref)={(back != null ? "0x" + back.BaseAddress.ToString("X") : "null")}");
            } catch (Exception ex) { Console.WriteLine($"CPools error: {ex.Message}"); }

            // ---- Contenedores / tamaños ----
            try {
                Console.WriteLine($"CPool=0x{CPool._Size:X} CPtrNode=0x{CPtrNode._Size:X} CPtrList=0x{CPtrList._Size:X} CEntryInfoNode=0x{CEntryInfoNode._Size:X} CEntryInfoList=0x{CEntryInfoList._Size:X}");
            } catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque6()
        {
            Console.WriteLine("===== FASE E BLOQUE 6 TESTS =====");

            var player = CPed.FindPlayerPed();
            CVector ppos = player.Placement.pos;

            // ---- CFireManager ----
            try {
                CFireManager fm = CFireManager.FireManager;
                Console.WriteLine($"CFireManager @0x{fm.BaseAddress:X}: maxFireGenerations={fm.MaxFireGenerationsAllowed}");
                int active = 0;
                for (int i = 0; i < CFireManager.MaxNumFires; i++) if (fm.GetFire(i).Active) active++;
                Console.WriteLine($"  fires activos: {active}/{CFireManager.MaxNumFires}   IsScriptFireExtinguished(0)={fm.IsScriptFireExtinguished(0)}");
            } catch (Exception ex) { Console.WriteLine($"CFireManager error: {ex.Message}"); }

            // ---- CProjectileInfo ----
            try {
                int inUse = 0;
                for (int i = 0; i < 32; i++) if (CProjectileInfo.GetByIndex(i).InUse) inUse++;
                Console.WriteLine($"CProjectileInfo: array@0x{CProjectileInfo.ProjectileArrayAddress:X} en uso={inUse}/32");
            } catch (Exception ex) { Console.WriteLine($"CProjectileInfo error: {ex.Message}"); }

            // ---- CAnimManager ----
            try {
                Console.WriteLine($"CAnimManager: numAnimations={CAnimManager.NumAnimations} numAnimBlocks={CAnimManager.NumAnimBlocks} assocGroups@0x{CAnimManager.AnimAssocGroups.ToInt32():X}");
                int idx = CAnimManager.GetAnimationBlockIndex("ped");
                Console.WriteLine($"  GetAnimationBlockIndex('ped')={idx}");
                CAnimBlock blk = CAnimManager.GetAnimationBlock("ped");
                if (blk != null)
                    Console.WriteLine($"  GetAnimationBlock('ped'): name='{blk.Name}' loaded={blk.Loaded} refs={blk.Refs} startAnim={blk.StartAnimation} count={blk.AnimationCount}");
                else Console.WriteLine("  GetAnimationBlock('ped')=null");
            } catch (Exception ex) { Console.WriteLine($"CAnimManager error: {ex.Message}"); }

            // ---- Audio ----
            try {
                cAudioManager am = cAudioManager.AudioManager;
                Console.WriteLine($"cAudioManager @0x{am.BaseAddress:X}: initialised={am.IsInitialised} surround={am.IsSurround} activeSamples={am.ActiveSamples} speedOfSound={am.SpeedOfSound:F1} timer={am.Timer}");
                Console.WriteLine($"  cDMAudio @0x{cDMAudio.DMAudioAddress:X} mp3Available={cDMAudio.DMAudio.IsMP3RadioChannelAvailable()}");
                CVehicle veh = cAudioManager.FindVehicleOfPlayer();
                Console.WriteLine($"  FindVehicleOfPlayer()={(veh != null ? "0x" + veh.BaseAddress.ToString("X") + " model=" + veh.ModelIndex : "null")}");
            } catch (Exception ex) { Console.WriteLine($"Audio error: {ex.Message}"); }

            // ---- Tamaños ----
            try {
                Console.WriteLine($"sizes: CFire=0x{CFire._Size:X} CFireManager=0x{CFireManager._Size:X} CProjectileInfo=0x{CProjectileInfo._Size:X} CAnimBlock=0x{CAnimBlock._Size:X} CAnimBlendAssociation=0x{CAnimBlendAssociation._Size:X} cAudioManager=0x{cAudioManager._Size:X} cAudioScriptObject=0x{cAudioScriptObject._Size:X}");
            } catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestStreamingWorld()
        {
            Console.WriteLine("===== CStreaming / CWorld TESTS =====");

            var player = CPed.FindPlayerPed();
            CVector ppos = player.Placement.pos;

            // ---- CStreaming: globals + HasModelLoaded ----
            try {
                Console.WriteLine($"CStreaming: infoForModel@0x{CStreaming.InfoForModelAddress:X} numModelsRequested={CStreaming.NumModelsRequested} numPriorityRequests={CStreaming.NumPriorityRequests} currentPedGrp={CStreaming.CurrentPedGrp} disableStreaming={CStreaming.DisableStreaming}");
                Console.WriteLine($"  HasModelLoaded(0)={CStreaming.HasModelLoaded(0)} HasModelLoaded(7)={CStreaming.HasModelLoaded(7)} HasModelLoaded(210)={CStreaming.HasModelLoaded(210)} IsObjectInCdImage(0)={CStreaming.IsObjectInCdImage(0)}");
                var info = CStreaming.GetInfoForModel(0);
                Console.WriteLine($"  info[0]: loadState={info.LoadState} flags=0x{info.Flags:X} modelIndex={info.ModelIndex} cdPosn=0x{info.CDPosition:X} cdSize={info.CDSize}");
            } catch (Exception ex) { Console.WriteLine($"CStreaming error: {ex.Message}"); }

            // ---- CWorld: players + grid ----
            try {
                Console.WriteLine($"CWorld: playerInFocus={CWorld.PlayerInFocus} scanCode={CWorld.CurrentScanCode} includeDeadPeds={CWorld.IncludeDeadPeds} includeBikers={CWorld.IncludeBikers} doingCarCollisions={CWorld.DoingCarCollisions}");
                var cp = CWorld.Player;
                Console.WriteLine($"  CWorld.Player: money={cp.Money} state={cp.PlayerState}");
                Console.WriteLine($"  sector de jugador: ({CWorld.GetSectorIndexX(ppos.X)},{CWorld.GetSectorIndexY(ppos.Y)}) world=({CWorld.GetWorldX(CWorld.GetSectorIndexX(ppos.X)):F0},{CWorld.GetWorldY(CWorld.GetSectorIndexY(ppos.Y)):F0})");
            } catch (Exception ex) { Console.WriteLine($"CWorld error: {ex.Message}"); }

            // ---- CWorld: FindGroundZForCoord (comparar con Z del jugador) ----
            try {
                float gz = CWorld.FindGroundZForCoord(ppos.X, ppos.Y);
                Console.WriteLine($"  FindGroundZForCoord({ppos.X:F1},{ppos.Y:F1})={gz:F2} (player Z={ppos.Z:F2})");
            } catch (Exception ex) { Console.WriteLine($"FindGroundZForCoord error: {ex.Message}"); }

            // ---- CWorld: líne of sight ----
            try {
                CVector from = ppos;
                CVector above = new CVector(ppos.X, ppos.Y, ppos.Z + 5.0f);
                bool clear = CWorld.GetIsLineOfSightClear(ref from, ref above, true, false, false, false, false, false, false);
                Console.WriteLine($"  GetIsLineOfSightClear(player, player+5Z)={clear}");
            } catch (Exception ex) { Console.WriteLine($"GetIsLineOfSightClear error: {ex.Message}"); }

            // ---- CWorld: iteración (FindObjectsInRange) ----
            try {
                short maxCount = 16;
                IntPtr entities = Memory.AllocateZeroed((uint)(maxCount * 4));
                IntPtr count = Memory.AllocateZeroed(2);
                CVector pos = ppos;
                CWorld.FindObjectsInRange(ref pos, 30.0f, true, count, maxCount, entities, false, true, true, true, false);
                short n = Memory.ReadInt16(count.ToInt32());
                Console.WriteLine($"  FindObjectsInRange(player, 30, b2D) -> count={n}");
                int show = Math.Min((int)n, 5);
                for (int i = 0; i < show; i++) {
                    int e = Memory.ReadInt32(entities.ToInt32() + i * 4);
                    if (e == 0) continue;
                    var ent = new CEntity((IntPtr)e);
                    Console.WriteLine($"    entity[{i}] @0x{e:X} model={ent.ModelIndex}");
                }
            } catch (Exception ex) { Console.WriteLine($"FindObjectsInRange error: {ex.Message}"); }

            // ---- CWorld: TestSphereAgainstWorld ----
            try {
                var hit = CWorld.TestSphereAgainstWorld(ppos, 5.0f, null, true, true, true, true, false, false);
                Console.WriteLine($"  TestSphereAgainstWorld(player, r=5)={(hit != null ? "0x" + hit.BaseAddress.ToString("X") + " model=" + hit.ModelIndex : "null")}");
            } catch (Exception ex) { Console.WriteLine($"TestSphereAgainstWorld error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        // Dibuja texto con CFont mientras _drawBloque5Text esté activo (se engancha al
        // evento Draw = entrada de Render2dStuff).
        void OnDraw()
        {
            if (!_drawBloque5Text) return;
            try {
                CRGBA yellow = new CRGBA(255, 255, 0, 255);
                CRGBA white = new CRGBA(255, 255, 255, 255);
                CFont.SetScale(0.45f, 0.9f);
                CFont.SetBackgroundOff();
                CFont.SetFontStyle((short)eFontStyle.FONT_STANDARD);
                CFont.SetColor(ref yellow);
                CFont.PrintString(0.05f, 0.05f, "GTASDK - Bloque 5 (CFont/CText/CRGBA)");
                CFont.SetColor(ref white);
                CFont.PrintString(0.05f, 0.09f, "dibujado on-screen OK");
            } catch (Exception ex) { Console.WriteLine("OnDraw error: " + ex.Message); }
        }

        void TestFaseEBloque5()
        {
            Console.WriteLine("===== FASE E BLOQUE 5 TESTS =====");

            // ---- CRGBA (managed) ----
            try {
                CRGBA c = new CRGBA(0x11, 0x22, 0x33, 0x44);
                Console.WriteLine($"CRGBA: {c} ToInt=0x{c.ToInt():X8} ToIntARGB=0x{c.ToIntARGB():X8} size={Marshal.SizeOf(typeof(CRGBA))}");
                CRGBA c2 = new CRGBA(0x44332211u);
                Console.WriteLine($"  from uint 0x44332211 -> {c2}");
            } catch (Exception ex) { Console.WriteLine($"CRGBA error: {ex.Message}"); }

            // ---- CScreen ----
            try {
                Console.WriteLine($"CScreen: {CScreen.Width}x{CScreen.Height} (max {CScreen.MaximumWidth}x{CScreen.MaximumHeight}) center=({CScreen.CenterX},{CScreen.CenterY})");
            } catch (Exception ex) { Console.WriteLine($"CScreen error: {ex.Message}"); }

            // ---- CText / GXT ----
            try {
                CText t = CText.TheText;
                CKeyArray ka = t.KeyArray;
                Console.WriteLine($"CText.TheText @0x{t.BaseAddress:X}: keys={ka.Count} entries@0x{ka.Entries.ToInt32():X} data.numChars={t.Data.NumChars} encoding={t.Encoding}");
                for (int i = 0; i < Math.Min(8, ka.Count); i++) {
                    CKeyEntry e = ka[i];
                    if (e == null) continue;
                    string txt = e.Text ?? "<null>";
                    if (txt.Length > 40) txt = txt.Substring(0, 40) + "...";
                    Console.WriteLine($"  key[{i}] '{e.Key}' = '{txt}'");
                }
                if (ka.Count > 0) {
                    string k0 = ka[0].Key;
                    string v0 = t.Get(k0) ?? "<null>";
                    if (v0.Length > 40) v0 = v0.Substring(0, 40) + "...";
                    Console.WriteLine($"  Get('{k0}') -> '{v0}'");
                }
            } catch (Exception ex) { Console.WriteLine($"CText error: {ex.Message}"); }

            // ---- CFont.Details / RenderState ----
            try {
                CFontDetails d = CFont.Details;
                Console.WriteLine($"CFont.Details @0x{d.BaseAddress:X}: color={d.Color} scale=({d.Scale.X:F2},{d.Scale.Y:F2}) alpha={d.Alpha:F2} style={d.FontStyle} propOn={d.PropOn} shadowPos={d.ShadowPos} dropColor={d.DropColor}");
                CFontRenderState rs = CFont.RenderState;
                Console.WriteLine($"CFont.RenderState @0x{rs.BaseAddress:X}: pos=({rs.TextPosX:F1},{rs.TextPosY:F1}) size=({rs.TextSizeX:F2},{rs.TextSizeY:F2}) color={rs.Color} style={rs.FontStyle}");
            } catch (Exception ex) { Console.WriteLine($"CFont error: {ex.Message}"); }

            // ---- CFont.GetStringWidth ----
            try {
                float w = CFont.GetStringWidth("GTASDK", false);
                Console.WriteLine($"CFont.GetStringWidth('GTASDK',false)={w:F2}");
            } catch (Exception ex) { Console.WriteLine($"GetStringWidth error: {ex.Message}"); }

            // ---- CSprite2d globales ----
            try {
                Console.WriteLine($"CSprite2d: nearScreenZ={CSprite2d.NearScreenZ:F4} recipNearClip={CSprite2d.RecipNearClip:F6} nextBufferIndex={CSprite2d.NextBufferIndex} nextBufferVertex={CSprite2d.NextBufferVertex} vertices@0x{CSprite2d.Vertices.ToInt32():X}");
            } catch (Exception ex) { Console.WriteLine($"CSprite2d error: {ex.Message}"); }

            // ---- CMenuManager ----
            try {
                CMenuManager mm = CMenuManager.FrontEndMenuManager;
                Console.WriteLine($"CMenuManager @0x{mm.BaseAddress:X}: active={mm.MenuActive} page={mm.CurrentMenuPage} gameNotLoaded={mm.GameNotLoaded} lang={mm.PrefsLanguage} videoMode={mm.PrefsVideoMode}/{mm.DisplayVideoMode} hud={mm.PrefsShowHud} subtitles={mm.PrefsShowSubtitles} sfx={mm.PrefsSfxVolume} music={mm.PrefsMusicVolume}");
            } catch (Exception ex) { Console.WriteLine($"CMenuManager error: {ex.Message}"); }

            // ---- Tamaños ----
            try {
                Console.WriteLine($"sizes: CRGBA={Marshal.SizeOf(typeof(CRGBA)):X} CFontDetails=0x{CFontDetails._Size:X} CFontRenderState=0x{CFontRenderState._Size:X} CKeyEntry=0x{CKeyEntry._Size:X} CKeyArray=0x{CKeyArray._Size:X} CData=0x{CData._Size:X} CText=0x{CText._Size:X} CSprite2d=0x{CSprite2d._Size:X}");
            } catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            _drawBloque5Text = !_drawBloque5Text;
            Console.WriteLine($"  (dibujado on-screen CFont: {(_drawBloque5Text ? "ON" : "OFF")})");

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque2()
        {
            Console.WriteLine("===== FASE E BLOQUE 2 TESTS =====");

            // CPopulation (ya generado)
            try {
                Console.WriteLine($"CPopulation: totalPeds={CPopulation.TotalPeds} civ={CPopulation.TotalCivPeds} gang={CPopulation.TotalGangPeds} max={CPopulation.MaxNumberOfPedsInUse} density={CPopulation.PedDensityMultiplier:F2}");
                Console.WriteLine($"  NumCivMale={CPopulation.NumCivMale} NumCivFemale={CPopulation.NumCivFemale} NumCop={CPopulation.NumCop}");
                Console.WriteLine($"  IsMale(7)={CPopulation.IsMale(7)} IsFemale(7)={CPopulation.IsFemale(7)}");
            } catch (Exception ex) { Console.WriteLine($"CPopulation error: {ex.Message}"); }

            // CPedStats
            try {
                Console.WriteLine($"CPedStats raw[0]=0x{Memory.ReadInt32(0x938828):X} raw[1]=0x{Memory.ReadInt32(0x93882C):X}");
                var ps = CPedStats.GetByIndex(0);
                if (ps != null)
                    Console.WriteLine($"CPedStats[0]: personality={ps.Personality} name='{ps.Name}' flee={ps.FleeDistance} fear={ps.Fear} temper={ps.Temper} attack={ps.AttackStrength}");
                else Console.WriteLine("CPedStats[0]=null");
                var ps1 = CPedStats.GetByIndex(1);
                if (ps1 != null)
                    Console.WriteLine($"CPedStats[1]: personality={ps1.Personality} name='{ps1.Name}' flee={ps1.FleeDistance} fear={ps1.Fear}");
            } catch (Exception ex) { Console.WriteLine($"CPedStats error: {ex.Message}"); }

            // CPedType
            try {
                Console.WriteLine($"CPedType raw[0]=0x{Memory.ReadInt32(0xA0DA64):X} raw[1]=0x{Memory.ReadInt32(0xA0DA68):X}");
                var pt = CPedType.GetByIndex(0);
                if (pt != null)
                    Console.WriteLine($"CPedType[0]: type=0x{pt.Type:X} threat=0x{pt.Threat:X} avoid=0x{pt.Avoid:X}");
                else Console.WriteLine("CPedType[0]=null");
                var pt1 = CPedType.GetByIndex(1);
                if (pt1 != null)
                    Console.WriteLine($"CPedType[1]: type=0x{pt1.Type:X} threat=0x{pt1.Threat:X}");
            } catch (Exception ex) { Console.WriteLine($"CPedType error: {ex.Message}"); }

            // CCarCtrl
            try {
                Console.WriteLine($"CCarCtrl: ChoosePoliceCarModel={CCarCtrl.ChoosePoliceCarModel()} ChooseCarModel(0)={CCarCtrl.ChooseCarModel(0)}");
            } catch (Exception ex) { Console.WriteLine($"CCarCtrl error: {ex.Message}"); }

            // CPedPlacement
            try {
                var pos = CPed.FindPlayerPed().Placement.pos;
                bool ok = CPedPlacement.FindZCoorForPed(ref pos);
                Console.WriteLine($"CPedPlacement.FindZCoorForPed: {ok} Z={pos.Z:F2}");
            } catch (Exception ex) { Console.WriteLine($"CPedPlacement error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque3()
        {
            Console.WriteLine("===== FASE E BLOQUE 3 TESTS =====");

            // CModelInfo básico
            try {
                Console.WriteLine($"CModelInfo: count={CModelInfo.ModelInfoCount} ptrs@0x{CModelInfo.ModelInfoPtrsAddress:X}");
                var mi0 = CModelInfo.GetModelInfo(0);
                if (mi0 != null)
                    Console.WriteLine($"  model[0]: name='{mi0.Name}' type={mi0.ModelType} refCount={mi0.RefCount} txd={mi0.TxdIndex} colModel=0x{mi0.ColModel.ToInt32():X}");
                else Console.WriteLine("  model[0]=null");
                var mi7 = CModelInfo.GetModelInfo(7);
                if (mi7 != null)
                    Console.WriteLine($"  model[7]: name='{mi7.Name}' type={mi7.ModelType} refCount={mi7.RefCount}");
            } catch (Exception ex) { Console.WriteLine($"CModelInfo error: {ex.Message}"); }

            // Predicados de tipo
            try {
                Console.WriteLine($"  IsPedModel(0)={CModelInfo.IsPedModel(0)} IsVehicleModel(0)={CModelInfo.IsVehicleModel(0)}");
                Console.WriteLine($"  IsPedModel(7)={CModelInfo.IsPedModel(7)} IsVehicleModel(7)={CModelInfo.IsVehicleModel(7)}");
                Console.WriteLine($"  IsPedModel(232)={CModelInfo.IsPedModel(232)} IsVehicleModel(232)={CModelInfo.IsVehicleModel(232)}");
                Console.WriteLine($"  GetVehicleModelType(232)={CModelInfo.GetVehicleModelType(232)} IsCarModel={CModelInfo.IsCarModel(232)} IsBikeModel={CModelInfo.IsBikeModel(232)} IsBoatModel={CModelInfo.IsBoatModel(232)}");
            } catch (Exception ex) { Console.WriteLine($"CModelInfo predicates error: {ex.Message}"); }

            // CVehicleModelInfo de un coche conocido
            try {
                var vmi = CModelInfo.GetModelInfo(232) as CVehicleModelInfo;
                if (vmi != null)
                    Console.WriteLine($"  CVehicleModelInfo(232): gameName='{vmi.GameName}' type={vmi.VehicleType} wheelSize={vmi.WheelSize:F2} doors={vmi.NumDoors} class={vmi.VehicleClass} handling={vmi.HandlingId}");
                else Console.WriteLine("  CVehicleModelInfo(232)=null");
            } catch (Exception ex) { Console.WriteLine($"CVehicleModelInfo error: {ex.Message}"); }

            // Búsqueda por nombre
            try {
                int id;
                var byName = CModelInfo.GetModelInfo("landstal", out id);
                Console.WriteLine($"  GetModelInfo('landstal') -> {(byName != null ? $"id={id} type={byName.ModelType}" : "null")}");
            } catch (Exception ex) { Console.WriteLine($"GetModelInfo(name) error: {ex.Message}"); }

            // FindNextModel
            try {
                Console.WriteLine($"  FindNextModel(PED,0)={CModelInfo.FindNextModel(eModelInfoType.MODEL_INFO_PED, 0)} FindNextModel(VEHICLE,0)={CModelInfo.FindNextModel(eModelInfoType.MODEL_INFO_VEHICLE, 0)}");
            } catch (Exception ex) { Console.WriteLine($"FindNextModel error: {ex.Message}"); }

            // Stores (m_nCount de cada CStore)
            try {
                Console.WriteLine($"  stores: clump={Memory.ReadUInt32(CModelInfo.ClumpModelStoreAddress)} ped={Memory.ReadUInt32(CModelInfo.PedModelStoreAddress)} simple={Memory.ReadUInt32(CModelInfo.SimpleModelStoreAddress)} time={Memory.ReadUInt32(CModelInfo.TimeModelStoreAddress)} vehicle={Memory.ReadUInt32(CModelInfo.VehicleModelStoreAddress)} weapon={Memory.ReadUInt32(CModelInfo.WeaponModelStoreAddress)}");
            } catch (Exception ex) { Console.WriteLine($"stores error: {ex.Message}"); }

            // CTxdStore
            try {
                int slot = CTxdStore.FindTxdSlot("generic");
                Console.WriteLine($"  CTxdStore: pool@0x{CTxdStore.TxdPoolAddress:X} size={CTxdStore.TxdPoolSize} FindTxdSlot('generic')={slot}");
                var txd = CTxdStore.GetTxd(slot);
                if (txd != null)
                    Console.WriteLine($"  TxdDef[{slot}]: name='{txd.Name}' refCount={txd.RefCount} rwDict=0x{txd.RwDictionary.ToInt32():X}");
                Console.WriteLine($"  GetNumRefs(slot {slot})={CTxdStore.GetNumRefs(slot)}");
            } catch (Exception ex) { Console.WriteLine($"CTxdStore error: {ex.Message}"); }

            // CRenderer
            try {
                Console.WriteLine($"CRenderer: visibleEntities={CRenderer.NoOfVisibleEntities} ptrs@0x{CRenderer.VisibleEntityPtrsAddress:X}");
                var e = CRenderer.GetVisibleEntity(0);
                if (e != null) Console.WriteLine($"  visible[0] base=0x{e.BaseAddress:X} model={e.ModelIndex}");
            } catch (Exception ex) { Console.WriteLine($"CRenderer error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque4()
        {
            Console.WriteLine("===== FASE E BLOQUE 4 TESTS ===== [build v2: bool-marshal-fix]");

            var player = CPed.FindPlayerPed();
            CVector ppos = player.Placement.pos;
            Console.WriteLine($"player pos = ({ppos.X:F2},{ppos.Y:F2},{ppos.Z:F2})");

            // ---- CScene ----
            try {
                var scene = CScene.Scene;
                Console.WriteLine($"CScene: world=0x{scene.World.ToInt32():X} camera=0x{scene.Camera.ToInt32():X}");
            } catch (Exception ex) { Console.WriteLine($"CScene error: {ex.Message}"); }

            // ---- CColModel (vía el colmodel de un modelo cargado) ----
            try {
                var mi = CModelInfo.GetModelInfo(0); // player model
                IntPtr col = mi != null ? mi.ColModel : IntPtr.Zero;
                Console.WriteLine($"CModelInfo(0).ColModel = 0x{col.ToInt32():X}");
                if (col != IntPtr.Zero) {
                    var cm = new CColModel(col);
                    var bs = cm.BoundSphere;
                    var bb = cm.BoundBox;
                    Console.WriteLine($"CColModel: loaded={cm.Loaded} spheres={cm.NumSpheres} boxes={cm.NumBoxes} tris={cm.NumTriangles} lines={cm.NumLines} colStore={cm.ColStoreIndex}");
                    Console.WriteLine($"  boundSphere: r={bs.m_fRadius:F3} c=({bs.m_vecCenter.X:F2},{bs.m_vecCenter.Y:F2},{bs.m_vecCenter.Z:F2})");
                    Console.WriteLine($"  boundBox: min=({bb.m_vecMin.X:F2},{bb.m_vecMin.Y:F2},{bb.m_vecMin.Z:F2}) max=({bb.m_vecMax.X:F2},{bb.m_vecMax.Y:F2},{bb.m_vecMax.Z:F2})");
                    Console.WriteLine($"  spheresPtr=0x{cm.SpheresPtr.ToInt32():X} boxesPtr=0x{cm.BoxesPtr.ToInt32():X} vertsPtr=0x{cm.VerticesPtr.ToInt32():X} triPlanesPtr=0x{cm.TrianglePlanesPtr.ToInt32():X}");
                    // OJO: CColModel::GetLinkPtr (0x416A70) DESREFERENCIA m_pTrianglePlanes (0x48);
                    // con null → AV no capturable. No se llama aquí a propósito.
                }
            } catch (Exception ex) { Console.WriteLine($"CColModel error: {ex.Message}"); }

            // ---- CPathFind ----
            try {
                var paths = CPathFind.ThePaths;
                var n0 = paths.GetNode(0);
                var p0 = n0.GetPosition();
                Console.WriteLine($"CPathFind.ThePaths @0x{paths.BaseAddress:X} nodes={CPathFind.NodeCount}");
                Console.WriteLine($"  node[0]: data1=0x{n0.m_wPathData1:X} data2=0x{n0.m_wPathData2:X} pos=({p0.X:F1},{p0.Y:F1},{p0.Z:F1})");
                int nid = paths.FindNodeClosestToCoors(ppos, 0, 30.0f, false, false, false, false);
                Console.WriteLine($"  FindNodeClosestToCoors(player,0,30) = {nid}");
            } catch (Exception ex) { Console.WriteLine($"CPathFind error: {ex.Message}"); }

            // ---- CRadar ----
            try {
                Console.WriteLine($"CRadar: cachedCos={CRadar.CachedCos:F3} cachedSin={CRadar.CachedSin:F3} range={CRadar.RadarRange:F1} origin=({CRadar.RadarOrigin.X:F1},{CRadar.RadarOrigin.Y:F1}) legendCounter={CRadar.MapLegendCounter}");
                var tr = CRadar.GetTrace(0);
                Console.WriteLine($"  trace[0]: colour={tr.m_nColour} type={tr.m_nBlipType} inUse={tr.m_bInUse} pos=({tr.m_vecPos.X:F1},{tr.m_vecPos.Y:F1},{tr.m_vecPos.Z:F1})");
                Console.WriteLine($"  GetRadarTraceColour(RED,false)=0x{CRadar.GetRadarTraceColour((uint)eBlipColour.BLIP_COLOUR_RED, false):X8}");
                var world = new CVector2D(ppos.X, ppos.Y);
                CVector2D radar, back;
                CRadar.TransformRealWorldPointToRadarSpace(out radar, world);
                CRadar.TransformRadarPointToRealWorldSpace(out back, radar);
                Console.WriteLine($"  transform round-trip: world=({world.X:F1},{world.Y:F1}) radar=({radar.X:F3},{radar.Y:F3}) back=({back.X:F1},{back.Y:F1})");
            } catch (Exception ex) { Console.WriteLine($"CRadar error: {ex.Message}"); }

            // ---- CTheZones / CZone / CZoneInfo ----
            // CZone mide 0x38 (NO 0x20): name[8] + 6 float (bounds 0x8..0x1C) + extras.
            // Las 3 arrays de CZone (nav 0x94B990, info 0x862508, mapa 0x78BD20) usan stride 0x38;
            // el array de CZoneInfo (0x7FA370) usa stride 0x44. Ver AGENTS.md.
            try {
                Console.WriteLine($"CTheZones: level={CTheZones.CurrLevel} mapZones={CTheZones.TotalNumberOfMapZones} infoZones={CTheZones.TotalNumberOfInfoZones} navZones={CTheZones.TotalNumberOfNavigationZones} audioZones={CTheZones.NumberOfAudioZones}");
                var nav0 = CTheZones.GetNavigationZoneByIndex(0);
                Console.WriteLine($"  navZone[0] @0x{nav0.BaseAddress:X}: name='{nav0.Name}' type={nav0.Flags} box=({nav0.X1:F1},{nav0.Y1:F1},{nav0.Z1:F1})-({nav0.X2:F1},{nav0.Y2:F1},{nav0.Z2:F1}) infoIdx={nav0.ZoneInfoIndex}/{nav0.ZoneInfoIndex2}");
                var nav1 = CTheZones.GetNavigationZone(1);
                Console.WriteLine($"  GetNavigationZone(1) @0x{nav1.BaseAddress:X}: name='{nav1.Name}' box=({nav1.X1:F1},{nav1.Y1:F1},{nav1.Z1:F1})-({nav1.X2:F1},{nav1.Y2:F1},{nav1.Z2:F1})");
                var info0 = CTheZones.GetInfoZoneByIndex(0);
                Console.WriteLine($"  infoZone[0] @0x{info0.BaseAddress:X}: name='{info0.Name}' type={info0.Flags} box=({info0.X1:F1},{info0.Y1:F1},{info0.Z1:F1})-({info0.X2:F1},{info0.Y2:F1},{info0.Z2:F1})");
                short byLabel = CTheZones.FindZoneByLabelAndReturnIndex("BEACH", eZoneType.ZONE_NAVIG);
                Console.WriteLine($"  FindZoneByLabelAndReturnIndex('BEACH', NAVIG)={byLabel}");
                var lvl = CTheZones.GetLevelFromPosition(ref ppos);
                Console.WriteLine($"  GetLevelFromPosition(player)={lvl}");
                var ziHere = CTheZones.GetZoneInfo(ref ppos, 1);
                Console.WriteLine($"  GetZoneInfo(player,1)={(ziHere != null ? "CZoneInfo @0x" + ziHere.BaseAddress.ToString("X") + " carDensity=" + ziHere.CarDensity + " pedDensity=" + ziHere.PedDensity : "null")}");
                bool inside = CTheZones.PointLiesWithinZone(ref ppos, nav0);
                bool managedInside = ppos.X >= nav0.X1 && ppos.X <= nav0.X2
                                  && ppos.Y >= nav0.Y1 && ppos.Y <= nav0.Y2
                                  && ppos.Z >= nav0.Z1 && ppos.Z <= nav0.Z2;
                Console.WriteLine($"  PointLiesWithinZone(player, navZone[0])={inside}  (managed={managedInside}; px={ppos.X:F1} navX=[{nav0.X1:F1},{nav0.X2:F1}])");

                // Prueba DEFINITIVA del fix de marshaling de bool (regla dura 14): se recorre
                // TODAS las zonas de navegación comparando el retorno nativo con el cálculo
                // managed. Si el fix funciona, "mismatches" debe ser 0 y solo unas pocas zonas
                // deben contener al jugador (las que NO lo contienen devuelven False -> si el
                // bug de BOOL-4-bytes siguiera, aqui saldrian mismatches).
                int mism = 0, natN = 0, manN = 0;
                string hit = "";
                for (int i = 0; i < CTheZones.TotalNumberOfNavigationZones; i++) {
                    var z = CTheZones.GetNavigationZoneByIndex(i);
                    bool nat = CTheZones.PointLiesWithinZone(ref ppos, z);
                    bool man = ppos.X >= z.X1 && ppos.X <= z.X2
                            && ppos.Y >= z.Y1 && ppos.Y <= z.Y2
                            && ppos.Z >= z.Z1 && ppos.Z <= z.Z2;
                    if (nat) { natN++; hit += z.Name + " "; }
                    if (man) manN++;
                    if (nat != man) { mism++; Console.WriteLine($"  MISMATCH nav[{i}] '{z.Name}' native={nat} managed={man}"); }
                }
                Console.WriteLine($"  nav zones containing player: native={natN} managed={manN} mismatches={mism} [{hit.Trim()}]");
                IntPtr zi = Memory.AllocateZeroed(0x44);
                var czInfo = new CZoneInfo(zi);
                short r = CTheZones.GetZoneInfoForTimeOfDay(ref ppos, czInfo);
                Console.WriteLine($"  GetZoneInfoForTimeOfDay(player)={r} carDensity={czInfo.CarDensity} pedDensity={czInfo.PedDensity}");
            } catch (Exception ex) { Console.WriteLine($"CTheZones error: {ex.Message}"); }

            // ---- Verificación de tamaños (layout) ----
            try {
                Console.WriteLine($"sizes: CSphere={Marshal.SizeOf(typeof(CSphere)):X} CBox={Marshal.SizeOf(typeof(CBox)):X} CColSphere={Marshal.SizeOf(typeof(CColSphere)):X} CColBox={Marshal.SizeOf(typeof(CColBox)):X} CColPoint={Marshal.SizeOf(typeof(CColPoint)):X} CColLine={Marshal.SizeOf(typeof(CColLine)):X}");
                Console.WriteLine($"sizes: CPathNode={Marshal.SizeOf(typeof(CPathNode)):X} CNodeAddress={Marshal.SizeOf(typeof(CNodeAddress)):X} CCarPathLinkAddress={Marshal.SizeOf(typeof(CCarPathLinkAddress)):X} tRadarTrace={Marshal.SizeOf(typeof(tRadarTrace)):X} CVector={Marshal.SizeOf(typeof(CVector)):X}");
                Console.WriteLine($"sizes(const): CZone=0x{CTheZones.ZoneSize:X} CZoneInfo=0x{CTheZones.ZoneInfoSize:X}");
            } catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque1()
        {
            Console.WriteLine("===== FASE E BLOQUE 1 TESTS =====");

            // CTimer
            try {
                Console.WriteLine($"CTimer: ms={CTimer.TimeInMilliseconds} frame={CTimer.FrameCounter} dt={CTimer.TimeStep:F4} ts={CTimer.TimeScale:F2} paused={CTimer.IsPaused}");
            } catch (Exception ex) { Console.WriteLine($"CTimer error: {ex.Message}"); }

            // CCamera + CCam
            try {
                var cam = CCamera.TheCamera;
                var cpos = cam.GetGameCamPosition();
                Console.WriteLine($"CCamera: FOV_Wide={cam.FOV_Wide_Screen:F2} activeCam={cam.ActiveCamIndex} fading={cam.Fading} camPos=({cpos.X:F2},{cpos.Y:F2},{cpos.Z:F2})");
                var ac = cam.ActiveCam;
                Console.WriteLine($"  CCam: mode={ac.CamMode} fov={ac.FOV:F2} dist={ac.Distance:F2} src=({ac.Source.X:F2},{ac.Source.Y:F2},{ac.Source.Z:F2})");
            } catch (Exception ex) { Console.WriteLine($"CCamera error: {ex.Message}"); }

            // CPlayerPed + CPlayerInfo + CWanted
            try {
                var pp = new CPlayerPed(CPed.FindPlayerPed().BaseAddress);
                var info = pp.GetPlayerInfo();
                Console.WriteLine($"CPlayerPed: wanted={pp.GetWantedLevel()} moveSpeed={pp.MoveSpeed:F2} stamina={pp.CurrentStamina:F1} slot={pp.SelectedWepSlot}");
                if (info != null)
                    Console.WriteLine($"CPlayerInfo: money=${info.Money} state={info.PlayerState} skin='{info.SkinName}' maxHealth={info.MaxHealth} sprint={info.InfiniteSprint}");
                var w = pp.Wanted;
                if (w != null) Console.WriteLine($"CWanted: level={w.WantedLevel} chaos={w.ChaosLevel}");
            } catch (Exception ex) { Console.WriteLine($"CPlayerPed error: {ex.Message}"); }

            // CWeaponInfo
            try {
                var wi = CWeaponInfo.GetWeaponInfo(eWeaponType.WEAPONTYPE_PYTHON);
                if (wi != null)
                    Console.WriteLine($"CWeaponInfo(PYTHON): fire={wi.WeaponFire} range={wi.Range} damage={wi.Damage} slot={wi.WeaponSlot} model={wi.ModelId}");
            } catch (Exception ex) { Console.WriteLine($"CWeaponInfo error: {ex.Message}"); }

            // CObject
            try {
                Console.WriteLine($"CObject.NoTempObjects={CObject.NoTempObjects}");
            } catch (Exception ex) { Console.WriteLine($"CObject error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseDScripting()
        {
            Console.WriteLine("===== FASE D TESTS =====");

            // 1. GlobalVar read/write
            try {
                int g = CTheScripts.Globals(0x10);
                CTheScripts.Globals(0x10, g + 1);
                Console.WriteLine($"GlobalVar[0x10]: {g} -> {CTheScripts.Globals(0x10)}");
            } catch (Exception ex) { Console.WriteLine($"GlobalVar error: {ex.Message}"); }

            // 2. LocalVar via CTheScripts (using our private script)
            try {
                var result = Scripting.Invoke((short)ScriptCommands.SET_LVAR_INT, new LocalVar(0), 42);
                Console.WriteLine($"SET_LVAR_INT LocalVar[0]=42: cond={result.ConditionResult}");
            } catch (Exception ex) { Console.WriteLine($"LocalVar SET error: {ex.Message}"); }

            // 3. ScriptString with PRINT_NOW (shows on screen)
            try {
                var res = Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString("FASE D OK"), 2000);
                Console.WriteLine($"PRINT_NOW with ScriptString: cond={res.ConditionResult}");
            } catch (Exception ex) { Console.WriteLine($"ScriptString error: {ex.Message}"); }

            // 4. Command.CallResult (typed) with output param
            try {
                var res = _scripting[ScriptCommands.GET_PLAYER_CHAR].CallResult(new LocalVar(1));
                Console.WriteLine($"GET_PLAYER_CHAR -> LocalVar[1]: cond={res.ConditionResult}, outputs={res.OutputParams.Count}");
                if (res.OutputParams.Count > 0)
                    Console.WriteLine($"  Output[0] = {res.OutputParams[0].IntValue}");
            } catch (Exception ex) { Console.WriteLine($"CallResult error: {ex.Message}"); }

            // 5. CTheScripts.ActiveScripts enumeration
            try {
                int count = 0;
                foreach (var s in CTheScripts.ActiveScripts()) {
                    count++;
                    if (count <= 3)
                        Console.WriteLine($"  Active script: name='{s.Name}' IP=0x{s.IP:X}");
                }
                Console.WriteLine($"ActiveScripts count: {count} (ActiveScriptCount={CTheScripts.ActiveScriptCount})");
            } catch (Exception ex) { Console.WriteLine($"ActiveScripts error: {ex.Message}"); }

            // 6. StartNewScript test (start at a known safe offset - just verify it doesn't crash)
            try {
                var ns = CTheScripts.StartNewScript(0x1000);
                Console.WriteLine($"StartNewScript(0x1000) returned: {(ns != null ? "script" : "null")}");
            } catch (Exception ex) { Console.WriteLine($"StartNewScript error: {ex.Message}"); }

            // 7. CTheScripts.GlobalsFloat test
            try {
                CTheScripts.GlobalsFloat(0x20, 3.14159f);
                float f = CTheScripts.GlobalsFloat(0x20);
                Console.WriteLine($"GlobalsFloat[0x20]: {f}");
            } catch (Exception ex) { Console.WriteLine($"GlobalsFloat error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }
    }

}