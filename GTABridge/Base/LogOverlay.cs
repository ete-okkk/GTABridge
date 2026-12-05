namespace GTABridge
{
    /// <summary>
    /// Optional overlay with the last lines of the log, drawn on top of the game with
    /// <see cref="Game.Hud"/> from <see cref="GameEvents.DrawAfterFade"/>.
    ///
    /// <para>
    /// <b>Está desactivado por defecto</b> y no se engancha a nada hasta que lo pides. Es la
    /// forma rápida de ver en pantalla lo que un mod acaba de escribir sin salir a mirar el
    /// fichero (útil en pruebas con el juego en pantalla completa o en otra máquina):
    /// </para>
    ///
    /// <code>
    /// if (Game.Input.IsKeyJustPressed(Keys.F8))
    ///     LogOverlay.Enabled = !LogOverlay.Enabled;
    ///
    /// LogOverlay.Lines = 8;      // 1..40, por defecto 12
    /// LogOverlay.Scale = 0.7f;   // tamaño del texto
    /// LogOverlay.Color = new CRGBA(255, 255, 160);
    /// </code>
    ///
    /// <para>
    /// No sustituye al fichero: los mismos mensajes siguen en <see cref="Diagnostics.LogFile"/>.
    /// El anillo en memoria se llena con lo que pasa el filtro de nivel (<c>GTABRIDGE_LOGLEVEL</c>),
    /// así que con <c>GTABRIDGE_LOGLEVEL=Debug</c> también se ven las líneas de depuración.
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
        /// Activa o desactiva el overlay. Al activarlo se suscribe a
        /// <see cref="GameEvents.DrawAfterFade"/>; al desactivarlo se da de baja. Cámbialo desde
        /// un tick (hilo del juego), no desde otro hilo.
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

        /// <summary>Cuántas líneas se muestran (1..40). Por defecto 12.</summary>
        public static int Lines
        {
            get { return _lines; }
            set { _lines = value < 1 ? 1 : (value > MaxLines ? MaxLines : value); }
        }

        /// <summary>Multiplicador del tamaño del texto (ver <see cref="GameHud.Print"/>).</summary>
        public static float Scale
        {
            get { return _scale; }
            set { _scale = value <= 0f || float.IsNaN(value) ? 1f : value; }
        }

        /// <summary>Coordenada X del overlay, en píxeles de pantalla.</summary>
        public static float X
        {
            get { return _x; }
            set { _x = value; }
        }

        /// <summary>Coordenada Y de la primera línea, en píxeles de pantalla.</summary>
        public static float Y
        {
            get { return _y; }
            set { _y = value; }
        }

        /// <summary>Color del texto (por defecto un amarillo claro).</summary>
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
