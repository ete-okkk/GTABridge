using System;
using System.Text;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// cHandlingDataMgr wrapper (Vice City 1.0 EN). Size: <b>0x61FC</b>.
    /// Singleton global <c>gHandlingDataMgr</c> @ 0x978E58.
    /// Direcciones verificadas contra plugin-sdk (cHandlingDataMgr.h/.cpp).
    /// </summary>
    public class cHandlingDataMgr
    {
        public const uint _Size = 0x61FC;

        /// <summary>Dirección del singleton global <c>gHandlingDataMgr</c>.</summary>
        public const int InstanceAddress = 0x978E58;

        public const int VehicleHandlingOffset = 0x14;
        public const int VehicleHandlingCount = 106;
        public const int BikeHandlingOffset = 0x5B2C;
        public const int BikeHandlingCount = 5;
        public const int FlyingHandlingOffset = 0x5C6C;
        public const int FlyingHandlingCount = 10;
        public const int BoatHandlingOffset = 0x5F64;
        public const int BoatHandlingCount = 11;

        public int BaseAddress;

        public cHandlingDataMgr(IntPtr address) => BaseAddress = address.ToInt32();
        public cHandlingDataMgr(int address) => BaseAddress = address;

        /// <summary>Singleton global <c>gHandlingDataMgr</c>.</summary>
        public static cHandlingDataMgr Instance => new cHandlingDataMgr(InstanceAddress);

        // --- Campos escalares ---
        public float Field0 { get => Memory.ReadFloat(BaseAddress + 0x0); set => Memory.WriteFloat(BaseAddress + 0x0, value); }
        public float Field4 { get => Memory.ReadFloat(BaseAddress + 0x4); set => Memory.WriteFloat(BaseAddress + 0x4, value); }
        public float Field8 { get => Memory.ReadFloat(BaseAddress + 0x8); set => Memory.WriteFloat(BaseAddress + 0x8, value); }
        public float FieldC { get => Memory.ReadFloat(BaseAddress + 0xC); set => Memory.WriteFloat(BaseAddress + 0xC, value); }
        public float Field10 { get => Memory.ReadFloat(BaseAddress + 0x10); set => Memory.WriteFloat(BaseAddress + 0x10, value); }

        // --- Arrays ---
        public tHandlingData GetVehicleHandling(int i)
            => new tHandlingData(BaseAddress + VehicleHandlingOffset + i * (int)tHandlingData._Size);

        public tBikeHandlingData GetBikeHandling(int i)
            => Memory.ReadStruct<tBikeHandlingData>(BaseAddress + BikeHandlingOffset + i * (int)tBikeHandlingData._Size);
        public void SetBikeHandling(int i, tBikeHandlingData v)
            => Memory.WriteStruct(BaseAddress + BikeHandlingOffset + i * (int)tBikeHandlingData._Size, v);

        public tFlyingHandlingData GetFlyingHandling(int i)
            => Memory.ReadStruct<tFlyingHandlingData>(BaseAddress + FlyingHandlingOffset + i * (int)tFlyingHandlingData._Size);
        public void SetFlyingHandling(int i, tFlyingHandlingData v)
            => Memory.WriteStruct(BaseAddress + FlyingHandlingOffset + i * (int)tFlyingHandlingData._Size, v);

        public tBoatHandlingData GetBoatHandling(int i)
            => Memory.ReadStruct<tBoatHandlingData>(BaseAddress + BoatHandlingOffset + i * (int)tBoatHandlingData._Size);
        public void SetBoatHandling(int i, tBoatHandlingData v)
            => Memory.WriteStruct(BaseAddress + BoatHandlingOffset + i * (int)tBoatHandlingData._Size, v);

        // --- Métodos (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrVoidFn(IntPtr _this, IntPtr handling);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisStrIntFn(IntPtr _this, IntPtr name);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisBytePtrFn(IntPtr _this, byte handlingId);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _This4ArgFn(IntPtr _this, IntPtr line, IntPtr nameTable, int entrySize, int entryCount);

        /// <summary>cHandlingDataMgr::cHandlingDataMgr — 0x5ABDC0 (NO llamar sobre el singleton en runtime).</summary>
        public void Construct() => Memory.CallFunction<_ThisVoidFn>(0x5ABDC0)((IntPtr)BaseAddress);

        /// <summary>cHandlingDataMgr::ConvertDataToGameUnits — 0x5ABAA0.</summary>
        public void ConvertDataToGameUnits(tHandlingData handling)
            => Memory.CallFunction<_ThisPtrVoidFn>(0x5ABAA0)((IntPtr)BaseAddress, (IntPtr)handling.BaseAddress);

        /// <summary>cHandlingDataMgr::GetBoatPointer — 0x5ABA40 (devuelve puntero dentro del array).</summary>
        public IntPtr GetBoatPointer(byte handlingId)
            => Memory.CallFunction<_ThisBytePtrFn>(0x5ABA40)((IntPtr)BaseAddress, handlingId);

        /// <summary>cHandlingDataMgr::GetFlyingPointer — 0x5ABA70 (devuelve puntero dentro del array).</summary>
        public IntPtr GetFlyingPointer(byte handlingId)
            => Memory.CallFunction<_ThisBytePtrFn>(0x5ABA70)((IntPtr)BaseAddress, handlingId);

        /// <summary>cHandlingDataMgr::FindExactWord — 0x5ABD30.</summary>
        public int FindExactWord(IntPtr line, IntPtr nameTable, int entrySize, int entryCount)
            => Memory.CallFunction<_This4ArgFn>(0x5ABD30)((IntPtr)BaseAddress, line, nameTable, entrySize, entryCount);

        /// <summary>cHandlingDataMgr::Initialise — 0x5ABA10.</summary>
        public void Initialise() => Memory.CallFunction<_ThisVoidFn>(0x5ABA10)((IntPtr)BaseAddress);

        private static readonly IntPtr _nameBuffer = Memory.AllocateZeroed(64);

        /// <summary>
        /// cHandlingDataMgr::GetHandlingId — 0x5ABCC0.
        /// (Se pasa un buffer nativo persistente; ver regla 10.)
        /// </summary>
        public int GetHandlingId(string name)
        {
            var bytes = Encoding.ASCII.GetBytes(name);
            if (bytes.Length > 62) Array.Resize(ref bytes, 62);
            Memory.WriteByteArray(_nameBuffer.ToInt32(), bytes);
            Memory.WriteByte(_nameBuffer.ToInt32() + bytes.Length, 0);
            return Memory.CallFunction<_ThisStrIntFn>(0x5ABCC0)((IntPtr)BaseAddress, _nameBuffer);
        }

        /// <summary>cHandlingDataMgr::LoadHandlingData — 0x5AAE20 (side-effects: recarga handling.cfg).</summary>
        public void LoadHandlingData() => Memory.CallFunction<_ThisVoidFn>(0x5AAE20)((IntPtr)BaseAddress);
    }
}
