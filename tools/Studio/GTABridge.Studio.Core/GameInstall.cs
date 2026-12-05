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
                throw new StudioException("Falta la carpeta de GTA Vice City.");

            string full;
            try
            {
                full = Path.GetFullPath(selectedFolder.Trim().Trim('"')).TrimEnd('\\', '/');
            }
            catch (Exception ex)
            {
                throw new StudioException("La ruta del juego no es valida: " + ex.Message, ex);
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
                    throw new StudioException(
                        "No encuentro " + ExecutableName + " en '" + full + "'. Elige la carpeta del juego " +
                        "(la que contiene gta-vc.exe) o su subcarpeta " + PluginsFolderName + ".");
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
                return new WriteProbeResult(false, "No hay carpeta de plugins.");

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
                return new WriteProbeResult(false,
                    "No se puede escribir en '" + pluginsFolder + "' sin administrador: " + ex.Message);
            }
            catch (IOException ex)
            {
                return new WriteProbeResult(false,
                    "No se puede escribir en '" + pluginsFolder + "': " + ex.Message);
            }
            catch (Exception ex)
            {
                return new WriteProbeResult(false,
                    "No se puede preparar '" + pluginsFolder + "': " + ex.Message);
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
                throw new StudioException("No existe '" + location.ExecutablePath + "'.");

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
                return "gta-vc.exe con el tamano esperado de VC 1.0 EN";

            return "aviso: gta-vc.exe mide " + location.ExecutableSize +
                " bytes y no " + ExpectedExeSize + "; puede no ser 1.0 EN (el SDK lo confirmara en el log).";
        }
    }
}
