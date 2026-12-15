using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    public static partial class Text
    {
        /// <summary>
        /// Width in pixels of <paramref name="text"/> with the current font settings
        /// (<c>CFont::GetStringWidth</c>, 0x550650). <paramref name="sentence"/> mirrors the
        /// native argument (sentence-width special cases). Null or empty text returns 0 without
        /// touching the game. Custom font drawing stays in the low-level <see cref="CFont"/>
        /// wrapper; use this for layout/crosshair math together with
        /// <see cref="Camera.GetScreenRect"/>.
        /// </summary>
        public static float MeasureWidth(string text, bool sentence = false)
        {
            if (string.IsNullOrEmpty(text))
                return 0f;
            GameplayRuntime.EnsureGameThread();
            return CFont.GetStringWidth(text, sentence);
        }

        /// <summary>Alias of <see cref="MeasureWidth(string, bool)"/>.</summary>
        public static float Measure(string text, bool sentence = false)
        {
            return MeasureWidth(text, sentence);
        }
    }
}
