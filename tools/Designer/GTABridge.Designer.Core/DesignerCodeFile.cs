using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Adds an event handler method to a code-behind <c>*.cs</c> without rewriting the file.
    /// </summary>
    /// <remarks>
    /// The designer does not compile or regenerate the code file: it finds the class body and
    /// inserts the method before its closing brace, with the indentation of the first member. The
    /// signature comes from the delegate's <c>Invoke</c> method, so <c>EventHandler</c> becomes
    /// <c>(object sender, System.EventArgs e)</c> and <c>MouseEventHandler</c> becomes
    /// <c>(object sender, System.Windows.Forms.MouseEventArgs e)</c>. If a method with that name
    /// already exists, the text is returned untouched.
    /// </remarks>
    internal static class DesignerCodeFile
    {
        /// <summary>
        /// Returns <paramref name="text"/> with the handler method of <paramref name="binding"/>
        /// added, or the same text when it is already there.
        /// </summary>
        /// <exception cref="DesignerException">The class is not declared in the file.</exception>
        public static string EnsureHandler(string text, string className, DesignerEventBinding binding)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            if (binding == null)
                throw new ArgumentNullException(nameof(binding));
            if (string.IsNullOrEmpty(binding.HandlerName))
                return text;

            int open;
            int close;
            if (!FindClassBody(text, className, out open, out close))
            {
                throw new DesignerException(
                    "The code-behind file does not declare 'partial class " + className + "'.");
            }

            string body = text.Substring(open + 1, close - open - 1);
            if (Regex.IsMatch(body, @"(?<![A-Za-z0-9_])" + Regex.Escape(binding.HandlerName) + @"\s*\("))
                return text;

            string newline = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            string indent = MemberIndent(text, open, close);
            string parameters = ParameterList(binding.EventType);

            string method = indent + "private void " + binding.HandlerName + "(" + parameters + ")" + newline +
                            indent + "{" + newline +
                            indent + "}" + newline;

            int lineStart = LineStartOf(text, close);
            string prefix = text.Substring(0, lineStart);
            string block = EndsWithBlankLine(prefix, newline) ? method : newline + method;

            return text.Substring(0, lineStart) + block + text.Substring(lineStart);
        }

        /// <summary>1-based line of the method, or <c>-1</c> when it is not in the file.</summary>
        public static int FindHandlerLine(string text, string className, string handlerName)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(handlerName))
                return -1;

            int open;
            int close;
            if (!FindClassBody(text, className, out open, out close))
                return -1;

            string body = text.Substring(open + 1, close - open - 1);
            Match match = Regex.Match(body,
                @"(?<![A-Za-z0-9_])" + Regex.Escape(handlerName) + @"\s*\(");
            if (!match.Success)
                return -1;

            int position = open + 1 + match.Index;
            int line = 1;
            for (int i = 0; i < position; i++)
            {
                if (text[i] == '\n')
                    line++;
            }

            return line;
        }

        private static bool FindClassBody(string text, string className, out int open, out int close)
        {
            open = -1;
            close = -1;
            if (string.IsNullOrEmpty(className))
                return false;

            Match match = Regex.Match(text,
                @"(?<![A-Za-z0-9_])(?:partial\s+)?class\s+" + Regex.Escape(className) + @"(?![A-Za-z0-9_])");
            if (!match.Success)
                return false;

            int brace = text.IndexOf('{', match.Index + match.Length);
            if (brace < 0)
                return false;

            open = brace;
            close = MatchBrace(text, brace);
            return close > brace;
        }

        /// <summary>Finds the matching closing brace, ignoring strings and comments.</summary>
        private static int MatchBrace(string text, int open)
        {
            int depth = 0;
            bool inString = false;
            bool inVerbatim = false;
            bool inChar = false;
            bool inLineComment = false;
            bool inBlockComment = false;

            for (int i = open; i < text.Length; i++)
            {
                char c = text[i];
                char next = i + 1 < text.Length ? text[i + 1] : '\0';

                if (inLineComment)
                {
                    if (c == '\n')
                        inLineComment = false;
                    continue;
                }

                if (inBlockComment)
                {
                    if (c == '*' && next == '/')
                    {
                        inBlockComment = false;
                        i++;
                    }

                    continue;
                }

                if (inString)
                {
                    if (inVerbatim)
                    {
                        if (c == '"' && next == '"')
                        {
                            i++;
                            continue;
                        }

                        if (c == '"')
                            inString = false;
                    }
                    else
                    {
                        if (c == '\\')
                        {
                            i++;
                            continue;
                        }

                        if (c == '"')
                            inString = false;
                    }

                    continue;
                }

                if (inChar)
                {
                    if (c == '\\')
                    {
                        i++;
                        continue;
                    }

                    if (c == '\'')
                        inChar = false;
                    continue;
                }

                if (c == '/' && next == '/')
                {
                    inLineComment = true;
                    i++;
                    continue;
                }

                if (c == '/' && next == '*')
                {
                    inBlockComment = true;
                    i++;
                    continue;
                }

                if (c == '@' && next == '"')
                {
                    inString = true;
                    inVerbatim = true;
                    i++;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    inVerbatim = false;
                    continue;
                }

                if (c == '\'')
                {
                    inChar = true;
                    continue;
                }

                if (c == '{')
                {
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                        return i;
                }
            }

            return -1;
        }

        private static string MemberIndent(string text, int open, int close)
        {
            int position = open + 1;
            while (position < close)
            {
                int lineEnd = LineEndOf(text, position, close);
                string line = text.Substring(position, lineEnd - position).TrimEnd('\r', '\n');
                string trimmed = line.Trim();
                if (trimmed.Length > 0 && !trimmed.StartsWith("//", StringComparison.Ordinal) &&
                    !trimmed.StartsWith("/*", StringComparison.Ordinal) &&
                    !trimmed.StartsWith("*", StringComparison.Ordinal))
                {
                    int length = line.Length - line.TrimStart().Length;
                    return line.Substring(0, length);
                }

                position = lineEnd;
            }

            return "    ";
        }

        private static string ParameterList(Type eventType)
        {
            MethodInfo invoke = eventType == null ? null : eventType.GetMethod("Invoke");
            if (invoke == null)
                return "object sender, System.EventArgs e";

            ParameterInfo[] parameters = invoke.GetParameters();
            if (parameters.Length == 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < parameters.Length; i++)
            {
                if (i > 0)
                    builder.Append(", ");

                builder.Append(TypeName(parameters[i].ParameterType));
                builder.Append(' ');
                builder.Append(ParameterName(parameters[i], i));
            }

            return builder.ToString();
        }

        private static string ParameterName(ParameterInfo parameter, int index)
        {
            string name = parameter.Name;
            if (string.IsNullOrEmpty(name) || !IsIdentifier(name))
                return "arg" + index;

            return IsKeyword(name) ? "@" + name : name;
        }

        private static bool IsIdentifier(string value)
        {
            if (value.Length == 0)
                return false;
            if (!char.IsLetter(value[0]) && value[0] != '_')
                return false;

            for (int i = 1; i < value.Length; i++)
            {
                if (!char.IsLetterOrDigit(value[i]) && value[i] != '_')
                    return false;
            }

            return true;
        }

        private static bool IsKeyword(string value)
        {
            switch (value)
            {
                case "abstract": case "as": case "base": case "bool": case "break":
                case "byte": case "case": case "catch": case "char": case "checked":
                case "class": case "const": case "continue": case "decimal": case "default":
                case "delegate": case "do": case "double": case "else": case "enum":
                case "event": case "explicit": case "extern": case "false": case "finally":
                case "fixed": case "float": case "for": case "foreach": case "goto":
                case "if": case "implicit": case "in": case "int": case "interface":
                case "internal": case "is": case "lock": case "long": case "namespace":
                case "new": case "null": case "object": case "operator": case "out":
                case "override": case "params": case "private": case "protected": case "public":
                case "readonly": case "ref": case "return": case "sbyte": case "sealed":
                case "short": case "sizeof": case "stackalloc": case "static": case "string":
                case "struct": case "switch": case "this": case "throw": case "true":
                case "try": case "typeof": case "uint": case "ulong": case "unchecked":
                case "unsafe": case "ushort": case "using": case "virtual": case "void":
                case "volatile": case "while":
                    return true;
                default:
                    return false;
            }
        }

        private static string TypeName(Type type)
        {
            if (type == null)
                return "object";

            if (type == typeof(void)) return "void";
            if (type == typeof(object)) return "object";
            if (type == typeof(string)) return "string";
            if (type == typeof(bool)) return "bool";
            if (type == typeof(int)) return "int";
            if (type == typeof(uint)) return "uint";
            if (type == typeof(long)) return "long";
            if (type == typeof(ulong)) return "ulong";
            if (type == typeof(short)) return "short";
            if (type == typeof(ushort)) return "ushort";
            if (type == typeof(byte)) return "byte";
            if (type == typeof(sbyte)) return "sbyte";
            if (type == typeof(char)) return "char";
            if (type == typeof(float)) return "float";
            if (type == typeof(double)) return "double";
            if (type == typeof(decimal)) return "decimal";

            if (type.IsGenericType)
            {
                string name = type.GetGenericTypeDefinition().FullName ?? type.Name;
                int tick = name.IndexOf('`');
                if (tick >= 0)
                    name = name.Substring(0, tick);

                List<string> arguments = new List<string>();
                foreach (Type argument in type.GetGenericArguments())
                    arguments.Add(TypeName(argument));

                return name.Replace('+', '.') + "<" + string.Join(", ", arguments.ToArray()) + ">";
            }

            return (type.FullName ?? type.Name).Replace('+', '.');
        }

        private static int LineStartOf(string text, int position)
        {
            int i = position;
            while (i > 0 && text[i - 1] != '\n' && text[i - 1] != '\r')
                i--;
            return i;
        }

        private static int LineEndOf(string text, int position, int end)
        {
            int i = position;
            while (i < end && text[i] != '\n')
                i++;
            if (i < end)
                i++;
            return i;
        }

        private static bool EndsWithBlankLine(string text, string newline)
        {
            string trimmed = text.TrimEnd(' ', '\t');
            return trimmed.Length == 0 ||
                   trimmed.EndsWith(newline + newline, StringComparison.Ordinal);
        }
    }
}
