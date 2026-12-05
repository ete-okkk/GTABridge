using System;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            StudioOptions options;
            try
            {
                options = StudioCommandLine.Parse(args);
            }
            catch (StudioException ex)
            {
                Console.Error.WriteLine(ex.Message);
                MessageBox.Show(ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }

            if (options.Mode == StudioMode.Help)
            {
                Console.WriteLine(StudioCommandLine.HelpText);
                MessageBox.Show(StudioCommandLine.HelpText, Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            if (options.Mode == StudioMode.CreateHeadless)
                return Headless.Run(options);

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(options));
            return 0;
        }
    }
}
