using System.Windows.Forms;

namespace GTABridge
{
    /// <summary>
    /// Keyboard queries against the state the game itself reads (<c>CPad</c>), exposed as
    /// <see cref="Game.Input"/>.
    ///
    /// <para>
    /// <see cref="GameEvents"/> samples the buffers once per frame, after the game has updated
    /// them, so the "just pressed" / "just released" variants are real edges: they are true on
    /// exactly one frame. Use those for one-shot actions (spawn, toggle) instead of
    /// <see cref="IsKeyDown(System.Windows.Forms.Keys)"/>, which stays true while the key is held.
    /// </para>
    ///
    /// <para>
    /// Before the event catalog is installed (unrecognised executable) the edges cannot be
    /// sampled and return false; the live state still works through the Windows key state.
    /// </para>
    /// </summary>
    public sealed class GameInput
    {
        /// <summary>True while the key is held down.</summary>
        public bool IsKeyDown(Keys key)
        {
            return GameEvents.IsKeyDown(key);
        }

        /// <summary>True only on the frame the key went down (no auto-repeat).</summary>
        public bool IsKeyJustPressed(Keys key)
        {
            return GameEvents.IsKeyJustPressed(key);
        }

        /// <summary>True only on the frame the key was released.</summary>
        public bool IsKeyJustReleased(Keys key)
        {
            return GameEvents.IsKeyJustReleased(key);
        }

        /// <summary>True while the virtual key <paramref name="virtualKey"/> is held down.</summary>
        public bool IsKeyDown(int virtualKey)
        {
            return GameEvents.IsKeyDown((Keys)virtualKey);
        }

        /// <summary>True only on the frame <paramref name="virtualKey"/> went down.</summary>
        public bool IsKeyJustPressed(int virtualKey)
        {
            return GameEvents.IsKeyJustPressed((Keys)virtualKey);
        }

        /// <summary>True only on the frame <paramref name="virtualKey"/> was released.</summary>
        public bool IsKeyJustReleased(int virtualKey)
        {
            return GameEvents.IsKeyJustReleased((Keys)virtualKey);
        }
    }
}
