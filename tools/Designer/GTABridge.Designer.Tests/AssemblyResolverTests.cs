using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Microsoft.CSharp;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class AssemblyResolverTests
    {
        [Fact]
        public void Constructor_MissingDirectory_Throws()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                Assert.Throws<ArgumentException>(
                    () => new AssemblyResolver(Path.Combine(temp.Path, "missing")));
            }
        }

        [Fact]
        public void Resolve_UnknownAssembly_ReturnsNull()
        {
            using (TempDirectory temp = new TempDirectory())
            using (AssemblyResolver resolver = new AssemblyResolver(temp.Path))
            {
                Assert.Null(resolver.Resolve(null, null));
                Assert.Null(resolver.Resolve(null, new ResolveEventArgs(string.Empty)));
                Assert.Null(resolver.Resolve(null, new ResolveEventArgs("NotInTheOutputFolder")));
            }
        }

        [Fact]
        public void Resolve_CorruptAssembly_ReturnsNull()
        {
            using (TempDirectory temp = new TempDirectory())
            using (AssemblyResolver resolver = new AssemblyResolver(temp.Path))
            {
                temp.File("Broken.dll", "this is not a PE file");

                Assert.Null(resolver.Resolve(null, new ResolveEventArgs("Broken")));
            }
        }

        [Fact]
        public void Resolve_LoadsTheAssemblyFromTheOutputFolder()
        {
            string directory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-resolver");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "FakeDesignerPlugin.dll");
            if (File.Exists(path))
                File.Delete(path);

            Compile(path, "FakeDesignerPlugin",
                "namespace FakeDesignerPlugin { public sealed class Marker { public static string Name { get { return \"ok\"; } } } }");

            using (AssemblyResolver resolver = new AssemblyResolver(directory))
            {
                Assembly assembly = resolver.Resolve(null, new ResolveEventArgs("FakeDesignerPlugin, Version=1.0.0.0"));

                Assert.NotNull(assembly);
                Assert.Equal("FakeDesignerPlugin", assembly.GetName().Name);
                Type marker = assembly.GetType("FakeDesignerPlugin.Marker", true);
                Assert.Equal("ok", marker.GetProperty("Name").GetValue(null, null));
            }
        }

        [Fact]
        public void Dispose_IsIdempotent()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                AssemblyResolver resolver = new AssemblyResolver(temp.Path);
                resolver.Dispose();
                resolver.Dispose();
            }
        }

        [Fact]
        public void RealProjectOutput_ResolvesTheFormType_WhenConfigured()
        {
            // Same gate as ProjectHostTests: a real plugin project is machine-specific.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(output.TargetPath);

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                }

                Type form = types.FirstOrDefault(t => typeof(Form).IsAssignableFrom(t));
                Assert.NotNull(form);
                Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(output.TargetPath)), resolver.OutputDirectory);
            }
        }

        private static void Compile(string outputAssembly, string assemblyName, string source)
        {
            using (CSharpCodeProvider provider = new CSharpCodeProvider())
            {
                CompilerParameters parameters = new CompilerParameters
                {
                    OutputAssembly = outputAssembly,
                    GenerateExecutable = false,
                    GenerateInMemory = false,
                    CompilerOptions = "/target:library"
                };
                parameters.ReferencedAssemblies.Add("System.dll");

                CompilerResults results = provider.CompileAssemblyFromSource(parameters, source);
                Assert.False(results.Errors.HasErrors,
                    assemblyName + ": " + string.Join(Environment.NewLine, results.Errors.Cast<CompilerError>().Select(e => e.ToString())));
            }
        }
    }
}
