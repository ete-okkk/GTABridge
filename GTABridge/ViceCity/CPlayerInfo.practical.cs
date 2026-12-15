using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CPlayerInfo"/> methods and the remaining fields (Vice City 1.0 EN,
    /// plugin-sdk <c>CPlayerInfo.h/.cpp</c> commit 15f15b6). Every call checks that the
    /// <c>0x170</c>-byte player info block is readable before calling the native method.
    /// </summary>
    public partial class CPlayerInfo
    {
        private const int ClearAddr = 0x4BE870;
        private const int ProcessAddr = 0x4BCA90;
        private const int IsPlayerInRemoteModeAddr = 0x4BCA60;
        private const int SavePlayerInfoAddr = 0x4BC800;
        private const int LoadPlayerInfoAddr = 0x4BC5B0;
        private const int FindClosestCarSectorListAddr = 0x4BC2F0;
        private const int IsRestartingAfterDeathAddr = 0x4BBF50;
        private const int IsRestartingAfterArrestAddr = 0x4BBF30;
        private const int KillPlayerAddr = 0x4BBEE0;
        private const int ArrestPlayerAddr = 0x4BBE90;
        private const int CancelPlayerEnteringCarsAddr = 0x4BBE40;
        private const int MakePlayerSafeAddr = 0x4BBC10;
        private const int BlowUpRCBuggyAddr = 0x4BBBC0;

        // Extra field offsets (VALIDATE_OFFSET, plugin-sdk CPlayerInfo.h).
        private const int VehicleExOffset = 0x54;
        private const int HookerMoneyTimerOffset = 0xC0;
        private const int HookerTimeOffset = 0xC4;
        private const int FadeAfterRemoteVehicleExplosionOffset = 0xD4;
        private const int BustedAudioStatusOffset = 0x148;
        private const int LastBustMessageNumberOffset = 0x14A;
        private const int SkinTextureOffset = 0x16C;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _InfoThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _InfoThisBool(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _InfoThisU1Void(IntPtr _this, [MarshalAs(UnmanagedType.U1)] bool flag);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _InfoThisVehicleVoid(IntPtr _this, IntPtr vehicle);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _InfoSaveFn(IntPtr _this, IntPtr buffer, ref uint structSize);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _InfoLoadFn(IntPtr _this, IntPtr buffer, uint structSize);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _InfoFindClosestCarFn(IntPtr _this, IntPtr ptrList, IntPtr ped,
            float cornerAX, float cornerAY, float cornerBX, float cornerBY,
            ref float distance, out IntPtr closestCar);

        private static _InfoThisVoid _ClearStorage;
        private static _InfoThisVoid _Clear =>
            _ClearStorage ?? (_ClearStorage = Memory.CallFunction<_InfoThisVoid>(ClearAddr));
        private static _InfoThisVoid _ProcessStorage;
        private static _InfoThisVoid _Process =>
            _ProcessStorage ?? (_ProcessStorage = Memory.CallFunction<_InfoThisVoid>(ProcessAddr));
        private static _InfoThisBool _IsPlayerInRemoteModeStorage;
        private static _InfoThisBool _IsPlayerInRemoteMode =>
            _IsPlayerInRemoteModeStorage ?? (_IsPlayerInRemoteModeStorage = Memory.CallFunction<_InfoThisBool>(IsPlayerInRemoteModeAddr));
        private static _InfoSaveFn _SavePlayerInfoStorage;
        private static _InfoSaveFn _SavePlayerInfo =>
            _SavePlayerInfoStorage ?? (_SavePlayerInfoStorage = Memory.CallFunction<_InfoSaveFn>(SavePlayerInfoAddr));
        private static _InfoLoadFn _LoadPlayerInfoStorage;
        private static _InfoLoadFn _LoadPlayerInfo =>
            _LoadPlayerInfoStorage ?? (_LoadPlayerInfoStorage = Memory.CallFunction<_InfoLoadFn>(LoadPlayerInfoAddr));
        private static _InfoFindClosestCarFn _FindClosestCarSectorListStorage;
        private static _InfoFindClosestCarFn _FindClosestCarSectorList =>
            _FindClosestCarSectorListStorage ?? (_FindClosestCarSectorListStorage = Memory.CallFunction<_InfoFindClosestCarFn>(FindClosestCarSectorListAddr));
        private static _InfoThisBool _IsRestartingAfterDeathStorage;
        private static _InfoThisBool _IsRestartingAfterDeath =>
            _IsRestartingAfterDeathStorage ?? (_IsRestartingAfterDeathStorage = Memory.CallFunction<_InfoThisBool>(IsRestartingAfterDeathAddr));
        private static _InfoThisBool _IsRestartingAfterArrestStorage;
        private static _InfoThisBool _IsRestartingAfterArrest =>
            _IsRestartingAfterArrestStorage ?? (_IsRestartingAfterArrestStorage = Memory.CallFunction<_InfoThisBool>(IsRestartingAfterArrestAddr));
        private static _InfoThisVoid _KillPlayerStorage;
        private static _InfoThisVoid _KillPlayer =>
            _KillPlayerStorage ?? (_KillPlayerStorage = Memory.CallFunction<_InfoThisVoid>(KillPlayerAddr));
        private static _InfoThisVoid _ArrestPlayerStorage;
        private static _InfoThisVoid _ArrestPlayer =>
            _ArrestPlayerStorage ?? (_ArrestPlayerStorage = Memory.CallFunction<_InfoThisVoid>(ArrestPlayerAddr));
        private static _InfoThisVehicleVoid _CancelPlayerEnteringCarsStorage;
        private static _InfoThisVehicleVoid _CancelPlayerEnteringCars =>
            _CancelPlayerEnteringCarsStorage ?? (_CancelPlayerEnteringCarsStorage = Memory.CallFunction<_InfoThisVehicleVoid>(CancelPlayerEnteringCarsAddr));
        private static _InfoThisU1Void _MakePlayerSafeStorage;
        private static _InfoThisU1Void _MakePlayerSafe =>
            _MakePlayerSafeStorage ?? (_MakePlayerSafeStorage = Memory.CallFunction<_InfoThisU1Void>(MakePlayerSafeAddr));
        private static _InfoThisU1Void _BlowUpRCBuggyStorage;
        private static _InfoThisU1Void _BlowUpRCBuggy =>
            _BlowUpRCBuggyStorage ?? (_BlowUpRCBuggyStorage = Memory.CallFunction<_InfoThisU1Void>(BlowUpRCBuggyAddr));

        private bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.IsValidPointer(BaseAddress, 0x170, 1); }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary>Extra field <c>m_pVehicleEx</c> (0x54); normally null.</summary>
        public CVehicle VehicleEx
        {
            get
            {
                if (!IsValid)
                    return null;
                int pointer;
                if (!Memory.TryReadPointer(BaseAddress + VehicleExOffset, 0x120, out pointer))
                    return null;
                return new CVehicle((IntPtr)pointer);
            }
        }

        /// <summary><c>m_nHookerMoneyTimer</c> (0xC0).</summary>
        public int HookerMoneyTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + HookerMoneyTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + HookerMoneyTimerOffset, value);
        }

        /// <summary><c>m_nHookerTime</c> (0xC4).</summary>
        public int HookerTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + HookerTimeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + HookerTimeOffset, value);
        }

        /// <summary><c>m_bFadeAfterRemoteVehicleExplosion</c> (0xD4).</summary>
        public bool FadeAfterRemoteVehicleExplosion
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + FadeAfterRemoteVehicleExplosionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + FadeAfterRemoteVehicleExplosionOffset, value);
        }

        /// <summary><c>m_nBustedAudioStatus</c> (0x148).</summary>
        public byte BustedAudioStatus
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + BustedAudioStatusOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + BustedAudioStatusOffset, value);
        }

        /// <summary><c>m_nLastBustMessageNumber</c> (0x14A).</summary>
        public short LastBustMessageNumber
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + LastBustMessageNumberOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + LastBustMessageNumberOffset, value);
        }

        /// <summary><c>m_pSkinTexture</c> (RwTexture*, 0x16C).</summary>
        public IntPtr SkinTexture
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + SkinTextureOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + SkinTextureOffset, value.ToInt32());
        }

        /// <summary><c>CPlayerInfo::Clear</c> (0x4BE870).</summary>
        public void Clear()
        {
            if (IsValid) _Clear((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::Process</c> (0x4BCA90).</summary>
        public void Process()
        {
            if (IsValid) _Process((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::IsPlayerInRemoteMode</c> (0x4BCA60).</summary>
        public bool IsPlayerInRemoteMode()
        {
            return IsValid && _IsPlayerInRemoteMode((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::IsRestartingAfterDeath</c> (0x4BBF50).</summary>
        public bool IsRestartingAfterDeath()
        {
            return IsValid && _IsRestartingAfterDeath((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::IsRestartingAfterArrest</c> (0x4BBF30).</summary>
        public bool IsRestartingAfterArrest()
        {
            return IsValid && _IsRestartingAfterArrest((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::KillPlayer</c> (0x4BBEE0).</summary>
        public void KillPlayer()
        {
            if (IsValid) _KillPlayer((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::ArrestPlayer</c> (0x4BBE90).</summary>
        public void ArrestPlayer()
        {
            if (IsValid) _ArrestPlayer((IntPtr)BaseAddress);
        }

        /// <summary><c>CPlayerInfo::CancelPlayerEnteringCars</c> (0x4BBE40).</summary>
        public void CancelPlayerEnteringCars(CVehicle vehicle)
        {
            if (!IsValid || vehicle == null || !vehicle.IsValid)
                return;
            _CancelPlayerEnteringCars((IntPtr)BaseAddress, (IntPtr)vehicle.BaseAddress);
        }

        /// <summary><c>CPlayerInfo::MakePlayerSafe</c> (0x4BBC10).</summary>
        public void MakePlayerSafe(bool safe)
        {
            if (IsValid) _MakePlayerSafe((IntPtr)BaseAddress, safe);
        }

        /// <summary><c>CPlayerInfo::BlowUpRCBuggy</c> (0x4BBBC0).</summary>
        public void BlowUpRCBuggy(bool blowUp)
        {
            if (IsValid) _BlowUpRCBuggy((IntPtr)BaseAddress, blowUp);
        }

        /// <summary>
        /// <c>CPlayerInfo::SavePlayerInfo</c> (0x4BC800). <paramref name="buffer"/> must point to
        /// a readable/writable native buffer of at least <paramref name="structSize"/> bytes.
        /// </summary>
        public void SavePlayerInfo(IntPtr buffer, ref uint structSize)
        {
            if (!IsValid || buffer == IntPtr.Zero || structSize == 0 || structSize > 0x100000)
                return;
            if (!Memory.IsReadable(buffer, (int)structSize))
                return;
            _SavePlayerInfo((IntPtr)BaseAddress, buffer, ref structSize);
        }

        /// <summary>
        /// <c>CPlayerInfo::LoadPlayerInfo</c> (0x4BC5B0). <paramref name="buffer"/> must point to
        /// a readable native buffer of at least <paramref name="structSize"/> bytes.
        /// </summary>
        public void LoadPlayerInfo(IntPtr buffer, uint structSize)
        {
            if (!IsValid || buffer == IntPtr.Zero || structSize == 0 || structSize > 0x100000)
                return;
            if (!Memory.IsReadable(buffer, (int)structSize))
                return;
            _LoadPlayerInfo((IntPtr)BaseAddress, buffer, structSize);
        }

        /// <summary>
        /// <c>CPlayerInfo::FindClosestCarSectorList</c> (0x4BC2F0). The sector list and ped
        /// must be valid; the method returns the closest vehicle or null.
        /// </summary>
        public CVehicle FindClosestCarSectorList(CPtrList list, CPed ped,
            float cornerAX, float cornerAY, float cornerBX, float cornerBY, ref float distance)
        {
            if (!IsValid || list == null || !list.IsValid || ped == null || !ped.IsValid)
                return null;
            if (!IsFinite(cornerAX) || !IsFinite(cornerAY) || !IsFinite(cornerBX) ||
                !IsFinite(cornerBY) || !IsFinite(distance))
                return null;

            IntPtr closest;
            _FindClosestCarSectorList((IntPtr)BaseAddress, (IntPtr)list.BaseAddress,
                (IntPtr)ped.BaseAddress, cornerAX, cornerAY, cornerBX, cornerBY, ref distance, out closest);
            if (closest == IntPtr.Zero || !Memory.IsValidObject(closest.ToInt32()))
                return null;
            return new CVehicle(closest);
        }
    }
}
