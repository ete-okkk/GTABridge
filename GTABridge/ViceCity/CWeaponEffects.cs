using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWeaponEffects wrapper (Vice City 1.0 EN). Size: <b>0x1C</b>.
    /// Global instance <c>gCrossHair</c> @ <b>0x9786EC</b>; texture <c>gpCrossHairTex</c> @ <b>0xA0FD40</b>.
    /// Layout verified against plugin-sdk (CWeaponEffects.h) and the binary
    /// (<c>MarkTarget</c> 0x5D5060 writes <c>m_bActive</c>@0x9786EC and <c>m_vecPosn.X</c>@0x9786F0).
    /// </summary>
    public class CWeaponEffects
    {
        public const uint _Size = 0x1C;

        /// <summary>gCrossHair — CWeaponEffects @ 0x9786EC.</summary>
        public const int GlobalAddress = 0x9786EC;
        /// <summary>gpCrossHairTex — RwTexture** @ 0xA0FD40.</summary>
        public const int CrossHairTexAddress = 0xA0FD40;

        public int BaseAddress;

        public CWeaponEffects(IntPtr address) => BaseAddress = address.ToInt32();
        public CWeaponEffects(int address) => BaseAddress = address;

        /// <summary>Global instance gCrossHair.</summary>
        public static CWeaponEffects Global => new CWeaponEffects(GlobalAddress);

        /// <summary>m_bActive @0x0.</summary>
        public bool Active
        {
            get => Memory.Read1bBool(BaseAddress + 0x0);
            set => Memory.Write1bBool(BaseAddress + 0x0, value);
        }

        /// <summary>m_vecPosn @0x4.</summary>
        public CVector Position
        {
            get => Memory.ReadVector(BaseAddress + 0x4);
            set => Memory.WriteVector(BaseAddress + 0x4, value);
        }

        /// <summary>m_Color (CRGBA) @0x10.</summary>
        public CRGBA Color
        {
            get => new CRGBA(Memory.ReadUInt32(BaseAddress + 0x10));
            set => Memory.WriteUInt32(BaseAddress + 0x10, value.ToInt());
        }

        /// <summary>m_fSize @0x14.</summary>
        public float Size
        {
            get => Memory.ReadFloat(BaseAddress + 0x14);
            set => Memory.WriteFloat(BaseAddress + 0x14, value);
        }

        /// <summary>m_fRotation @0x18.</summary>
        public float Rotation
        {
            get => Memory.ReadFloat(BaseAddress + 0x18);
            set => Memory.WriteFloat(BaseAddress + 0x18, value);
        }

        /// <summary>Pointer to the crosshair texture (RwTexture* @ 0xA0FD40).</summary>
        public static IntPtr CrossHairTex => (IntPtr)Memory.ReadInt32(CrossHairTexAddress);

        // --- Functions ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _MarkTargetFn(CVector pos, byte red, byte green, byte blue, byte alpha, float size);

        /// <summary>CWeaponEffects::ClearCrossHair — 0x5D5050.</summary>
        public static void ClearCrossHair() => Memory.CallFunction<_VoidFn>(0x5D5050)();

        /// <summary>CWeaponEffects::Init — 0x5D50B0.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x5D50B0)();

        /// <summary>CWeaponEffects::MarkTarget - 0x5D5060 (<c>CVector</c> by value).</summary>
        public static void MarkTarget(CVector pos, byte red, byte green, byte blue, byte alpha, float size)
            => Memory.CallFunction<_MarkTargetFn>(0x5D5060)(pos, red, green, blue, alpha, size);

        /// <summary>CWeaponEffects::Render — 0x5D4E90.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x5D4E90)();

        /// <summary>CWeaponEffects::Shutdown — 0x5D5090.</summary>
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x5D5090)();

        /// <summary>CWeaponEffects::CWeaponEffects — 0x5D5140 (thiscall).</summary>
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x5D5140)(address);
    }
}
