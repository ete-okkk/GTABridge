using System.Globalization;
using GTABridge.DevConsole.Core.Formatting;
using Terminal.Gui.Drawing;

namespace GTABridge.DevConsole
{
    /// <summary>Theme colors and markup helpers shared by Spectre.Console renderers.</summary>
    public static class SpectreOutput
    {
        public static string Hex(Color color)
        {
            return "#" + color.R.ToString("x2", CultureInfo.InvariantCulture) +
                color.G.ToString("x2", CultureInfo.InvariantCulture) +
                color.B.ToString("x2", CultureInfo.InvariantCulture);
        }

        public static string ColorHex(ConsoleTheme theme, UiTone tone)
        {
            return Hex(ToneColor(theme, tone));
        }

        public static Color ToneColor(ConsoleTheme theme, UiTone tone)
        {
            switch (tone)
            {
                case UiTone.Muted: return theme.Muted;
                case UiTone.Accent: return theme.Accent;
                case UiTone.Info: return theme.Info;
                case UiTone.Success: return theme.Success;
                case UiTone.Warn: return theme.Warn;
                case UiTone.Error: return theme.Error;
                default: return theme.Text;
            }
        }

        public static string MarkupTag(ConsoleTheme theme, UiTone tone, bool bold = false)
        {
            string tag = ColorHex(theme, tone);
            if (bold)
                tag = "bold " + tag;
            return "[" + tag + "]";
        }

        public static string Escape(string text)
        {
            return Spectre.Console.Markup.Escape(text ?? string.Empty);
        }
    }
}
