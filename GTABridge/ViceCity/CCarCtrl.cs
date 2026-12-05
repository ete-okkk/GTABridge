using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCarCtrl wrapper (Vice City 1.0 EN). Solo funciones estáticas (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CCarCtrl.cpp).
    /// </summary>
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

        private static readonly _IIIFn Call_AddToLoadedVehicleArray = Memory.CallFunction<_IIIFn>(AddToLoadedVehicleArrayAddr);
        private static readonly _IIFn Call_AddToVehicleArray = Memory.CallFunction<_IIFn>(AddToVehicleArrayAddr);
        private static readonly _IFn Call_ChooseCarModel = Memory.CallFunction<_IFn>(ChooseCarModelAddr);
        private static readonly _IFn Call_ChooseCarModelToLoad = Memory.CallFunction<_IFn>(ChooseCarModelToLoadAddr);
        private static readonly _PtrFn Call_ChooseCarRating = Memory.CallFunction<_PtrFn>(ChooseCarRatingAddr);
        private static readonly _PtrRefIntFn Call_ChooseModel = Memory.CallFunction<_PtrRefIntFn>(ChooseModelAddr);
        private static readonly _NoArgIntFn Call_ChoosePoliceCarModel = Memory.CallFunction<_NoArgIntFn>(ChoosePoliceCarModelAddr);
        private static readonly _VoidFn Call_ClearInterestingVehicleList = Memory.CallFunction<_VoidFn>(ClearInterestingVehicleListAddr);
        private static readonly _PtrRefVecFn Call_DragCarToPoint = Memory.CallFunction<_PtrRefVecFn>(DragCarToPointAddr);
        private static readonly _PtrPtrFFFn Call_FindAngleToWeaveThroughTraffic = Memory.CallFunction<_PtrPtrFFFn>(FindAngleToWeaveThroughTrafficAddr);
        private static readonly _PtrFn Call_FindLinksToGoWithTheseNodes = Memory.CallFunction<_PtrFn>(FindLinksToGoWithTheseNodesAddr);
        private static readonly _PtrFloatFn Call_FindMaximumSpeedForThisCarInTraffic = Memory.CallFunction<_PtrFloatFn>(FindMaximumSpeedForThisCarInTrafficAddr);
        private static readonly _IIISByteFn Call_FindPathDirection = Memory.CallFunction<_IIISByteFn>(FindPathDirectionAddr);
        private static readonly _VoidFn Call_GenerateEmergencyServicesCar = Memory.CallFunction<_VoidFn>(GenerateEmergencyServicesCarAddr);
        private static readonly _UIntVecBoolFn Call_GenerateOneEmergencyServicesCar = Memory.CallFunction<_UIntVecBoolFn>(GenerateOneEmergencyServicesCarAddr);
        private static readonly _VoidFn Call_GenerateOneRandomCar = Memory.CallFunction<_VoidFn>(GenerateOneRandomCarAddr);
        private static readonly _VoidFn Call_GenerateRandomCars = Memory.CallFunction<_VoidFn>(GenerateRandomCarsAddr);
        private static readonly _VoidFn Call_Init = Memory.CallFunction<_VoidFn>(InitAddr);
        private static readonly _PtrBoolFn Call_IsThisVehicleInteresting = Memory.CallFunction<_PtrBoolFn>(IsThisVehicleInterestingAddr);
        private static readonly _PtrVoidFn Call_JoinCarWithRoadSystem = Memory.CallFunction<_PtrVoidFn>(JoinCarWithRoadSystemAddr);
        private static readonly _PtrVecBoolFn Call_JoinCarWithRoadSystemGotoCoors = Memory.CallFunction<_PtrVecBoolFn>(JoinCarWithRoadSystemGotoCoorsAddr);
        private static readonly _FFBoolFn Call_MapCouldMoveInThisArea = Memory.CallFunction<_FFBoolFn>(MapCouldMoveInThisAreaAddr);
        private static readonly _PtrSByteFn Call_PickNextNodeAccordingStrategy = Memory.CallFunction<_PtrSByteFn>(PickNextNodeAccordingStrategyAddr);
        private static readonly _PtrFn Call_PickNextNodeRandomly = Memory.CallFunction<_PtrFn>(PickNextNodeRandomlyAddr);
        private static readonly _PtrFFPtrFn Call_PickNextNodeToChaseCar = Memory.CallFunction<_PtrFFPtrFn>(PickNextNodeToChaseCarAddr);
        private static readonly _PtrBoolFn Call_PickNextNodeToFollowPath = Memory.CallFunction<_PtrBoolFn>(PickNextNodeToFollowPathAddr);
        private static readonly _PtrVoidFn Call_PossiblyRemoveVehicle = Memory.CallFunction<_PtrVoidFn>(PossiblyRemoveVehicleAddr);
        private static readonly _VoidFn Call_ReInit = Memory.CallFunction<_VoidFn>(ReInitAddr);
        private static readonly _PtrVoidFn Call_RegisterVehicleOfInterest = Memory.CallFunction<_PtrVoidFn>(RegisterVehicleOfInterestAddr);
        private static readonly _VoidFn Call_RemoveCarsIfThePoolGetsFull = Memory.CallFunction<_VoidFn>(RemoveCarsIfThePoolGetsFullAddr);
        private static readonly _VoidFn Call_RemoveDistantCars = Memory.CallFunction<_VoidFn>(RemoveDistantCarsAddr);
        private static readonly _PtrVoidFn Call_RemoveFromInterestingVehicleList = Memory.CallFunction<_PtrVoidFn>(RemoveFromInterestingVehicleListAddr);
        private static readonly _IIFn Call_RemoveFromLoadedVehicleArray = Memory.CallFunction<_IIFn>(RemoveFromLoadedVehicleArrayAddr);
        private static readonly _PtrVoidFn Call_ScanForPedDanger = Memory.CallFunction<_PtrVoidFn>(ScanForPedDangerAddr);
        private static readonly _PtrVoidFn Call_SlowCarOnRailsDownForTrafficAndLights = Memory.CallFunction<_PtrVoidFn>(SlowCarOnRailsDownForTrafficAndLightsAddr);
        private static readonly _PtrVoidFn Call_SteerAICarWithPhysics = Memory.CallFunction<_PtrVoidFn>(SteerAICarWithPhysicsAddr);
        private static readonly _PtrVoidFn Call_SteerAIHeliTowardsTargetCoors = Memory.CallFunction<_PtrVoidFn>(SteerAIHeliTowardsTargetCoorsAddr);
        private static readonly _PtrVoidFn Call_SteerAIPlaneTowardsTargetCoors = Memory.CallFunction<_PtrVoidFn>(SteerAIPlaneTowardsTargetCoorsAddr);
        private static readonly _PtrVoidFn Call_SwitchVehicleToRealPhysics = Memory.CallFunction<_PtrVoidFn>(SwitchVehicleToRealPhysicsAddr);
        private static readonly _PtrVoidFn Call_UpdateCarOnRails = Memory.CallFunction<_PtrVoidFn>(UpdateCarOnRailsAddr);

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
