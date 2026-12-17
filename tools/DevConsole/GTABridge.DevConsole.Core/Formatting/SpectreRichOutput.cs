using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Spectre.Console;

namespace GTABridge.DevConsole.Core.Formatting
{
    /// <summary>RGB color used by rich terminal output captured from Spectre.Console.</summary>
    public readonly struct RichColor : IEquatable<RichColor>
    {
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }

        public RichColor(byte r, byte g, byte b)
        {
            R = r;
            G = g;
            B = b;
        }

        public string ToHex()
        {
            return "#" + R.ToString("x2", CultureInfo.InvariantCulture) +
                G.ToString("x2", CultureInfo.InvariantCulture) +
                B.ToString("x2", CultureInfo.InvariantCulture);
        }

        public bool Equals(RichColor other)
        {
            return R == other.R && G == other.G && B == other.B;
        }

        public override bool Equals(object obj)
        {
            return obj is RichColor && Equals((RichColor)obj);
        }

        public override int GetHashCode()
        {
            return (R << 16) | (G << 8) | B;
        }

        public override string ToString()
        {
            return ToHex();
        }
    }

    /// <summary>Text attributes decoded from ANSI SGR sequences.</summary>
    public struct RichStyle
    {
        public RichColor? Foreground;
        public RichColor? Background;
        public bool Bold;
        public bool Dim;
        public bool Italic;
        public bool Underline;
        public bool Inverse;

        public bool IsDefault =>
            !Foreground.HasValue && !Background.HasValue &&
            !Bold && !Dim && !Italic && !Underline && !Inverse;
    }

    public sealed class RichSpan
    {
        public string Text { get; set; } = string.Empty;
        public RichStyle Style { get; set; }
    }

    public sealed class RichLine
    {
        public List<RichSpan> Spans { get; } = new List<RichSpan>();

        public string PlainText
        {
            get
            {
                if (Spans.Count == 0)
                    return string.Empty;
                if (Spans.Count == 1)
                    return Spans[0].Text;
                var sb = new StringBuilder();
                foreach (RichSpan span in Spans)
                    sb.Append(span.Text);
                return sb.ToString();
            }
        }
    }

    /// <summary>A styled text document independent of the UI toolkit.</summary>
    public sealed class RichDocument
    {
        public List<RichLine> Lines { get; } = new List<RichLine>();

        public string ToPlainText()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Lines.Count; i++)
            {
                if (i > 0)
                    sb.Append('\n');
                sb.Append(Lines[i].PlainText);
            }
            return sb.ToString();
        }
    }

    /// <summary>Parses ANSI/VT text (SGR colors/styles) into a <see cref="RichDocument"/>.</summary>
    public static class AnsiDocumentParser
    {
        private static readonly RichColor[] Palette =
        {
            new RichColor(0, 0, 0), new RichColor(128, 0, 0), new RichColor(0, 128, 0), new RichColor(128, 128, 0),
            new RichColor(0, 0, 128), new RichColor(128, 0, 128), new RichColor(0, 128, 128), new RichColor(192, 192, 192),
            new RichColor(128, 128, 128), new RichColor(255, 0, 0), new RichColor(0, 255, 0), new RichColor(255, 255, 0),
            new RichColor(0, 0, 255), new RichColor(255, 0, 255), new RichColor(0, 255, 255), new RichColor(255, 255, 255)
        };

        public static RichDocument Parse(string text)
        {
            text = text ?? string.Empty;
            var document = new RichDocument();
            var line = new RichLine();
            var current = new StringBuilder();
            var style = new RichStyle();

            Action flush = () =>
            {
                if (current.Length == 0)
                    return;
                line.Spans.Add(new RichSpan { Text = current.ToString(), Style = style });
                current.Clear();
            };
            Action endLine = () =>
            {
                flush();
                document.Lines.Add(line);
                line = new RichLine();
            };

            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '\x1b')
                {
                    if (i + 1 < text.Length && text[i + 1] == '[')
                    {
                        int j = i + 2;
                        while (j < text.Length && (text[j] < 0x40 || text[j] > 0x7E))
                            j++;
                        if (j >= text.Length)
                            break;
                        char final = text[j];
                        if (final == 'm')
                        {
                            flush();
                            ApplySgr(text.Substring(i + 2, j - (i + 2)), ref style);
                        }
                        i = j + 1;
                        continue;
                    }
                    if (i + 1 < text.Length && text[i + 1] == ']')
                    {
                        // OSC (window title, hyperlink): skip until BEL or ST.
                        int j = i + 2;
                        while (j < text.Length && text[j] != '\a')
                        {
                            if (text[j] == '\x1b' && j + 1 < text.Length && text[j + 1] == '\\')
                            {
                                j++;
                                break;
                            }
                            j++;
                        }
                        i = Math.Min(text.Length, j + 1);
                        continue;
                    }
                    i += Math.Min(2, text.Length - i);
                    continue;
                }
                if (c == '\r')
                {
                    i++;
                    continue;
                }
                if (c == '\n')
                {
                    endLine();
                    i++;
                    continue;
                }
                current.Append(c);
                i++;
            }

            if (current.Length > 0 || line.Spans.Count > 0)
            {
                flush();
                document.Lines.Add(line);
            }
            else if (document.Lines.Count == 0 && text.Length > 0 && text[text.Length - 1] != '\n')
            {
                document.Lines.Add(line);
            }
            return document;
        }

        private static void ApplySgr(string body, ref RichStyle style)
        {
            string[] parts = body.Length == 0 ? new[] { "0" } : body.Split(';');
            int index = 0;
            while (index < parts.Length)
            {
                int code;
                if (!int.TryParse(parts[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out code))
                    code = 0;
                index++;
                if (code == 0)
                {
                    style = new RichStyle();
                }
                else if (code == 1)
                {
                    style.Bold = true;
                }
                else if (code == 2)
                {
                    style.Dim = true;
                }
                else if (code == 3)
                {
                    style.Italic = true;
                }
                else if (code == 4)
                {
                    style.Underline = true;
                }
                else if (code == 7)
                {
                    style.Inverse = true;
                }
                else if (code == 22)
                {
                    style.Bold = false;
                    style.Dim = false;
                }
                else if (code == 23)
                {
                    style.Italic = false;
                }
                else if (code == 24)
                {
                    style.Underline = false;
                }
                else if (code == 27)
                {
                    style.Inverse = false;
                }
                else if (code == 39)
                {
                    style.Foreground = null;
                }
                else if (code == 49)
                {
                    style.Background = null;
                }
                else if (code >= 30 && code <= 37)
                {
                    style.Foreground = Palette[code - 30];
                }
                else if (code >= 90 && code <= 97)
                {
                    style.Foreground = Palette[code - 90 + 8];
                }
                else if (code >= 40 && code <= 47)
                {
                    style.Background = Palette[code - 40];
                }
                else if (code >= 100 && code <= 107)
                {
                    style.Background = Palette[code - 100 + 8];
                }
                else if (code == 38 || code == 48)
                {
                    RichColor? color = ParseExtendedColor(parts, ref index);
                    if (color.HasValue)
                    {
                        if (code == 38)
                            style.Foreground = color;
                        else
                            style.Background = color;
                    }
                }
            }
        }

        private static RichColor? ParseExtendedColor(string[] parts, ref int index)
        {
            if (index >= parts.Length)
                return null;
            int mode;
            if (!int.TryParse(parts[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out mode))
                return null;
            index++;
            if (mode == 5)
            {
                if (index >= parts.Length)
                    return null;
                int paletteIndex;
                if (!int.TryParse(parts[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out paletteIndex))
                    return null;
                index++;
                return ColorFrom256(paletteIndex);
            }
            if (mode == 2)
            {
                if (index + 2 >= parts.Length)
                    return null;
                int r, g, b;
                if (!int.TryParse(parts[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out r) ||
                    !int.TryParse(parts[index + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out g) ||
                    !int.TryParse(parts[index + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out b))
                    return null;
                index += 3;
                return new RichColor(Clamp(r), Clamp(g), Clamp(b));
            }
            return null;
        }

        private static RichColor ColorFrom256(int index)
        {
            if (index < 0)
                index = 0;
            if (index < 16)
                return Palette[index];
            if (index < 232)
            {
                int cube = index - 16;
                int[] levels = { 0, 95, 135, 175, 215, 255 };
                return new RichColor(
                    (byte)levels[(cube / 36) % 6],
                    (byte)levels[(cube / 6) % 6],
                    (byte)levels[cube % 6]);
            }
            if (index < 256)
            {
                byte grey = (byte)Math.Min(255, 8 + (index - 232) * 10);
                return new RichColor(grey, grey, grey);
            }
            return new RichColor(255, 255, 255);
        }

        private static byte Clamp(int value)
        {
            if (value < 0) return 0;
            if (value > 255) return 255;
            return (byte)value;
        }
    }

    /// <summary>
    /// Renders Spectre.Console renderables off-screen (captured as ANSI) so the
    /// Terminal.Gui viewer can draw rich tables, panels and styled spans without sharing
    /// the console with Terminal.Gui.
    /// </summary>
    public static class SpectreRichRenderer
    {
        public static string Capture(int width, Action<IAnsiConsole> build, bool ansi = true)
        {
            if (build == null)
                return string.Empty;
            var writer = new System.IO.StringWriter(CultureInfo.InvariantCulture);
            var console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = ansi ? AnsiSupport.Yes : AnsiSupport.No,
                ColorSystem = ColorSystemSupport.TrueColor,
                Interactive = InteractionSupport.No,
                Out = new AnsiConsoleOutput(writer)
            });
            console.Profile.Width = Math.Max(1, width);
            console.Profile.Height = 1000;
            build(console);
            return writer.ToString();
        }

        public static RichDocument Render(int width, Action<IAnsiConsole> build, bool ansi = true)
        {
            return AnsiDocumentParser.Parse(Capture(width, build, ansi));
        }
    }
}
