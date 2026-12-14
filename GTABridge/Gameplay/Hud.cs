using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// HUD commands: radar visibility, on-screen timers and counters, help boxes and flashing.
    /// Text is in <see cref="Text"/>; the two share the same font and message system.
    /// </summary>
    public static partial class Hud
    {
        /// <summary>Shows or hides the radar.</summary>
        public static void SetRadarVisible(bool visible)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_RADAR, visible);
        }

        /// <summary>Shows an on-screen timer. <paramref name="countDown"/> selects the direction.</summary>
        public static void ShowTimer(int timerId, bool countDown = false)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_ONSCREEN_TIMER, timerId, countDown ? 1 : 0);
        }

        /// <summary>Shows an on-screen timer with a text label.</summary>
        public static void ShowTimer(int timerId, bool countDown, string label)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_ONSCREEN_TIMER_WITH_STRING, timerId,
                countDown ? 1 : 0, new ScriptString(label));
        }

        /// <summary>Shows an on-screen timer labelled with a GXT key.</summary>
        public static void ShowTimer(int timerId, bool countDown, GxtKey label)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_ONSCREEN_TIMER_WITH_STRING, timerId,
                countDown ? (int)TimerDirection.Down : (int)TimerDirection.Up,
                label.ToScriptString());
        }

        /// <summary>Removes an on-screen timer.</summary>
        public static void HideTimer(int timerId)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CLEAR_ONSCREEN_TIMER, timerId);
        }

        /// <summary>Shows an on-screen counter.</summary>
        public static void ShowCounter(int counterId, int display)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_ONSCREEN_COUNTER, counterId, display);
        }

        /// <summary>Shows an on-screen counter with a text label.</summary>
        public static void ShowCounter(int counterId, int display, string label)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_ONSCREEN_COUNTER_WITH_STRING, counterId, display,
                new ScriptString(label));
        }

        /// <summary>Shows an on-screen counter with a typed display style and GXT label.</summary>
        public static void ShowCounter(int counterId, CounterDisplay display, GxtKey label)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_ONSCREEN_COUNTER_WITH_STRING, counterId,
                (int)display, label.ToScriptString());
        }

        /// <summary>
        /// Shows a counter with a GXT label in a specific screen slot, so several counters can be
        /// on screen at once.
        /// </summary>
        public static void ShowNthCounter(int counterId, CounterDisplay display, int slot,
            GxtKey label)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DISPLAY_NTH_ONSCREEN_COUNTER_WITH_STRING, counterId,
                (int)display, slot, label.ToScriptString());
        }

        /// <summary>Removes an on-screen counter.</summary>
        public static void HideCounter(int counterId)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CLEAR_ONSCREEN_COUNTER, counterId);
        }

        /// <summary>Freezes or unfreezes the on-screen timer.</summary>
        public static void FreezeTimer(bool state)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.FREEZE_ONSCREEN_TIMER, state);
        }

        /// <summary>Flashes a HUD object (Sanny's <c>HudObject</c> index).</summary>
        public static void Flash(int hudObject)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.FLASH_HUD_OBJECT, hudObject);
        }

        /// <summary>Flashes a HUD element with the typed <see cref="HudObject"/>.</summary>
        public static void Flash(HudObject hudObject)
        {
            if (hudObject != HudObject.Armor && hudObject != HudObject.Health &&
                hudObject != HudObject.Radar)
                throw new GameplayException(
                    "Hud.Flash: " + (int)hudObject + " is not a HUD object of VC.\n" +
                    "        Use HudObject.Armor (3), Health (4) or Radar (8); other HUD " +
                    "elements have no flash in this game.");
            Flash((int)hudObject);
        }

        /// <summary>Shows a help box; alias of <see cref="Text.PrintHelp"/>.</summary>
        public static void ShowHelp(string message, bool quick = false)
        {
            Text.PrintHelp(message, quick);
        }

        /// <summary>Clears the help box.</summary>
        public static void ClearHelp()
        {
            Text.ClearHelp();
        }
    }
}
