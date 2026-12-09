using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Writes the changes made in the designer back to a <c>*.Designer.cs</c>.
    /// </summary>
    /// <remarks>
    /// The form is loaded as a compiled type, so the design surface cannot serialize the controls
    /// that the constructor already created (the framework marks them as inherited and read-only).
    /// Instead of regenerating the file, this writer compares the snapshot taken at load with the
    /// live form at save and edits only the statements that changed. A save without edits returns
    /// the original text, byte for byte, which is what the round-trip test checks.
    /// <para>
    /// The supported edits are the ones the property grid and the toolbox produce: a changed
    /// property value, a renamed control, a control added from the toolbox and a control removed.
    /// Event handlers are D1.5.
    /// </para>
    /// </remarks>
    public static class DesignerWriter
    {
        private static readonly Regex ThisReference = new Regex(
            @"(?<![A-Za-z0-9_])this\.(?<name>[A-Za-z_][A-Za-z0-9_]*)(?![A-Za-z0-9_])",
            RegexOptions.Compiled);

        /// <summary>
        /// Returns the text of <paramref name="sourceText"/> with the differences between
        /// <paramref name="before"/> and the current state of <paramref name="root"/> applied.
        /// </summary>
        public static string Write(Control root, DesignerSnapshot before, string sourceText)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));
            if (before == null)
                throw new ArgumentNullException(nameof(before));
            if (sourceText == null)
                throw new ArgumentNullException(nameof(sourceText));

            DesignerSnapshot after = DesignerSnapshot.Capture(root);
            Dictionary<object, DesignerComponent> beforeByComponent = before.Components
                .ToDictionary(component => component.Component);

            // Renames first: they change the length of the text, so every other edit is computed
            // against the renamed file.
            string text = sourceText;
            foreach (DesignerComponent component in after.Components)
            {
                DesignerComponent old;
                if (beforeByComponent.TryGetValue(component.Component, out old) &&
                    !string.Equals(old.Name, component.Name, StringComparison.Ordinal))
                {
                    text = Rename(text, old.Name, component.Name);
                }
            }

            HashSet<string> names = new HashSet<string>(
                before.Components.Select(component => component.Name)
                    .Concat(after.Components.Select(component => component.Name)),
                StringComparer.Ordinal);
            DesignerSource source = DesignerSource.Parse(text, after.RootName, names);

            Dictionary<object, DesignerComponent> afterByComponent = after.Components
                .ToDictionary(component => component.Component);

            // Removed controls: their field, creation, block and Controls.Add go away.
            foreach (DesignerComponent component in before.Components)
            {
                if (!afterByComponent.ContainsKey(component.Component) && !component.IsRoot)
                    RemoveComponent(source, component);
            }

            // Changed properties on controls that are still there.
            foreach (DesignerComponent component in after.Components)
            {
                DesignerComponent old;
                if (beforeByComponent.TryGetValue(component.Component, out old))
                    ApplyPropertyChanges(source, component, old);
            }

            // New controls, in depth-first order so a parent block exists before its children.
            foreach (DesignerComponent component in after.Components)
            {
                if (!beforeByComponent.ContainsKey(component.Component))
                    AddComponent(source, after, component);
            }

            return source.Apply();
        }

        /// <summary>Applies <see cref="Write"/> and saves the file, keeping its encoding.</summary>
        public static void Save(Control root, DesignerSnapshot before, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new DesignerException("No destination file was given.");

            string full;
            try
            {
                full = Path.GetFullPath(path);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                throw new DesignerException("Invalid designer file path: " + path, ex);
            }

            if (!File.Exists(full))
                throw new DesignerException("The designer file does not exist: " + full);

            byte[] bytes = File.ReadAllBytes(full);
            int preamble;
            Encoding encoding = DetectEncoding(bytes, out preamble);
            string text = encoding.GetString(bytes, preamble, bytes.Length - preamble);

            string updated = Write(root, before, text);
            if (string.Equals(updated, text, StringComparison.Ordinal))
                return;

            byte[] body = encoding.GetBytes(updated);
            byte[] head = encoding.GetPreamble();
            byte[] output = new byte[head.Length + body.Length];
            Buffer.BlockCopy(head, 0, output, 0, head.Length);
            Buffer.BlockCopy(body, 0, output, head.Length, body.Length);
            File.WriteAllBytes(full, output);
        }

        private static string Rename(string text, string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || string.Equals(oldName, newName, StringComparison.Ordinal))
                return text;

            // this.old -> this.new
            text = ThisReference.Replace(text, match =>
                string.Equals(match.Groups["name"].Value, oldName, StringComparison.Ordinal)
                    ? "this." + newName
                    : match.Value);

            // private Type old; -> private Type new;
            string field = @"(?<![A-Za-z0-9_])private(\s+[A-Za-z_][A-Za-z0-9_\.]*(?:\[\])?)\s+" +
                           Regex.Escape(oldName) + @"(?![A-Za-z0-9_])\s*;";
            text = Regex.Replace(text, field, "private$1 " + newName + ";");

            // // old -> // new
            string header = @"(?m)^(\s*)//\s*" + Regex.Escape(oldName) + @"\s*$";
            text = Regex.Replace(text, header, "$1// " + newName);

            return text;
        }

        private static void ApplyPropertyChanges(DesignerSource source, DesignerComponent component,
            DesignerComponent old)
        {
            using (DesignerValueWriter writer = new DesignerValueWriter())
            {
                foreach (KeyValuePair<string, object> pair in component.Values)
                {
                    object oldValue;
                    if (!old.Values.TryGetValue(pair.Key, out oldValue))
                        continue;
                    if (ValuesEqual(oldValue, pair.Value))
                        continue;

                    string expression;
                    if (!writer.TryWrite(pair.Value, out expression))
                        continue;

                    SetProperty(source, component.Name, pair.Key, expression, component.IsRoot);
                }
            }
        }

        private static void SetProperty(DesignerSource source, string componentName, string propertyName,
            string expression, bool isRoot)
        {
            DesignerStatement statement = source.FindStatement(componentName, propertyName);
            if (statement != null)
            {
                int assignment = FindAssignment(statement.Text);
                if (assignment >= 0)
                {
                    int start = statement.Start + assignment + 1;
                    int end = statement.End - 1; // the semicolon
                    source.Replace(start, end - start, " " + expression);
                    return;
                }
            }

            InsertProperty(source, componentName, propertyName, expression, isRoot);
        }

        private static void InsertProperty(DesignerSource source, string componentName, string propertyName,
            string expression, bool isRoot)
        {
            string newline = NewLine(source);
            string prefix = isRoot ? "this." : "this." + componentName + ".";
            string line = source.Indent + prefix + propertyName + " = " + expression + ";" + newline;

            List<DesignerStatement> statements = source.StatementsFor(componentName)
                .Where(statement => !string.IsNullOrEmpty(statement.MemberName) &&
                                    !string.Equals(statement.MemberName, "Controls.Add", StringComparison.Ordinal) &&
                                    !string.Equals(statement.MemberName, "SuspendLayout", StringComparison.Ordinal) &&
                                    !string.Equals(statement.MemberName, "ResumeLayout", StringComparison.Ordinal))
                .ToList();

            DesignerStatement next = statements.FirstOrDefault(statement =>
                string.Compare(statement.MemberName, propertyName, StringComparison.OrdinalIgnoreCase) > 0);
            if (next != null)
            {
                source.Insert(next.LineStart, line);
                return;
            }

            DesignerStatement last = statements.LastOrDefault();
            if (last != null)
            {
                source.Insert(last.LineEnd, line);
                return;
            }

            DesignerStatement creation = source.FindCreation(componentName);
            if (creation != null)
            {
                source.Insert(creation.LineEnd, line);
                return;
            }

            int position = source.RootBlockStart >= 0 ? source.RootBlockStart : source.MethodBodyEnd;
            source.Insert(position, line);
        }

        private static void AddComponent(DesignerSource source, DesignerSnapshot snapshot,
            DesignerComponent component)
        {
            if (component.IsRoot)
                return;

            Control control = component.Control;
            if (control == null)
                return;

            AddField(source, component);
            AddCreation(source, component);

            bool hasChildren = control.Controls.Count > 0;
            if (hasChildren)
                AddSuspendLayout(source, component.Name);

            AddBlock(source, snapshot, component, hasChildren);
            AddControlsAdd(source, snapshot, component);
        }

        private static void AddField(DesignerSource source, DesignerComponent component)
        {
            string newline = NewLine(source);
            string indent = source.Fields.Count > 0 ? source.Fields[source.Fields.Count - 1].Indent : "        ";
            string line = indent + "private " + TypeName(component) + " " + component.Name + ";" + newline;

            if (source.Fields.Count > 0)
            {
                source.Insert(source.Fields[source.Fields.Count - 1].LineEnd, line);
            }
            else
            {
                source.Insert(source.ClassBodyEnd - 1, line);
            }
        }

        private static void AddCreation(DesignerSource source, DesignerComponent component)
        {
            string newline = NewLine(source);
            string line = source.Indent + "this." + component.Name + " = new " + TypeName(component) + "();" + newline;

            DesignerStatement last = source.Statements
                .Where(statement => !statement.IsComment &&
                                    !string.IsNullOrEmpty(statement.ComponentName) &&
                                    string.IsNullOrEmpty(statement.MemberName) &&
                                    statement.Text.IndexOf("new ", StringComparison.Ordinal) >= 0)
                .LastOrDefault();

            if (last != null)
                source.Insert(last.LineEnd, line);
            else
                source.Insert(source.MethodBodyStart, newline + line);
        }

        private static void AddSuspendLayout(DesignerSource source, string name)
        {
            string newline = NewLine(source);
            string line = source.Indent + "this." + name + ".SuspendLayout();" + newline;

            DesignerStatement last = source.Statements
                .Where(statement => !statement.IsComment &&
                                    !string.IsNullOrEmpty(statement.ComponentName) &&
                                    string.IsNullOrEmpty(statement.MemberName) &&
                                    statement.Text.IndexOf("new ", StringComparison.Ordinal) >= 0)
                .LastOrDefault();

            if (last != null)
                source.Insert(last.LineEnd, line);
            else
                source.Insert(source.MethodBodyStart, newline + line);
        }

        private static void AddBlock(DesignerSource source, DesignerSnapshot snapshot,
            DesignerComponent component, bool hasChildren)
        {
            string newline = NewLine(source);
            List<string> lines = new List<string>();
            lines.Add(source.Indent + "//");
            lines.Add(source.Indent + "// " + component.Name);
            lines.Add(source.Indent + "//");

            using (DesignerValueWriter writer = new DesignerValueWriter())
            {
                List<string> properties = component.Values.Keys
                    .Where(name => ShouldWrite(component, name, component.Values[name]))
                    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (string property in properties)
                {
                    string expression;
                    if (!writer.TryWrite(component.Values[property], out expression))
                        continue;

                    lines.Add(source.Indent + "this." + component.Name + "." + property + " = " +
                              expression + ";");
                }
            }

            if (hasChildren)
                lines.Add(source.Indent + "this." + component.Name + ".ResumeLayout(false);");

            string block = string.Join(newline, lines) + newline;
            if (source.RootBlockStart >= 0)
                source.Insert(source.RootBlockStart, block);
            else
                source.Insert(source.MethodBodyEnd, newline + block);
        }

        private static void AddControlsAdd(DesignerSource source, DesignerSnapshot snapshot,
            DesignerComponent component)
        {
            string newline = NewLine(source);
            bool parentIsRoot = string.Equals(component.ParentName, snapshot.RootName, StringComparison.Ordinal);
            string line = source.Indent +
                          (parentIsRoot
                              ? "this.Controls.Add(this." + component.Name + ");"
                              : "this." + component.ParentName + ".Controls.Add(this." + component.Name + ");") +
                          newline;

            DesignerStatement last = source.Statements
                .Where(statement => !statement.IsComment &&
                                    string.Equals(statement.MemberName, "Controls.Add", StringComparison.Ordinal) &&
                                    string.Equals(statement.ComponentName, component.ParentName, StringComparison.Ordinal))
                .LastOrDefault();

            if (last != null)
            {
                source.Insert(last.LineEnd, line);
                return;
            }

            DesignerStatement next = source.StatementsFor(component.ParentName)
                .FirstOrDefault(statement =>
                    string.Compare(statement.MemberName, "Controls.Add", StringComparison.OrdinalIgnoreCase) > 0);
            if (next != null)
            {
                source.Insert(next.LineStart, line);
                return;
            }

            int position = source.RootBlockStart >= 0 ? source.RootBlockStart : source.MethodBodyEnd;
            source.Insert(position, line);
        }

        private static void RemoveComponent(DesignerSource source, DesignerComponent component)
        {
            DesignerField field = source.FindField(component.Name);
            if (field != null)
                source.Remove(field.LineStart, field.LineEnd - field.LineStart);

            foreach (DesignerStatement header in source.FindCommentHeader(component.Name).ToList())
                source.Remove(header.LineStart, header.LineEnd - header.LineStart);

            foreach (DesignerStatement statement in source.StatementsFor(component.Name).ToList())
                source.Remove(statement.LineStart, statement.LineEnd - statement.LineStart);

            foreach (DesignerStatement add in source.FindControlsAdd(component.Name).ToList())
                source.Remove(add.LineStart, add.LineEnd - add.LineStart);
        }

        private static bool ShouldWrite(DesignerComponent component, string name, object value)
        {
            if (string.Equals(name, "Name", StringComparison.Ordinal) ||
                string.Equals(name, "Location", StringComparison.Ordinal) ||
                string.Equals(name, "Size", StringComparison.Ordinal) ||
                string.Equals(name, "TabIndex", StringComparison.Ordinal))
                return true;

            PropertyDescriptor descriptor;
            if (!component.Descriptors.TryGetValue(name, out descriptor))
                return false;

            DefaultValueAttribute defaultValue =
                (DefaultValueAttribute)descriptor.Attributes[typeof(DefaultValueAttribute)];
            if (defaultValue != null)
                return !ValuesEqual(defaultValue.Value, value);

            Control control = component.Control;
            if (control == null)
                return true;

            try
            {
                using (Control instance = (Control)Activator.CreateInstance(control.GetType()))
                {
                    // The descriptor comes from the design surface and cannot read a fresh
                    // instance ("the object does not match the target type"); use the runtime
                    // descriptor of the default instance instead.
                    PropertyDescriptor runtime = TypeDescriptor.GetProperties(instance)[name];
                    if (runtime == null)
                        return true;

                    object expected = runtime.GetValue(instance);
                    return !ValuesEqual(expected, value);
                }
            }
            catch (Exception)
            {
                return true;
            }
        }

        private static bool ValuesEqual(object left, object right)
        {
            if (ReferenceEquals(left, right))
                return true;
            if (left == null || right == null)
                return false;

            Array leftArray = left as Array;
            Array rightArray = right as Array;
            if (leftArray != null || rightArray != null)
            {
                if (leftArray == null || rightArray == null || leftArray.Length != rightArray.Length)
                    return false;

                for (int i = 0; i < leftArray.Length; i++)
                {
                    if (!ValuesEqual(leftArray.GetValue(i), rightArray.GetValue(i)))
                        return false;
                }

                return true;
            }

            return left.Equals(right);
        }

        private static int FindAssignment(string text)
        {
            int depth = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '(' || c == '[' || c == '{')
                {
                    depth++;
                }
                else if (c == ')' || c == ']' || c == '}')
                {
                    depth--;
                }
                else if (c == '=' && depth == 0)
                {
                    char previous = i > 0 ? text[i - 1] : '\0';
                    char next = i + 1 < text.Length ? text[i + 1] : '\0';
                    if (previous != '=' && previous != '!' && previous != '<' && previous != '>' &&
                        next != '=' && next != '>')
                        return i;
                }
            }

            return -1;
        }

        private static string TypeName(DesignerComponent component)
        {
            return (component.TypeName ?? string.Empty).Replace('+', '.');
        }

        private static string NewLine(DesignerSource source)
        {
            return source.Text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
        }

        private static Encoding DetectEncoding(byte[] bytes, out int preamble)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                preamble = 3;
                return new UTF8Encoding(true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                preamble = 2;
                return new UnicodeEncoding(false, true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                preamble = 2;
                return new UnicodeEncoding(true, true);
            }

            preamble = 0;
            return new UTF8Encoding(false);
        }
    }
}
