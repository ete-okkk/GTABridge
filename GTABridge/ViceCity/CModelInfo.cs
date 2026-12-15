using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CModelInfo wrapper (Vice City 1.0 EN). Static members only.
    /// Addresses verified against plugin-sdk (CModelInfo.h/.cpp) and the
    /// disassembly of gta-vc.exe 1.0 EN.
    ///
    /// INDIRECTION NOTE: although plugin-sdk declares
    /// <c>ms_modelInfoPtrs</c> as <c>CBaseModelInfo**</c> read from the immediate
    /// embedded in the instruction at 0x40B824, the binary indexes the array
    /// DIRECTLY at 0x92D4C8 (e.g. <c>mov eax,[eax*4+0092D4C8h]</c>), so
    /// there is no double indirection: the pointer array is AT 0x92D4C8.
    /// </summary>
    public static class CModelInfo
    {
        /// <summary>Address of the CBaseModelInfo* ms_modelInfoPtrs[] array (direct indexing). It is the immediate embedded in the instruction at 0x40B824.</summary>
        public const int ModelInfoPtrsAddress = 0x92D4C8;

        /// <summary>
        /// Address of the <c>ms_modelInfoCount</c> immediate (cmp ...,1964h in
        /// CStreaming::LoadAllRequestedModels, 0x40B818). Limit adjusters patch it.
        /// </summary>
        private const int ModelInfoCountImmediateAddress = 0x40B818;

        // --- Method addresses (VC 1.0 EN, cdecl) ---
        private const int InitialiseAddr = 0x55FA40;
        private const int ShutDownAddr = 0x55F820;
        private const int AddClumpModelAddr = 0x55F640;
        private const int AddPedModelAddr = 0x55F580;
        private const int AddSimpleModelAddr = 0x55F730;
        private const int AddTimeModelAddr = 0x55F6E0;
        private const int AddVehicleModelAddr = 0x55F5D0;
        private const int AddWeaponModelAddr = 0x55F690;
        private const int Get2dEffectStoreAddr = 0x55F570;
        private const int GetModelInfoByNameAddr = 0x55F7D0;
        private const int GetModelInfoByRangeAddr = 0x55F780;
        private const int IsBikeModelAddr = 0x55F4E0;
        private const int IsCarModelAddr = 0x55F510;
        private const int IsBoatModelAddr = 0x55F540;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _IPtrFn(int modelId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NoArgPtrFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IBoolFn(int modelId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StrRefIntPtrFn(string name, ref int modelId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StrIIPtrFn(string name, int minModelId, int maxModelId);

        private static _VoidFn Call_InitialiseStorage;
        private static _VoidFn Call_Initialise =>
            Call_InitialiseStorage ?? (Call_InitialiseStorage = Memory.CallFunction<_VoidFn>(InitialiseAddr));
        private static _VoidFn Call_ShutDownStorage;
        private static _VoidFn Call_ShutDown =>
            Call_ShutDownStorage ?? (Call_ShutDownStorage = Memory.CallFunction<_VoidFn>(ShutDownAddr));
        private static _IPtrFn Call_AddClumpModelStorage;
        private static _IPtrFn Call_AddClumpModel =>
            Call_AddClumpModelStorage ?? (Call_AddClumpModelStorage = Memory.CallFunction<_IPtrFn>(AddClumpModelAddr));
        private static _IPtrFn Call_AddPedModelStorage;
        private static _IPtrFn Call_AddPedModel =>
            Call_AddPedModelStorage ?? (Call_AddPedModelStorage = Memory.CallFunction<_IPtrFn>(AddPedModelAddr));
        private static _IPtrFn Call_AddSimpleModelStorage;
        private static _IPtrFn Call_AddSimpleModel =>
            Call_AddSimpleModelStorage ?? (Call_AddSimpleModelStorage = Memory.CallFunction<_IPtrFn>(AddSimpleModelAddr));
        private static _IPtrFn Call_AddTimeModelStorage;
        private static _IPtrFn Call_AddTimeModel =>
            Call_AddTimeModelStorage ?? (Call_AddTimeModelStorage = Memory.CallFunction<_IPtrFn>(AddTimeModelAddr));
        private static _IPtrFn Call_AddVehicleModelStorage;
        private static _IPtrFn Call_AddVehicleModel =>
            Call_AddVehicleModelStorage ?? (Call_AddVehicleModelStorage = Memory.CallFunction<_IPtrFn>(AddVehicleModelAddr));
        private static _IPtrFn Call_AddWeaponModelStorage;
        private static _IPtrFn Call_AddWeaponModel =>
            Call_AddWeaponModelStorage ?? (Call_AddWeaponModelStorage = Memory.CallFunction<_IPtrFn>(AddWeaponModelAddr));
        private static _NoArgPtrFn Call_Get2dEffectStoreStorage;
        private static _NoArgPtrFn Call_Get2dEffectStore =>
            Call_Get2dEffectStoreStorage ?? (Call_Get2dEffectStoreStorage = Memory.CallFunction<_NoArgPtrFn>(Get2dEffectStoreAddr));
        private static _StrRefIntPtrFn Call_GetModelInfoByNameStorage;
        private static _StrRefIntPtrFn Call_GetModelInfoByName =>
            Call_GetModelInfoByNameStorage ?? (Call_GetModelInfoByNameStorage = Memory.CallFunction<_StrRefIntPtrFn>(GetModelInfoByNameAddr));
        private static _StrIIPtrFn Call_GetModelInfoByRangeStorage;
        private static _StrIIPtrFn Call_GetModelInfoByRange =>
            Call_GetModelInfoByRangeStorage ?? (Call_GetModelInfoByRangeStorage = Memory.CallFunction<_StrIIPtrFn>(GetModelInfoByRangeAddr));
        private static _IBoolFn Call_IsBikeModelStorage;
        private static _IBoolFn Call_IsBikeModel =>
            Call_IsBikeModelStorage ?? (Call_IsBikeModelStorage = Memory.CallFunction<_IBoolFn>(IsBikeModelAddr));
        private static _IBoolFn Call_IsCarModelStorage;
        private static _IBoolFn Call_IsCarModel =>
            Call_IsCarModelStorage ?? (Call_IsCarModelStorage = Memory.CallFunction<_IBoolFn>(IsCarModelAddr));
        private static _IBoolFn Call_IsBoatModelStorage;
        private static _IBoolFn Call_IsBoatModel =>
            Call_IsBoatModelStorage ?? (Call_IsBoatModelStorage = Memory.CallFunction<_IBoolFn>(IsBoatModelAddr));

        // --- Addresses of the static stores (m_nCount @ base, m_sObject @ base+4) ---
        public const int ClumpModelStoreAddress = 0x752988;   // [5]
        public const int PedModelStoreAddress = 0x75CA70;     // [130]
        public const int SimpleModelStoreAddress = 0x709EAC;  // [3885]
        public const int TimeModelStoreAddress = 0x74A6B0;    // [385]
        public const int VehicleModelStoreAddress = 0x752A88; // [110]
        public const int WeaponModelStoreAddress = 0x751F10;  // [37]

        /// <summary>Number of models (ms_modelInfoCount, read from the immediate).</summary>
        public static int ModelInfoCount => Memory.ReadInt32(ModelInfoCountImmediateAddress);

        /// <summary>Gets the CBaseModelInfo for an id, already typed according to m_nType.</summary>
        public static CBaseModelInfo GetModelInfo(int modelId)
        {
            if (modelId < 0 || modelId >= ModelInfoCount)
                return null;
            int ptr = Memory.ReadInt32(ModelInfoPtrsAddress + modelId * 4);
            return FromAddress(ptr);
        }

        /// <summary>Creates the wrapper of the right type from a native address.</summary>
        public static CBaseModelInfo FromAddress(int address)
        {
            if (address == 0)
                return null;

            switch ((eModelInfoType)Memory.ReadSByte(address + 0x19))
            {
                case eModelInfoType.MODEL_INFO_SIMPLE: return new CSimpleModelInfo(address);
                case eModelInfoType.MODEL_INFO_TIME: return new CTimeModelInfo(address);
                case eModelInfoType.MODEL_INFO_WEAPON: return new CWeaponModelInfo(address);
                case eModelInfoType.MODEL_INFO_CLUMP: return new CClumpModelInfo(address);
                case eModelInfoType.MODEL_INFO_VEHICLE: return new CVehicleModelInfo(address);
                case eModelInfoType.MODEL_INFO_PED: return new CPedModelInfo(address);
                default: return new CBaseModelInfo(address);
            }
        }

        /// <summary>Looks up a model by name; returns its id in <paramref name="modelId"/>.</summary>
        public static CBaseModelInfo GetModelInfo(string name, out int modelId)
        {
            int id = -1;
            IntPtr ptr = Call_GetModelInfoByName(name, ref id);
            modelId = id;
            return ptr == IntPtr.Zero ? null : FromAddress(ptr.ToInt32());
        }

        /// <summary>Looks up a model by name within a range of ids.</summary>
        public static CBaseModelInfo GetModelInfo(string name, int minModelId, int maxModelId)
        {
            IntPtr ptr = Call_GetModelInfoByRange(name, minModelId, maxModelId);
            return ptr == IntPtr.Zero ? null : FromAddress(ptr.ToInt32());
        }

        /// <summary>Looks up the next/previous model of a type (implemented like the original).</summary>
        public static int FindNextModel(eModelInfoType type, int startModelId, bool searchForward = true, bool warpAround = true)
        {
            const int minId = 0;
            int maxId = ModelInfoCount - 1;
            int modelId = startModelId;

            while (true)
            {
                modelId += searchForward ? 1 : -1;

                if (modelId < minId || modelId > maxId)
                {
                    if (warpAround)
                        modelId = searchForward ? minId : maxId;
                    else
                        break;
                }

                if (modelId == startModelId)
                    break; // all checked

                CBaseModelInfo mi = GetModelInfo(modelId);
                if (mi != null && mi.GetModelType() == type)
                    return modelId;
            }

            return (int)eModelInfoType.MODEL_INFO_INVALID;
        }

        public static bool IsPedModel(int modelId)
        {
            CBaseModelInfo mi = GetModelInfo(modelId);
            return mi != null && mi.GetModelType() == eModelInfoType.MODEL_INFO_PED;
        }

        public static bool IsVehicleModel(int modelId)
        {
            CBaseModelInfo mi = GetModelInfo(modelId);
            return mi != null && mi.GetModelType() == eModelInfoType.MODEL_INFO_VEHICLE;
        }

        /// <summary>
        /// Type declared in the <c>.ide</c> (<c>eVehicleType</c>): <c>car</c>, <c>boat</c>,
        /// <c>bike</c>, <c>heli</c>, <c>plane</c> or <c>train</c>.
        ///
        /// <para>
        /// It does <b>not</b> say how the model behaves or what class the game creates: in Vice City
        /// helicopters and planes are declared as <c>car</c> (<c>maverick</c>,
        /// <c>hunter</c>, <c>sparrow</c>…). For that use
        /// <see cref="CVehicle.GetVehicleAppearance"/> on an instance (bits 16-19 of the
        /// handling) and <see cref="CVehicle.Create"/> to create it like the script does.
        /// </para>
        /// </summary>
        public static eVehicleType GetVehicleModelType(int modelId)
        {
            CBaseModelInfo mi = GetModelInfo(modelId);
            if (mi == null || mi.GetModelType() != eModelInfoType.MODEL_INFO_VEHICLE)
                return eVehicleType.VEHICLE_INVALID;
            return ((CVehicleModelInfo)mi).VehicleType;
        }

        public static bool IsBikeModel(int modelId) => Call_IsBikeModel(modelId);
        public static bool IsCarModel(int modelId) => Call_IsCarModel(modelId);
        public static bool IsBoatModel(int modelId) => Call_IsBoatModel(modelId);
        /// <summary>Does the <c>.ide</c> declare it as <c>heli</c>? (In VC almost none: helicopters are <c>car</c>; see <see cref="GetVehicleModelType"/>.)</summary>
        public static bool IsHeliModel(int modelId) => GetVehicleModelType(modelId) == eVehicleType.VEHICLE_HELI;
        /// <summary>Does the <c>.ide</c> declare it as <c>plane</c>? (In VC only <c>deaddodo</c> and <c>airtrain</c>.)</summary>
        public static bool IsPlaneModel(int modelId) => GetVehicleModelType(modelId) == eVehicleType.VEHICLE_PLANE;
        /// <summary>Does the <c>.ide</c> declare it as <c>train</c>? (Vice City has none.)</summary>
        public static bool IsTrainModel(int modelId) => GetVehicleModelType(modelId) == eVehicleType.VEHICLE_TRAIN;

        // They do not exist in Vice City.
        public static bool IsBmxModel(int modelId) => false;
        public static bool IsMonsterTruckModel(int modelId) => false;
        public static bool IsQuadBikeModel(int modelId) => false;
        public static bool IsTrailerModel(int modelId) => false;

        public static void Initialise() => Call_Initialise();
        public static void ShutDown() => Call_ShutDown();
        public static IntPtr Get2dEffectStore() => Call_Get2dEffectStore();

        public static CClumpModelInfo AddClumpModel(int modelId) => Wrap<CClumpModelInfo>(Call_AddClumpModel(modelId));
        public static CPedModelInfo AddPedModel(int modelId) => Wrap<CPedModelInfo>(Call_AddPedModel(modelId));
        public static CSimpleModelInfo AddSimpleModel(int modelId) => Wrap<CSimpleModelInfo>(Call_AddSimpleModel(modelId));
        public static CTimeModelInfo AddTimeModel(int modelId) => Wrap<CTimeModelInfo>(Call_AddTimeModel(modelId));
        public static CVehicleModelInfo AddVehicleModel(int modelId) => Wrap<CVehicleModelInfo>(Call_AddVehicleModel(modelId));
        public static CWeaponModelInfo AddWeaponModel(int modelId) => Wrap<CWeaponModelInfo>(Call_AddWeaponModel(modelId));

        private static T Wrap<T>(IntPtr ptr) where T : CBaseModelInfo
        {
            if (ptr == IntPtr.Zero)
                return null;
            return (T)Activator.CreateInstance(typeof(T), ptr.ToInt32());
        }
    }
}
