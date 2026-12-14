using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// On-screen text with the game font. <see cref="Print(string, int)"/> shows arbitrary text
    /// (not a GXT key) and uses the persistent-buffer path of <see cref="CMessages"/>, so the
    /// game never keeps a pointer to a marshaled temporary string.
    /// </summary>
    public static partial class Text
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

        /// <summary>Sets the font used by the following text commands (<c>CFont::SetFontStyle</c>).</summary>
        public static void SetFont(TextFont font)
        {
            GameplayRuntime.EnsureGameThread();
            CFont.SetFontStyle((short)font);
        }

        /// <summary>Shows a GXT key immediately (Sanny's <c>PRINT</c>).</summary>
        public static void Print(GxtKey key, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.PRINT, key.ToScriptString(), durationMs, 0);
        }

        /// <summary>Shows a big GXT key immediately (Sanny's <c>PRINT_BIG</c>).</summary>
        public static void PrintBig(GxtKey key, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.PRINT_BIG, key.ToScriptString(), durationMs,
                (int)TextStyle.Middle);
        }

        /// <summary>Shows a big GXT key with a <see cref="TextStyle"/>.</summary>
        public static void PrintBig(GxtKey key, TextStyle style, int durationMs = 5000)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.PRINT_BIG, key.ToScriptString(), durationMs, (int)style);
        }

        /// <summary>Shows a GXT key in the help box (Sanny's <c>PRINT_HELP</c>).</summary>
        public static void PrintHelp(GxtKey key)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.PRINT_HELP, key.ToScriptString());
        }

        /// <summary>
        /// Loads a mission GXT table (7 characters max), the <c>LOAD_MISSION_TEXT</c> the stock
        /// missions use. <b>VC reads the table offset from the loaded main.scm</b>, so only a name
        /// that main.scm declares works. An unknown name can make <c>CText::LoadMissionText</c>
        /// spin forever inside the engine (the chunk loop does not advance when the offset does
        /// not point at a GXT table), so do not call it speculatively: for stock keys use the
        /// already loaded table and <see cref="Print(GxtKey, int)"/>.
        /// </summary>
        public static void LoadMissionText(string tableName)
        {
            if (string.IsNullOrEmpty(tableName) || tableName.Length > 7)
                throw new GameplayException(
                    "Text.LoadMissionText: the table name must be 1..7 characters (a SCM " +
                    "string).\n" +
                    "        Use the name declared by the main.scm header, e.g. \"MAIN\".");
            GameplayRuntime.EnsureGameThread();
            if (!GameplayRuntime.IsAttached)
            {
                throw new GameplayException(
                    "Text.LoadMissionText: no game is attached, so there is no GXT table.\n" +
                    "        Call it from a plugin (OnTick/OnDraw) or from a GTABridge.Gameplay " +
                    "Script.");
            }

            if (!CText.TheText.HasMissionTextOffsets)
            {
                throw new GameplayException(
                    "Text.LoadMissionText: the loaded main.scm declares no mission text tables.\n" +
                    "        Use the stock GXT keys (Text.Print(GxtKey...)) or ship a main.scm " +
                    "that declares the table.");
            }

            ScriptCall.Call(ScriptCommands.LOAD_MISSION_TEXT, new ScriptString(tableName));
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
