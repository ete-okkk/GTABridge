using GTASDK.ViceCity;

namespace GTASDK.Gameplay
{
    /// <summary>
    /// Camera commands. The script camera is a temporary override; call
    /// <see cref="Restore"/> when the set piece ends or the player loses control forever.
    /// </summary>
    public static class Camera
    {
        /// <summary>Hands the camera back to the game.</summary>
        public static void Restore()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.RESTORE_CAMERA);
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
        public static void PointAt(CVector position, int switchStyle = 0)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_POINT,
                position.X, position.Y, position.Z, switchStyle);
        }

        /// <summary>Points the script camera at the player.</summary>
        public static void PointAtPlayer(int mode = 0, int switchStyle = 0)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_PLAYER, 0, mode, switchStyle);
        }

        /// <summary>Points the script camera at a ped.</summary>
        public static void PointAt(Ped ped, int mode = 0, int switchStyle = 0)
        {
            if (ped.Exists)
            {
                GameplayRuntime.EnsureGameThread();
                ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_CHAR, ped.Handle, mode, switchStyle);
            }
        }

        /// <summary>Points the script camera at a vehicle.</summary>
        public static void PointAt(Car car, int mode = 0, int switchStyle = 0)
        {
            if (car.Exists)
            {
                GameplayRuntime.EnsureGameThread();
                ScriptCall.Call(ScriptCommands.POINT_CAMERA_AT_CAR, car.Handle, mode, switchStyle);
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
