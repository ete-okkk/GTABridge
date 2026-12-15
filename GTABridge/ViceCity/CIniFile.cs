using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CIniFile wrapper (Vice City 1.0 EN). Everything is static (cdecl). Size: <b>0x1</b>.
    /// <para>
    /// plugin-sdk documents the nominal address as <c>0x56D070</c> but the body delegates to
    /// <c>0x627FE0</c> (verified in the disassembly: the function exists at 0x627FE0). The
    /// address of the real body is used.
    /// </para>
    /// </summary>
    public static class CIniFile
    {
        // --- Addresses (VC 1.0 EN, cdecl) ---
        public const int LoadIniFileNominalAddress = 0x56D070; // nominal address (plugin-sdk comment)
        private const int LoadIniFileAddr = 0x627FE0;          // real body (plugin-sdk .cpp / disasm)

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        private static _VoidFn _LoadIniFileStorage;
        private static _VoidFn _LoadIniFile =>
            _LoadIniFileStorage ?? (_LoadIniFileStorage = Memory.CallFunction<_VoidFn>(LoadIniFileAddr));

        /// <summary>CIniFile::LoadIniFile — 0x627FE0 (side-effects: reloads the configuration).</summary>
        public static void LoadIniFile() => _LoadIniFile();
    }
}
