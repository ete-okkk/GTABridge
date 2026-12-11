using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Creates a new WinForms form from scratch: <c>&lt;Name&gt;.cs</c> and
    /// <c>&lt;Name&gt;.Designer.cs</c>, ready for the designer and for the compiler.
    /// </summary>
    /// <remarks>
    /// The pair is exactly the one Visual Studio writes for a new form, so the designer's save path
    /// (<see cref="DesignerSource"/> + <see cref="DesignerWriter"/>) can edit it without special
    /// cases: <c>InitializeComponent</c> holds the form's properties, the fields block starts empty
    /// and every control added from the toolbox lands where Visual Studio would put it.
    /// <para>
    /// The folder has to be inside the project folder: an SDK-style project compiles the <c>.cs</c>
    /// files under its own directory, so a form written elsewhere would not compile and the
    /// designer would fail to find its type after the build.
    /// </para>
    /// </remarks>
    public static class DesignerFormScaffold
    {
        /// <summary>Suffix of the designer file.</summary>
        public const string DesignerSuffix = ".Designer.cs";

        private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
            "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
            "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
            "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
            "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
            "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
            "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw",
            "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using",
            "virtual", "void", "volatile", "while"
        };

        private static readonly HashSet<string> DeviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7",
            "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        /// <summary>True when <paramref name="name"/> is a valid C# class name for a form.</summary>
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            name = name.Trim();
            if (name.Length > 96 || !IsIdentifier(name) || Keywords.Contains(name))
                return false;

            return !DeviceNames.Contains(name);
        }

        /// <summary>
        /// Checks a request and throws a <see cref="DesignerException"/> with what has to be fixed.
        /// </summary>
        /// <param name="projectPath">Project (<c>*.csproj</c>) the form belongs to.</param>
        /// <param name="directory">Folder for the new files; it must be inside the project folder.</param>
        /// <param name="name">Class name of the form (<c>MenuForm</c>).</param>
        public static void Validate(string projectPath, string directory, string name)
        {
            string project = ValidateProject(projectPath);
            string folder = NormalizeDirectory(project, directory);

            if (!IsValidName(name))
            {
                throw new DesignerException(
                    "The form name '" + (name ?? string.Empty) + "' is not a valid class name: " +
                    "letters, digits and underscores only, no spaces, it cannot start with a digit " +
                    "and it cannot be a C# keyword.");
            }

            string code = Path.Combine(folder, name.Trim() + ".cs");
            string designer = Path.Combine(folder, name.Trim() + DesignerSuffix);
            if (File.Exists(code))
                throw new DesignerException("The file already exists: " + code);
            if (File.Exists(designer))
                throw new DesignerException("The file already exists: " + designer);
        }

        /// <summary>
        /// Writes <c>&lt;Name&gt;.cs</c> and <c>&lt;Name&gt;.Designer.cs</c>. Throws
        /// <see cref="DesignerException"/> when <see cref="Validate"/> would fail.
        /// </summary>
        public static FormScaffoldResult Create(string projectPath, string directory, string name)
        {
            Validate(projectPath, directory, name);

            string project = ValidateProject(projectPath);
            string folder = NormalizeDirectory(project, directory);
            string className = name.Trim();
            string namespaceName = NamespaceFor(project, folder);

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string codePath = Path.Combine(folder, className + ".cs");
            string designerPath = Path.Combine(folder, className + DesignerSuffix);

            // UTF-8 without BOM and CRLF: the same the compiler and Visual Studio accept and write,
            // and what DesignerWriter keeps when it edits the file.
            Encoding encoding = new UTF8Encoding(false);
            try
            {
                File.WriteAllText(codePath, CodeText(className, namespaceName), encoding);
                File.WriteAllText(designerPath, DesignerText(className, namespaceName), encoding);
            }
            catch (Exception)
            {
                TryDelete(designerPath);
                TryDelete(codePath);
                throw;
            }

            return new FormScaffoldResult(project, folder, className, namespaceName, codePath, designerPath);
        }

        /// <summary>
        /// Namespace Visual Studio would give the form: the project's <c>RootNamespace</c> plus the
        /// folders between the project and <paramref name="directory"/>.
        /// </summary>
        public static string NamespaceFor(string projectPath, string directory)
        {
            string project = ValidateProject(projectPath);
            string folder = Path.GetFullPath(directory);

            string root = ReadRootNamespace(project);
            List<string> parts = new List<string>();
            foreach (string part in root.Split('.'))
            {
                if (part.Trim().Length > 0)
                    parts.Add(SanitizeIdentifier(part.Trim()));
            }

            string projectDirectory = Path.GetFullPath(Path.GetDirectoryName(project));
            string relative = RelativeTo(folder, projectDirectory);
            if (!string.IsNullOrEmpty(relative))
            {
                foreach (string part in relative.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
                    parts.Add(SanitizeIdentifier(part));
            }

            return parts.Count == 0 ? "Forms" : string.Join(".", parts.ToArray());
        }

        /// <summary>Text of the <c>&lt;Name&gt;.cs</c> (code-behind).</summary>
        public static string CodeText(string name, string namespaceName)
        {
            string nl = "\r\n";
            StringBuilder text = new StringBuilder();
            text.Append("using System;").Append(nl);
            text.Append("using System.Windows.Forms;").Append(nl);
            text.Append(nl);
            text.Append("namespace ").Append(namespaceName).Append(nl);
            text.Append("{").Append(nl);
            text.Append("    public partial class ").Append(name).Append(" : Form").Append(nl);
            text.Append("    {").Append(nl);
            text.Append("        public ").Append(name).Append("()").Append(nl);
            text.Append("        {").Append(nl);
            text.Append("            InitializeComponent();").Append(nl);
            text.Append("        }").Append(nl);
            text.Append("    }").Append(nl);
            text.Append("}").Append(nl);
            return text.ToString();
        }

        /// <summary>Text of the <c>&lt;Name&gt;.Designer.cs</c>, in the shape the save path expects.</summary>
        public static string DesignerText(string name, string namespaceName)
        {
            string nl = "\r\n";
            StringBuilder text = new StringBuilder();
            text.Append("namespace ").Append(namespaceName).Append(nl);
            text.Append("{").Append(nl);
            text.Append("    partial class ").Append(name).Append(nl);
            text.Append("    {").Append(nl);
            text.Append("        /// <summary>").Append(nl);
            text.Append("        /// Required designer variable.").Append(nl);
            text.Append("        /// </summary>").Append(nl);
            text.Append("        private System.ComponentModel.IContainer components = null;").Append(nl);
            text.Append(nl);
            text.Append("        /// <summary>").Append(nl);
            text.Append("        /// Clean up any resources being used.").Append(nl);
            text.Append("        /// </summary>").Append(nl);
            text.Append("        /// <param name=\"disposing\">true if managed resources should be disposed; otherwise, false.</param>").Append(nl);
            text.Append("        protected override void Dispose(bool disposing)").Append(nl);
            text.Append("        {").Append(nl);
            text.Append("            if (disposing && (components != null))").Append(nl);
            text.Append("            {").Append(nl);
            text.Append("                components.Dispose();").Append(nl);
            text.Append("            }").Append(nl);
            text.Append(nl);
            text.Append("            base.Dispose(disposing);").Append(nl);
            text.Append("        }").Append(nl);
            text.Append(nl);
            text.Append("        #region Windows Form Designer generated code").Append(nl);
            text.Append(nl);
            text.Append("        /// <summary>").Append(nl);
            text.Append("        /// Required method for Designer support - do not modify").Append(nl);
            text.Append("        /// the contents of this method with the code editor.").Append(nl);
            text.Append("        /// </summary>").Append(nl);
            text.Append("        private void InitializeComponent()").Append(nl);
            text.Append("        {").Append(nl);
            text.Append("            this.SuspendLayout();").Append(nl);
            text.Append("            //").Append(nl);
            text.Append("            // ").Append(name).Append(nl);
            text.Append("            //").Append(nl);
            text.Append("            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);").Append(nl);
            text.Append("            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;").Append(nl);
            text.Append("            this.ClientSize = new System.Drawing.Size(300, 300);").Append(nl);
            text.Append("            this.Name = \"").Append(name).Append("\";").Append(nl);
            text.Append("            this.Text = \"").Append(name).Append("\";").Append(nl);
            text.Append("            this.ResumeLayout(false);").Append(nl);
            text.Append("        }").Append(nl);
            text.Append(nl);
            text.Append("        #endregion").Append(nl);
            text.Append("    }").Append(nl);
            text.Append("}").Append(nl);
            return text.ToString();
        }

        /// <summary>
        /// Full name (namespace + class) declared by a <c>*.Designer.cs</c>, or <c>null</c> when the
        /// file is missing or does not look like a designer file. Two forms can share the class name
        /// in different folders/namespaces, so the designer resolves the type with this instead of
        /// taking the first <c>MainForm</c> in the assembly.
        /// </summary>
        public static string FullNameFor(string designerPath)
        {
            if (string.IsNullOrWhiteSpace(designerPath))
                return null;

            try
            {
                DesignerSource source = DesignerSource.Parse(DesignerFile.Read(designerPath), string.Empty);
                if (string.IsNullOrEmpty(source.ClassName))
                    return null;

                return string.IsNullOrEmpty(source.NamespaceName)
                    ? source.ClassName
                    : source.NamespaceName + "." + source.ClassName;
            }
            catch (Exception ex) when (ex is DesignerException || ex is ArgumentException ||
                                       ex is NotSupportedException || ex is PathTooLongException)
            {
                return null;
            }
        }

        // ---- helpers -----------------------------------------------------------------------

        private static string ValidateProject(string projectPath)
        {
            if (string.IsNullOrWhiteSpace(projectPath))
                throw new DesignerException("Choose the project the form belongs to.");

            string project = Path.GetFullPath(projectPath.Trim());
            if (!File.Exists(project))
                throw new DesignerException("Project not found: " + project);
            if (!string.Equals(Path.GetExtension(project), ".csproj", StringComparison.OrdinalIgnoreCase))
                throw new DesignerException("Not a .csproj file: " + project);

            return project;
        }

        private static string NormalizeDirectory(string project, string directory)
        {
            string projectDirectory = Path.GetFullPath(Path.GetDirectoryName(project));
            string folder = string.IsNullOrWhiteSpace(directory)
                ? projectDirectory
                : Path.GetFullPath(directory.Trim());

            string prefix = projectDirectory.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (!string.Equals(folder.TrimEnd('\\', '/'), projectDirectory.TrimEnd('\\', '/'),
                    StringComparison.OrdinalIgnoreCase) &&
                !folder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new DesignerException(
                    "The folder must be inside the project folder:" + Environment.NewLine +
                    "  project: " + projectDirectory + Environment.NewLine +
                    "  folder:  " + folder + Environment.NewLine +
                    "An SDK-style project compiles only the .cs files under its own folder.");
            }

            return folder;
        }

        private static string ReadRootNamespace(string project)
        {
            string root = null;
            string assembly = null;
            try
            {
                XDocument document = XDocument.Load(project);
                foreach (XElement element in document.Descendants())
                {
                    if (string.Equals(element.Name.LocalName, "RootNamespace", StringComparison.OrdinalIgnoreCase) &&
                        string.IsNullOrEmpty(root))
                    {
                        root = element.Value;
                    }
                    else if (string.Equals(element.Name.LocalName, "AssemblyName", StringComparison.OrdinalIgnoreCase) &&
                             string.IsNullOrEmpty(assembly))
                    {
                        assembly = element.Value;
                    }
                }
            }
            catch (Exception)
            {
                // A project that cannot be read is rejected later by the build; the folder name is
                // still a usable namespace here.
            }

            if (!string.IsNullOrWhiteSpace(root))
                return root.Trim();
            if (!string.IsNullOrWhiteSpace(assembly))
                return assembly.Trim();
            return Path.GetFileNameWithoutExtension(project);
        }

        private static string RelativeTo(string folder, string projectDirectory)
        {
            string root = projectDirectory.TrimEnd('\\', '/');
            string path = folder.TrimEnd('\\', '/');
            if (path.Length <= root.Length ||
                !path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return path.Substring(root.Length + 1);
        }

        private static string SanitizeIdentifier(string raw)
        {
            StringBuilder builder = new StringBuilder();
            foreach (char c in raw)
                builder.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');

            string text = builder.ToString();
            if (text.Length == 0)
                return "Forms";
            if (char.IsDigit(text[0]))
                text = "_" + text;
            if (Keywords.Contains(text))
                text = "_" + text;

            return text;
        }

        private static bool IsIdentifier(string value)
        {
            if (!char.IsLetter(value[0]) && value[0] != '_')
                return false;

            for (int i = 1; i < value.Length; i++)
            {
                if (!char.IsLetterOrDigit(value[i]) && value[i] != '_')
                    return false;
            }

            return true;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
                // Best effort: the original error is what matters.
            }
        }
    }

    /// <summary>The pair of files a new form is made of.</summary>
    public sealed class FormScaffoldResult
    {
        internal FormScaffoldResult(string projectPath, string directory, string className,
            string namespaceName, string codePath, string designerPath)
        {
            ProjectPath = projectPath;
            Directory = directory;
            ClassName = className;
            Namespace = namespaceName;
            CodePath = codePath;
            DesignerPath = designerPath;
        }

        /// <summary>The project the form was added to.</summary>
        public string ProjectPath { get; }

        /// <summary>Folder that holds the two files.</summary>
        public string Directory { get; }

        /// <summary>Class name of the form (<c>MenuForm</c>).</summary>
        public string ClassName { get; }

        /// <summary>Namespace written in both files.</summary>
        public string Namespace { get; }

        /// <summary>Full path of the code-behind (<c>&lt;Name&gt;.cs</c>).</summary>
        public string CodePath { get; }

        /// <summary>Full path of the designer file (<c>&lt;Name&gt;.Designer.cs</c>).</summary>
        public string DesignerPath { get; }
    }
}
