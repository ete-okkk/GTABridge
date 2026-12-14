using System;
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
    }
}
