using System;
using System.Collections.Generic;

namespace GTABridge
{
    /// <summary>One panel contributed by a plugin; sent in the state snapshot.</summary>
    internal sealed class DevConsolePanelState
    {
        public string Id;
        public string Title;
        public string[] Lines;
    }

    internal sealed class DevConsolePanelDefinition
    {
        public string Scope;
        public string Name;
        public string Title;
        public Func<string> Content;

        public string FullName
        {
            get { return string.IsNullOrEmpty(Scope) ? Name : Scope + "." + Name; }
        }
    }

    /// <summary>
    /// Registry of read-only panels contributed by plugins with
    /// <c>DevConsole.RegisterPanel</c>. The renderer runs on the game thread while the state
    /// snapshot is collected (~4 Hz); the registry bounds panels, lines and line length so a
    /// misbehaving plugin cannot stall the state collector or flood the wire.
    /// </summary>
    internal static class DevConsolePanelRegistry
    {
        public const int MaxPanels = 16;
        public const int MaxNameLength = 64;
        public const int MaxTitleLength = 80;
        public const int MaxLines = 40;
        public const int MaxLineLength = 200;

        private static readonly object Sync = new object();
        private static readonly Dictionary<string, DevConsolePanelDefinition> Panels =
            new Dictionary<string, DevConsolePanelDefinition>(StringComparer.OrdinalIgnoreCase);

        public static bool Register(DevConsolePanelDefinition definition, out string error)
        {
            error = null;
            if (definition == null)
            {
                error = "panel definition is required";
                return false;
            }

            string scope = (definition.Scope ?? string.Empty).Trim();
            string name = (definition.Name ?? string.Empty).Trim();
            string title = (definition.Title ?? string.Empty).Trim();
            string segmentError;
            if (!IsValidSegment(scope, true, out segmentError))
            {
                error = "panel scope: " + segmentError;
                return false;
            }
            if (!IsValidSegment(name, false, out segmentError))
            {
                error = "panel name: " + segmentError;
                return false;
            }
            if (title.Length == 0)
                title = name;
            if (title.Length > MaxTitleLength)
            {
                error = "panel title is too long (max " + MaxTitleLength + " characters)";
                return false;
            }
            if (definition.Content == null)
            {
                error = "panel content renderer is required";
                return false;
            }

            string fullName = scope.Length == 0 ? name : scope + "." + name;
            lock (Sync)
            {
                if (Panels.ContainsKey(fullName))
                {
                    error = "panel already registered: " + fullName;
                    return false;
                }
                if (Panels.Count >= MaxPanels)
                {
                    error = "too many panels (max " + MaxPanels + ")";
                    return false;
                }

                Panels[fullName] = new DevConsolePanelDefinition
                {
                    Scope = scope,
                    Name = name,
                    Title = title,
                    Content = definition.Content
                };
            }
            return true;
        }

        public static DevConsolePanelState[] Snapshot()
        {
            DevConsolePanelDefinition[] list;
            lock (Sync)
            {
                if (Panels.Count == 0)
                    return new DevConsolePanelState[0];
                list = new DevConsolePanelDefinition[Panels.Count];
                Panels.Values.CopyTo(list, 0);
            }

            Array.Sort(list, delegate(DevConsolePanelDefinition a, DevConsolePanelDefinition b)
            {
                return string.Compare(a.FullName, b.FullName, StringComparison.OrdinalIgnoreCase);
            });

            var result = new DevConsolePanelState[list.Length];
            for (int i = 0; i < list.Length; i++)
                result[i] = Render(list[i]);
            return result;
        }

        public static void Clear()
        {
            lock (Sync)
                Panels.Clear();
        }

        private static DevConsolePanelState Render(DevConsolePanelDefinition definition)
        {
            string text = null;
            try
            {
                text = definition.Content != null ? definition.Content() : null;
            }
            catch (Exception ex)
            {
                text = "panel error: " + (ex.Message ?? ex.GetType().Name);
            }

            var lines = new List<string>();
            if (!string.IsNullOrEmpty(text))
            {
                string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
                string[] raw = normalized.Split('\n');
                int take = raw.Length > MaxLines ? MaxLines - 1 : raw.Length;
                for (int i = 0; i < take; i++)
                {
                    string line = raw[i] ?? string.Empty;
                    if (line.Length > MaxLineLength)
                        line = line.Substring(0, MaxLineLength - 3) + "...";
                    lines.Add(line);
                }
                if (raw.Length > MaxLines)
                    lines.Add("... (" + (raw.Length - MaxLines + 1) + " more lines)");
            }

            return new DevConsolePanelState
            {
                Id = definition.FullName,
                Title = definition.Title,
                Lines = lines.ToArray()
            };
        }

        private static bool IsValidSegment(string value, bool allowEmpty, out string error)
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
