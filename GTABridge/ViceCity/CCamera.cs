using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CCamera wrapper (Vice City 1.0 EN). Extends CPlaceable. Global instance TheCamera @ 0x7E4688. Offsets verified against plugin-sdk (plugin_vc/game_vc/CCamera.h) and method addresses against CCamera.cpp (10en).</summary>
    public class CCamera : CPlaceable
    {
        // TheCamera global (VC 1.0 EN)
        private const int TheCameraAddr = 0x7E4688;

        private static CCamera _theCamera;

        /// <summary>Global camera instance (TheCamera).</summary>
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

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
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
        private const int m_PlayerWeaponModeOffset = 0x700;       // tQueuedMode (0xC)
        private const int m_vecAimingTargetCoorsOffset = 0x724;   // CVector
        private const int m_bFadingOffset = 0x86B;
        private const int m_bMusicFadingOffset = 0x86C;
        private const int m_fFLOATingFadeOffset = 0x910;
        private const int m_fFLOATingFadeMusicOffset = 0x914;
        private const int m_nFadingDirectionOffset = 0x940;
        private const int m_nFadeTimeStartedOffset = 0x950;
        private const int m_nFadeTimeStartedMusicOffset = 0x954;

        // --- Static fields ---
        private const int m_nFadeColorsSetAddr = 0x6FAD6C;
        private const int m_bUseMouse3rdPersonAddr = 0xA10B4C;
        private const int m_f3rdPersonCHairMultXAddr = 0xA0D91C;
        private const int m_f3rdPersonCHairMultYAddr = 0xA0D924;
        private const int m_fMouseAccelVerticalAddr = 0xA0D964;
        private const int m_fMouseAccelHorzntalAddr = 0x94DBD0;

        // --- Method addresses (VC 1.0 EN, thiscall) ---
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
        private const int SetNewPlayerWeaponModeAddr = 0x46B90D;
        private const int ClearPlayerWeaponModeAddr = 0x46FE51;
        private const int UpdateAimingCoorsAddr = 0x467A8C;
        private const int Using1stPersonWeaponModeAddr = 0x46B8E2;
        private const int Find3rdPersonQuickAimPitchAddr = 0x46F7C6;
        private const int Find3rdPersonCamTargetVectorAddr = 0x46F890;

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
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetNewPlayerWeaponModeFn(IntPtr _this, short mode, short minZoom, short maxZoom);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _UpdateAimingCoorsFn(IntPtr _this, ref CVector target);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate float _ThisFloatFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _Find3rdPersonCamTargetVectorFn(IntPtr _this, float distance,
            CVector weaponPos, ref CVector vecSource, ref CVector vecTarget);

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
        private static readonly _SetNewPlayerWeaponModeFn _SetNewPlayerWeaponMode =
            Memory.CallFunction<_SetNewPlayerWeaponModeFn>(SetNewPlayerWeaponModeAddr);
        private static readonly _ThisVoidFn _ClearPlayerWeaponMode =
            Memory.CallFunction<_ThisVoidFn>(ClearPlayerWeaponModeAddr);
        private static readonly _UpdateAimingCoorsFn _UpdateAimingCoors =
            Memory.CallFunction<_UpdateAimingCoorsFn>(UpdateAimingCoorsAddr);
        private static readonly _ThisBoolFn _Using1stPersonWeaponMode =
            Memory.CallFunction<_ThisBoolFn>(Using1stPersonWeaponModeAddr);
        private static readonly _ThisFloatFn _Find3rdPersonQuickAimPitch =
            Memory.CallFunction<_ThisFloatFn>(Find3rdPersonQuickAimPitchAddr);
        private static readonly _Find3rdPersonCamTargetVectorFn _Find3rdPersonCamTargetVector =
            Memory.CallFunction<_Find3rdPersonCamTargetVectorFn>(Find3rdPersonCamTargetVectorAddr);

        // --- Field properties ---

        /// <summary>Index of the active camera (0..2).</summary>
        public byte ActiveCamIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nActiveCamOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nActiveCamOffset, value);
        }

        /// <summary>Widescreen mode active.</summary>
        public bool WideScreenOn
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bWideScreenOnOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bWideScreenOnOffset, value);
        }

        /// <summary>Fade in/out active.</summary>
        public bool Fading
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bFadingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bFadingOffset, value);
        }

        /// <summary>Music fade active.</summary>
        public bool MusicFading
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bMusicFadingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bMusicFadingOffset, value);
        }

        /// <summary>Fade direction (-1 = fade to black, 1 = from black).</summary>
        public short FadingDirection
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nFadingDirectionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nFadingDirectionOffset, value);
        }

        /// <summary>Time the fade started (ms).</summary>
        public uint FadeTimeStarted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nFadeTimeStartedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nFadeTimeStartedOffset, value);
        }

        /// <summary>Floating-point fade value (0.0 - 1.0).</summary>
        public float FloatFade
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFLOATingFadeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFLOATingFadeOffset, value);
        }

        /// <summary>Camera shake force.</summary>
        public float CamShakeForce
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCamShakeForceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCamShakeForceOffset, value);
        }

        /// <summary>Camera orientation (for walking peds).</summary>
        public float Orientation
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fOrientationOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fOrientationOffset, value);
        }

        /// <summary>Player exhaustion (inaccurate aiming) 0.0-1.0.</summary>
        public float PlayerExhaustion
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fPlayerExhaustionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fPlayerExhaustionOffset, value);
        }

        /// <summary>Near clip set by script.</summary>
        public float NearClipScript
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fNearClipScriptOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fNearClipScriptOffset, value);
        }

        /// <summary>FOV in widescreen mode.</summary>
        public float FOV_Wide_Screen
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFOV_Wide_ScreenOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFOV_Wide_ScreenOffset, value);
        }

        /// <summary>Car zoom value (smoothed).</summary>
        public float CarZoomValueSmooth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCarZoomValueSmoothOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCarZoomValueSmoothOffset, value);
        }

        /// <summary>Ped zoom value (smoothed).</summary>
        public float PedZoomValueSmooth
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fPedZoomValueSmoothOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fPedZoomValueSmoothOffset, value);
        }

        /// <summary>Queued player weapon camera mode (<c>m_PlayerWeaponMode.Mode</c>, 0x700).</summary>
        public short PlayerWeaponMode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_PlayerWeaponModeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_PlayerWeaponModeOffset, value);
        }

        /// <summary>Minimum zoom of the queued player weapon mode (<c>m_PlayerWeaponMode.MinZoom</c>, 0x708).</summary>
        public short PlayerWeaponModeMinZoom
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_PlayerWeaponModeOffset + 0x8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_PlayerWeaponModeOffset + 0x8, value);
        }

        /// <summary>Maximum zoom of the queued player weapon mode (<c>m_PlayerWeaponMode.MaxZoom</c>, 0x70A).</summary>
        public short PlayerWeaponModeMaxZoom
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_PlayerWeaponModeOffset + 0xA);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_PlayerWeaponModeOffset + 0xA, value);
        }

        /// <summary>Aiming target coordinates used by the weapon/camera aiming code (<c>m_vecAimingTargetCoors</c>, 0x724).</summary>
        public CVector AimingTargetCoors
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecAimingTargetCoorsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecAimingTargetCoorsOffset, value);
        }

        /// <summary>Gets the active CCam instance.</summary>
        public CCam ActiveCam
        {
            get
            {
                byte idx = ActiveCamIndex;
                if (idx > 2) idx = 0;
                return new CCam(BaseAddress + m_asCamsOffset + idx * CCam.Size);
            }
        }

        /// <summary>Gets a camera by index (0..2).</summary>
        public CCam GetCam(int index)
        {
            if (index < 0 || index > 2) throw new ArgumentOutOfRangeException(nameof(index), "0..2");
            return new CCam(BaseAddress + m_asCamsOffset + index * CCam.Size);
        }

        // --- Static fields ---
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

        // --- Methods ---

        public void Init() => _Init((IntPtr)BaseAddress);

        public void Process() => _Process((IntPtr)BaseAddress);

        /// <summary>Starts a fade.</summary>
        /// <param name="timeToFade">Time in seconds.</param>
        /// <param name="fadingDirection">-1 = fade to black, 1 = from black.</param>
        public void Fade(float timeToFade, short fadingDirection) => _Fade((IntPtr)BaseAddress, timeToFade, fadingDirection);

        public void SetWideScreenOn() => _SetWideScreenOn((IntPtr)BaseAddress);

        public void SetWideScreenOff() => _SetWideScreenOff((IntPtr)BaseAddress);

        /// <summary>Shakes the camera.</summary>
        public void CamShake(float force, float x, float y, float z) => _CamShake((IntPtr)BaseAddress, force, x, y, z);

        /// <summary>Applies motion blur.</summary>
        public void SetMotionBlur(int red, int green, int blue, int motionBlur, int blurType)
            => _SetMotionBlur((IntPtr)BaseAddress, red, green, blue, motionBlur, blurType);

        /// <summary>Sets the fade colour.</summary>
        public void SetFadeColour(byte red, byte green, byte blue)
            => _SetFadeColour((IntPtr)BaseAddress, red, green, blue);

        public void Restore() => _Restore((IntPtr)BaseAddress);

        public void RestoreWithJumpCut() => _RestoreWithJumpCut((IntPtr)BaseAddress);

        /// <summary>Gets the screen rectangle (to position the HUD).</summary>
        public CRect GetScreenRect()
        {
            _GetScreenRect((IntPtr)BaseAddress, out CRect rect);
            return rect;
        }

        /// <summary>Gets the game camera position.</summary>
        public CVector GetGameCamPosition()
        {
            IntPtr vecPtr = _GetGameCamPosition((IntPtr)BaseAddress);
            if (vecPtr == IntPtr.Zero) return default;
            return Memory.ReadVector(vecPtr.ToInt32());
        }

        /// <summary>Returns true if the screen is faded to black.</summary>
        public bool GetScreenFadeStatus() => _GetScreenFadeStatus((IntPtr)BaseAddress);

        /// <summary>Returns true if a fade is in progress.</summary>
        public bool GetFading() => _GetFading((IntPtr)BaseAddress);

        /// <summary><c>CCamera::SetNewPlayerWeaponMode</c> — 0x46B90D. Sets the queued weapon camera mode and its zoom range.</summary>
        public void SetNewPlayerWeaponMode(short mode, short minZoom, short maxZoom)
            => _SetNewPlayerWeaponMode((IntPtr)BaseAddress, mode, minZoom, maxZoom);

        /// <summary><c>CCamera::ClearPlayerWeaponMode</c> — 0x46FE51. Returns the camera to the normal player mode.</summary>
        public void ClearPlayerWeaponMode() => _ClearPlayerWeaponMode((IntPtr)BaseAddress);

        /// <summary><c>CCamera::UpdateAimingCoors</c> — 0x467A8C. Stores the aim target (<c>m_vecAimingTargetCoors</c>).</summary>
        public void UpdateAimingCoors(CVector target) => _UpdateAimingCoors((IntPtr)BaseAddress, ref target);

        /// <summary><c>CCamera::Using1stPersonWeaponMode</c> — 0x46B8E2.</summary>
        public bool Using1stPersonWeaponMode() => _Using1stPersonWeaponMode((IntPtr)BaseAddress);

        /// <summary><c>CCamera::Find3rdPersonQuickAimPitch</c> — 0x46F7C6.</summary>
        public float Find3rdPersonQuickAimPitch() => _Find3rdPersonQuickAimPitch((IntPtr)BaseAddress);

        /// <summary>
        /// <c>CCamera::Find3rdPersonCamTargetVector</c> — 0x46F890. Builds the third-person
        /// aiming ray from the active camera and the engine aim point
        /// (<see cref="ThirdPersonChairMultX"/>/<see cref="ThirdPersonChairMultY"/>):
        /// <paramref name="vecSource"/> receives the ray origin projected onto the weapon
        /// position and <paramref name="vecTarget"/> the point at <paramref name="distance"/>
        /// along the aim direction. Returns true on the third-person crosshair path.
        /// </summary>
        public bool Find3rdPersonCamTargetVector(float distance, CVector weaponPos,
            ref CVector vecSource, ref CVector vecTarget)
            => _Find3rdPersonCamTargetVector((IntPtr)BaseAddress, distance, weaponPos,
                ref vecSource, ref vecTarget);
    }
}
