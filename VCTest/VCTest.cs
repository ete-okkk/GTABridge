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
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 11, animacion/cutscene).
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
        //  Bloque 11 - Animacion / cutscene (AnimBlendFrameData, AnimAssociationData,
        //  CAnimationStyleDescriptor, CAnimBlendAssocGroup, CAnimBlendClumpData,
        //  CCutsceneMgr, CCutsceneObject)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 11 (animacion/cutscene) TESTS =====");

            // ---- Tamanos ----
            try
            {
                Console.WriteLine($"sizes: AnimBlendFrameData=0x{Marshal.SizeOf(typeof(AnimBlendFrameData)):X} AnimAssociationData=0x{Marshal.SizeOf(typeof(AnimAssociationData)):X} CAnimationStyleDescriptor=0x{Marshal.SizeOf(typeof(CAnimationStyleDescriptor)):X} CAnimBlendAssocGroup=0x{Marshal.SizeOf(typeof(CAnimBlendAssocGroup)):X} CAnimBlendClumpData=0x{Marshal.SizeOf(typeof(CAnimBlendClumpData)):X}  (esperado: 0x18/0x2C/0x18/0x14/0x14)");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- Layout: escribir structs y comprobar offsets nativos crudos ----
            try
            {
                int m = Memory.AllocateZeroed(0x40).ToInt32();

                Memory.WriteStruct(m, new AnimBlendFrameData { Flags = 0xAABBCCDD, Offset = new CVector(1f, 2f, 3f), Frame = (IntPtr)0x1234, NodeId = 7 });
                Console.WriteLine($"AnimBlendFrameData: flags@0x0=0x{Memory.ReadUInt32(m + 0x0):X} offX@0x4={Memory.ReadFloat(m + 0x4)} frame@0x10=0x{Memory.ReadInt32(m + 0x10):X} nodeId@0x14={Memory.ReadUInt32(m + 0x14)}");

                Memory.WriteStruct(m, new AnimAssociationData { NumBlendNodes = 3, AnimGroup = 5, BlendAmount = 0.25f, AnimId = 12, Flags = 0x10 });
                Console.WriteLine($"AnimAssociationData: nodes@0x8={Memory.ReadUInt16(m + 0x8)} group@0xA={Memory.ReadUInt16(m + 0xA)} blend@0x14={Memory.ReadFloat(m + 0x14)} animId@0x28={Memory.ReadInt16(m + 0x28)} flags@0x2A=0x{Memory.ReadUInt16(m + 0x2A):X}");

                Memory.WriteStruct(m, new CAnimBlendAssocGroup { AnimBlock = (IntPtr)0xAAAA, Associations = (IntPtr)0xBBBB, NumAnimations = 9, IdOffset = 2, GroupId = 4 });
                Console.WriteLine($"CAnimBlendAssocGroup: animBlock@0x0=0x{Memory.ReadInt32(m + 0x0):X} assoc@0x4=0x{Memory.ReadInt32(m + 0x4):X} num@0x8={Memory.ReadUInt32(m + 0x8)} idOff@0xC={Memory.ReadInt32(m + 0xC)} group@0x10={Memory.ReadInt32(m + 0x10)}");

                Memory.WriteStruct(m, new CAnimationStyleDescriptor { ModelIndex = 130, AnimsCount = 8 });
                Console.WriteLine($"CAnimationStyleDescriptor: modelIdx@0x8={Memory.ReadInt32(m + 0x8)} anims@0xC={Memory.ReadInt32(m + 0xC)}");

                Memory.WriteStruct(m, new CAnimBlendClumpData { NumFrames = 4, PedPositionPtr = (IntPtr)0xDDDD, FramesPtr = (IntPtr)0xCCCC });
                Console.WriteLine($"CAnimBlendClumpData: listNext@0x0=0x{Memory.ReadInt32(m + 0x0):X} numFrames@0x8={Memory.ReadInt32(m + 0x8)} pedPos@0xC=0x{Memory.ReadInt32(m + 0xC):X} frames@0x10=0x{Memory.ReadInt32(m + 0x10):X}");
            }
            catch (Exception ex) { Console.WriteLine($"layout error: {ex.Message}"); }

            // ---- CCutsceneMgr: globales + GetCutsceneTimeInMilliseconds ----
            try
            {
                Console.WriteLine($"CCutsceneMgr: running={CCutsceneMgr.Running} numObjs={CCutsceneMgr.NumCutsceneObjs} objPtr=0x{CCutsceneMgr.CutsceneObjects.ToInt32():X} namePtr=0x{CCutsceneMgr.CutsceneName.ToInt32():X} timeMs={CCutsceneMgr.GetCutsceneTimeInMilliseconds()}");
            }
            catch (Exception ex) { Console.WriteLine($"CCutsceneMgr error: {ex.Message}"); }

            // ---- CCutsceneObject: offsets de los campos nuevos (sobre memoria propia) ----
            try
            {
                int m = Memory.AllocateZeroed(CCutsceneObject._Size).ToInt32();
                var co = new CCutsceneObject(m);
                co.CutsceneShadow = (IntPtr)0x1111;
                co.AttachTo = (IntPtr)0x2222;
                co.AttachmentObject = (IntPtr)0x3333;
                Console.WriteLine($"CCutsceneObject (size 0x{CCutsceneObject._Size:X}): shadow@0x194=0x{Memory.ReadInt32(m + 0x194):X} attachTo@0x198=0x{Memory.ReadInt32(m + 0x198):X} attachObj@0x19C=0x{Memory.ReadInt32(m + 0x19C):X}");
            }
            catch (Exception ex) { Console.WriteLine($"CCutsceneObject error: {ex.Message}"); }

            Console.WriteLine("CCutsceneObject: ctor/CreateShadow NO se invocan (crean sombras/recursos RW)");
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
