using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CPlayerPed"/> methods (Vice City 1.0 EN, plugin-sdk
    /// <c>CPlayerPed.cpp</c> commit 15f15b6). Instance methods validate <c>this</c>; the two
    /// static player-slot functions validate the player index (0..7).
    /// </summary>
    public partial class CPlayerPed
    {
        private const int ReactivatePlayerPedAddr = 0x5383A0;
        private const int DeactivatePlayerPedAddr = 0x5383C0;
        private const int DoStuffToGoOnFireAddr = 0x531D20;
        private const int EvaluateTargetAddr = 0x532360;
        private const int FindWeaponLockOnTargetAddr = 0x533030;
        private const int KeepAreaAroundPlayerClearAddr = 0x531D60;
        private const int MakeObjectTargettableAddr = 0x531FD0;
        private const int ProcessPlayerWeaponAddr = 0x534890;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PedPlayerIdFn(int playerId);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedProcessWeaponFn(IntPtr _this, IntPtr pad);

        // The VC 1.0 EN function pops 4 bytes (ret 4): a single integer argument. The
        // plugin-sdk header lists a second bool parameter, but the binary never reads it and
        // does not reserve a stack slot for it (passing it would unbalance the stack).
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedMakeTargettableFn(IntPtr _this, int objectHandle);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PedThisBool(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedEvaluateTargetFn(IntPtr _this, IntPtr target,
            out IntPtr outTarget, out float outTargetPriority, float maxDistance, float arg4,
            [MarshalAs(UnmanagedType.U1)] bool arg5, [MarshalAs(UnmanagedType.U1)] bool arg6);

        private static _PedPlayerIdFn _ReactivatePlayerPedStorage;
        private static _PedPlayerIdFn _ReactivatePlayerPed =>
            _ReactivatePlayerPedStorage ?? (_ReactivatePlayerPedStorage = Memory.CallFunction<_PedPlayerIdFn>(ReactivatePlayerPedAddr));
        private static _PedPlayerIdFn _DeactivatePlayerPedStorage;
        private static _PedPlayerIdFn _DeactivatePlayerPed =>
            _DeactivatePlayerPedStorage ?? (_DeactivatePlayerPedStorage = Memory.CallFunction<_PedPlayerIdFn>(DeactivatePlayerPedAddr));
        private static _PedThisVoid _DoStuffToGoOnFireStorage;
        private static _PedThisVoid _DoStuffToGoOnFire =>
            _DoStuffToGoOnFireStorage ?? (_DoStuffToGoOnFireStorage = Memory.CallFunction<_PedThisVoid>(DoStuffToGoOnFireAddr));
        private static _PedEvaluateTargetFn _EvaluateTargetStorage;
        private static _PedEvaluateTargetFn _EvaluateTarget =>
            _EvaluateTargetStorage ?? (_EvaluateTargetStorage = Memory.CallFunction<_PedEvaluateTargetFn>(EvaluateTargetAddr));
        private static _PedThisBool _FindWeaponLockOnTargetStorage;
        private static _PedThisBool _FindWeaponLockOnTarget =>
            _FindWeaponLockOnTargetStorage ?? (_FindWeaponLockOnTargetStorage = Memory.CallFunction<_PedThisBool>(FindWeaponLockOnTargetAddr));
        private static _PedThisVoid _KeepAreaAroundPlayerClearStorage;
        private static _PedThisVoid _KeepAreaAroundPlayerClear =>
            _KeepAreaAroundPlayerClearStorage ?? (_KeepAreaAroundPlayerClearStorage = Memory.CallFunction<_PedThisVoid>(KeepAreaAroundPlayerClearAddr));
        private static _PedMakeTargettableFn _MakeObjectTargettableStorage;
        private static _PedMakeTargettableFn _MakeObjectTargettable =>
            _MakeObjectTargettableStorage ?? (_MakeObjectTargettableStorage = Memory.CallFunction<_PedMakeTargettableFn>(MakeObjectTargettableAddr));
        private static _PedProcessWeaponFn _ProcessPlayerWeaponStorage;
        private static _PedProcessWeaponFn _ProcessPlayerWeapon =>
            _ProcessPlayerWeaponStorage ?? (_ProcessPlayerWeaponStorage = Memory.CallFunction<_PedProcessWeaponFn>(ProcessPlayerWeaponAddr));

        private static bool ValidPlayerId(int playerId)
        {
            return playerId >= 0 && playerId < 8;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary><c>CPlayerPed::ReactivatePlayerPed</c> (0x5383A0, cdecl).</summary>
        public static void ReactivatePlayerPed(int playerId)
        {
            if (ValidPlayerId(playerId))
                _ReactivatePlayerPed(playerId);
        }

        /// <summary><c>CPlayerPed::DeactivatePlayerPed</c> (0x5383C0, cdecl).</summary>
        public static void DeactivatePlayerPed(int playerId)
        {
            if (ValidPlayerId(playerId))
                _DeactivatePlayerPed(playerId);
        }

        /// <summary><c>CPlayerPed::GetPlayerInfoForThisPlayerPed</c> (0x531D40).</summary>
        public CPlayerInfo GetPlayerInfoForThisPlayerPed()
        {
            if (!IsValid)
                return null;
            IntPtr pointer = _GetPlayerInfoForThisPlayerPed((IntPtr)BaseAddress);
            return pointer != IntPtr.Zero ? new CPlayerInfo(pointer) : null;
        }

        /// <summary><c>CPlayerPed::ProcessPlayerWeapon</c> (0x534890).</summary>
        public void ProcessPlayerWeapon(CPad pad)
        {
            if (!IsValid || pad == null ||
                !Memory.IsValidPointer(pad.BaseAddress, 0x114, 1))
                return;
            _ProcessPlayerWeapon((IntPtr)BaseAddress, (IntPtr)pad.BaseAddress);
        }

        /// <summary>
        /// <c>CPlayerPed::MakeObjectTargettable</c> (0x531FD0): stores a targettable object
        /// pool handle in the first free slot of <c>m_nTargettableObjects</c>. The native takes
        /// one integer argument (verified: every return is <c>ret 4</c>) and validates it
        /// against the object pool (<c>CPools.ObjectPool.GetRef</c>).
        /// </summary>
        public void MakeObjectTargettable(int objectHandle)
        {
            if (IsValid)
                _MakeObjectTargettable((IntPtr)BaseAddress, objectHandle);
        }

        /// <summary><c>CPlayerPed::KeepAreaAroundPlayerClear</c> (0x531D60).</summary>
        public void KeepAreaAroundPlayerClear()
        {
            if (IsValid) _KeepAreaAroundPlayerClear((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerPed::DoStuffToGoOnFire</c> (0x531D20).</summary>
        public void DoStuffToGoOnFire()
        {
            if (IsValid) _DoStuffToGoOnFire((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerPed::FindWeaponLockOnTarget</c> (0x533030).</summary>
        public bool FindWeaponLockOnTarget()
        {
            return IsValid && _FindWeaponLockOnTarget((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CPlayerPed::EvaluateTarget</c> (0x532360). <paramref name="target"/> must be a
        /// valid entity; <paramref name="outTarget"/> is null when the native returns no target.
        /// </summary>
        public void EvaluateTarget(CEntity target, out CEntity outTarget, out float outTargetPriority,
            float maxDistance, float arg4, bool arg5, bool arg6)
        {
            outTarget = null;
            outTargetPriority = 0f;
            if (!IsValid || target == null || !target.IsValid ||
                !IsFinite(maxDistance) || !IsFinite(arg4))
                return;

            IntPtr result;
            float priority;
            _EvaluateTarget((IntPtr)BaseAddress, (IntPtr)target.BaseAddress, out result, out priority,
                maxDistance, arg4, arg5, arg6);
            outTargetPriority = priority;
            if (result != IntPtr.Zero && CEntity.IsValidAddress(result.ToInt32()))
                outTarget = new CEntity(result);
        }
    }
}
