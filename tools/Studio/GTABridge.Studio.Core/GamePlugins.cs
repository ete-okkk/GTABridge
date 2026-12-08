using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GTABridge.Studio.Core
{
    /// <summary>Plugin deployed in <c>&lt;game&gt;\GTABridge</c> (enabled or renamed to .disabled).</summary>
    public sealed class DeployedPlugin
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string DisplayName { get; set; }
        public bool Enabled { get; set; }
        public long Size { get; set; }
        public DateTime LastWriteUtc { get; set; }

        /// <summary>Path the file will have when enabling or disabling it.</summary>
        public string ToggleTargetPath
        {
            get
            {
                return Enabled
                    ? FullPath + DeployedPlugins.DisabledSuffix
                    : FullPath.Substring(0, FullPath.Length - DeployedPlugins.DisabledSuffix.Length);
            }
        }
    }

    /// <summary>
    /// Catalog of deployed plugins. The loader only reads <c>*.net.dll</c>; disabling means
    /// renaming to <c>X.net.dll.disabled</c>, without touching the contents.
    /// </summary>
    public static class DeployedPlugins
    {
        public const string DisabledSuffix = ".disabled";
        public const string EnabledPattern = "*.net.dll";
        public const string DisabledPattern = "*.net.dll.disabled";

        public static IReadOnlyList<DeployedPlugin> Read(string pluginsFolder)
        {
            if (string.IsNullOrWhiteSpace(pluginsFolder))
                return Array.Empty<DeployedPlugin>();

            if (!Directory.Exists(pluginsFolder))
                return Array.Empty<DeployedPlugin>();

            string[] files;
            try
            {
                files = Directory.GetFiles(pluginsFolder);
            }
            catch (Exception ex)
            {
                throw new StudioException(Localization.M(
                    "No se puede leer la carpeta de plugins '{0}': {1}",
                    "Could not read the plugins folder '{0}': {1}",
                    pluginsFolder, ex.Message), ex);
            }

            var result = new List<DeployedPlugin>();
            foreach (string path in files)
            {
                DeployedPlugin plugin = TryCreate(path);
                if (plugin != null)
                    result.Add(plugin);
            }

            return result
                .OrderByDescending(p => p.Enabled)
                .ThenBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Renames the plugin to the opposite state and returns the new descriptor.</summary>
        public static DeployedPlugin Toggle(DeployedPlugin plugin)
        {
            if (plugin == null)
                throw new ArgumentNullException(nameof(plugin));

            if (!File.Exists(plugin.FullPath))
                throw new StudioException(Localization.M(
                    "El plugin ya no existe: {0}", "The plugin no longer exists: {0}", plugin.FullPath));

            string target = plugin.ToggleTargetPath;
            if (File.Exists(target))
                throw new StudioException(Localization.M(
                    "Ya existe '{0}'; resuelvelo a mano.",
                    "'{0}' already exists; resolve it by hand.", target));

            try
            {
                File.Move(plugin.FullPath, target);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new StudioException(Localization.M(
                    "No se puede renombrar '{0}'. Cierra GTA Vice City y comprueba los permisos: {1}",
                    "Could not rename '{0}'. Close GTA Vice City and check the permissions: {1}",
                    plugin.FileName, ex.Message), ex);
            }
            catch (IOException ex)
            {
                throw new StudioException(Localization.M(
                    "No se puede renombrar '{0}'. Puede estar abierto por el juego: {1}",
                    "Could not rename '{0}'. It may be open in the game: {1}",
                    plugin.FileName, ex.Message), ex);
            }

            DeployedPlugin toggled = TryCreate(target);
            if (toggled != null)
                return toggled;

            // This should not happen, but a null handle is not left if the file is odd.
            return new DeployedPlugin
            {
                FileName = Path.GetFileName(target),
                FullPath = target,
                DisplayName = PluginNaming.DisplayNameFromAssembly(
                    Path.GetFileName(target).Substring(0,
                        Path.GetFileName(target).Length - DisabledSuffix.Length)),
                Enabled = !plugin.Enabled,
                Size = plugin.Size,
                LastWriteUtc = plugin.LastWriteUtc
            };
        }

        internal static DeployedPlugin TryCreate(string path)
        {
            string fileName = Path.GetFileName(path);
            bool enabled;
            string baseName;

            if (fileName.EndsWith(DisabledSuffix, StringComparison.OrdinalIgnoreCase))
            {
                enabled = false;
                baseName = fileName.Substring(0, fileName.Length - DisabledSuffix.Length);
            }
            else
            {
                enabled = true;
                baseName = fileName;
            }

            if (!baseName.EndsWith(".net.dll", StringComparison.OrdinalIgnoreCase))
                return null;

            string assemblyName = baseName.Substring(0, baseName.Length - ".dll".Length);

            long size = 0;
            DateTime modified = DateTime.MinValue;
            try
            {
                var info = new FileInfo(path);
                size = info.Length;
                modified = info.LastWriteTimeUtc;
            }
            catch (IOException)
            {
                // The file may disappear between the listing and the read.
            }

            return new DeployedPlugin
            {
                FileName = fileName,
                FullPath = path,
                DisplayName = PluginNaming.DisplayNameFromAssembly(assemblyName),
                Enabled = enabled,
                Size = size,
                LastWriteUtc = modified
            };
        }
    }
}
