using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Direct HUD state over the <see cref="CHud"/> wrapper: help-box visibility, message
    /// cleanup and custom zone/vehicle names. Unlike the SCM text commands these do not need a
    /// script tick; call them from OnTick/OnDraw. Custom screen-space drawing (sprites, lines,
    /// fonts with UVs) stays in the low-level <see cref="CSprite2d"/> / <see cref="CFont"/>
    /// wrappers; the easy layer only measures text and exposes the screen rectangle.
    /// </summary>
    public static partial class Hud
    {
        /// <summary>True while the engine is showing the help box (<c>CHud::IsHelpMessageBeingDisplayed</c>).</summary>
        public static bool IsHelpMessageDisplayed
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.IsHelpMessageBeingDisplayed();
            }
        }

        /// <summary>State machine value of the help box (<c>CHud::m_HelpMessageState</c>).</summary>
        public static uint HelpMessageState
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.HelpMessageState;
            }
        }

        /// <summary>Help-box timer in milliseconds (<c>CHud::m_HelpMessageTimer</c>).</summary>
        public static int HelpMessageTimer
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.HelpMessageTimer;
            }
        }

        /// <summary>Seconds the current help box stays visible (<c>CHud::m_HelpMessageDisplayTime</c>).</summary>
        public static float HelpMessageDisplayTime
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.HelpMessageDisplayTime;
            }
        }

        /// <summary>Whether the HUD is drawn at all (<c>CHud::m_Wants_To_Draw_Hud</c>).</summary>
        public static bool WantsToDrawHud
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.WantsToDrawHud;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                CHud.WantsToDrawHud = value;
            }
        }

        /// <summary>Text currently stored in <c>CHud::m_HelpMessage</c>.</summary>
        public static string HelpMessageText
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.HelpMessageText;
            }
        }

        /// <summary>Text currently stored in <c>CHud::m_Message</c>.</summary>
        public static string MessageText
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.MessageText;
            }
        }

        /// <summary>
        /// Overrides the zone name shown under the radar (<c>CHud::SetZoneName</c>). The native
        /// keeps the pointer; the wrapper copies the text into a persistent UTF-16 buffer.
        /// </summary>
        public static void SetZoneName(string name)
        {
            GameplayRuntime.EnsureGameThread();
            CHud.SetZoneName(name ?? string.Empty);
        }

        /// <summary>Clears the custom zone name override.</summary>
        public static void ClearZoneName()
        {
            SetZoneName(string.Empty);
        }

        /// <summary>Current zone name assigned to the HUD (<c>CHud::m_pZoneName</c>), or null.</summary>
        public static string ZoneName
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.ZoneName;
            }
        }

        /// <summary>
        /// Overrides the vehicle name shown when entering a car (<c>CHud::SetVehicleName</c>),
        /// using the wrapper's persistent native buffer.
        /// </summary>
        public static void SetVehicleName(string name)
        {
            GameplayRuntime.EnsureGameThread();
            CHud.SetVehicleName(name ?? string.Empty);
        }

        /// <summary>Clears the custom vehicle name override.</summary>
        public static void ClearVehicleName()
        {
            SetVehicleName(string.Empty);
        }

        /// <summary>Current vehicle name assigned to the HUD (<c>CHud::m_pVehicleName</c>), or null.</summary>
        public static string VehicleName
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CHud.VehicleName;
            }
        }

        /// <summary>Removes every active HUD message through <c>CHud::GetRidOfAllHudMessages</c>.</summary>
        public static void GetRidOfAllHudMessages()
        {
            GameplayRuntime.EnsureGameThread();
            CHud.GetRidOfAllHudMessages();
        }

        /// <summary>Reinitialises the HUD (<c>CHud::ReInitialise</c>).</summary>
        public static void ReInitialise()
        {
            GameplayRuntime.EnsureGameThread();
            CHud.ReInitialise();
        }
    }
}
