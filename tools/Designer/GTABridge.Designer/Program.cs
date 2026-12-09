using System;
using System.Windows.Forms;
using GTABridge.Designer.Core;

namespace GTABridge.Designer
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            DesignerOptions options;
            try
            {
                options = DesignerCommandLine.Parse(args);
            }
            catch (DesignerException ex)
            {
                Console.Error.WriteLine(ex.Message);
                MessageBox.Show(ex.Message, ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }

            if (options.Mode == DesignerMode.Help)
            {
                Console.WriteLine(DesignerCommandLine.HelpText);
                MessageBox.Show(DesignerCommandLine.HelpText, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            if (options.Mode == DesignerMode.Version)
            {
                Console.WriteLine(ProgramInfo.Title);
                MessageBox.Show(ProgramInfo.Title, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(options));
            return 0;
        }
    }

    internal static class ProgramInfo
    {
        /// <summary>Product version with three components (<c>0.1.0</c>).</summary>
        public static string Version
        {
            get
            {
                Version version = typeof(Program).Assembly.GetName().Version;
                return version.Major + "." + version.Minor + "." + version.Build;
            }
        }

        /// <summary>Title shown in the window and by <c>--version</c>.</summary>
        public static string Title
        {
            get { return "GTABridge Designer " + Version; }
        }
    }
}
