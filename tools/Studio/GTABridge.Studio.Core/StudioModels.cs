using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace GTABridge.Studio.Core
{
    /// <summary>Studio business error (message intended for the end user).</summary>
    public sealed class StudioException : Exception
    {
        public StudioException(string message) : base(message) { }

        public StudioException(string message, Exception inner) : base(message, inner) { }

        /// <summary>True if the action can only continue with administrator permissions.</summary>
        public bool NeedsElevation { get; set; }
    }

    public enum EditorKind
    {
        Auto = 0,
        VsCode = 1,
        VisualStudio = 2,
        Explorer = 3,
        Zed = 4,

        /// <summary>Custom executable: only opened with <see cref="StudioSettings.EditorPath"/>.</summary>
        Custom = 5
    }

    /// <summary>Base of the <c>Plugin.cs</c> the wizard writes for the "empty" sample.</summary>
    public enum PluginBaseKind
    {
        /// <summary><c>VCPlugin, IPlugin</c> class with <c>OnTick</c>/<c>OnDraw</c>/<c>Shutdown</c>.</summary>
        Plugin = 0,

        /// <summary><c>Script</c> class: <c>Main</c> is a coroutine with <c>Wait</c>.</summary>
        Script = 1
    }

    public sealed class StudioSettings
    {
        public string DefaultGameFolder { get; set; } = string.Empty;
        public EditorKind Editor { get; set; } = EditorKind.Auto;

        /// <summary>
        /// Path to the editor's executable (optional). If it is empty, VS Code, Visual
        /// Studio or Zed is detected on the system; for <see cref="EditorKind.Custom"/> it is required.
        /// </summary>
        public string EditorPath { get; set; } = string.Empty;

        /// <summary>
        /// Path to <c>GTABridge.Designer.exe</c> (optional). If it is empty, the designer is looked
        /// for next to Studio, in a <c>Designer</c> folder and on the PATH.
        /// </summary>
        public string DesignerPath { get; set; } = string.Empty;

        public bool ShowConsole { get; set; }
        public List<string> LastKnownVersions { get; set; } = new List<string>();

        /// <summary>Window appearance. Applied on startup and when Settings are saved.</summary>
        public StudioTheme Theme { get; set; } = StudioTheme.Light;

        /// <summary>UI language. Applied on startup and when Settings are saved.</summary>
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

        /// <summary>Normalizes null lists that a hand-edited JSON may leave behind.</summary>
        public void Normalize()
        {
            if (Settings == null)
                Settings = new StudioSettings();
            if (Settings.EditorPath == null)
                Settings.EditorPath = string.Empty;
            if (Settings.DesignerPath == null)
                Settings.DesignerPath = string.Empty;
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

    /// <summary>Plugin creation request (wizard and headless mode).</summary>
    public sealed class CreatePluginRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;

        /// <summary>Parent folder; the project is created in <c>&lt;parent&gt;\&lt;Name&gt;</c>.</summary>
        public string ParentDirectory { get; set; } = string.Empty;

        /// <summary>Game root (where gta-vc.exe is) or the plugins folder itself.</summary>
        public string GameFolder { get; set; } = string.Empty;

        /// <summary>Exact version, <c>1.*</c>, or empty/null for the latest 1.*.</summary>
        public string VersionSpec { get; set; } = string.Empty;

        /// <summary>
        /// Gallery sample that replaces <c>Plugin.cs</c> (empty or "empty" = template
        /// as-is). See <see cref="Samples"/>.
        /// </summary>
        public string SampleId { get; set; } = string.Empty;

        /// <summary>
        /// Base of the <c>Plugin.cs</c> when the sample is <see cref="Samples.Empty"/> (or when there
        /// is no sample and the skeleton is requested): <c>Plugin</c> (<c>VCPlugin, IPlugin</c>) or
        /// <c>Script</c>. The mission/vehicle/HUD samples are already <c>Script</c>.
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
                throw new StudioException(Localization.M(
                    "El nombre '{0}' no es valido: usa letras, digitos, '_' o '.' y empieza por letra o '_'.",
                    "The name '{0}' is not valid: use letters, digits, '_' or '.' and start with a letter or '_'.",
                    Name));
            }

            if (PluginNaming.IsReserved(Name))
            {
                throw new StudioException(Localization.M(
                    "'GTABridge' es un nombre reservado para el SDK; elige otro.",
                    "'GTABridge' is a name reserved for the SDK; choose another one."));
            }

            if (string.IsNullOrWhiteSpace(ParentDirectory))
            {
                throw new StudioException(Localization.M(
                    "Falta la carpeta padre donde crear el proyecto.",
                    "Missing the parent folder where the project will be created."));
            }

            if (!Path.IsPathRooted(ParentDirectory))
            {
                throw new StudioException(Localization.M(
                    "La carpeta padre debe ser una ruta absoluta.",
                    "The parent folder must be an absolute path."));
            }

            if (string.IsNullOrWhiteSpace(GameFolder))
            {
                throw new StudioException(Localization.M(
                    "Falta la carpeta de GTA Vice City.",
                    "Missing the GTA Vice City folder."));
            }

            if (!string.IsNullOrWhiteSpace(VersionSpec)
                && !PackageVersions.IsValidSpec(VersionSpec.Trim()))
            {
                throw new StudioException(Localization.M(
                    "La version '{0}' no es valida. Usa '1.*' o una version como 1.0.1.",
                    "The version '{0}' is not valid. Use '1.*' or a version like 1.0.1.", VersionSpec));
            }

            if (!string.IsNullOrWhiteSpace(SampleId) && !Samples.IsKnown(SampleId.Trim()))
            {
                throw new StudioException(Localization.M(
                    "El ejemplo '{0}' no existe en la galeria.",
                    "The sample '{0}' does not exist in the gallery.", SampleId));
            }

            if (!Enum.IsDefined(typeof(PluginBaseKind), BaseKind))
            {
                throw new StudioException(Localization.M(
                    "La base del plugin '{0}' no es valida. Usa 'plugin' o 'script'.",
                    "The plugin base '{0}' is not valid. Use 'plugin' or 'script'.", BaseKind));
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

        /// <summary>Visible name: the plugin assembly ends in <c>.net</c>.</summary>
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
