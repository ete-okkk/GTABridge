using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GTABridge.Studio.Core
{
    public sealed class GameLocation
    {
        public GameLocation(string gameRoot, string pluginsFolder, string executablePath, long executableSize)
        {
            GameRoot = gameRoot;
            PluginsFolder = pluginsFolder;
            ExecutablePath = executablePath;
            ExecutableSize = executableSize;
        }

        public string GameRoot { get; }
        public string PluginsFolder { get; }
        public string ExecutablePath { get; }
        public long ExecutableSize { get; }

        public bool HasExpectedSize
        {
            get { return ExecutableSize == GameInstall.ExpectedExeSize; }
        }
    }

    public sealed class WriteProbeResult
    {
        public WriteProbeResult(bool canWrite, string error)
        {
            CanWrite = canWrite;
            Error = error;
        }

        public bool CanWrite { get; }
        public string Error { get; }

        public bool NeedsElevation
        {
            get { return !CanWrite && Error != null; }
        }
    }

    /// <summary>Localizacion del juego, permisos de la carpeta de plugins y ciclo del proceso.</summary>
    public static class GameInstall
    {
        public const string ExecutableName = "gta-vc.exe";
        public const string ProcessName = "gta-vc";
        public const string PluginsFolderName = "GTABridge";

        /// <summary>Tamano exacto de GTA Vice City 1.0 EN.</summary>
        public const long ExpectedExeSize = 3088896;

        public static GameLocation Resolve(string selectedFolder)
        {
            if (string.IsNullOrWhiteSpace(selectedFolder))
                throw new StudioException(Localization.M(
                    "Falta la carpeta de GTA Vice City.",
                    "Missing the GTA Vice City folder."));

            string full;
            try
            {
                full = Path.GetFullPath(selectedFolder.Trim().Trim('"')).TrimEnd('\\', '/');
            }
            catch (Exception ex)
            {
                throw new StudioException(Localization.M(
                    "La ruta del juego no es valida: {0}",
                    "The game path is not valid: {0}", ex.Message), ex);
            }

            string exe = Path.Combine(full, ExecutableName);
            string root;

            if (File.Exists(exe))
            {
                root = full;
            }
            else
            {
                string parent = Path.GetDirectoryName(full);
                bool looksLikePluginsFolder = string.Equals(
                    Path.GetFileName(full), PluginsFolderName, StringComparison.OrdinalIgnoreCase);

                if (!looksLikePluginsFolder || string.IsNullOrEmpty(parent)
                    || !File.Exists(Path.Combine(parent, ExecutableName)))
                {
                    throw new StudioException(Localization.M(
                        "No encuentro {0} en '{1}'. Elige la carpeta del juego " +
                        "(la que contiene gta-vc.exe) o su subcarpeta {2}.",
                        "Could not find {0} in '{1}'. Choose the game folder " +
                        "(the one containing gta-vc.exe) or its {2} subfolder.",
                        ExecutableName, full, PluginsFolderName));
                }

                root = parent;
                exe = Path.Combine(root, ExecutableName);
            }

            long size = 0;
            try
            {
                size = new FileInfo(exe).Length;
            }
            catch (IOException)
            {
            }

            return new GameLocation(
                root, Path.Combine(root, PluginsFolderName), exe, size);
        }

        public static WriteProbeResult ProbeWrite(string pluginsFolder)
        {
            if (string.IsNullOrWhiteSpace(pluginsFolder))
                return new WriteProbeResult(false, Localization.M(
                    "No hay carpeta de plugins.", "There is no plugins folder."));

            string probe = null;
            try
            {
                Directory.CreateDirectory(pluginsFolder);
                probe = Path.Combine(pluginsFolder, ".studio-write-" + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(probe, "GTABridge Studio");
                return new WriteProbeResult(true, null);
            }
            catch (UnauthorizedAccessException ex)
            {
                return new WriteProbeResult(false, Localization.M(
                    "No se puede escribir en '{0}' sin administrador: {1}",
                    "Cannot write to '{0}' without administrator rights: {1}",
                    pluginsFolder, ex.Message));
            }
            catch (IOException ex)
            {
                return new WriteProbeResult(false, Localization.M(
                    "No se puede escribir en '{0}': {1}",
                    "Cannot write to '{0}': {1}", pluginsFolder, ex.Message));
            }
            catch (Exception ex)
            {
                return new WriteProbeResult(false, Localization.M(
                    "No se puede preparar '{0}': {1}",
                    "Cannot prepare '{0}': {1}", pluginsFolder, ex.Message));
            }
            finally
            {
                if (probe != null)
                {
                    try
                    {
                        if (File.Exists(probe))
                            File.Delete(probe);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        /// <summary>Ruta del .dll del plugin en la carpeta de plugins (asumiendo nombre X.net.dll).</summary>
        public static string DeployedPluginPath(string pluginsFolder, string assemblyName)
        {
            if (string.IsNullOrWhiteSpace(pluginsFolder))
                return null;
            return Path.Combine(pluginsFolder, assemblyName + ".dll");
        }

        public static IReadOnlyList<Process> GetRunningProcesses()
        {
            return Process.GetProcessesByName(ProcessName);
        }

        public static bool IsRunning()
        {
            return GetRunningProcesses().Count > 0;
        }

        /// <summary>Cierra el juego con CloseMainWindow, espera y, si no cede, mata el proceso.</summary>
        public static IReadOnlyList<int> CloseGame(TimeSpan timeout)
        {
            var closed = new List<int>();
            foreach (Process process in GetRunningProcesses())
            {
                using (process)
                {
                    try
                    {
                        closed.Add(process.Id);
                        process.CloseMainWindow();
                        if (!process.WaitForExit((int)Math.Max(1000, timeout.TotalMilliseconds)))
                            process.Kill(true);

                        process.WaitForExit(3000);
                    }
                    catch (Exception)
                    {
                        try
                        {
                            process.Kill(true);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
            }
            return closed;
        }

        public static Process Launch(GameLocation location, bool showConsole)
        {
            if (location == null)
                throw new ArgumentNullException(nameof(location));
            if (!File.Exists(location.ExecutablePath))
                throw new StudioException(Localization.M(
                    "No existe '{0}'.", "'{0}' does not exist.", location.ExecutablePath));

            var startInfo = new ProcessStartInfo
            {
                FileName = location.ExecutablePath,
                WorkingDirectory = location.GameRoot,
                UseShellExecute = false
            };
            startInfo.Environment["GTABRIDGE_CONSOLE"] = showConsole ? "1" : "0";
            return Process.Start(startInfo);
        }

        public static string DescribeSize(GameLocation location)
        {
            if (location.HasExpectedSize)
            {
                return Localization.M(
                    "gta-vc.exe con el tamano esperado de VC 1.0 EN",
                    "gta-vc.exe with the expected VC 1.0 EN size");
            }

            return Localization.M(
                "aviso: gta-vc.exe mide {0} bytes y no {1}; puede no ser 1.0 EN " +
                "(el SDK lo confirmara en el log).",
                "warning: gta-vc.exe is {0} bytes, not {1}; it may not be 1.0 EN " +
                "(the SDK will confirm it in the log).",
                location.ExecutableSize, ExpectedExeSize);
        }
    }
}
