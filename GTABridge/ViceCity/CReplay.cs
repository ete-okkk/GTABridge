using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CReplay wrapper (Vice City 1.0 EN). Todo estático.
    /// Global <c>Mode</c> @ <b>0xA10AF6</b> (verificado: <c>COnscreenTimer::Process</c> 0x434B90 lo compara con 1).
    /// </summary>
    public static class CReplay
    {
        public const int ModeAddress = 0xA10AF6;

        public static sbyte Mode { get => (sbyte)Memory.ReadByte(ModeAddress); set => Memory.WriteByte(ModeAddress, (byte)value); }
    }
}
