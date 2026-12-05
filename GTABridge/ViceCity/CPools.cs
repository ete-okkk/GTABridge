using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPools wrapper (Vice City 1.0 EN). Entry point to the game's entity pools and the
    /// scoped helpers to turn SCM handles into entity pointers. Addresses from plugin-sdk
    /// (plugin_vc/game_vc/CPools.cpp); pool pointer globals verified against gta-vc.exe.
    /// </summary>
    public static class CPools
    {
        // --- Pool pointer globals (VC 1.0 EN). Each holds a CPool* (0 = not created yet). ---
        public const int ObjectPoolAddress = 0x94DBE0;
        public const int ColModelPoolAddress = 0x9753C0;
        public const int AudioScriptObjectPoolAddress = 0x978778;
        public const int TreadablePoolAddress = 0x978834;
        public const int BuildingPoolAddress = 0x97F240;
        public const int DummyPoolAddress = 0x97F25C;
        public const int PedPoolAddress = 0x97F2AC;
        public const int EntryInfoNodePoolAddress = 0xA0D8BC;
        public const int PtrNodePoolAddress = 0xA0FD38;
        public const int VehiclePoolAddress = 0xA0FDE4;

        // --- Method addresses (VC 1.0 EN, cdecl). ---
        private const int CheckPoolsEmptyAddr = 0x4C0040;
        private const int GetObjectAddr = 0x4BFF80;
        private const int GetObjectRefAddr = 0x4BFFA0;
        private const int GetPedAddr = 0x4C0000;
        private const int GetPedRefAddr = 0x4C0020;
        private const int GetVehicleAddr = 0x4BFFC0;
        private const int GetVehicleRefAddr = 0x4BFFE0;
        private const int InitialiseAddr = 0x4C0270;
        private const int LoadObjectPoolAddr = 0x4BEF70;
        private const int LoadPedPoolAddr = 0x4BEB50;
        private const int LoadVehiclePoolAddr = 0x4BF9A0;
        private const int MakeSureSlotInObjectPoolIsEmptyAddr = 0x4BEA80;
        private const int SaveObjectPoolAddr = 0x4BF420;
        private const int SavePedPoolAddr = 0x4BEDC0;
        private const int SaveVehiclePoolAddr = 0x4BF6D0;
        private const int ShutDownAddr = 0x4C0070;

        // --- Well-known object strides (sizeof(B)). Only needed to iterate m_pObjects. ---
        public const int ColModelObjectSize = 0x4C;
        public const int AudioScriptObjectSize = 0x14;
        public const int ObjectObjectSize = 0x1A0;   // CPool<CObject, CCutsceneObject>
        public const int PedObjectSize = 0x6D8;      // CPlayerPed (CPool<CPed, CPlayerPed>)
        public const int EntryInfoNodeSize = 0x14;
        public const int PtrNodeSize = 0xC;
        public const int VehicleObjectSize = 0x5DC;  // CAutomobile (CPool<CVehicle, CAutomobile>)

        private static CPool PoolAt(int globalAddress, int objectSize)
        {
            IntPtr p = (IntPtr)Memory.ReadInt32(globalAddress);
            return p != IntPtr.Zero ? new CPool(p, objectSize) : null;
        }

        public static CPool ObjectPool => PoolAt(ObjectPoolAddress, ObjectObjectSize);
        public static CPool ColModelPool => PoolAt(ColModelPoolAddress, ColModelObjectSize);
        public static CPool AudioScriptObjectPool => PoolAt(AudioScriptObjectPoolAddress, AudioScriptObjectSize);
        public static CPool TreadablePool => PoolAt(TreadablePoolAddress, 0);
        public static CPool BuildingPool => PoolAt(BuildingPoolAddress, 0);
        public static CPool DummyPool => PoolAt(DummyPoolAddress, 0);
        public static CPool PedPool => PoolAt(PedPoolAddress, PedObjectSize);
        public static CPool EntryInfoNodePool => PoolAt(EntryInfoNodePoolAddress, EntryInfoNodeSize);
        public static CPool PtrNodePool => PoolAt(PtrNodePoolAddress, PtrNodeSize);
        public static CPool VehiclePool => PoolAt(VehiclePoolAddress, VehicleObjectSize);

        // --- Native methods. ---

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _IntPtrIntFn(int handle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntIntPtrFn(IntPtr obj);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidIntFn(int value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidPtrUIntFn(IntPtr buffer, uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidPtrUIntPtrFn(IntPtr buffer, IntPtr outSize);

        private static readonly _VoidFn _CheckPoolsEmpty = Memory.CallFunction<_VoidFn>(CheckPoolsEmptyAddr);
        private static readonly _IntPtrIntFn _GetObject = Memory.CallFunction<_IntPtrIntFn>(GetObjectAddr);
        private static readonly _IntIntPtrFn _GetObjectRef = Memory.CallFunction<_IntIntPtrFn>(GetObjectRefAddr);
        private static readonly _IntPtrIntFn _GetPed = Memory.CallFunction<_IntPtrIntFn>(GetPedAddr);
        private static readonly _IntIntPtrFn _GetPedRef = Memory.CallFunction<_IntIntPtrFn>(GetPedRefAddr);
        private static readonly _IntPtrIntFn _GetVehicle = Memory.CallFunction<_IntPtrIntFn>(GetVehicleAddr);
        private static readonly _IntIntPtrFn _GetVehicleRef = Memory.CallFunction<_IntIntPtrFn>(GetVehicleRefAddr);
        private static readonly _VoidFn _Initialise = Memory.CallFunction<_VoidFn>(InitialiseAddr);
        private static readonly _VoidPtrUIntFn _LoadObjectPool = Memory.CallFunction<_VoidPtrUIntFn>(LoadObjectPoolAddr);
        private static readonly _VoidPtrUIntFn _LoadPedPool = Memory.CallFunction<_VoidPtrUIntFn>(LoadPedPoolAddr);
        private static readonly _VoidPtrUIntFn _LoadVehiclePool = Memory.CallFunction<_VoidPtrUIntFn>(LoadVehiclePoolAddr);
        private static readonly _VoidIntFn _MakeSureSlotInObjectPoolIsEmpty = Memory.CallFunction<_VoidIntFn>(MakeSureSlotInObjectPoolIsEmptyAddr);
        private static readonly _VoidPtrUIntPtrFn _SaveObjectPool = Memory.CallFunction<_VoidPtrUIntPtrFn>(SaveObjectPoolAddr);
        private static readonly _VoidPtrUIntPtrFn _SavePedPool = Memory.CallFunction<_VoidPtrUIntPtrFn>(SavePedPoolAddr);
        private static readonly _VoidPtrUIntPtrFn _SaveVehiclePool = Memory.CallFunction<_VoidPtrUIntPtrFn>(SaveVehiclePoolAddr);
        private static readonly _VoidFn _ShutDown = Memory.CallFunction<_VoidFn>(ShutDownAddr);

        public static void CheckPoolsEmpty() => _CheckPoolsEmpty();
        public static void Initialise() => _Initialise();
        public static void ShutDown() => _ShutDown();
        public static void MakeSureSlotInObjectPoolIsEmpty(int slot) => _MakeSureSlotInObjectPoolIsEmpty(slot);

        /// <summary>Object pointer for an SCM handle, or null.</summary>
        public static CObject GetObject(int handle) { IntPtr p = _GetObject(handle); return p != IntPtr.Zero ? new CObject(p) : null; }
        public static int GetObjectRef(CObject obj) => obj != null ? _GetObjectRef((IntPtr)obj.BaseAddress) : 0;

        /// <summary>Ped pointer for an SCM handle, or null.</summary>
        public static CPed GetPed(int handle) { IntPtr p = _GetPed(handle); return p != IntPtr.Zero ? new CPed(p) : null; }
        public static int GetPedRef(CPed ped) => ped != null ? _GetPedRef((IntPtr)ped.BaseAddress) : 0;

        /// <summary>Vehicle pointer for an SCM handle, or null.</summary>
        public static CVehicle GetVehicle(int handle) { IntPtr p = _GetVehicle(handle); return p != IntPtr.Zero ? new CVehicle(p) : null; }
        public static int GetVehicleRef(CVehicle vehicle) => vehicle != null ? _GetVehicleRef((IntPtr)vehicle.BaseAddress) : 0;

        public static void LoadObjectPool(IntPtr buffer, uint size) => _LoadObjectPool(buffer, size);
        public static void LoadPedPool(IntPtr buffer, uint size) => _LoadPedPool(buffer, size);
        public static void LoadVehiclePool(IntPtr buffer, uint size) => _LoadVehiclePool(buffer, size);
        public static void SaveObjectPool(IntPtr buffer, IntPtr outSize) => _SaveObjectPool(buffer, outSize);
        public static void SavePedPool(IntPtr buffer, IntPtr outSize) => _SavePedPool(buffer, outSize);
        public static void SaveVehiclePool(IntPtr buffer, IntPtr outSize) => _SaveVehiclePool(buffer, outSize);
    }
}
