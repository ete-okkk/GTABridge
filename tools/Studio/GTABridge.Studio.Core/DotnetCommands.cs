using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace GTABridge.Studio.Core
{
    /// <summary>Construccion exacta de los comandos de dotnet que usa Studio.</summary>
    public static class DotnetCommands
    {
        public static ProcessRunRequest Version()
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("--version");
            return request;
        }

        public static ProcessRunRequest InstallTemplate(string version)
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("new");
            request.Arguments.Add("install");
            request.Arguments.Add(version == null
                ? PackageVersions.TemplatePackageId
                : PackageVersions.TemplatePackageId + "::" + version);
            return request;
        }

        public static ProcessRunRequest NewPlugin(string name, string author, string outputDirectory)
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("new");
            request.Arguments.Add("gtabridge-plugin");
            request.Arguments.Add("-n");
            request.Arguments.Add(name);
            request.Arguments.Add("--Author");
            request.Arguments.Add(author ?? string.Empty);
            request.Arguments.Add("-o");
            request.Arguments.Add(outputDirectory);
            return request;
        }

        public static ProcessRunRequest ListTemplates()
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("new");
            request.Arguments.Add("list");
            request.Arguments.Add("gtabridge");
            return request;
        }

        public static ProcessRunRequest Build(string csprojPath, bool deploy)
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("build");
            request.Arguments.Add(csprojPath);
            if (deploy)
                request.Arguments.Add("-t:Deploy");
            request.Arguments.Add("-v:minimal");
            return request;
        }

        public static ProcessRunRequest ListPackage(string csprojPath)
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("list");
            request.Arguments.Add(csprojPath);
            request.Arguments.Add("package");
            request.Arguments.Add("--format");
            request.Arguments.Add("json");
            return request;
        }

        public static ProcessRunRequest ClearHttpCache()
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("nuget");
            request.Arguments.Add("locals");
            request.Arguments.Add("http-cache");
            request.Arguments.Add("--clear");
            return request;
        }

        public static ProcessRunRequest Restore(string csprojPath)
        {
            var request = new ProcessRunRequest();
            request.Arguments.Add("restore");
            request.Arguments.Add(csprojPath);
            request.Arguments.Add("--force-evaluate");
            return request;
        }
    }

    public static class DotnetInfo
    {
        public const int MinimumMajorVersion = 8;

        /// <summary>Version del SDK a partir de la salida de <c>dotnet --version</c>, o null.</summary>
        public static Version ParseSdkVersion(string output)
        {
            if (string.IsNullOrWhiteSpace(output))
                return null;

            foreach (string raw in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                int dash = line.IndexOf('-');
                if (dash >= 0)
                    line = line.Substring(0, dash);

                Version version;
                if (Version.TryParse(line, out version))
                    return version;
            }

            return null;
        }

        public static bool IsSupported(Version version)
        {
            return version != null && version.Major >= MinimumMajorVersion;
        }

        public static string Describe(Version version)
        {
            return version == null
                ? Localization.M("no detectado", "not detected")
                : version.ToString(3) + Localization.M(
                    " (minimo {0})", " (minimum {0})", MinimumMajorVersion);
        }
    }

    public static class DotnetPackageListParser
    {
        /// <summary>
        /// Version resuelta de GTABridge.VC en la salida de
        /// <c>dotnet list package --format json</c>. Devuelve null si no se puede leer.
        /// </summary>
        public static string ParseResolvedVersion(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    JsonElement root = document.RootElement;
                    JsonElement projects;
                    if (!root.TryGetProperty("projects", out projects)
                        || projects.ValueKind != JsonValueKind.Array)
                    {
                        return null;
                    }

                    foreach (JsonElement project in projects.EnumerateArray())
                    {
                        JsonElement frameworks;
                        if (!project.TryGetProperty("frameworks", out frameworks)
                            || frameworks.ValueKind != JsonValueKind.Array)
                        {
                            continue;
                        }

                        foreach (JsonElement framework in frameworks.EnumerateArray())
                        {
                            string found = FindInArray(framework, "topLevelPackages")
                                ?? FindInArray(framework, "transitivePackages");
                            if (found != null)
                                return found;
                        }
                    }
                }
            }
            catch (JsonException)
            {
                return null;
            }

            return null;
        }

        private static string FindInArray(JsonElement framework, string property)
        {
            JsonElement packages;
            if (!framework.TryGetProperty(property, out packages)
                || packages.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (JsonElement package in packages.EnumerateArray())
            {
                JsonElement id;
                if (!package.TryGetProperty("id", out id)
                    || id.ValueKind != JsonValueKind.String
                    || !string.Equals(id.GetString(), PackageVersions.PackageId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                JsonElement resolved;
                if (package.TryGetProperty("resolvedVersion", out resolved)
                    && resolved.ValueKind == JsonValueKind.String)
                {
                    return resolved.GetString();
                }
            }

            return null;
        }

        /// <summary>Respaldo para SDK antiguos: busca <c>&gt; GTABridge.VC  1.0.1</c> en texto.</summary>
        public static string ParseResolvedVersionFromText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.IndexOf(PackageVersions.PackageId, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = parts.Length - 1; i >= 0; i--)
                {
                    string candidate = parts[i].TrimStart('>');
                    Version ignored;
                    if (Version.TryParse(candidate.Split('-')[0], out ignored)
                        && PackageVersions.IsValidSpec(candidate))
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }
    }
}
