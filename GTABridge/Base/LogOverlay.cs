namespace GTABridge
{
    /// <summary>
    /// Optional overlay with the last lines of the log, drawn on top of the game with
    /// <see cref="Game.Hud"/> from <see cref="GameEvents.DrawAfterFade"/>.
    ///
    /// <para>
    /// <b>It is disabled by default</b> and does not hook anything until you ask for it. It is the
    /// quick way to see on screen what a mod has just written without leaving the game to look at
    /// the file (useful in tests with the game in fullscreen or on another machine):
    /// </para>
    ///
    /// <code>
    /// if (Game.Input.IsKeyJustPressed(Keys.F8))
    ///     LogOverlay.Enabled = !LogOverlay.Enabled;
    ///
    /// LogOverlay.Lines = 8;      // 1..40, 12 by default
    /// LogOverlay.Scale = 0.7f;   // text size
    /// LogOverlay.Color = new CRGBA(255, 255, 160);
    /// </code>
    ///
    /// <para>
    /// It does not replace the file: the same messages still go to <see cref="Diagnostics.LogFile"/>.
    /// The in-memory ring fills with whatever passes the level filter (<c>GTABRIDGE_LOGLEVEL</c>),
    /// so with <c>GTABRIDGE_LOGLEVEL=Debug</c> the debug lines are shown too.
    /// </para>
    /// </summary>
    public static class LogOverlay
    {
        private const int MaxLines = 40;

        private static bool _enabled;
        private static int _lines = 12;
        private static float _scale = 0.75f;
        private static float _x = 10f;
        private static float _y = 10f;
        private static CRGBA _color = new CRGBA(255, 255, 160, 255);

        /// <summary>
        /// Enables or disables the overlay. Enabling it subscribes to
        /// <see cref="GameEvents.DrawAfterFade"/>; disabling it unsubscribes. Change it from
        /// a tick (game thread), not from another thread.
        /// </summary>
        public static bool Enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled == value)
                    return;

                _enabled = value;
                if (value)
                    GameEvents.DrawAfterFade += Draw;
                else
                    GameEvents.DrawAfterFade -= Draw;
            }
        }

        /// <summary>How many lines are shown (1..40). Default 12.</summary>
        public static int Lines
        {
            get { return _lines; }
            set { _lines = value < 1 ? 1 : (value > MaxLines ? MaxLines : value); }
        }

        /// <summary>Multiplier of the text size (see <see cref="GameHud.Print"/>).</summary>
        public static float Scale
        {
            get { return _scale; }
            set { _scale = value <= 0f || float.IsNaN(value) ? 1f : value; }
        }

        /// <summary>X coordinate of the overlay, in screen pixels.</summary>
        public static float X
        {
            get { return _x; }
            set { _x = value; }
        }

        /// <summary>Y coordinate of the first line, in screen pixels.</summary>
        public static float Y
        {
            get { return _y; }
            set { _y = value; }
        }

        /// <summary>Text colour (a light yellow by default).</summary>
        public static CRGBA Color
        {
            get { return _color; }
            set { _color = value; }
        }

        private static void Draw()
        {
            if (!_enabled || Game.IsShuttingDown)
                return;

            string[] lines = Diagnostics.RecentLines(_lines);
            float lineHeight = Game.Hud.LineHeight(_scale);
            float y = _y;

            for (int i = 0; i < lines.Length; i++)
            {
                if (Game.Hud.Print(lines[i], _x, y, _scale, _color))
                    y += lineHeight;
            }
        }
    }
}
