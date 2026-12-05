using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CVehicleModelInfo wrapper (Vice City 1.0 EN). Size: 0x174.
    /// Offsets verificados contra plugin-sdk (CVehicleModelInfo.h) y direcciones de
    /// métodos/globales contra CVehicleModelInfo.cpp (10en).
    /// </summary>
    public class CVehicleModelInfo : CClumpModelInfo
    {
        /// <summary>sizeof(CVehicleModelInfo) nativo.</summary>
        public new const int Size = 0x174;

        public CVehicleModelInfo(IntPtr address) : base(address) { }
        public CVehicleModelInfo(int address) : base(address) { }

        // --- Direcciones de métodos (VC 1.0 EN) ---
        private const int AvoidSameVehicleColourAddr = 0x579090;   // thiscall
        private const int ChooseComponentAddr = 0x579670;          // thiscall
        private const int ChooseSecondComponentAddr = 0x5794F0;    // thiscall
        private const int ChooseVehicleColourAddr = 0x579190;      // thiscall (uchar&, uchar&)
        private const int FindEditableMaterialListAddr = 0x579390; // thiscall
        private const int GetMaximumNumberOfPassengersFromNumberOfDoorsAddr = 0x578A70; // cdecl
        private const int GetWheelPosnAddr = 0x579AD0;             // thiscall (int, CVector&)
        private const int PreprocessHierarchyAddr = 0x579B10;      // thiscall
        private const int SetVehicleColourAddr = 0x579290;         // thiscall (uchar, uchar)
        private const int SetVehicleComponentFlagsAddr = 0x579E80; // thiscall (RwFrame*, uint)
        private const int LoadVehicleColoursAddr = 0x578CC0;       // cdecl
        private const int DeleteVehicleColourTexturesAddr = 0x578C90; // cdecl
        private const int LoadEnvironmentMapsAddr = 0x578C30;      // cdecl
        private const int ShutdownEnvironmentMapsAddr = 0x578BD0;  // cdecl

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrPtrVoidFn(IntPtr _this, IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisRefBRefBVoidFn(IntPtr _this, ref byte prim, ref byte sec);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntRefVecVoidFn(IntPtr _this, int wheel, ref CVector outVec);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisBBVoidFn(IntPtr _this, byte prim, byte sec);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrUIntVoidFn(IntPtr _this, IntPtr component, uint flags);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntIntFn(int modelId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        private static readonly _ThisPtrPtrVoidFn Call_AvoidSameVehicleColour = Memory.CallFunction<_ThisPtrPtrVoidFn>(AvoidSameVehicleColourAddr);
        private static readonly _ThisIntFn Call_ChooseComponent = Memory.CallFunction<_ThisIntFn>(ChooseComponentAddr);
        private static readonly _ThisIntFn Call_ChooseSecondComponent = Memory.CallFunction<_ThisIntFn>(ChooseSecondComponentAddr);
        private static readonly _ThisRefBRefBVoidFn Call_ChooseVehicleColour = Memory.CallFunction<_ThisRefBRefBVoidFn>(ChooseVehicleColourAddr);
        private static readonly _ThisIntFn Call_FindEditableMaterialList = Memory.CallFunction<_ThisIntFn>(FindEditableMaterialListAddr);
        private static readonly _IntIntFn Call_GetMaximumNumberOfPassengersFromNumberOfDoors = Memory.CallFunction<_IntIntFn>(GetMaximumNumberOfPassengersFromNumberOfDoorsAddr);
        private static readonly _ThisIntRefVecVoidFn Call_GetWheelPosn = Memory.CallFunction<_ThisIntRefVecVoidFn>(GetWheelPosnAddr);
        private static readonly _ThisVoidFn Call_PreprocessHierarchy = Memory.CallFunction<_ThisVoidFn>(PreprocessHierarchyAddr);
        private static readonly _ThisBBVoidFn Call_SetVehicleColour = Memory.CallFunction<_ThisBBVoidFn>(SetVehicleColourAddr);
        private static readonly _ThisPtrUIntVoidFn Call_SetVehicleComponentFlags = Memory.CallFunction<_ThisPtrUIntVoidFn>(SetVehicleComponentFlagsAddr);
        private static readonly _VoidFn Call_LoadVehicleColours = Memory.CallFunction<_VoidFn>(LoadVehicleColoursAddr);
        private static readonly _VoidFn Call_DeleteVehicleColourTextures = Memory.CallFunction<_VoidFn>(DeleteVehicleColourTexturesAddr);
        private static readonly _VoidFn Call_LoadEnvironmentMaps = Memory.CallFunction<_VoidFn>(LoadEnvironmentMapsAddr);
        private static readonly _VoidFn Call_ShutdownEnvironmentMaps = Memory.CallFunction<_VoidFn>(ShutdownEnvironmentMapsAddr);

        // --- Globales estáticas (VC 1.0 EN) ---
        private const int ms_colourTextureTableAddr = 0x939228;
        private const int ms_compsToUseAddr = 0x699538;
        private const int ms_compsUsedAddr = 0xA10A70;
        private const int ms_pEnvironmentMapsAddr = 0x978570;
        private const int ms_vehicleDescsAddr = 0x699C78;

        public static IntPtr ColourTextureTable => (IntPtr)Memory.ReadInt32(ms_colourTextureTableAddr);
        public static IntPtr CompsToUse => (IntPtr)Memory.ReadInt32(ms_compsToUseAddr);
        public static IntPtr CompsUsed => (IntPtr)Memory.ReadInt32(ms_compsUsedAddr);
        public static IntPtr EnvironmentMaps => (IntPtr)Memory.ReadInt32(ms_pEnvironmentMapsAddr);
        public static IntPtr VehicleDescs => (IntPtr)Memory.ReadInt32(ms_vehicleDescsAddr);

        // --- Métodos ---
        public void AvoidSameVehicleColour(IntPtr prim, IntPtr sec) => Call_AvoidSameVehicleColour((IntPtr)BaseAddress, prim, sec);
        public int ChooseComponent() => Call_ChooseComponent((IntPtr)BaseAddress);
        public int ChooseSecondComponent() => Call_ChooseSecondComponent((IntPtr)BaseAddress);
        public void ChooseVehicleColour(ref byte prim, ref byte sec) => Call_ChooseVehicleColour((IntPtr)BaseAddress, ref prim, ref sec);
        public int FindEditableMaterialList() => Call_FindEditableMaterialList((IntPtr)BaseAddress);
        public static int GetMaximumNumberOfPassengersFromNumberOfDoors(int modelId) => Call_GetMaximumNumberOfPassengersFromNumberOfDoors(modelId);
        public void GetWheelPosn(int wheel, ref CVector outVec) => Call_GetWheelPosn((IntPtr)BaseAddress, wheel, ref outVec);
        public void PreprocessHierarchy() => Call_PreprocessHierarchy((IntPtr)BaseAddress);
        public void SetVehicleColour(byte prim, byte sec) => Call_SetVehicleColour((IntPtr)BaseAddress, prim, sec);
        public void SetVehicleComponentFlags(IntPtr component, uint flags) => Call_SetVehicleComponentFlags((IntPtr)BaseAddress, component, flags);
        public static void LoadVehicleColours() => Call_LoadVehicleColours();
        public static void DeleteVehicleColourTextures() => Call_DeleteVehicleColourTextures();
        public static void LoadEnvironmentMaps() => Call_LoadEnvironmentMaps();
        public static void ShutdownEnvironmentMaps() => Call_ShutdownEnvironmentMaps();

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_nLastPrimaryColorOffset = 0x30;
        private const int m_nLastSecondaryColorOffset = 0x31;
        private const int m_szGameNameOffset = 0x32;        // char[10]
        private const int m_nVehicleTypeOffset = 0x3C;      // eVehicleType
        private const int m_fWheelSizeOffset = 0x40;
        private const int m_nWheelModelIndexOffset = 0x44;
        private const int m_nHandlingIdOffset = 0x46;
        private const int m_nNumDoorsOffset = 0x48;
        private const int m_nVehicleClassOffset = 0x49;
        private const int m_nLvlOffset = 0x4A;
        private const int m_nNumExtrasOffset = 0x4B;
        private const int m_nFrqOffset = 0x4C;
        private const int m_nCompRulesOffset = 0x8C;
        private const int m_fBikeSteerAngleOffset = 0x90;
        private const int m_nNumColorVariationsOffset = 0x154;
        private const int m_nLastColorVariationOffset = 0x155;
        private const int m_nCurrentPrimaryColorOffset = 0x156;
        private const int m_nCurrentSecondaryColorOffset = 0x157;
        private const int m_pszAnimNameOffset = 0x170;

        /// <summary>Último color primario (m_nLastPrimaryColor).</summary>
        public sbyte LastPrimaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadSByte(BaseAddress + m_nLastPrimaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteSByte(BaseAddress + m_nLastPrimaryColorOffset, value);
        }

        /// <summary>Último color secundario (m_nLastSecondaryColor).</summary>
        public sbyte LastSecondaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadSByte(BaseAddress + m_nLastSecondaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteSByte(BaseAddress + m_nLastSecondaryColorOffset, value);
        }

        /// <summary>Nombre de juego del vehículo (m_szGameName, char[10]).</summary>
        public string GameName
        {
            get => Memory.ReadString(BaseAddress + m_szGameNameOffset, 10);
            set => Memory.WriteString(BaseAddress + m_szGameNameOffset, value, 10);
        }

        /// <summary>Tipo de vehículo (m_nVehicleType).</summary>
        public eVehicleType VehicleType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eVehicleType)Memory.ReadInt32(BaseAddress + m_nVehicleTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nVehicleTypeOffset, (int)value);
        }

        /// <summary>Tamaño de rueda (m_fWheelSize).</summary>
        public float WheelSize
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fWheelSizeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fWheelSizeOffset, value);
        }

        /// <summary>Modelo de rueda (m_nWheelModelIndex).</summary>
        public short WheelModelIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nWheelModelIndexOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nWheelModelIndexOffset, value);
        }

        /// <summary>ID de handling (m_nHandlingId).</summary>
        public short HandlingId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nHandlingIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nHandlingIdOffset, value);
        }

        /// <summary>Número de puertas (m_nNumDoors).</summary>
        public byte NumDoors
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumDoorsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumDoorsOffset, value);
        }

        /// <summary>Clase de vehículo (m_nVehicleClass).</summary>
        public byte VehicleClass
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nVehicleClassOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nVehicleClassOffset, value);
        }

        /// <summary>Nivel (m_nLvl).</summary>
        public byte Lvl
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nLvlOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nLvlOffset, value);
        }

        /// <summary>Número de extras (m_nNumExtras).</summary>
        public byte NumExtras
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumExtrasOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumExtrasOffset, value);
        }

        /// <summary>Frecuencia de radio (m_nFrq).</summary>
        public ushort Frq
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nFrqOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nFrqOffset, value);
        }

        /// <summary>Reglas de componentes (m_nCompRules, bitfield uint).</summary>
        public uint CompRules
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nCompRulesOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nCompRulesOffset, value);
        }

        /// <summary>Ángulo de dirección de moto (m_fBikeSteerAngle).</summary>
        public float BikeSteerAngle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fBikeSteerAngleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fBikeSteerAngleOffset, value);
        }

        /// <summary>Número de variaciones de color (m_nNumColorVariations).</summary>
        public byte NumColorVariations
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumColorVariationsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumColorVariationsOffset, value);
        }

        /// <summary>Última variación de color (m_nLastColorVariation).</summary>
        public byte LastColorVariation
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nLastColorVariationOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nLastColorVariationOffset, value);
        }

        /// <summary>Color primario actual (m_nCurrentPrimaryColor).</summary>
        public byte CurrentPrimaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCurrentPrimaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCurrentPrimaryColorOffset, value);
        }

        /// <summary>Color secundario actual (m_nCurrentSecondaryColor).</summary>
        public byte CurrentSecondaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCurrentSecondaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCurrentSecondaryColorOffset, value);
        }

        /// <summary>Puntero al nombre de animación (m_pszAnimName).</summary>
        public IntPtr AnimName
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pszAnimNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimNameOffset, value.ToInt32());
        }
    }
}
