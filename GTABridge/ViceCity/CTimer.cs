using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTimer wrapper (Vice City 1.0 EN). Todo estático.
    /// Direcciones verificadas contra plugin-sdk (plugin_vc/game_vc/CTimer.cpp).
    /// </summary>
    public static class CTimer
    {
        // --- Campos estáticos (VC 1.0 EN) ---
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

        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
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

        private static readonly _VoidFn _EndUserPause = Memory.CallFunction<_VoidFn>(EndUserPauseAddr);
        private static readonly _VoidFn _Initialise = Memory.CallFunction<_VoidFn>(InitialiseAddr);
        private static readonly _VoidFn _Resume = Memory.CallFunction<_VoidFn>(ResumeAddr);
        private static readonly _VoidFn _Shutdown = Memory.CallFunction<_VoidFn>(ShutdownAddr);
        private static readonly _VoidFn _StartUserPause = Memory.CallFunction<_VoidFn>(StartUserPauseAddr);
        private static readonly _VoidFn _Stop = Memory.CallFunction<_VoidFn>(StopAddr);
        private static readonly _VoidFn _Suspend = Memory.CallFunction<_VoidFn>(SuspendAddr);
        private static readonly _VoidFn _Update = Memory.CallFunction<_VoidFn>(UpdateAddr);
        private static readonly _UIntFn _GetCurrentTimeInCycles = Memory.CallFunction<_UIntFn>(GetCurrentTimeInCyclesAddr);
        private static readonly _IntFn _GetCyclesPerMillisecond = Memory.CallFunction<_IntFn>(GetCyclesPerMillisecondAddr);
        private static readonly _BoolFn _GetIsSlowMotionActive = Memory.CallFunction<_BoolFn>(GetIsSlowMotionActiveAddr);

        /// <summary>Tiempo en ms en modo pausa (menú de pausa).</summary>
        public static int TimeInMillisecondsPauseMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snTimeInMillisecondsPauseModeAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snTimeInMillisecondsPauseModeAddr, value);
        }

        /// <summary>Tiempo de juego actual en ms (se detiene en pausa).</summary>
        public static int TimeInMilliseconds
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snTimeInMillisecondsAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snTimeInMillisecondsAddr, value);
        }

        /// <summary>Delta de tiempo sin recortar, en segundos.</summary>
        public static float TimeStepNonClipped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(ms_fTimeStepNonClippedAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(ms_fTimeStepNonClippedAddr, value);
        }

        /// <summary>Delta de tiempo recortado (máx.), en segundos.</summary>
        public static float TimeStep
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(ms_fTimeStepAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(ms_fTimeStepAddr, value);
        }

        /// <summary>Tiempo del frame anterior en ms.</summary>
        public static int PreviousTimeInMilliseconds
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snPreviousTimeInMillisecondsAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snPreviousTimeInMillisecondsAddr, value);
        }

        /// <summary>Escala de tiempo global (1.0 normal, 0.5 mitad, 2.0 doble).</summary>
        public static float TimeScale
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(ms_fTimeScaleAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(ms_fTimeScaleAddr, value);
        }

        /// <summary>Tiempo en ms sin pausa ni recorte.</summary>
        public static int TimeInMillisecondsNonClipped
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(m_snTimeInMillisecondsNonClippedAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_snTimeInMillisecondsNonClippedAddr, value);
        }

        /// <summary>Contador de frames (incrementa cada frame).</summary>
        public static uint FrameCounter
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(m_FrameCounterAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(m_FrameCounterAddr, value);
        }

        /// <summary>Pausa de usuario activa (menú de pausa abierto).</summary>
        public static bool UserPause
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(m_UserPauseAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(m_UserPauseAddr, value);
        }

        /// <summary>Pausa de código activa (script/cutscene).</summary>
        public static bool CodePause
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(m_CodePauseAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(m_CodePauseAddr, value);
        }

        /// <summary>Hay alguna pausa activa (usuario o código).</summary>
        public static bool IsPaused => UserPause || CodePause;

        public static void EndUserPause() => _EndUserPause();
        public static void Initialise() => _Initialise();
        public static void Resume() => _Resume();
        public static void Shutdown() => _Shutdown();
        public static void StartUserPause() => _StartUserPause();
        public static void Stop() => _Stop();
        public static void Suspend() => _Suspend();
        public static void Update() => _Update();

        /// <summary>Cuenta de ciclos de CPU actual (alta precisión).</summary>
        public static uint GetCurrentTimeInCycles() => _GetCurrentTimeInCycles();

        /// <summary>Ciclos de CPU por milisegundo.</summary>
        public static int GetCyclesPerMillisecond() => _GetCyclesPerMillisecond();

        /// <summary>¿Está activo el cámara lenta?</summary>
        public static bool GetIsSlowMotionActive() => _GetIsSlowMotionActive();
    }
}
