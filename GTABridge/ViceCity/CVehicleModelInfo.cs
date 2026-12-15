using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CVehicleModelInfo wrapper (Vice City 1.0 EN). Size: 0x174. Offsets verified against plugin-sdk (CVehicleModelInfo.h) and method/global addresses against CVehicleModelInfo.cpp (10en).</summary>
    public class CVehicleModelInfo : CClumpModelInfo
    {
        /// <summary>Native sizeof(CVehicleModelInfo).</summary>
        public new const int Size = 0x174;

        public CVehicleModelInfo(IntPtr address) : base(address) { }
        public CVehicleModelInfo(int address) : base(address) { }

        // --- Method addresses (VC 1.0 EN) ---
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

        private static _ThisPtrPtrVoidFn Call_AvoidSameVehicleColourStorage;
        private static _ThisPtrPtrVoidFn Call_AvoidSameVehicleColour =>
            Call_AvoidSameVehicleColourStorage ?? (Call_AvoidSameVehicleColourStorage = Memory.CallFunction<_ThisPtrPtrVoidFn>(AvoidSameVehicleColourAddr));
        private static _ThisIntFn Call_ChooseComponentStorage;
        private static _ThisIntFn Call_ChooseComponent =>
            Call_ChooseComponentStorage ?? (Call_ChooseComponentStorage = Memory.CallFunction<_ThisIntFn>(ChooseComponentAddr));
        private static _ThisIntFn Call_ChooseSecondComponentStorage;
        private static _ThisIntFn Call_ChooseSecondComponent =>
            Call_ChooseSecondComponentStorage ?? (Call_ChooseSecondComponentStorage = Memory.CallFunction<_ThisIntFn>(ChooseSecondComponentAddr));
        private static _ThisRefBRefBVoidFn Call_ChooseVehicleColourStorage;
        private static _ThisRefBRefBVoidFn Call_ChooseVehicleColour =>
            Call_ChooseVehicleColourStorage ?? (Call_ChooseVehicleColourStorage = Memory.CallFunction<_ThisRefBRefBVoidFn>(ChooseVehicleColourAddr));
        private static _ThisIntFn Call_FindEditableMaterialListStorage;
        private static _ThisIntFn Call_FindEditableMaterialList =>
            Call_FindEditableMaterialListStorage ?? (Call_FindEditableMaterialListStorage = Memory.CallFunction<_ThisIntFn>(FindEditableMaterialListAddr));
        private static _IntIntFn Call_GetMaximumNumberOfPassengersFromNumberOfDoorsStorage;
        private static _IntIntFn Call_GetMaximumNumberOfPassengersFromNumberOfDoors =>
            Call_GetMaximumNumberOfPassengersFromNumberOfDoorsStorage ?? (Call_GetMaximumNumberOfPassengersFromNumberOfDoorsStorage = Memory.CallFunction<_IntIntFn>(GetMaximumNumberOfPassengersFromNumberOfDoorsAddr));
        private static _ThisIntRefVecVoidFn Call_GetWheelPosnStorage;
        private static _ThisIntRefVecVoidFn Call_GetWheelPosn =>
            Call_GetWheelPosnStorage ?? (Call_GetWheelPosnStorage = Memory.CallFunction<_ThisIntRefVecVoidFn>(GetWheelPosnAddr));
        private static _ThisVoidFn Call_PreprocessHierarchyStorage;
        private static _ThisVoidFn Call_PreprocessHierarchy =>
            Call_PreprocessHierarchyStorage ?? (Call_PreprocessHierarchyStorage = Memory.CallFunction<_ThisVoidFn>(PreprocessHierarchyAddr));
        private static _ThisBBVoidFn Call_SetVehicleColourStorage;
        private static _ThisBBVoidFn Call_SetVehicleColour =>
            Call_SetVehicleColourStorage ?? (Call_SetVehicleColourStorage = Memory.CallFunction<_ThisBBVoidFn>(SetVehicleColourAddr));
        private static _ThisPtrUIntVoidFn Call_SetVehicleComponentFlagsStorage;
        private static _ThisPtrUIntVoidFn Call_SetVehicleComponentFlags =>
            Call_SetVehicleComponentFlagsStorage ?? (Call_SetVehicleComponentFlagsStorage = Memory.CallFunction<_ThisPtrUIntVoidFn>(SetVehicleComponentFlagsAddr));
        private static _VoidFn Call_LoadVehicleColoursStorage;
        private static _VoidFn Call_LoadVehicleColours =>
            Call_LoadVehicleColoursStorage ?? (Call_LoadVehicleColoursStorage = Memory.CallFunction<_VoidFn>(LoadVehicleColoursAddr));
        private static _VoidFn Call_DeleteVehicleColourTexturesStorage;
        private static _VoidFn Call_DeleteVehicleColourTextures =>
            Call_DeleteVehicleColourTexturesStorage ?? (Call_DeleteVehicleColourTexturesStorage = Memory.CallFunction<_VoidFn>(DeleteVehicleColourTexturesAddr));
        private static _VoidFn Call_LoadEnvironmentMapsStorage;
        private static _VoidFn Call_LoadEnvironmentMaps =>
            Call_LoadEnvironmentMapsStorage ?? (Call_LoadEnvironmentMapsStorage = Memory.CallFunction<_VoidFn>(LoadEnvironmentMapsAddr));
        private static _VoidFn Call_ShutdownEnvironmentMapsStorage;
        private static _VoidFn Call_ShutdownEnvironmentMaps =>
            Call_ShutdownEnvironmentMapsStorage ?? (Call_ShutdownEnvironmentMapsStorage = Memory.CallFunction<_VoidFn>(ShutdownEnvironmentMapsAddr));

        // --- Static globals (VC 1.0 EN) ---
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

        // --- Methods ---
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

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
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

        /// <summary>Last primary colour (m_nLastPrimaryColor).</summary>
        public sbyte LastPrimaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadSByte(BaseAddress + m_nLastPrimaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteSByte(BaseAddress + m_nLastPrimaryColorOffset, value);
        }

        /// <summary>Last secondary colour (m_nLastSecondaryColor).</summary>
        public sbyte LastSecondaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadSByte(BaseAddress + m_nLastSecondaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteSByte(BaseAddress + m_nLastSecondaryColorOffset, value);
        }

        /// <summary>Game name of the vehicle (m_szGameName, char[10]).</summary>
        public string GameName
        {
            get => Memory.ReadString(BaseAddress + m_szGameNameOffset, 10);
            set => Memory.WriteString(BaseAddress + m_szGameNameOffset, value, 10);
        }

        /// <summary>Vehicle type (m_nVehicleType).</summary>
        public eVehicleType VehicleType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eVehicleType)Memory.ReadInt32(BaseAddress + m_nVehicleTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nVehicleTypeOffset, (int)value);
        }

        /// <summary>Wheel size (m_fWheelSize).</summary>
        public float WheelSize
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fWheelSizeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fWheelSizeOffset, value);
        }

        /// <summary>Wheel model (m_nWheelModelIndex).</summary>
        public short WheelModelIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nWheelModelIndexOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nWheelModelIndexOffset, value);
        }

        /// <summary>Handling ID (m_nHandlingId).</summary>
        public short HandlingId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nHandlingIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nHandlingIdOffset, value);
        }

        /// <summary>Number of doors (m_nNumDoors).</summary>
        public byte NumDoors
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumDoorsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumDoorsOffset, value);
        }

        /// <summary>Vehicle class (m_nVehicleClass).</summary>
        public byte VehicleClass
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nVehicleClassOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nVehicleClassOffset, value);
        }

        /// <summary>Level (m_nLvl).</summary>
        public byte Lvl
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nLvlOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nLvlOffset, value);
        }

        /// <summary>Number of extras (m_nNumExtras).</summary>
        public byte NumExtras
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumExtrasOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumExtrasOffset, value);
        }

        /// <summary>Radio frequency (m_nFrq).</summary>
        public ushort Frq
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nFrqOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nFrqOffset, value);
        }

        /// <summary>Component rules (m_nCompRules, uint bitfield).</summary>
        public uint CompRules
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nCompRulesOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nCompRulesOffset, value);
        }

        /// <summary>Bike steering angle (m_fBikeSteerAngle).</summary>
        public float BikeSteerAngle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fBikeSteerAngleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fBikeSteerAngleOffset, value);
        }

        /// <summary>Number of colour variations (m_nNumColorVariations).</summary>
        public byte NumColorVariations
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumColorVariationsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumColorVariationsOffset, value);
        }

        /// <summary>Last colour variation (m_nLastColorVariation).</summary>
        public byte LastColorVariation
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nLastColorVariationOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nLastColorVariationOffset, value);
        }

        /// <summary>Current primary colour (m_nCurrentPrimaryColor).</summary>
        public byte CurrentPrimaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCurrentPrimaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCurrentPrimaryColorOffset, value);
        }

        /// <summary>Current secondary colour (m_nCurrentSecondaryColor).</summary>
        public byte CurrentSecondaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCurrentSecondaryColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCurrentSecondaryColorOffset, value);
        }

        /// <summary>Pointer to the animation name (m_pszAnimName).</summary>
        public IntPtr AnimName
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pszAnimNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimNameOffset, value.ToInt32());
        }
    }
}
