using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Opens GTABridge Designer on a project form. The designer is a separate x86 process (it has
    /// to be: the plugins and <c>GTABridge.dll</c> are marked 32BITREQUIRED), so Studio only
    /// locates it, picks the <c>*.Designer.cs</c> and starts it with <c>--project</c>/<c>--form</c>.
    /// </summary>
    public static class DesignerLauncher
    {
        public const string ExecutableName = "GTABridge.Designer.exe";

        /// <summary>Folder next to Studio where an extracted designer is also accepted.</summary>
        public const string FolderName = "Designer";

        /// <summary>Designer files Studio looks for inside the project.</summary>
        public const string FormPattern = "*.Designer.cs";

        /// <summary>
        /// Configuration the designer builds the project with. Studio builds in Debug too
        /// (<see cref="DotnetCommands.Build"/> does not pass <c>-c</c>, so Release would not match).
        /// </summary>
        public const string Configuration = "Debug";

        /// <summary>
        /// Finds the designer executable. <paramref name="configuredPath"/> wins when it is not
        /// empty; otherwise the file next to Studio, a <c>Designer</c> subfolder, the PATH and the
        /// repository build (in that order) are probed.
        /// </summary>
        /// <exception cref="StudioException">
        /// The configured path does not exist, or the designer is not installed anywhere.
        /// </exception>
        public static string FindExecutable(string configuredPath = null, string baseDirectory = null)
        {
            if (!string.IsNullOrWhiteSpace(configuredPath))
                return ResolveConfigured(configuredPath);

            string root = baseDirectory ?? AppDomain.CurrentDomain.BaseDirectory;
            foreach (string candidate in ExecutableCandidates(root))
            {
                if (File.Exists(candidate))
                    return Path.GetFullPath(candidate);
            }

            // The Setup folder keeps each packed tool in its own versioned folder next to the
            // other: GTABridge.Studio-0.4.1\ and GTABridge.Designer-0.2.6\. Pick the newest.
            string sibling = FindSiblingDesigner(root);
            if (!string.IsNullOrEmpty(sibling))
                return sibling;

            string onPath = EditorLauncher.FindOnPath(ExecutableName);
            if (!string.IsNullOrEmpty(onPath))
                return Path.GetFullPath(onPath);

            string inRepository = FindInRepository(root);
            if (!string.IsNullOrEmpty(inRepository))
                return inRepository;

            throw new StudioException(Localization.M(
                "No se encuentra {0}. Descarga GTABridge.Designer-<versión>.zip del release, " +
                "descomprímelo junto a Studio (o en la carpeta Designer) y, si lo prefieres, fija " +
                "la ruta en Ajustes > Diseñador.",
                "{0} was not found. Download GTABridge.Designer-<version>.zip from the release, " +
                "extract it next to Studio (or in the Designer folder) and, if you prefer, set " +
                "the path in Settings > Designer.", ExecutableName));
        }

        /// <summary>
        /// Normalizes and validates a configured path. It can point to the executable or to the
        /// folder that contains it.
        /// </summary>
        /// <exception cref="StudioException">The path does not exist.</exception>
        public static string ResolveConfigured(string configuredPath)
        {
            string path = (configuredPath ?? string.Empty).Trim().Trim('"');
            if (path.Length == 0)
                return null;

            path = Environment.ExpandEnvironmentVariables(path);
            if (Directory.Exists(path))
                path = Path.Combine(path, ExecutableName);

            if (!File.Exists(path))
            {
                throw new StudioException(Localization.M(
                    "La ruta del diseñador no existe: {0}. Revísala en Ajustes.",
                    "The designer path does not exist: {0}. Check it in Settings.", path));
            }

            return Path.GetFullPath(path);
        }

        /// <summary>
        /// Designer files of the project, sorted. <c>bin</c> and <c>obj</c> are not listed: a
        /// generated copy would design the old build. Empty when the project has no form yet.
        /// </summary>
        /// <exception cref="StudioException">The folder does not exist or cannot be read.</exception>
        public static IReadOnlyList<string> FindFormsOrEmpty(string projectDirectory)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory) || !Directory.Exists(projectDirectory))
            {
                throw new StudioException(Localization.M(
                    "No existe la carpeta del proyecto: {0}",
                    "The project folder does not exist: {0}", projectDirectory));
            }

            var forms = new List<string>();
            CollectForms(Path.GetFullPath(projectDirectory), forms);
            forms.Sort(StringComparer.OrdinalIgnoreCase);
            return forms;
        }

        /// <summary>
        /// Designer files of the project, sorted. <c>bin</c> and <c>obj</c> are not listed: a
        /// generated copy would design the old build.
        /// </summary>
        /// <exception cref="StudioException">
        /// The folder does not exist, cannot be read or has no form.
        /// </exception>
        public static IReadOnlyList<string> FindForms(string projectDirectory)
        {
            IReadOnlyList<string> forms = FindFormsOrEmpty(projectDirectory);
            if (forms.Count == 0)
            {
                throw new StudioException(Localization.M(
                    "El proyecto no tiene ningún formulario (*{0}) que diseñar. Añade un Form " +
                    "al proyecto o ábrelo en el editor.",
                    "The project has no form (*{0}) to design. Add a Form to the project or open " +
                    "it in the editor.", FormPattern));
            }

            return forms;
        }

        /// <summary>
        /// Command line Studio starts the designer with to create a form and open it in one go
        /// (<c>--new-form</c>, already supported by Designer 0.2.0+). That is how a freshly
        /// created plugin gets its first form without leaving Studio.
        /// </summary>
        public static ProcessStartInfo NewFormStartInfo(
            string executable, string projectPath, string formName)
        {
            if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
            {
                throw new StudioException(Localization.M(
                    "No existe el ejecutable del diseñador: {0}",
                    "The designer executable does not exist: {0}", executable));
            }

            if (string.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
            {
                throw new StudioException(Localization.M(
                    "No existe el proyecto que se va a diseñar: {0}",
                    "The project to design does not exist: {0}", projectPath));
            }

            string name = (formName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                throw new StudioException(Localization.M(
                    "Falta el nombre del formulario nuevo.",
                    "The new form name is missing."));
            }

            string arguments = "--project " + Quote(projectPath) +
                               " --new-form " + Quote(name) +
                               " --configuration " + Configuration;
            return BuildStartInfo(executable, arguments);
        }

        /// <summary>Starts the designer creating <paramref name="formName"/> in the project.</summary>
        public static void LaunchNewForm(
            string executable,
            string projectPath,
            string formName,
            Action<ProcessStartInfo> starter = null)
        {
            ProcessStartInfo info = NewFormStartInfo(executable, projectPath, formName);
            try
            {
                (starter ?? (psi => Process.Start(psi)))(info);
            }
            catch (Exception ex) when (!(ex is StudioException))
            {
                throw new StudioException(Localization.M(
                    "No se pudo abrir el diseñador ('{0}'): {1}",
                    "Could not open the designer ('{0}'): {1}",
                    info.FileName, ex.Message), ex);
            }
        }

        /// <summary>Command line Studio starts the designer with.</summary>
        /// <exception cref="StudioException">The executable, the project or the form is missing.</exception>
        public static ProcessStartInfo StartInfo(string executable, string projectPath, string formPath)
        {
            if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
            {
                throw new StudioException(Localization.M(
                    "No existe el ejecutable del diseñador: {0}",
                    "The designer executable does not exist: {0}", executable));
            }

            if (string.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
            {
                throw new StudioException(Localization.M(
                    "No existe el proyecto que se va a diseñar: {0}",
                    "The project to design does not exist: {0}", projectPath));
            }

            if (string.IsNullOrWhiteSpace(formPath) || !File.Exists(formPath))
            {
                throw new StudioException(Localization.M(
                    "No existe el formulario que se va a diseñar: {0}",
                    "The form to design does not exist: {0}", formPath));
            }

            string arguments = "--project " + Quote(projectPath) +
                               " --form " + Quote(formPath) +
                               " --configuration " + Configuration;
            return BuildStartInfo(executable, arguments);
        }

        private static ProcessStartInfo BuildStartInfo(string executable, string arguments)
        {
            var info = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(executable),
                Arguments = arguments,
                UseShellExecute = true
            };

            try
            {
                string directory = Path.GetDirectoryName(info.FileName);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                    info.WorkingDirectory = directory;
            }
            catch (ArgumentException)
            {
                // A relative executable without a folder: the current directory is fine.
            }

            return info;
        }

        /// <summary>
        /// Starts the designer. <paramref name="starter"/> allows testing the choice without
        /// opening the window; in production it is <c>Process.Start</c>.
        /// </summary>
        public static void Launch(
            string executable,
            string projectPath,
            string formPath,
            Action<ProcessStartInfo> starter = null)
        {
            ProcessStartInfo info = StartInfo(executable, projectPath, formPath);
            try
            {
                (starter ?? (psi => Process.Start(psi)))(info);
            }
            catch (Exception ex) when (!(ex is StudioException))
            {
                throw new StudioException(Localization.M(
                    "No se pudo abrir el diseñador ('{0}'): {1}",
                    "Could not open the designer ('{0}'): {1}",
                    info.FileName, ex.Message), ex);
            }
        }

        private static IEnumerable<string> ExecutableCandidates(string baseDirectory)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
                yield break;

            yield return Path.Combine(baseDirectory, ExecutableName);
            yield return Path.Combine(baseDirectory, FolderName, ExecutableName);
        }

        /// <summary>
        /// Development convenience: Studio built in the repository finds the designer built in
        /// <c>tools\Designer</c> without copying it next to the Studio output.
        /// </summary>
        /// <summary>
        /// Setup folder layout: each packed tool lives in its own versioned folder next to the
        /// other (<c>GTABridge.Studio-0.4.1\</c>, <c>GTABridge.Designer-0.2.6\</c>). When more
        /// than one designer folder is around, the highest version wins.
        /// </summary>
        private static string FindSiblingDesigner(string startDirectory)
        {
            if (string.IsNullOrWhiteSpace(startDirectory))
                return null;

            try
            {
                DirectoryInfo directory = new DirectoryInfo(Path.GetFullPath(startDirectory));
                for (int level = 0; level < 2 && directory != null; level++, directory = directory.Parent)
                {
                    DirectoryInfo parent = directory.Parent;
                    if (parent == null)
                        break;

                    var found = new List<string>();
                    foreach (DirectoryInfo child in parent.GetDirectories("GTABridge.Designer*"))
                    {
                        string candidate = Path.Combine(child.FullName, ExecutableName);
                        if (File.Exists(candidate))
                            found.Add(Path.GetFullPath(candidate));
                    }

                    if (found.Count > 0)
                    {
                        found.Sort((a, b) =>
                        {
                            string va = ReadProductVersion(a);
                            string vb = ReadProductVersion(b);
                            if (PackageVersions.IsNewer(vb, va))
                                return 1;
                            if (PackageVersions.IsNewer(va, vb))
                                return -1;
                            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
                        });
                        return found[0];
                    }
                }
            }
            catch (Exception)
            {
                // An unreadable parent folder just means there is no sibling designer there.
            }

            return null;
        }

        private static string ReadProductVersion(string path)
        {
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
                return string.IsNullOrWhiteSpace(info.ProductVersion)
                    ? info.FileVersion
                    : info.ProductVersion;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string FindInRepository(string startDirectory)
        {
            if (string.IsNullOrWhiteSpace(startDirectory))
                return null;

            try
            {
                DirectoryInfo directory = new DirectoryInfo(Path.GetFullPath(startDirectory));
                for (int level = 0; level < 8 && directory != null; level++, directory = directory.Parent)
                {
                    foreach (string configuration in new[] { "Release", "Debug" })
                    {
                        string candidate = Path.Combine(
                            directory.FullName, "tools", "Designer", "GTABridge.Designer",
                            "bin", configuration, ExecutableName);
                        if (File.Exists(candidate))
                            return Path.GetFullPath(candidate);
                    }
                }
            }
            catch (Exception)
            {
                // An invalid base directory is not a reason to fail: the caller reports "not found".
            }

            return null;
        }

        private static void CollectForms(string directory, List<string> forms)
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(directory, FormPattern, SearchOption.TopDirectoryOnly);
            }
            catch (Exception ex)
            {
                throw new StudioException(Localization.M(
                    "No se puede leer '{0}': {1}", "Could not read '{0}': {1}",
                    directory, ex.Message), ex);
            }

            foreach (string file in files)
                forms.Add(Path.GetFullPath(file));

            foreach (string child in Directory.GetDirectories(directory))
            {
                string name = Path.GetFileName(child);
                if (string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "obj", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                CollectForms(child, forms);
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }
}
