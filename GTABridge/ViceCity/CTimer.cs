using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CTimer wrapper (Vice City 1.0 EN). All static. Addresses verified against plugin-sdk (plugin_vc/game_vc/CTimer.cpp).</summary>
    public static class CTimer
    {
        // --- Static fields (VC 1.0 EN) ---
        private const int m_snTimeInMillisecondsPauseModeAddr = 0x691014;
        private const int m_snTimeInMillisecondsAddr = 0x974B2C;
        private const int ms_fTimeStepNonClippedAddr = 0x9753A8;
        private const int ms_fTimeStepAddr = 0x975424;
        private const int m_snPreviousTimeInMillisecondsAddr = 0x978D8C;
        private const int ms_fTimeScaleAddr = 0x97F264;
        private const int m_snTimeInMillisecondsNonClippedAddr = 0xA0D894;
        private const int m_FrameCounterAddr = 0xA0D898;
        private const int m_UserPauseAddr = 0xA10B36;
        private const int m_CodePauseAddr = 0xA10B76;

        // --- Method addresses (VC 1.0 EN, cdecl) ---
        private const int EndUserPauseAddr = 0x4D0D90;
        private const int GetCurrentTimeInCyclesAddr = 0x4D0DF0;
        private const int GetCyclesPerMillisecondAddr = 0x4D0E30;
        private const int GetIsSlowMotionActiveAddr = 0x4D0DC0;
        private const int InitialiseAddr = 0x4D1300;
        private const int ResumeAddr = 0x4D0E50;
        private const int ShutdownAddr = 0x4D12F0;
        private const int StartUserPauseAddr = 0x4D0DA0;
        private const int StopAddr = 0x4D0DB0;
        private const int SuspendAddr = 0x4D0ED0;
        private const int UpdateAddr = 0x4D0F30;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint _UIntFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _BoolFn();

        private static _VoidFn _EndUserPauseStorage;
        private static _VoidFn _EndUserPause =>
            _EndUserPauseStorage ?? (_EndUserPauseStorage = Memory.CallFunction<_VoidFn>(EndUserPauseAddr));
        private static _VoidFn _InitialiseStorage;
        private static _VoidFn _Initialise =>
            _InitialiseStorage ?? (_InitialiseStorage = Memory.CallFunction<_VoidFn>(InitialiseAddr));
        private static _VoidFn _ResumeStorage;
        private static _VoidFn _Resume =>
            _ResumeStorage ?? (_ResumeStorage = Memory.CallFunction<_VoidFn>(ResumeAddr));
        private static _VoidFn _ShutdownStorage;
        private static _VoidFn _Shutdown =>
            _ShutdownStorage ?? (_ShutdownStorage = Memory.CallFunction<_VoidFn>(ShutdownAddr));
        private static _VoidFn _StartUserPauseStorage;
        private static _VoidFn _StartUserPause =>
            _StartUserPauseStorage ?? (_StartUserPauseStorage = Memory.CallFunction<_VoidFn>(StartUserPauseAddr));
        private static _VoidFn _StopStorage;
        private static _VoidFn _Stop =>
            _StopStorage ?? (_StopStorage = Memory.CallFunction<_VoidFn>(StopAddr));
        private static _VoidFn _SuspendStorage;
        private static _VoidFn _Suspend =>
            _SuspendStorage ?? (_SuspendStorage = Memory.CallFunction<_VoidFn>(SuspendAddr));
        private static _VoidFn _UpdateStorage;
        private static _VoidFn _Update =>
            _UpdateStorage ?? (_UpdateStorage = Memory.CallFunction<_VoidFn>(UpdateAddr));
        private static _UIntFn _GetCurrentTimeInCyclesStorage;
        private static _UIntFn _GetCurrentTimeInCycles =>
            _GetCurrentTimeInCyclesStorage ?? (_GetCurrentTimeInCyclesStorage = Memory.CallFunction<_UIntFn>(GetCurrentTimeInCyclesAddr));
        private static _IntFn _GetCyclesPerMillisecondStorage;
        private static _IntFn _GetCyclesPerMillisecond =>
            _GetCyclesPerMillisecondStorage ?? (_GetCyclesPerMillisecondStorage = Memory.CallFunction<_IntFn>(GetCyclesPerMillisecondAddr));
        private static _BoolFn _GetIsSlowMotionActiveStorage;
        private static _BoolFn _GetIsSlowMotionActive =>
            _GetIsSlowMotionActiveStorage ?? (_GetIsSlowMotionActiveStorage = Memory.CallFunction<_BoolFn>(GetIsSlowMotionActiveAddr));

        /// <summary>Time in ms in pause mode (pause menu).</summary>
        public static int TimeInMillisecondsPauseMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snTimeInMillisecondsPauseModeAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snTimeInMillisecondsPauseModeAddr, value);
        }

        /// <summary>Current game time in ms (stops when paused).</summary>
        public static int TimeInMilliseconds
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snTimeInMillisecondsAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snTimeInMillisecondsAddr, value);
        }

        /// <summary>Unclipped time delta, in seconds.</summary>
        public static float TimeStepNonClipped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(ms_fTimeStepNonClippedAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(ms_fTimeStepNonClippedAddr, value);
        }

        /// <summary>Clamped time delta (max), in seconds.</summary>
        public static float TimeStep
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(ms_fTimeStepAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(ms_fTimeStepAddr, value);
        }

        /// <summary>Previous frame time in ms.</summary>
        public static int PreviousTimeInMilliseconds
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snPreviousTimeInMillisecondsAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snPreviousTimeInMillisecondsAddr, value);
        }

        /// <summary>Global time scale (1.0 normal, 0.5 half, 2.0 double).</summary>
        public static float TimeScale
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(ms_fTimeScaleAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(ms_fTimeScaleAddr, value);
        }

        /// <summary>Time in ms with no pause or clipping.</summary>
        public static int TimeInMillisecondsNonClipped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snTimeInMillisecondsNonClippedAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snTimeInMillisecondsNonClippedAddr, value);
        }

        /// <summary>Frame counter (increments every frame).</summary>
        public static uint FrameCounter
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(m_FrameCounterAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(m_FrameCounterAddr, value);
        }

        /// <summary>User pause active (pause menu open).</summary>
        public static bool UserPause
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(m_UserPauseAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(m_UserPauseAddr, value);
        }

        /// <summary>Code pause active (script/cutscene).</summary>
        public static bool CodePause
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(m_CodePauseAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(m_CodePauseAddr, value);
        }

        /// <summary>Whether any pause is active (user or code).</summary>
        public static bool IsPaused => UserPause || CodePause;

        public static void EndUserPause() => _EndUserPause();
        public static void Initialise() => _Initialise();
        public static void Resume() => _Resume();
        public static void Shutdown() => _Shutdown();
        public static void StartUserPause() => _StartUserPause();
        public static void Stop() => _Stop();
        public static void Suspend() => _Suspend();
        public static void Update() => _Update();

        /// <summary>Current CPU cycle count (high precision).</summary>
        public static uint GetCurrentTimeInCycles() => _GetCurrentTimeInCycles();

        /// <summary>CPU cycles per millisecond.</summary>
        public static int GetCyclesPerMillisecond() => _GetCyclesPerMillisecond();

        /// <summary>Is slow motion active?</summary>
        public static bool GetIsSlowMotionActive() => _GetIsSlowMotionActive();
    }
}
