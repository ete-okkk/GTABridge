using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Patches the event statements of a <c>*.Designer.cs</c>: adds the <c>+=</c> line, changes its
    /// handler or removes it, leaving the rest of the file untouched.
    /// </summary>
    /// <remarks>
    /// The line has the shape the WinForms designer emits:
    /// <code>this.btnClose.Click += new System.EventHandler(this.btnClose_Click);</code>
    /// It goes after the last property of the control block, because the designer writes events
    /// after properties. A form event uses <c>this.Load</c> instead of <c>this.form.Load</c>.
    /// </remarks>
    internal static class DesignerEventWriter
    {
        /// <summary>Returns <paramref name="text"/> with <paramref name="binding"/> applied.</summary>
        /// <exception cref="DesignerException">
        /// The file has no <c>InitializeComponent</c>, or the control is not in the file yet (a
        /// control added from the toolbox that has not been saved).
        /// </exception>
        public static string Update(string text, string className, DesignerEventBinding binding)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            if (binding == null)
                throw new ArgumentNullException(nameof(binding));

            // First pass: the field declarations tell the scanner which 'this.x = ...' statements
            // create a control and which ones are properties of the form. The event writer needs
            // that to find the block of the control and to refuse a control that is not saved yet.
            DesignerSource first = DesignerSource.Parse(text, className);
            HashSet<string> names = new HashSet<string>(
                first.Fields.Select(field => field.Name), StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(className))
                names.Add(className);

            DesignerSource source = DesignerSource.Parse(text, className, names);

            List<DesignerStatement> existing = source.StatementsFor(binding.ComponentName)
                .Where(statement => statement.IsEvent &&
                                    string.Equals(statement.EventName, binding.EventName, StringComparison.Ordinal))
                .ToList();

            if (string.IsNullOrEmpty(binding.HandlerName))
            {
                foreach (DesignerStatement statement in existing)
                    source.Remove(statement.LineStart, statement.LineEnd - statement.LineStart);

                return source.Apply();
            }

            if (existing.Count > 0)
            {
                foreach (DesignerStatement statement in existing)
                {
                    if (string.Equals(statement.HandlerName, binding.HandlerName, StringComparison.Ordinal))
                        continue;

                    string updated = ReplaceHandler(statement.Text, statement.HandlerName, binding.HandlerName);
                    source.Replace(statement.Start, statement.End - statement.Start, updated);
                }

                return source.Apply();
            }

            if (!binding.IsRoot && source.FindCreation(binding.ComponentName) == null)
            {
                throw new DesignerException(
                    "The control '" + binding.ComponentName + "' is not in the .Designer.cs yet. " +
                    "Save the form before wiring its events.");
            }

            string newline = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            string line = source.Indent + EventLine(binding) + newline;

            DesignerStatement after = FindInsertionPoint(source, binding);
            if (after != null)
                source.Insert(after.LineEnd, line);
            else
                source.Insert(source.MethodBodyEnd, newline + line);

            return source.Apply();
        }

        private static string EventLine(DesignerEventBinding binding)
        {
            string target = binding.IsRoot
                ? "this." + binding.EventName
                : "this." + binding.ComponentName + "." + binding.EventName;

            return target + " += new " + TypeName(binding.EventType) + "(this." + binding.HandlerName + ");";
        }

        private static DesignerStatement FindInsertionPoint(DesignerSource source, DesignerEventBinding binding)
        {
            // Events are written after the properties of the block and before Controls.Add /
            // ResumeLayout, which is where the WinForms designer puts them.
            List<DesignerStatement> properties = source.StatementsFor(binding.ComponentName)
                .Where(statement => !statement.IsComment && !statement.IsEvent &&
                                    !string.IsNullOrEmpty(statement.MemberName) &&
                                    !string.Equals(statement.MemberName, "Controls.Add", StringComparison.Ordinal) &&
                                    !string.Equals(statement.MemberName, "SuspendLayout", StringComparison.Ordinal) &&
                                    !string.Equals(statement.MemberName, "ResumeLayout", StringComparison.Ordinal))
                .ToList();

            DesignerStatement last = properties.LastOrDefault();
            if (last != null)
                return last;

            return source.FindCreation(binding.ComponentName);
        }

        private static string ReplaceHandler(string statement, string oldHandler, string newHandler)
        {
            int plusEquals = statement.IndexOf("+=", StringComparison.Ordinal);
            if (plusEquals < 0 || string.IsNullOrEmpty(oldHandler))
                return statement;

            string head = statement.Substring(0, plusEquals + 2);
            string tail = statement.Substring(plusEquals + 2);
            tail = Regex.Replace(tail,
                @"this\." + Regex.Escape(oldHandler) + @"(?![A-Za-z0-9_])",
                "this." + newHandler);

            return head + tail;
        }

        private static string TypeName(Type type)
        {
            if (type == null)
                return "System.EventHandler";

            if (type.IsGenericType)
            {
                string name = type.GetGenericTypeDefinition().FullName ?? type.Name;
                int tick = name.IndexOf('`');
                if (tick >= 0)
                    name = name.Substring(0, tick);

                Type[] arguments = type.GetGenericArguments();
                return name.Replace('+', '.') + "<" +
                       string.Join(", ", arguments.Select(TypeName).ToArray()) + ">";
            }

            return (type.FullName ?? type.Name).Replace('+', '.');
        }
    }
}
