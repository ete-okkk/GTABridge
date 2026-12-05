using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CIniFile wrapper (Vice City 1.0 EN). Todo estático (cdecl). Size: <b>0x1</b>.
    /// <para>
    /// plugin-sdk documenta la dirección nominal como <c>0x56D070</c> pero el cuerpo delega en
    /// <c>0x627FE0</c> (verificado en el desensamblado: la función existe en 0x627FE0). Se usa
    /// la dirección del cuerpo real.
    /// </para>
    /// </summary>
    public static class CIniFile
    {
        // --- Direcciones (VC 1.0 EN, cdecl) ---
        public const int LoadIniFileNominalAddress = 0x56D070; // dirección nominal (plugin-sdk comment)
        private const int LoadIniFileAddr = 0x627FE0;          // cuerpo real (plugin-sdk .cpp / desasm)

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        private static readonly _VoidFn _LoadIniFile = Memory.CallFunction<_VoidFn>(LoadIniFileAddr);

        /// <summary>CIniFile::LoadIniFile — 0x627FE0 (side-effects: recarga la configuración).</summary>
        public static void LoadIniFile() => _LoadIniFile();
    }
}
