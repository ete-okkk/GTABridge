using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCarAI wrapper (Vice City 1.0 EN). Solo funciones estáticas (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CCarAI.h / meta.CCarAI.h).
    /// </summary>
    public static class CCarAI
    {
        private const int AddAmbulanceOccupantsAddr = 0x419B90;
        private const int AddFiretruckOccupantsAddr = 0x419B70;
        private const int AddPoliceCarOccupantsAddr = 0x419BB0;
        private const int CarHasReasonToStopAddr = 0x419E70;
        private const int FindPoliceBoatMissionForWantedLevelAddr = 0x419880;
        private const int FindPoliceCarMissionForWantedLevelAddr = 0x4198C0;
        private const int FindPoliceCarSpeedForWantedLevelAddr = 0x4196E0;
        private const int GetCarToGoToCoorsAddr = 0x419D20;
        private const int GetCarToParkAtCoorsAddr = 0x419CC0;
        private const int MakeWayForCarWithSirenAddr = 0x419040;
        private const int MellowOutChaseSpeedAddr = 0x4193C0;
        private const int MellowOutChaseSpeedBoatAddr = 0x419350;
        private const int TellCarToRamOtherCarAddr = 0x419940;
        private const int TellOccupantsToFleeCarAddr = 0x419990;
        private const int TellOccupantsToLeaveCarAddr = 0x419A80;
        private const int UpdateCarAIAddr = 0x419E80;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr vehicle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte _NoArgByteFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrIntFn(IntPtr vehicle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _PtrRefVecFloatFn(IntPtr vehicle, ref CVector coors);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrPtrVoidFn(IntPtr vehicle, IntPtr other);

        private static readonly _PtrVoidFn Call_AddAmbulanceOccupants = Memory.CallFunction<_PtrVoidFn>(AddAmbulanceOccupantsAddr);
        private static readonly _PtrVoidFn Call_AddFiretruckOccupants = Memory.CallFunction<_PtrVoidFn>(AddFiretruckOccupantsAddr);
        private static readonly _PtrVoidFn Call_AddPoliceCarOccupants = Memory.CallFunction<_PtrVoidFn>(AddPoliceCarOccupantsAddr);
        private static readonly _PtrVoidFn Call_CarHasReasonToStop = Memory.CallFunction<_PtrVoidFn>(CarHasReasonToStopAddr);
        private static readonly _NoArgByteFn Call_FindPoliceBoatMissionForWantedLevel = Memory.CallFunction<_NoArgByteFn>(FindPoliceBoatMissionForWantedLevelAddr);
        private static readonly _NoArgByteFn Call_FindPoliceCarMissionForWantedLevel = Memory.CallFunction<_NoArgByteFn>(FindPoliceCarMissionForWantedLevelAddr);
        private static readonly _PtrIntFn Call_FindPoliceCarSpeedForWantedLevel = Memory.CallFunction<_PtrIntFn>(FindPoliceCarSpeedForWantedLevelAddr);
        private static readonly _PtrRefVecFloatFn Call_GetCarToGoToCoors = Memory.CallFunction<_PtrRefVecFloatFn>(GetCarToGoToCoorsAddr);
        private static readonly _PtrRefVecFloatFn Call_GetCarToParkAtCoors = Memory.CallFunction<_PtrRefVecFloatFn>(GetCarToParkAtCoorsAddr);
        private static readonly _PtrVoidFn Call_MakeWayForCarWithSiren = Memory.CallFunction<_PtrVoidFn>(MakeWayForCarWithSirenAddr);
        private static readonly _PtrVoidFn Call_MellowOutChaseSpeed = Memory.CallFunction<_PtrVoidFn>(MellowOutChaseSpeedAddr);
        private static readonly _PtrVoidFn Call_MellowOutChaseSpeedBoat = Memory.CallFunction<_PtrVoidFn>(MellowOutChaseSpeedBoatAddr);
        private static readonly _PtrPtrVoidFn Call_TellCarToRamOtherCar = Memory.CallFunction<_PtrPtrVoidFn>(TellCarToRamOtherCarAddr);
        private static readonly _PtrVoidFn Call_TellOccupantsToFleeCar = Memory.CallFunction<_PtrVoidFn>(TellOccupantsToFleeCarAddr);
        private static readonly _PtrVoidFn Call_TellOccupantsToLeaveCar = Memory.CallFunction<_PtrVoidFn>(TellOccupantsToLeaveCarAddr);
        private static readonly _PtrVoidFn Call_UpdateCarAI = Memory.CallFunction<_PtrVoidFn>(UpdateCarAIAddr);

        public static void AddAmbulanceOccupants(CVehicle vehicle) => Call_AddAmbulanceOccupants((IntPtr)vehicle.BaseAddress);
        public static void AddFiretruckOccupants(CVehicle vehicle) => Call_AddFiretruckOccupants((IntPtr)vehicle.BaseAddress);
        public static void AddPoliceCarOccupants(CVehicle vehicle) => Call_AddPoliceCarOccupants((IntPtr)vehicle.BaseAddress);
        public static void CarHasReasonToStop(CVehicle vehicle) => Call_CarHasReasonToStop((IntPtr)vehicle.BaseAddress);

        public static eCarMission FindPoliceBoatMissionForWantedLevel() => (eCarMission)Call_FindPoliceBoatMissionForWantedLevel();
        public static eCarMission FindPoliceCarMissionForWantedLevel() => (eCarMission)Call_FindPoliceCarMissionForWantedLevel();
        public static int FindPoliceCarSpeedForWantedLevel(CVehicle vehicle) => Call_FindPoliceCarSpeedForWantedLevel((IntPtr)vehicle.BaseAddress);

        public static float GetCarToGoToCoors(CVehicle vehicle, ref CVector coors) => Call_GetCarToGoToCoors((IntPtr)vehicle.BaseAddress, ref coors);
        public static float GetCarToParkAtCoors(CVehicle vehicle, ref CVector coors) => Call_GetCarToParkAtCoors((IntPtr)vehicle.BaseAddress, ref coors);

        public static void MakeWayForCarWithSiren(CVehicle vehicle) => Call_MakeWayForCarWithSiren((IntPtr)vehicle.BaseAddress);
        public static void MellowOutChaseSpeed(CVehicle vehicle) => Call_MellowOutChaseSpeed((IntPtr)vehicle.BaseAddress);
        public static void MellowOutChaseSpeedBoat(CVehicle vehicle) => Call_MellowOutChaseSpeedBoat((IntPtr)vehicle.BaseAddress);

        public static void TellCarToRamOtherCar(CVehicle vehicle, CVehicle ramVehicle)
            => Call_TellCarToRamOtherCar((IntPtr)vehicle.BaseAddress, (IntPtr)ramVehicle.BaseAddress);

        public static void TellOccupantsToFleeCar(CVehicle vehicle) => Call_TellOccupantsToFleeCar((IntPtr)vehicle.BaseAddress);
        public static void TellOccupantsToLeaveCar(CVehicle vehicle) => Call_TellOccupantsToLeaveCar((IntPtr)vehicle.BaseAddress);
        public static void UpdateCarAI(CVehicle vehicle) => Call_UpdateCarAI((IntPtr)vehicle.BaseAddress);
    }
}
