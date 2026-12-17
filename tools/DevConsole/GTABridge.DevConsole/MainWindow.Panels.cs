using System;
using System.Collections.Generic;
using System.Linq;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace GTABridge.DevConsole
{
    public sealed partial class MainWindow
    {
        private View _panelsView;
        private UiListView _panelsList;
        private UiListView _panelsDetailList;
        private string[] _panelIds = Array.Empty<string>();
        private string _selectedPanelId;

        private void BuildPanels()
        {
            _panelsView = NewSectionView(_theme);

            var title = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.Absolute(0),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = " PANELES DE PLUGINS"
            };
            title.SetScheme(_theme.HeaderScheme);
            _panelsView.Add(title);

            _panelsList = new UiListView(_theme, _theme.ListScheme);
            _panelsList.View.X = 0;
            _panelsList.View.Y = 1;
            _panelsList.View.Width = Dim.Fill();
            _panelsList.View.Height = Dim.Fill(Dim.Absolute(12));
            _panelsList.View.ValueChanged += delegate(object sender, ValueChangedEventArgs<int?> args)
            {
                if (!args.NewValue.HasValue)
                    return;
                int index = args.NewValue.Value;
                if (index >= 0 && index < _panelIds.Length)
                {
                    _selectedPanelId = _panelIds[index];
                    RefreshPanelDetail();
                }
            };
            _panelsView.Add(_panelsList.View);

            var detailLabel = new Label
            {
                X = Pos.Absolute(0),
                Y = Pos.AnchorEnd(11),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
                Text = "CONTENIDO DEL PANEL"
            };
            detailLabel.SetScheme(_theme.HeaderScheme);
            _panelsView.Add(detailLabel);

            _panelsDetailList = new UiListView(_theme, _theme.PanelScheme);
            _panelsDetailList.View.X = 0;
            _panelsDetailList.View.Y = Pos.AnchorEnd(10);
            _panelsDetailList.View.Width = Dim.Fill();
            _panelsDetailList.View.Height = Dim.Absolute(9);
            _panelsDetailList.View.CanFocus = false;
            _panelsView.Add(_panelsDetailList.View);
        }

        private void RefreshPanels()
        {
            StateMessage state = _model.State;
            PanelInfo[] panels = state != null && state.Panels != null
                ? state.Panels.Where(p => p != null).OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase).ToArray()
                : Array.Empty<PanelInfo>();
            _panelIds = panels.Select(p => p.Id).ToArray();

            var lines = new List<string>();
            var tones = new List<UiTone>();
            if (panels.Length == 0)
            {
                lines.Add("(sin paneles aportados por plugins)");
                tones.Add(UiTone.Muted);
                lines.Add("  Los plugins pueden registrar paneles de solo lectura con");
                tones.Add(UiTone.Muted);
                lines.Add("  DevConsole.RegisterPanel(scope, name, title, () => \"linea 1\\nlinea 2\").");
                tones.Add(UiTone.Muted);
            }
            else
            {
                foreach (PanelInfo panel in panels)
                {
                    int lineCount = panel.Lines != null ? panel.Lines.Length : 0;
                    lines.Add(panel.Id.PadRight(28) + "  " + panel.Title +
                        "  (" + lineCount + (lineCount == 1 ? " linea)" : " lineas)"));
                    tones.Add(UiTone.Default);
                }
            }

            int desired = 0;
            if (!string.IsNullOrEmpty(_selectedPanelId))
            {
                int found = Array.FindIndex(_panelIds, id =>
                    string.Equals(id, _selectedPanelId, StringComparison.OrdinalIgnoreCase));
                if (found >= 0)
                    desired = found;
            }
            if (desired >= _panelIds.Length)
                desired = 0;

            _panelsList.SetLines(lines, tones);
            if (_panelIds.Length > 0)
            {
                _panelsList.SelectedIndex = desired;
                _selectedPanelId = _panelIds[desired];
            }
            else
            {
                _selectedPanelId = null;
            }
            _panelsList.View.Title = panels.Length == 0
                ? " paneles 0 "
                : " paneles " + panels.Length + " ";
            RefreshPanelDetail();
        }

        private void RefreshPanelDetail()
        {
            var lines = new List<string>();
            var tones = new List<UiTone>();
            if (string.IsNullOrEmpty(_selectedPanelId))
            {
                lines.Add("(ningun panel seleccionado)");
                tones.Add(UiTone.Muted);
                _panelsDetailList.SetLines(lines, tones);
                return;
            }

            StateMessage state = _model.State;
            PanelInfo panel = null;
            if (state != null && state.Panels != null)
                panel = state.Panels.FirstOrDefault(p => p != null &&
                    string.Equals(p.Id, _selectedPanelId, StringComparison.OrdinalIgnoreCase));

            if (panel == null)
            {
                lines.Add("(el panel ya no esta en el estado)");
                tones.Add(UiTone.Muted);
                _panelsDetailList.SetLines(lines, tones);
                return;
            }

            string[] content = panel.Lines ?? Array.Empty<string>();
            lines.Add("Panel " + panel.Id + "  ·  " + panel.Title + "  ·  " +
                content.Length + (content.Length == 1 ? " linea" : " lineas"));
            tones.Add(UiTone.Accent);
            if (content.Length == 0)
            {
                lines.Add("(sin contenido)");
                tones.Add(UiTone.Muted);
            }
            else
            {
                foreach (string line in content)
                {
                    string text = line ?? string.Empty;
                    lines.Add("  " + text);
                    if (text.StartsWith("panel error:", StringComparison.OrdinalIgnoreCase))
                        tones.Add(UiTone.Error);
                    else if (text.StartsWith("... (", StringComparison.Ordinal))
                        tones.Add(UiTone.Muted);
                    else
                        tones.Add(UiTone.Default);
                }
            }
            _panelsDetailList.SetLines(lines, tones);
        }
    }
}
