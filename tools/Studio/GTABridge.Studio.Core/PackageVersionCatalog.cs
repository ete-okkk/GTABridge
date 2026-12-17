using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GTABridge.Studio.Core
{
    public static class PackageVersions
    {
        public const string PackageId = "GTABridge.VC";
        public const string TemplatePackageId = "GTABridge.VC.Templates";
        public const string FeedUrl =
            "https://api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json";

        /// <summary>Version with the EasyHook bug on a clean install (fixed in 1.0.1).</summary>
        public const string KnownBadVersion = "1.0.0";

        public static bool IsValidSpec(string spec)
        {
            if (string.IsNullOrWhiteSpace(spec))
                return false;

            string value = spec.Trim();
            if (value == "1.*")
                return true;

            string core = value;
            int dash = value.IndexOf('-');
            if (dash >= 0)
                core = value.Substring(0, dash);

            Version parsed;
            return Version.TryParse(core, out parsed) && parsed.Major > 0;
        }

        public static bool IsKnownBad(string version)
        {
            return string.Equals(version, KnownBadVersion, StringComparison.Ordinal);
        }

        /// <summary>True if <paramref name="resolved"/> satisfies the requested version (exact or 1.*).</summary>
        public static bool MatchesSpec(string spec, string resolved)
        {
            if (string.IsNullOrWhiteSpace(resolved))
                return false;

            string value = (spec ?? string.Empty).Trim();
            if (value == "1.*")
            {
                return resolved.StartsWith("1.", StringComparison.OrdinalIgnoreCase)
                    && resolved.IndexOf('-') < 0;
            }

            return string.Equals(resolved, value, StringComparison.OrdinalIgnoreCase);
        }

        public static string NoteFor(string version)
        {
            return IsKnownBad(version)
                ? Localization.M(
                    "no recomendada: bug de EasyHook corregido en 1.0.1",
                    "not recommended: EasyHook bug fixed in 1.0.1")
                : null;
        }

        /// <summary>True if <paramref name="candidate"/> is newer than <paramref name="current"/>.</summary>
        public static bool IsNewer(string candidate, string current)
        {
            if (string.IsNullOrWhiteSpace(candidate))
                return false;
            if (string.IsNullOrWhiteSpace(current))
                return true;

            return VersionComparer.Instance.Compare(candidate.Trim(), current.Trim()) > 0;
        }

        public static IReadOnlyList<string> SortDescending(IEnumerable<string> versions)
        {
            return versions
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => v.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(v => v, VersionComparer.Instance)
                .ToList();
        }

        /// <summary>Latest stable version of the 1.x branch (or of any major if there is no 1.x).</summary>
        public static string LatestOneX(IEnumerable<string> versions)
        {
            List<string> sorted = SortDescending(versions).ToList();
            string oneX = sorted.FirstOrDefault(v => v.StartsWith("1.", StringComparison.Ordinal)
                && v.IndexOf('-') < 0);
            return oneX ?? sorted.FirstOrDefault(v => v.IndexOf('-') < 0);
        }

        private sealed class VersionComparer : IComparer<string>
        {
            public static readonly VersionComparer Instance = new VersionComparer();

            public int Compare(string x, string y)
            {
                Version vx = ParseCore(x);
                Version vy = ParseCore(y);
                int result;
                if (vx == null && vy == null)
                    result = 0;
                else if (vx == null)
                    result = -1;
                else if (vy == null)
                    result = 1;
                else
                    result = vx.CompareTo(vy);

                if (result != 0)
                    return result;

                bool px = x.IndexOf('-') >= 0;
                bool py = y.IndexOf('-') >= 0;
                if (px != py)
                    return px ? -1 : 1; // a stable version is greater than its prerelease

                return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
            }

            private static Version ParseCore(string value)
            {
                string core = value;
                int dash = value.IndexOf('-');
                if (dash >= 0)
                    core = value.Substring(0, dash);

                Version parsed;
                return Version.TryParse(core, out parsed) ? parsed : new Version(0, 0);
            }
        }
    }

    public sealed class VersionCatalogResult
    {
        public VersionCatalogResult(IReadOnlyList<string> versions, bool fromCache, string warning)
        {
            Versions = versions;
            FromCache = fromCache;
            Warning = warning;
        }

        public IReadOnlyList<string> Versions { get; }
        public bool FromCache { get; }
        public string Warning { get; }

        public string LatestOneX
        {
            get { return PackageVersions.LatestOneX(Versions); }
        }

        public bool Contains(string version)
        {
            return Versions.Contains(version, StringComparer.OrdinalIgnoreCase);
        }
    }

    internal sealed class VersionsCache
    {
        public DateTimeOffset FetchedUtc { get; set; }
        public List<string> Versions { get; set; } = new List<string>();
    }

    /// <summary>
    /// Version catalog published on api.nuget.org. The network rules; the cache is only used
    /// if the request fails, so the list does not get frozen.
    /// </summary>
    public sealed class PackageVersionCatalog
    {
        private readonly HttpClient _http;
        private readonly string _cachePath;
        private readonly bool _ownsHttp;
        private readonly LocalPackageFeed _localFeed;

        /// <summary>
        /// <paramref name="localArtifactsDirectory"/> adds the versions of the local
        /// <c>*.nupkg</c> files to the published catalog. A <c>null</c> folder leaves the catalog
        /// online-only (deterministic tests); <see cref="CreateDefault"/> uses the usual machine
        /// folders.
        /// </summary>
        public PackageVersionCatalog(
            HttpClient http = null, string cachePath = null, string localArtifactsDirectory = null)
        {
            _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            _ownsHttp = http == null;
            _cachePath = cachePath ?? new StudioPaths().VersionCacheFile;
            if (!string.IsNullOrWhiteSpace(localArtifactsDirectory))
                _localFeed = new LocalPackageFeed(localArtifactsDirectory);
        }

        private PackageVersionCatalog(bool useDefaultLocalFeed)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            _ownsHttp = true;
            _cachePath = new StudioPaths().VersionCacheFile;
            _localFeed = useDefaultLocalFeed ? LocalPackageFeed.ForDefaultLocation() : null;
        }

        /// <summary>Production catalog: nuget.org plus the local artifacts feed when present.</summary>
        public static PackageVersionCatalog CreateDefault()
        {
            return new PackageVersionCatalog(true);
        }

        public string CachePath { get { return _cachePath; } }

        public string LocalArtifactsDirectory
        {
            get { return _localFeed == null ? null : _localFeed.Directory; }
        }

        private IReadOnlyList<string> LocalVersions()
        {
            return _localFeed == null ? new string[0] : _localFeed.PluginVersions();
        }

        public async Task<VersionCatalogResult> GetVersionsAsync(
            CancellationToken cancellationToken = default(CancellationToken))
        {
            try
            {
                string json = await _http.GetStringAsync(PackageVersions.FeedUrl, cancellationToken)
                    .ConfigureAwait(false);

                List<string> versions = ParseIndex(json);
                if (versions.Count == 0)
                {
                    throw new StudioException(Localization.M(
                        "El indice de nuget.org no contiene versiones de {0}.",
                        "The nuget.org index contains no versions of {0}.", PackageVersions.PackageId));
                }

                versions.AddRange(LocalVersions());
                IReadOnlyList<string> sorted = PackageVersions.SortDescending(versions);
                TrySaveCache(sorted);
                return new VersionCatalogResult(sorted, false, null);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                IReadOnlyList<string> local = LocalVersions();
                VersionCatalogResult cached = TryLoadCache();
                if (cached != null)
                {
                    var merged = cached.Versions.Concat(local).ToList();
                    cached = new VersionCatalogResult(PackageVersions.SortDescending(merged), true,
                        Localization.M(
                            "Sin conexion con nuget.org ({0}). Se usa la lista guardada el {1}.",
                            "No connection to nuget.org ({0}). Using the list saved on {1}.",
                            ex.Message,
                            TryGetCacheDate().ToString("yyyy-MM-dd HH:mm")));
                    return cached;
                }

                if (local.Count > 0)
                {
                    return new VersionCatalogResult(PackageVersions.SortDescending(local), false,
                        Localization.M(
                            "Sin conexion con nuget.org ({0}). Se usan las versiones locales de artifacts.",
                            "No connection to nuget.org ({0}). Using the local versions from artifacts.",
                            ex.Message));
                }

                throw new StudioException(Localization.M(
                    "No se pudo consultar {0} ({1}) y no hay una lista guardada. " +
                    "Escribe la version a mano.",
                    "Could not query {0} ({1}) and there is no saved list. " +
                    "Type the version by hand.",
                    PackageVersions.FeedUrl, ex.Message), ex);
            }
        }

        public static List<string> ParseIndex(string json)
        {
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                JsonElement versions;
                if (!root.TryGetProperty("versions", out versions)
                    || versions.ValueKind != JsonValueKind.Array)
                {
                    throw new StudioException(Localization.M(
                        "El indice de NuGet no tiene un array 'versions'.",
                        "The NuGet index has no 'versions' array."));
                }

                var result = new List<string>();
                foreach (JsonElement item in versions.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                        continue;

                    string value = item.GetString();
                    if (!string.IsNullOrWhiteSpace(value) && PackageVersions.IsValidSpec(value))
                        result.Add(value.Trim());
                }

                return result;
            }
        }

        private void TrySaveCache(IReadOnlyList<string> versions)
        {
            if (string.IsNullOrEmpty(_cachePath))
                return;

            try
            {
                StudioJson.WriteFile(_cachePath, new VersionsCache
                {
                    FetchedUtc = DateTimeOffset.UtcNow,
                    Versions = versions.ToList()
                });
            }
            catch (IOException)
            {
                // The cache is a convenience; creation must not break because it cannot be written.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private VersionCatalogResult TryLoadCache()
        {
            if (string.IsNullOrEmpty(_cachePath) || !File.Exists(_cachePath))
                return null;

            try
            {
                VersionsCache cache = StudioJson.ReadFile<VersionsCache>(_cachePath);
                if (cache == null || cache.Versions == null || cache.Versions.Count == 0)
                    return null;

                return new VersionCatalogResult(
                    PackageVersions.SortDescending(cache.Versions), true, null);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private DateTimeOffset TryGetCacheDate()
        {
            try
            {
                VersionsCache cache = StudioJson.ReadFile<VersionsCache>(_cachePath);
                return cache == null ? DateTimeOffset.MinValue : cache.FetchedUtc;
            }
            catch (Exception)
            {
                return DateTimeOffset.MinValue;
            }
        }
    }
}
