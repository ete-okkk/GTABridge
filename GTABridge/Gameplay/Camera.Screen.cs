using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    public static partial class Camera
    {
        /// <summary>
        /// Current screen rectangle (<c>CCamera::GetScreenRect</c>, 0x46FD5D): the virtual
        /// 640x480-like coordinates used by HUD and text drawing. Require the game thread.
        /// </summary>
        public static CRect GetScreenRect()
        {
            GameplayRuntime.EnsureGameThread();
            return CCamera.TheCamera.GetScreenRect();
        }

        /// <summary>Property form of <see cref="GetScreenRect"/>.</summary>
        public static CRect ScreenRect
        {
            get { return GetScreenRect(); }
        }
    }
}
