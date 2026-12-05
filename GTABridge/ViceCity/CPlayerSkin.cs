using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPlayerSkinData wrapper (Vice City 1.0 EN). Size: <b>0x308</b>.
    /// Expuesta como clase con <c>BaseAddress</c> porque contiene buffers de 256 chars.
    /// </summary>
    public class CPlayerSkinData
    {
        public const uint _Size = 0x308;

        public int BaseAddress;
        public CPlayerSkinData(IntPtr address) => BaseAddress = address.ToInt32();
        public CPlayerSkinData(int address) => BaseAddress = address;

        public int SkinId
        {
            get => Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value);
        }
        public string SkinNameDisplayed => Memory.ReadString(BaseAddress + 0x4, 256);
        public string SkinNameOriginal => Memory.ReadString(BaseAddress + 0x104, 256);
        public string DateInfo => Memory.ReadString(BaseAddress + 0x204, 256);
        public IntPtr NextSkin
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x304);
            set => Memory.WriteInt32(BaseAddress + 0x304, value.ToInt32());
        }
    }

    /// <summary>
    /// CPlayerSkin wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Globales `m_txdSlot` @ <b>0x978608</b>, `gpPlayerClump` @ <b>0x786D50</b>.
    /// Direcciones verificadas contra plugin-sdk (CPlayerSkin.h/.cpp) y el binario.
    /// </summary>
    public static class CPlayerSkin
    {
        public const int TxdSlotAddress = 0x978608;
        public const int PlayerClumpAddress = 0x786D50;

        public static int TxdSlot
        {
            get => Memory.ReadInt32(TxdSlotAddress);
            set => Memory.WriteInt32(TxdSlotAddress, value);
        }

        /// <summary>gpPlayerClump (RpClump*) @ 0x786D50.</summary>
        public static IntPtr PlayerClump
        {
            get => (IntPtr)Memory.ReadInt32(PlayerClumpAddress);
            set => Memory.WriteInt32(PlayerClumpAddress, value.ToInt32());
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _StrIntFn(IntPtr str);

        /// <summary>CPlayerSkin::BeginFrontendSkinEdit — 0x627D10.</summary>
        public static void BeginFrontendSkinEdit() => Memory.CallFunction<_VoidFn>(0x627D10)();
        /// <summary>CPlayerSkin::EndFrontendSkinEdit — 0x627CE0.</summary>
        public static void EndFrontendSkinEdit() => Memory.CallFunction<_VoidFn>(0x627CE0)();
        /// <summary>CPlayerSkin::Initialise — 0x627FB0.</summary>
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x627FB0)();
        /// <summary>CPlayerSkin::RenderFrontendSkinEdit — 0x627BC0.</summary>
        public static void RenderFrontendSkinEdit() => Memory.CallFunction<_VoidFn>(0x627BC0)();
        /// <summary>CPlayerSkin::Shutdown — 0x627FA0.</summary>
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x627FA0)();

        /// <summary>CPlayerSkin::GetSkinTexture — 0x627E60 (usa buffer nativo persistente, regla 10).</summary>
        public static int GetSkinTexture(string skinName)
        {
            IntPtr buf = Memory.Allocate((uint)(skinName.Length + 1));
            Memory.WriteString(buf.ToInt32(), skinName, (uint)(skinName.Length + 1));
            return Memory.CallFunction<_StrIntFn>(0x627E60)(buf);
        }
    }
}
