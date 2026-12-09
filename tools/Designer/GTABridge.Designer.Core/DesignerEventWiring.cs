using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Applies an event binding to the two source files of a form: the <c>+=</c> line in the
    /// <c>*.Designer.cs</c> and the handler method in the code-behind <c>*.cs</c>.
    /// </summary>
    /// <remarks>
    /// The code-behind is <c>Form.cs</c> next to <c>Form.Designer.cs</c>. If that file does not
    /// exist, the folder is searched for the partial class, so a project that keeps the form in a
    /// differently named file still works. The class name comes from the designer file, not from
    /// the form's <c>Name</c> property, because the two can differ.
    /// <para>
    /// Both files keep their encoding and line endings (see <see cref="DesignerFile"/>). A file
    /// whose text does not change is not rewritten, so wiring the same handler twice is harmless.
    /// </para>
    /// </remarks>
    public sealed class DesignerEventWiring
    {
        /// <summary>Resolves the code-behind of <paramref name="designerPath"/>.</summary>
        /// <exception cref="DesignerException">The designer file is missing or has no class.</exception>
        public DesignerEventWiring(string designerPath)
        {
            if (string.IsNullOrWhiteSpace(designerPath))
                throw new ArgumentNullException(nameof(designerPath));

            DesignerPath = Path.GetFullPath(designerPath);
            if (!File.Exists(DesignerPath))
                throw new DesignerException("The designer file does not exist: " + DesignerPath);

            DesignerSource source = DesignerSource.Parse(DesignerFile.Read(DesignerPath), string.Empty);
            ClassName = source.ClassName;
            if (string.IsNullOrEmpty(ClassName))
                throw new DesignerException("The designer file does not declare a class: " + DesignerPath);

            CodeBehindPath = ResolveCodeBehind(DesignerPath, ClassName);
        }

        /// <summary>The <c>*.Designer.cs</c> that receives the <c>+=</c> lines.</summary>
        public string DesignerPath { get; }

        /// <summary>The <c>*.cs</c> that receives the handler methods.</summary>
        public string CodeBehindPath { get; }

        /// <summary>Name of the partial class declared by the designer file.</summary>
        public string ClassName { get; }

        /// <summary>
        /// Opens the code file at the handler. Tests replace it so they do not launch an editor;
        /// the default starts the application associated with <c>.cs</c> and falls back to Notepad.
        /// </summary>
        public Func<string, int, bool> FileOpener { get; set; }

        /// <summary>
        /// Writes <paramref name="binding"/> to both files. Returns whether any file changed.
        /// </summary>
        /// <exception cref="DesignerException">A file is missing or the binding cannot be written.</exception>
        public bool Apply(DesignerEventBinding binding)
        {
            if (binding == null)
                throw new ArgumentNullException(nameof(binding));

            bool changed = false;

            // The method goes first: a += line that points at a method that does not exist would
            // break the next build if the designer file were written and the code file were not.
            if (!string.IsNullOrEmpty(binding.HandlerName))
                changed |= EnsureHandler(binding);

            changed |= DesignerFile.Update(DesignerPath,
                text => DesignerEventWriter.Update(text, ClassName, binding));

            return changed;
        }

        /// <summary>
        /// Adds the handler method to the code-behind if it is not there. Returns whether the file
        /// changed.
        /// </summary>
        /// <exception cref="DesignerException">The code-behind is missing or has no matching class.</exception>
        public bool EnsureHandler(DesignerEventBinding binding)
        {
            if (binding == null)
                throw new ArgumentNullException(nameof(binding));
            if (string.IsNullOrEmpty(binding.HandlerName))
                return false;

            if (!File.Exists(CodeBehindPath))
            {
                throw new DesignerException(
                    "The code-behind file was not found: " + CodeBehindPath + "." + Environment.NewLine +
                    "The event handler cannot be created. Add the partial class file next to the designer file.");
            }

            return DesignerFile.Update(CodeBehindPath,
                text => DesignerCodeFile.EnsureHandler(text, ClassName, binding));
        }

        /// <summary>Path and 1-based line of <paramref name="handlerName"/> in the code-behind.</summary>
        /// <exception cref="DesignerException">The code-behind is missing.</exception>
        public DesignerCodeLocation LocateHandler(string handlerName)
        {
            if (string.IsNullOrEmpty(handlerName) || !File.Exists(CodeBehindPath))
                return null;

            string text = DesignerFile.Read(CodeBehindPath);
            int line = DesignerCodeFile.FindHandlerLine(text, ClassName, handlerName);
            return new DesignerCodeLocation(CodeBehindPath, line);
        }

        /// <summary>Opens the code-behind at the handler (the whole file when the line is unknown).</summary>
        public bool OpenHandler(string handlerName)
        {
            DesignerCodeLocation location = LocateHandler(handlerName);
            if (location == null)
                return false;

            return Open(location.Path, location.Line);
        }

        /// <summary>Opens the code-behind; <paramref name="lineNumber"/> is 1-based, 0 means the top.</summary>
        public bool OpenFile(int lineNumber)
        {
            if (!File.Exists(CodeBehindPath))
                return false;

            return Open(CodeBehindPath, lineNumber);
        }

        private bool Open(string path, int line)
        {
            Func<string, int, bool> opener = FileOpener ?? DefaultOpen;
            return opener(path, line);
        }

        private static bool DefaultOpen(string path, int line)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
                return true;
            }
            catch (Exception)
            {
                try
                {
                    Process.Start("notepad.exe", path);
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private static string ResolveCodeBehind(string designerPath, string className)
        {
            string directory = Path.GetDirectoryName(designerPath) ?? string.Empty;
            string fileName = Path.GetFileName(designerPath);
            const string suffix = ".Designer.cs";

            string derived = fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                ? Path.Combine(directory, fileName.Substring(0, fileName.Length - suffix.Length) + ".cs")
                : Path.ChangeExtension(designerPath, ".cs");
            if (File.Exists(derived))
                return derived;

            if (Directory.Exists(directory))
            {
                foreach (string candidate in Directory.GetFiles(directory, "*.cs"))
                {
                    if (candidate.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                        continue;

                    try
                    {
                        string text = File.ReadAllText(candidate);
                        if (Regex.IsMatch(text,
                            @"(?<![A-Za-z0-9_])(?:partial\s+)?class\s+" + Regex.Escape(className) +
                            @"(?![A-Za-z0-9_])"))
                        {
                            return candidate;
                        }
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                    {
                        // A file that cannot be read cannot be the code-behind; keep looking.
                    }
                }
            }

            return derived;
        }
    }

    /// <summary>Path and 1-based line of a handler method in a code file.</summary>
    public sealed class DesignerCodeLocation
    {
        /// <summary>Creates the location; a line of <c>-1</c> means it was not found.</summary>
        public DesignerCodeLocation(string path, int line)
        {
            Path = path;
            Line = line;
        }

        /// <summary>Full path of the code file.</summary>
        public string Path { get; }

        /// <summary>1-based line of the method, or <c>-1</c> when it was not found.</summary>
        public int Line { get; }
    }
}
