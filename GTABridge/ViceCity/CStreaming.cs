using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CStreaming wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CStreaming.h/.cpp) y contra el desensamblado
    /// (<c>LoadAllRequestedModels</c> 0x40B5F0 usa la base 0x94DDD0 con stride 0x14 para
    /// <c>ms_aInfoForModel</c>).
    /// </summary>
    public static class CStreaming
    {
        #region Variables globales
        public const int LoadingBigModelAddress = 0x6F7759;      // bool  ms_bLoadingBigModel
        public const int ImageOffsetsAddress = 0x7D1530;         // int[6] ms_imageOffsets
        public const int VehiclesLoadedAddress = 0x860F38;       // int[2] ms_vehiclesLoaded
        public const int PedGroupLoadedAddress = 0x861000;       // bool[16] ms_bIsPedFromPedGroupLoaded
        public const int StreamingBufferAddress = 0x94B840;      // char*& ms_pStreamingBuffer
        public const int ChannelErrorAddress = 0x94DB60;         // int ms_channelError
        public const int LastImageReadAddress = 0x94DBE4;        // int ms_lastImageRead
        /// <summary>CStreamingInfo* ms_aInfoForModel (array directo, stride 0x14) @ 0x94DDD0.</summary>
        public const int InfoForModelAddress = 0x94DDD0;
        public const int NumModelsRequestedAddress = 0x975354;   // int ms_numModelsRequested
        public const int ImageSizeAddress = 0x978578;            // int ms_imageSize
        public const int CurrentPedGrpAddress = 0x97F1F8;        // int ms_currentPedGrp
        public const int OldSectorXAddress = 0x97F2DC;          // int ms_oldSectorX
        public const int OldSectorYAddress = 0x97F2E0;          // int ms_oldSectorY
        public const int NumPedsLoadedAddress = 0x97F340;        // int ms_numPedsLoaded
        public const int NumPriorityRequestsAddress = 0x97F884;  // int ms_numPriorityRequests
        public const int StreamingBufferSizeAddress = 0xA0FC90;  // int ms_streamingBufferSize
        public const int ExtraObjectsDirAddress = 0xA10730;      // CDirectory*& ms_pExtraObjectsDir
        public const int DisableStreamingAddress = 0xA10B1E;     // bool ms_disableStreaming

        public static bool LoadingBigModel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(LoadingBigModelAddress);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(LoadingBigModelAddress, value);
        }

        public static IntPtr StreamingBuffer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(StreamingBufferAddress);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(StreamingBufferAddress, value.ToInt32());
        }

        public static int ChannelError
        {
            get => Memory.ReadInt32(ChannelErrorAddress);
            set => Memory.WriteInt32(ChannelErrorAddress, value);
        }

        public static int LastImageRead
        {
            get => Memory.ReadInt32(LastImageReadAddress);
            set => Memory.WriteInt32(LastImageReadAddress, value);
        }

        public static int NumModelsRequested
        {
            get => Memory.ReadInt32(NumModelsRequestedAddress);
            set => Memory.WriteInt32(NumModelsRequestedAddress, value);
        }

        public static int ImageSize
        {
            get => Memory.ReadInt32(ImageSizeAddress);
            set => Memory.WriteInt32(ImageSizeAddress, value);
        }

        public static int CurrentPedGrp
        {
            get => Memory.ReadInt32(CurrentPedGrpAddress);
            set => Memory.WriteInt32(CurrentPedGrpAddress, value);
        }

        public static int OldSectorX
        {
            get => Memory.ReadInt32(OldSectorXAddress);
            set => Memory.WriteInt32(OldSectorXAddress, value);
        }

        public static int OldSectorY
        {
            get => Memory.ReadInt32(OldSectorYAddress);
            set => Memory.WriteInt32(OldSectorYAddress, value);
        }

        public static int NumPedsLoaded
        {
            get => Memory.ReadInt32(NumPedsLoadedAddress);
            set => Memory.WriteInt32(NumPedsLoadedAddress, value);
        }

        public static int NumPriorityRequests
        {
            get => Memory.ReadInt32(NumPriorityRequestsAddress);
            set => Memory.WriteInt32(NumPriorityRequestsAddress, value);
        }

        public static int StreamingBufferSize
        {
            get => Memory.ReadInt32(StreamingBufferSizeAddress);
            set => Memory.WriteInt32(StreamingBufferSizeAddress, value);
        }

        public static IntPtr ExtraObjectsDir
        {
            get => (IntPtr)Memory.ReadInt32(ExtraObjectsDirAddress);
            set => Memory.WriteInt32(ExtraObjectsDirAddress, value.ToInt32());
        }

        public static bool DisableStreaming
        {
            get => Memory.Read1bBool(DisableStreamingAddress);
            set => Memory.Write1bBool(DisableStreamingAddress, value);
        }

        public static int GetImageOffset(int i) => Memory.ReadInt32(ImageOffsetsAddress + i * 4);
        public static int GetVehiclesLoaded(int i) => Memory.ReadInt32(VehiclesLoadedAddress + i * 4);
        public static bool GetPedFromGroupLoaded(int i) => Memory.Read1bBool(PedGroupLoadedAddress + i);

        /// <summary>Devuelve el <c>CStreamingInfo</c> de un modelo (array directo 0x94DDD0, stride 0x14).</summary>
        public static CStreamingInfo GetInfoForModel(int modelID)
            => new CStreamingInfo(InfoForModelAddress + modelID * (int)CStreamingInfo._Size);
        #endregion

        #region Implementadas en C# (no llaman a nativo)
        /// <summary>CStreaming::HasModelLoaded — lee m_nLoadState == LOADSTATE_LOADED.</summary>
        public static bool HasModelLoaded(int modelIndex)
            => GetInfoForModel(modelIndex).LoadState == StreamingLoadState.Loaded;
        #endregion

        #region Delegados
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntVoidFn(int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BoolVoidFn(bool b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecVoidFn(ref CVector v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrIntVoidFn(IntPtr p, int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrIntIntVoidFn(IntPtr p, int a, int b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrUIntVoidFn(IntPtr p, uint flags);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrF6UIntVoidFn(IntPtr p, float x1, float y1, float x2, float y2, float x3, float y3, uint flags);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecUIntVoidFn(ref CVector v, uint flags);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _StrIntVoidFn([MarshalAs(UnmanagedType.LPStr)] string name, int id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntStrIntVoidFn(int a, [MarshalAs(UnmanagedType.LPStr)] string name, int flags);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VoidBoolFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IntBoolFn(int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PtrIntBoolFn(IntPtr p, int a);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntIntVoidFn(int a, int b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntBoolIntFn(int a, bool b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint _IntUIntFn(int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate sbyte _IntSByteFn(int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate sbyte _IntStrIntSByteFn(int a, [MarshalAs(UnmanagedType.LPStr)] string name, int flags);
        #endregion

        #region Métodos
        public static void AddModelsToRequestList(ref CVector pos, uint streamingFlags) => Memory.CallFunction<_VecUIntVoidFn>(0x40EA10)(ref pos, streamingFlags);
        public static bool AddToLoadedVehiclesList(int modelIndex) => Memory.CallFunction<_IntBoolFn>(0x408B40)(modelIndex);
        public static bool AreAnimsUsedByRequestedModels(int animFileIndex) => Memory.CallFunction<_IntBoolFn>(0x40C9C0)(animFileIndex);
        public static void ConvertBufferToObject(IntPtr streamingBuffer, int modelIndex) => Memory.CallFunction<_PtrIntVoidFn>(0x40C1E0)(streamingBuffer, modelIndex);
        public static void DeleteAllRwObjects() => Memory.CallFunction<_VoidFn>(0x40F470)();
        public static void DeleteFarAwayRwObjects(ref CVector pos) => Memory.CallFunction<_VecVoidFn>(0x40F5E0)(ref pos);
        public static void DeleteRwObjectsAfterDeath(ref CVector pos) => Memory.CallFunction<_VecVoidFn>(0x40F200)(ref pos);
        public static void DeleteRwObjectsBehindCamera(int maxStreamingMemAllowed) => Memory.CallFunction<_IntVoidFn>(0x40CC70)(maxStreamingMemAllowed);
        public static bool DeleteRwObjectsBehindCameraInSectorList(IntPtr ptrList, int maxStreamingMemAllowed) => Memory.CallFunction<_PtrIntBoolFn>(0x40CBE0)(ptrList, maxStreamingMemAllowed);
        public static void DeleteRwObjectsInOverlapSectorList(IntPtr ptrList, int sectorX, int sectorY) => Memory.CallFunction<_PtrIntIntVoidFn>(0x40F0F0)(ptrList, sectorX, sectorY);
        public static bool DeleteRwObjectsNotInFrustumInSectorList(IntPtr ptrList, int maxStreamingMemAllowed) => Memory.CallFunction<_PtrIntBoolFn>(0x40CB50)(ptrList, maxStreamingMemAllowed);
        public static void FinishLoadingLargeFile(IntPtr streamingBuffer, int modelID) => Memory.CallFunction<_PtrIntVoidFn>(0x40C770)(streamingBuffer, modelID);
        public static void FlushChannels() => Memory.CallFunction<_VoidFn>(0x40B580)();
        public static void FlushRequestList() => Memory.CallFunction<_VoidFn>(0x40B4D0)();
        public static uint GetCdImageOffset(int cdPosn) => Memory.CallFunction<_IntUIntFn>(0x40BC30)(cdPosn);
        public static int GetNextFileOnCd(int cdOffset, bool onlyPriorityRequests) => Memory.CallFunction<_IntBoolIntFn>(0x40BCA0)(cdOffset, onlyPriorityRequests);
        public static bool HasSpecialCharLoaded(int specialSlotId) => Memory.CallFunction<_IntBoolFn>(0x409A10)(specialSlotId);
        public static void IHaveUsedStreamingMemory() => Memory.CallFunction<_VoidFn>(0x40C170)();
        public static void ImGonnaUseStreamingMemory() => Memory.CallFunction<_VoidFn>(0x40C180)();
        public static void Init() => Memory.CallFunction<_VoidFn>(0x410800)();
        public static void InitChannels() => Memory.CallFunction<_VoidFn>(0x4100A0)();
        public static void InstanceLoadedModels(ref CVector pos) => Memory.CallFunction<_VecVoidFn>(0x40E4E0)(ref pos);
        public static bool IsObjectInCdImage(int modelIndex) => Memory.CallFunction<_IntBoolFn>(0x40E4C0)(modelIndex);
        public static bool IsTxdUsedByRequestedModels(int txdIndex) => Memory.CallFunction<_IntBoolFn>(0x40CA90)(txdIndex);
        public static void LoadAllRequestedModels(bool onlyPriorityRequests) => Memory.CallFunction<_BoolVoidFn>(0x40B5F0)(onlyPriorityRequests);
        public static void LoadBigBuildingsWhenNeeded() => Memory.CallFunction<_VoidFn>(0x40DFB0)();
        public static void LoadCdDirectory(string fileName, int id) => Memory.CallFunction<_StrIntVoidFn>(0x40FBC0)(fileName, id);
        public static void LoadCdDirectory() => Memory.CallFunction<_VoidFn>(0x40FE00)();
        public static void LoadInitialPeds() => Memory.CallFunction<_VoidFn>(0x40AA30)();
        public static void LoadInitialVehicles() => Memory.CallFunction<_VoidFn>(0x409940)();
        public static void LoadInitialWeapons() => Memory.CallFunction<_VoidFn>(0x40AA10)();
        public static void LoadScene(ref CVector pos) => Memory.CallFunction<_VecVoidFn>(0x40AF60)(ref pos);
        public static void LoadSceneCollision(ref CVector pos) => Memory.CallFunction<_VecVoidFn>(0x40AF30)(ref pos);
        public static void MakeSpaceFor(int memoryToCleanSize) => Memory.CallFunction<_IntVoidFn>(0x40C190)(memoryToCleanSize);
        public static void MemoryCardLoad(IntPtr buffer, uint num) => Memory.CallFunction<_PtrUIntVoidFn>(0x408A20)(buffer, num);
        public static void MemoryCardSave(IntPtr text, IntPtr num) => Memory.CallFunction<_PtrVoidFn>(0x408A60)(text);
        public static void ProcessEntitiesInSectorList(IntPtr ptrList, uint streamingFlags) => Memory.CallFunction<_PtrUIntVoidFn>(0x40E7B0)(ptrList, streamingFlags);
        public static void ProcessEntitiesInSectorList(IntPtr ptrList, float x1, float y1, float x2, float y2, float x3, float y3, uint streamingFlags) => Memory.CallFunction<_PtrF6UIntVoidFn>(0x40E870)(ptrList, x1, y1, x2, y2, x3, y3, streamingFlags);
        public static bool ProcessLoadingChannel(int channelIndex) => Memory.CallFunction<_IntBoolFn>(0x40BEB0)(channelIndex);
        public static void ReInit() => Memory.CallFunction<_VoidFn>(0x40FEC0)();
        public static void RemoveBuildings(int levelID) => Memory.CallFunction<_IntVoidFn>(0x40DD00)(levelID);
        public static sbyte RemoveBuildingsNotInArea(int levelID) => Memory.CallFunction<_IntSByteFn>(0x40DAA0)(levelID);
        public static void RemoveCurrentZonesModels() => Memory.CallFunction<_VoidFn>(0x409AE0)();
        public static void RemoveIslandsNotUsed(int levelID) => Memory.CallFunction<_IntVoidFn>(0x40D890)(levelID);
        public static bool RemoveLeastUsedModel(int streamingFlags) => Memory.CallFunction<_IntBoolFn>(0x40D5A0)(streamingFlags);
        public static bool RemoveLoadedVehicle() => Memory.CallFunction<_VoidBoolFn>(0x408AA0)();
        public static bool RemoveLoadedZoneModel() => Memory.CallFunction<_VoidBoolFn>(0x409A50)();
        public static void RemoveModel(int modelIndex) => Memory.CallFunction<_IntVoidFn>(0x40D6E0)(modelIndex);
        public static void RemoveUnusedBigBuildings(int levelID) => Memory.CallFunction<_IntVoidFn>(0x40D9B0)(levelID);
        public static void RemoveUnusedBuildings(int levelID) => Memory.CallFunction<_IntVoidFn>(0x40DF80)(levelID);
        public static void RemoveUnusedModelsInLoadedList() => Memory.CallFunction<_VoidFn>(0x40D6D0)();
        public static void RequestBigBuildings(int levelID) => Memory.CallFunction<_IntVoidFn>(0x40E260)(levelID);
        public static void RequestModel(int modelIndex, int streamingFlags) => Memory.CallFunction<_IntIntVoidFn>(0x40E310)(modelIndex, streamingFlags);
        public static void RequestModel(int modelIndex, StreamingFlags flags) => RequestModel(modelIndex, (int)flags);
        public static void RequestModelStream(int channelId) => Memory.CallFunction<_IntVoidFn>(0x40B8A0)(channelId);
        public static void RequestSpecialChar(int specialSlotId, string name, int streamingFlags) => Memory.CallFunction<_IntStrIntVoidFn>(0x409A30)(specialSlotId, name, streamingFlags);
        public static sbyte RequestSpecialModel(int specialModelId, string name, int streamingFlags) => Memory.CallFunction<_IntStrIntSByteFn>(0x40AA60)(specialModelId, name, streamingFlags);
        public static void RetryLoadFile(int channel) => Memory.CallFunction<_IntVoidFn>(0x40ED80)(channel);
        public static void SetMissionDoesntRequireModel(int modelIndex) => Memory.CallFunction<_IntVoidFn>(0x40AD60)(modelIndex);
        public static void SetMissionDoesntRequireSpecialChar(int specialSlotId) => Memory.CallFunction<_IntVoidFn>(0x409970)(specialSlotId);
        public static void SetModelIsDeletable(int modelIndex) => Memory.CallFunction<_IntVoidFn>(0x40AEA0)(modelIndex);
        public static void SetModelTxdIsDeletable(int modelIndex) => Memory.CallFunction<_IntVoidFn>(0x40ADF0)(modelIndex);
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x410060)();
        public static void StreamVehiclesAndPeds() => Memory.CallFunction<_VoidFn>(0x408C90)();
        public static void StreamZoneModels(ref CVector pos) => Memory.CallFunction<_VecVoidFn>(0x40A050)(ref pos);
        public static void Update() => Memory.CallFunction<_VoidFn>(0x40EE80)();
        #endregion
    }
}
