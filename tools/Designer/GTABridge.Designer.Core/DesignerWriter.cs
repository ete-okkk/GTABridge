using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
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
    /// The supported edits are the ones the designer produces: a changed property value, a
    /// renamed control, a control added from the toolbox, a control removed and a z-order change
    /// (the <c>Controls.Add</c> lines are rewritten in the new order). Event handlers are written
    /// by <see cref="DesignerEventWiring"/>.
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
            HashSet<object> matchedBefore;
            Dictionary<object, DesignerComponent> pairs = PairComponents(before, after, out matchedBefore);

            // Renames first: they change the length of the text, so every other edit is computed
            // against the renamed file.
            string text = sourceText;
            foreach (DesignerComponent component in after.Components)
            {
                DesignerComponent old;
                if (pairs.TryGetValue(component.Component, out old) &&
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

            // Removed controls: their field, creation, block and Controls.Add go away. A line can
            // belong to two removed controls (a child's Controls.Add is also a statement of its
            // parent), so a line is removed once.
            HashSet<int> removedLines = new HashSet<int>();
            foreach (DesignerComponent component in before.Components)
            {
                if (!matchedBefore.Contains(component.Component) && !component.IsRoot)
                    RemoveComponent(source, component, removedLines);
            }

            // Changed properties on controls that are still there.
            foreach (DesignerComponent component in after.Components)
            {
                DesignerComponent old;
                if (pairs.TryGetValue(component.Component, out old))
                    ApplyPropertyChanges(source, component, old);
            }

            // New controls, in depth-first order so a parent block exists before its children.
            foreach (DesignerComponent component in after.Components)
            {
                if (!pairs.ContainsKey(component.Component))
                    AddComponent(source, after, component);
            }

            // The statements of a DesignerSource are fixed at parse time and adding a control
            // inserts its own Controls.Add, so the z-order pass runs on the resulting text.
            string updated = source.Apply();
            DesignerSource final = DesignerSource.Parse(updated, after.RootName, names);
            ApplyZOrder(final, after, pairs);
            return final.Apply();
        }

        /// <summary>
        /// Pairs the components of two snapshots. Identity is the normal key; a component that
        /// was removed and restored by undo comes back as a new instance, so its name and type
        /// pair it with the one it replaces.
        /// </summary>
        private static Dictionary<object, DesignerComponent> PairComponents(DesignerSnapshot before,
            DesignerSnapshot after, out HashSet<object> matchedBefore)
        {
            Dictionary<object, DesignerComponent> beforeByComponent =
                new Dictionary<object, DesignerComponent>();
            Dictionary<string, DesignerComponent> beforeByName =
                new Dictionary<string, DesignerComponent>(StringComparer.Ordinal);

            foreach (DesignerComponent component in before.Components)
            {
                beforeByComponent[component.Component] = component;
                if (!string.IsNullOrEmpty(component.Name) && !beforeByName.ContainsKey(component.Name))
                    beforeByName.Add(component.Name, component);
            }

            Dictionary<object, DesignerComponent> pairs = new Dictionary<object, DesignerComponent>();
            matchedBefore = new HashSet<object>();
            List<DesignerComponent> pending = new List<DesignerComponent>();

            foreach (DesignerComponent component in after.Components)
            {
                DesignerComponent old;
                if (beforeByComponent.TryGetValue(component.Component, out old))
                {
                    pairs.Add(component.Component, old);
                    matchedBefore.Add(old.Component);
                }
                else
                {
                    pending.Add(component);
                }
            }

            foreach (DesignerComponent component in pending)
            {
                DesignerComponent old;
                if (!string.IsNullOrEmpty(component.Name) &&
                    beforeByName.TryGetValue(component.Name, out old) &&
                    !matchedBefore.Contains(old.Component) &&
                    string.Equals(old.TypeName, component.TypeName, StringComparison.Ordinal))
                {
                    pairs.Add(component.Component, old);
                    matchedBefore.Add(old.Component);
                }
            }

            return pairs;
        }

        /// <summary>
        /// Rewrites the <c>Controls.Add</c> lines of each parent when the z-order changed.
        /// </summary>
        /// <remarks>
        /// The order of the <c>Controls.Add</c> calls is the z-order: the first one is the front
        /// control. The file order at load is the snapshot's <see cref="DesignerComponent.Index"/>;
        /// controls added after the load are appended, so their current key follows the existing
        /// ones. The lines are then rewritten with the names in the new order.
        /// </remarks>
        private static void ApplyZOrder(DesignerSource source, DesignerSnapshot after,
            Dictionary<object, DesignerComponent> pairs)
        {
            Dictionary<string, int> beforeIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (DesignerComponent component in after.Components)
            {
                DesignerComponent old;
                if (pairs.TryGetValue(component.Component, out old))
                    beforeIndex[component.Name] = old.Index;
            }

            foreach (DesignerComponent parent in after.Components)
            {
                List<DesignerComponent> children = after.Components
                    .Where(component => !component.IsRoot &&
                                        string.Equals(component.ParentName, parent.Name, StringComparison.Ordinal))
                    .OrderBy(component => component.Index)
                    .ToList();
                if (children.Count < 2)
                    continue;

                List<DesignerStatement> adds = source.StatementsFor(parent.Name)
                    .Where(statement => string.Equals(statement.MemberName, "Controls.Add", StringComparison.Ordinal))
                    .ToList();
                if (adds.Count != children.Count)
                    continue;

                int next = children.Count;
                List<KeyValuePair<int, DesignerStatement>> ordered =
                    new List<KeyValuePair<int, DesignerStatement>>();
                foreach (DesignerStatement add in adds)
                {
                    int key;
                    if (!beforeIndex.TryGetValue(add.ChildName, out key))
                        key = next++;
                    ordered.Add(new KeyValuePair<int, DesignerStatement>(key, add));
                }

                ordered.Sort((left, right) => left.Key.CompareTo(right.Key));

                bool changed = false;
                for (int i = 0; i < ordered.Count; i++)
                {
                    if (!string.Equals(ordered[i].Value.ChildName, children[i].Name, StringComparison.Ordinal))
                    {
                        changed = true;
                        break;
                    }
                }

                if (!changed)
                    continue;

                for (int i = 0; i < ordered.Count; i++)
                {
                    DesignerStatement statement = ordered[i].Value;
                    string replacement = ReplaceChild(statement.Text, statement.ChildName, children[i].Name);
                    if (!string.Equals(replacement, statement.Text, StringComparison.Ordinal))
                        source.Replace(statement.Start, statement.End - statement.Start, replacement);
                }
            }
        }

        private static string ReplaceChild(string statement, string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || string.Equals(oldName, newName, StringComparison.Ordinal))
                return statement;

            return Regex.Replace(statement,
                @"this\." + Regex.Escape(oldName) + @"(?![A-Za-z0-9_])",
                "this." + newName);
        }

        /// <summary>Applies <see cref="Write"/> and saves the file, keeping its encoding.</summary>
        public static void Save(Control root, DesignerSnapshot before, string path)
        {
            DesignerFile.Update(path, text => Write(root, before, text));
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

                    // A value the control says it does not serialize is a copy derived from
                    // another property (FillColor follows SurfaceColor, TextColor follows
                    // ForeColor...). Writing it would freeze it and the base property would stop
                    // repainting anything at runtime. A statement that is already in the file is
                    // still updated: resetting a property to its default has to reach the file.
                    if (source.FindStatement(component.Name, pair.Key) == null &&
                        !component.ShouldSerialize(pair.Key))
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

            // The file already declares this control. It means the baseline was stale (a second
            // save in the same session before the baseline was refreshed); writing it again would
            // duplicate the field, the creation and the Controls.Add line and the file would no
            // longer compile.
            if (source.FindField(component.Name) != null)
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

            if (source.Fields.Count > 0)
            {
                DesignerField last = source.Fields[source.Fields.Count - 1];
                source.Insert(last.LineEnd,
                    last.Indent + "private " + TypeName(component) + " " + component.Name + ";" + newline);
                return;
            }

            // A file without fields (the one a new form starts with) has no field to append to.
            // The block goes right before the class' closing brace, with its own indentation and
            // a blank line above it, exactly where Visual Studio writes it.
            string indent = source.ClassIndent + "    ";
            string line = indent + "private " + TypeName(component) + " " + component.Name + ";" + newline;
            string prefix = string.Empty;
            if (!source.FieldsBlockStarted)
            {
                source.FieldsBlockStarted = true;
                if (!EndsWithBlankLine(source.Text.Substring(0, source.ClassBodyLineStart)))
                    prefix = newline;
            }

            source.Insert(source.ClassBodyLineStart, prefix + line);
        }

        private static void AddCreation(DesignerSource source, DesignerComponent component)
        {
            string newline = NewLine(source);
            string line = source.Indent + "this." + component.Name + " = new " + TypeName(component) + "();" + newline;

            DesignerStatement last = source.Statements
                .Where(statement => !statement.IsComment &&
                                    !statement.IsEvent &&
                                    !string.IsNullOrEmpty(statement.ComponentName) &&
                                    string.IsNullOrEmpty(statement.MemberName) &&
                                    statement.Text.IndexOf("new ", StringComparison.Ordinal) >= 0)
                .LastOrDefault();

            if (last != null)
                source.Insert(last.LineEnd, line);
            else
                InsertAtTheTop(source, line);
        }

        private static void AddSuspendLayout(DesignerSource source, string name)
        {
            string newline = NewLine(source);
            string line = source.Indent + "this." + name + ".SuspendLayout();" + newline;

            DesignerStatement last = source.Statements
                .Where(statement => !statement.IsComment &&
                                    !statement.IsEvent &&
                                    !string.IsNullOrEmpty(statement.ComponentName) &&
                                    string.IsNullOrEmpty(statement.MemberName) &&
                                    statement.Text.IndexOf("new ", StringComparison.Ordinal) >= 0)
                .LastOrDefault();

            if (last != null)
                source.Insert(last.LineEnd, line);
            else
                InsertAtTheTop(source, line);
        }

        /// <summary>
        /// Inserts a statement before the first line of <c>InitializeComponent</c>. Inserting at
        /// <see cref="DesignerSource.MethodBodyStart"/> (just after the brace) would add one
        /// newline per statement and leave a blank line between every control.
        /// </summary>
        private static void InsertAtTheTop(DesignerSource source, string line)
        {
            if (source.Statements.Count > 0)
                source.Insert(source.Statements[0].LineStart, line);
            else
                source.Insert(source.MethodBodyStart, NewLine(source) + line);
        }

        private static bool EndsWithBlankLine(string text)
        {
            int end = text.Length;
            while (end > 0 && (text[end - 1] == ' ' || text[end - 1] == '\t'))
                end--;

            if (end == 0 || text[end - 1] != '\n')
                return false;

            // Walk over the previous line: a blank line only has whitespace (and its \r).
            int i = end - 2;
            while (i >= 0 && (text[i] == ' ' || text[i] == '\t' || text[i] == '\r'))
                i--;

            return i >= 0 && text[i] == '\n';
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

            // A form with no Controls.Add lines of its own (a new form) gets them in its own
            // block, before ClientSize/Name/Text, not before the first statement that happens to
            // sort after "Controls.Add" (usually SuspendLayout).
            if (parentIsRoot && source.RootBlockStart >= 0)
            {
                source.Insert(source.RootBlockStart, line);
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

        private static void RemoveComponent(DesignerSource source, DesignerComponent component,
            HashSet<int> removedLines)
        {
            DesignerField field = source.FindField(component.Name);
            if (field != null)
                RemoveLine(source, removedLines, field.LineStart, field.LineEnd);

            foreach (DesignerStatement header in source.FindCommentHeader(component.Name).ToList())
                RemoveLine(source, removedLines, header.LineStart, header.LineEnd);

            foreach (DesignerStatement statement in source.StatementsFor(component.Name).ToList())
                RemoveLine(source, removedLines, statement.LineStart, statement.LineEnd);

            foreach (DesignerStatement add in source.FindControlsAdd(component.Name).ToList())
                RemoveLine(source, removedLines, add.LineStart, add.LineEnd);
        }

        private static void RemoveLine(DesignerSource source, HashSet<int> removedLines, int start,
            int end)
        {
            // Deleting a container and its children walks the child's Controls.Add twice: once as
            // the parent's statement and once as the child's add line. Applying the same removal
            // twice used to fail with "Two edits overlap at offset ...".
            if (removedLines.Add(start))
                source.Remove(start, end - start);
        }

        private static bool ShouldWrite(DesignerComponent component, string name, object value)
        {
            if (string.Equals(name, "Name", StringComparison.Ordinal) ||
                string.Equals(name, "Location", StringComparison.Ordinal) ||
                string.Equals(name, "Size", StringComparison.Ordinal) ||
                string.Equals(name, "TabIndex", StringComparison.Ordinal))
                return true;

            // Derived values are not written: see DesignerComponent.ShouldSerialize.
            if (!component.ShouldSerialize(name))
                return false;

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
    }
}
