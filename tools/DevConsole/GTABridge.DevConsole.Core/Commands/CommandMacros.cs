using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Commands
{
    /// <summary>
    /// Persistent command macros/favorites of the viewer
    /// (%LOCALAPPDATA%\GTABridge\DevConsole\macros.json). A macro is a named command line:
    /// <c>run &lt;name&gt;</c> or <c>@name</c> expands it with the same parser, validation and
    /// confirmation rules as if it were typed.
    /// </summary>
    public sealed class CommandMacroStore
    {
        public const int MaxNameLength = 32;
        public const int MaxLineLength = 8000;
        public const int MaxMacros = 100;

        private readonly object _sync = new object();
        private readonly Dictionary<string, string> _macros =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly string _path;

        public CommandMacroStore(string path = null)
        {
            _path = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
        }

        public static string DefaultPath
        {
            get
            {
                string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(baseDir))
                    baseDir = Path.GetTempPath();
                return Path.Combine(baseDir, "GTABridge", "DevConsole", "macros.json");
            }
        }

        public string FilePath => _path;

        public static CommandMacroStore LoadDefault()
        {
            return Load(DefaultPath);
        }

        public static CommandMacroStore Load(string path)
        {
            var store = new CommandMacroStore(path);
            store.LoadFromDisk();
            return store;
        }

        public static bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;
            name = name.Trim();
            if (name.Length > MaxNameLength)
                return false;
            foreach (char c in name)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.';
                if (!ok)
                    return false;
            }
            return true;
        }

        public bool Set(string name, string line, out string error)
        {
            error = null;
            name = (name ?? string.Empty).Trim();
            line = (line ?? string.Empty).Trim();
            if (!IsValidName(name))
            {
                error = "macro name is not valid (letters, digits, '_', '-', '.', max " + MaxNameLength + ")";
                return false;
            }
            if (line.Length == 0)
            {
                error = "usage: macro <nombre> = <comando>";
                return false;
            }
            if (line.Length > MaxLineLength)
            {
                error = "macro command is too long (max " + MaxLineLength + " characters)";
                return false;
            }
            if (line.IndexOf('\n') >= 0 || line.IndexOf('\r') >= 0)
            {
                error = "macro command must be a single line";
                return false;
            }
            if (line.StartsWith("@", StringComparison.Ordinal) || line.StartsWith("macro ", StringComparison.OrdinalIgnoreCase))
            {
                error = "a macro cannot call @macros or define another macro";
                return false;
            }

            lock (_sync)
            {
                bool exists = _macros.ContainsKey(name);
                if (!exists && _macros.Count >= MaxMacros)
                {
                    error = "too many macros (max " + MaxMacros + "); remove one first";
                    return false;
                }
                _macros[name] = line;
                return true;
            }
        }

        public bool Remove(string name, out string error)
        {
            error = null;
            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                error = "usage: unmacro <nombre>";
                return false;
            }
            lock (_sync)
            {
                if (!_macros.Remove(name))
                {
                    error = "macro not found: " + name;
                    return false;
                }
                return true;
            }
        }

        public bool TryGet(string name, out string line)
        {
            line = null;
            if (string.IsNullOrWhiteSpace(name))
                return false;
            lock (_sync)
                return _macros.TryGetValue(name.Trim(), out line);
        }

        public string[] Names
        {
            get
            {
                lock (_sync)
                {
                    var names = new string[_macros.Count];
                    _macros.Keys.CopyTo(names, 0);
                    Array.Sort(names, StringComparer.OrdinalIgnoreCase);
                    return names;
                }
            }
        }

        public KeyValuePair<string, string>[] All
        {
            get
            {
                lock (_sync)
                {
                    var list = new List<KeyValuePair<string, string>>(_macros.Count);
                    foreach (KeyValuePair<string, string> pair in _macros)
                        list.Add(pair);
                    list.Sort((a, b) => string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase));
                    return list.ToArray();
                }
            }
        }

        public bool Save(out string error)
        {
            error = null;
            try
            {
                string directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                var sb = new StringBuilder(256);
                sb.Append("{\"version\":1,\"macros\":{");
                bool first = true;
                foreach (KeyValuePair<string, string> pair in All)
                {
                    if (!first)
                        sb.Append(',');
                    first = false;
                    DevConsoleProtocol.AppendJsonString(sb, pair.Key);
                    sb.Append(':');
                    DevConsoleProtocol.AppendJsonString(sb, pair.Value);
                }
                sb.Append("}}\n");
                File.WriteAllText(_path, sb.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void LoadFromDisk()
        {
            try
            {
                if (!File.Exists(_path))
                    return;
                using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(_path)))
                {
                    JsonElement root = document.RootElement;
                    JsonElement macros;
                    if (root.ValueKind != JsonValueKind.Object ||
                        !root.TryGetProperty("macros", out macros) ||
                        macros.ValueKind != JsonValueKind.Object)
                        return;

                    foreach (JsonProperty property in macros.EnumerateObject())
                    {
                        if (!IsValidName(property.Name) || property.Value.ValueKind != JsonValueKind.String)
                            continue;
                        string line = (property.Value.GetString() ?? string.Empty).Trim();
                        if (line.Length == 0 || line.Length > MaxLineLength)
                            continue;
                        if (_macros.Count >= MaxMacros && !_macros.ContainsKey(property.Name))
                            continue;
                        _macros[property.Name] = line;
                    }
                }
            }
            catch (Exception)
            {
                // A corrupt macros file is ignored: the viewer still opens with no macros.
            }
        }
    }
}
