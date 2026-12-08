using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Opens the project in the configured editor: VS Code, Visual Studio (including 2026), Zed,
    /// Explorer or a custom executable. The .exe path can be set in Settings.
    /// </summary>
    public static class EditorLauncher
    {
        /// <summary>
        /// Launches the editor. The <paramref name="starter"/> delegate allows testing the choice
        /// without opening windows; in production it is <c>Process.Start</c>.
        /// </summary>
        public static bool Launch(
            string projectDirectory,
            EditorKind editor,
            bool preferSolution = true,
            Action<ProcessStartInfo> starter = null)
        {
            return Launch(projectDirectory, editor, null, preferSolution, starter);
        }

        /// <summary>
        /// Same as <see cref="Launch(string, EditorKind, bool, Action{ProcessStartInfo})"/> but with
        /// an explicit path to the executable. If <paramref name="editorPath"/> is empty, system
        /// detection is used.
        /// </summary>
        public static bool Launch(
            string projectDirectory,
            EditorKind editor,
            string editorPath,
            bool preferSolution = true,
            Action<ProcessStartInfo> starter = null)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory) || !Directory.Exists(projectDirectory))
            {
                throw new StudioException(Localization.M(
                    "No existe la carpeta del proyecto: {0}",
                    "The project folder does not exist: {0}", projectDirectory));
            }

            Action<ProcessStartInfo> start = starter ?? (psi => Process.Start(psi));
            string target = preferSolution ? FindSolution(projectDirectory) ?? projectDirectory : projectDirectory;
            string configured = ResolveConfiguredEditor(editorPath);

            // Explorer never uses the configured executable.
            if (editor == EditorKind.Explorer)
            {
                start(ExplorerStartInfo(projectDirectory));
                return true;
            }

            if (configured != null)
            {
                // Visual Studio opens the .sln; the rest of the editors open the folder.
                StartEditor(start, EditorStartInfo(configured,
                    editor == EditorKind.VisualStudio ? target : projectDirectory));
                return true;
            }

            switch (editor)
            {
                case EditorKind.Auto:
                    return LaunchAuto(projectDirectory, target, start);

                case EditorKind.VsCode:
                    try
                    {
                        start(EditorStartInfo("code", projectDirectory));
                        return true;
                    }
                    catch (Exception ex)
                    {
                        throw new StudioException(Localization.M(
                            "No encuentro VS Code ('code'). Indica la ruta de Code.exe en Ajustes.",
                            "Could not find VS Code ('code'). Set the Code.exe path in Settings."), ex);
                    }

                case EditorKind.VisualStudio:
                    string visualStudio = FindVisualStudio();
                    if (visualStudio == null)
                    {
                        throw new StudioException(Localization.M(
                            "No encuentro Visual Studio. Indica la ruta de devenv.exe en Ajustes.",
                            "Could not find Visual Studio. Set the devenv.exe path in Settings."));
                    }
                    StartEditor(start, EditorStartInfo(visualStudio, target));
                    return true;

                case EditorKind.Zed:
                    string zed = FindZed();
                    if (zed == null)
                    {
                        throw new StudioException(Localization.M(
                            "No encuentro Zed. Indica la ruta de zed.exe en Ajustes.",
                            "Could not find Zed. Set the zed.exe path in Settings."));
                    }
                    StartEditor(start, EditorStartInfo(zed, projectDirectory));
                    return true;

                case EditorKind.Custom:
                    throw new StudioException(Localization.M(
                        "El editor 'Otro' necesita una ruta al .exe. Configúrala en Ajustes > Editor.",
                        "The 'Other' editor needs a path to the .exe. Set it in Settings > Editor."));

                default:
                    throw new StudioException(Localization.M(
                        "Editor desconocido: {0}", "Unknown editor: {0}", editor));
            }
        }

        public static void OpenFolder(string directory)
        {
            Process.Start(ExplorerStartInfo(directory));
        }

        /// <summary>
        /// Normalizes and validates the configured path. Returns <c>null</c> if it is empty and throws
        /// <see cref="StudioException"/> if it points to a file that does not exist.
        /// </summary>
        public static string ResolveConfiguredEditor(string editorPath)
        {
            string path = (editorPath ?? string.Empty).Trim().Trim('"');
            if (path.Length == 0)
                return null;

            path = Environment.ExpandEnvironmentVariables(path);
            if (!File.Exists(path))
            {
                throw new StudioException(Localization.M(
                    "La ruta del editor no existe: {0}. Revísala en Ajustes.",
                    "The editor path does not exist: {0}. Check it in Settings.", path));
            }

            return Path.GetFullPath(path);
        }

        /// <summary>Detected path for an editor, or <c>null</c> if it is not found.</summary>
        public static string DetectEditor(EditorKind editor)
        {
            switch (editor)
            {
                case EditorKind.VsCode:
                    return FindVisualStudioCode();

                case EditorKind.VisualStudio:
                    return FindVisualStudio();

                case EditorKind.Zed:
                    return FindZed();

                case EditorKind.Auto:
                    return FindVisualStudioCode() ?? FindVisualStudio() ?? FindZed();

                default:
                    return null;
            }
        }

        /// <summary>code.exe/code.cmd installed or on the PATH.</summary>
        public static string FindVisualStudioCode()
        {
            foreach (string candidate in VisualStudioCodeCandidates())
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return FindOnPath("code.exe") ?? FindOnPath("code.cmd");
        }

        /// <summary>devenv.exe according to vswhere (previews such as VS 2026 included) or known folders.</summary>
        public static string FindVisualStudio()
        {
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string vswhere = Path.Combine(programFilesX86,
                "Microsoft Visual Studio", "Installer", "vswhere.exe");
            if (!File.Exists(vswhere))
            {
                string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                vswhere = Path.Combine(programFiles,
                    "Microsoft Visual Studio", "Installer", "vswhere.exe");
            }

            if (File.Exists(vswhere))
            {
                try
                {
                    var info = new ProcessStartInfo
                    {
                        FileName = vswhere,
                        // -prerelease includes VS 2026 Insiders/Preview.
                        Arguments = "-latest -prerelease -products * -property productPath",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true
                    };

                    using (Process process = Process.Start(info))
                    {
                        if (process != null)
                        {
                            string path = process.StandardOutput.ReadToEnd().Trim();
                            process.WaitForExit(5000);
                            if (File.Exists(path))
                                return path;
                        }
                    }
                }
                catch (Exception)
                {
                    // The folder fallback is attempted.
                }
            }

            return FindVisualStudioByFolder();
        }

        /// <summary>Zed installed (Windows installer included) or on the PATH.</summary>
        public static string FindZed()
        {
            foreach (string candidate in ZedCandidates())
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return FindOnPath("zed.exe");
        }

        /// <summary>Looks for an executable in the PATH folders.</summary>
        public static string FindOnPath(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return null;

            string path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (string raw in path.Split(Path.PathSeparator))
            {
                string directory = raw.Trim().Trim('"');
                if (directory.Length == 0)
                    continue;

                try
                {
                    string candidate = Path.Combine(directory, fileName);
                    if (File.Exists(candidate))
                        return candidate;
                }
                catch (ArgumentException)
                {
                    // Invalid PATH entry: ignored.
                }
            }

            return null;
        }

        private static bool LaunchAuto(
            string directory,
            string target,
            Action<ProcessStartInfo> start)
        {
            try
            {
                start(EditorStartInfo("code", directory));
                return true;
            }
            catch (Exception)
            {
                // Without 'code' on the PATH, VS, Zed and Explorer are tried.
            }

            string visualStudio = FindVisualStudio();
            if (visualStudio != null)
            {
                StartEditor(start, EditorStartInfo(visualStudio, target));
                return true;
            }

            string zed = FindZed();
            if (zed != null)
            {
                StartEditor(start, EditorStartInfo(zed, directory));
                return true;
            }

            start(ExplorerStartInfo(directory));
            return true;
        }

        private static void StartEditor(Action<ProcessStartInfo> start, ProcessStartInfo info)
        {
            try
            {
                start(info);
            }
            catch (Exception ex) when (!(ex is StudioException))
            {
                throw new StudioException(Localization.M(
                    "No se pudo abrir '{0}': {1}", "Could not open '{0}': {1}",
                    info.FileName, ex.Message), ex);
            }
        }

        private static ProcessStartInfo EditorStartInfo(string executable, string target)
        {
            var info = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = Quote(target),
                UseShellExecute = true
            };

            try
            {
                string directory = Path.GetDirectoryName(executable);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                    info.WorkingDirectory = directory;
            }
            catch (ArgumentException)
            {
                // A name without a path (code) has no working folder of its own.
            }

            return info;
        }

        private static ProcessStartInfo ExplorerStartInfo(string directory)
        {
            return new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = Quote(directory),
                UseShellExecute = true
            };
        }

        private static IEnumerable<string> VisualStudioCodeCandidates()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            yield return Path.Combine(local, "Programs", "Microsoft VS Code", "Code.exe");

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            yield return Path.Combine(programFiles, "Microsoft VS Code", "Code.exe");

            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            yield return Path.Combine(programFilesX86, "Microsoft VS Code", "Code.exe");
        }

        private static IEnumerable<string> ZedCandidates()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            yield return Path.Combine(local, "Programs", "Zed", "Zed.exe");
            yield return Path.Combine(local, "Programs", "Zed", "zed.exe");
            yield return Path.Combine(local, "Zed", "Zed.exe");

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            yield return Path.Combine(programFiles, "Zed", "Zed.exe");
            yield return Path.Combine(programFiles, "Zed", "zed.exe");
            yield return Path.Combine(programFiles, "Zed Industries", "Zed", "Zed.exe");
        }

        private static string FindVisualStudioByFolder()
        {
            // VS 2026 uses the '18' folder; VS 2022 uses '2022'. Both and the previews are accepted.
            string[] versions = { "2026", "18", "2022", "17" };
            string[] editions =
            {
                "Community", "Professional", "Enterprise", "Insiders", "Preview", "BuildTools"
            };
            string[] roots =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };

            foreach (string root in roots)
            {
                if (string.IsNullOrWhiteSpace(root))
                    continue;

                string vsRoot = Path.Combine(root, "Microsoft Visual Studio");
                foreach (string version in versions)
                {
                    string versionRoot = Path.Combine(vsRoot, version);
                    if (!Directory.Exists(versionRoot))
                        continue;

                    foreach (string edition in editions)
                    {
                        string devenv = Path.Combine(versionRoot, edition, "Common7", "IDE", "devenv.exe");
                        if (File.Exists(devenv))
                            return devenv;
                    }

                    try
                    {
                        foreach (string editionDirectory in Directory.GetDirectories(versionRoot))
                        {
                            string devenv = Path.Combine(
                                editionDirectory, "Common7", "IDE", "devenv.exe");
                            if (File.Exists(devenv))
                                return devenv;
                        }
                    }
                    catch (Exception)
                    {
                        // Without listing permissions, the next root is tried.
                    }
                }
            }

            return null;
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string FindSolution(string directory)
        {
            try
            {
                return Directory.GetFiles(directory, "*.sln", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p.Length)
                    .FirstOrDefault();
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
