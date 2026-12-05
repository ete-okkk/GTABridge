using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Game clock helpers. Hours and minutes are the values shown by the HUD; the clock is the
    /// native <see cref="CClock"/>, not a separate timer.
    /// </summary>
    public static partial class Clock
    {
        /// <summary>Current hour (0-23).</summary>
        public static int Hours
        {
            get { return CClock.GameClockHours; }
            set { Set(value, Minutes); }
        }

        /// <summary>Current minute (0-59).</summary>
        public static int Minutes
        {
            get { return CClock.GameClockMinutes; }
            set { Set(Hours, value); }
        }

        /// <summary>Current game time in milliseconds.</summary>
        public static int GameTimeMs
        {
            get { return CTimer.TimeInMilliseconds; }
        }

        /// <summary>Sets the clock.</summary>
        public static void Set(int hours, int minutes)
        {
            GameplayRuntime.EnsureGameThread();
            CClock.SetGameClock((byte)(hours % 24), (byte)(minutes % 60));
        }

        /// <summary>Saves the clock so it can be restored later.</summary>
        public static void Store()
        {
            GameplayRuntime.EnsureGameThread();
            CClock.StoreClock();
        }

        /// <summary>Restores a clock saved with <see cref="Store"/>.</summary>
        public static void Restore()
        {
            GameplayRuntime.EnsureGameThread();
            CClock.RestoreClock();
        }

        /// <summary>Minutes until the given time of day.</summary>
        public static int MinutesUntil(int hours, int minutes)
        {
            GameplayRuntime.EnsureGameThread();
            return (int)CClock.GetGameClockMinutesUntil((byte)(hours % 24), (byte)(minutes % 60));
        }

        /// <summary>True when the current hour is between <paramref name="fromHour"/> and <paramref name="toHour"/>.</summary>
        public static bool IsBetween(int fromHour, int toHour)
        {
            GameplayRuntime.EnsureGameThread();
            return CClock.GetIsTimeInRange((byte)(fromHour % 24), (byte)(toHour % 24));
        }

        /// <summary>Game speed (1 = normal).</summary>
        public static void SetTimeScale(float scale)
        {
            World.SetTimeScale(scale);
        }
    }
}
