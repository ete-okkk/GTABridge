using GTASDK.ViceCity;

namespace GTASDK.Gameplay
{
    /// <summary>
    /// On-screen text with the game font. <see cref="Print(string, int)"/> shows arbitrary text
    /// (not a GXT key) and uses the persistent-buffer path of <see cref="CMessages"/>, so the
    /// game never keeps a pointer to a marshaled temporary string.
    /// </summary>
    public static class Text
    {
        /// <summary>Shows a short message immediately for <paramref name="durationMs"/>.</summary>
        public static void Print(string message, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.AddMessageJumpQ(message ?? string.Empty, durationMs, 0);
        }

        /// <summary>Shows a big message immediately for <paramref name="durationMs"/>.</summary>
        public static void PrintBig(string message, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.AddBigMessageQ(message ?? string.Empty, durationMs, 0);
        }

        /// <summary>Shows a message immediately (alias of <see cref="Print"/>).</summary>
        public static void PrintNow(string message, int durationMs = 5000)
        {
            Print(message, durationMs);
        }

        /// <summary>Queues a message behind the current one.</summary>
        public static void PrintSoon(string message, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.AddMessage(message ?? string.Empty, durationMs, 0);
        }

        /// <summary>Shows a message with one number embedded (use <c>~1~</c> in the text).</summary>
        public static void PrintWithNumber(string message, int number, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.AddMessageJumpQWithNumber(message ?? string.Empty, durationMs, 0,
                number, 0, 0, 0, 0, 0);
        }

        /// <summary>Shows a big message with one number embedded.</summary>
        public static void PrintBigWithNumber(string message, int number, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.AddBigMessageWithNumber(message ?? string.Empty, durationMs, 0,
                number, 0, 0, 0, 0, 0);
        }

        /// <summary>Shows a help box (the black box at the bottom).</summary>
        public static void PrintHelp(string message, bool quick = false)
        {
            GameplayRuntime.EnsureGameThread();
            CHud.SetHelpMessage(message ?? string.Empty, quick, false);
        }

        /// <summary>Shows a help box that stays until <see cref="ClearHelp"/>.</summary>
        public static void PrintHelpForever(string message)
        {
            GameplayRuntime.EnsureGameThread();
            CHud.SetHelpMessage(message ?? string.Empty, false, true);
        }

        /// <summary>Clears the help box.</summary>
        public static void ClearHelp()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CLEAR_HELP);
        }

        /// <summary>Clears the messages the game is showing.</summary>
        public static void Clear()
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.ClearAllMessagesDisplayedByGame();
        }

        /// <summary>Clears only the small messages, keeping big ones.</summary>
        public static void ClearSmall()
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.ClearSmallMessagesOnly();
        }

        /// <summary>Removes one previously printed small message.</summary>
        public static void ClearThis(string message)
        {
            GameplayRuntime.EnsureGameThread();
            CMessages.ClearThisPrint(message ?? string.Empty);
        }
    }
}
