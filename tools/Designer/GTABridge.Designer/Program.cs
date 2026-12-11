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

            // Before any form is loaded: the compiled form calls UiFonts.LoadDefault() in its
            // constructor, and the designer folder has to be part of GTABRIDGE_FONTS by then.
            DesignerFonts.Register();

            // The preview is interactive: its handlers are the plugin code. A managed exception
            // escaping one is reported and the designer keeps running; a native access violation
            // cannot be caught (View > Run handlers in preview turns the handlers off).
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;

            Application.Run(new MainForm(options));
            return 0;
        }

        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            Exception error = e == null ? null : e.Exception;
            if (error == null)
                return;

            Form owner = Form.ActiveForm;
            string message = "A form handler threw an exception. The designer keeps running." +
                             Environment.NewLine + Environment.NewLine +
                             error.GetType().Name + ": " + error.Message;

            if (owner != null)
                MessageBox.Show(owner, message, ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else
                MessageBox.Show(message, ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
