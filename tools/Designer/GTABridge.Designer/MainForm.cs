using System;
using System.Drawing;
using System.Windows.Forms;
using GTABridge.Designer.Core;

namespace GTABridge.Designer
{
    /// <summary>
    /// The designer window. 0.1.0 only shows the parsed target: the project host, the design
    /// surface and the toolbox arrive in the next milestones (TASKS.md §8.6).
    /// </summary>
    internal sealed class MainForm : Form
    {
        private readonly DesignerOptions _options;

        public MainForm(DesignerOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            _options = options;
            BuildLayout();
        }

        private void BuildLayout()
        {
            SuspendLayout();

            // The game is DPI-unaware: literal coordinates keep the host predictable.
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(250, 250, 250);
            ClientSize = new Size(660, 396);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = ProgramInfo.Title;

            Label heading = new Label
            {
                Text = "GTABridge Designer",
                Font = new Font("Segoe UI", 15.75f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 14)
            };

            Label subtitle = new Label
            {
                Text = "32-bit design host for GTABridge forms",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(90, 90, 90),
                AutoSize = true,
                Location = new Point(21, 50)
            };

            GroupBox target = new GroupBox
            {
                Text = "Target",
                Location = new Point(18, 78),
                Size = new Size(624, 148)
            };

            AddRow(target, "Project", _options.ProjectPath, 24);
            AddRow(target, "Form", _options.FormPath, 52);
            AddRow(target, "Configuration", _options.Configuration, 80);

            string host = (IntPtr.Size * 8) + "-bit" +
                          (IntPtr.Size == 4 ? " (x86), DPI-unaware" : " (x64: the plugin assemblies will not load)");
            Label hostValue = AddRow(target, "Host", host, 108);
            if (IntPtr.Size != 4)
                hostValue.ForeColor = Color.Firebrick;

            Label note = new Label
            {
                Text = "0.1.0 is the skeleton: it reads the command line and shows the target.\r\n\r\n" +
                       "Next: build the project and resolve its assemblies (D1.1), open the form on a " +
                       "DesignSurface with the UiKit toolbox (D1.2) and save it back to *.Designer.cs (D1.4).",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(80, 80, 80),
                Location = new Point(21, 242),
                Size = new Size(618, 86)
            };

            Button close = new Button
            {
                Text = "Close",
                Location = new Point(542, 350),
                Size = new Size(100, 30)
            };
            close.Click += delegate { Close(); };

            Controls.Add(heading);
            Controls.Add(subtitle);
            Controls.Add(target);
            Controls.Add(note);
            Controls.Add(close);

            ResumeLayout(false);
        }

        private static Label AddRow(Control parent, string caption, string value, int top)
        {
            bool empty = string.IsNullOrEmpty(value);

            Label name = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(14, top)
            };

            Label text = new Label
            {
                Text = empty ? "(none)" : value,
                Font = new Font("Segoe UI", 9f),
                ForeColor = empty ? Color.FromArgb(120, 120, 120) : SystemColors.ControlText,
                Location = new Point(112, top),
                Size = new Size(496, 18),
                AutoEllipsis = true
            };

            parent.Controls.Add(name);
            parent.Controls.Add(text);
            return text;
        }
    }
}
