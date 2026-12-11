using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// The designer's own folder for font files that are not installed in Windows.
    /// </summary>
    /// <remarks>
    /// A private font is the only way to use a downloaded font without installing it, and the
    /// designer needs it twice: to draw the form on the canvas (the constructor calls
    /// <c>UiKit.UiFonts.Create</c>) and to carry it to the project output so the game can draw it
    /// too. The folder is <c>%APPDATA%\GTABridge\Designer\Fonts</c>; a user drops
    /// <c>.ttf</c>/<c>.otf</c>/<c>.ttc</c> files there and <see cref="Register"/> points
    /// <c>UiKit.UiFonts</c> at them. A build copies the same files to
    /// <c>&lt;project output&gt;\Fonts</c>, which is the folder <c>UiFonts</c> reads next to
    /// <c>UiKit.dll</c>, so <c>dotnet build -t:Deploy</c> also copies them to
    /// <c>&lt;game&gt;\GTABridge\Fonts</c>.
    /// </remarks>
    public static class DesignerFonts
    {
        /// <summary>Environment variable that points the designer at another fonts folder.</summary>
        public const string FolderVariable = "GTABRIDGE_DESIGNER_FONTS";

        /// <summary>Environment variable that <c>UiKit.UiFonts</c> reads (a folder or a list).</summary>
        public const string UiKitVariable = "GTABRIDGE_FONTS";

        /// <summary>Instructions written into the folder the first time it is created.</summary>
        public const string ReadmeName = "README.txt";

        private static readonly string[] Extensions = { ".ttf", ".otf", ".ttc" };

        /// <summary>
        /// Folder the designer reads: <c>%APPDATA%\GTABridge\Designer\Fonts</c>, or the folder in
        /// <see cref="FolderVariable"/> when it is set (useful for a portable copy and for the
        /// automated checks).
        /// </summary>
        public static string DefaultFolder
        {
            get
            {
                string overridden = Environment.GetEnvironmentVariable(FolderVariable);
                if (!string.IsNullOrWhiteSpace(overridden))
                {
                    try
                    {
                        return Path.GetFullPath(overridden.Trim().Trim('"'));
                    }
                    catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                               ex is PathTooLongException)
                    {
                        // A malformed override falls back to the profile folder.
                    }
                }

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GTABridge", "Designer", "Fonts");
            }
        }

        /// <summary>
        /// Creates the folder (and its README) when it does not exist and returns its path.
        /// </summary>
        /// <exception cref="IOException">The folder could not be created.</exception>
        /// <exception cref="UnauthorizedAccessException">The folder could not be created.</exception>
        public static string EnsureFolder()
        {
            string folder = Path.GetFullPath(DefaultFolder);
            Directory.CreateDirectory(folder);

            string readme = Path.Combine(folder, ReadmeName);
            if (!File.Exists(readme))
            {
                File.WriteAllText(readme, ReadmeText, new UTF8Encoding(false));
            }

            return folder;
        }

        /// <summary>Font files currently in the designer folder, in file-name order.</summary>
        public static IReadOnlyList<string> FontFiles()
        {
            string folder = DefaultFolder;
            List<string> files = new List<string>();

            if (!Directory.Exists(folder))
                return files;

            try
            {
                foreach (string file in Directory.GetFiles(folder))
                {
                    if (IsFontFile(file))
                        files.Add(file);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // An unreadable folder is reported as "no fonts"; the window still opens.
            }

            files.Sort(StringComparer.OrdinalIgnoreCase);
            return files;
        }

        /// <summary>
        /// Creates the folder and adds it to <c>GTABRIDGE_FONTS</c> for this process, so the
        /// compiled form's <c>UiKit.UiFonts.LoadDefault()</c> finds the private fonts. It never
        /// throws: a portable copy that cannot write to the profile still opens.
        /// </summary>
        public static void Register()
        {
            try
            {
                string folder = EnsureFolder();
                string existing = Environment.GetEnvironmentVariable(UiKitVariable);
                string merged = MergeFolders(existing, folder);

                if (!string.Equals(existing, merged, StringComparison.Ordinal))
                {
                    Environment.SetEnvironmentVariable(UiKitVariable, merged,
                        EnvironmentVariableTarget.Process);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is System.Security.SecurityException)
            {
                // The designer is a tool: a read-only profile is not a reason to fail the session.
            }
        }

        /// <summary>
        /// Copies the font files into <c>&lt;outputDirectory&gt;\Fonts</c>, the folder
        /// <c>UiKit.UiFonts</c> reads next to <c>UiKit.dll</c>. Returns the number copied.
        /// </summary>
        public static int CopyTo(string outputDirectory)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory) || !Directory.Exists(outputDirectory))
                return 0;

            IReadOnlyList<string> files = FontFiles();
            if (files.Count == 0)
                return 0;

            int copied = 0;
            string destination = Path.Combine(outputDirectory, "Fonts");

            foreach (string file in files)
            {
                try
                {
                    Directory.CreateDirectory(destination);
                    File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
                    copied++;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // One locked font must not hide the rest or fail the build.
                }
            }

            return copied;
        }

        /// <summary>
        /// Adds <paramref name="folder"/> to a <c>;</c>-separated list unless it is already there.
        /// Kept public so the merge can be checked without touching the process environment.
        /// </summary>
        public static string MergeFolders(string existing, string folder)
        {
            string full = SafeFullPath(folder);

            if (string.IsNullOrWhiteSpace(existing))
                return full;

            foreach (string part in existing.Split(';'))
            {
                string candidate = part.Trim().Trim('"');
                if (candidate.Length == 0)
                    continue;

                if (string.Equals(SafeFullPath(candidate), full, StringComparison.OrdinalIgnoreCase))
                    return existing;
            }

            return full + ";" + existing;
        }

        private static bool IsFontFile(string path)
        {
            string extension = Path.GetExtension(path);
            foreach (string candidate in Extensions)
            {
                if (string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string SafeFullPath(string path)
        {
            try
            {
                return Path.GetFullPath(path ?? string.Empty).TrimEnd('\\', '/');
            }
            catch (Exception)
            {
                return path ?? string.Empty;
            }
        }

        private const string ReadmeText =
            "GTABridge Designer - custom fonts\r\n" +
            "\r\n" +
            "Drop .ttf, .otf or .ttc files in this folder. They are private fonts: Windows does\r\n" +
            "not install them and the designer registers them for the form it opens.\r\n" +
            "\r\n" +
            "Use them from the form code, before the controls are created:\r\n" +
            "\r\n" +
            "    UiFonts.LoadDefault();\r\n" +
            "    UiTheme.Title = UiFonts.Create(\"Rage Italic\", 18f);\r\n" +
            "    UiTheme.Body  = UiFonts.Create(\"Rage Italic\", 10f);\r\n" +
            "\r\n" +
            "The designer copies these files to <project output>\\Fonts on every build, so\r\n" +
            "dotnet build -t:Deploy also leaves them in <game>\\GTABridge\\Fonts.\r\n" +
            "\r\n" +
            "The designer adds this folder to GTABRIDGE_FONTS for its own process; the game\r\n" +
            "finds the fonts in <game>\\GTABridge\\Fonts without that variable.\r\n";
    }
}
