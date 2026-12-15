using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using EasyHook;

namespace GTABridge.ViceCity
{
    public partial class CEntity
    {
        public static class Hook
        {
            public static LocalHook SetRwObjectAlpha(CEntity__SetRwObjectAlpha functionDelegate) => Memory.Hook((IntPtr)0x487990, functionDelegate);

            public static LocalHook ModifyMatrixForTreeInWind(CEntity__ModifyMatrixForTreeInWind functionDelegate) => Memory.Hook((IntPtr)0x487A20, functionDelegate);

            public static LocalHook SetupBigBuilding(CEntity__SetupBigBuilding functionDelegate) => Memory.Hook((IntPtr)0x487C70, functionDelegate);

            public static LocalHook GetDistanceFromCentreOfMassToBaseOfModel(CEntity__GetDistanceFromCentreOfMassToBaseOfModel functionDelegate) => Memory.Hook((IntPtr)0x487D10, functionDelegate);

            public static LocalHook GetIsOnScreenComplex(CEntity__GetIsOnScreenComplex functionDelegate) => Memory.Hook((IntPtr)0x488250, functionDelegate);

            public static LocalHook GetIsOnScreen(CEntity__GetIsOnScreen functionDelegate) => Memory.Hook((IntPtr)0x4885D0, functionDelegate);

            public static LocalHook GetIsVisible(CEntity__GetIsVisible functionDelegate) => Memory.Hook((IntPtr)0x488720, functionDelegate);

            public static LocalHook GetIsTouching(CEntity__GetIsTouching functionDelegate) => Memory.Hook((IntPtr)0x488740, functionDelegate);

            public static LocalHook HasPreRenderEffects(CEntity__HasPreRenderEffects functionDelegate) => Memory.Hook((IntPtr)0x489170, functionDelegate);

            public static LocalHook UpdateRpHAnim(CEntity__UpdateRpHAnim functionDelegate) => Memory.Hook((IntPtr)0x489330, functionDelegate);

            public static LocalHook UpdateRwFrame(CEntity__UpdateRwFrame functionDelegate) => Memory.Hook((IntPtr)0x489360, functionDelegate);

            public static LocalHook GetBoundCentre(CEntity__GetBoundCentre functionDelegate) => Memory.Hook((IntPtr)0x489380, functionDelegate);

            public static LocalHook DetachFromRwObject(CEntity__DetachFromRwObject functionDelegate) => Memory.Hook((IntPtr)0x489790, functionDelegate);

            public static LocalHook AttachToRwObject(CEntity__AttachToRwObject functionDelegate) => Memory.Hook((IntPtr)0x4897C0, functionDelegate);

            public static LocalHook PruneReferences(CEntity__PruneReferences functionDelegate) => Memory.Hook((IntPtr)0x4C69F0, functionDelegate);

            public static LocalHook ResolveReferences(CEntity__ResolveReferences functionDelegate) => Memory.Hook((IntPtr)0x4C6A30, functionDelegate);

            public static LocalHook CleanUpOldReference(CEntity__CleanUpOldReference functionDelegate) => Memory.Hook((IntPtr)0x4C6A80, functionDelegate);

            public static LocalHook RegisterReference(CEntity__RegisterReference functionDelegate) => Memory.Hook((IntPtr)0x4C6AC0, functionDelegate);

            public static LocalHook ProcessLightsForEntity(CEntity__ProcessLightsForEntity functionDelegate) => Memory.Hook((IntPtr)0x541590, functionDelegate);

            public static LocalHook IsEntityOccluded(CEntity__IsEntityOccluded functionDelegate) => Memory.Hook((IntPtr)0x634AE0, functionDelegate);
        }

        // VTable method: Add()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__Add(IntPtr thisArg);
        public void Add()
        {
            Memory.CallVirtualFunction<CEntity__Add>(_vtable.ToInt32(), 0)((IntPtr)BaseAddress);
        }

        // VTable method: Remove()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__Remove(IntPtr thisArg);
        public void Remove()
        {
            Memory.CallVirtualFunction<CEntity__Remove>(_vtable.ToInt32(), 1)((IntPtr)BaseAddress);
        }

        // VTable method: SetModelIndex(unsigned int modelIndex)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__SetModelIndex(IntPtr thisArg, uint modelIndex);
        public void SetModelIndex(uint modelIndex)
        {
            Memory.CallVirtualFunction<CEntity__SetModelIndex>(_vtable.ToInt32(), 3)((IntPtr)BaseAddress, modelIndex);
        }

        // VTable method: SetModelIndexNoCreate(unsigned int modelIndex)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__SetModelIndexNoCreate(IntPtr thisArg, uint modelIndex);
        public void SetModelIndexNoCreate(uint modelIndex)
        {
            Memory.CallVirtualFunction<CEntity__SetModelIndexNoCreate>(_vtable.ToInt32(), 4)((IntPtr)BaseAddress, modelIndex);
        }

        // VTable method: CreateRwObject()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__CreateRwObject(IntPtr thisArg);
        public void CreateRwObject()
        {
            Memory.CallVirtualFunction<CEntity__CreateRwObject>(_vtable.ToInt32(), 5)((IntPtr)BaseAddress);
        }

        // VTable method: DeleteRwObject()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__DeleteRwObject(IntPtr thisArg);
        public void DeleteRwObject()
        {
            Memory.CallVirtualFunction<CEntity__DeleteRwObject>(_vtable.ToInt32(), 6)((IntPtr)BaseAddress);
        }

        // VTable method: GetBoundRect(CRect& result)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__GetBoundRect(IntPtr thisArg, ref CRect result);
        public void GetBoundRect(ref CRect result)
        {
            Memory.CallVirtualFunction<CEntity__GetBoundRect>(_vtable.ToInt32(), 7)((IntPtr)BaseAddress, ref result);
        }

        // Partial method: GetBoundRect()
        public CRect GetBoundRect()
        {
            return GetBoundRectImpl(0x7);
        }

        // VTable method: ProcessControl()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__ProcessControl(IntPtr thisArg);
        public void ProcessControl()
        {
            Memory.CallVirtualFunction<CEntity__ProcessControl>(_vtable.ToInt32(), 8)((IntPtr)BaseAddress);
        }

        // VTable method: ProcessCollision()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__ProcessCollision(IntPtr thisArg);
        public void ProcessCollision()
        {
            Memory.CallVirtualFunction<CEntity__ProcessCollision>(_vtable.ToInt32(), 9)((IntPtr)BaseAddress);
        }

        // VTable method: ProcessShift()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__ProcessShift(IntPtr thisArg);
        public void ProcessShift()
        {
            Memory.CallVirtualFunction<CEntity__ProcessShift>(_vtable.ToInt32(), 10)((IntPtr)BaseAddress);
        }

        // VTable method: Teleport(CVector posn)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__Teleport(IntPtr thisArg, CVector posn);
        public void Teleport(CVector posn)
        {
            Memory.CallVirtualFunction<CEntity__Teleport>(_vtable.ToInt32(), 11)((IntPtr)BaseAddress, posn);
        }

        // VTable method: PreRender()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__PreRender(IntPtr thisArg);
        public void PreRender()
        {
            Memory.CallVirtualFunction<CEntity__PreRender>(_vtable.ToInt32(), 12)((IntPtr)BaseAddress);
        }

        // VTable method: Render()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__Render(IntPtr thisArg);
        public void Render()
        {
            Memory.CallVirtualFunction<CEntity__Render>(_vtable.ToInt32(), 13)((IntPtr)BaseAddress);
        }

        // VTable method: SetupLighting()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__SetupLighting(IntPtr thisArg);
        public int SetupLighting()
        {
            return Memory.CallVirtualFunction<CEntity__SetupLighting>(_vtable.ToInt32(), 14)((IntPtr)BaseAddress);
        }

        // VTable method: RemoveLighting(bool resetWorldColors)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__RemoveLighting(IntPtr thisArg, int resetWorldColors);
        public void RemoveLighting(int resetWorldColors)
        {
            Memory.CallVirtualFunction<CEntity__RemoveLighting>(_vtable.ToInt32(), 15)((IntPtr)BaseAddress, resetWorldColors);
        }

        // VTable method: FlagToDestroyWhenNextProcessed()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__FlagToDestroyWhenNextProcessed(IntPtr thisArg);
        public void FlagToDestroyWhenNextProcessed()
        {
            Memory.CallVirtualFunction<CEntity__FlagToDestroyWhenNextProcessed>(_vtable.ToInt32(), 16)((IntPtr)BaseAddress);
        }

        // Method: SetRwObjectAlpha(int alpha)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__SetRwObjectAlpha(IntPtr thisArg, int alpha);
        private static CEntity__SetRwObjectAlpha Call_CEntity__SetRwObjectAlphaStorage;
        private static CEntity__SetRwObjectAlpha Call_CEntity__SetRwObjectAlpha =>
            Call_CEntity__SetRwObjectAlphaStorage ?? (Call_CEntity__SetRwObjectAlphaStorage = Memory.CallFunction<CEntity__SetRwObjectAlpha>(0x487990));
        public void SetRwObjectAlpha(int alpha)
        {
            Call_CEntity__SetRwObjectAlpha((IntPtr)BaseAddress, alpha);
        }

        // Method: ModifyMatrixForTreeInWind()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__ModifyMatrixForTreeInWind(IntPtr thisArg);
        private static CEntity__ModifyMatrixForTreeInWind Call_CEntity__ModifyMatrixForTreeInWindStorage;
        private static CEntity__ModifyMatrixForTreeInWind Call_CEntity__ModifyMatrixForTreeInWind =>
            Call_CEntity__ModifyMatrixForTreeInWindStorage ?? (Call_CEntity__ModifyMatrixForTreeInWindStorage = Memory.CallFunction<CEntity__ModifyMatrixForTreeInWind>(0x487A20));
        public void ModifyMatrixForTreeInWind()
        {
            Call_CEntity__ModifyMatrixForTreeInWind((IntPtr)BaseAddress);
        }

        // Method: SetupBigBuilding()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__SetupBigBuilding(IntPtr thisArg);
        private static CEntity__SetupBigBuilding Call_CEntity__SetupBigBuildingStorage;
        private static CEntity__SetupBigBuilding Call_CEntity__SetupBigBuilding =>
            Call_CEntity__SetupBigBuildingStorage ?? (Call_CEntity__SetupBigBuildingStorage = Memory.CallFunction<CEntity__SetupBigBuilding>(0x487C70));
        public void SetupBigBuilding()
        {
            Call_CEntity__SetupBigBuilding((IntPtr)BaseAddress);
        }

        // Method: GetDistanceFromCentreOfMassToBaseOfModel()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate float CEntity__GetDistanceFromCentreOfMassToBaseOfModel(IntPtr thisArg);
        private static CEntity__GetDistanceFromCentreOfMassToBaseOfModel Call_CEntity__GetDistanceFromCentreOfMassToBaseOfModelStorage;
        private static CEntity__GetDistanceFromCentreOfMassToBaseOfModel Call_CEntity__GetDistanceFromCentreOfMassToBaseOfModel =>
            Call_CEntity__GetDistanceFromCentreOfMassToBaseOfModelStorage ?? (Call_CEntity__GetDistanceFromCentreOfMassToBaseOfModelStorage = Memory.CallFunction<CEntity__GetDistanceFromCentreOfMassToBaseOfModel>(0x487D10));
        public float GetDistanceFromCentreOfMassToBaseOfModel()
        {
            return Call_CEntity__GetDistanceFromCentreOfMassToBaseOfModel((IntPtr)BaseAddress);
        }

        // Method: GetIsOnScreenComplex()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__GetIsOnScreenComplex(IntPtr thisArg);
        private static CEntity__GetIsOnScreenComplex Call_CEntity__GetIsOnScreenComplexStorage;
        private static CEntity__GetIsOnScreenComplex Call_CEntity__GetIsOnScreenComplex =>
            Call_CEntity__GetIsOnScreenComplexStorage ?? (Call_CEntity__GetIsOnScreenComplexStorage = Memory.CallFunction<CEntity__GetIsOnScreenComplex>(0x488250));
        public int GetIsOnScreenComplex()
        {
            return Call_CEntity__GetIsOnScreenComplex((IntPtr)BaseAddress);
        }

        // Method: GetIsOnScreen()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__GetIsOnScreen(IntPtr thisArg);
        private static CEntity__GetIsOnScreen Call_CEntity__GetIsOnScreenStorage;
        private static CEntity__GetIsOnScreen Call_CEntity__GetIsOnScreen =>
            Call_CEntity__GetIsOnScreenStorage ?? (Call_CEntity__GetIsOnScreenStorage = Memory.CallFunction<CEntity__GetIsOnScreen>(0x4885D0));
        public int GetIsOnScreen()
        {
            return Call_CEntity__GetIsOnScreen((IntPtr)BaseAddress);
        }

        // Method: GetIsVisible()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__GetIsVisible(IntPtr thisArg);
        private static CEntity__GetIsVisible Call_CEntity__GetIsVisibleStorage;
        private static CEntity__GetIsVisible Call_CEntity__GetIsVisible =>
            Call_CEntity__GetIsVisibleStorage ?? (Call_CEntity__GetIsVisibleStorage = Memory.CallFunction<CEntity__GetIsVisible>(0x488720));
        public int GetIsVisible()
        {
            return Call_CEntity__GetIsVisible((IntPtr)BaseAddress);
        }

        // Method: GetIsTouching(CVector& posn, float radius)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__GetIsTouching(IntPtr thisArg, ref CVector posn, float radius);
        private static CEntity__GetIsTouching Call_CEntity__GetIsTouchingStorage;
        private static CEntity__GetIsTouching Call_CEntity__GetIsTouching =>
            Call_CEntity__GetIsTouchingStorage ?? (Call_CEntity__GetIsTouchingStorage = Memory.CallFunction<CEntity__GetIsTouching>(0x488740));
        public int GetIsTouching(ref CVector posn, float radius)
        {
            return Call_CEntity__GetIsTouching((IntPtr)BaseAddress, ref posn, radius);
        }

        // Method: HasPreRenderEffects()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__HasPreRenderEffects(IntPtr thisArg);
        private static CEntity__HasPreRenderEffects Call_CEntity__HasPreRenderEffectsStorage;
        private static CEntity__HasPreRenderEffects Call_CEntity__HasPreRenderEffects =>
            Call_CEntity__HasPreRenderEffectsStorage ?? (Call_CEntity__HasPreRenderEffectsStorage = Memory.CallFunction<CEntity__HasPreRenderEffects>(0x489170));
        public int HasPreRenderEffects()
        {
            return Call_CEntity__HasPreRenderEffects((IntPtr)BaseAddress);
        }

        // Method: UpdateRpHAnim()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__UpdateRpHAnim(IntPtr thisArg);
        private static CEntity__UpdateRpHAnim Call_CEntity__UpdateRpHAnimStorage;
        private static CEntity__UpdateRpHAnim Call_CEntity__UpdateRpHAnim =>
            Call_CEntity__UpdateRpHAnimStorage ?? (Call_CEntity__UpdateRpHAnimStorage = Memory.CallFunction<CEntity__UpdateRpHAnim>(0x489330));
        public void UpdateRpHAnim()
        {
            Call_CEntity__UpdateRpHAnim((IntPtr)BaseAddress);
        }

        // Method: UpdateRwFrame()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__UpdateRwFrame(IntPtr thisArg);
        private static CEntity__UpdateRwFrame Call_CEntity__UpdateRwFrameStorage;
        private static CEntity__UpdateRwFrame Call_CEntity__UpdateRwFrame =>
            Call_CEntity__UpdateRwFrameStorage ?? (Call_CEntity__UpdateRwFrameStorage = Memory.CallFunction<CEntity__UpdateRwFrame>(0x489360));
        public void UpdateRwFrame()
        {
            Call_CEntity__UpdateRwFrame((IntPtr)BaseAddress);
        }

        // Method: GetBoundCentre(CVector& result)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__GetBoundCentre(IntPtr thisArg, ref CVector result);
        private static CEntity__GetBoundCentre Call_CEntity__GetBoundCentreStorage;
        private static CEntity__GetBoundCentre Call_CEntity__GetBoundCentre =>
            Call_CEntity__GetBoundCentreStorage ?? (Call_CEntity__GetBoundCentreStorage = Memory.CallFunction<CEntity__GetBoundCentre>(0x489380));
        public void GetBoundCentre(ref CVector result)
        {
            Call_CEntity__GetBoundCentre((IntPtr)BaseAddress, ref result);
        }

        // Partial method: GetBoundCentre()
        public CVector GetBoundCentre()
        {
            return GetBoundCentreImpl(0x489380);
        }

        // Method: DetachFromRwObject()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__DetachFromRwObject(IntPtr thisArg);
        private static CEntity__DetachFromRwObject Call_CEntity__DetachFromRwObjectStorage;
        private static CEntity__DetachFromRwObject Call_CEntity__DetachFromRwObject =>
            Call_CEntity__DetachFromRwObjectStorage ?? (Call_CEntity__DetachFromRwObjectStorage = Memory.CallFunction<CEntity__DetachFromRwObject>(0x489790));
        public void DetachFromRwObject()
        {
            Call_CEntity__DetachFromRwObject((IntPtr)BaseAddress);
        }

        // Method: AttachToRwObject(RwObject* rwObject)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__AttachToRwObject(IntPtr thisArg, IntPtr rwObject);
        private static CEntity__AttachToRwObject Call_CEntity__AttachToRwObjectStorage;
        private static CEntity__AttachToRwObject Call_CEntity__AttachToRwObject =>
            Call_CEntity__AttachToRwObjectStorage ?? (Call_CEntity__AttachToRwObjectStorage = Memory.CallFunction<CEntity__AttachToRwObject>(0x4897C0));
        public void AttachToRwObject(IntPtr rwObject)
        {
            Call_CEntity__AttachToRwObject((IntPtr)BaseAddress, rwObject);
        }

        // Method: PruneReferences()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__PruneReferences(IntPtr thisArg);
        private static CEntity__PruneReferences Call_CEntity__PruneReferencesStorage;
        private static CEntity__PruneReferences Call_CEntity__PruneReferences =>
            Call_CEntity__PruneReferencesStorage ?? (Call_CEntity__PruneReferencesStorage = Memory.CallFunction<CEntity__PruneReferences>(0x4C69F0));
        public void PruneReferences()
        {
            Call_CEntity__PruneReferences((IntPtr)BaseAddress);
        }

        // Method: ResolveReferences()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__ResolveReferences(IntPtr thisArg);
        private static CEntity__ResolveReferences Call_CEntity__ResolveReferencesStorage;
        private static CEntity__ResolveReferences Call_CEntity__ResolveReferences =>
            Call_CEntity__ResolveReferencesStorage ?? (Call_CEntity__ResolveReferencesStorage = Memory.CallFunction<CEntity__ResolveReferences>(0x4C6A30));
        public void ResolveReferences()
        {
            Call_CEntity__ResolveReferences((IntPtr)BaseAddress);
        }

        // Method: CleanUpOldReference(CEntity** pEntity)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__CleanUpOldReference(IntPtr thisArg, IntPtr pEntity);
        private static CEntity__CleanUpOldReference Call_CEntity__CleanUpOldReferenceStorage;
        private static CEntity__CleanUpOldReference Call_CEntity__CleanUpOldReference =>
            Call_CEntity__CleanUpOldReferenceStorage ?? (Call_CEntity__CleanUpOldReferenceStorage = Memory.CallFunction<CEntity__CleanUpOldReference>(0x4C6A80));
        public void CleanUpOldReference(IntPtr pEntity)
        {
            Call_CEntity__CleanUpOldReference((IntPtr)BaseAddress, pEntity);
        }

        // Method: RegisterReference(CEntity** pEntity)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__RegisterReference(IntPtr thisArg, IntPtr pEntity);
        private static CEntity__RegisterReference Call_CEntity__RegisterReferenceStorage;
        private static CEntity__RegisterReference Call_CEntity__RegisterReference =>
            Call_CEntity__RegisterReferenceStorage ?? (Call_CEntity__RegisterReferenceStorage = Memory.CallFunction<CEntity__RegisterReference>(0x4C6AC0));
        public void RegisterReference(IntPtr pEntity)
        {
            Call_CEntity__RegisterReference((IntPtr)BaseAddress, pEntity);
        }

        // Method: ProcessLightsForEntity()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate void CEntity__ProcessLightsForEntity(IntPtr thisArg);
        private static CEntity__ProcessLightsForEntity Call_CEntity__ProcessLightsForEntityStorage;
        private static CEntity__ProcessLightsForEntity Call_CEntity__ProcessLightsForEntity =>
            Call_CEntity__ProcessLightsForEntityStorage ?? (Call_CEntity__ProcessLightsForEntityStorage = Memory.CallFunction<CEntity__ProcessLightsForEntity>(0x541590));
        public void ProcessLightsForEntity()
        {
            Call_CEntity__ProcessLightsForEntity((IntPtr)BaseAddress);
        }

        // Method: IsEntityOccluded()
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        public delegate int CEntity__IsEntityOccluded(IntPtr thisArg);
        private static CEntity__IsEntityOccluded Call_CEntity__IsEntityOccludedStorage;
        private static CEntity__IsEntityOccluded Call_CEntity__IsEntityOccluded =>
            Call_CEntity__IsEntityOccludedStorage ?? (Call_CEntity__IsEntityOccludedStorage = Memory.CallFunction<CEntity__IsEntityOccluded>(0x634AE0));
        public int IsEntityOccluded()
        {
            return Call_CEntity__IsEntityOccluded((IntPtr)BaseAddress);
        }
    }
}
