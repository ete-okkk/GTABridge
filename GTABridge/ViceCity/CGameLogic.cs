using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CGameLogic wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CGameLogic.h/.cpp) y el binario.
    /// </summary>
    public static class CGameLogic
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UIntFn(uint time);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PedVecFloatFn(IntPtr ped, CVector pos, float arg3);

        /// <summary>CGameLogic::InitAtStartOfGame — 0x42C480.</summary>
        public static void InitAtStartOfGame() => Memory.CallFunction<_VoidFn>(0x42C480)();
        /// <summary>CGameLogic::Update — 0x42BB70.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x42BB70)();
        /// <summary>CGameLogic::ClearShortCut — 0x42B730.</summary>
        public static void ClearShortCut() => Memory.CallFunction<_VoidFn>(0x42B730)();
        /// <summary>CGameLogic::UpdateShortCut — 0x42AE70.</summary>
        public static void UpdateShortCut() => Memory.CallFunction<_VoidFn>(0x42AE70)();
        /// <summary>CGameLogic::AfterDeathArrestSetUpShortCutTaxi — 0x42AC10.</summary>
        public static void AfterDeathArrestSetUpShortCutTaxi() => Memory.CallFunction<_VoidFn>(0x42AC10)();
        /// <summary>CGameLogic::RemoveShortCutDropOffPointForMission — 0x42ADE0.</summary>
        public static void RemoveShortCutDropOffPointForMission() => Memory.CallFunction<_VoidFn>(0x42ADE0)();
        /// <summary>CGameLogic::PassTime — 0x42B8A0.</summary>
        public static void PassTime(uint time) => Memory.CallFunction<_UIntFn>(0x42B8A0)(time);

        /// <summary>CGameLogic::RestorePlayerStuffDuringResurrection — 0x42B900 (<c>CVector</c> por valor).</summary>
        public static void RestorePlayerStuffDuringResurrection(CPlayerPed ped, CVector pos, float arg3)
            => Memory.CallFunction<_PedVecFloatFn>(0x42B900)(ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero, pos, arg3);
    }
}
