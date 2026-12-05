using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CStoredCollPoly wrapper (Vice City 1.0 EN). Size: <b>0x28</b>.
    /// Triángulo de colisión guardado. Layout verificado contra plugin-sdk (CStoredCollPoly.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CStoredCollPoly
    {
        public const uint _Size = 0x28;

        public CVector Vertex0;     // 0x0
        public CVector Vertex1;     // 0xC
        public CVector Vertex2;     // 0x18
        public bool IsActual;       // 0x24
        private byte _pad25;        // 0x25
        private byte _pad26;        // 0x26
        private byte _pad27;        // 0x27
    }
}
