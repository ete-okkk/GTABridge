using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// The design session loads the project's assemblies from a copy, so the files in
    /// <c>bin\Debug</c> stay free and the dev loop can rebuild while the designer is open
    /// (MSB3026/MSB3027 used to stop it: "being used by another process").
    /// </summary>
    public sealed class AssemblyShadowTests
    {
        [Fact]
        public void Create_copies_the_output_and_the_original_can_be_rebuilt()
        {
            using (TempOutput output = new TempOutput())
            {
                using (AssemblyShadow shadow = AssemblyShadow.Create(output.Directory))
                {
                    string copied = shadow.PathFor(output.AssemblyFile);
                    Assert.True(File.Exists(copied));
                    Assert.True(File.Exists(Path.Combine(shadow.Directory, "notes.txt")));
                    Assert.False(File.Exists(shadow.PathFor("unused.pdb")));

                    Assembly loaded = Assembly.LoadFrom(copied);
                    Assert.NotNull(loaded.GetType(TestAssembly.TypeName));

                    // This is the check the dev loop needs: the file the compiler writes is free,
                    // so a rebuild can replace it while the designer has the old copy loaded.
                    File.Delete(output.AssemblyPath);
                    File.WriteAllBytes(output.AssemblyPath, new byte[] { 0x4D, 0x5A });
                    Assert.True(File.Exists(output.AssemblyPath));
                }
            }
        }

        [Fact]
        public void Two_sessions_in_the_same_process_do_not_share_the_folder()
        {
            using (TempOutput output = new TempOutput())
            using (AssemblyShadow first = AssemblyShadow.Create(output.Directory))
            using (AssemblyShadow second = AssemblyShadow.Create(output.Directory))
            {
                Assert.NotEqual(first.Directory, second.Directory);
                Assert.True(File.Exists(first.PathFor(output.AssemblyFile)));
                Assert.True(File.Exists(second.PathFor(output.AssemblyFile)));
            }
        }

        [Fact]
        public void Create_rejects_a_missing_folder()
        {
            string missing = Path.Combine(Path.GetTempPath(), "gtabridge-designer-missing-" + Guid.NewGuid().ToString("N"));
            Assert.Throws<DesignerException>(() => AssemblyShadow.Create(missing));
        }

        private sealed class TempOutput : IDisposable
        {
            public TempOutput()
            {
                Directory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-shadow-test",
                    Guid.NewGuid().ToString("N"));
                System.IO.Directory.CreateDirectory(Directory);

                string compiled = FakePluginAssembly.Compile("Shadow" + Guid.NewGuid().ToString("N").Substring(0, 8),
                    TestAssembly.Source);
                AssemblyFile = "Fake.dll";
                File.Copy(compiled, Path.Combine(Directory, AssemblyFile));
                File.WriteAllText(Path.Combine(Directory, "unused.pdb"), "no se copia");
                File.WriteAllText(Path.Combine(Directory, "notes.txt"), "copiado", new UTF8Encoding(false));
            }

            public string Directory { get; }
            public string AssemblyFile { get; }
            public string AssemblyPath => Path.Combine(Directory, AssemblyFile);

            public void Dispose()
            {
                try
                {
                    if (System.IO.Directory.Exists(Directory))
                        System.IO.Directory.Delete(Directory, true);
                }
                catch (Exception)
                {
                    // A loaded copy lives in %TEMP%, not here; the original must be free.
                }
            }
        }

        private static class TestAssembly
        {
            public const string TypeName = "ShadowKit.ShadowButton";

            public const string Source = @"
using System.Windows.Forms;

namespace ShadowKit
{
    public class ShadowButton : Button
    {
    }
}
";
        }
    }
}
