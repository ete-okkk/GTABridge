using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GTABridge.Studio.Core
{
    /// <summary>Rutas de datos del usuario. La raiz se inyecta en tests.</summary>
    public sealed class StudioPaths
    {
        public StudioPaths(string root = null)
        {
            Root = root ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GTABridge", "Studio");
        }

        public string Root { get; }

        public string StateFile { get { return Path.Combine(Root, "projects.json"); } }
        public string VersionCacheFile { get { return Path.Combine(Root, "versions-gtabridge.vc.json"); } }
        public string HeadlessLogFile { get { return Path.Combine(Root, "headless.log"); } }

        /// <summary>El estado de reanudacion viaja por %TEMP% (docs/studio.md §7.1).</summary>
        public string PendingFile
        {
            get
            {
                return Path.Combine(
                    Path.GetTempPath(), "GTABridge.Studio", "pending-create.json");
            }
        }
    }

    public static class StudioJson
    {
        public static readonly JsonSerializerOptions Options = Create();

        private static JsonSerializerOptions Create()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        public static void WriteFile<T>(string path, T value)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(value, Options), new UTF8Encoding(false));
            File.Move(temp, path, true);
        }

        public static T ReadFile<T>(string path)
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
        }
    }

    /// <summary>
    /// Almacen de <c>%LOCALAPPDATA%\GTABridge\Studio\projects.json</c>. Un JSON corrupto se
    /// aparta a <c>projects.json.bad</c> y se arranca con valores por defecto.
    /// </summary>
    public sealed class ProjectStore
    {
        private readonly string _path;

        public ProjectStore(string path = null)
        {
            _path = path ?? new StudioPaths().StateFile;
        }

        public string Path { get { return _path; } }

        public StudioState Load(out string warning)
        {
            warning = null;

            if (!File.Exists(_path))
                return new StudioState();

            try
            {
                StudioState state = StudioJson.ReadFile<StudioState>(_path);
                if (state == null)
                    throw new JsonException(Localization.M(
                        "El documento esta vacio.", "The document is empty."));

                state.Normalize();
                return state;
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException || ex is NotSupportedException)
            {
                string backup = _path + ".bad";
                try
                {
                    File.Move(_path, backup, true);
                }
                catch (IOException)
                {
                    // Si tampoco se puede apartar, se sigue con valores por defecto; el
                    // siguiente guardado lo sobreescribira.
                }

                warning = "projects.json no se pudo leer (" + ex.Message +
                    "). Se guardo una copia en projects.json.bad y se empieza de cero.";
                return new StudioState();
            }
        }

        public StudioState Load()
        {
            string ignored;
            return Load(out ignored);
        }

        public void Save(StudioState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            state.Normalize();
            StudioJson.WriteFile(_path, state);
        }

        public ProjectEntry Upsert(StudioState state, ProjectEntry entry)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            ProjectEntry existing = state.Projects.Find(
                p => string.Equals(NormalizePath(p.CsprojPath), NormalizePath(entry.CsprojPath),
                    StringComparison.OrdinalIgnoreCase));

            if (existing == null)
            {
                state.Projects.Add(entry);
                return entry;
            }

            existing.Name = entry.Name;
            existing.CsprojPath = entry.CsprojPath;
            if (entry.LastBuildUtc.HasValue)
                existing.LastBuildUtc = entry.LastBuildUtc;
            return existing;
        }

        public bool Remove(StudioState state, string csprojPath)
        {
            return state.Projects.RemoveAll(p => string.Equals(
                NormalizePath(p.CsprojPath), NormalizePath(csprojPath),
                StringComparison.OrdinalIgnoreCase)) > 0;
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;
            try
            {
                return System.IO.Path.GetFullPath(path).TrimEnd('\\');
            }
            catch (Exception)
            {
                return path.Trim();
            }
        }
    }

    /// <summary>Estado serializado para reanudar la creacion tras elevar con <c>--resume</c>.</summary>
    public sealed class PendingCreate
    {
        public CreatePluginRequest Request { get; set; } = new CreatePluginRequest();
        public DateTimeOffset SavedUtc { get; set; } = DateTimeOffset.UtcNow;
    }

    public sealed class PendingCreateStore
    {
        private readonly string _path;

        public PendingCreateStore(string path = null)
        {
            _path = path ?? new StudioPaths().PendingFile;
        }

        public string Path { get { return _path; } }

        public void Save(CreatePluginRequest request)
        {
            StudioJson.WriteFile(_path, new PendingCreate { Request = request });
        }

        public CreatePluginRequest Load()
        {
            PendingCreate pending = StudioJson.ReadFile<PendingCreate>(_path);
            if (pending == null || pending.Request == null)
                throw new StudioException(Localization.M(
                    "El estado pendiente esta vacio o corrupto: {0}",
                    "The pending state is empty or corrupt: {0}", _path));
            return pending.Request;
        }

        public void Delete()
        {
            try
            {
                if (File.Exists(_path))
                    File.Delete(_path);
            }
            catch (IOException)
            {
                // No es critico: la proxima creacion lo sobreescribe.
            }
        }
    }
}
