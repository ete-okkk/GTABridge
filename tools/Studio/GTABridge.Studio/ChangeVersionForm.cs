using System;
using System.Drawing;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    /// <summary>Elige la version de GTABridge.VC para un proyecto existente (P1).</summary>
    internal sealed class ChangeVersionForm : Form
    {
        private readonly ProjectDetails _project;
        private readonly PackageVersionCatalog _catalog;
        private ComboBox _versions;
        private Label _note;
        private Label _status;
        private Button _reload;
        private bool _loading;

        public ChangeVersionForm(ProjectDetails project, PackageVersionCatalog catalog)
        {
            _project = project ?? throw new ArgumentNullException(nameof(project));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            BuildUi();
            ThemeManager.Apply(this, ThemeManager.Current);
        }

        /// <summary>Version elegida; null si se cancela.</summary>
        public string SelectedVersion { get; private set; }

        private void BuildUi()
        {
            Text = Strings.ChangeVersionTitle;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(620, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 6,
                Padding = new Padding(14, 14, 14, 6)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));

            var project = new Label
            {
                Text = _project.Name,
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Margin = new Padding(3, 0, 3, 8)
            };
            table.Controls.Add(project, 0, 0);
            table.SetColumnSpan(project, 3);

            string current = string.IsNullOrWhiteSpace(_project.PinnedVersion)
                ? Localization.M("(sin referencia a GTABridge.VC)", "(no GTABridge.VC reference)")
                : _project.PinnedVersion == "1.*"
                    ? Localization.M("1.* (flotante)", "1.* (floating)")
                    : _project.PinnedVersion;

            var currentLabel = new Label
            {
                Text = Strings.LabelCurrentVersion + ": " + current,
                AutoSize = true,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 0, 3, 10)
            };
            table.Controls.Add(currentLabel, 0, 1);
            table.SetColumnSpan(currentLabel, 3);

            var caption = new Label
            {
                Text = Strings.LabelNewVersion,
                AutoSize = true,
                Margin = new Padding(3, 7, 8, 3)
            };
            _versions = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDown,
                AccessibleName = Strings.LabelNewVersion
            };
            _versions.Items.Add(Strings.LatestVersion);
            _versions.Text = string.IsNullOrWhiteSpace(_project.PinnedVersion)
                ? Strings.LatestVersion
                : _project.PinnedVersion == "1.*"
                    ? Strings.LatestVersion
                    : _project.PinnedVersion;
            _versions.TextChanged += (s, e) => UpdateNote();

            _reload = new Button { Text = Strings.Reload, Width = 86 };
            _reload.Click += async (s, e) => await LoadVersionsAsync();

            table.Controls.Add(caption, 0, 2);
            table.Controls.Add(_versions, 1, 2);
            table.Controls.Add(_reload, 2, 2);

            var hint = new Label
            {
                Text = Strings.VersionHintChange,
                AutoSize = false,
                Dock = DockStyle.Fill,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 4, 3, 0)
            };
            table.Controls.Add(hint, 0, 3);
            table.SetColumnSpan(hint, 3);

            _note = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                ForeColor = Color.Firebrick,
                Margin = new Padding(3, 2, 3, 0)
            };
            table.Controls.Add(_note, 0, 4);
            table.SetColumnSpan(_note, 3);

            _status = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                ForeColor = Color.DimGray,
                Margin = new Padding(3, 2, 3, 0)
            };
            table.Controls.Add(_status, 0, 5);
            table.SetColumnSpan(_status, 3);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(10, 6, 10, 6) };
            var change = new Button { Text = Strings.Change, Dock = DockStyle.Right, Width = 110 };
            var cancel = new Button { Text = Strings.Cancel, Dock = DockStyle.Right, Width = 100 };
            cancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            change.Click += (s, e) => Confirm();
            bottom.Controls.Add(change);
            bottom.Controls.Add(cancel);

            Controls.Add(table);
            Controls.Add(bottom);
            AcceptButton = change;
            CancelButton = cancel;

            UpdateNote();
            Shown += async (s, e) => await LoadVersionsAsync();
        }

        private void Confirm()
        {
            string spec = NormalizeSpec(_versions.Text);
            if (!PackageVersions.IsValidSpec(spec))
            {
                MessageBox.Show(this, Strings.VersionInvalid, Strings.ChangeVersionTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _versions.Focus();
                return;
            }

            SelectedVersion = spec;
            DialogResult = DialogResult.OK;
            Close();
        }

        private async System.Threading.Tasks.Task LoadVersionsAsync()
        {
            if (_loading)
                return;

            _loading = true;
            _reload.Enabled = false;
            _status.Text = Strings.CheckingUpdates;

            try
            {
                VersionCatalogResult result = await _catalog.GetVersionsAsync();
                if (IsDisposed)
                    return;

                string current = _versions.Text;
                _versions.Items.Clear();
                _versions.Items.Add(Strings.LatestVersion);
                foreach (string version in result.Versions)
                    _versions.Items.Add(version);
                _versions.Text = current;

                _status.Text = !string.IsNullOrWhiteSpace(result.Warning)
                    ? result.Warning
                    : (result.FromCache ? Strings.CatalogCached : string.Empty);
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    _status.Text = Strings.VersionCatalogError + ex.Message;
            }
            finally
            {
                if (!IsDisposed)
                {
                    _loading = false;
                    _reload.Enabled = true;
                }
            }
        }

        private void UpdateNote()
        {
            string spec = NormalizeSpec(_versions.Text);
            _note.Text = PackageVersions.NoteFor(spec) ?? string.Empty;
        }

        private static string NormalizeSpec(string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Equals(Strings.LatestVersion, StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("Última", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("Ultima", StringComparison.OrdinalIgnoreCase))
            {
                return "1.*";
            }

            return value;
        }
    }
}
