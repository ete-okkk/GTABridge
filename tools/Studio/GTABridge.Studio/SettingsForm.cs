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
        private TextBox _designerPath;
        private Button _browseDesigner;
        private CheckBox _console;
        private ComboBox _theme;
        private ComboBox _language;

        public SettingsForm(StudioSettings current)
        {
            _draft = Clone(current ?? new StudioSettings());
            BuildUi();
            ThemeManager.Apply(this, _draft.Theme);
        }

        private static StudioSettings Clone(StudioSettings source)
        {
            return new StudioSettings
            {
                DefaultGameFolder = source.DefaultGameFolder,
                Editor = source.Editor,
                EditorPath = source.EditorPath,
                DesignerPath = source.DesignerPath,
                ShowConsole = source.ShowConsole,
                Theme = source.Theme,
                Language = source.Language,
                LastKnownVersions = new System.Collections.Generic.List<string>(
                    source.LastKnownVersions ?? new System.Collections.Generic.List<string>())
            };
        }

        private void BuildUi()
        {
            Text = Strings.SettingsTitle;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(660, 460);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 10,
                Padding = new Padding(14, 14, 14, 6)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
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
                    Description = Strings.BrowseGameFolder,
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

            var designerCaption = new Label
            {
                Text = Strings.LabelDesignerPath,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _designerPath = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = _draft.DesignerPath,
                PlaceholderText = @"C:\...\GTABridge.Designer.exe",
                AccessibleName = Strings.LabelDesignerPath
            };
            _browseDesigner = new Button
            {
                Text = Strings.Browse,
                Width = 34,
                AccessibleName = Strings.BrowseDesignerAccessible
            };
            _browseDesigner.Click += (s, e) => BrowseDesigner();
            table.Controls.Add(designerCaption, 0, 1);
            table.Controls.Add(_designerPath, 1, 1);
            table.Controls.Add(_browseDesigner, 2, 1);

            var designerHint = new Label
            {
                Text = Strings.DesignerPathHint,
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 3, 3, 3),
                Padding = new Padding(3, 0, 3, 0)
            };
            table.Controls.Add(designerHint, 0, 2);
            table.SetColumnSpan(designerHint, 3);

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
            table.Controls.Add(editorCaption, 0, 3);
            table.Controls.Add(_editor, 1, 3);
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
                AccessibleName = Strings.BrowseEditorAccessible
            };
            _browseEditor.Click += (s, e) => BrowseEditor();
            _detectEditor = new Button
            {
                Text = Strings.Detect,
                Width = 74,
                AccessibleName = Strings.DetectEditorAccessible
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

            table.Controls.Add(pathCaption, 0, 4);
            table.Controls.Add(_editorPath, 1, 4);
            table.Controls.Add(buttons, 2, 4);

            var hint = new Label
            {
                Text = Strings.EditorPathHint,
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 3, 3, 3),
                Padding = new Padding(3, 0, 3, 0)
            };
            table.Controls.Add(hint, 0, 5);
            table.SetColumnSpan(hint, 3);

            _console = new CheckBox
            {
                Text = Strings.ShowConsole,
                Checked = _draft.ShowConsole,
                AutoSize = true,
                Margin = new Padding(3, 8, 3, 3)
            };
            table.Controls.Add(_console, 0, 6);
            table.SetColumnSpan(_console, 3);

            var themeCaption = new Label
            {
                Text = Strings.LabelTheme,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _theme = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = Strings.LabelTheme
            };
            _theme.Items.Add(new Choice<StudioTheme>(StudioTheme.Light, Strings.ThemeLight));
            _theme.Items.Add(new Choice<StudioTheme>(StudioTheme.Dark, Strings.ThemeDark));
            SelectChoice(_theme, _draft.Theme);
            _theme.SelectedIndexChanged += (s, e) =>
            {
                // Immediate preview: the theme is applied to this same dialog.
                ThemeManager.Apply(this, SelectedTheme());
            };
            table.Controls.Add(themeCaption, 0, 7);
            table.Controls.Add(_theme, 1, 7);
            table.SetColumnSpan(_theme, 2);

            var languageCaption = new Label
            {
                Text = Strings.LabelLanguage,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _language = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = Strings.LabelLanguage
            };
            _language.Items.Add(new Choice<StudioLanguage>(StudioLanguage.Spanish, Strings.LanguageSpanish));
            _language.Items.Add(new Choice<StudioLanguage>(StudioLanguage.English, Strings.LanguageEnglish));
            SelectChoice(_language, _draft.Language);
            table.Controls.Add(languageCaption, 0, 8);
            table.Controls.Add(_language, 1, 8);
            table.SetColumnSpan(_language, 2);

            var languageHint = new Label
            {
                Text = Strings.LanguageHint,
                AutoSize = true,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 4, 3, 0)
            };
            table.Controls.Add(languageHint, 0, 9);
            table.SetColumnSpan(languageHint, 3);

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
                if (!ValidateDesignerPath())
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

            // When switching to a specific editor the detected path is proposed (if there is one).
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
                Title = Strings.BrowseEditorTitle,
                Filter = Strings.BrowseEditorFilter,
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

        private void BrowseDesigner()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = Strings.BrowseDesignerTitle,
                Filter = Strings.BrowseDesignerFilter,
                CheckFileExists = true
            })
            {
                string current = CleanPath(_designerPath.Text);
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
                    _designerPath.Text = dialog.FileName;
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

                // VsCode/VS/Zed/Auto without a path: detected when opening.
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

        private bool ValidateDesignerPath()
        {
            string path = CleanPath(_designerPath.Text);
            if (path.Length == 0)
                return true;

            try
            {
                _designerPath.Text = DesignerLauncher.ResolveConfigured(path) ?? string.Empty;
                return true;
            }
            catch (StudioException ex)
            {
                MessageBox.Show(this, ex.Message, Strings.SettingsTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _designerPath.Focus();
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

        private StudioTheme SelectedTheme()
        {
            var choice = _theme.SelectedItem as Choice<StudioTheme>;
            return choice == null ? StudioTheme.Light : choice.Value;
        }

        private StudioLanguage SelectedLanguage()
        {
            var choice = _language.SelectedItem as Choice<StudioLanguage>;
            return choice == null ? StudioLanguage.Spanish : choice.Value;
        }

        private static void SelectChoice<T>(ComboBox combo, T value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var choice = combo.Items[i] as Choice<T>;
                if (choice != null && Equals(choice.Value, value))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }

            combo.SelectedIndex = 0;
        }

        public void ApplyTo(StudioSettings target)
        {
            target.DefaultGameFolder = _game.Text.Trim().Trim('"');
            target.Editor = SelectedEditor();
            target.EditorPath = CleanPath(_editorPath.Text);
            target.DesignerPath = CleanPath(_designerPath.Text);
            target.ShowConsole = _console.Checked;
            target.Theme = SelectedTheme();
            target.Language = SelectedLanguage();
        }

        private sealed class Choice<T>
        {
            public Choice(T value, string text)
            {
                Value = value;
                Text = text;
            }

            public T Value { get; }

            public string Text { get; }

            public override string ToString()
            {
                return Text;
            }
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
