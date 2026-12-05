using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPointLight wrapper (Vice City 1.0 EN). Size: <b>0x2C</b>. Data-only
    /// (plugin-sdk lo marca PLUGIN_NO_DEFAULT_CONSTRUCTION).
    /// Layout verificado contra plugin-sdk (CPointLight.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CPointLight
    {
        public const uint _Size = 0x2C;

        public CVector Posn;            // 0x0
        public CVector Direction;       // 0xC
        public float Range;             // 0x18
        public float ColorRed;          // 0x1C
        public float ColorGreen;        // 0x20
        public float ColorBlue;         // 0x24
        public byte Type;               // 0x28
        public byte FogType;            // 0x29
        public bool GenerateShadows;    // 0x2A
        private byte _pad2B;            // 0x2B
    }
}
