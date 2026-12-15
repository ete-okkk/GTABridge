using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CCarAI wrapper (Vice City 1.0 EN). Static functions only (cdecl). Addresses verified against plugin-sdk (CCarAI.h / meta.CCarAI.h).</summary>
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

        private static _PtrVoidFn Call_AddAmbulanceOccupantsStorage;
        private static _PtrVoidFn Call_AddAmbulanceOccupants =>
            Call_AddAmbulanceOccupantsStorage ?? (Call_AddAmbulanceOccupantsStorage = Memory.CallFunction<_PtrVoidFn>(AddAmbulanceOccupantsAddr));
        private static _PtrVoidFn Call_AddFiretruckOccupantsStorage;
        private static _PtrVoidFn Call_AddFiretruckOccupants =>
            Call_AddFiretruckOccupantsStorage ?? (Call_AddFiretruckOccupantsStorage = Memory.CallFunction<_PtrVoidFn>(AddFiretruckOccupantsAddr));
        private static _PtrVoidFn Call_AddPoliceCarOccupantsStorage;
        private static _PtrVoidFn Call_AddPoliceCarOccupants =>
            Call_AddPoliceCarOccupantsStorage ?? (Call_AddPoliceCarOccupantsStorage = Memory.CallFunction<_PtrVoidFn>(AddPoliceCarOccupantsAddr));
        private static _PtrVoidFn Call_CarHasReasonToStopStorage;
        private static _PtrVoidFn Call_CarHasReasonToStop =>
            Call_CarHasReasonToStopStorage ?? (Call_CarHasReasonToStopStorage = Memory.CallFunction<_PtrVoidFn>(CarHasReasonToStopAddr));
        private static _NoArgByteFn Call_FindPoliceBoatMissionForWantedLevelStorage;
        private static _NoArgByteFn Call_FindPoliceBoatMissionForWantedLevel =>
            Call_FindPoliceBoatMissionForWantedLevelStorage ?? (Call_FindPoliceBoatMissionForWantedLevelStorage = Memory.CallFunction<_NoArgByteFn>(FindPoliceBoatMissionForWantedLevelAddr));
        private static _NoArgByteFn Call_FindPoliceCarMissionForWantedLevelStorage;
        private static _NoArgByteFn Call_FindPoliceCarMissionForWantedLevel =>
            Call_FindPoliceCarMissionForWantedLevelStorage ?? (Call_FindPoliceCarMissionForWantedLevelStorage = Memory.CallFunction<_NoArgByteFn>(FindPoliceCarMissionForWantedLevelAddr));
        private static _PtrIntFn Call_FindPoliceCarSpeedForWantedLevelStorage;
        private static _PtrIntFn Call_FindPoliceCarSpeedForWantedLevel =>
            Call_FindPoliceCarSpeedForWantedLevelStorage ?? (Call_FindPoliceCarSpeedForWantedLevelStorage = Memory.CallFunction<_PtrIntFn>(FindPoliceCarSpeedForWantedLevelAddr));
        private static _PtrRefVecFloatFn Call_GetCarToGoToCoorsStorage;
        private static _PtrRefVecFloatFn Call_GetCarToGoToCoors =>
            Call_GetCarToGoToCoorsStorage ?? (Call_GetCarToGoToCoorsStorage = Memory.CallFunction<_PtrRefVecFloatFn>(GetCarToGoToCoorsAddr));
        private static _PtrRefVecFloatFn Call_GetCarToParkAtCoorsStorage;
        private static _PtrRefVecFloatFn Call_GetCarToParkAtCoors =>
            Call_GetCarToParkAtCoorsStorage ?? (Call_GetCarToParkAtCoorsStorage = Memory.CallFunction<_PtrRefVecFloatFn>(GetCarToParkAtCoorsAddr));
        private static _PtrVoidFn Call_MakeWayForCarWithSirenStorage;
        private static _PtrVoidFn Call_MakeWayForCarWithSiren =>
            Call_MakeWayForCarWithSirenStorage ?? (Call_MakeWayForCarWithSirenStorage = Memory.CallFunction<_PtrVoidFn>(MakeWayForCarWithSirenAddr));
        private static _PtrVoidFn Call_MellowOutChaseSpeedStorage;
        private static _PtrVoidFn Call_MellowOutChaseSpeed =>
            Call_MellowOutChaseSpeedStorage ?? (Call_MellowOutChaseSpeedStorage = Memory.CallFunction<_PtrVoidFn>(MellowOutChaseSpeedAddr));
        private static _PtrVoidFn Call_MellowOutChaseSpeedBoatStorage;
        private static _PtrVoidFn Call_MellowOutChaseSpeedBoat =>
            Call_MellowOutChaseSpeedBoatStorage ?? (Call_MellowOutChaseSpeedBoatStorage = Memory.CallFunction<_PtrVoidFn>(MellowOutChaseSpeedBoatAddr));
        private static _PtrPtrVoidFn Call_TellCarToRamOtherCarStorage;
        private static _PtrPtrVoidFn Call_TellCarToRamOtherCar =>
            Call_TellCarToRamOtherCarStorage ?? (Call_TellCarToRamOtherCarStorage = Memory.CallFunction<_PtrPtrVoidFn>(TellCarToRamOtherCarAddr));
        private static _PtrVoidFn Call_TellOccupantsToFleeCarStorage;
        private static _PtrVoidFn Call_TellOccupantsToFleeCar =>
            Call_TellOccupantsToFleeCarStorage ?? (Call_TellOccupantsToFleeCarStorage = Memory.CallFunction<_PtrVoidFn>(TellOccupantsToFleeCarAddr));
        private static _PtrVoidFn Call_TellOccupantsToLeaveCarStorage;
        private static _PtrVoidFn Call_TellOccupantsToLeaveCar =>
            Call_TellOccupantsToLeaveCarStorage ?? (Call_TellOccupantsToLeaveCarStorage = Memory.CallFunction<_PtrVoidFn>(TellOccupantsToLeaveCarAddr));
        private static _PtrVoidFn Call_UpdateCarAIStorage;
        private static _PtrVoidFn Call_UpdateCarAI =>
            Call_UpdateCarAIStorage ?? (Call_UpdateCarAIStorage = Memory.CallFunction<_PtrVoidFn>(UpdateCarAIAddr));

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
