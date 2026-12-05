using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    internal sealed class SettingsForm : Form
    {
        private readonly StudioSettings _draft;
        private TextBox _game;
        private ComboBox _editor;
        private CheckBox _console;

        public SettingsForm(StudioSettings current)
        {
            _draft = Clone(current ?? new StudioSettings());
            BuildUi();
        }

        private static StudioSettings Clone(StudioSettings source)
        {
            return new StudioSettings
            {
                DefaultGameFolder = source.DefaultGameFolder,
                Editor = source.Editor,
                ShowConsole = source.ShowConsole,
                LastKnownVersions = new System.Collections.Generic.List<string>(
                    source.LastKnownVersions ?? new System.Collections.Generic.List<string>())
            };
        }

        private void BuildUi()
        {
            Text = Strings.SettingsTitle;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(620, 230);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                Padding = new Padding(14, 14, 14, 6)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            _game = new TextBox { Dock = DockStyle.Fill, Text = _draft.DefaultGameFolder };
            var gameCaption = new Label
            {
                Text = "Carpeta de GTA por defecto",
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            var browseButton = new Button { Text = Strings.Browse, Width = 34 };
            browseButton.Click += (s, e) =>
            {
                using (var dialog = new FolderBrowserDialog
                {
                    Description = "Carpeta que contiene gta-vc.exe",
                    SelectedPath = Directory.Exists(_game.Text) ? _game.Text : string.Empty
                })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                        _game.Text = dialog.SelectedPath;
                }
            };

            table.Controls.Add(gameCaption, 0, 0);
            table.Controls.Add(_game, 1, 0);
            table.Controls.Add(browseButton, 2, 0);

            var editorCaption = new Label
            {
                Text = "Editor",
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _editor = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _editor.Items.Add("Automático (VS Code, Visual Studio, Explorador)");
            _editor.Items.Add("Visual Studio Code");
            _editor.Items.Add("Visual Studio");
            _editor.Items.Add("Explorador de Windows");
            int editorIndex = (int)_draft.Editor;
            _editor.SelectedIndex = editorIndex >= 0 && editorIndex < _editor.Items.Count ? editorIndex : 0;
            table.Controls.Add(editorCaption, 0, 1);
            table.Controls.Add(_editor, 1, 1);
            table.SetColumnSpan(_editor, 2);

            _console = new CheckBox
            {
                Text = "Mostrar la consola del SDK al lanzar el juego (GTABRIDGE_CONSOLE=1)",
                Checked = _draft.ShowConsole,
                AutoSize = true,
                Margin = new Padding(3, 10, 3, 3)
            };
            table.Controls.Add(_console, 0, 2);
            table.SetColumnSpan(_console, 3);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(10, 6, 10, 6) };
            var save = new Button { Text = Strings.Save, Dock = DockStyle.Right, Width = 110 };
            var cancel = new Button { Text = Strings.Cancel, Dock = DockStyle.Right, Width = 100 };
            cancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            save.Click += (s, e) =>
            {
                DialogResult = DialogResult.OK;
                Close();
            };
            bottom.Controls.Add(save);
            bottom.Controls.Add(cancel);

            Controls.Add(table);
            Controls.Add(bottom);
            AcceptButton = save;
            CancelButton = cancel;
        }

        public void ApplyTo(StudioSettings target)
        {
            target.DefaultGameFolder = _game.Text.Trim().Trim('"');
            target.Editor = (EditorKind)Math.Max(0, Math.Min(3, _editor.SelectedIndex));
            target.ShowConsole = _console.Checked;
        }
    }
}
