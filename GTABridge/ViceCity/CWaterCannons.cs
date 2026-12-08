using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWaterCannon wrapper (Vice City 1.0 EN). Size: <b>0x19C</b>.
    /// The 3 cannons live at <see cref="CWaterCannons.CannonsAddress"/>.
    /// Layout and addresses verified against plugin-sdk (CWaterCannons.h/.cpp) and the binary
    /// (<c>CWaterCannons::Init</c> 0x57B2C0 uses <c>0x97F34C</c>).
    /// </summary>
    public class CWaterCannon
    {
        public const uint _Size = 0x19C;

        public int BaseAddress;

        public CWaterCannon(IntPtr address) => BaseAddress = address.ToInt32();
        public CWaterCannon(int address) => BaseAddress = address;

        /// <summary>m_pCreator (CEntity*) @0x0.</summary>
        public IntPtr Creator
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32());
        }

        /// <summary>m_nSectionsCount @0x4.</summary>
        public short SectionsCount
        {
            get => Memory.ReadInt16(BaseAddress + 0x4);
            set => Memory.WriteInt16(BaseAddress + 0x4, value);
        }

        /// <summary>m_nCreationTime @0x8.</summary>
        public uint CreationTime
        {
            get => Memory.ReadUInt32(BaseAddress + 0x8);
            set => Memory.WriteUInt32(BaseAddress + 0x8, value);
        }

        /// <summary>m_avecPosition[i] @ 0xC + i*0xC.</summary>
        public CVector GetPosition(int i) => Memory.ReadVector(BaseAddress + 0xC + i * 0xC);
        public void SetPosition(int i, CVector v) => Memory.WriteVector(BaseAddress + 0xC + i * 0xC, v);

        /// <summary>m_avecMoveSpeed[i] @ 0xCC + i*0xC.</summary>
        public CVector GetMoveSpeed(int i) => Memory.ReadVector(BaseAddress + 0xCC + i * 0xC);
        public void SetMoveSpeed(int i, CVector v) => Memory.WriteVector(BaseAddress + 0xCC + i * 0xC, v);

        /// <summary>m_anSectionState[i] @ 0x18C + i.</summary>
        public byte GetSectionState(int i) => Memory.ReadByte(BaseAddress + 0x18C + i);
        public void SetSectionState(int i, byte v) => Memory.WriteByte(BaseAddress + 0x18C + i, v);

        // --- Native methods (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisShortFn(IntPtr _this, short index);

        /// <summary>CWaterCannon::Init — 0x57BCD0.</summary>
        public void Init() => Memory.CallFunction<_ThisVoidFn>(0x57BCD0)((IntPtr)BaseAddress);
        /// <summary>CWaterCannon::PushPeds — 0x57B2F0.</summary>
        public void PushPeds() => Memory.CallFunction<_ThisVoidFn>(0x57B2F0)((IntPtr)BaseAddress);
        /// <summary>CWaterCannon::Render — 0x57B810.</summary>
        public void Render() => Memory.CallFunction<_ThisVoidFn>(0x57B810)((IntPtr)BaseAddress);
        /// <summary>CWaterCannon::Update_OncePerFrame — 0x57BB90.</summary>
        public void UpdateOncePerFrame(short index) => Memory.CallFunction<_ThisShortFn>(0x57BB90)((IntPtr)BaseAddress, index);
    }

    /// <summary>
    /// CWaterCannons wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Global <c>aCannons</c> @ <b>0x97F34C</b> (3 entries). Addresses from plugin-sdk (CWaterCannons.cpp).
    /// </summary>
    public static class CWaterCannons
    {
        public const int CannonsAddress = 0x97F34C;
        public const int NumCannons = 3;
        /// <summary>WaterCannonVertices (RxObjSpace3DVertex*) @ 0x77EF98.</summary>
        public const int VerticesAddress = 0x77EF98;
        /// <summary>WaterCannonIndexList (ushort) @ 0x77EF80.</summary>
        public const int IndexListAddress = 0x77EF80;

        public static CWaterCannon GetCannon(int i) => new CWaterCannon(CannonsAddress + i * (int)CWaterCannon._Size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UpdateOneFn(uint pCar, ref CVector posn, ref CVector moveSpeed);

        /// <summary>CWaterCannons::Init — 0x57B2C0.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x57B2C0)();
        /// <summary>CWaterCannons::Render — 0x57B0E0.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x57B0E0)();
        /// <summary>CWaterCannons::Update — 0x57B120.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x57B120)();
        /// <summary>CWaterCannons::UpdateOne — 0x57B160.</summary>
        public static void UpdateOne(uint pCar, ref CVector posn, ref CVector moveSpeed)
            => Memory.CallFunction<_UpdateOneFn>(0x57B160)(pCar, ref posn, ref moveSpeed);
    }
}
