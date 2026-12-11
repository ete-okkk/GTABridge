using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GTABridge.Designer.Core;

namespace GTABridge.Designer
{
    /// <summary>
    /// Creates a new form: asks for the project, the folder and the class name, and shows where the
    /// two files will land. The files themselves are written by <see cref="DesignerFormScaffold"/>,
    /// so the dialog, the command line and the tests share the same template.
    /// </summary>
    internal sealed class NewFormForm : Form
    {
        private readonly TextBox _project;
        private readonly TextBox _folder;
        private readonly TextBox _name;
        private readonly Label _summary;

        /// <param name="projectPath">Project already open in the designer, or <c>null</c>.</param>
        public NewFormForm(string projectPath)
        {
            BuildLayout(out _project, out _folder, out _name, out _summary);
            Prefill(projectPath);
        }

        /// <summary>Project chosen by the user, or <c>null</c> when the dialog was cancelled.</summary>
        public string ProjectPath { get; private set; }

        /// <summary>Folder for the two files, or <c>null</c> when the dialog was cancelled.</summary>
        public string Directory { get; private set; }

        /// <summary>Class name of the form, or <c>null</c> when the dialog was cancelled.</summary>
        public string FormName { get; private set; }

        private void Prefill(string projectPath)
        {
            if (!string.IsNullOrEmpty(projectPath) && File.Exists(projectPath))
            {
                _project.Text = projectPath;
                _folder.Text = Path.GetDirectoryName(projectPath);
            }

            _name.Text = "MainForm";
            UpdateSummary();
        }

        private void BuildLayout(out TextBox project, out TextBox folder, out TextBox name, out Label summary)
        {
            SuspendLayout();

            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(246, 246, 246);
            ClientSize = new Size(560, 272);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "New form";

            Controls.Add(Caption("Project:", 16, 22));
            project = Field(90, 18, 376);
            project.TextChanged += delegate { UpdateSummary(); };
            Controls.Add(project);
            Controls.Add(Browse(474, 17, Project_Click));

            Controls.Add(Caption("Folder:", 16, 58));
            folder = Field(90, 54, 376);
            folder.TextChanged += delegate { UpdateSummary(); };
            Controls.Add(folder);
            Controls.Add(Browse(474, 53, Folder_Click));

            Controls.Add(Caption("Name:", 16, 94));
            name = Field(90, 90, 180);
            name.TextChanged += delegate { UpdateSummary(); };
            Controls.Add(name);

            Controls.Add(new Label
            {
                Text = "Letters, digits and underscores; no spaces.",
                Location = new Point(282, 93),
                AutoSize = true,
                ForeColor = Color.FromArgb(110, 110, 110)
            });

            Controls.Add(new Label
            {
                Text = "It creates this pair, ready to design and to compile:",
                Location = new Point(16, 136),
                AutoSize = true
            });

            summary = new Label
            {
                Location = new Point(16, 158),
                Size = new Size(528, 54),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8),
                Font = new Font(FontFamily.GenericMonospace, 8.5f)
            };
            Controls.Add(summary);

            Button ok = new Button
            {
                Text = "Create",
                Location = new Point(352, 228),
                Size = new Size(88, 30)
            };
            ok.Click += Ok_Click;
            Controls.Add(ok);

            Button cancel = new Button
            {
                Text = "Cancel",
                Location = new Point(448, 228),
                Size = new Size(88, 30),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            ResumeLayout(false);
        }

        private void Project_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Open a GTABridge plugin project";
                dialog.Filter = "C# project (*.csproj)|*.csproj";
                if (File.Exists(_project.Text))
                    dialog.FileName = _project.Text;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                _project.Text = dialog.FileName;
                if (string.IsNullOrWhiteSpace(_folder.Text))
                    _folder.Text = Path.GetDirectoryName(dialog.FileName);
                UpdateSummary();
            }
        }

        private void Folder_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Folder for the new form (inside the project folder)";
                if (System.IO.Directory.Exists(_folder.Text))
                    dialog.SelectedPath = _folder.Text;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                _folder.Text = dialog.SelectedPath;
                UpdateSummary();
            }
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            string project = _project.Text.Trim();
            string name = _name.Text.Trim();

            try
            {
                DesignerFormScaffold.Validate(project, _folder.Text.Trim(), name);
            }
            catch (Exception ex) when (ex is DesignerException || ex is ArgumentException ||
                                       ex is NotSupportedException || ex is PathTooLongException)
            {
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ProjectPath = project;
            Directory = _folder.Text.Trim();
            FormName = name;
            DialogResult = DialogResult.OK;
        }

        private void UpdateSummary()
        {
            string name = _name.Text.Trim();
            string folder = _folder.Text.Trim();

            if (name.Length == 0 || folder.Length == 0)
            {
                _summary.Text = "(choose a folder and a name)";
                return;
            }

            string project = _project.Text.Trim();
            string namespaceName;
            try
            {
                namespaceName = File.Exists(project)
                    ? DesignerFormScaffold.NamespaceFor(project, folder)
                    : "(unknown)";
            }
            catch (Exception)
            {
                namespaceName = "(unknown)";
            }

            _summary.Text = Path.Combine(folder, name + ".cs") + Environment.NewLine +
                            Path.Combine(folder, name + DesignerFormScaffold.DesignerSuffix) + Environment.NewLine +
                            "namespace " + namespaceName;
        }

        private static Label Caption(string text, int x, int y)
        {
            return new Label { Text = text, Location = new Point(x, y), AutoSize = true };
        }

        private static TextBox Field(int x, int y, int width)
        {
            return new TextBox { Location = new Point(x, y), Size = new Size(width, 22) };
        }

        private static Button Browse(int x, int y, EventHandler click)
        {
            Button button = new Button { Text = "...", Location = new Point(x, y), Size = new Size(30, 24) };
            button.Click += click;
            return button;
        }
    }
}
