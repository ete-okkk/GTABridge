using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CReplay wrapper (Vice City 1.0 EN). Everything is static.
    /// Global <c>Mode</c> @ <b>0xA10AF6</b> (verified: <c>COnscreenTimer::Process</c> 0x434B90 compares it with 1).
    /// </summary>
    public static class CReplay
    {
        public const int ModeAddress = 0xA10AF6;

        public static sbyte Mode { get => (sbyte)Memory.ReadByte(ModeAddress); set => Memory.WriteByte(ModeAddress, (byte)value); }
    }
}
