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
        private const int AvoidTheGeometryAddr = 0x473AA4;
        private const int CalculateDerivedValuesAddr = 0x46C3B6;
        private const int CamControlAddr = 0x4700E7;
        private const int DeleteCutSceneCamDataMemoryAddr = 0x46FE25;
        private const int DontProcessObbeCinemaCameraAddr = 0x46FE13;
        private const int DrawBordersForWideScreenAddr = 0x46FC1C;
        private const int FinishCutsceneAddr = 0x46FB3C;
        private const int GetArrPosForVehicleTypeAddr = 0x46F659;
        private const int GetCutSceneFinishTimeAddr = 0x46F77E;
        private const int GetLookDirectionAddr = 0x46F6CE;
        private const int GetLookingForwardFirstPersonAddr = 0x46F6A9;
        private const int GetLookingLRBFirstPersonAddr = 0x46F70B;
        private const int GetPositionAlongSplineAddr = 0x46F652;
        private const int Get_Just_Switched_StatusAddr = 0x46F773;
        private const int IsItTimeForNewcamAddr = 0x46E2C4;
        private const int LoadPathSplinesAddr = 0x46E140;
        private const int ProcessFadeAddr = 0x46C278;
        private const int ProcessMusicFadeAddr = 0x46C10D;
        private const int ProcessObbeCinemaCameraCarAddr = 0x46BFEE;
        private const int ProcessObbeCinemaCameraHeliAddr = 0x46BEE6;
        private const int ProcessObbeCinemaCameraPedAddr = 0x46BE18;
        private const int RenderMotionBlurAddr = 0x46BDE0;
        private const int SetCamCutSceneOffSetAddr = 0x46BB03;
        private const int SetCamPositionForFixedModeAddr = 0x46BA72;
        private const int SetCameraDirectlyBehindForFollowPed_CamOnAStringAddr = 0x46BADE;
        private const int SetCameraDirectlyInFrontForFollowPed_CamOnAStringAddr = 0x46BAB9;
        private const int SetMotionBlurAlphaAddr = 0x46B9F3;
        private const int SetNearClipScriptAddr = 0x46B9E2;
        private const int SetParametersForScriptInterpolationAddr = 0x46B8AE;
        private const int SetRwCameraAddr = 0x46B87A;
        private const int SetZoomValueCamStringScriptAddr = 0x46B743;
        private const int SetZoomValueFollowPedScriptAddr = 0x46B817;
        private const int StartTransitionAddr = 0x46AB08;
        private const int StartTransitionWhenNotFinishedInterAddr = 0x46AAF5;
        private const int StoreValuesDuringInterPolAddr = 0x46AA01;
        private const int TakeControlAddr = 0x46A4F8;
        private const int TakeControlNoEntityAddr = 0x46A494;
        private const int TakeControlWithSplineAddr = 0x46A46A;
        private const int TryToStartNewCamModeAddr = 0x467AAD;
        private const int UpdateSoundDistancesAddr = 0x46A885;
        private const int UpdateTargetEntityAddr = 0x46A5A3;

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
        private delegate int _ThisIntFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolIntIntFn(IntPtr _this, int arg1, int timer);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolIntFn(IntPtr _this, int arg);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisShortFn(IntPtr _this, short mode);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntArgFn(IntPtr _this, int value);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisFloatArgFn(IntPtr _this, float value);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisFloatFloatUIntFn(IntPtr _this, float a, float b, uint c);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrArgFn(IntPtr _this, IntPtr ptr);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisRefVectorFn(IntPtr _this, ref CVector vec);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisTwoRefVectorsFn(IntPtr _this, ref CVector a, ref CVector b);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AvoidGeometryFn(IntPtr _this, ref CVector vector1, ref CVector vector2,
            ref CVector vector3, float arg4);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _StoreInterpolFn(IntPtr _this, ref CVector source, ref CVector target,
            ref CVector up, ref float fov);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _TakeControlFn(IntPtr _this, IntPtr entity, short mode, short typeOfSwitch, int who);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _TakeControlNoEntityFn(IntPtr _this, ref CVector fixedModeVector, short typeOfSwitch, int who);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclVoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _LoadPathSplinesFn(int filePtr);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GetArrPosFn(int vehicleType, out int arrPos);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _Find3rdPersonCamTargetVectorFn(IntPtr _this, float distance,
            CVector weaponPos, ref CVector vecSource, ref CVector vecTarget);


        private bool IsUsable
        {
            get { return BaseAddress != 0 && Memory.IsReadable(BaseAddress, 4); }
        }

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

        public void Init() => Memory.CallFunction<_ThisVoidFn>(InitAddr)((IntPtr)BaseAddress);

        public void Process() => Memory.CallFunction<_ThisVoidFn>(ProcessAddr)((IntPtr)BaseAddress);

        /// <summary>Starts a fade.</summary>
        /// <param name="timeToFade">Time in seconds.</param>
        /// <param name="fadingDirection">-1 = fade to black, 1 = from black.</param>
        public void Fade(float timeToFade, short fadingDirection) => Memory.CallFunction<_FadeFn>(FadeAddr)((IntPtr)BaseAddress, timeToFade, fadingDirection);

        public void SetWideScreenOn() => Memory.CallFunction<_ThisVoidFn>(SetWideScreenOnAddr)((IntPtr)BaseAddress);

        public void SetWideScreenOff() => Memory.CallFunction<_ThisVoidFn>(SetWideScreenOffAddr)((IntPtr)BaseAddress);

        /// <summary>Shakes the camera.</summary>
        public void CamShake(float force, float x, float y, float z) => Memory.CallFunction<_CamShakeFn>(CamShakeAddr)((IntPtr)BaseAddress, force, x, y, z);

        /// <summary>Applies motion blur.</summary>
        public void SetMotionBlur(int red, int green, int blue, int motionBlur, int blurType)
            => Memory.CallFunction<_SetMotionBlurFn>(SetMotionBlurAddr)((IntPtr)BaseAddress, red, green, blue, motionBlur, blurType);

        /// <summary>Sets the fade colour.</summary>
        public void SetFadeColour(byte red, byte green, byte blue)
            => Memory.CallFunction<_SetFadeColourFn>(SetFadeColourAddr)((IntPtr)BaseAddress, red, green, blue);

        public void Restore() => Memory.CallFunction<_ThisVoidFn>(RestoreAddr)((IntPtr)BaseAddress);

        public void RestoreWithJumpCut() => Memory.CallFunction<_ThisVoidFn>(RestoreWithJumpCutAddr)((IntPtr)BaseAddress);

        /// <summary>Gets the screen rectangle (to position the HUD).</summary>
        public CRect GetScreenRect()
        {
            Memory.CallFunction<_GetScreenRectFn>(GetScreenRectAddr)((IntPtr)BaseAddress, out CRect rect);
            return rect;
        }

        /// <summary>Gets the game camera position.</summary>
        public CVector GetGameCamPosition()
        {
            IntPtr vecPtr = Memory.CallFunction<_GetGameCamPositionFn>(GetGameCamPositionAddr)((IntPtr)BaseAddress);
            if (vecPtr == IntPtr.Zero) return default;
            return Memory.ReadVector(vecPtr.ToInt32());
        }

        /// <summary>Returns true if the screen is faded to black.</summary>
        public bool GetScreenFadeStatus() => Memory.CallFunction<_ThisBoolFn>(GetScreenFadeStatusAddr)((IntPtr)BaseAddress);

        /// <summary>Returns true if a fade is in progress.</summary>
        public bool GetFading() => Memory.CallFunction<_ThisBoolFn>(GetFadingAddr)((IntPtr)BaseAddress);

        /// <summary><c>CCamera::SetNewPlayerWeaponMode</c> — 0x46B90D. Sets the queued weapon camera mode and its zoom range.</summary>
        public void SetNewPlayerWeaponMode(short mode, short minZoom, short maxZoom)
            => Memory.CallFunction<_SetNewPlayerWeaponModeFn>(SetNewPlayerWeaponModeAddr)((IntPtr)BaseAddress, mode, minZoom, maxZoom);

        /// <summary><c>CCamera::ClearPlayerWeaponMode</c> — 0x46FE51. Returns the camera to the normal player mode.</summary>
        public void ClearPlayerWeaponMode() => Memory.CallFunction<_ThisVoidFn>(ClearPlayerWeaponModeAddr)((IntPtr)BaseAddress);

        /// <summary><c>CCamera::UpdateAimingCoors</c> — 0x467A8C. Stores the aim target (<c>m_vecAimingTargetCoors</c>).</summary>
        public void UpdateAimingCoors(CVector target) => Memory.CallFunction<_UpdateAimingCoorsFn>(UpdateAimingCoorsAddr)((IntPtr)BaseAddress, ref target);

        /// <summary><c>CCamera::Using1stPersonWeaponMode</c> — 0x46B8E2.</summary>
        public bool Using1stPersonWeaponMode() => Memory.CallFunction<_ThisBoolFn>(Using1stPersonWeaponModeAddr)((IntPtr)BaseAddress);

        /// <summary><c>CCamera::Find3rdPersonQuickAimPitch</c> — 0x46F7C6.</summary>
        public float Find3rdPersonQuickAimPitch() => Memory.CallFunction<_ThisFloatFn>(Find3rdPersonQuickAimPitchAddr)((IntPtr)BaseAddress);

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
            => Memory.CallFunction<_Find3rdPersonCamTargetVectorFn>(Find3rdPersonCamTargetVectorAddr)((IntPtr)BaseAddress, distance, weaponPos,
                ref vecSource, ref vecTarget);

        // --- Additional control/query helpers (VC 1.0 EN) ---

        /// <summary><c>CCamera::AvoidTheGeometry</c> - 0x473AA4.</summary>
        public void AvoidTheGeometry(ref CVector vector1, ref CVector vector2, ref CVector vector3, float arg4)
        {
            if (!IsUsable)
                return;
            Memory.CallFunction<_AvoidGeometryFn>(AvoidTheGeometryAddr)((IntPtr)BaseAddress,
                ref vector1, ref vector2, ref vector3, arg4);
        }

        /// <summary><c>CCamera::CalculateDerivedValues</c> - 0x46C3B6.</summary>
        public void CalculateDerivedValues()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(CalculateDerivedValuesAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::CamControl</c> - 0x4700E7.</summary>
        public void CamControl()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(CamControlAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::DeleteCutSceneCamDataMemory</c> - 0x46FE25.</summary>
        public void DeleteCutSceneCamDataMemory()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(DeleteCutSceneCamDataMemoryAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::DontProcessObbeCinemaCamera</c> - 0x46FE13 (static).</summary>
        public static void DontProcessObbeCinemaCamera()
        {
            if (Memory.IsViceCityImage())
                Memory.CallFunction<_CdeclVoidFn>(DontProcessObbeCinemaCameraAddr)();
        }

        /// <summary><c>CCamera::DrawBordersForWideScreen</c> - 0x46FC1C.</summary>
        public void DrawBordersForWideScreen()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(DrawBordersForWideScreenAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::FinishCutscene</c> - 0x46FB3C.</summary>
        public void FinishCutscene()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(FinishCutsceneAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::GetArrPosForVehicleType</c> - 0x46F659 (static).</summary>
        public static bool GetArrPosForVehicleType(int vehicleType, out int arrPos)
        {
            arrPos = 0;
            if (!Memory.IsViceCityImage())
                return false;
            return Memory.CallFunction<_GetArrPosFn>(GetArrPosForVehicleTypeAddr)(vehicleType, out arrPos);
        }

        /// <summary><c>CCamera::GetCutSceneFinishTime</c> - 0x46F77E.</summary>
        public int GetCutSceneFinishTime()
        {
            return IsUsable
                ? Memory.CallFunction<_ThisIntFn>(GetCutSceneFinishTimeAddr)((IntPtr)BaseAddress)
                : 0;
        }

        /// <summary><c>CCamera::GetLookDirection</c> - 0x46F6CE.</summary>
        public int GetLookDirection()
        {
            return IsUsable
                ? Memory.CallFunction<_ThisIntFn>(GetLookDirectionAddr)((IntPtr)BaseAddress)
                : 0;
        }

        /// <summary><c>CCamera::GetLookingForwardFirstPerson</c> - 0x46F6A9.</summary>
        public bool GetLookingForwardFirstPerson()
        {
            return IsUsable &&
                Memory.CallFunction<_ThisBoolFn>(GetLookingForwardFirstPersonAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::GetLookingLRBFirstPerson</c> - 0x46F70B.</summary>
        public bool GetLookingLRBFirstPerson()
        {
            return IsUsable &&
                Memory.CallFunction<_ThisBoolFn>(GetLookingLRBFirstPersonAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::GetPositionAlongSpline</c> - 0x46F652.</summary>
        public float GetPositionAlongSpline()
        {
            return IsUsable
                ? Memory.CallFunction<_ThisFloatFn>(GetPositionAlongSplineAddr)((IntPtr)BaseAddress)
                : 0f;
        }

        /// <summary><c>CCamera::Get_Just_Switched_Status</c> - 0x46F773.</summary>
        public bool Get_Just_Switched_Status()
        {
            return IsUsable &&
                Memory.CallFunction<_ThisBoolFn>(Get_Just_Switched_StatusAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::IsItTimeForNewcam</c> - 0x46E2C4.</summary>
        public bool IsItTimeForNewcam(int arg1, int timer)
        {
            return IsUsable &&
                Memory.CallFunction<_ThisBoolIntIntFn>(IsItTimeForNewcamAddr)((IntPtr)BaseAddress, arg1, timer);
        }

        /// <summary><c>CCamera::LoadPathSplines</c> - 0x46E140 (static).</summary>
        public static void LoadPathSplines(int filePtr)
        {
            if (Memory.IsViceCityImage())
                Memory.CallFunction<_LoadPathSplinesFn>(LoadPathSplinesAddr)(filePtr);
        }

        /// <summary><c>CCamera::ProcessFade</c> - 0x46C278.</summary>
        public void ProcessFade()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(ProcessFadeAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::ProcessMusicFade</c> - 0x46C10D.</summary>
        public void ProcessMusicFade()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(ProcessMusicFadeAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::ProcessObbeCinemaCameraCar</c> - 0x46BFEE.</summary>
        public void ProcessObbeCinemaCameraCar()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(ProcessObbeCinemaCameraCarAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::ProcessObbeCinemaCameraHeli</c> - 0x46BEE6.</summary>
        public void ProcessObbeCinemaCameraHeli()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(ProcessObbeCinemaCameraHeliAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::ProcessObbeCinemaCameraPed</c> - 0x46BE18.</summary>
        public void ProcessObbeCinemaCameraPed()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(ProcessObbeCinemaCameraPedAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::RenderMotionBlur</c> - 0x46BDE0.</summary>
        public void RenderMotionBlur()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(RenderMotionBlurAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::SetCamCutSceneOffSet</c> - 0x46BB03.</summary>
        public void SetCamCutSceneOffSet(ref CVector cutSceneOffset)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisRefVectorFn>(SetCamCutSceneOffSetAddr)((IntPtr)BaseAddress, ref cutSceneOffset);
        }

        /// <summary><c>CCamera::SetCamPositionForFixedMode</c> - 0x46BA72.</summary>
        public void SetCamPositionForFixedMode(ref CVector source, ref CVector upOffset)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisTwoRefVectorsFn>(SetCamPositionForFixedModeAddr)((IntPtr)BaseAddress,
                    ref source, ref upOffset);
        }

        /// <summary><c>CCamera::SetCameraDirectlyBehindForFollowPed_CamOnAString</c> - 0x46BADE.</summary>
        public void SetCameraDirectlyBehindForFollowPed_CamOnAString()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(SetCameraDirectlyBehindForFollowPed_CamOnAStringAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::SetCameraDirectlyInFrontForFollowPed_CamOnAString</c> - 0x46BAB9.</summary>
        public void SetCameraDirectlyInFrontForFollowPed_CamOnAString()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(SetCameraDirectlyInFrontForFollowPed_CamOnAStringAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::SetMotionBlurAlpha</c> - 0x46B9F3.</summary>
        public void SetMotionBlurAlpha(int alpha)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisIntArgFn>(SetMotionBlurAlphaAddr)((IntPtr)BaseAddress, alpha);
        }

        /// <summary><c>CCamera::SetNearClipScript</c> - 0x46B9E2.</summary>
        public void SetNearClipScript(float nearClip)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisFloatArgFn>(SetNearClipScriptAddr)((IntPtr)BaseAddress, nearClip);
        }

        /// <summary><c>CCamera::SetParametersForScriptInterpolation</c> - 0x46B8AE.</summary>
        public void SetParametersForScriptInterpolation(float stopMoving, float catchUp, uint timeForInterpolation)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisFloatFloatUIntFn>(SetParametersForScriptInterpolationAddr)(
                    (IntPtr)BaseAddress, stopMoving, catchUp, timeForInterpolation);
        }

        /// <summary><c>CCamera::SetRwCamera</c> - 0x46B87A.</summary>
        public void SetRwCamera(IntPtr rwCamera)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisPtrArgFn>(SetRwCameraAddr)((IntPtr)BaseAddress, rwCamera);
        }

        /// <summary><c>CCamera::SetZoomValueCamStringScript</c> - 0x46B743.</summary>
        public void SetZoomValueCamStringScript(short mode)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisShortFn>(SetZoomValueCamStringScriptAddr)((IntPtr)BaseAddress, mode);
        }

        /// <summary><c>CCamera::SetZoomValueFollowPedScript</c> - 0x46B817.</summary>
        public void SetZoomValueFollowPedScript(short mode)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisShortFn>(SetZoomValueFollowPedScriptAddr)((IntPtr)BaseAddress, mode);
        }

        /// <summary><c>CCamera::StartTransition</c> - 0x46AB08.</summary>
        public void StartTransition(short mode)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisShortFn>(StartTransitionAddr)((IntPtr)BaseAddress, mode);
        }

        /// <summary><c>CCamera::StartTransitionWhenNotFinishedInter</c> - 0x46AAF5.</summary>
        public void StartTransitionWhenNotFinishedInter(short mode)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisShortFn>(StartTransitionWhenNotFinishedInterAddr)((IntPtr)BaseAddress, mode);
        }

        /// <summary><c>CCamera::StoreValuesDuringInterPol</c> - 0x46AA01.</summary>
        public void StoreValuesDuringInterPol(ref CVector source, ref CVector target, ref CVector up, ref float fov)
        {
            if (!IsUsable)
            {
                source = default(CVector);
                target = default(CVector);
                up = default(CVector);
                fov = 0f;
                return;
            }
            Memory.CallFunction<_StoreInterpolFn>(StoreValuesDuringInterPolAddr)((IntPtr)BaseAddress,
                ref source, ref target, ref up, ref fov);
        }

        /// <summary><c>CCamera::TakeControl</c> - 0x46A4F8.</summary>
        public void TakeControl(CEntity entity, short mode, short typeOfSwitch, int whoIsInControlOfTheCamera)
        {
            if (!IsUsable || entity == null)
                return;
            Memory.CallFunction<_TakeControlFn>(TakeControlAddr)((IntPtr)BaseAddress,
                (IntPtr)entity.BaseAddress, mode, typeOfSwitch, whoIsInControlOfTheCamera);
        }

        /// <summary><c>CCamera::TakeControlNoEntity</c> - 0x46A494.</summary>
        public void TakeControlNoEntity(ref CVector fixedModeVector, short typeOfSwitch, int whoIsInControlOfTheCamera)
        {
            if (!IsUsable)
                return;
            Memory.CallFunction<_TakeControlNoEntityFn>(TakeControlNoEntityAddr)((IntPtr)BaseAddress,
                ref fixedModeVector, typeOfSwitch, whoIsInControlOfTheCamera);
        }

        /// <summary><c>CCamera::TakeControlWithSpline</c> - 0x46A46A.</summary>
        public void TakeControlWithSpline(short typeOfSwitch)
        {
            if (IsUsable)
                Memory.CallFunction<_ThisShortFn>(TakeControlWithSplineAddr)((IntPtr)BaseAddress, typeOfSwitch);
        }

        /// <summary><c>CCamera::TryToStartNewCamMode</c> - 0x467AAD.</summary>
        public bool TryToStartNewCamMode(int mode)
        {
            return IsUsable &&
                Memory.CallFunction<_ThisBoolIntFn>(TryToStartNewCamModeAddr)((IntPtr)BaseAddress, mode);
        }

        /// <summary><c>CCamera::UpdateSoundDistances</c> - 0x46A885.</summary>
        public void UpdateSoundDistances()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(UpdateSoundDistancesAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CCamera::UpdateTargetEntity</c> - 0x46A5A3.</summary>
        public void UpdateTargetEntity()
        {
            if (IsUsable)
                Memory.CallFunction<_ThisVoidFn>(UpdateTargetEntityAddr)((IntPtr)BaseAddress);
        }
    }
}
