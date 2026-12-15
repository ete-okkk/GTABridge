using System;
using System.Runtime.CompilerServices;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Camera commands. The script camera is a temporary override; call
    /// <see cref="Restore"/> when the set piece ends or the player loses control forever.
    /// </summary>
    public static partial class Camera
    {
        /// <summary>Standard on-foot camera (<c>MODE_FOLLOWPED</c>).</summary>
        public const int ModeFollowPed = 4;

        /// <summary>Fixed camera (<c>MODE_FIXED</c>).</summary>
        public const int ModeFixed = 15;

        /// <summary>Standard vehicle camera, also used by helis and planes (<c>MODE_CAM_ON_A_STRING</c>).</summary>
        public const int ModeCamOnAString = 18;

        /// <summary>Boat camera (<c>MODE_BEHINDBOAT</c>).</summary>
        public const int ModeBehindBoat = 22;

        /// <summary>Interpolate from the current shot to the new one.</summary>
        public const int SwitchSmooth = 1;

        /// <summary>Cut straight to the new shot.</summary>
        public const int SwitchJumpCut = 2;

        /// <summary>Hands the camera back to the game.</summary>
        public static void Restore()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.RESTORE_CAMERA);
        }

        /// <summary>
        /// True when the engine is rendering the widescreen (cinematic) mode
        /// (<c>CCamera::m_bWideScreenOn</c>). CLEO's <c>IS_CAMERA_IN_WIDESCREEN_MODE</c>.
        /// </summary>
        public static bool IsWidescreen
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CCamera.TheCamera.WideScreenOn;
            }
        }

        /// <summary>Restores the camera with a jump cut (no interpolation).</summary>
        public static void RestoreJumpCut()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.RESTORE_CAMERA_JUMPCUT);
        }

        /// <summary>Puts the camera behind the player.</summary>
        public static void BehindPlayer()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_CAMERA_BEHIND_PLAYER);
        }

        /// <summary>Puts the camera in front of the player.</summary>
        public static void InFrontOfPlayer()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_CAMERA_IN_FRONT_OF_PLAYER);
        }

        /// <summary>Camera zoom level used by the script camera.</summary>
        public static void SetZoom(int zoom)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_CAMERA_ZOOM, zoom);
        }

        /// <summary>Shakes the camera.</summary>
        public static void Shake(int intensity)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SHAKE_CAM, intensity);
        }

        /// <summary>Fades the screen in or out.</summary>
        public static void Fade(int timeMs, bool fadeIn)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DO_FADE, timeMs, fadeIn ? 1 : 0);
        }

        /// <summary>Colour used by the next fade.</summary>
        public static void SetFadeColour(int red, int green, int blue)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_FADING_COLOUR, red, green, blue);
        }

        /// <summary>True while a fade is in progress.</summary>
        public static bool IsFading
        {
            get { return ScriptCall.Condition(ScriptCommands.GET_FADING_STATUS); }
        }

        /// <summary>True when a world point is inside the screen.</summary>
        public static bool IsPointOnScreen(CVector position, float radius = 0f)
        {
            GameplayRuntime.EnsureGameThread();
            return ScriptCall.Condition(ScriptCommands.IS_POINT_ON_SCREEN,
                position.X, position.Y, position.Z, radius);
        }

        /// <summary>Points the script camera at a fixed position.</summary>
        /// <param name="position">World position to look at.</param>
        /// <param name="switchStyle">
        /// <see cref="SwitchSmooth"/> or <see cref="SwitchJumpCut"/>. Never pass <c>0</c>:
        /// the VC camera only understands those two values and otherwise ignores the command.
        /// </param>
        public static void PointAt(CVector position, int switchStyle = SwitchJumpCut)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_POINT,
                position.X, position.Y, position.Z, switchStyle);
        }

        /// <summary>Points the script camera at the player.</summary>
        /// <param name="mode">Camera mode; defaults to <see cref="ModeFollowPed"/>.</param>
        /// <param name="switchStyle"><see cref="SwitchSmooth"/> or <see cref="SwitchJumpCut"/>.</param>
        public static void PointAtPlayer(int mode = ModeFollowPed, int switchStyle = SwitchJumpCut)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_PLAYER, 0, mode, switchStyle);
        }

        /// <summary>Points at the player with the typed camera and switch enums.</summary>
        public static void PointAtPlayer(CameraMode mode, SwitchType switchStyle = SwitchType.JumpCut)
        {
            PointAtPlayer((int)mode, (int)switchStyle);
        }

        /// <summary>Points the script camera at a ped.</summary>
        /// <param name="ped">Ped to follow.</param>
        /// <param name="mode">Camera mode; defaults to <see cref="ModeFollowPed"/>.</param>
        /// <param name="switchStyle"><see cref="SwitchSmooth"/> or <see cref="SwitchJumpCut"/>.</param>
        public static void PointAt(Ped ped, int mode = ModeFollowPed, int switchStyle = SwitchJumpCut)
        {
            if (ped.Exists)
            {
                GameplayRuntime.EnsureGameThread();
                ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_CHAR, ped.Handle, mode, switchStyle);
            }
        }

        /// <summary>Points at a ped with the typed camera and switch enums.</summary>
        public static void PointAt(Ped ped, CameraMode mode,
            SwitchType switchStyle = SwitchType.JumpCut)
        {
            PointAt(ped, (int)mode, (int)switchStyle);
        }

        /// <summary>
        /// Points the script camera at a vehicle. Boats need <see cref="ModeBehindBoat"/>:
        /// pass it explicitly, the default is the car/heli/plane camera.
        /// </summary>
        /// <param name="car">Vehicle to follow.</param>
        /// <param name="mode">
        /// Camera mode. The default is <see cref="ModeCamOnAString"/> on purpose: in VC,
        /// <c>MODE_NONE</c> (0) is resolved against the <b>previous</b> entity, so a ped on
        /// screen turns a vehicle request into the on-foot camera and leaves the view frozen.
        /// </param>
        /// <param name="switchStyle"><see cref="SwitchSmooth"/> or <see cref="SwitchJumpCut"/>.</param>
        public static void PointAt(Car car, int mode = ModeCamOnAString,
            int switchStyle = SwitchJumpCut)
        {
            if (car.Exists)
            {
                GameplayRuntime.EnsureGameThread();
                ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_CAR, car.Handle, mode, switchStyle);
            }
        }

        /// <summary>Points at a vehicle with the typed camera and switch enums.</summary>
        public static void PointAt(Car car, CameraMode mode,
            SwitchType switchStyle = SwitchType.JumpCut)
        {
            PointAt(car, (int)mode, (int)switchStyle);
        }

        /// <summary>
        /// Current camera mode of the active camera (<c>CCam::m_nCamMode</c>). Reading it is the
        /// state the engine is rendering with, whatever set it.
        ///
        /// <para>
        /// The setter writes that field directly, the way the script opcodes store a mode, but it
        /// does <b>not</b> give the camera a target or a fixed position: a mode that needs them
        /// will run with the previous setup. Use <see cref="PointAt(Car,int,int)"/>,
        /// <see cref="PointAt(Ped,int,int)"/>, <see cref="PointAtPlayer(int,int)"/> or
        /// <see cref="SetFixedPosition"/> for the complete calls, and
        /// <see cref="Restore"/> when the set piece ends.
        /// </para>
        /// </summary>
        public static CameraMode Mode
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return (CameraMode)CCamera.TheCamera.ActiveCam.CamMode;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                CCamera.TheCamera.ActiveCam.CamMode = (short)value;
            }
        }

        /// <summary>
        /// Entity the active camera is looking at (<c>CCam::m_pCamTargetEntity</c>), or an invalid
        /// entity when it has no target or the target is not a ped, a vehicle or an object.
        /// </summary>
        public static Entity Target
        {
            get
            {
                GameplayRuntime.EnsureGameThread();

                CEntity raw = CCamera.TheCamera.ActiveCam.CamTargetEntity;
                if (raw == null || raw.BaseAddress == 0 ||
                    !Memory.IsReadable(raw.BaseAddress + 0x50, 1))
                    return default(Entity);

                // CEntity::m_nType (3 bits at 0x50): 2 = vehicle, 3 = ped, 4 = object.
                switch (raw.Type)
                {
                    case 2:
                        return Entity.FromCar(Car.From(new CVehicle((IntPtr)raw.BaseAddress)));
                    case 3:
                        return Entity.FromPed(Ped.From(new CPed((IntPtr)raw.BaseAddress)));
                    case 4:
                        return Entity.FromObject(MapObject.From(new CObject((IntPtr)raw.BaseAddress)));
                    default:
                        return default(Entity);
                }
            }
        }

        /// <summary>Fixes the camera at a position, looking along <paramref name="upOffset"/>.</summary>
        public static void SetFixedPosition(CVector position, CVector upOffset)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_FIXED_CAMERA_POSITION,
                position.X, position.Y, position.Z,
                upOffset.X, upOffset.Y, upOffset.Z);
        }

        /// <summary>Near clipping plane of the script camera.</summary>
        public static void SetNearClip(float distance)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_NEAR_CLIP, distance);
        }

        /// <summary>Enables or disables widescreen mode.</summary>
        public static void SetWidescreen(bool state)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SWITCH_WIDESCREEN, state);
        }

        /// <summary>Current camera world position.</summary>
        public static CVector Position
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CCamera.TheCamera.GetGameCamPosition();
            }
        }

        /// <summary>Lowest field of view accepted by <see cref="FieldOfView"/> (degrees).</summary>
        public const float MinFieldOfView = 20f;

        /// <summary>Highest field of view accepted by <see cref="FieldOfView"/> (degrees).</summary>
        public const float MaxFieldOfView = 150f;

        /// <summary>Default horizontal multiplier used to reset <see cref="AimPoint"/> X.</summary>
        public const float DefaultAimPointX = 0.53f;

        /// <summary>Default vertical multiplier used to reset <see cref="AimPoint"/> Y.</summary>
        public const float DefaultAimPointY = 0.40f;

        /// <summary>
        /// Field of view in degrees applied every frame to the rendered camera through
        /// <see cref="CDraw.FOV"/> after <c>CGame::Process</c> (the game overwrites it from the
        /// active camera in <c>CCamera::Process</c>). The value stays across camera modes and
        /// transitions until <see cref="ResetFieldOfView"/> or a new game / loaded save.
        /// Reading it returns the override when active, otherwise the engine's current
        /// <see cref="CDraw.FOV"/>.
        ///
        /// <para>
        /// Valid range is <see cref="MinFieldOfView"/>..<see cref="MaxFieldOfView"/>; anything
        /// else throws <see cref="GameplayException"/> before touching the game.
        /// </para>
        /// </summary>
        public static float FieldOfView
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                float over;
                if (CameraFovOverride.TryGet(out over))
                    return over;
                return CDraw.FOV;
            }
            set
            {
                ValidateFieldOfView(value, "Camera.FieldOfView");
                GameplayRuntime.EnsureGameThread();
                CameraFovOverride.Set(value);
            }
        }

        /// <summary>Drops the FOV override and returns to the engine's camera FOV (default 70).</summary>
        public static void ResetFieldOfView()
        {
            GameplayRuntime.EnsureGameThread();
            CameraFovOverride.Clear();
        }

        /// <summary>
        /// Normalised screen aim point (<c>CCamera::m_f3rdPersonCHairMultX/Y</c>,
        /// 0xA0D91C/0xA0D924). X and Y are fractions of the screen in 0..1; the engine defaults
        /// are 0.53 and 0.40 and <c>CCamera::Init</c> resets them on a new game or a load.
        /// Changing them moves the third-person aiming origin used by
        /// <c>Find3rdPersonCamTargetVector</c>, quick aim and the HUD crosshair.
        /// </summary>
        public static CVector2D AimPoint
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return new CVector2D(CCamera.ThirdPersonChairMultX, CCamera.ThirdPersonChairMultY);
            }
            set
            {
                ValidateAimPoint(value.X, value.Y, "Camera.AimPoint");
                GameplayRuntime.EnsureGameThread();
                CCamera.ThirdPersonChairMultX = value.X;
                CCamera.ThirdPersonChairMultY = value.Y;
            }
        }

        /// <summary>Restores <see cref="AimPoint"/> to the engine defaults (0.53, 0.40).</summary>
        public static void ResetAimPoint()
        {
            GameplayRuntime.EnsureGameThread();
            CCamera.ThirdPersonChairMultX = DefaultAimPointX;
            CCamera.ThirdPersonChairMultY = DefaultAimPointY;
        }

        /// <summary>
        /// Aim target coordinates (<c>CCamera::m_vecAimingTargetCoors</c>, 0x724) updated through
        /// <c>CCamera::UpdateAimingCoors</c> (0x467A8C).
        /// </summary>
        public static CVector AimTarget
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CCamera.TheCamera.AimingTargetCoors;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                CCamera.TheCamera.UpdateAimingCoors(value);
            }
        }

        /// <summary>
        /// Computes the third-person aiming ray through
        /// <c>CCamera::Find3rdPersonCamTargetVector</c> (0x46F890), the same function the
        /// engine uses to aim the player's shot from the active camera and <see cref="AimPoint"/>.
        /// <paramref name="source"/> receives the ray origin projected onto
        /// <paramref name="weaponPos"/> and <paramref name="target"/> the point at
        /// <paramref name="distance"/> along the aim direction.
        ///
        /// <para>
        /// Returns true on the normal third-person crosshair path. It returns false while the
        /// player holds the look-behind key; in that case <paramref name="source"/> and
        /// <paramref name="target"/> are still filled with the fallback ray along the active
        /// camera's front vector from <paramref name="weaponPos"/>.
        /// </para>
        ///
        /// <para>
        /// <paramref name="distance"/> must be finite and greater than 0;
        /// <paramref name="weaponPos"/> must contain finite coordinates. Invalid values throw
        /// <see cref="GameplayException"/> before touching the game.
        /// </para>
        /// </summary>
        public static bool GetAimRay(float distance, CVector weaponPos,
            out CVector source, out CVector target)
        {
            ValidateAimRay(distance, weaponPos, "Camera.GetAimRay");
            GameplayRuntime.EnsureGameThread();
            return GetAimRayNative(distance, weaponPos, out source, out target);
        }

        // Kept out of line so the guard above can throw outside the game without the JIT
        // touching CCamera's static delegates (which point at game addresses).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool GetAimRayNative(float distance, CVector weaponPos,
            out CVector source, out CVector target)
        {
            CVector from = default(CVector);
            CVector to = default(CVector);
            bool thirdPerson = CCamera.TheCamera.Find3rdPersonCamTargetVector(distance,
                weaponPos, ref from, ref to);
            source = from;
            target = to;
            return thirdPerson;
        }

        /// <summary>
        /// Queues a player weapon camera mode through <c>CCamera::SetNewPlayerWeaponMode</c>
        /// (0x46B90D). Only the weapon modes of <see cref="CameraMode"/> are accepted:
        /// <see cref="CameraMode.Sniper"/>, <see cref="CameraMode.RocketLauncher"/>,
        /// <see cref="CameraMode.FirstPerson"/>, <see cref="CameraMode.M16FirstPerson"/>,
        /// <see cref="CameraMode.HelicannonFirstPerson"/> and <see cref="CameraMode.Camera"/>.
        /// Call <see cref="ClearWeaponMode"/> (or <see cref="Restore"/>) to return to normal.
        /// </summary>
        public static void SetWeaponMode(CameraMode mode, short minZoom = 0, short maxZoom = 0)
        {
            if (!IsWeaponMode(mode))
            {
                throw new GameplayException(string.Format(
                    "Camera.SetWeaponMode: mode {0} is not a weapon camera mode.\n" +
                    "        Use Sniper(7), RocketLauncher(8), FirstPerson(16), M16FirstPerson(34),\n" +
                    "        HelicannonFirstPerson(45) or Camera(46); call ClearWeaponMode() when done.",
                    (int)mode));
            }

            GameplayRuntime.EnsureGameThread();
            ApplyWeaponMode(mode, minZoom, maxZoom);
        }

        // Kept out of line so the guard above can throw outside the game without the JIT
        // touching CCamera's static delegates (which point at game addresses).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ApplyWeaponMode(CameraMode mode, short minZoom, short maxZoom)
        {
            CCamera.TheCamera.SetNewPlayerWeaponMode((short)mode, minZoom, maxZoom);
        }

        /// <summary>Clears the queued player weapon camera mode (<c>CCamera::ClearPlayerWeaponMode</c>, 0x46FE51).</summary>
        public static void ClearWeaponMode()
        {
            GameplayRuntime.EnsureGameThread();
            ClearWeaponModeNative();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ClearWeaponModeNative()
        {
            CCamera.TheCamera.ClearPlayerWeaponMode();
        }

        /// <summary>True when the engine is in a first-person weapon camera mode.</summary>
        public static bool IsFirstPersonWeaponMode
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return IsFirstPersonWeaponModeNative();
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool IsFirstPersonWeaponModeNative()
        {
            return CCamera.TheCamera.Using1stPersonWeaponMode();
        }

        /// <summary>True for the <see cref="CameraMode"/> values accepted by <see cref="SetWeaponMode"/>.</summary>
        public static bool IsWeaponMode(CameraMode mode)
        {
            return mode == CameraMode.Sniper
                || mode == CameraMode.RocketLauncher
                || mode == CameraMode.FirstPerson
                || mode == CameraMode.M16FirstPerson
                || mode == CameraMode.HelicannonFirstPerson
                || mode == CameraMode.Camera;
        }

        internal static void ValidateFieldOfView(float value, string operation)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) ||
                value < MinFieldOfView || value > MaxFieldOfView)
            {
                throw new GameplayException(string.Format(
                    "{0}: {1} is outside {2}..{3} degrees.\n" +
                    "        Use a value in that range (the engine default is 70) and call ResetFieldOfView() when done.",
                    operation, value, MinFieldOfView, MaxFieldOfView));
            }
        }

        internal static void ValidateAimPoint(float x, float y, string operation)
        {
            if (float.IsNaN(x) || float.IsInfinity(x) || x < 0f || x > 1f ||
                float.IsNaN(y) || float.IsInfinity(y) || y < 0f || y > 1f)
            {
                throw new GameplayException(string.Format(
                    "{0}: ({1}, {2}) is outside 0..1.\n" +
                    "        X and Y are fractions of the screen; call ResetAimPoint() for the defaults (0.53, 0.40).",
                    operation, x, y));
            }
        }

        internal static void ValidateAimRay(float distance, CVector weaponPos, string operation)
        {
            if (float.IsNaN(distance) || float.IsInfinity(distance) || distance <= 0f)
            {
                throw new GameplayException(string.Format(
                    "{0}: distance {1} must be a finite positive number.\n" +
                    "        Pass the ray length in world units (for example 100f).",
                    operation, distance));
            }

            if (float.IsNaN(weaponPos.X) || float.IsInfinity(weaponPos.X) ||
                float.IsNaN(weaponPos.Y) || float.IsInfinity(weaponPos.Y) ||
                float.IsNaN(weaponPos.Z) || float.IsInfinity(weaponPos.Z))
            {
                throw new GameplayException(
                    operation + ": the weapon position contains NaN or infinity.\n" +
                    "        Pass finite world coordinates, such as Player.Local.Position.");
            }
        }
    }
}
