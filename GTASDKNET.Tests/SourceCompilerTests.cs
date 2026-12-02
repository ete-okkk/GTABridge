using System;
using System.Reflection;
using GTASDK;
using GTASDK.ViceCity;
using Xunit;

namespace GTASDKNET.Tests
{
    /// <summary>
    /// The in-memory source compiler (the `.cs`/`.vb` plugin path). It shells out to the
    /// Framework's csc.exe, so it is also the check that the SDK's reference list is still
    /// valid on a clean machine.
    /// </summary>
    public class SourceCompilerTests
    {
        private const string SampleSource = @"
using GTASDK.ViceCity;
using System.Windows.Forms;

public class SamplePlugin : VCPlugin
{
    public SamplePlugin(string[] args) { }
    public void Go() { GameTicking += () => { }; }
}";

        [Fact]
        public void CompilesAPluginSourceFile()
        {
            Type compiler = typeof(Memory).Assembly.GetType("GTASDK.SourceCompiler");
            Assert.NotNull(compiler);

            MethodInfo compile = compiler.GetMethod("Compile",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(compile);

            object language = Enum.Parse(compiler.GetNestedType("Lang"), "CSharp");

            Assembly assembly;
            try
            {
                assembly = (Assembly)compile.Invoke(null, new object[] { SampleSource, language, "SamplePlugin.cs" });
            }
            catch (TargetInvocationException tie)
            {
                throw new InvalidOperationException("compilation threw", tie.InnerException);
            }

            Assert.NotNull(assembly);

            Type plugin = assembly.GetType("SamplePlugin");
            Assert.NotNull(plugin);
            Assert.Equal(typeof(VCPlugin), plugin.BaseType);
        }

        [Fact]
        public void EmptySourceCompilesToNothing()
        {
            Type compiler = typeof(Memory).Assembly.GetType("GTASDK.SourceCompiler");
            MethodInfo compile = compiler.GetMethod("Compile",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            object language = Enum.Parse(compiler.GetNestedType("Lang"), "CSharp");

            Assert.Null(compile.Invoke(null, new object[] { "", language, "empty.cs" }));
            Assert.Null(compile.Invoke(null, new object[] { null, language, "null.cs" }));
        }
    }
}
