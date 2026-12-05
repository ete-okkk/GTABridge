using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCamera wrapper (Vice City 1.0 EN). Extiende CPlaceable.
    /// Instancia global TheCamera @ 0x7E4688.
    /// Offsets verificados contra plugin-sdk (plugin_vc/game_vc/CCamera.h) y
    /// direcciones de métodos contra CCamera.cpp (10en).
    /// </summary>
    public class CCamera : CPlaceable
    {
        // TheCamera global (VC 1.0 EN)
        private const int TheCameraAddr = 0x7E4688;

        private static CCamera _theCamera;

        /// <summary>Instancia global de cámara (TheCamera).</summary>
        public static CCamera TheCamera
        {
            get
            {
                if (_theCamera == null)
                    _theCamera = new CCamera((IntPtr)TheCameraAddr);
                return _theCamera;
            }
        }

        public CCamera(IntPtr address) : base(address) { }

        public CCamera(int address) : base((IntPtr)address) { }

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_bWideScreenOnOffset = 0x6D;
        private const int m_nActiveCamOffset = 0x76;
        private const int m_fCarZoomValueSmoothOffset = 0xE4;
        private const int m_fCarZoomValueScriptOffset = 0x130;
        private const int m_fCamShakeForceOffset = 0x12C;
        private const int m_fFOV_Wide_ScreenOffset = 0x138;
        private const int m_fNearClipScriptOffset = 0x13C;
        private const int m_fPedZoomValueSmoothOffset = 0x148;
        private const int m_fPedZoomValueScriptOffset = 0x14C;
        private const int m_fOrientationOffset = 0x160;
        private const int m_fPlayerExhaustionOffset = 0x168;
        private const int m_asCamsOffset = 0x188;   // CCam[3]
        private const int m_bFadingOffset = 0x86B;
        private const int m_bMusicFadingOffset = 0x86C;
        private const int m_fFLOATingFadeOffset = 0x910;
        private const int m_fFLOATingFadeMusicOffset = 0x914;
        private const int m_nFadingDirectionOffset = 0x940;
        private const int m_nFadeTimeStartedOffset = 0x950;
        private const int m_nFadeTimeStartedMusicOffset = 0x954;

        // --- Campos estáticos ---
        private const int m_nFadeColorsSetAddr = 0x6FAD6C;
        private const int m_bUseMouse3rdPersonAddr = 0xA10B4C;
        private const int m_f3rdPersonCHairMultXAddr = 0xA0D91C;
        private const int m_f3rdPersonCHairMultYAddr = 0xA0D924;
        private const int m_fMouseAccelVerticalAddr = 0xA0D964;
        private const int m_fMouseAccelHorzntalAddr = 0x94DBD0;

        // --- Direcciones de métodos (VC 1.0 EN, thiscall) ---
        private const int InitAddr = 0x46F108;
        private const int ProcessAddr = 0x46C58C;
        private const int FadeAddr = 0x46FBCB;
        private const int SetWideScreenOnAddr = 0x46B875;
        private const int SetWideScreenOffAddr = 0x46B863;
        private const int CamShakeAddr = 0x46FF21;
        private const int SetMotionBlurAddr = 0x46BA00;
        private const int SetFadeColourAddr = 0x46BA35;
        private const int RestoreAddr = 0x46BC7D;
        private const int RestoreWithJumpCutAddr = 0x46BB24;
        private const int GetScreenRectAddr = 0x46FD5D;
        private const int GetGameCamPositionAddr = 0x46F730;
        private const int GetScreenFadeStatusAddr = 0x46F737;
        private const int GetFadingAddr = 0x46F777;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _FadeFn(IntPtr _this, float timeToFade, short fadingDirection);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CamShakeFn(IntPtr _this, float force, float x, float y, float z);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetMotionBlurFn(IntPtr _this, int red, int green, int blue, int motionBlur, int blurType);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetFadeColourFn(IntPtr _this, byte red, byte green, byte blue);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _GetScreenRectFn(IntPtr _this, out CRect rect);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _GetGameCamPositionFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);

        private static readonly _ThisVoidFn _Init = Memory.CallFunction<_ThisVoidFn>(InitAddr);
        private static readonly _ThisVoidFn _Process = Memory.CallFunction<_ThisVoidFn>(ProcessAddr);
        private static readonly _FadeFn _Fade = Memory.CallFunction<_FadeFn>(FadeAddr);
        private static readonly _ThisVoidFn _SetWideScreenOn = Memory.CallFunction<_ThisVoidFn>(SetWideScreenOnAddr);
        private static readonly _ThisVoidFn _SetWideScreenOff = Memory.CallFunction<_ThisVoidFn>(SetWideScreenOffAddr);
        private static readonly _CamShakeFn _CamShake = Memory.CallFunction<_CamShakeFn>(CamShakeAddr);
        private static readonly _SetMotionBlurFn _SetMotionBlur = Memory.CallFunction<_SetMotionBlurFn>(SetMotionBlurAddr);
        private static readonly _SetFadeColourFn _SetFadeColour = Memory.CallFunction<_SetFadeColourFn>(SetFadeColourAddr);
        private static readonly _ThisVoidFn _Restore = Memory.CallFunction<_ThisVoidFn>(RestoreAddr);
        private static readonly _ThisVoidFn _RestoreWithJumpCut = Memory.CallFunction<_ThisVoidFn>(RestoreWithJumpCutAddr);
        private static readonly _GetScreenRectFn _GetScreenRect = Memory.CallFunction<_GetScreenRectFn>(GetScreenRectAddr);
        private static readonly _GetGameCamPositionFn _GetGameCamPosition = Memory.CallFunction<_GetGameCamPositionFn>(GetGameCamPositionAddr);
        private static readonly _ThisBoolFn _GetScreenFadeStatus = Memory.CallFunction<_ThisBoolFn>(GetScreenFadeStatusAddr);
        private static readonly _ThisBoolFn _GetFading = Memory.CallFunction<_ThisBoolFn>(GetFadingAddr);

        // --- Propiedades de campos ---

        /// <summary>Índice de la cámara activa (0..2).</summary>
        public byte ActiveCamIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nActiveCamOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nActiveCamOffset, value);
        }

        /// <summary>Modo panorámico activo.</summary>
        public bool WideScreenOn
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bWideScreenOnOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bWideScreenOnOffset, value);
        }

        /// <summary>Fade in/out activo.</summary>
        public bool Fading
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bFadingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bFadingOffset, value);
        }

        /// <summary>Fade de música activo.</summary>
        public bool MusicFading
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bMusicFadingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bMusicFadingOffset, value);
        }

        /// <summary>Dirección del fade (-1 = fundido a negro, 1 = desde negro).</summary>
        public short FadingDirection
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nFadingDirectionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nFadingDirectionOffset, value);
        }

        /// <summary>Momento en que empezó el fade (ms).</summary>
        public uint FadeTimeStarted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nFadeTimeStartedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nFadeTimeStartedOffset, value);
        }

        /// <summary>Valor de fade en coma flotante (0.0 - 1.0).</summary>
        public float FloatFade
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFLOATingFadeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFLOATingFadeOffset, value);
        }

        /// <summary>Fuerza del temblor de cámara.</summary>
        public float CamShakeForce
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCamShakeForceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCamShakeForceOffset, value);
        }

        /// <summary>Orientación de la cámara (para peds andando).</summary>
        public float Orientation
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fOrientationOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fOrientationOffset, value);
        }

        /// <summary>Agotamiento del jugador (apuntado impreciso) 0.0-1.0.</summary>
        public float PlayerExhaustion
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fPlayerExhaustionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fPlayerExhaustionOffset, value);
        }

        /// <summary>Near clip fijado por script.</summary>
        public float NearClipScript
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fNearClipScriptOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fNearClipScriptOffset, value);
        }

        /// <summary>FOV en modo panorámico.</summary>
        public float FOV_Wide_Screen
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFOV_Wide_ScreenOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFOV_Wide_ScreenOffset, value);
        }

        /// <summary>Valor de zoom de coche (suavizado).</summary>
        public float CarZoomValueSmooth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCarZoomValueSmoothOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCarZoomValueSmoothOffset, value);
        }

        /// <summary>Valor de zoom de peatón (suavizado).</summary>
        public float PedZoomValueSmooth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fPedZoomValueSmoothOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fPedZoomValueSmoothOffset, value);
        }

        /// <summary>Obtiene la instancia CCam activa.</summary>
        public CCam ActiveCam
        {
            get
            {
                byte idx = ActiveCamIndex;
                if (idx > 2) idx = 0;
                return new CCam(BaseAddress + m_asCamsOffset + idx * CCam.Size);
            }
        }

        /// <summary>Obtiene una cámara por índice (0..2).</summary>
        public CCam GetCam(int index)
        {
            if (index < 0 || index > 2) throw new ArgumentOutOfRangeException(nameof(index), "0..2");
            return new CCam(BaseAddress + m_asCamsOffset + index * CCam.Size);
        }

        // --- Campos estáticos ---
        public static bool UseMouse3rdPerson
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(m_bUseMouse3rdPersonAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(m_bUseMouse3rdPersonAddr, value);
        }

        public static float MouseAccelVertical
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(m_fMouseAccelVerticalAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(m_fMouseAccelVerticalAddr, value);
        }

        public static float MouseAccelHorizontal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(m_fMouseAccelHorzntalAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(m_fMouseAccelHorzntalAddr, value);
        }

        public static float ThirdPersonChairMultX
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(m_f3rdPersonCHairMultXAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(m_f3rdPersonCHairMultXAddr, value);
        }

        public static float ThirdPersonChairMultY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(m_f3rdPersonCHairMultYAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(m_f3rdPersonCHairMultYAddr, value);
        }

        // --- Métodos ---

        public void Init() => _Init((IntPtr)BaseAddress);

        public void Process() => _Process((IntPtr)BaseAddress);

        /// <summary>Inicia un fade.</summary>
        /// <param name="timeToFade">Tiempo en segundos.</param>
        /// <param name="fadingDirection">-1 = fundido a negro, 1 = desde negro.</param>
        public void Fade(float timeToFade, short fadingDirection) => _Fade((IntPtr)BaseAddress, timeToFade, fadingDirection);

        public void SetWideScreenOn() => _SetWideScreenOn((IntPtr)BaseAddress);

        public void SetWideScreenOff() => _SetWideScreenOff((IntPtr)BaseAddress);

        /// <summary>Hace temblar la cámara.</summary>
        public void CamShake(float force, float x, float y, float z) => _CamShake((IntPtr)BaseAddress, force, x, y, z);

        /// <summary>Aplica motion blur.</summary>
        public void SetMotionBlur(int red, int green, int blue, int motionBlur, int blurType)
            => _SetMotionBlur((IntPtr)BaseAddress, red, green, blue, motionBlur, blurType);

        /// <summary>Fija el color del fade.</summary>
        public void SetFadeColour(byte red, byte green, byte blue)
            => _SetFadeColour((IntPtr)BaseAddress, red, green, blue);

        public void Restore() => _Restore((IntPtr)BaseAddress);

        public void RestoreWithJumpCut() => _RestoreWithJumpCut((IntPtr)BaseAddress);

        /// <summary>Obtiene el rectángulo de pantalla (para posicionar HUD).</summary>
        public CRect GetScreenRect()
        {
            _GetScreenRect((IntPtr)BaseAddress, out CRect rect);
            return rect;
        }

        /// <summary>Obtiene la posición de la cámara de juego.</summary>
        public CVector GetGameCamPosition()
        {
            IntPtr vecPtr = _GetGameCamPosition((IntPtr)BaseAddress);
            if (vecPtr == IntPtr.Zero) return default;
            return Memory.ReadVector(vecPtr.ToInt32());
        }

        /// <summary>Devuelve true si la pantalla está fundida a negro.</summary>
        public bool GetScreenFadeStatus() => _GetScreenFadeStatus((IntPtr)BaseAddress);

        /// <summary>Devuelve true si hay un fade en curso.</summary>
        public bool GetFading() => _GetFading((IntPtr)BaseAddress);
    }
}
