using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Finds and opens the external GTABridge DevConsole viewer for the selected/running game.
    /// The viewer is a separate self-contained zip (net10.0 x64); Studio only starts it and
    /// fails with a clear install hint when it is not extracted anywhere it knows.
    /// </summary>
    public static class DevConsoleLauncher
    {
        public const string ExecutableName = "GTABridge.DevConsole.exe";
        public const string FolderName = "DevConsole";
        public const string SetupFolderPrefix = "GTABridge.DevConsole-";

        /// <summary>
        /// Finds the viewer executable. Search order: explicit configured path, the game
        /// install layout (<c>&lt;game&gt;\GTABridge\DevConsole\</c>), next to Studio, a
        /// <c>DevConsole</c> subfolder, a versioned Setup sibling folder, the repository build
        /// and the PATH.
        /// </summary>
        /// <exception cref="StudioException">The configured path is missing or the viewer is not installed.</exception>
        public static string FindExecutable(string configuredPath = null, string gameRoot = null,
            string baseDirectory = null)
        {
            if (!string.IsNullOrWhiteSpace(configuredPath))
                return ResolveConfigured(configuredPath);

            string root = baseDirectory ?? AppDomain.CurrentDomain.BaseDirectory;

            string normalizedGameRoot = NormalizeGameRoot(gameRoot);
            if (!string.IsNullOrEmpty(normalizedGameRoot))
            {
                string installed = Path.Combine(normalizedGameRoot,
                    GameInstall.PluginsFolderName, FolderName, ExecutableName);
                if (File.Exists(installed))
                    return Path.GetFullPath(installed);
            }

            if (!string.IsNullOrWhiteSpace(root))
            {
                foreach (string candidate in NextToStudioCandidates(root))
                {
                    if (File.Exists(candidate))
                        return Path.GetFullPath(candidate);
                }

                string sibling = FindSiblingSetupFolder(root);
                if (!string.IsNullOrEmpty(sibling))
                    return sibling;

                string repository = FindInRepository(root);
                if (!string.IsNullOrEmpty(repository))
                    return repository;
            }

            string onPath = EditorLauncher.FindOnPath(ExecutableName);
            if (!string.IsNullOrEmpty(onPath))
                return Path.GetFullPath(onPath);

            throw new StudioException(Localization.M(
                "No se encuentra {0}. Descarga GTABridge.DevConsole-<versión>.zip del release y " +
                "descomprímelo en <juego>\\GTABridge\\DevConsole\\ (también se busca junto a Studio o en el build del repositorio).",
                "{0} was not found. Download GTABridge.DevConsole-<version>.zip from the release " +
                "and extract it to <game>\\GTABridge\\DevConsole\\ (it is also looked for next to Studio or in the repository build).",
                ExecutableName));
        }

        /// <summary>Normalizes and validates a configured path (exe or folder containing it).</summary>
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
                    "La ruta de DevConsole no existe: {0}",
                    "The DevConsole path does not exist: {0}", path));
            }

            return Path.GetFullPath(path);
        }

        /// <summary>PID of a running gta-vc.exe process, or null when the game is closed.</summary>
        public static int? FindRunningGamePid()
        {
            foreach (Process process in GameInstall.GetRunningProcesses())
            {
                try
                {
                    using (process)
                    {
                        if (!process.HasExited)
                            return process.Id;
                    }
                }
                catch (Exception)
                {
                    try { process.Dispose(); } catch { }
                }
            }
            return null;
        }

        /// <summary>Folder of the running gta-vc.exe when its path is readable.</summary>
        public static string FindRunningGameRoot()
        {
            foreach (Process process in GameInstall.GetRunningProcesses())
            {
                try
                {
                    using (process)
                    {
                        if (process.HasExited)
                            continue;
                        string file = process.MainModule != null ? process.MainModule.FileName : null;
                        if (!string.IsNullOrEmpty(file) && File.Exists(file))
                            return Path.GetDirectoryName(file);
                    }
                }
                catch (Exception)
                {
                    try { process.Dispose(); } catch { }
                }
            }
            return null;
        }

        /// <summary>Builds the ProcessStartInfo used to open the viewer.</summary>
        public static ProcessStartInfo StartInfo(string executable, int? pid = null)
        {
            if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
            {
                throw new StudioException(Localization.M(
                    "No existe el ejecutable de DevConsole: {0}",
                    "The DevConsole executable does not exist: {0}", executable));
            }

            var info = new ProcessStartInfo
            {
                FileName = Path.GetFullPath(executable),
                Arguments = pid.HasValue && pid.Value > 0
                    ? "--pid " + pid.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : string.Empty,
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
            }
            return info;
        }

        /// <summary>Starts the viewer; <paramref name="starter"/> is for tests.</summary>
        public static void Launch(string executable, int? pid = null, Action<ProcessStartInfo> starter = null)
        {
            ProcessStartInfo info = StartInfo(executable, pid);
            try
            {
                (starter ?? (psi => Process.Start(psi)))(info);
            }
            catch (Exception ex) when (!(ex is StudioException))
            {
                throw new StudioException(Localization.M(
                    "No se pudo abrir DevConsole ('{0}'): {1}",
                    "Could not open DevConsole ('{0}'): {1}", info.FileName, ex.Message), ex);
            }
        }

        /// <summary>Finds and opens the viewer for the game (or a running game) and returns the exe path.</summary>
        public static string Open(string gameRoot = null, string baseDirectory = null,
            string configuredPath = null, Action<ProcessStartInfo> starter = null)
        {
            string executable = FindExecutable(configuredPath, gameRoot, baseDirectory);
            int? pid = FindRunningGamePid();
            Launch(executable, pid, starter);
            return executable;
        }

        private static string NormalizeGameRoot(string gameRoot)
        {
            if (string.IsNullOrWhiteSpace(gameRoot))
                return null;
            try
            {
                string full = Path.GetFullPath(gameRoot.Trim().Trim('"')).TrimEnd('\\', '/');
                if (File.Exists(Path.Combine(full, GameInstall.ExecutableName)))
                    return full;
                string name = Path.GetFileName(full);
                string parent = Path.GetDirectoryName(full);
                if (string.Equals(name, GameInstall.PluginsFolderName, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrEmpty(parent)
                    && File.Exists(Path.Combine(parent, GameInstall.ExecutableName)))
                    return parent;
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static IEnumerable<string> NextToStudioCandidates(string baseDirectory)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
                yield break;
            yield return Path.Combine(baseDirectory, ExecutableName);
            yield return Path.Combine(baseDirectory, FolderName, ExecutableName);
        }

        private static string FindSiblingSetupFolder(string startDirectory)
        {
            if (string.IsNullOrWhiteSpace(startDirectory))
                return null;

            try
            {
                DirectoryInfo directory = new DirectoryInfo(Path.GetFullPath(startDirectory));
                for (int level = 0; level < 3 && directory != null; level++, directory = directory.Parent)
                {
                    DirectoryInfo parent = directory.Parent;
                    if (parent == null)
                        break;

                    var found = new List<string>();
                    foreach (DirectoryInfo child in parent.GetDirectories(SetupFolderPrefix + "*"))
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
                // An unreadable parent folder just means there is no sibling DevConsole here.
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
                        string candidate = Path.Combine(directory.FullName,
                            "tools", "DevConsole", "GTABridge.DevConsole", "bin", configuration, ExecutableName);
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
    }
}
