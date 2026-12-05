using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GTABridge.Studio.Core
{
    /// <summary>Abre el proyecto en VS Code, Visual Studio o el Explorador.</summary>
    public static class EditorLauncher
    {
        /// <summary>
        /// Lanza el editor. El delegado <paramref name="starter"/> permite testear la eleccion
        /// sin abrir ventanas; en produccion es <c>Process.Start</c>.
        /// </summary>
        public static bool Launch(
            string projectDirectory,
            EditorKind editor,
            bool preferSolution = true,
            Action<ProcessStartInfo> starter = null)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory) || !Directory.Exists(projectDirectory))
                throw new StudioException("No existe la carpeta del proyecto: " + projectDirectory);

            Action<ProcessStartInfo> start = starter ?? (psi => Process.Start(psi));
            string target = preferSolution ? FindSolution(projectDirectory) ?? projectDirectory : projectDirectory;

            if (editor == EditorKind.Auto)
            {
                try
                {
                    start(CodeStartInfo(projectDirectory));
                    return true;
                }
                catch (Exception)
                {
                }

                string devenv = FindVisualStudio();
                if (devenv != null)
                {
                    start(VisualStudioStartInfo(devenv, target));
                    return true;
                }

                start(ExplorerStartInfo(projectDirectory));
                return true;
            }

            switch (editor)
            {
                case EditorKind.VsCode:
                    start(CodeStartInfo(projectDirectory));
                    return true;

                case EditorKind.VisualStudio:
                    string visualStudio = FindVisualStudio();
                    if (visualStudio == null)
                        throw new StudioException(
                            "No encuentro Visual Studio instalado. Elige VS Code o el Explorador en Ajustes.");
                    start(VisualStudioStartInfo(visualStudio, target));
                    return true;

                case EditorKind.Explorer:
                    start(ExplorerStartInfo(projectDirectory));
                    return true;

                default:
                    throw new StudioException("Editor desconocido: " + editor);
            }
        }

        public static void OpenFolder(string directory)
        {
            Process.Start(ExplorerStartInfo(directory));
        }

        private static ProcessStartInfo CodeStartInfo(string directory)
        {
            var info = new ProcessStartInfo
            {
                FileName = "code",
                Arguments = Quote(directory),
                UseShellExecute = true
            };
            return info;
        }

        private static ProcessStartInfo VisualStudioStartInfo(string devenv, string target)
        {
            return new ProcessStartInfo
            {
                FileName = devenv,
                Arguments = Quote(target),
                UseShellExecute = true
            };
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

        /// <summary>devenv.exe segun vswhere (la ruta estable que documenta Microsoft).</summary>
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
                if (!File.Exists(vswhere))
                    return null;
            }

            try
            {
                var info = new ProcessStartInfo
                {
                    FileName = vswhere,
                    Arguments = "-latest -products * -property productPath",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };

                using (Process process = Process.Start(info))
                {
                    if (process == null)
                        return null;

                    string path = process.StandardOutput.ReadToEnd().Trim();
                    process.WaitForExit(5000);
                    return File.Exists(path) ? path : null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
