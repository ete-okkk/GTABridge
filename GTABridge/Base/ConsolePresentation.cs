using System;
using System.Runtime.InteropServices;

namespace GTABridge
{
    /// <summary>
    /// Presentation of the allocated console window: title, ASCII banner and ANSI colours.
    /// Everything here is console-only; the log file keeps the plain lines produced by
    /// <see cref="Diagnostics"/>. When colours are not available (old Windows console,
    /// redirected output, <c>NO_COLOR</c> or <c>GTABRIDGE_CONSOLE_STYLE=plain</c>) the output
    /// falls back to plain text.
    /// </summary>
    internal static class ConsolePresentation
    {
        private const int StdOutputHandle = -11;
        private const uint EnableVirtualTerminalProcessing = 0x0004;

        private const string Reset = "\x1b[0m";
        private const string Dim = "\x1b[90m";
        private const string InfoColor = "\x1b[36m";
        private const string WarnColor = "\x1b[33m";
        private const string ErrorColor = "\x1b[1;31m";
        private const string ContextColor = "\x1b[35m";
        private const string BannerColor = "\x1b[36m";

        private static readonly string[] BannerLines =
        {
            "  ____ _____  _    ____       _     _            ",
            " / ___|_   _|/ \\  | __ ) _ __(_) __| | __ _  ___ ___ ",
            "| |  _  | | / _ \\ |  _ \\| '__| |/ _` |/ _` |/ _ \\/ __|",
            "| |_| | | |/ ___ \\| |_) | |  | | (_| | (_| |  __/\\__ \\",
            " \\____| |_/_/   \\_\\____/|_|  |_|\\__,_|\\__, |\\___||___/",
            "                                      |___/          "
        };

        private static bool _configured;
        private static bool _colorEnabled;

        /// <summary>True once <see cref="Configure"/> ran (the console exists).</summary>
        internal static bool Configured
        {
            get { return _configured; }
        }

        /// <summary>True when ANSI colours were enabled on the console.</summary>
        internal static bool ColorEnabled
        {
            get { return _colorEnabled; }
        }

        /// <summary>Window title set by <see cref="Configure"/>.</summary>
        internal static string Title
        {
            get { return "GTABridge " + Diagnostics.Version + " - GTA Vice City"; }
        }

        /// <summary>Multi-line ASCII banner printed once when the console is created.</summary>
        internal static string Banner
        {
            get { return string.Join(Environment.NewLine, BannerLines); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetConsoleTitleW(string title);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetConsoleMode(IntPtr handle, out uint mode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleMode(IntPtr handle, uint mode);

        [StructLayout(LayoutKind.Sequential)]
        private struct Coord
        {
            public short X;
            public short Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SmallRect
        {
            public short Left;
            public short Top;
            public short Right;
            public short Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ConsoleScreenBufferInfo
        {
            public Coord Size;
            public Coord CursorPosition;
            public short Attributes;
            public SmallRect Window;
            public Coord MaximumWindowSize;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetConsoleScreenBufferInfo(IntPtr handle, out ConsoleScreenBufferInfo info);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleScreenBufferSize(IntPtr handle, Coord size);

        private const int MinimumBufferHeight = 2000;

        /// <summary>
        /// Pure policy of the colour switch. <paramref name="style"/> is the value of
        /// <c>GTABRIDGE_CONSOLE_STYLE</c> (<c>plain</c> disables, <c>color</c> forces even when
        /// redirected, anything else is automatic). <paramref name="noColor"/> is the value of the
        /// <c>NO_COLOR</c> environment variable: any non-empty value disables colours.
        /// </summary>
        internal static bool ShouldUseColor(string style, string noColor, bool outputRedirected)
        {
            if (!string.IsNullOrEmpty(noColor))
                return false;

            style = style == null ? null : style.Trim();
            if (!string.IsNullOrEmpty(style) &&
                style.Equals("plain", StringComparison.OrdinalIgnoreCase))
                return false;

            bool forced = !string.IsNullOrEmpty(style) &&
                style.Equals("color", StringComparison.OrdinalIgnoreCase);
            if (outputRedirected && !forced)
                return false;

            return true;
        }

        /// <summary>
        /// Configures the console window created by <c>Main.EnsureConsole</c>: sets the title,
        /// enables VT processing when allowed and prints the banner. Safe to call once per
        /// process; never throws.
        /// </summary>
        internal static void Configure()
        {
            if (_configured)
                return;
            _configured = true;

            try { SetConsoleTitleW(Title); }
            catch { }
            EnsureScrollback();

            string style = null;
            string noColor = null;
            bool redirected = true;
            try { style = Environment.GetEnvironmentVariable("GTABRIDGE_CONSOLE_STYLE"); }
            catch { }
            try { noColor = Environment.GetEnvironmentVariable("NO_COLOR"); }
            catch { }
            try { redirected = Console.IsOutputRedirected; }
            catch { }

            bool wanted = ShouldUseColor(style, noColor, redirected);
            _colorEnabled = wanted && TryEnableVirtualTerminal();

            try
            {
                Console.WriteLine();
                Console.WriteLine(_colorEnabled
                    ? BannerColor + Banner + Reset
                    : Banner);
                Console.WriteLine();
            }
            catch
            {
                // No console handle: the log file is the record.
            }
        }

        /// <summary>
        /// Gives the console a taller scrollback buffer so the startup banner stays visible
        /// after a long session and can be checked by the in-game test. Best effort.
        /// </summary>
        private static void EnsureScrollback()
        {
            try
            {
                IntPtr handle = GetStdHandle(StdOutputHandle);
                if (handle == IntPtr.Zero || handle == new IntPtr(-1))
                    return;

                ConsoleScreenBufferInfo info;
                if (!GetConsoleScreenBufferInfo(handle, out info))
                    return;
                if (info.Size.Y >= MinimumBufferHeight)
                    return;

                var size = new Coord();
                size.X = info.Size.X;
                size.Y = MinimumBufferHeight;
                SetConsoleScreenBufferSize(handle, size);
            }
            catch
            {
                // Old console host or redirected handle: keep the default buffer.
            }
        }

        private static bool TryEnableVirtualTerminal()
        {
            try
            {
                IntPtr handle = GetStdHandle(StdOutputHandle);
                if (handle == IntPtr.Zero || handle == new IntPtr(-1))
                    return false;

                uint mode;
                if (!GetConsoleMode(handle, out mode))
                    return false;
                if ((mode & EnableVirtualTerminalProcessing) != 0)
                    return true;

                return SetConsoleMode(handle, mode | EnableVirtualTerminalProcessing);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Formats one log line for the console. When <paramref name="color"/> is false the
        /// result is byte-for-byte the plain line written to the log file. With colours, the
        /// ANSI codes only wrap the timestamp, level, plugin context and message; stripping them
        /// gives the same plain line again.
        /// </summary>
        internal static string FormatLine(LogLevel level, string time, string label,
            string prefix, string message, bool color)
        {
            string plain = time + " " + label + " " + prefix + message;
            if (!color)
                return plain;

            var text = new System.Text.StringBuilder(plain.Length + 48);
            text.Append(Dim).Append(time).Append(Reset);
            text.Append(' ');
            text.Append(LevelColor(level)).Append(label).Append(Reset);
            text.Append(' ');
            if (!string.IsNullOrEmpty(prefix))
                text.Append(ContextColor).Append(prefix).Append(Reset);
            text.Append(message).Append(Reset);
            return text.ToString();
        }

        private static string LevelColor(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Warn: return WarnColor;
                case LogLevel.Error: return ErrorColor;
                case LogLevel.Trace:
                case LogLevel.Debug:
                    return Dim;
                case LogLevel.Info:
                default:
                    return InfoColor;
            }
        }

        /// <summary>Removes the ANSI SGR sequences emitted by <see cref="FormatLine"/>.</summary>
        internal static string StripAnsi(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var result = new System.Text.StringBuilder(text.Length);
            int index = 0;
            while (index < text.Length)
            {
                char current = text[index];
                if (current == '\x1b' && index + 1 < text.Length && text[index + 1] == '[')
                {
                    int end = index + 2;
                    while (end < text.Length)
                    {
                        char c = text[end];
                        if (c >= '0' && c <= '9' || c == ';')
                        {
                            end++;
                            continue;
                        }
                        break;
                    }
                    if (end < text.Length && text[end] == 'm')
                    {
                        index = end + 1;
                        continue;
                    }
                }

                result.Append(current);
                index++;
            }
            return result.ToString();
        }
    }
}
