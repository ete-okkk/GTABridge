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
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 12, ficheros/config).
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
        //  Bloque 12 - Ficheros / config (CFileMgr, CFileLoader, CIniFile,
        //  CDirectory, C_PcSave, GenericGameStorage, CStore<T>)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 12 (ficheros/config) TESTS =====");

            // ---- Tamanos ----
            try
            {
                Console.WriteLine($"sizes: CDirectory=0x{CDirectory._Size:X} DirectoryInfo=0x{CDirectory.DirectoryInfo._Size:X} C_PcSave=0x{C_PcSave._Size:X}  (esperado: 0xC/0x20/0x4)");
                Console.WriteLine($"marshalled: DirectoryInfo=0x{Marshal.SizeOf(typeof(CDirectory.DirectoryInfo)):X}");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- CFileMgr: globales (dirName / rootDirName) ----
            try
            {
                Console.WriteLine($"CFileMgr: ms_dirName@0x{CFileMgr.DirNameAddress:X} dword=0x{Memory.ReadInt32(CFileMgr.DirNameAddress):X} str=\"{CFileMgr.DirName}\"");
                Console.WriteLine($"CFileMgr: ms_rootDirName@0x{CFileMgr.RootDirNameAddress:X} dword=0x{Memory.ReadInt32(CFileMgr.RootDirNameAddress):X} str=\"{CFileMgr.RootDirName}\"");
            }
            catch (Exception ex) { Console.WriteLine($"CFileMgr globals error: {ex.Message}"); }

            // ---- CFileMgr: round-trip real de fichero (write -> close -> open -> read) ----
            try
            {
                const string tmpName = "gtasdk_fmgr_test.tmp";
                byte[] payload = Encoding.ASCII.GetBytes("GTASDK-FMGR-OK");
                IntPtr wbuf = Memory.AllocateZeroed(64);
                Memory.WriteByteArray(wbuf.ToInt32(), payload);

                int written = -1, read = -1, seekOk = -1, err = -1;
                int fw = CFileMgr.OpenFileForWriting(tmpName);
                Console.WriteLine($"CFileMgr.OpenFileForWriting(\"{tmpName}\") -> handle={fw}");
                if (fw != 0)
                {
                    written = CFileMgr.Write(fw, wbuf, payload.Length);
                    err = CFileMgr.GetErrorReadWrite(fw);
                    CFileMgr.CloseFile(fw);
                }

                int fr = CFileMgr.OpenFile(tmpName, "rb");
                IntPtr rbuf = Memory.AllocateZeroed(64);
                Console.WriteLine($"CFileMgr.OpenFile(\"{tmpName}\",\"rb\") -> handle={fr}");
                if (fr != 0)
                {
                    seekOk = CFileMgr.Seek(fr, 0, 0) ? 1 : 0;
                    read = CFileMgr.Read(fr, rbuf, 64);
                    CFileMgr.CloseFile(fr);
                }
                string got = Memory.ReadString(rbuf.ToInt32(), 32);
                Console.WriteLine($"  written={written} err={err} read={read} seekOk={seekOk} got=\"{got}\"  (esperado: 13 bytes y \"GTASDK-FMGR-OK\")");
                try { System.IO.File.Delete(tmpName); } catch { }
            }
            catch (Exception ex) { Console.WriteLine($"CFileMgr round-trip error: {ex.Message}"); }

            // ---- CDirectory: layout + FindItem sobre memoria propia ----
            try
            {
                int m = Memory.AllocateZeroed(0x40).ToInt32();
                var dir = new CDirectory(m) { Entries = IntPtr.Zero, Capacity = 0, NumEntries = 0 };
                bool found = dir.FindItem("nope", out uint off, out uint sz);
                Console.WriteLine($"CDirectory: entries@0x0=0x{Memory.ReadInt32(m + 0x0):X} cap@0x4={Memory.ReadUInt32(m + 0x4)} num@0x8={Memory.ReadUInt32(m + 0x8)} FindItem(\"nope\")={found} (off={off} size={sz})");

                // Layout de DirectoryInfo por offsets nativos crudos.
                int e = Memory.AllocateZeroed(0x20).ToInt32();
                Memory.WriteUInt32(e + 0x0, 0xAABBCCDD);
                Memory.WriteUInt32(e + 0x4, 0x11223344);
                Memory.WriteByteArray(e + 0x8, Encoding.ASCII.GetBytes("hello\0"));
                var di = Memory.ReadStruct<CDirectory.DirectoryInfo>(e);
                Console.WriteLine($"  DirectoryInfo: offset@0x0=0x{di.Offset:X} size@0x4=0x{di.Size:X} name=\"{di.NameString}\" (raw@0x8=\"{Memory.ReadString(e + 0x8, 24)}\")");
            }
            catch (Exception ex) { Console.WriteLine($"CDirectory error: {ex.Message}"); }

            // ---- C_PcSave + GenericGameStorage ----
            try
            {
                var pc = C_PcSave.Instance;
                Console.WriteLine($"C_PcSave: PcSaveHelper@0x{C_PcSave.InstanceAddress:X} errorCode={pc.ErrorCode} ({(uint)pc.ErrorCode})");

                int m = Memory.AllocateZeroed(C_PcSave._Size).ToInt32();
                var pc2 = new C_PcSave(m);
                pc2.ErrorCode = eSaveStatus.SAVESTATUS_ERR_LOAD_OPEN;
                Console.WriteLine($"  scratch: errorCode@0x0={Memory.ReadUInt32(m + 0x0)} ({pc2.ErrorCode})  (esperado: 4)");

                Console.WriteLine($"GenericGameStorage: b_FoundRecentSavedGameWantToLoad@0x{GenericGameStorage.FoundRecentSavedGameWantToLoadAddress:X}={GenericGameStorage.FoundRecentSavedGameWantToLoad}");
            }
            catch (Exception ex) { Console.WriteLine($"C_PcSave/GenericGameStorage error: {ex.Message}"); }

            // ---- CStore<T> sobre memoria propia ----
            try
            {
                int cap = 3;
                int m = Memory.AllocateZeroed((uint)(CStore<int>.StoreOffset + cap * CStore<int>.ElementSize)).ToInt32();
                var store = new CStore<int>(m, cap);
                store.Clear();
                IntPtr i0 = store.Alloc();
                IntPtr i1 = store.Alloc();
                Console.WriteLine($"CStore<int>: elemSize={CStore<int>.ElementSize} allocPtr@0x0={Memory.ReadInt32(m + 0x0)} i0=+0x{i0.ToInt32() - m:X} i1=+0x{i1.ToInt32() - m:X} (esperado +0x4/+0x8)");
                Console.WriteLine($"  GetIndex(i0)={store.GetIndex(i0)} GetIndex(i1)={store.GetIndex(i1)} GetItem(2)=+0x{store.GetItem(2).ToInt32() - m:X}");
                store.Clear();
                Console.WriteLine($"  tras Clear: allocPtr={store.AllocPtr}");
            }
            catch (Exception ex) { Console.WriteLine($"CStore error: {ex.Message}"); }

            Console.WriteLine("CFileLoader (21 metodos): implementado, NO se invoca (carga ficheros / muta el mundo).");
            Console.WriteLine("CIniFile::LoadIniFile NO se invoca (recarga configuracion).");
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
