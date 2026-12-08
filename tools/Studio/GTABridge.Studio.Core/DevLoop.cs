using System;
using System.Diagnostics;
using System.IO;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Opens the project's <c>dev.ps1</c> in a real console: it watches sources, builds with
    /// Deploy and relaunches the game. Ctrl+C works because it is a Windows console.
    /// </summary>
    public static class DevLoop
    {
        public const string ScriptName = "dev.ps1";

        public static string ResolveScript(string projectDirectory)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory) || !Directory.Exists(projectDirectory))
            {
                throw new StudioException(Localization.M(
                    "No existe la carpeta del proyecto: {0}",
                    "The project folder does not exist: {0}", projectDirectory));
            }

            string script = Path.Combine(projectDirectory, ScriptName);
            if (!File.Exists(script))
            {
                throw new StudioException(Localization.M(
                    "El proyecto no tiene {0}. Usa Compilar/Desplegar o copia el " +
                    "script desde la plantilla gtabridge-plugin.",
                    "The project has no {0}. Use Build/Deploy or copy the script from the " +
                    "gtabridge-plugin template.", ScriptName));
            }

            return script;
        }

        public static ProcessStartInfo StartInfo(string projectDirectory)
        {
            string script = ResolveScript(projectDirectory);
            return new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoLogo -NoProfile -NoExit -ExecutionPolicy Bypass -File " + Quote(script),
                WorkingDirectory = projectDirectory,
                UseShellExecute = true
            };
        }

        /// <summary>
        /// Launches the console. <paramref name="starter"/> allows testing without opening windows.
        /// </summary>
        public static void Launch(string projectDirectory, Action<ProcessStartInfo> starter = null)
        {
            ProcessStartInfo info = StartInfo(projectDirectory);
            try
            {
                (starter ?? (psi => Process.Start(psi)))(info);
            }
            catch (Exception ex) when (!(ex is StudioException))
            {
                throw new StudioException(
                    "No se pudo abrir el Dev loop ('" + info.FileName + "'): " + ex.Message, ex);
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }
}
