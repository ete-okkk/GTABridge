using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace GTABridge
{
    /// <summary>
    /// Symbol to address lookup backed by an embedded JSON table per game build:
    ///
    /// <code>
    /// {
    ///   "ViceCity10en": {
    ///     "CTheScripts::ScriptSpace": "0x821280",
    ///     // comments are allowed
    ///     "CGame::Process": "0x4A4410"
    ///   }
    /// }
    /// </code>
    ///
    /// The active table is chosen from <see cref="GameInfo.Version"/>. When the build is not
    /// in the file but the game is (for example an unrecognised patch), the default table of
    /// that game is used instead - today every address shipped targets Vice City 1.0 EN.
    ///
    /// The JSON is parsed by a tiny reader contained in this file (shape: object of objects
    /// of string/number) on purpose: the SDK runs inside the game process, where adding
    /// serializer dependencies would risk assembly binding failures.
    /// </summary>
    public static class Addr
    {
        private const string ResourceSuffix = "offsets.json";

        /// <summary>Default address table of each game, used when the exact build is unknown.</summary>
        private static readonly Dictionary<GTAGame, string> DefaultTables = new Dictionary<GTAGame, string>
        {
            { GTAGame.ViceCity, "ViceCity10en" },
            // No offset tables recorded for these games yet.
            { GTAGame.III, "III10en" },
            { GTAGame.SanAndreas, "SanAndreas10us" },
        };

        private static readonly object Sync = new object();
        private static Dictionary<string, Dictionary<string, int>> _tables;
        private static bool _loadFailed;

        /// <summary>Name of the table backing <see cref="Get"/>, or null when nothing could be loaded.</summary>
        public static string ActiveTable
        {
            get
            {
                EnsureLoaded();
                return _tables == null ? null : ResolveActiveTable(_tables);
            }
        }

        /// <summary>All addresses of the active table (empty when no table is active).</summary>
        public static IDictionary<string, int> Current
        {
            get
            {
                string table = ActiveTable;
                if (table == null)
                    return new Dictionary<string, int>();
                return new Dictionary<string, int>(_tables[table]);
            }
        }

        /// <summary>
        /// Returns the address of <paramref name="symbol"/>, for example
        /// <c>Addr.Get("CTheScripts::ScriptSpace")</c>.
        /// </summary>
        /// <exception cref="KeyNotFoundException">No table for the current build or unknown symbol.</exception>
        public static int Get(string symbol)
        {
            int address;
            if (TryGet(symbol, out address))
                return address;

            string table = ActiveTable;
            if (table == null)
                throw new KeyNotFoundException(string.Format(
                    "No address table available for this build (game: {0}, version: {1}).",
                    GameInfo.Game, GameInfo.Version));

            throw new KeyNotFoundException(string.Format(
                "Symbol '{0}' is not defined in the '{1}' address table.",
                symbol, table));
        }

        /// <summary>Returns false instead of throwing when the symbol is missing.</summary>
        public static bool TryGet(string symbol, out int address)
        {
            address = 0;
            if (string.IsNullOrEmpty(symbol))
                return false;

            string table = ActiveTable;
            if (table == null)
                return false;

            return _tables[table].TryGetValue(symbol, out address);
        }

        /// <summary>Address of the symbol, or <paramref name="defaultValue"/> when unknown.</summary>
        public static int GetOrDefault(string symbol, int defaultValue)
        {
            int address;
            return TryGet(symbol, out address) ? address : defaultValue;
        }

        private static void EnsureLoaded()
        {
            if (_tables != null || _loadFailed)
                return;

            lock (Sync)
            {
                if (_tables != null || _loadFailed)
                    return;

                try
                {
                    // The active table is resolved on every lookup (not cached) so a later
                    // GameInfo.DetectFrom/Refresh switches the table without a reload.
                    _tables = LoadTables();
                }
                catch (Exception ex)
                {
                    _loadFailed = true;
                    PluginEventsManager.Report("Addr offsets.json", ex);
                }
            }
        }

        private static string ResolveActiveTable(Dictionary<string, Dictionary<string, int>> tables)
        {
            if (tables.Count == 0)
                return null;

            GTAVersion version = GameInfo.Version;
            if (version != GTAVersion.UNKNOWN && tables.ContainsKey(version.ToString()))
                return version.ToString();

            if (GameInfo.Game.HasValue)
            {
                string fallback;
                if (DefaultTables.TryGetValue(GameInfo.Game.Value, out fallback) && tables.ContainsKey(fallback))
                    return fallback;
            }

            // Outside the game process (tests, tools) or for a totally unknown build:
            // whatever single table ships with the SDK is better than nothing.
            if (tables.Count == 1)
            {
                foreach (string name in tables.Keys)
                    return name;
            }

            return null;
        }

        private static Dictionary<string, Dictionary<string, int>> LoadTables()
        {
            string json = ReadResource();

            var tables = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            var reader = new JsonReader(json);

            reader.Expect('{');
            reader.SkipWhitespaceAndComments();

            if (reader.Peek() == '}')
            {
                reader.Read();
                return tables;
            }

            while (true)
            {
                string tableName = reader.ReadString();
                reader.Expect(':');
                reader.SkipWhitespaceAndComments();
                reader.Expect('{');

                var symbols = new Dictionary<string, int>(StringComparer.Ordinal);
                reader.SkipWhitespaceAndComments();

                if (reader.Peek() == '}')
                {
                    reader.Read();
                }
                else
                {
                    while (true)
                    {
                        string symbol = reader.ReadString();
                        reader.Expect(':');
                        reader.SkipWhitespaceAndComments();
                        symbols[symbol] = reader.ReadAddress();
                        reader.SkipWhitespaceAndComments();

                        if (reader.Peek() == ',')
                        {
                            reader.Read();
                            reader.SkipWhitespaceAndComments();
                            continue;
                        }

                        reader.Expect('}');
                        break;
                    }
                }

                tables[tableName] = symbols;
                reader.SkipWhitespaceAndComments();

                if (reader.Peek() == ',')
                {
                    reader.Read();
                    reader.SkipWhitespaceAndComments();
                    continue;
                }

                reader.Expect('}');
                break;
            }

            reader.SkipWhitespaceAndComments();
            return tables;
        }

        private static string ReadResource()
        {
            Assembly assembly = typeof(Addr).Assembly;

            foreach (string name in assembly.GetManifestResourceNames())
            {
                if (!name.EndsWith(ResourceSuffix, StringComparison.OrdinalIgnoreCase))
                    continue;

                using (Stream stream = assembly.GetManifestResourceStream(name))
                {
                    if (stream == null)
                        continue;

                    using (var reader = new StreamReader(stream))
                        return reader.ReadToEnd();
                }
            }

            throw new FileNotFoundException(string.Format(
                "Embedded resource '*{0}' not found in {1}.", ResourceSuffix, assembly.FullName));
        }

        /// <summary>
        /// Minimal reader for the two-level offsets file: objects of string keys whose
        /// values are addresses written as "0xNNNN" strings or plain numbers.
        /// </summary>
        private sealed class JsonReader
        {
            private readonly string _text;
            private int _pos;

            public JsonReader(string text)
            {
                _text = text ?? string.Empty;
            }

            public char Peek()
            {
                if (_pos >= _text.Length)
                    throw Error("unexpected end of file");
                return _text[_pos];
            }

            public char Read()
            {
                char value = Peek();
                _pos++;
                return value;
            }

            public void Expect(char expected)
            {
                char actual = Read();
                if (actual != expected)
                    throw Error(string.Format("expected '{0}' but found '{1}'", expected, actual));
            }

            public void SkipWhitespaceAndComments()
            {
                while (_pos < _text.Length)
                {
                    char current = _text[_pos];
                    if (char.IsWhiteSpace(current))
                    {
                        _pos++;
                        continue;
                    }

                    // "//" line comments, so addresses can carry explanations inline.
                    if (current == '/' && _pos + 1 < _text.Length && _text[_pos + 1] == '/')
                    {
                        while (_pos < _text.Length && _text[_pos] != '\n')
                            _pos++;
                        continue;
                    }

                    break;
                }
            }

            public string ReadString()
            {
                Expect('"');

                var buffer = new System.Text.StringBuilder();
                while (true)
                {
                    if (_pos >= _text.Length)
                        throw Error("unterminated string");

                    char current = _text[_pos++];
                    if (current == '"')
                        return buffer.ToString();

                    if (current != '\\')
                    {
                        buffer.Append(current);
                        continue;
                    }

                    if (_pos >= _text.Length)
                        throw Error("unterminated escape sequence");

                    char escaped = _text[_pos++];
                    switch (escaped)
                    {
                        case '"': buffer.Append('"'); break;
                        case '\\': buffer.Append('\\'); break;
                        case '/': buffer.Append('/'); break;
                        case 'b': buffer.Append('\b'); break;
                        case 'f': buffer.Append('\f'); break;
                        case 'n': buffer.Append('\n'); break;
                        case 'r': buffer.Append('\r'); break;
                        case 't': buffer.Append('\t'); break;
                        case 'u':
                            if (_pos + 4 > _text.Length)
                                throw Error("truncated \\u escape");
                            buffer.Append((char)ushort.Parse(_text.Substring(_pos, 4),
                                NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            _pos += 4;
                            break;
                        default:
                            throw Error(string.Format("unsupported escape '\\{0}'", escaped));
                    }
                }
            }

            /// <summary>Reads an address written as "0xNNNN", "NNNN" (decimal) or a JSON number.</summary>
            public int ReadAddress()
            {
                int start = _pos;
                char first = Peek();

                string literal;
                if (first == '"')
                {
                    literal = ReadString();
                }
                else
                {
                    while (_pos < _text.Length && _text[_pos] != ',' && _text[_pos] != '}' &&
                           _text[_pos] != ']' && !char.IsWhiteSpace(_text[_pos]))
                        _pos++;
                    literal = _text.Substring(start, _pos - start).Trim();
                }

                if (literal.Length == 0)
                    throw Error("empty address value");

                NumberStyles styles = NumberStyles.Integer;
                if (literal.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ||
                    literal.StartsWith("+0x", StringComparison.OrdinalIgnoreCase) ||
                    literal.StartsWith("-0x", StringComparison.OrdinalIgnoreCase))
                {
                    literal = literal.Replace("0x", string.Empty).Replace("0X", string.Empty);
                    styles = NumberStyles.HexNumber;
                }

                int value;
                if (!int.TryParse(literal, styles, CultureInfo.InvariantCulture, out value))
                    throw Error(string.Format("'{0}' is not a valid address", literal));

                return value;
            }

            private FormatException Error(string message)
            {
                return new FormatException(string.Format(
                    "offsets.json: {0} at position {1}.", message, _pos));
            }
        }
    }
}
