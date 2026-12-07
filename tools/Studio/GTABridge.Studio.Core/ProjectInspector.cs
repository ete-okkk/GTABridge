using System;
using System.IO;

namespace GTABridge.Studio.Core
{
    public sealed class ProjectDetails
    {
        public string Name { get; set; }
        public string CsprojPath { get; set; }
        public string ProjectDirectory { get; set; }
        public string AssemblyName { get; set; }
        public string PinnedVersion { get; set; }
        public string PluginsFolder { get; set; }
        public string DeployedDllPath { get; set; }
        public bool IsDeployed { get; set; }
    }

    /// <summary>Lee del disco lo que la lista muestra; no guarda estado.</summary>
    public static class ProjectInspector
    {
        /// <summary>
        /// Acepta un .csproj o una carpeta. Con una carpeta exige un unico .csproj en el primer
        /// nivel (no se escanea el disco en segundo plano, docs/studio.md §9).
        /// </summary>
        public static string ResolveCsproj(string fileOrDirectory)
        {
            if (string.IsNullOrWhiteSpace(fileOrDirectory))
                throw new StudioException(Localization.M(
                    "Falta la ruta del proyecto o de su carpeta.",
                    "Missing the project path or its folder."));

            string full;
            try
            {
                full = Path.GetFullPath(fileOrDirectory.Trim().Trim('"'));
            }
            catch (Exception ex)
            {
                throw new StudioException(Localization.M(
                    "La ruta del proyecto no es valida: {0}",
                    "The project path is not valid: {0}", ex.Message), ex);
            }

            if (Directory.Exists(full))
            {
                string[] files;
                try
                {
                    files = Directory.GetFiles(full, "*.csproj", SearchOption.TopDirectoryOnly);
                }
                catch (Exception ex)
                {
                    throw new StudioException(Localization.M(
                        "No se puede leer '{0}': {1}", "Could not read '{0}': {1}", full, ex.Message), ex);
                }

                if (files.Length == 0)
                    throw new StudioException(Localization.M(
                        "No hay ningun .csproj en '{0}'.", "There is no .csproj in '{0}'.", full));
                if (files.Length > 1)
                    throw new StudioException(Localization.M(
                        "Hay varios .csproj en '{0}'. Elige el archivo concreto.",
                        "There are several .csproj files in '{0}'. Choose the specific file.", full));

                return files[0];
            }

            if (!File.Exists(full))
                throw new StudioException(Localization.M(
                    "No existe el proyecto '{0}'.", "The project '{0}' does not exist.", full));

            if (!full.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                throw new StudioException(Localization.M(
                    "'{0}' no es un archivo .csproj.", "'{0}' is not a .csproj file.", full));

            return full;
        }

        public static ProjectDetails Inspect(string csprojPath, StudioSettings settings)
        {
            string full = ResolveCsproj(csprojPath);
            string directory = Path.GetDirectoryName(full);
            string assemblyName = CsprojPatcher.ReadAssemblyName(full);
            if (string.IsNullOrEmpty(assemblyName))
                assemblyName = Path.GetFileNameWithoutExtension(full);

            string pluginsFolder = null;
            try
            {
                pluginsFolder = LocalProps.Read(directory);
            }
            catch (StudioException)
            {
                // Un local.props roto no debe impedir listar el proyecto; se muestra sin ruta.
            }

            if (string.IsNullOrEmpty(pluginsFolder) && settings != null
                && !string.IsNullOrWhiteSpace(settings.DefaultGameFolder))
            {
                try
                {
                    pluginsFolder = GameInstall.Resolve(settings.DefaultGameFolder).PluginsFolder;
                }
                catch (StudioException)
                {
                }
            }

            string deployed = string.IsNullOrEmpty(pluginsFolder)
                ? null
                : GameInstall.DeployedPluginPath(pluginsFolder, assemblyName);

            return new ProjectDetails
            {
                Name = string.IsNullOrEmpty(PluginNaming.DisplayNameFromAssembly(assemblyName))
                    ? Path.GetFileNameWithoutExtension(full)
                    : PluginNaming.DisplayNameFromAssembly(assemblyName),
                CsprojPath = full,
                ProjectDirectory = directory,
                AssemblyName = assemblyName,
                PinnedVersion = CsprojPatcher.ReadPinnedVersion(full),
                PluginsFolder = pluginsFolder,
                DeployedDllPath = deployed,
                IsDeployed = deployed != null && File.Exists(deployed)
            };
        }

        public static ProjectEntry ToEntry(ProjectDetails details)
        {
            return new ProjectEntry
            {
                Name = details.Name,
                CsprojPath = details.CsprojPath,
                AddedUtc = DateTimeOffset.UtcNow
            };
        }
    }
}
