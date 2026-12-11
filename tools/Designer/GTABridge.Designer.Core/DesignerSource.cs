using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// A <c>*.Designer.cs</c> read as text: the <c>InitializeComponent</c> statements, the field
    /// declarations and the places where the save path can edit without reformatting the rest.
    /// </summary>
    /// <remarks>
    /// The designer does not regenerate the file with CodeDom: that would rewrite the whole file
    /// and lose the comments and the hand formatting. Instead it finds the exact spans of the
    /// statements it has to change and replaces only those, so an untouched file is byte-for-byte
    /// the same after a save. The scanner understands the subset that the WinForms designer emits:
    /// one statement per entry (possibly split over several lines by an array initializer), line
    /// comments and <c>private</c> fields.
    /// </remarks>
    internal sealed class DesignerSource
    {
        private static readonly Regex FieldRegex = new Regex(
            @"^(?<indent>\s*)private\s+(?<type>[A-Za-z_][A-Za-z0-9_\.]*(?:\[\])?)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*;",
            RegexOptions.Compiled);

        private readonly List<DesignerEdit> _edits = new List<DesignerEdit>();
        private readonly List<DesignerStatement> _statements = new List<DesignerStatement>();
        private readonly List<DesignerField> _fields = new List<DesignerField>();

        private DesignerSource(string text, string rootName, IEnumerable<string> componentNames)
        {
            Text = text;
            RootName = rootName;

            HashSet<string> names = new HashSet<string>(
                componentNames ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(rootName))
                names.Add(rootName);

            int methodStart;
            int methodEnd;
            FindInitializeComponent(text, out methodStart, out methodEnd);
            MethodBodyStart = methodStart;
            MethodBodyEnd = methodEnd;

            string className;
            string namespaceName;
            int classEnd;
            FindClass(text, methodStart, out className, out namespaceName, out classEnd);
            ClassName = className;
            NamespaceName = namespaceName;
            ClassBodyEnd = classEnd;
            ClassBodyLineStart = LineStartOf(text, classEnd - 1);
            ClassIndent = text.Substring(ClassBodyLineStart, classEnd - 1 - ClassBodyLineStart);

            ScanStatements(text, MethodBodyStart, MethodBodyEnd, rootName, names, _statements);
            ScanFields(text, MethodBodyEnd, ClassBodyEnd, _fields);

            Indent = FindIndent();
            RootBlockStart = FindRootBlockStart(rootName);
        }

        /// <summary>The original text.</summary>
        public string Text { get; }

        /// <summary>Name of the root form (used to recognize its own statements).</summary>
        public string RootName { get; }

        /// <summary>Offset just after the opening brace of <c>InitializeComponent</c>.</summary>
        public int MethodBodyStart { get; }

        /// <summary>Offset of the closing brace of <c>InitializeComponent</c>.</summary>
        public int MethodBodyEnd { get; }

        /// <summary>Offset just after the closing brace of the form class.</summary>
        public int ClassBodyEnd { get; }

        /// <summary>Offset of the line that holds the closing brace of the form class.</summary>
        public int ClassBodyLineStart { get; }

        /// <summary>Indentation of the closing brace of the form class (4 spaces in a namespace).</summary>
        public string ClassIndent { get; }

        /// <summary>
        /// True once a save has inserted the first field declaration. A file without fields has
        /// no anchor to append to, so every new field goes at the start of the class' closing
        /// brace; the flag keeps the blank line before the block from being written once per
        /// field.
        /// </summary>
        public bool FieldsBlockStarted { get; set; }

        /// <summary>Name of the class that owns <c>InitializeComponent</c>.</summary>
        public string ClassName { get; }

        /// <summary>Namespace of the class, or an empty string when the file has none.</summary>
        public string NamespaceName { get; }

        /// <summary>Indentation of the statements inside <c>InitializeComponent</c>.</summary>
        public string Indent { get; }

        /// <summary>Start of the <c>// FormName</c> header, or <c>-1</c> when it is missing.</summary>
        public int RootBlockStart { get; }

        /// <summary>Statements and comments of <c>InitializeComponent</c>, in file order.</summary>
        public IReadOnlyList<DesignerStatement> Statements
        {
            get { return _statements; }
        }

        /// <summary>Field declarations of the class, in file order.</summary>
        public IReadOnlyList<DesignerField> Fields
        {
            get { return _fields; }
        }

        /// <summary>Parses <paramref name="text"/>.</summary>
        /// <param name="text">Contents of the <c>*.Designer.cs</c>.</param>
        /// <param name="rootName">Name of the form (its <c>Name</c> property).</param>
        /// <param name="componentNames">
        /// Names of the controls in the file, used to tell a creation statement from a property of
        /// the form itself. It may be empty when only the method body is needed.
        /// </param>
        /// <exception cref="DesignerException">The method or the class cannot be found.</exception>
        public static DesignerSource Parse(string text, string rootName, IEnumerable<string> componentNames = null)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            return new DesignerSource(text, rootName ?? string.Empty, componentNames);
        }

        /// <summary>Statements that belong to <paramref name="componentName"/>.</summary>
        public IEnumerable<DesignerStatement> StatementsFor(string componentName)
        {
            return _statements.Where(statement =>
                !statement.IsComment &&
                string.Equals(statement.ComponentName, componentName, StringComparison.Ordinal));
        }

        /// <summary>The statement of a property of a control, or <c>null</c>.</summary>
        public DesignerStatement FindStatement(string componentName, string memberName)
        {
            return StatementsFor(componentName).FirstOrDefault(statement =>
                string.Equals(statement.MemberName, memberName, StringComparison.Ordinal));
        }

        /// <summary>The creation statement (<c>this.x = new ...;</c>) of a control, or <c>null</c>.</summary>
        public DesignerStatement FindCreation(string componentName)
        {
            return StatementsFor(componentName).FirstOrDefault(statement =>
                !statement.IsEvent && string.IsNullOrEmpty(statement.MemberName));
        }

        /// <summary>Field declaration of a control, or <c>null</c>.</summary>
        public DesignerField FindField(string name)
        {
            return _fields.FirstOrDefault(field =>
                string.Equals(field.Name, name, StringComparison.Ordinal));
        }

        /// <summary>Every <c>Controls.Add(this.child)</c> that adds <paramref name="childName"/>.</summary>
        public IEnumerable<DesignerStatement> FindControlsAdd(string childName)
        {
            return _statements.Where(statement =>
                !statement.IsComment &&
                string.Equals(statement.MemberName, "Controls.Add", StringComparison.Ordinal) &&
                string.Equals(statement.ChildName, childName, StringComparison.Ordinal));
        }

        /// <summary>Comment headers of a control (<c>//</c>, <c>// name</c>, <c>//</c>).</summary>
        public IEnumerable<DesignerStatement> FindCommentHeader(string name)
        {
            int index = _statements.FindIndex(statement =>
                statement.IsComment &&
                string.Equals(statement.CommentName, name, StringComparison.Ordinal));

            if (index < 0)
                return Enumerable.Empty<DesignerStatement>();

            int start = index;
            if (start > 0 && _statements[start - 1].IsComment && IsSeparator(_statements[start - 1]))
                start--;
            if (start > 0 && _statements[start - 1].IsComment && IsSeparator(_statements[start - 1]))
                start--;

            int end = index;
            if (end + 1 < _statements.Count && _statements[end + 1].IsComment && IsSeparator(_statements[end + 1]))
                end++;

            return _statements.Skip(start).Take(end - start + 1);
        }

        /// <summary>Records a replacement of <paramref name="length"/> characters at <paramref name="start"/>.</summary>
        public void Replace(int start, int length, string replacement)
        {
            _edits.Add(new DesignerEdit(start, length, replacement ?? string.Empty));
        }

        /// <summary>Records an insertion at <paramref name="position"/>.</summary>
        public void Insert(int position, string text)
        {
            _edits.Add(new DesignerEdit(position, 0, text ?? string.Empty));
        }

        /// <summary>Records a removal of <paramref name="length"/> characters at <paramref name="start"/>.</summary>
        public void Remove(int start, int length)
        {
            _edits.Add(new DesignerEdit(start, length, string.Empty));
        }

        /// <summary>Applies every recorded edit and returns the new text.</summary>
        public string Apply()
        {
            if (_edits.Count == 0)
                return Text;

            List<DesignerEdit> ordered = _edits
                .OrderBy(edit => edit.Start)
                .ThenBy(edit => edit.Length == 0 ? 0 : 1)
                .ToList();

            StringBuilder builder = new StringBuilder(Text.Length + 256);
            int position = 0;

            foreach (DesignerEdit edit in ordered)
            {
                if (edit.Start < position)
                    throw new DesignerException("Two edits overlap at offset " + edit.Start + ".");

                builder.Append(Text, position, edit.Start - position);
                builder.Append(edit.Text);
                position = edit.Start + edit.Length;
            }

            builder.Append(Text, position, Text.Length - position);
            return builder.ToString();
        }

        // ---- scanning ----------------------------------------------------------------------

        private static void FindInitializeComponent(string text, out int bodyStart, out int bodyEnd)
        {
            int method = text.IndexOf("void InitializeComponent()", StringComparison.Ordinal);
            if (method < 0)
                throw new DesignerException("The file does not contain 'void InitializeComponent()'.");

            int open = text.IndexOf('{', method);
            if (open < 0)
                throw new DesignerException("InitializeComponent has no body.");

            int close = MatchBrace(text, open);
            bodyStart = open + 1;
            bodyEnd = close;
        }

        private static void FindClass(string text, int methodStart, out string className,
            out string namespaceName, out int classEnd)
        {
            string before = text.Substring(0, methodStart);

            Match classMatch = Regex.Match(before,
                @"(?<![A-Za-z0-9_])(?:partial\s+)?class\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)",
                RegexOptions.RightToLeft);
            if (!classMatch.Success)
                throw new DesignerException("The class that owns InitializeComponent was not found.");

            className = classMatch.Groups["name"].Value;

            Match namespaceMatch = Regex.Match(before,
                @"(?<![A-Za-z0-9_])namespace\s+(?<name>[A-Za-z_][A-Za-z0-9_\.]*)",
                RegexOptions.RightToLeft);
            namespaceName = namespaceMatch.Success ? namespaceMatch.Groups["name"].Value : string.Empty;

            int open = text.IndexOf('{', classMatch.Index);
            if (open < 0 || open > methodStart)
                throw new DesignerException("The class that owns InitializeComponent has no body.");

            classEnd = MatchBrace(text, open) + 1;
        }

        private static int MatchBrace(string text, int open)
        {
            int depth = 0;
            for (int i = open; i < text.Length; i++)
            {
                char c = text[i];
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

            throw new DesignerException("A brace is not balanced.");
        }

        private static void ScanStatements(string text, int start, int end, string rootName,
            HashSet<string> componentNames, List<DesignerStatement> statements)
        {
            int i = start;
            int pendingStart = -1;
            int depth = 0;
            bool inString = false;
            bool inVerbatim = false;
            bool inChar = false;
            bool inLineComment = false;
            bool inBlockComment = false;

            while (i < end)
            {
                char c = text[i];
                char next = i + 1 < end ? text[i + 1] : '\0';

                if (inLineComment)
                {
                    if (c == '\n')
                        inLineComment = false;
                    i++;
                    continue;
                }

                if (inBlockComment)
                {
                    if (c == '*' && next == '/')
                    {
                        inBlockComment = false;
                        i += 2;
                        continue;
                    }
                    i++;
                    continue;
                }

                if (inString)
                {
                    if (inVerbatim)
                    {
                        if (c == '"' && next == '"')
                        {
                            i += 2;
                            continue;
                        }
                        if (c == '"')
                            inString = false;
                        i++;
                        continue;
                    }

                    if (c == '\\')
                    {
                        i += 2;
                        continue;
                    }
                    if (c == '"')
                        inString = false;
                    i++;
                    continue;
                }

                if (inChar)
                {
                    if (c == '\\')
                    {
                        i += 2;
                        continue;
                    }
                    if (c == '\'')
                        inChar = false;
                    i++;
                    continue;
                }

                if (c == '/' && next == '/')
                {
                    if (pendingStart < 0)
                    {
                        int lineEnd = LineEndOf(text, i, end);
                        statements.Add(DesignerStatement.Comment(text, LineStartOf(text, i), i, lineEnd));
                    }

                    inLineComment = true;
                    i += 2;
                    continue;
                }

                if (c == '/' && next == '*')
                {
                    inBlockComment = true;
                    i += 2;
                    continue;
                }

                if (c == '@' && next == '"')
                {
                    inString = true;
                    inVerbatim = true;
                    i += 2;
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    inVerbatim = false;
                    i++;
                    continue;
                }

                if (c == '\'')
                {
                    inChar = true;
                    i++;
                    continue;
                }

                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (pendingStart < 0)
                    pendingStart = i;

                if (c == '(' || c == '[' || c == '{')
                {
                    depth++;
                }
                else if (c == ')' || c == ']' || c == '}')
                {
                    depth--;
                }
                else if (c == ';' && depth == 0)
                {
                    int statementEnd = i + 1;
                    statements.Add(DesignerStatement.Code(text, pendingStart, statementEnd,
                        LineStartOf(text, pendingStart), LineEndOf(text, statementEnd, end),
                        rootName, componentNames));
                    pendingStart = -1;
                }

                i++;
            }
        }

        private static void ScanFields(string text, int start, int end, List<DesignerField> fields)
        {
            int position = start;
            while (position < end)
            {
                int lineEnd = LineEndOf(text, position, end);
                string line = text.Substring(position, lineEnd - position).TrimEnd('\r', '\n');
                Match match = FieldRegex.Match(line);
                if (match.Success)
                {
                    fields.Add(new DesignerField(match.Groups["name"].Value, match.Groups["type"].Value,
                        match.Groups["indent"].Value, position, lineEnd));
                }

                position = lineEnd;
            }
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

        private string FindIndent()
        {
            DesignerStatement first = _statements.FirstOrDefault(statement => !statement.IsComment);
            if (first == null)
                return "            ";

            string line = Text.Substring(first.LineStart, first.Start - first.LineStart);
            return line.Length == 0 ? "            " : line;
        }

        private int FindRootBlockStart(string rootName)
        {
            if (string.IsNullOrEmpty(rootName))
                return -1;

            int index = _statements.FindIndex(statement =>
                statement.IsComment &&
                string.Equals(statement.CommentName, rootName, StringComparison.Ordinal));
            if (index < 0)
                return -1;

            int start = index;
            if (start > 0 && _statements[start - 1].IsComment && IsSeparator(_statements[start - 1]))
                start--;
            if (start > 0 && _statements[start - 1].IsComment && IsSeparator(_statements[start - 1]))
                start--;

            return _statements[start].LineStart;
        }

        private static bool IsSeparator(DesignerStatement statement)
        {
            return statement.IsComment && string.IsNullOrEmpty(statement.CommentName) &&
                   statement.Text.Trim() == "//";
        }

        private sealed class DesignerEdit
        {
            public DesignerEdit(int start, int length, string text)
            {
                Start = start;
                Length = length;
                Text = text;
            }

            public int Start { get; }
            public int Length { get; }
            public string Text { get; }
        }
    }

    /// <summary>One statement or line comment of <c>InitializeComponent</c>.</summary>
    internal sealed class DesignerStatement
    {
        private DesignerStatement()
        {
        }

        public int Start { get; private set; }
        public int End { get; private set; }
        public int LineStart { get; private set; }
        public int LineEnd { get; private set; }
        public string Text { get; private set; }
        public bool IsComment { get; private set; }
        public bool IsEvent { get; private set; }
        public string ComponentName { get; private set; }
        public string MemberName { get; private set; }
        public string ChildName { get; private set; }
        public string CommentName { get; private set; }
        public string EventName { get; private set; }
        public string HandlerName { get; private set; }

        public static DesignerStatement Comment(string text, int lineStart, int start, int end)
        {
            string line = text.Substring(start, end - start).TrimEnd('\r', '\n');
            string trimmed = line.Trim();
            string name = null;
            if (trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                string body = trimmed.Substring(2).Trim();
                if (body.Length > 0 && IsIdentifier(body))
                    name = body;
            }

            return new DesignerStatement
            {
                IsComment = true,
                Start = start,
                End = end,
                LineStart = lineStart,
                LineEnd = end,
                Text = line,
                CommentName = name
            };
        }

        public static DesignerStatement Code(string text, int start, int end, int lineStart, int lineEnd,
            string rootName, HashSet<string> componentNames)
        {
            string statement = text.Substring(start, end - start);
            string trimmed = statement.TrimStart();

            DesignerStatement result = new DesignerStatement
            {
                Start = start,
                End = end,
                LineStart = lineStart,
                LineEnd = lineEnd,
                Text = statement
            };

            Match match = Regex.Match(trimmed, @"^this\.([A-Za-z_][A-Za-z0-9_]*)\.Controls\.Add\(this\.([A-Za-z_][A-Za-z0-9_]*)\)");
            if (match.Success)
            {
                result.ComponentName = match.Groups[1].Value;
                result.MemberName = "Controls.Add";
                result.ChildName = match.Groups[2].Value;
                return result;
            }

            // this.ok.Click += new System.EventHandler(this.ok_Click);
            // this.Load += new System.EventHandler(this.Form1_Load);
            match = Regex.Match(trimmed,
                @"^this\.([A-Za-z_][A-Za-z0-9_]*)\.([A-Za-z_][A-Za-z0-9_]*)\s*\+=\s*" +
                @"(?:new\s+[A-Za-z_][A-Za-z0-9_\.]*(?:<[^>]+>)?\s*\(\s*)?this\.([A-Za-z_][A-Za-z0-9_]*)");
            if (match.Success)
            {
                result.ComponentName = match.Groups[1].Value;
                result.EventName = match.Groups[2].Value;
                result.HandlerName = match.Groups[3].Value;
                result.IsEvent = true;
                return result;
            }

            match = Regex.Match(trimmed,
                @"^this\.([A-Za-z_][A-Za-z0-9_]*)\s*\+=\s*" +
                @"(?:new\s+[A-Za-z_][A-Za-z0-9_\.]*(?:<[^>]+>)?\s*\(\s*)?this\.([A-Za-z_][A-Za-z0-9_]*)");
            if (match.Success)
            {
                result.ComponentName = rootName;
                result.EventName = match.Groups[1].Value;
                result.HandlerName = match.Groups[2].Value;
                result.IsEvent = true;
                return result;
            }

            match = Regex.Match(trimmed, @"^this\.Controls\.Add\(this\.([A-Za-z_][A-Za-z0-9_]*)\)");
            if (match.Success)
            {
                result.ComponentName = rootName;
                result.MemberName = "Controls.Add";
                result.ChildName = match.Groups[1].Value;
                return result;
            }

            match = Regex.Match(trimmed, @"^this\.([A-Za-z_][A-Za-z0-9_]*)\.(SuspendLayout|ResumeLayout)\(");
            if (match.Success)
            {
                result.ComponentName = match.Groups[1].Value;
                result.MemberName = match.Groups[2].Value;
                return result;
            }

            match = Regex.Match(trimmed, @"^this\.(SuspendLayout|ResumeLayout)\(");
            if (match.Success)
            {
                result.ComponentName = rootName;
                result.MemberName = match.Groups[1].Value;
                return result;
            }

            match = Regex.Match(trimmed, @"^this\.([A-Za-z_][A-Za-z0-9_]*)\.([A-Za-z_][A-Za-z0-9_]*)\s*=");
            if (match.Success)
            {
                result.ComponentName = match.Groups[1].Value;
                result.MemberName = match.Groups[2].Value;
                return result;
            }

            // A single dot after 'this' is either the creation of a control (the name is a field
            // of the form) or a property of the form itself (ClientSize, Text, Name, ...).
            match = Regex.Match(trimmed, @"^this\.([A-Za-z_][A-Za-z0-9_]*)\s*=");
            if (match.Success)
            {
                string name = match.Groups[1].Value;
                if (componentNames != null && componentNames.Contains(name))
                {
                    result.ComponentName = name;
                    result.MemberName = null;
                }
                else
                {
                    result.ComponentName = rootName;
                    result.MemberName = name;
                }

                return result;
            }

            return result;
        }

        private static bool IsIdentifier(string text)
        {
            if (text.Length == 0)
                return false;
            if (!char.IsLetter(text[0]) && text[0] != '_')
                return false;
            for (int i = 1; i < text.Length; i++)
            {
                if (!char.IsLetterOrDigit(text[i]) && text[i] != '_')
                    return false;
            }
            return true;
        }
    }

    /// <summary>One <c>private</c> field declaration of the form class.</summary>
    internal sealed class DesignerField
    {
        public DesignerField(string name, string typeName, string indent, int lineStart, int lineEnd)
        {
            Name = name;
            TypeName = typeName;
            Indent = indent;
            LineStart = lineStart;
            LineEnd = lineEnd;
        }

        public string Name { get; }
        public string TypeName { get; }
        public string Indent { get; }
        public int LineStart { get; }
        public int LineEnd { get; }
    }
}
