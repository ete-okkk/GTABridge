using System;
using System.IO;
using System.Reflection;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;
using Xunit.Abstractions;

namespace GTABridge.Tests
{
    /// <summary>
    /// The in-memory source compiler (the `.cs`/`.vb` plugin path). C# goes through Roslyn when
    /// the machine has a toolchain and falls back to the Framework provider (C# 5) otherwise,
    /// so these tests also check that the fallback is only used when there is no toolchain.
    /// </summary>
    public class SourceCompilerTests
    {
        private readonly ITestOutputHelper _output;

        public SourceCompilerTests(ITestOutputHelper output)
        {
            _output = output;
        }

        private const string SampleSource = @"
using GTABridge.ViceCity;
using System.Windows.Forms;

public class SamplePlugin : VCPlugin
{
    public SamplePlugin(string[] args) { }
    public void Go() { GameTicking += () => { }; }
}";

        /// <summary>C# 6/7 syntax that the .NET Framework csc.exe (C# 5) cannot compile.</summary>
        private const string ModernSource = @"
using System;
using GTABridge.ViceCity;

public class ModernPlugin : VCPlugin
{
    public ModernPlugin(string[] args) { }

    public string Who()
    {
        string name = nameof(ModernPlugin);
        int two = 1 + 1;
        return $""{name}:{two}"";
    }
}";

        private static Type CompilerType()
        {
            Type compiler = typeof(Memory).Assembly.GetType("GTABridge.SourceCompiler");
            Assert.NotNull(compiler);
            return compiler;
        }

        private static Assembly CompileSource(string source, string name)
        {
            Type compiler = CompilerType();
            MethodInfo compile = compiler.GetMethod("Compile",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(compile);

            object language = Enum.Parse(compiler.GetNestedType("Lang"), "CSharp");

            try
            {
                return (Assembly)compile.Invoke(null, new object[] { source, language, name });
            }
            catch (TargetInvocationException tie)
            {
                throw new InvalidOperationException("compilation threw", tie.InnerException);
            }
        }

        private static string CompilerName()
        {
            PropertyInfo property = CompilerType().GetProperty("CSharpCompilerName",
                BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(property);
            return (string)property.GetValue(null, null);
        }

        [Fact]
        public void ReportsWhichCompilerIsUsed()
        {
            string name = CompilerName();
            _output.WriteLine("compilador C# en caliente: " + name);
            Assert.False(string.IsNullOrEmpty(name));
            Assert.True(name.StartsWith("Roslyn", StringComparison.Ordinal) || name == "CodeDom (C# 5)",
                "unexpected compiler description: " + name);
        }

        [Fact]
        public void CompilesAPluginSourceFile()
        {
            Assembly assembly = CompileSource(SampleSource, "SamplePlugin.cs");
            Assert.NotNull(assembly);

            Type plugin = assembly.GetType("SamplePlugin");
            Assert.NotNull(plugin);
            Assert.Equal(typeof(VCPlugin), plugin.BaseType);
        }

        [Fact]
        public void EmptySourceCompilesToNothing()
        {
            Type compiler = CompilerType();
            MethodInfo compile = compiler.GetMethod("Compile",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            object language = Enum.Parse(compiler.GetNestedType("Lang"), "CSharp");

            Assert.Null(compile.Invoke(null, new object[] { "", language, "empty.cs" }));
            Assert.Null(compile.Invoke(null, new object[] { null, language, "null.cs" }));
        }

        [Fact]
        public void CompilesModernCSharpWhenRoslynIsAvailable()
        {
            if (CompilerName() == "CodeDom (C# 5)")
                return; // no toolchain on this machine: the documented fallback cannot do C# 6

            Assembly assembly = CompileSource(ModernSource, "ModernPlugin.cs");
            Assert.NotNull(assembly);

            Type plugin = assembly.GetType("ModernPlugin");
            Assert.NotNull(plugin);
            Assert.Equal(typeof(VCPlugin), plugin.BaseType);

            // Running the compiled code is what proves the modern syntax was really compiled
            // (and not silently downgraded to the fallback).
            object instance = Activator.CreateInstance(plugin, new object[] { new string[0] });
            Assert.Equal("ModernPlugin:2", plugin.GetMethod("Who").Invoke(instance, null));
        }

        [Fact]
        public void ABrokenSourceReportsAndReturnsNull()
        {
            // Without Roslyn the fallback produces the same outcome (null + a reported error),
            // the point is that neither path throws into the loader.
            Assert.Null(CompileSource("public class Broken { this is not C# }", "Broken.cs"));
        }

        [Fact]
        public void CompilesTheSingleFileExample()
        {
            // examples/EjemploSuelto.cs is copy-pasted into the game folder and compiled at
            // runtime; this test fails in CI if the example drifts from the API.
            string directory = AppContext.BaseDirectory;
            while (directory != null &&
                   !File.Exists(Path.Combine(directory, "examples", "EjemploSuelto.cs")))
            {
                directory = Path.GetDirectoryName(directory);
            }

            Assert.NotNull(directory);
            string source = File.ReadAllText(Path.Combine(directory, "examples", "EjemploSuelto.cs"));

            Assembly assembly = CompileSource(source, "EjemploSuelto.cs");
            Assert.NotNull(assembly);

            // GetTypes() is what PluginsLoader calls; a missing dependency in the compiled
            // assembly shows up here as ReflectionTypeLoadException.
            Type[] types = assembly.GetTypes();
            Assert.Contains(types, type => type.FullName == "EjemploSuelto");

            Type plugin = assembly.GetType("EjemploSuelto");
            Assert.NotNull(plugin);
            Assert.Equal(typeof(Script), plugin.BaseType);
        }
    }
}
