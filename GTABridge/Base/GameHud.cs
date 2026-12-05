using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>
    /// Text on screen with the game font, exposed as <see cref="Game.Hud"/>.
    ///
    /// <para>
    /// Es la ruta que ya usa <c>VCTrainer</c> (<see cref="CFont"/> con una escala proporcional a
    /// la resolución), empaquetada para que un mod no tenga que recordar la secuencia de setters.
    /// Llámalo desde un callback de dibujo (<c>OnDraw</c>, <see cref="GameEvents.Draw"/> o
    /// <see cref="GameEvents.DrawAfterFade"/>): los setters de <see cref="CFont"/> son estado
    /// global, así que cada llamada los vuelve a fijar.
    /// </para>
    ///
    /// <para>
    /// <b>Fuera de partida no dibuja y no falla</b>: devuelve <c>false</c> en el menú, la pantalla
    /// de carga o durante la muerte. La fuente del juego depende de recursos que solo existen con
    /// una partida cargada.
    /// </para>
    ///
    /// <code>
    /// public void OnDraw()
    /// {
    ///     Game.Hud.Print("F5: coche", 20f, 20f);
    ///     Game.Hud.PrintCentered("Misión completada", Game.Hud.Height * 0.25f);
    /// }
    /// </code>
    /// </summary>
    public sealed class GameHud
    {
        /// <summary>Altura de referencia del juego: la escala del texto se calcula contra ella.</summary>
        public const float BaseHeight = 448f;

        /// <summary>Escala horizontal de <see cref="CFont"/> para <c>scale = 1</c> a 448p.</summary>
        public const float BaseScaleX = 0.34f;

        /// <summary>Escala vertical de <see cref="CFont"/> para <c>scale = 1</c> a 448p.</summary>
        public const float BaseScaleY = 0.70f;

        private static readonly CRGBA ShadowColor = new CRGBA(0, 0, 0, 255);

        internal GameHud() { }

        /// <summary>Ancho de la pantalla en píxeles (640 si el juego aún no lo dice).</summary>
        public float Width
        {
            get
            {
                float width = CScreen.MaximumWidth;
                return width >= 64f ? width : 640f;
            }
        }

        /// <summary>Alto de la pantalla en píxeles (448 si el juego aún no lo dice).</summary>
        public float Height
        {
            get
            {
                float height = CScreen.MaximumHeight;
                return height >= 64f ? height : BaseHeight;
            }
        }

        /// <summary>
        /// Alto de una línea con <paramref name="scale"/> en píxeles, para separar varias líneas
        /// sin adivinar.
        /// </summary>
        public float LineHeight(float scale = 1f)
        {
            return 13f * ResolutionScale * scale;
        }

        /// <summary>
        /// Dibuja una línea de texto en coordenadas de pantalla (en píxeles, con el mismo espacio
        /// que usa <see cref="Width"/>). <paramref name="scale"/> es un multiplicador sobre el
        /// tamaño de referencia (1 ≈ el texto que usa <c>VCTrainer</c>); el tamaño real se ajusta
        /// solo a la resolución.
        /// </summary>
        /// <returns><c>false</c> si no se dibujó (sin partida, texto vacío o fallo de la fuente).</returns>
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
                // El HUD es opcional: un fallo de fuente no debe tumbar el frame.
                return false;
            }
        }

        /// <summary>Como <see cref="Print"/> pero centrado horizontalmente en la pantalla.</summary>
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

        /// <summary>Ancho del texto en píxeles con la escala y estilo por defecto de <see cref="Print"/>.</summary>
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

            // Limpia la orientación anterior antes de fijar la nueva: los setters son acumulativos.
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
            // El segundo argumento debe ser true: con false GetStringWidth se detiene en el
            // primer espacio y mide solo la primera palabra.
            float width = CFont.GetStringWidth(text, true);
            return width > 0f ? width : 0f;
        }
    }
}
