using System;
using System.Drawing;
using System.Windows.Forms;
using GTABridge.Designer.Core;

namespace GTABridge.Designer
{
    /// <summary>
    /// Preferences dialog of the designer: build configuration, design grid, property order and
    /// window memory. It edits a copy of <see cref="DesignerSettings"/>, so Cancel leaves the
    /// running session exactly as it was.
    /// </summary>
    internal sealed class SettingsForm : Form
    {
        private DesignerSettings _settings;

        private ComboBox _configuration;
        private ComboBox _sort;
        private CheckBox _confirmSave;
        private CheckBox _previewHandlers;
        private CheckBox _showGrid;
        private CheckBox _snapToGrid;
        private NumericUpDown _gridSize;
        private CheckBox _snapLines;
        private CheckBox _smartTags;
        private CheckBox _rememberLayout;

        public SettingsForm(DesignerSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            _settings = settings.Clone();
            BuildLayout();
            LoadFromSettings();
        }

        /// <summary>The accepted preferences, or <c>null</c> when the dialog was cancelled.</summary>
        public DesignerSettings Result { get; private set; }

        private void BuildLayout()
        {
            SuspendLayout();

            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(246, 246, 246);
            ClientSize = new Size(468, 500);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Designer settings";

            BuildGroup();
            GridGroup();
            EditorGroup();
            WindowGroup();
            Buttons();

            ResumeLayout(false);
        }

        private void BuildGroup()
        {
            GroupBox group = Group("Build", 12, 12, 444, 64);

            Label label = new Label
            {
                Text = "Configuration:",
                Location = new Point(14, 27),
                AutoSize = true
            };
            group.Controls.Add(label);

            _configuration = new ComboBox
            {
                Location = new Point(132, 23),
                Size = new Size(120, 21),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _configuration.Items.Add("Debug");
            _configuration.Items.Add("Release");
            group.Controls.Add(_configuration);

            Label note = new Label
            {
                Text = "Used the next time a project is built.",
                Location = new Point(262, 27),
                AutoSize = true,
                ForeColor = Color.FromArgb(110, 110, 110)
            };
            group.Controls.Add(note);

            Controls.Add(group);
        }

        private void GridGroup()
        {
            GroupBox group = Group("Design grid", 12, 84, 444, 152);

            _showGrid = Check(group, "Show the grid", 14, 24);
            _snapToGrid = Check(group, "Snap controls to the grid", 14, 48);
            _snapLines = Check(group, "Show snap lines", 14, 72);
            _smartTags = Check(group, "Show smart tags", 14, 96);

            Label label = new Label
            {
                Text = "Grid size:",
                Location = new Point(250, 27),
                AutoSize = true
            };
            group.Controls.Add(label);

            _gridSize = new NumericUpDown
            {
                Location = new Point(324, 23),
                Size = new Size(60, 21),
                Minimum = 2,
                Maximum = 64,
                TextAlign = HorizontalAlignment.Right
            };
            group.Controls.Add(_gridSize);

            Label pixels = new Label
            {
                Text = "px",
                Location = new Point(390, 27),
                AutoSize = true,
                ForeColor = Color.FromArgb(110, 110, 110)
            };
            group.Controls.Add(pixels);

            Controls.Add(group);
        }

        private void EditorGroup()
        {
            GroupBox group = Group("Editor", 12, 244, 444, 124);

            Label label = new Label
            {
                Text = "Property order:",
                Location = new Point(14, 27),
                AutoSize = true
            };
            group.Controls.Add(label);

            _sort = new ComboBox
            {
                Location = new Point(128, 23),
                Size = new Size(150, 21),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _sort.Items.Add("Categorized");
            _sort.Items.Add("Alphabetical");
            group.Controls.Add(_sort);

            _confirmSave = Check(group, "Ask to save changes when the window is closed", 14, 54);
            _previewHandlers = Check(group, "Run the form handlers in the preview", 14, 78);

            Controls.Add(group);
        }

        private void WindowGroup()
        {
            GroupBox group = Group("Window", 12, 376, 444, 64);

            _rememberLayout = Check(group, "Remember size, position and panel widths", 14, 27);

            Controls.Add(group);
        }

        private void Buttons()
        {
            Button defaults = new Button
            {
                Text = "Restore defaults",
                Location = new Point(12, 456),
                Size = new Size(140, 30)
            };
            defaults.Click += Defaults_Click;
            Controls.Add(defaults);

            Button ok = new Button
            {
                Text = "OK",
                Location = new Point(272, 456),
                Size = new Size(88, 30)
            };
            ok.Click += Ok_Click;
            Controls.Add(ok);

            Button cancel = new Button
            {
                Text = "Cancel",
                Location = new Point(368, 456),
                Size = new Size(88, 30),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private static CheckBox Check(GroupBox group, string text, int x, int y)
        {
            CheckBox check = new CheckBox
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true
            };
            group.Controls.Add(check);
            return check;
        }

        private static GroupBox Group(string text, int x, int y, int width, int height)
        {
            return new GroupBox
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, height)
            };
        }

        private void LoadFromSettings()
        {
            _configuration.SelectedItem = string.Equals(_settings.Configuration, "Release",
                StringComparison.OrdinalIgnoreCase) ? "Release" : "Debug";
            if (_configuration.SelectedIndex < 0)
                _configuration.SelectedIndex = 0;

            _sort.SelectedIndex = _settings.PropertySort == DesignerPropertySort.Alphabetical ? 1 : 0;

            _confirmSave.Checked = _settings.ConfirmSaveOnClose;
            _previewHandlers.Checked = _settings.RunHandlersInPreview;
            _showGrid.Checked = _settings.ShowGrid;
            _snapToGrid.Checked = _settings.SnapToGrid;
            _gridSize.Value = Math.Max(_gridSize.Minimum, Math.Min(_gridSize.Maximum, _settings.GridSize));
            _snapLines.Checked = _settings.SnapLines;
            _smartTags.Checked = _settings.SmartTags;
            _rememberLayout.Checked = _settings.RememberWindowLayout;
        }

        private void ApplyToSettings()
        {
            _settings.Configuration = _configuration.SelectedItem as string ?? "Debug";
            _settings.PropertySort = _sort.SelectedIndex == 1
                ? DesignerPropertySort.Alphabetical
                : DesignerPropertySort.Categorized;
            _settings.ConfirmSaveOnClose = _confirmSave.Checked;
            _settings.RunHandlersInPreview = _previewHandlers.Checked;
            _settings.ShowGrid = _showGrid.Checked;
            _settings.SnapToGrid = _snapToGrid.Checked;
            _settings.GridSize = (int)_gridSize.Value;
            _settings.SnapLines = _snapLines.Checked;
            _settings.SmartTags = _smartTags.Checked;
            _settings.RememberWindowLayout = _rememberLayout.Checked;
            _settings.Normalize();
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            ApplyToSettings();
            Result = _settings;
            DialogResult = DialogResult.OK;
        }

        private void Defaults_Click(object sender, EventArgs e)
        {
            _settings.ResetToDefaults();
            LoadFromSettings();
        }
    }
}
