namespace GTABridge.Gameplay
{
    /// <summary>
    /// Texture-dictionary commands (Sanny's <c>Txd</c> class). Load a dictionary, load the
    /// sprites the HUD needs, then remove the dictionary when the mission ends.
    ///
    /// <para>
    /// Names go to the game as 8-byte SCM strings (7 characters plus the null terminator), so
    /// keep dictionary and sprite names at 7 characters or fewer; longer names throw
    /// <see cref="GameplayException"/> instead of being silently truncated.
    /// </para>
    ///
    /// <code>
    /// Txd.LoadDictionary("mytxd");
    /// Txd.LoadSprite(1, "myicon");
    /// Txd.Remove();
    /// </code>
    /// </summary>
    public static partial class Txd
    {
        /// <summary>Loads a texture dictionary by name (<c>LOAD_TEXTURE_DICTIONARY</c>).</summary>
        public static void LoadDictionary(string name)
        {
            ScriptString scriptName = Name(name, "LoadDictionary");
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.LOAD_TEXTURE_DICTIONARY, scriptName);
        }

        /// <summary>Loads a sprite from the most recently loaded dictionary.</summary>
        public static void LoadSprite(int slot, string textureName)
        {
            ScriptString scriptName = Name(textureName, "LoadSprite");
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.LOAD_SPRITE, slot, scriptName);
        }

        /// <summary>Unloads every dictionary and sprite loaded through these commands.</summary>
        public static void Remove()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.REMOVE_TEXTURE_DICTIONARY);
        }

        private static ScriptString Name(string value, string action)
        {
            if (string.IsNullOrEmpty(value))
                throw new GameplayException("Txd." + action + ": the name is empty.");
            if (value.Length > 7)
                throw new GameplayException("Txd." + action + ": '" + value + "' is " +
                    value.Length + " characters long and the maximum is 7.\n" +
                    "        Names travel as an 8-byte SCM string (7 + terminator).");

            return new ScriptString(value);
        }
    }
}
