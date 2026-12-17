using Terminal.Gui.Drawing;
using GTABridge.DevConsole.Core.Formatting;

namespace GTABridge.DevConsole
{
    /// <summary>Dark/light palette and Terminal.Gui schemes for the DevConsole.</summary>
    public sealed class ConsoleTheme
    {
        public string Name { get; private set; }
        public Color Background { get; private set; }
        public Color Panel { get; private set; }
        public Color Border { get; private set; }
        public Color Text { get; private set; }
        public Color Muted { get; private set; }
        public Color Accent { get; private set; }
        public Color Info { get; private set; }
        public Color Success { get; private set; }
        public Color Warn { get; private set; }
        public Color Error { get; private set; }
        public Color SelectionBg { get; private set; }
        public Color InputBg { get; private set; }

        public Scheme BaseScheme { get; private set; }
        public Scheme PanelScheme { get; private set; }
        public Scheme HeaderScheme { get; private set; }
        public Scheme FooterScheme { get; private set; }
        public Scheme ListScheme { get; private set; }
        public Scheme InputScheme { get; private set; }
        public Scheme SidebarScheme { get; private set; }

        public static ConsoleTheme Create(string name)
        {
            bool light = string.Equals(name, "light", System.StringComparison.OrdinalIgnoreCase);
            var t = new ConsoleTheme { Name = light ? "light" : "dark" };
            if (light)
            {
                t.Background = C(245, 247, 250);
                t.Panel = C(255, 255, 255);
                t.Border = C(160, 170, 185);
                t.Text = C(24, 30, 40);
                t.Muted = C(100, 112, 130);
                t.Accent = C(0, 110, 175);
                t.Info = C(0, 105, 160);
                t.Success = C(20, 125, 60);
                t.Warn = C(160, 105, 0);
                t.Error = C(180, 35, 45);
                t.SelectionBg = C(205, 226, 245);
                t.InputBg = C(255, 255, 255);
            }
            else
            {
                t.Background = C(14, 18, 26);
                t.Panel = C(20, 26, 36);
                t.Border = C(58, 72, 92);
                t.Text = C(216, 222, 233);
                t.Muted = C(122, 134, 154);
                t.Accent = C(92, 200, 255);
                t.Info = C(110, 190, 235);
                t.Success = C(124, 227, 139);
                t.Warn = C(242, 193, 78);
                t.Error = C(255, 107, 107);
                t.SelectionBg = C(38, 58, 84);
                t.InputBg = C(16, 22, 32);
            }

            t.BaseScheme = Make(t.Text, t.Background, t.Background, t.Accent);
            t.PanelScheme = Make(t.Text, t.Panel, t.SelectionBg, t.Text);
            t.HeaderScheme = Make(t.Accent, t.Background, t.Background, t.Accent);
            t.FooterScheme = Make(t.Muted, t.Background, t.SelectionBg, t.Text);
            t.ListScheme = Make(t.Text, t.Panel, t.SelectionBg, t.Text);
            t.InputScheme = Make(t.Text, t.InputBg, t.InputBg, t.Accent);
            t.SidebarScheme = Make(t.Muted, t.Background, t.SelectionBg, t.Accent);
            return t;
        }

        public Color ToneForeground(UiTone tone)
        {
            switch (tone)
            {
                case UiTone.Muted: return Muted;
                case UiTone.Accent: return Accent;
                case UiTone.Info: return Info;
                case UiTone.Success: return Success;
                case UiTone.Warn: return Warn;
                case UiTone.Error: return Error;
                default: return Text;
            }
        }

        public Color ToneBackground(UiTone tone)
        {
            return Panel;
        }

        private static Color C(int r, int g, int b)
        {
            return new Color(r, g, b, 255);
        }

        private static Scheme Make(Color fg, Color bg, Color focusBg, Color focusFg)
        {
            return new Scheme
            {
                Normal = new Attribute(fg, bg),
                HotNormal = new Attribute(focusFg, bg),
                Focus = new Attribute(focusFg, focusBg),
                HotFocus = new Attribute(bg, focusFg),
                Active = new Attribute(focusFg, focusBg),
                HotActive = new Attribute(focusFg, focusBg),
                Highlight = new Attribute(fg, focusBg),
                Editable = new Attribute(fg, bg),
                ReadOnly = new Attribute(fg, bg),
                Disabled = new Attribute(fg, bg),
                Code = new Attribute(fg, bg),
                CodeComment = new Attribute(fg, bg),
                CodeKeyword = new Attribute(fg, bg),
                CodeString = new Attribute(fg, bg),
                CodeNumber = new Attribute(fg, bg),
                CodeOperator = new Attribute(fg, bg),
                CodeType = new Attribute(fg, bg),
                CodePreprocessor = new Attribute(fg, bg),
                CodeIdentifier = new Attribute(fg, bg),
                CodeConstant = new Attribute(fg, bg),
                CodePunctuation = new Attribute(fg, bg),
                CodeFunctionName = new Attribute(fg, bg),
                CodeAttribute = new Attribute(fg, bg)
            };
        }
    }
}
