using System;
using System.Collections.Generic;
using System.IO;

namespace GTABridge
{
    /// <summary>One artifact link (screenshot, crash, file) sent in the state snapshot.</summary>
    internal sealed class DevConsoleArtifactState
    {
        public string Id;
        public string Kind;
        public string Label;
        public string Path;
    }

    internal sealed class DevConsoleArtifactDefinition
    {
        public string Scope;
        public string Name;
        public string Kind;
        public string Label;
        public string Path;

        public string FullName
        {
            get { return string.IsNullOrEmpty(Scope) ? Name : Scope + "." + Name; }
        }
    }

    /// <summary>
    /// Registry of artifact links (screenshots, dumps, files) published by plugins through
    /// <c>DevConsole.PublishArtifact</c>. Publishing the same scope/name again replaces the
    /// previous path (latest screenshot wins). Paths are validated as absolute and bounded
    /// so the viewer can safely list/open them; the SDK does not open or read them.
    /// </summary>
    internal static class DevConsoleArtifactRegistry
    {
        public const int MaxArtifacts = 32;
        public const int MaxNameLength = 64;
        public const int MaxKindLength = 24;
        public const int MaxLabelLength = 80;
        public const int MaxPathLength = 512;

        private static readonly object Sync = new object();
        private static readonly Dictionary<string, DevConsoleArtifactDefinition> Artifacts =
            new Dictionary<string, DevConsoleArtifactDefinition>(StringComparer.OrdinalIgnoreCase);

        public static bool Publish(DevConsoleArtifactDefinition definition, out string error)
        {
            error = null;
            if (definition == null)
            {
                error = "artifact definition is required";
                return false;
            }

            string scope = (definition.Scope ?? string.Empty).Trim();
            string name = (definition.Name ?? string.Empty).Trim();
            string kind = (definition.Kind ?? string.Empty).Trim();
            string label = (definition.Label ?? string.Empty).Trim();
            string path = (definition.Path ?? string.Empty).Trim();

            if (!IsValidId(scope, true, out error))
            {
                error = "artifact scope: " + error;
                return false;
            }
            if (!IsValidId(name, false, out error))
            {
                error = "artifact name: " + error;
                return false;
            }
            if (!IsValidKind(kind, out error))
            {
                error = "artifact kind: " + error;
                return false;
            }
            if (label.Length == 0)
                label = name;
            if (label.Length > MaxLabelLength)
            {
                error = "artifact label is too long (max " + MaxLabelLength + " characters)";
                return false;
            }
            if (path.Length > MaxPathLength)
            {
                error = "artifact path is too long (max " + MaxPathLength + " characters)";
                return false;
            }
            if (path.Length == 0 || path.IndexOf('\n') >= 0 || path.IndexOf('\r') >= 0)
            {
                error = "artifact path must be a single non-empty line";
                return false;
            }
            try
            {
                if (!System.IO.Path.IsPathRooted(path))
                {
                    error = "artifact path must be absolute: " + path;
                    return false;
                }
            }
            catch (ArgumentException ex)
            {
                error = "artifact path is not valid: " + ex.Message;
                return false;
            }

            string fullName = scope.Length == 0 ? name : scope + "." + name;
            lock (Sync)
            {
                bool exists = Artifacts.ContainsKey(fullName);
                if (!exists && Artifacts.Count >= MaxArtifacts)
                {
                    error = "too many artifacts (max " + MaxArtifacts + "); replace an existing key";
                    return false;
                }

                Artifacts[fullName] = new DevConsoleArtifactDefinition
                {
                    Scope = scope,
                    Name = name,
                    Kind = kind,
                    Label = label,
                    Path = path
                };
            }
            return true;
        }

        public static DevConsoleArtifactState[] Snapshot()
        {
            lock (Sync)
            {
                if (Artifacts.Count == 0)
                    return new DevConsoleArtifactState[0];

                var list = new List<DevConsoleArtifactDefinition>(Artifacts.Values);
                list.Sort(delegate(DevConsoleArtifactDefinition a, DevConsoleArtifactDefinition b)
                {
                    return string.Compare(a.FullName, b.FullName, StringComparison.OrdinalIgnoreCase);
                });

                var result = new DevConsoleArtifactState[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    DevConsoleArtifactDefinition item = list[i];
                    result[i] = new DevConsoleArtifactState
                    {
                        Id = item.FullName,
                        Kind = item.Kind,
                        Label = item.Label,
                        Path = item.Path
                    };
                }
                return result;
            }
        }

        public static void Clear()
        {
            lock (Sync)
                Artifacts.Clear();
        }

        private static bool IsValidKind(string kind, out string error)
        {
            error = null;
            if (kind.Length == 0)
            {
                error = "value is required (for example screenshot, crash or file)";
                return false;
            }
            if (kind.Length > MaxKindLength)
            {
                error = "value is too long (max " + MaxKindLength + " characters)";
                return false;
            }
            foreach (char c in kind)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok)
                {
                    error = "only letters, digits, '_' and '-' are allowed";
                    return false;
                }
            }
            return true;
        }

        private static bool IsValidId(string value, bool allowEmpty, out string error)
        {
            error = null;
            if (value.Length == 0)
            {
                if (allowEmpty)
                    return true;
                error = "value is required";
                return false;
            }
            if (value.Length > MaxNameLength)
            {
                error = "value is too long (max " + MaxNameLength + " characters)";
                return false;
            }
            foreach (char c in value)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.';
                if (!ok)
                {
                    error = "only letters, digits, '_', '-' and '.' are allowed";
                    return false;
                }
            }
            return true;
        }
    }
}
