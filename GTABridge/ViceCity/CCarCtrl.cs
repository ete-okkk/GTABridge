using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CCarCtrl wrapper (Vice City 1.0 EN). Static functions only (cdecl). Addresses verified against plugin-sdk (CCarCtrl.cpp).</summary>
    public static class CCarCtrl
    {
        private const int AddToLoadedVehicleArrayAddr = 0x4267D0;
        private const int AddToVehicleArrayAddr = 0x426820;
        private const int ChooseCarModelAddr = 0x426AA0;
        private const int ChooseCarModelToLoadAddr = 0x426A30;
        private const int ChooseCarRatingAddr = 0x426D40;
        private const int ChooseModelAddr = 0x426B40;
        private const int ChoosePoliceCarModelAddr = 0x426850;
        private const int ClearInterestingVehicleListAddr = 0x41D300;
        private const int DragCarToPointAddr = 0x4208B0;
        private const int FindAngleToWeaveThroughTrafficAddr = 0x423C00;
        private const int FindLinksToGoWithTheseNodesAddr = 0x41CC20;
        private const int FindMaximumSpeedForThisCarInTrafficAddr = 0x425880;
        private const int FindPathDirectionAddr = 0x421DC0;
        private const int GenerateEmergencyServicesCarAddr = 0x41C940;
        private const int GenerateOneEmergencyServicesCarAddr = 0x41C460;
        private const int GenerateOneRandomCarAddr = 0x426DB0;
        private const int GenerateRandomCarsAddr = 0x4292A0;
        private const int InitAddr = 0x4293D0;
        private const int IsThisVehicleInterestingAddr = 0x41D350;
        private const int JoinCarWithRoadSystemAddr = 0x41D000;
        private const int JoinCarWithRoadSystemGotoCoorsAddr = 0x41CEB0;
        private const int MapCouldMoveInThisAreaAddr = 0x41C2F0;
        private const int PickNextNodeAccordingStrategyAddr = 0x422A10;
        private const int PickNextNodeRandomlyAddr = 0x421F70;
        private const int PickNextNodeToChaseCarAddr = 0x4213A0;
        private const int PickNextNodeToFollowPathAddr = 0x420D50;
        private const int PossiblyRemoveVehicleAddr = 0x426030;
        private const int ReInitAddr = 0x429320;
        private const int RegisterVehicleOfInterestAddr = 0x41D370;
        private const int RemoveCarsIfThePoolGetsFullAddr = 0x4264C0;
        private const int RemoveDistantCarsAddr = 0x426640;
        private const int RemoveFromInterestingVehicleListAddr = 0x41D320;
        private const int RemoveFromLoadedVehicleArrayAddr = 0x426740;
        private const int ScanForPedDangerAddr = 0x4255E0;
        private const int SlowCarDownForCarsSectorListAddr = 0x424B50;
        private const int SlowCarDownForOtherCarAddr = 0x424780;
        private const int SlowCarDownForPedsSectorListAddr = 0x424C70;
        private const int SlowCarOnRailsDownForTrafficAndLightsAddr = 0x4254C0;
        private const int SteerAIBoatWithPhysicsAttackingPlayerAddr = 0x41DFA0;
        private const int SteerAIBoatWithPhysicsHeadingForTargetAddr = 0x41E2D0;
        private const int SteerAICarBlockingPlayerForwardAndBackAddr = 0x41E520;
        private const int SteerAICarWithPhysicsAddr = 0x420580;
        private const int SteerAICarWithPhysicsFollowPathAddr = 0x41EEE0;
        private const int SteerAICarWithPhysicsHeadingForTargetAddr = 0x41EAB0;
        private const int SteerAICarWithPhysicsTryingToBlockTarget_StopAddr = 0x41E830;
        private const int SteerAICarWithPhysics_OnlyMissionAddr = 0x41FD10;
        private const int SteerAIHeliTowardsTargetCoorsAddr = 0x41D900;
        private const int SteerAIPlaneTowardsTargetCoorsAddr = 0x41D410;
        private const int SwitchVehicleToRealPhysicsAddr = 0x41D2D0;
        private const int TestCollisionBetween2MovingRectsAddr = 0x424210;
        private const int UpdateCarCountAddr = 0x41C350;
        private const int UpdateCarOnRailsAddr = 0x425BF0;
        private const int WeaveThroughCarsSectorListAddr = 0x423490;
        private const int WeaveThroughObjectsSectorListAddr = 0x422B00;
        private const int WeaveThroughPedsSectorListAddr = 0x4230F0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IIIFn(int a, int b, int c);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IIFn(int a, int b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IFn(int a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrRefIntFn(IntPtr p, ref int b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _NoArgIntFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PtrBoolFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _PtrFloatFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate sbyte _IIISByteFn(int a, int b, int c);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate sbyte _PtrSByteFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _UIntVecBoolFn(uint model, CVector coord);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _FFBoolFn(float a, float b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _PtrPtrFFFn(IntPtr p, IntPtr q, float a, float b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PtrVecBoolFn(IntPtr p, CVector v, bool b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrFFPtrFn(IntPtr p, float a, float b, IntPtr q);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrRefVecFn(IntPtr p, ref CVector v);

        private static _IIIFn Call_AddToLoadedVehicleArrayStorage;
        private static _IIIFn Call_AddToLoadedVehicleArray =>
            Call_AddToLoadedVehicleArrayStorage ?? (Call_AddToLoadedVehicleArrayStorage = Memory.CallFunction<_IIIFn>(AddToLoadedVehicleArrayAddr));
        private static _IIFn Call_AddToVehicleArrayStorage;
        private static _IIFn Call_AddToVehicleArray =>
            Call_AddToVehicleArrayStorage ?? (Call_AddToVehicleArrayStorage = Memory.CallFunction<_IIFn>(AddToVehicleArrayAddr));
        private static _IFn Call_ChooseCarModelStorage;
        private static _IFn Call_ChooseCarModel =>
            Call_ChooseCarModelStorage ?? (Call_ChooseCarModelStorage = Memory.CallFunction<_IFn>(ChooseCarModelAddr));
        private static _IFn Call_ChooseCarModelToLoadStorage;
        private static _IFn Call_ChooseCarModelToLoad =>
            Call_ChooseCarModelToLoadStorage ?? (Call_ChooseCarModelToLoadStorage = Memory.CallFunction<_IFn>(ChooseCarModelToLoadAddr));
        private static _PtrFn Call_ChooseCarRatingStorage;
        private static _PtrFn Call_ChooseCarRating =>
            Call_ChooseCarRatingStorage ?? (Call_ChooseCarRatingStorage = Memory.CallFunction<_PtrFn>(ChooseCarRatingAddr));
        private static _PtrRefIntFn Call_ChooseModelStorage;
        private static _PtrRefIntFn Call_ChooseModel =>
            Call_ChooseModelStorage ?? (Call_ChooseModelStorage = Memory.CallFunction<_PtrRefIntFn>(ChooseModelAddr));
        private static _NoArgIntFn Call_ChoosePoliceCarModelStorage;
        private static _NoArgIntFn Call_ChoosePoliceCarModel =>
            Call_ChoosePoliceCarModelStorage ?? (Call_ChoosePoliceCarModelStorage = Memory.CallFunction<_NoArgIntFn>(ChoosePoliceCarModelAddr));
        private static _VoidFn Call_ClearInterestingVehicleListStorage;
        private static _VoidFn Call_ClearInterestingVehicleList =>
            Call_ClearInterestingVehicleListStorage ?? (Call_ClearInterestingVehicleListStorage = Memory.CallFunction<_VoidFn>(ClearInterestingVehicleListAddr));
        private static _PtrRefVecFn Call_DragCarToPointStorage;
        private static _PtrRefVecFn Call_DragCarToPoint =>
            Call_DragCarToPointStorage ?? (Call_DragCarToPointStorage = Memory.CallFunction<_PtrRefVecFn>(DragCarToPointAddr));
        private static _PtrPtrFFFn Call_FindAngleToWeaveThroughTrafficStorage;
        private static _PtrPtrFFFn Call_FindAngleToWeaveThroughTraffic =>
            Call_FindAngleToWeaveThroughTrafficStorage ?? (Call_FindAngleToWeaveThroughTrafficStorage = Memory.CallFunction<_PtrPtrFFFn>(FindAngleToWeaveThroughTrafficAddr));
        private static _PtrFn Call_FindLinksToGoWithTheseNodesStorage;
        private static _PtrFn Call_FindLinksToGoWithTheseNodes =>
            Call_FindLinksToGoWithTheseNodesStorage ?? (Call_FindLinksToGoWithTheseNodesStorage = Memory.CallFunction<_PtrFn>(FindLinksToGoWithTheseNodesAddr));
        private static _PtrFloatFn Call_FindMaximumSpeedForThisCarInTrafficStorage;
        private static _PtrFloatFn Call_FindMaximumSpeedForThisCarInTraffic =>
            Call_FindMaximumSpeedForThisCarInTrafficStorage ?? (Call_FindMaximumSpeedForThisCarInTrafficStorage = Memory.CallFunction<_PtrFloatFn>(FindMaximumSpeedForThisCarInTrafficAddr));
        private static _IIISByteFn Call_FindPathDirectionStorage;
        private static _IIISByteFn Call_FindPathDirection =>
            Call_FindPathDirectionStorage ?? (Call_FindPathDirectionStorage = Memory.CallFunction<_IIISByteFn>(FindPathDirectionAddr));
        private static _VoidFn Call_GenerateEmergencyServicesCarStorage;
        private static _VoidFn Call_GenerateEmergencyServicesCar =>
            Call_GenerateEmergencyServicesCarStorage ?? (Call_GenerateEmergencyServicesCarStorage = Memory.CallFunction<_VoidFn>(GenerateEmergencyServicesCarAddr));
        private static _UIntVecBoolFn Call_GenerateOneEmergencyServicesCarStorage;
        private static _UIntVecBoolFn Call_GenerateOneEmergencyServicesCar =>
            Call_GenerateOneEmergencyServicesCarStorage ?? (Call_GenerateOneEmergencyServicesCarStorage = Memory.CallFunction<_UIntVecBoolFn>(GenerateOneEmergencyServicesCarAddr));
        private static _VoidFn Call_GenerateOneRandomCarStorage;
        private static _VoidFn Call_GenerateOneRandomCar =>
            Call_GenerateOneRandomCarStorage ?? (Call_GenerateOneRandomCarStorage = Memory.CallFunction<_VoidFn>(GenerateOneRandomCarAddr));
        private static _VoidFn Call_GenerateRandomCarsStorage;
        private static _VoidFn Call_GenerateRandomCars =>
            Call_GenerateRandomCarsStorage ?? (Call_GenerateRandomCarsStorage = Memory.CallFunction<_VoidFn>(GenerateRandomCarsAddr));
        private static _VoidFn Call_InitStorage;
        private static _VoidFn Call_Init =>
            Call_InitStorage ?? (Call_InitStorage = Memory.CallFunction<_VoidFn>(InitAddr));
        private static _PtrBoolFn Call_IsThisVehicleInterestingStorage;
        private static _PtrBoolFn Call_IsThisVehicleInteresting =>
            Call_IsThisVehicleInterestingStorage ?? (Call_IsThisVehicleInterestingStorage = Memory.CallFunction<_PtrBoolFn>(IsThisVehicleInterestingAddr));
        private static _PtrVoidFn Call_JoinCarWithRoadSystemStorage;
        private static _PtrVoidFn Call_JoinCarWithRoadSystem =>
            Call_JoinCarWithRoadSystemStorage ?? (Call_JoinCarWithRoadSystemStorage = Memory.CallFunction<_PtrVoidFn>(JoinCarWithRoadSystemAddr));
        private static _PtrVecBoolFn Call_JoinCarWithRoadSystemGotoCoorsStorage;
        private static _PtrVecBoolFn Call_JoinCarWithRoadSystemGotoCoors =>
            Call_JoinCarWithRoadSystemGotoCoorsStorage ?? (Call_JoinCarWithRoadSystemGotoCoorsStorage = Memory.CallFunction<_PtrVecBoolFn>(JoinCarWithRoadSystemGotoCoorsAddr));
        private static _FFBoolFn Call_MapCouldMoveInThisAreaStorage;
        private static _FFBoolFn Call_MapCouldMoveInThisArea =>
            Call_MapCouldMoveInThisAreaStorage ?? (Call_MapCouldMoveInThisAreaStorage = Memory.CallFunction<_FFBoolFn>(MapCouldMoveInThisAreaAddr));
        private static _PtrSByteFn Call_PickNextNodeAccordingStrategyStorage;
        private static _PtrSByteFn Call_PickNextNodeAccordingStrategy =>
            Call_PickNextNodeAccordingStrategyStorage ?? (Call_PickNextNodeAccordingStrategyStorage = Memory.CallFunction<_PtrSByteFn>(PickNextNodeAccordingStrategyAddr));
        private static _PtrFn Call_PickNextNodeRandomlyStorage;
        private static _PtrFn Call_PickNextNodeRandomly =>
            Call_PickNextNodeRandomlyStorage ?? (Call_PickNextNodeRandomlyStorage = Memory.CallFunction<_PtrFn>(PickNextNodeRandomlyAddr));
        private static _PtrFFPtrFn Call_PickNextNodeToChaseCarStorage;
        private static _PtrFFPtrFn Call_PickNextNodeToChaseCar =>
            Call_PickNextNodeToChaseCarStorage ?? (Call_PickNextNodeToChaseCarStorage = Memory.CallFunction<_PtrFFPtrFn>(PickNextNodeToChaseCarAddr));
        private static _PtrBoolFn Call_PickNextNodeToFollowPathStorage;
        private static _PtrBoolFn Call_PickNextNodeToFollowPath =>
            Call_PickNextNodeToFollowPathStorage ?? (Call_PickNextNodeToFollowPathStorage = Memory.CallFunction<_PtrBoolFn>(PickNextNodeToFollowPathAddr));
        private static _PtrVoidFn Call_PossiblyRemoveVehicleStorage;
        private static _PtrVoidFn Call_PossiblyRemoveVehicle =>
            Call_PossiblyRemoveVehicleStorage ?? (Call_PossiblyRemoveVehicleStorage = Memory.CallFunction<_PtrVoidFn>(PossiblyRemoveVehicleAddr));
        private static _VoidFn Call_ReInitStorage;
        private static _VoidFn Call_ReInit =>
            Call_ReInitStorage ?? (Call_ReInitStorage = Memory.CallFunction<_VoidFn>(ReInitAddr));
        private static _PtrVoidFn Call_RegisterVehicleOfInterestStorage;
        private static _PtrVoidFn Call_RegisterVehicleOfInterest =>
            Call_RegisterVehicleOfInterestStorage ?? (Call_RegisterVehicleOfInterestStorage = Memory.CallFunction<_PtrVoidFn>(RegisterVehicleOfInterestAddr));
        private static _VoidFn Call_RemoveCarsIfThePoolGetsFullStorage;
        private static _VoidFn Call_RemoveCarsIfThePoolGetsFull =>
            Call_RemoveCarsIfThePoolGetsFullStorage ?? (Call_RemoveCarsIfThePoolGetsFullStorage = Memory.CallFunction<_VoidFn>(RemoveCarsIfThePoolGetsFullAddr));
        private static _VoidFn Call_RemoveDistantCarsStorage;
        private static _VoidFn Call_RemoveDistantCars =>
            Call_RemoveDistantCarsStorage ?? (Call_RemoveDistantCarsStorage = Memory.CallFunction<_VoidFn>(RemoveDistantCarsAddr));
        private static _PtrVoidFn Call_RemoveFromInterestingVehicleListStorage;
        private static _PtrVoidFn Call_RemoveFromInterestingVehicleList =>
            Call_RemoveFromInterestingVehicleListStorage ?? (Call_RemoveFromInterestingVehicleListStorage = Memory.CallFunction<_PtrVoidFn>(RemoveFromInterestingVehicleListAddr));
        private static _IIFn Call_RemoveFromLoadedVehicleArrayStorage;
        private static _IIFn Call_RemoveFromLoadedVehicleArray =>
            Call_RemoveFromLoadedVehicleArrayStorage ?? (Call_RemoveFromLoadedVehicleArrayStorage = Memory.CallFunction<_IIFn>(RemoveFromLoadedVehicleArrayAddr));
        private static _PtrVoidFn Call_ScanForPedDangerStorage;
        private static _PtrVoidFn Call_ScanForPedDanger =>
            Call_ScanForPedDangerStorage ?? (Call_ScanForPedDangerStorage = Memory.CallFunction<_PtrVoidFn>(ScanForPedDangerAddr));
        private static _PtrVoidFn Call_SlowCarOnRailsDownForTrafficAndLightsStorage;
        private static _PtrVoidFn Call_SlowCarOnRailsDownForTrafficAndLights =>
            Call_SlowCarOnRailsDownForTrafficAndLightsStorage ?? (Call_SlowCarOnRailsDownForTrafficAndLightsStorage = Memory.CallFunction<_PtrVoidFn>(SlowCarOnRailsDownForTrafficAndLightsAddr));
        private static _PtrVoidFn Call_SteerAICarWithPhysicsStorage;
        private static _PtrVoidFn Call_SteerAICarWithPhysics =>
            Call_SteerAICarWithPhysicsStorage ?? (Call_SteerAICarWithPhysicsStorage = Memory.CallFunction<_PtrVoidFn>(SteerAICarWithPhysicsAddr));
        private static _PtrVoidFn Call_SteerAIHeliTowardsTargetCoorsStorage;
        private static _PtrVoidFn Call_SteerAIHeliTowardsTargetCoors =>
            Call_SteerAIHeliTowardsTargetCoorsStorage ?? (Call_SteerAIHeliTowardsTargetCoorsStorage = Memory.CallFunction<_PtrVoidFn>(SteerAIHeliTowardsTargetCoorsAddr));
        private static _PtrVoidFn Call_SteerAIPlaneTowardsTargetCoorsStorage;
        private static _PtrVoidFn Call_SteerAIPlaneTowardsTargetCoors =>
            Call_SteerAIPlaneTowardsTargetCoorsStorage ?? (Call_SteerAIPlaneTowardsTargetCoorsStorage = Memory.CallFunction<_PtrVoidFn>(SteerAIPlaneTowardsTargetCoorsAddr));
        private static _PtrVoidFn Call_SwitchVehicleToRealPhysicsStorage;
        private static _PtrVoidFn Call_SwitchVehicleToRealPhysics =>
            Call_SwitchVehicleToRealPhysicsStorage ?? (Call_SwitchVehicleToRealPhysicsStorage = Memory.CallFunction<_PtrVoidFn>(SwitchVehicleToRealPhysicsAddr));
        private static _PtrVoidFn Call_UpdateCarOnRailsStorage;
        private static _PtrVoidFn Call_UpdateCarOnRails =>
            Call_UpdateCarOnRailsStorage ?? (Call_UpdateCarOnRailsStorage = Memory.CallFunction<_PtrVoidFn>(UpdateCarOnRailsAddr));

        public static int AddToLoadedVehicleArray(int a, int b, int c) => Call_AddToLoadedVehicleArray(a, b, c);
        public static int AddToVehicleArray(int a, int b) => Call_AddToVehicleArray(a, b);
        public static int ChooseCarModel(int a) => Call_ChooseCarModel(a);
        public static int ChooseCarModelToLoad(int a) => Call_ChooseCarModelToLoad(a);
        public static int ChooseCarRating(IntPtr zoneInfo) => Call_ChooseCarRating(zoneInfo);
        public static int ChooseModel(IntPtr zoneInfo, ref int outValue) => Call_ChooseModel(zoneInfo, ref outValue);
        public static int ChoosePoliceCarModel() => Call_ChoosePoliceCarModel();
        public static void ClearInterestingVehicleList() => Call_ClearInterestingVehicleList();

        public static void DragCarToPoint(CVehicle vehicle, ref CVector coords)
            => Call_DragCarToPoint((IntPtr)vehicle.BaseAddress, ref coords);

        public static float FindAngleToWeaveThroughTraffic(CVehicle vehicle, CPhysical physical, float arg2, float arg3)
            => Call_FindAngleToWeaveThroughTraffic((IntPtr)vehicle.BaseAddress, (IntPtr)physical.BaseAddress, arg2, arg3);

        public static int FindLinksToGoWithTheseNodes(CVehicle vehicle) => Call_FindLinksToGoWithTheseNodes((IntPtr)vehicle.BaseAddress);
        public static float FindMaximumSpeedForThisCarInTraffic(CVehicle vehicle) => Call_FindMaximumSpeedForThisCarInTraffic((IntPtr)vehicle.BaseAddress);
        public static sbyte FindPathDirection(int a, int b, int c) => Call_FindPathDirection(a, b, c);
        public static void GenerateEmergencyServicesCar() => Call_GenerateEmergencyServicesCar();
        public static bool GenerateOneEmergencyServicesCar(uint model, CVector driveToCoord) => Call_GenerateOneEmergencyServicesCar(model, driveToCoord);
        public static void GenerateOneRandomCar() => Call_GenerateOneRandomCar();
        public static void GenerateRandomCars() => Call_GenerateRandomCars();
        public static void Init() => Call_Init();
        public static bool IsThisVehicleInteresting(CVehicle vehicle) => Call_IsThisVehicleInteresting((IntPtr)vehicle.BaseAddress);
        public static void JoinCarWithRoadSystem(CVehicle vehicle) => Call_JoinCarWithRoadSystem((IntPtr)vehicle.BaseAddress);

        public static bool JoinCarWithRoadSystemGotoCoors(CVehicle vehicle, CVector arg1, bool arg2)
            => Call_JoinCarWithRoadSystemGotoCoors((IntPtr)vehicle.BaseAddress, arg1, arg2);

        public static bool MapCouldMoveInThisArea(float a, float b) => Call_MapCouldMoveInThisArea(a, b);
        public static sbyte PickNextNodeAccordingStrategy(CVehicle vehicle) => Call_PickNextNodeAccordingStrategy((IntPtr)vehicle.BaseAddress);
        public static int PickNextNodeRandomly(CVehicle vehicle) => Call_PickNextNodeRandomly((IntPtr)vehicle.BaseAddress);

        public static int PickNextNodeToChaseCar(CVehicle vehicle, float arg1, float arg2, CVehicle arg3)
            => Call_PickNextNodeToChaseCar((IntPtr)vehicle.BaseAddress, arg1, arg2, (IntPtr)arg3.BaseAddress);

        public static bool PickNextNodeToFollowPath(CVehicle vehicle) => Call_PickNextNodeToFollowPath((IntPtr)vehicle.BaseAddress);
        public static void PossiblyRemoveVehicle(CVehicle vehicle) => Call_PossiblyRemoveVehicle((IntPtr)vehicle.BaseAddress);
        public static void ReInit() => Call_ReInit();
        public static void RegisterVehicleOfInterest(CVehicle vehicle) => Call_RegisterVehicleOfInterest((IntPtr)vehicle.BaseAddress);
        public static void RemoveCarsIfThePoolGetsFull() => Call_RemoveCarsIfThePoolGetsFull();
        public static void RemoveDistantCars() => Call_RemoveDistantCars();
        public static void RemoveFromInterestingVehicleList(CVehicle vehicle) => Call_RemoveFromInterestingVehicleList((IntPtr)vehicle.BaseAddress);
        public static void RemoveFromLoadedVehicleArray(int a, int b) => Call_RemoveFromLoadedVehicleArray(a, b);
        public static void ScanForPedDanger(CVehicle vehicle) => Call_ScanForPedDanger((IntPtr)vehicle.BaseAddress);
        public static void SlowCarOnRailsDownForTrafficAndLights(CVehicle vehicle) => Call_SlowCarOnRailsDownForTrafficAndLights((IntPtr)vehicle.BaseAddress);
        public static void SteerAICarWithPhysics(CVehicle vehicle) => Call_SteerAICarWithPhysics((IntPtr)vehicle.BaseAddress);
        public static void SteerAIHeliTowardsTargetCoors(CAutomobile automobile) => Call_SteerAIHeliTowardsTargetCoors((IntPtr)automobile.BaseAddress);
        public static void SteerAIPlaneTowardsTargetCoors(CAutomobile automobile) => Call_SteerAIPlaneTowardsTargetCoors((IntPtr)automobile.BaseAddress);
        public static void SwitchVehicleToRealPhysics(CVehicle vehicle) => Call_SwitchVehicleToRealPhysics((IntPtr)vehicle.BaseAddress);
        public static void UpdateCarOnRails(CVehicle vehicle) => Call_UpdateCarOnRails((IntPtr)vehicle.BaseAddress);
    }
}
