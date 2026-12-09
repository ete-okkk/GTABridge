using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    /// <summary>
    /// Asks which form to design when the project has more than one <c>*.Designer.cs</c>.
    /// With a single form the main window opens it without asking.
    /// </summary>
    internal sealed class DesignerFormPicker : Form
    {
        private readonly string _projectDirectory;
        private readonly ListBox _list;

        public DesignerFormPicker(
            IReadOnlyList<string> forms, string projectDirectory, StudioTheme theme = StudioTheme.Light)
        {
            _projectDirectory = projectDirectory ?? string.Empty;

            Text = Strings.DesignerFormTitle;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 360);
            MinimumSize = new Size(420, 260);
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);

            var prompt = new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(10, 10, 10, 0),
                Text = Strings.DesignerFormPrompt
            };

            _list = new ListBox
            {
                Dock = DockStyle.Fill,
                IntegralHeight = false,
                BorderStyle = BorderStyle.FixedSingle
            };

            if (forms != null)
            {
                foreach (string form in forms)
                    _list.Items.Add(new FormChoice(form, Relative(form)));
            }

            _list.DoubleClick += (s, e) => Accept();

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10, 8, 10, 8) };
            var open = new Button { Text = Strings.Open, Dock = DockStyle.Right, Width = 110 };
            var cancel = new Button { Text = Strings.Cancel, Dock = DockStyle.Right, Width = 100 };
            open.Click += (s, e) => Accept();
            cancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            bottom.Controls.Add(open);
            bottom.Controls.Add(cancel);

            Controls.Add(_list);
            Controls.Add(prompt);
            Controls.Add(bottom);
            AcceptButton = open;
            CancelButton = cancel;

            if (_list.Items.Count > 0)
                _list.SelectedIndex = 0;

            ThemeManager.Apply(this, theme);
        }

        /// <summary>Full path of the chosen designer file, or <c>null</c> if the dialog was cancelled.</summary>
        public string SelectedForm { get; private set; }

        private void Accept()
        {
            var choice = _list.SelectedItem as FormChoice;
            if (choice == null)
                return;

            SelectedForm = choice.Path;
            DialogResult = DialogResult.OK;
            Close();
        }

        private string Relative(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(_projectDirectory))
                {
                    string root = _projectDirectory.TrimEnd(
                        Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        return path.Substring(root.Length);
                }
            }
            catch (ArgumentException)
            {
            }

            return path;
        }

        private sealed class FormChoice
        {
            public FormChoice(string path, string display)
            {
                Path = path;
                Display = display;
            }

            public string Path { get; }

            public string Display { get; }

            public override string ToString()
            {
                return Display;
            }
        }
    }
}
