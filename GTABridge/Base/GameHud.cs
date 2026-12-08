using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>
    /// Text on screen with the game font, exposed as <see cref="Game.Hud"/>.
    ///
    /// <para>
    /// It is the <see cref="CFont"/> path with a scale proportional to the resolution, packaged
    /// so a mod does not have to remember the sequence of setters. Call it from a drawing callback
    /// (<c>OnDraw</c>, <see cref="GameEvents.Draw"/> or <see cref="GameEvents.DrawAfterFade"/>):
    /// the <see cref="CFont"/> setters are global state, so every call sets them again.
    /// </para>
    ///
    /// <para>
    /// <b>Outside a save game it draws nothing and does not fail</b>: it returns <c>false</c> in
    /// the menu, the loading screen or during death. The game font depends on resources that only
    /// exist with a save game loaded.
    /// </para>
    ///
    /// <code>
    /// public void OnDraw()
    /// {
    ///     Game.Hud.Print("F5: car", 20f, 20f);
    ///     Game.Hud.PrintCentered("Mission completed", Game.Hud.Height * 0.25f);
    /// }
    /// </code>
    /// </summary>
    public sealed class GameHud
    {
        /// <summary>Game reference height: text scale is computed against it.</summary>
        public const float BaseHeight = 448f;

        /// <summary>Horizontal scale of <see cref="CFont"/> for <c>scale = 1</c> at 448p.</summary>
        public const float BaseScaleX = 0.34f;

        /// <summary>Vertical scale of <see cref="CFont"/> for <c>scale = 1</c> at 448p.</summary>
        public const float BaseScaleY = 0.70f;

        private static readonly CRGBA ShadowColor = new CRGBA(0, 0, 0, 255);

        internal GameHud() { }

        /// <summary>Screen width in pixels (640 if the game does not say yet).</summary>
        public float Width
        {
            get
            {
                float width = CScreen.MaximumWidth;
                return width >= 64f ? width : 640f;
            }
        }

        /// <summary>Screen height in pixels (448 if the game has not reported it yet).</summary>
        public float Height
        {
            get
            {
                float height = CScreen.MaximumHeight;
                return height >= 64f ? height : BaseHeight;
            }
        }

        /// <summary>
        /// Height of one line with <paramref name="scale"/> in pixels, to separate several lines
        /// without guessing.
        /// </summary>
        public float LineHeight(float scale = 1f)
        {
            return 13f * ResolutionScale * scale;
        }

        /// <summary>
        /// Draws one line of text in screen coordinates (in pixels, with the same space that
        /// <see cref="Width"/> uses). <paramref name="scale"/> is a multiplier over the reference
        /// size (1 ≈ the base HUD size); the real size is adjusted automatically to the
        /// resolution.
        /// </summary>
        /// <returns><c>false</c> if nothing was drawn (no save game, empty text or font failure).</returns>
        public bool Print(string text, float x, float y,
            float scale = 1f,
            CRGBA? color = null,
            eFontStyle style = eFontStyle.FONT_STANDARD,
            eFontAlignment alignment = eFontAlignment.ALIGN_LEFT,
            bool shadow = true)
        {
            if (!Game.IsPlaying || Game.IsShuttingDown || string.IsNullOrEmpty(text))
                return false;

            try
            {
                ApplyStyle(scale, style, alignment, shadow);

                CRGBA actual = color ?? CRGBA.White;
                CFont.SetColor(ref actual);
                CFont.PrintString(x, y, text);
                return true;
            }
            catch
            {
                // The HUD is optional: a font failure must not take the frame down.
                return false;
            }
        }

        /// <summary>Like <see cref="Print"/> but centred horizontally on the screen.</summary>
        public bool PrintCentered(string text, float y,
            float scale = 1f,
            CRGBA? color = null,
            eFontStyle style = eFontStyle.FONT_STANDARD,
            bool shadow = true)
        {
            if (!Game.IsPlaying || Game.IsShuttingDown || string.IsNullOrEmpty(text))
                return false;

            try
            {
                ApplyStyle(scale, style, eFontAlignment.ALIGN_LEFT, shadow);
                float width = MeasureCurrent(text);
                return Print(text, (Width - width) * 0.5f, y, scale, color, style,
                    eFontAlignment.ALIGN_LEFT, shadow);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Width of the text in pixels with the default scale and style of <see cref="Print"/>.</summary>
        public float Measure(string text, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text))
                return 0f;

            try
            {
                ApplyStyle(scale, eFontStyle.FONT_STANDARD, eFontAlignment.ALIGN_LEFT, true);
                return MeasureCurrent(text);
            }
            catch
            {
                return 0f;
            }
        }

        private float ResolutionScale
        {
            get { return Height / BaseHeight; }
        }

        private void ApplyStyle(float scale, eFontStyle style, eFontAlignment alignment, bool shadow)
        {
            if (scale <= 0f || float.IsNaN(scale))
                scale = 1f;

            float resolution = ResolutionScale;

            CFont.SetFontStyle((short)style);
            CFont.SetPropOn();
            CFont.SetBackgroundOff();

            // Clears the previous orientation before setting the new one: the setters are cumulative.
            CFont.SetJustifyOff();
            CFont.SetRightJustifyOff();
            CFont.SetCentreOff();
            CFont.SetOrientation(alignment);

            CFont.SetScale(BaseScaleX * scale * resolution, BaseScaleY * scale * resolution);

            if (shadow)
            {
                CRGBA drop = ShadowColor;
                CFont.SetDropShadowPosition(1);
                CFont.SetDropColor(ref drop);
            }
            else
            {
                CFont.SetDropShadowPosition(0);
            }
        }

        private static float MeasureCurrent(string text)
        {
            // The second argument must be true: with false GetStringWidth stops at the
            // first space and measures only the first word.
            float width = CFont.GetStringWidth(text, true);
            return width > 0f ? width : 0f;
        }
    }
}
