using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace GTASDK
{
    class SourceCompiler
    {
        public enum Lang
        {
            CSharp,
            VB
        }

        /// <summary>
        /// Framework assemblies a plugin is compiled against, resolved to their real
        /// location so the compiler does not depend on csc.rsp defaults.
        /// </summary>
        private static readonly string[] DefaultReferences =
        {
            "mscorlib",
            "System",
            "System.Core",
            "System.Data",
            "System.Drawing",
            "System.Net.Http",
            "System.Numerics",
            "System.Windows.Forms",
            "System.Xml",
            "System.Xml.Linq",
            "Microsoft.CSharp"
        };

        /// <summary>
        /// Compiles in-memory plugin source code.
        /// </summary>
        /// <param name="sourceCode">The plugin source itself (not a file name).</param>
        /// <param name="language">Language the source is written in.</param>
        /// <param name="displayName">Name used in error messages.</param>
        /// <returns>The compiled assembly, or null when compilation failed.</returns>
        public static Assembly Compile(string sourceCode, Lang language, string displayName = null)
        {
            if (string.IsNullOrWhiteSpace(sourceCode))
                return null;

            var compilerParams = new CompilerParameters
            {
                GenerateInMemory = true,
                IncludeDebugInformation = true,
                CompilerOptions = "/optimize"
            };

            foreach (string reference in DefaultReferences)
            {
                string path = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), reference + ".dll");
                // Fall back to the simple name: csc resolves it through its response file.
                compilerParams.ReferencedAssemblies.Add(File.Exists(path) ? path : reference);
            }

            // Plugins derive from VCPlugin/IIIPlugin/SAPlugin, so the SDK itself must be referenced.
            string sdkLocation = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(sdkLocation))
                compilerParams.ReferencedAssemblies.Add(sdkLocation);

            CodeDomProvider compiler;
            switch (language)
            {
                case Lang.VB:
                    compiler = new Microsoft.VisualBasic.VBCodeProvider();
                    break;
                default:
                    compiler = new Microsoft.CSharp.CSharpCodeProvider();
                    break;
            }

            string origin = string.IsNullOrEmpty(displayName) ? language.ToString() : displayName;

            using (compiler)
            {
                CompilerResults results = compiler.CompileAssemblyFromSource(compilerParams, sourceCode);

                if (!results.Errors.HasErrors)
                    return results.CompiledAssembly;

                var message = new StringBuilder();
                message.AppendLine(string.Format("Failed to compile '{0}':", origin));

                foreach (CompilerError error in results.Errors)
                {
                    if (error.IsWarning)
                        continue;
                    message.AppendLine(string.Format("  {0}({1},{2}): {3}: {4}",
                        origin, error.Line, error.Column, error.ErrorNumber, error.ErrorText));
                }

                // Reported to the log and the console. Never a modal dialog: a MessageBox
                // from inside the game process blocks the render thread and, when the game
                // is started windowed or minimised, looks like a freeze.
                PluginEventsManager.Report(origin, message.ToString());
            }

            return null;
        }
    }
}
