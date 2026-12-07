using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace GTABridge.Studio.Core
{
    /// <summary>Error de negocio de Studio (mensaje pensado para el usuario final).</summary>
    public sealed class StudioException : Exception
    {
        public StudioException(string message) : base(message) { }

        public StudioException(string message, Exception inner) : base(message, inner) { }

        /// <summary>True si la accion solo puede continuar con permisos de administrador.</summary>
        public bool NeedsElevation { get; set; }
    }

    public enum EditorKind
    {
        Auto = 0,
        VsCode = 1,
        VisualStudio = 2,
        Explorer = 3,
        Zed = 4,

        /// <summary>Ejecutable propio: solo se abre con <see cref="StudioSettings.EditorPath"/>.</summary>
        Custom = 5
    }

    /// <summary>Base de <c>Plugin.cs</c> que escribe el asistente para el ejemplo "vacío".</summary>
    public enum PluginBaseKind
    {
        /// <summary>Clase <c>VCPlugin, IPlugin</c> con <c>OnTick</c>/<c>OnDraw</c>/<c>Shutdown</c>.</summary>
        Plugin = 0,

        /// <summary>Clase <c>Script</c>: <c>Main</c> es una corrutina con <c>Wait</c>.</summary>
        Script = 1
    }

    public sealed class StudioSettings
    {
        public string DefaultGameFolder { get; set; } = string.Empty;
        public EditorKind Editor { get; set; } = EditorKind.Auto;

        /// <summary>
        /// Ruta del ejecutable del editor (opcional). Si está vacía se detecta VS Code, Visual
        /// Studio o Zed en el sistema; para <see cref="EditorKind.Custom"/> es obligatoria.
        /// </summary>
        public string EditorPath { get; set; } = string.Empty;

        public bool ShowConsole { get; set; }
        public List<string> LastKnownVersions { get; set; } = new List<string>();

        /// <summary>Apariencia de la ventana. Se aplica al arrancar y al guardar Ajustes.</summary>
        public StudioTheme Theme { get; set; } = StudioTheme.Light;

        /// <summary>Idioma de la interfaz. Se aplica al arrancar y al guardar Ajustes.</summary>
        public StudioLanguage Language { get; set; } = StudioLanguage.Spanish;
    }

    public sealed class ProjectEntry
    {
        public string Name { get; set; } = string.Empty;
        public string CsprojPath { get; set; } = string.Empty;
        public DateTimeOffset AddedUtc { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? LastBuildUtc { get; set; }
    }

    public sealed class StudioState
    {
        public StudioSettings Settings { get; set; } = new StudioSettings();
        public List<ProjectEntry> Projects { get; set; } = new List<ProjectEntry>();

        /// <summary>Normaliza listas nulas que puede dejar un JSON editado a mano.</summary>
        public void Normalize()
        {
            if (Settings == null)
                Settings = new StudioSettings();
            if (Settings.EditorPath == null)
                Settings.EditorPath = string.Empty;
            if (Settings.LastKnownVersions == null)
                Settings.LastKnownVersions = new List<string>();
            if (!Enum.IsDefined(typeof(StudioTheme), Settings.Theme))
                Settings.Theme = StudioTheme.Light;
            if (!Enum.IsDefined(typeof(StudioLanguage), Settings.Language))
                Settings.Language = StudioLanguage.Spanish;
            if (Projects == null)
                Projects = new List<ProjectEntry>();
            Projects.RemoveAll(p => p == null);
        }
    }

    /// <summary>Peticion de creacion de un plugin (asistente y modo headless).</summary>
    public sealed class CreatePluginRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;

        /// <summary>Carpeta padre; el proyecto se crea en <c>&lt;padre&gt;\&lt;Nombre&gt;</c>.</summary>
        public string ParentDirectory { get; set; } = string.Empty;

        /// <summary>Raiz del juego (donde esta gta-vc.exe) o la propia carpeta de plugins.</summary>
        public string GameFolder { get; set; } = string.Empty;

        /// <summary>Version exacta, <c>1.*</c> o vacio/null para la ultima 1.*.</summary>
        public string VersionSpec { get; set; } = string.Empty;

        /// <summary>
        /// Ejemplo de la galeria que sustituye <c>Plugin.cs</c> (vacio o "empty" = plantilla
        /// tal cual). Ver <see cref="Samples"/>.
        /// </summary>
        public string SampleId { get; set; } = string.Empty;

        /// <summary>
        /// Base del <c>Plugin.cs</c> cuando el ejemplo es <see cref="Samples.Empty"/> (o cuando no
        /// hay ejemplo y se pide el esqueleto): <c>Plugin</c> (<c>VCPlugin, IPlugin</c>) o
        /// <c>Script</c>. Los ejemplos de mision/vehiculo/HUD ya son <c>Script</c>.
        /// </summary>
        public PluginBaseKind BaseKind { get; set; } = PluginBaseKind.Plugin;

        [JsonIgnore]
        public bool UsesLatestVersion
        {
            get
            {
                return string.IsNullOrWhiteSpace(VersionSpec)
                    || string.Equals(VersionSpec.Trim(), "1.*", StringComparison.Ordinal);
            }
        }

        [JsonIgnore]
        public string EffectiveVersionSpec
        {
            get { return UsesLatestVersion ? "1.*" : VersionSpec.Trim(); }
        }

        [JsonIgnore]
        public string TargetDirectory
        {
            get { return Path.Combine(Path.GetFullPath(ParentDirectory), Name); }
        }

        public void Validate()
        {
            if (!PluginNaming.IsValidName(Name))
            {
                throw new StudioException(
                    "El nombre '" + Name + "' no es valido: usa letras, digitos, '_' o '.' y empieza por letra o '_'.");
            }

            if (PluginNaming.IsReserved(Name))
                throw new StudioException("'GTABridge' es un nombre reservado para el SDK; elige otro.");

            if (string.IsNullOrWhiteSpace(ParentDirectory))
                throw new StudioException("Falta la carpeta padre donde crear el proyecto.");

            if (!Path.IsPathRooted(ParentDirectory))
                throw new StudioException("La carpeta padre debe ser una ruta absoluta.");

            if (string.IsNullOrWhiteSpace(GameFolder))
                throw new StudioException("Falta la carpeta de GTA Vice City.");

            if (!string.IsNullOrWhiteSpace(VersionSpec)
                && !PackageVersions.IsValidSpec(VersionSpec.Trim()))
            {
                throw new StudioException(
                    "La version '" + VersionSpec + "' no es valida. Usa '1.*' o una version como 1.0.1.");
            }

            if (!string.IsNullOrWhiteSpace(SampleId) && !Samples.IsKnown(SampleId.Trim()))
            {
                throw new StudioException("El ejemplo '" + SampleId + "' no existe en la galeria.");
            }

            if (!Enum.IsDefined(typeof(PluginBaseKind), BaseKind))
            {
                throw new StudioException(
                    "La base del plugin '" + BaseKind + "' no es valida. Usa 'plugin' o 'script'.");
            }
        }
    }

    public sealed class CreatePluginResult
    {
        public string ProjectName { get; set; }
        public string CsprojPath { get; set; }
        public string ProjectDirectory { get; set; }
        public string PinnedVersion { get; set; }
        public string ResolvedVersion { get; set; }
        public string PluginsFolder { get; set; }
        public TimeSpan Duration { get; set; }
        public List<string> Warnings { get; } = new List<string>();
    }

    public static class PluginNaming
    {
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            char first = name[0];
            if (!(char.IsLetter(first) && first < 128) && first != '_')
                return false;

            foreach (char c in name)
            {
                bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '.';
                if (!ok)
                    return false;
            }

            return true;
        }

        public static bool IsReserved(string name)
        {
            return string.Equals(name, "GTABridge", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Nombre visible: el assembly del plugin termina en <c>.net</c>.</summary>
        public static string DisplayNameFromAssembly(string assemblyName)
        {
            if (string.IsNullOrEmpty(assemblyName))
                return string.Empty;

            return assemblyName.EndsWith(".net", StringComparison.OrdinalIgnoreCase)
                ? assemblyName.Substring(0, assemblyName.Length - 4)
                : assemblyName;
        }
    }
}
