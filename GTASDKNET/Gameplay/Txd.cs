namespace GTASDK.Gameplay
{
    /// <summary>
    /// Texture-dictionary commands (Sanny's <c>Txd</c> class). Load a dictionary, load the
    /// sprites the HUD needs, then remove the dictionary when the mission ends.
    ///
    /// <code>
    /// Txd.LoadDictionary("mymission");
    /// Txd.LoadSprite(1, "myicon");
    /// Hud.DrawSprite(1, ...);
    /// Txd.Remove();
    /// </code>
    /// </summary>
    public static class Txd
    {
        /// <summary>Loads a texture dictionary by name (<c>LOAD_TEXTURE_DICTIONARY</c>).</summary>
        public static void LoadDictionary(string name)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.LOAD_TEXTURE_DICTIONARY, name);
        }

        /// <summary>Loads a sprite from the most recently loaded dictionary.</summary>
        public static void LoadSprite(int slot, string textureName)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.LOAD_SPRITE, slot, textureName);
        }

        /// <summary>Unloads every dictionary and sprite loaded through these commands.</summary>
        public static void Remove()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.REMOVE_TEXTURE_DICTIONARY);
        }
    }
}
