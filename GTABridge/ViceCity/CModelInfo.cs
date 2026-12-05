using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CModelInfo wrapper (Vice City 1.0 EN). Solo miembros estáticos.
    /// Direcciones verificadas contra plugin-sdk (CModelInfo.h/.cpp) y el
    /// desensamblado de gta-vc.exe 1.0 EN.
    ///
    /// NOTA de indirección: aunque plugin-sdk declara
    /// <c>ms_modelInfoPtrs</c> como <c>CBaseModelInfo**</c> leído del inmediato
    /// embebido en la instrucción de 0x40B824, el binario indexa el array
    /// DIRECTAMENTE en 0x92D4C8 (p.ej. <c>mov eax,[eax*4+0092D4C8h]</c>), así que
    /// no hay doble indirección: el array de punteros está EN 0x92D4C8.
    /// </summary>
    public static class CModelInfo
    {
        /// <summary>
        /// Dirección del array CBaseModelInfo* ms_modelInfoPtrs[] (indexación directa).
        /// Es el inmediato embebido en la instrucción de 0x40B824.
        /// </summary>
        public const int ModelInfoPtrsAddress = 0x92D4C8;

        /// <summary>
        /// Dirección del inmediato de <c>ms_modelInfoCount</c> (cmp ...,1964h en
        /// CStreaming::LoadAllRequestedModels, 0x40B818). Limit adjusters lo parchean.
        /// </summary>
        private const int ModelInfoCountImmediateAddress = 0x40B818;

        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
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

        private static readonly _VoidFn Call_Initialise = Memory.CallFunction<_VoidFn>(InitialiseAddr);
        private static readonly _VoidFn Call_ShutDown = Memory.CallFunction<_VoidFn>(ShutDownAddr);
        private static readonly _IPtrFn Call_AddClumpModel = Memory.CallFunction<_IPtrFn>(AddClumpModelAddr);
        private static readonly _IPtrFn Call_AddPedModel = Memory.CallFunction<_IPtrFn>(AddPedModelAddr);
        private static readonly _IPtrFn Call_AddSimpleModel = Memory.CallFunction<_IPtrFn>(AddSimpleModelAddr);
        private static readonly _IPtrFn Call_AddTimeModel = Memory.CallFunction<_IPtrFn>(AddTimeModelAddr);
        private static readonly _IPtrFn Call_AddVehicleModel = Memory.CallFunction<_IPtrFn>(AddVehicleModelAddr);
        private static readonly _IPtrFn Call_AddWeaponModel = Memory.CallFunction<_IPtrFn>(AddWeaponModelAddr);
        private static readonly _NoArgPtrFn Call_Get2dEffectStore = Memory.CallFunction<_NoArgPtrFn>(Get2dEffectStoreAddr);
        private static readonly _StrRefIntPtrFn Call_GetModelInfoByName = Memory.CallFunction<_StrRefIntPtrFn>(GetModelInfoByNameAddr);
        private static readonly _StrIIPtrFn Call_GetModelInfoByRange = Memory.CallFunction<_StrIIPtrFn>(GetModelInfoByRangeAddr);
        private static readonly _IBoolFn Call_IsBikeModel = Memory.CallFunction<_IBoolFn>(IsBikeModelAddr);
        private static readonly _IBoolFn Call_IsCarModel = Memory.CallFunction<_IBoolFn>(IsCarModelAddr);
        private static readonly _IBoolFn Call_IsBoatModel = Memory.CallFunction<_IBoolFn>(IsBoatModelAddr);

        // --- Direcciones de los stores estáticos (m_nCount @ base, m_sObject @ base+4) ---
        public const int ClumpModelStoreAddress = 0x752988;   // [5]
        public const int PedModelStoreAddress = 0x75CA70;     // [130]
        public const int SimpleModelStoreAddress = 0x709EAC;  // [3885]
        public const int TimeModelStoreAddress = 0x74A6B0;    // [385]
        public const int VehicleModelStoreAddress = 0x752A88; // [110]
        public const int WeaponModelStoreAddress = 0x751F10;  // [37]

        /// <summary>Número de modelos (ms_modelInfoCount, leído del inmediato).</summary>
        public static int ModelInfoCount => Memory.ReadInt32(ModelInfoCountImmediateAddress);

        /// <summary>Obtiene el CBaseModelInfo de un id, ya tipado según m_nType.</summary>
        public static CBaseModelInfo GetModelInfo(int modelId)
        {
            if (modelId < 0 || modelId >= ModelInfoCount)
                return null;
            int ptr = Memory.ReadInt32(ModelInfoPtrsAddress + modelId * 4);
            return FromAddress(ptr);
        }

        /// <summary>Crea el wrapper del tipo adecuado a partir de una dirección nativa.</summary>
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

        /// <summary>Busca un modelo por nombre; devuelve su id en <paramref name="modelId"/>.</summary>
        public static CBaseModelInfo GetModelInfo(string name, out int modelId)
        {
            int id = -1;
            IntPtr ptr = Call_GetModelInfoByName(name, ref id);
            modelId = id;
            return ptr == IntPtr.Zero ? null : FromAddress(ptr.ToInt32());
        }

        /// <summary>Busca un modelo por nombre dentro de un rango de ids.</summary>
        public static CBaseModelInfo GetModelInfo(string name, int minModelId, int maxModelId)
        {
            IntPtr ptr = Call_GetModelInfoByRange(name, minModelId, maxModelId);
            return ptr == IntPtr.Zero ? null : FromAddress(ptr.ToInt32());
        }

        /// <summary>Busca el siguiente/anterior modelo de un tipo (implementado como el original).</summary>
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
                    break; // todos revisados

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
        /// Tipo declarado en el <c>.ide</c> (<c>eVehicleType</c>): <c>car</c>, <c>boat</c>,
        /// <c>bike</c>, <c>heli</c>, <c>plane</c> o <c>train</c>.
        ///
        /// <para>
        /// <b>No</b> dice cómo se comporta el modelo ni qué clase crea el juego: en Vice City
        /// los helicópteros y aviones están declarados como <c>car</c> (<c>maverick</c>,
        /// <c>hunter</c>, <c>sparrow</c>…). Para eso usa
        /// <see cref="CVehicle.GetVehicleAppearance"/> sobre una instancia (bits 16-19 del
        /// handling) y <see cref="CVehicle.Create"/> para crearla como el script.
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
        /// <summary>¿El <c>.ide</c> lo declara <c>heli</c>? (En VC casi ninguno: los helicópteros son <c>car</c>; ver <see cref="GetVehicleModelType"/>.)</summary>
        public static bool IsHeliModel(int modelId) => GetVehicleModelType(modelId) == eVehicleType.VEHICLE_HELI;
        /// <summary>¿El <c>.ide</c> lo declara <c>plane</c>? (En VC sólo <c>deaddodo</c> y <c>airtrain</c>.)</summary>
        public static bool IsPlaneModel(int modelId) => GetVehicleModelType(modelId) == eVehicleType.VEHICLE_PLANE;
        /// <summary>¿El <c>.ide</c> lo declara <c>train</c>? (Vice City no tiene ninguno.)</summary>
        public static bool IsTrainModel(int modelId) => GetVehicleModelType(modelId) == eVehicleType.VEHICLE_TRAIN;

        // No existen en Vice City.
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
