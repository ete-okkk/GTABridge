using System;
using System.Diagnostics;
using System.IO;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Abre el <c>dev.ps1</c> del proyecto en una consola real: vigila fuentes, compila con
    /// Deploy y relanza el juego. Ctrl+C funciona porque es una consola de Windows.
    /// </summary>
    public static class DevLoop
    {
        public const string ScriptName = "dev.ps1";

        public static string ResolveScript(string projectDirectory)
        {
            if (string.IsNullOrWhiteSpace(projectDirectory) || !Directory.Exists(projectDirectory))
                throw new StudioException("No existe la carpeta del proyecto: " + projectDirectory);

            string script = Path.Combine(projectDirectory, ScriptName);
            if (!File.Exists(script))
            {
                throw new StudioException(
                    "El proyecto no tiene " + ScriptName + ". Usa Compilar/Desplegar o copia el " +
                    "script desde la plantilla gtabridge-plugin.");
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
        /// Lanza la consola. <paramref name="starter"/> permite testear sin abrir ventanas.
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
