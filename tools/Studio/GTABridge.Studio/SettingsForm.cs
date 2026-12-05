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
        private TextBox _editorPath;
        private Button _browseEditor;
        private Button _detectEditor;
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
                EditorPath = source.EditorPath,
                ShowConsole = source.ShowConsole,
                LastKnownVersions = new System.Collections.Generic.List<string>(
                    source.LastKnownVersions ?? new System.Collections.Generic.List<string>())
            };
        }

        private void BuildUi()
        {
            Text = Strings.SettingsTitle;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(660, 260);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 5,
                Padding = new Padding(14, 14, 14, 6)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _game = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = _draft.DefaultGameFolder,
                AccessibleName = Strings.LabelDefaultGame
            };
            var gameCaption = new Label
            {
                Text = Strings.LabelDefaultGame,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            var browseGame = new Button { Text = Strings.Browse, Width = 34 };
            browseGame.Click += (s, e) =>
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
            table.Controls.Add(browseGame, 2, 0);

            var editorCaption = new Label
            {
                Text = Strings.LabelEditor,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _editor = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = Strings.LabelEditor
            };
            _editor.Items.Add(new EditorChoice(EditorKind.Auto, Strings.EditorAuto));
            _editor.Items.Add(new EditorChoice(EditorKind.VsCode, Strings.EditorVsCode));
            _editor.Items.Add(new EditorChoice(EditorKind.VisualStudio, Strings.EditorVisualStudio));
            _editor.Items.Add(new EditorChoice(EditorKind.Zed, Strings.EditorZed));
            _editor.Items.Add(new EditorChoice(EditorKind.Custom, Strings.EditorCustom));
            _editor.Items.Add(new EditorChoice(EditorKind.Explorer, Strings.EditorExplorer));
            SelectEditor(_draft.Editor);
            _editor.SelectedIndexChanged += (s, e) => OnEditorChanged();
            table.Controls.Add(editorCaption, 0, 1);
            table.Controls.Add(_editor, 1, 1);
            table.SetColumnSpan(_editor, 2);

            var pathCaption = new Label
            {
                Text = Strings.LabelEditorPath,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _editorPath = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = _draft.EditorPath,
                PlaceholderText = @"C:\...\Code.exe / devenv.exe / zed.exe",
                AccessibleName = Strings.LabelEditorPath
            };

            _browseEditor = new Button
            {
                Text = Strings.Browse,
                Width = 34,
                AccessibleName = "Examinar el ejecutable del editor"
            };
            _browseEditor.Click += (s, e) => BrowseEditor();
            _detectEditor = new Button
            {
                Text = Strings.Detect,
                Width = 74,
                AccessibleName = "Detectar el ejecutable del editor"
            };
            _detectEditor.Click += (s, e) => DetectEditorPath();

            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0)
            };
            buttons.Controls.Add(_browseEditor);
            buttons.Controls.Add(_detectEditor);

            table.Controls.Add(pathCaption, 0, 2);
            table.Controls.Add(_editorPath, 1, 2);
            table.Controls.Add(buttons, 2, 2);

            var hint = new Label
            {
                Text = Strings.EditorPathHint,
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 3, 3, 3),
                Padding = new Padding(3, 0, 3, 0)
            };
            table.Controls.Add(hint, 0, 3);
            table.SetColumnSpan(hint, 3);

            _console = new CheckBox
            {
                Text = "Mostrar la consola del SDK al lanzar el juego (GTABRIDGE_CONSOLE=1)",
                Checked = _draft.ShowConsole,
                AutoSize = true,
                Margin = new Padding(3, 8, 3, 3)
            };
            table.Controls.Add(_console, 0, 4);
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
                if (!ValidateEditorPath())
                    return;

                DialogResult = DialogResult.OK;
                Close();
            };
            bottom.Controls.Add(save);
            bottom.Controls.Add(cancel);

            Controls.Add(table);
            Controls.Add(bottom);
            AcceptButton = save;
            CancelButton = cancel;

            OnEditorChanged();
        }

        private void OnEditorChanged()
        {
            EditorKind kind = SelectedEditor();
            bool usesExecutable = kind != EditorKind.Explorer;

            _editorPath.Enabled = usesExecutable;
            _browseEditor.Enabled = usesExecutable;
            _detectEditor.Enabled = usesExecutable && kind != EditorKind.Custom;

            // Al cambiar a un editor concreto se propone la ruta detectada (si la hay).
            if (usesExecutable && kind != EditorKind.Auto && kind != EditorKind.Custom
                && string.IsNullOrWhiteSpace(_editorPath.Text))
            {
                string detected = SafeDetect(kind);
                if (!string.IsNullOrEmpty(detected))
                    _editorPath.Text = detected;
            }
        }

        private void DetectEditorPath()
        {
            EditorKind kind = SelectedEditor();
            if (kind == EditorKind.Auto)
                kind = EditorKind.VsCode;

            string detected = SafeDetect(kind);
            if (string.IsNullOrEmpty(detected))
            {
                MessageBox.Show(this, Strings.EditorNotDetected, Strings.SettingsTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _editorPath.Text = detected;
        }

        private static string SafeDetect(EditorKind kind)
        {
            try
            {
                return EditorLauncher.DetectEditor(kind);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void BrowseEditor()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "Elegir el ejecutable del editor",
                Filter = "Ejecutables (*.exe;*.cmd;*.bat)|*.exe;*.cmd;*.bat|Todos los archivos (*.*)|*.*",
                CheckFileExists = true
            })
            {
                string current = CleanPath(_editorPath.Text);
                if (File.Exists(current))
                    dialog.FileName = current;

                try
                {
                    string directory = Path.GetDirectoryName(current);
                    if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                        dialog.InitialDirectory = directory;
                }
                catch (ArgumentException)
                {
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                    _editorPath.Text = dialog.FileName;
            }
        }

        private bool ValidateEditorPath()
        {
            EditorKind kind = SelectedEditor();
            if (kind == EditorKind.Explorer)
                return true;

            string path = CleanPath(_editorPath.Text);
            if (path.Length == 0)
            {
                if (kind == EditorKind.Custom)
                {
                    MessageBox.Show(this, Strings.EditorPathRequired, Strings.SettingsTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _editorPath.Focus();
                    return false;
                }

                // VsCode/VS/Zed/Auto sin ruta: se detecta al abrir.
                return true;
            }

            try
            {
                _editorPath.Text = EditorLauncher.ResolveConfiguredEditor(path) ?? string.Empty;
                return true;
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.SettingsTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _editorPath.Focus();
                return false;
            }
        }

        private static string CleanPath(string value)
        {
            return (value ?? string.Empty).Trim().Trim('"');
        }

        private void SelectEditor(EditorKind kind)
        {
            for (int i = 0; i < _editor.Items.Count; i++)
            {
                var choice = _editor.Items[i] as EditorChoice;
                if (choice != null && choice.Kind == kind)
                {
                    _editor.SelectedIndex = i;
                    return;
                }
            }

            _editor.SelectedIndex = 0;
        }

        private EditorKind SelectedEditor()
        {
            var choice = _editor.SelectedItem as EditorChoice;
            return choice == null ? EditorKind.Auto : choice.Kind;
        }

        public void ApplyTo(StudioSettings target)
        {
            target.DefaultGameFolder = _game.Text.Trim().Trim('"');
            target.Editor = SelectedEditor();
            target.EditorPath = CleanPath(_editorPath.Text);
            target.ShowConsole = _console.Checked;
        }

        private sealed class EditorChoice
        {
            public EditorChoice(EditorKind kind, string text)
            {
                Kind = kind;
                Text = text;
            }

            public EditorKind Kind { get; }

            public string Text { get; }

            public override string ToString()
            {
                return Text;
            }
        }
    }
}
