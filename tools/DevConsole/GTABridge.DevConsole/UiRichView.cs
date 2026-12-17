using System;
using GTABridge.DevConsole.Core.Formatting;
using Terminal.Gui.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace GTABridge.DevConsole
{
    /// <summary>
    /// Scrollable view that draws a <see cref="RichDocument"/> rendered by Spectre.Console:
    /// per-span truecolor foreground/background and bold/dim/italic/underline/inverse flags
    /// mapped onto Terminal.Gui attributes.
    /// </summary>
    public sealed class UiRichView : View
    {
        private readonly ConsoleTheme _theme;
        private RichDocument _document = new RichDocument();
        private int _scroll;
        private bool _follow;

        public UiRichView(ConsoleTheme theme, Scheme scheme)
        {
            _theme = theme ?? throw new ArgumentNullException(nameof(theme));
            Width = Dim.Fill();
            Height = Dim.Fill();
            CanFocus = true;
            SetScheme(scheme ?? theme.PanelScheme);
        }

        public RichDocument Document => _document;

        public int ScrollOffset => _scroll;

        public bool Follow
        {
            get { return _follow; }
            set
            {
                _follow = value;
                if (_follow)
                {
                    ClampScroll();
                    SetNeedsDraw();
                }
            }
        }

        public void SetDocument(RichDocument document, bool follow = false)
        {
            _document = document ?? new RichDocument();
            if (follow)
                _follow = true;
            ClampScroll();
            SetNeedsDraw();
        }

        public void ScrollToEnd()
        {
            _follow = true;
            ClampScroll();
            SetNeedsDraw();
        }

        private int VisibleHeight
        {
            get { return Math.Max(1, Viewport.Height); }
        }

        private void ClampScroll()
        {
            int max = Math.Max(0, _document.Lines.Count - VisibleHeight);
            if (_follow)
                _scroll = max;
            if (_scroll < 0)
                _scroll = 0;
            if (_scroll > max)
                _scroll = max;
        }

        private void ScrollBy(int delta)
        {
            int max = Math.Max(0, _document.Lines.Count - VisibleHeight);
            int next = Math.Max(0, Math.Min(max, _scroll + delta));
            if (next != _scroll || _follow)
            {
                _scroll = next;
                _follow = next >= max;
                SetNeedsDraw();
            }
        }

        protected override bool OnKeyDown(Key key)
        {
            if (key == null)
                return false;
            int page = Math.Max(1, VisibleHeight - 1);
            switch (key.KeyCode)
            {
                case KeyCode.CursorUp:
                    key.Handled = true;
                    ScrollBy(-1);
                    return true;
                case KeyCode.CursorDown:
                    key.Handled = true;
                    ScrollBy(1);
                    return true;
                case KeyCode.PageUp:
                    key.Handled = true;
                    ScrollBy(-page);
                    return true;
                case KeyCode.PageDown:
                    key.Handled = true;
                    ScrollBy(page);
                    return true;
                case KeyCode.Home:
                    key.Handled = true;
                    _follow = false;
                    _scroll = 0;
                    SetNeedsDraw();
                    return true;
                case KeyCode.End:
                    key.Handled = true;
                    ScrollToEnd();
                    return true;
            }
            return base.OnKeyDown(key);
        }

        protected override bool OnMouseEvent(Mouse mouse)
        {
            if (mouse == null)
                return false;
            if ((mouse.Flags & MouseFlags.WheeledUp) != 0)
            {
                mouse.Handled = true;
                ScrollBy(-3);
                return true;
            }
            if ((mouse.Flags & MouseFlags.WheeledDown) != 0)
            {
                mouse.Handled = true;
                ScrollBy(3);
                return true;
            }
            return base.OnMouseEvent(mouse);
        }

        protected override bool OnDrawingContent(DrawContext context)
        {
            int width = Math.Max(1, Viewport.Width);
            int height = Math.Max(1, Viewport.Height);
            ClampScroll();

            Attribute background = new Attribute(_theme.Text, _theme.Panel);
            for (int row = 0; row < height; row++)
            {
                SetAttribute(background);
                Move(0, row);
                AddStr(new string(' ', width));
            }

            for (int row = 0; row < height; row++)
            {
                int lineIndex = _scroll + row;
                if (lineIndex < 0 || lineIndex >= _document.Lines.Count)
                    continue;
                RichLine line = _document.Lines[lineIndex];
                int col = 0;
                foreach (RichSpan span in line.Spans)
                {
                    if (col >= width)
                        break;
                    string text = span.Text ?? string.Empty;
                    if (text.Length == 0)
                        continue;
                    int available = width - col;
                    string clipped = text.Length <= available ? text : text.Substring(0, available);
                    SetAttribute(MapStyle(span.Style));
                    Move(col, row);
                    AddStr(clipped);
                    col += clipped.Length;
                }
            }
            return true;
        }

        private Attribute MapStyle(RichStyle style)
        {
            Color foreground = style.Foreground.HasValue
                ? ToColor(style.Foreground.Value)
                : _theme.Text;
            Color background = style.Background.HasValue
                ? ToColor(style.Background.Value)
                : _theme.Panel;

            if (style.Dim && !style.Foreground.HasValue && !style.Inverse)
                foreground = _theme.Muted;

            if (style.Inverse)
            {
                Color swap = foreground;
                foreground = background;
                background = swap;
            }

            TextStyle textStyle = TextStyle.None;
            if (style.Bold)
                textStyle |= TextStyle.Bold;
            if (style.Dim)
                textStyle |= TextStyle.Faint;
            if (style.Italic)
                textStyle |= TextStyle.Italic;
            if (style.Underline)
                textStyle |= TextStyle.Underline;
            return new Attribute(foreground, background, textStyle);
        }

        private static Color ToColor(RichColor color)
        {
            return new Color(color.R, color.G, color.B, 255);
        }
    }
}
