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
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 15, gameplay/mundo).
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
        //  Bloque 15 - Gameplay/mundo (CBuilding, CDummy, CDummyObject, CCopPed,
        //  CEmergencyPed, CPlayerSkin, CGameLogic, CRubbish, CEscalators, CCrane,
        //  CCranes, CStoredCollPoly, COneSheet)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 15 (gameplay/mundo) TESTS =====");

            // ---- Tamanos ----
            try
            {
                Console.WriteLine($"sizes: CBuilding=0x{CBuilding._Size:X} CDummy=0x{CDummy._Size:X} CDummyObject=0x{CDummyObject._Size:X} " +
                    $"CCopPed=0x{CCopPed._Size:X} CEmergencyPed=0x{CEmergencyPed._Size:X} CPlayerSkinData=0x{CPlayerSkinData._Size:X} " +
                    $"COneSheet=0x{COneSheet._Size:X} CStoredCollPoly=0x{CStoredCollPoly._Size:X}  (esperado: 0x64/0x68/0x68/0x62C/0x60C/0x308/0x44/0x28)");
                Console.WriteLine($"marshalled: CStoredCollPoly=0x{Marshal.SizeOf(typeof(CStoredCollPoly)):X} (con bool -> puede diferir)");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- Validadores estaticos (null -> false, sin deref) ----
            try
            {
                Console.WriteLine($"CBuilding.IsBuildingPointerValid(null)={CBuilding.IsBuildingPointerValid(null)}  (esperado False)");
                Console.WriteLine($"CDummy.IsDummyPointerValid(null)={CDummy.IsDummyPointerValid(null)}  (esperado False)");
            }
            catch (Exception ex) { Console.WriteLine($"validators error: {ex.Message}"); }

            // ---- Globales: CEscalators / CPlayerSkin / CRubbish ----
            try
            {
                Console.WriteLine($"CEscalators: NumEscalators@0x{CEscalators.NumEscalatorsAddress:X}={CEscalators.NumEscalators}");
                Console.WriteLine($"CPlayerSkin: m_txdSlot@0x{CPlayerSkin.TxdSlotAddress:X}={CPlayerSkin.TxdSlot} gpPlayerClump@0x{CPlayerSkin.PlayerClumpAddress:X}=0x{CPlayerSkin.PlayerClump.ToInt32():X}");
                Console.WriteLine($"CRubbish: aSheets@0x{CRubbish.SheetsAddress:X} StartMoversList@0x{CRubbish.StartMoversListAddress:X} gpRubbishTexture@0x{CRubbish.RubbishTextureAddress:X} (textura0={Memory.ReadInt32(CRubbish.RubbishTextureAddress)})");
            }
            catch (Exception ex) { Console.WriteLine($"globals error: {ex.Message}"); }

            // ---- CCopPed sobre memoria propia (layout 0x62C) ----
            try
            {
                int m = Memory.AllocateZeroed(CCopPed._Size).ToInt32();
                CCopPed cop = new CCopPed(m);
                cop.Field5F4 = 0x11223344;
                cop.AbseilPos = 1.25f;
                cop.CopType = (uint)eCopType.COP_TYPE_SWAT1;
                cop.ThrowsSpikeTrap = true;
                cop.HeliAbseil = (IntPtr)0x55667788;
                cop.RopeIdentifier = 0xAABBCCDD;
                Console.WriteLine($"CCopPed scratch: f5F4@0x5F4=0x{Memory.ReadInt32(m + 0x5F4):X} abseil@0x604={Memory.ReadFloat(m + 0x604)} " +
                    $"copType@0x608={Memory.ReadUInt32(m + 0x608)} spike@0x60C={Memory.ReadByte(m + 0x60C)} heli@0x610=0x{Memory.ReadInt32(m + 0x610):X} rope@0x614=0x{Memory.ReadUInt32(m + 0x614):X}");
                Console.WriteLine($"  (esperado: 0x11223344/1.25/2/1/0x55667788/0xAABBCCDD)");
            }
            catch (Exception ex) { Console.WriteLine($"CCopPed error: {ex.Message}"); }

            // ---- CEmergencyPed sobre memoria propia (layout 0x60C) ----
            try
            {
                int m = Memory.AllocateZeroed(CEmergencyPed._Size).ToInt32();
                CEmergencyPed em = new CEmergencyPed(m);
                em.Field5F4 = 0x0A0B0C0D;
                em.Field608 = 0x01020304;
                Console.WriteLine($"CEmergencyPed scratch: f5F4@0x5F4=0x{Memory.ReadInt32(m + 0x5F4):X} f608@0x608=0x{Memory.ReadInt32(m + 0x608):X}");
            }
            catch (Exception ex) { Console.WriteLine($"CEmergencyPed error: {ex.Message}"); }

            // ---- CStoredCollPoly (struct) ----
            try
            {
                int m = Memory.AllocateZeroed(CStoredCollPoly._Size).ToInt32();
                var poly = new CStoredCollPoly
                {
                    Vertex0 = new CVector(1, 2, 3),
                    Vertex1 = new CVector(4, 5, 6),
                    Vertex2 = new CVector(7, 8, 9),
                    IsActual = true
                };
                Memory.WriteStruct(m, poly);
                var r = Memory.ReadStruct<CStoredCollPoly>(m);
                Console.WriteLine($"CStoredCollPoly scratch: v0@0x0=({r.Vertex0.X},{r.Vertex0.Y},{r.Vertex0.Z}) v2@0x18=({r.Vertex2.X},{r.Vertex2.Y},{r.Vertex2.Z}) isActual@0x24={Memory.ReadByte(m + 0x24)}");
            }
            catch (Exception ex) { Console.WriteLine($"CStoredCollPoly error: {ex.Message}"); }

            // ---- COneSheet sobre memoria propia (layout 0x44) ----
            try
            {
                int m = Memory.AllocateZeroed(COneSheet._Size).ToInt32();
                COneSheet sh = new COneSheet(m);
                sh.Active = true;
                sh.MovementActive = true;
                sh.Timer = 111;
                sh.Duration = 222;
                sh.Angle = 0.5f;
                sh.Next = (IntPtr)0x11112222;
                Console.WriteLine($"COneSheet scratch: active@0x1C={Memory.ReadByte(m + 0x1C)} moveActive@0x1D={Memory.ReadByte(m + 0x1D)} " +
                    $"timer@0x20={Memory.ReadUInt32(m + 0x20)} dur@0x24={Memory.ReadUInt32(m + 0x24)} angle@0x34={Memory.ReadFloat(m + 0x34)} next@0x3C=0x{Memory.ReadInt32(m + 0x3C):X}");
            }
            catch (Exception ex) { Console.WriteLine($"COneSheet error: {ex.Message}"); }

            // ---- CPlayerSkinData sobre memoria propia (layout 0x308) ----
            try
            {
                int m = Memory.AllocateZeroed(CPlayerSkinData._Size).ToInt32();
                CPlayerSkinData sd = new CPlayerSkinData(m);
                sd.SkinId = 42;
                Memory.WriteString(m + 0x4, "disp", 16);
                Memory.WriteString(m + 0x104, "orig", 16);
                Console.WriteLine($"CPlayerSkinData scratch: skinId@0x0={Memory.ReadInt32(m + 0x0)} nameDisplayed@0x4=\"{sd.SkinNameDisplayed}\" nameOriginal@0x104=\"{sd.SkinNameOriginal}\"");
            }
            catch (Exception ex) { Console.WriteLine($"CPlayerSkinData error: {ex.Message}"); }

            Console.WriteLine("CGameLogic / CCrane / CCranes / CRubbish: implementados; NO se invocan aqui (mutan estado / requieren contexto).");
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
