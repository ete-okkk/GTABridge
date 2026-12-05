using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GTABridge
{
    /// <summary>Kind of a <see cref="JsonValue"/>.</summary>
    public enum JsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object
    }

    /// <summary>Thrown when a document is not valid JSON.</summary>
    public sealed class JsonException : Exception
    {
        /// <summary>Creates the exception with a message.</summary>
        public JsonException(string message) : base(message) { }
    }

    /// <summary>
    /// Minimal JSON reader used for plugin settings (<see cref="Settings"/>).
    ///
    /// <para>
    /// The SDK does not depend on a JSON library on purpose: a plugin's assembly is loaded
    /// inside <c>gta-vc.exe</c>, where a missing or mismatched dependency is a
    /// <c>FileNotFoundException</c> at startup, not a compile error. This parser handles the
    /// subset a configuration file needs (objects, arrays, strings, numbers, booleans, null),
    /// including <c>//</c> and <c>/* */</c> comments, which makes the files far easier to
    /// annotate.
    /// </para>
    /// </summary>
    public sealed class JsonValue
    {
        /// <summary>What the value holds; only the matching field is meaningful.</summary>
        public JsonKind Kind { get; private set; }

        /// <summary>Boolean payload (when <see cref="Kind"/> is <see cref="JsonKind.Bool"/>).</summary>
        public bool Bool { get; private set; }

        /// <summary>Numeric payload (when <see cref="Kind"/> is <see cref="JsonKind.Number"/>).</summary>
        public double Number { get; private set; }

        /// <summary>Text payload (when <see cref="Kind"/> is <see cref="JsonKind.String"/>).</summary>
        public string Text { get; private set; }

        /// <summary>Items of an array (when <see cref="Kind"/> is <see cref="JsonKind.Array"/>).</summary>
        public List<JsonValue> Items { get; private set; }

        /// <summary>Members of an object, case-insensitive keys (when <see cref="Kind"/> is <see cref="JsonKind.Object"/>).</summary>
        public Dictionary<string, JsonValue> Members { get; private set; }

        private static readonly JsonValue NullValue = new JsonValue { Kind = JsonKind.Null };

        /// <summary>The JSON <c>null</c> value.</summary>
        public static JsonValue Null { get { return NullValue; } }

        /// <summary>
        /// Parses <paramref name="text"/> as a JSON document.
        /// </summary>
        /// <exception cref="JsonException">The document is malformed.</exception>
        public static JsonValue Parse(string text)
        {
            if (text == null)
                throw new JsonException("empty document");

            var parser = new Parser(text);
            JsonValue value = parser.ReadValue();
            parser.SkipTrivia();
            if (!parser.AtEnd)
                throw new JsonException("unexpected trailing content at offset " + parser.Position);
            return value;
        }

        /// <summary>
        /// Tries to parse <paramref name="text"/>; on failure returns false and a message. Used
        /// by the settings loader, which must keep the game running on a broken file.
        /// </summary>
        public static bool TryParse(string text, out JsonValue value, out string error)
        {
            try
            {
                value = Parse(text);
                error = null;
                return true;
            }
            catch (JsonException ex)
            {
                value = null;
                error = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                value = null;
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Member lookup by name (case-insensitive), or null.</summary>
        public JsonValue this[string name]
        {
            get
            {
                if (Kind != JsonKind.Object || name == null)
                    return null;
                JsonValue value;
                return Members.TryGetValue(name, out value) ? value : null;
            }
        }

        /// <summary>Short description used in error messages ("string", "object at ...").</summary>
        public string Describe()
        {
            switch (Kind)
            {
                case JsonKind.Null: return "null";
                case JsonKind.Bool: return "boolean";
                case JsonKind.Number: return "number";
                case JsonKind.String: return "string";
                case JsonKind.Array: return "array";
                default: return "object";
            }
        }

        /// <summary>Recursive-descent reader over the source text.</summary>
        private sealed class Parser
        {
            private readonly string _text;
            private int _index;

            public Parser(string text) { _text = text; }

            public int Position { get { return _index; } }

            public bool AtEnd { get { return _index >= _text.Length; } }

            public JsonValue ReadValue()
            {
                SkipTrivia();
                if (AtEnd)
                    throw new JsonException("unexpected end of document");

                char c = _text[_index];
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return new JsonValue { Kind = JsonKind.String, Text = ReadString() };
                    case 't': Expect("true"); return new JsonValue { Kind = JsonKind.Bool, Bool = true };
                    case 'f': Expect("false"); return new JsonValue { Kind = JsonKind.Bool, Bool = false };
                    case 'n': Expect("null"); return Null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                            return new JsonValue { Kind = JsonKind.Number, Number = ReadNumber() };
                        throw new JsonException("unexpected character '" + c + "' at offset " + _index);
                }
            }

            private JsonValue ReadObject()
            {
                var members = new Dictionary<string, JsonValue>(StringComparer.OrdinalIgnoreCase);
                _index++; // {
                while (true)
                {
                    SkipTrivia();
                    if (AtEnd)
                        throw new JsonException("unterminated object");
                    if (_text[_index] == '}')
                    {
                        _index++;
                        break;
                    }

                    string name = ReadString();
                    SkipTrivia();
                    if (AtEnd || _text[_index] != ':')
                        throw new JsonException("expected ':' after '" + name + "' at offset " + _index);
                    _index++;

                    members[name] = ReadValue();

                    SkipTrivia();
                    if (AtEnd)
                        throw new JsonException("unterminated object");
                    if (_text[_index] == ',')
                    {
                        _index++;
                        continue;
                    }
                    if (_text[_index] == '}')
                    {
                        _index++;
                        break;
                    }
                    throw new JsonException("expected ',' or '}' at offset " + _index);
                }

                return new JsonValue { Kind = JsonKind.Object, Members = members };
            }

            private JsonValue ReadArray()
            {
                var items = new List<JsonValue>();
                _index++; // [
                while (true)
                {
                    SkipTrivia();
                    if (AtEnd)
                        throw new JsonException("unterminated array");
                    if (_text[_index] == ']')
                    {
                        _index++;
                        break;
                    }

                    items.Add(ReadValue());

                    SkipTrivia();
                    if (AtEnd)
                        throw new JsonException("unterminated array");
                    if (_text[_index] == ',')
                    {
                        _index++;
                        continue;
                    }
                    if (_text[_index] == ']')
                    {
                        _index++;
                        break;
                    }
                    throw new JsonException("expected ',' or ']' at offset " + _index);
                }

                return new JsonValue { Kind = JsonKind.Array, Items = items };
            }

            private string ReadString()
            {
                SkipTrivia();
                if (AtEnd || _text[_index] != '"')
                    throw new JsonException("expected a string at offset " + _index);
                _index++;

                var builder = new StringBuilder();
                while (true)
                {
                    if (AtEnd)
                        throw new JsonException("unterminated string");

                    char c = _text[_index++];
                    if (c == '"')
                        break;

                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }

                    if (AtEnd)
                        throw new JsonException("unterminated escape sequence");

                    char escape = _text[_index++];
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (_index + 4 > _text.Length)
                                throw new JsonException("truncated \\u escape");
                            string hex = _text.Substring(_index, 4);
                            int code;
                            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                throw new JsonException("invalid \\u escape '" + hex + "'");
                            builder.Append((char)code);
                            _index += 4;
                            break;
                        default:
                            throw new JsonException("invalid escape '\\" + escape + "'");
                    }
                }

                return builder.ToString();
            }

            private double ReadNumber()
            {
                int start = _index;
                if (_text[_index] == '-')
                    _index++;
                while (!AtEnd && (_text[_index] == '.' || _text[_index] == 'e' || _text[_index] == 'E' ||
                                  _text[_index] == '+' || _text[_index] == '-' ||
                                  (_text[_index] >= '0' && _text[_index] <= '9')))
                    _index++;

                string literal = _text.Substring(start, _index - start);
                double value;
                if (!double.TryParse(literal, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    throw new JsonException("invalid number '" + literal + "'");
                return value;
            }

            private void Expect(string literal)
            {
                if (_index + literal.Length > _text.Length ||
                    string.CompareOrdinal(_text, _index, literal, 0, literal.Length) != 0)
                    throw new JsonException("expected '" + literal + "' at offset " + _index);
                _index += literal.Length;
            }

            /// <summary>Skips whitespace and <c>//</c> / <c>/* */</c> comments.</summary>
            public void SkipTrivia()
            {
                while (!AtEnd)
                {
                    char c = _text[_index];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF')
                    {
                        _index++;
                        continue;
                    }

                    if (c == '/' && _index + 1 < _text.Length)
                    {
                        char next = _text[_index + 1];
                        if (next == '/')
                        {
                            _index += 2;
                            while (!AtEnd && _text[_index] != '\n')
                                _index++;
                            continue;
                        }
                        if (next == '*')
                        {
                            _index += 2;
                            while (_index + 1 < _text.Length && !(_text[_index] == '*' && _text[_index + 1] == '/'))
                                _index++;
                            _index = Math.Min(_index + 2, _text.Length);
                            continue;
                        }
                    }

                    break;
                }
            }
        }
    }
}
