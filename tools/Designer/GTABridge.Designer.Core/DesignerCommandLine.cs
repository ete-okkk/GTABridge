using System;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Reads the designer command line. It is deliberately small: Studio and the mods pass
    /// <c>--project</c> and <c>--form</c>; everything else has a sane default.
    /// </summary>
    public static class DesignerCommandLine
    {
        /// <summary>Usage text shown by <c>--help</c>.</summary>
        public const string HelpText =
            "GTABridge Designer - design host for GTABridge forms\r\n" +
            "\r\n" +
            "Usage:\r\n" +
            "  GTABridge.Designer.exe [--project <path.csproj>] [--form <path.Designer.cs>]\r\n" +
            "                         [--configuration <Debug|Release>]\r\n" +
            "  GTABridge.Designer.exe --project <path.csproj> --new-form <Name> [--folder <dir>]\r\n" +
            "                         [--configuration <Debug|Release>]\r\n" +
            "  GTABridge.Designer.exe --help\r\n" +
            "  GTABridge.Designer.exe --version\r\n" +
            "\r\n" +
            "Options:\r\n" +
            "  --project        Plugin or test project to build and design against.\r\n" +
            "  --form           Designer file to open (*.Designer.cs).\r\n" +
            "  --new-form       Create <Name>.cs and <Name>.Designer.cs in the project and open it.\r\n" +
            "  --folder         Folder for --new-form (inside the project folder); the project\r\n" +
            "                   folder by default.\r\n" +
            "  --configuration  Build configuration (Debug or Release); overrides the saved setting.\r\n" +
            "  --help, -h, /?   Show this text.\r\n" +
            "  --version        Show the version.\r\n";

        /// <summary>
        /// Parses <paramref name="args"/>. With no arguments it returns a design session
        /// without a target, so the window can still open and offer one later.
        /// </summary>
        /// <exception cref="DesignerException">The command line is not valid.</exception>
        public static DesignerOptions Parse(string[] args)
        {
            if (args == null)
                throw new ArgumentNullException(nameof(args));

            string projectPath = null;
            string formPath = null;
            string newFormName = null;
            string newFormFolder = null;
            string configuration = "Debug";
            bool configurationSpecified = false;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i] ?? string.Empty;
                switch (arg.ToLowerInvariant())
                {
                    case "":
                        continue;

                    case "--help":
                    case "-h":
                    case "-help":
                    case "/?":
                    case "/help":
                        return DesignerOptions.ForHelp();

                    case "--version":
                    case "-v":
                        return DesignerOptions.ForVersion();

                    case "--project":
                        projectPath = TakeValue(args, ref i, arg);
                        break;

                    case "--form":
                        formPath = TakeValue(args, ref i, arg);
                        break;

                    case "--new-form":
                        newFormName = TakeValue(args, ref i, arg);
                        break;

                    case "--folder":
                        newFormFolder = TakeValue(args, ref i, arg);
                        break;

                    case "--configuration":
                        configuration = NormalizeConfiguration(TakeValue(args, ref i, arg));
                        configurationSpecified = true;
                        break;

                    default:
                        throw new DesignerException(
                            "Unknown argument '" + arg + "'." + Environment.NewLine + Environment.NewLine + HelpText);
                }
            }

            if (formPath != null && projectPath == null)
                throw new DesignerException(
                    "--form needs --project: the designer builds the project to resolve the form type." +
                    Environment.NewLine + Environment.NewLine + HelpText);

            if (newFormName != null)
            {
                if (projectPath == null)
                    throw new DesignerException(
                        "--new-form needs --project: the form is created inside that project." +
                        Environment.NewLine + Environment.NewLine + HelpText);

                if (formPath != null)
                    throw new DesignerException(
                        "--new-form and --form are exclusive: a new form is opened after it is created." +
                        Environment.NewLine + Environment.NewLine + HelpText);

                if (!DesignerFormScaffold.IsValidName(newFormName))
                    throw new DesignerException(
                        "'" + newFormName + "' is not a valid class name for a form: letters, digits " +
                        "and underscores only, it cannot start with a digit and it cannot be a C# keyword." +
                        Environment.NewLine + Environment.NewLine + HelpText);
            }
            else if (newFormFolder != null)
            {
                throw new DesignerException(
                    "--folder needs --new-form." + Environment.NewLine + Environment.NewLine + HelpText);
            }

            return DesignerOptions.ForDesign(projectPath, formPath, configuration, configurationSpecified,
                newFormName, newFormFolder);
        }

        private static string TakeValue(string[] args, ref int index, string name)
        {
            if (index + 1 >= args.Length)
                throw new DesignerException("Missing value for '" + name + "'." + Environment.NewLine + Environment.NewLine + HelpText);

            string value = (args[index + 1] ?? string.Empty).Trim();
            if (value.Length == 0)
                throw new DesignerException("Empty value for '" + name + "'." + Environment.NewLine + Environment.NewLine + HelpText);

            index++;
            return value;
        }

        private static string NormalizeConfiguration(string value)
        {
            if (string.Equals(value, "Debug", StringComparison.OrdinalIgnoreCase))
                return "Debug";
            if (string.Equals(value, "Release", StringComparison.OrdinalIgnoreCase))
                return "Release";

            throw new DesignerException(
                "Unknown configuration '" + value + "': use Debug or Release." + Environment.NewLine + Environment.NewLine + HelpText);
        }
    }
}
