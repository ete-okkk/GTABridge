using System.Collections.Generic;
using System.Collections.ObjectModel;
using Terminal.Gui.Drawing;
using Terminal.Gui.Views;
using GTABridge.DevConsole.Core.Formatting;

namespace GTABridge.DevConsole
{
    /// <summary>ListView wrapper with per-row tone colors and a simple line source.</summary>
    public sealed class UiListView
    {
        private readonly ConsoleTheme _theme;
        private readonly List<UiTone> _tones = new List<UiTone>();
        private ObservableCollection<string> _source = new ObservableCollection<string>();

        public ListView View { get; private set; }

        public int Count => _source.Count;

        public int SelectedIndex
        {
            get { return View.Value ?? -1; }
            set
            {
                if (value < 0) value = 0;
                if (_source.Count == 0)
                {
                    View.Value = null;
                    return;
                }
                if (value >= _source.Count) value = _source.Count - 1;
                View.Value = value;
                View.SetNeedsDraw();
            }
        }

        public UiListView(ConsoleTheme theme, Scheme scheme)
        {
            _theme = theme;
            View = new ListView
            {
                Width = Terminal.Gui.ViewBase.Dim.Fill(),
                Height = Terminal.Gui.ViewBase.Dim.Fill()
            };
            View.SetScheme(scheme);
            View.RowRender += OnRowRender;
            View.SetSource(_source);
        }

        private void OnRowRender(object sender, ListViewRowEventArgs args)
        {
            if (args.Row < 0 || args.Row >= _tones.Count)
                return;
            UiTone tone = _tones[args.Row];
            args.RowAttribute = new Attribute(_theme.ToneForeground(tone), _theme.ToneBackground(tone));
        }

        public void SetLines(IList<string> lines, IList<UiTone> tones = null)
        {
            _source = new ObservableCollection<string>();
            _tones.Clear();
            if (lines != null)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    _source.Add(lines[i] ?? string.Empty);
                    _tones.Add(tones != null && i < tones.Count ? tones[i] : UiTone.Default);
                }
            }
            View.SetSource(_source);
            View.SetNeedsDraw();
        }

        public void Append(string line, UiTone tone = UiTone.Default)
        {
            _source.Add(line ?? string.Empty);
            _tones.Add(tone);
            View.SetNeedsDraw();
        }

        public void Clear()
        {
            _source.Clear();
            _tones.Clear();
            View.SetNeedsDraw();
        }

        public string[] GetLines()
        {
            var result = new string[_source.Count];
            _source.CopyTo(result, 0);
            return result;
        }
    }
}
