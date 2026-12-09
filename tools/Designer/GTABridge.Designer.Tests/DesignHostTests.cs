using System;
using System.CodeDom.Compiler;
using System.Drawing.Design;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using GTABridge.Designer.Core;
using Microsoft.CSharp;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class DesignHostTests
    {
        private const string FormsSource = @"
using System;
using System.Drawing;
using System.Windows.Forms;

namespace FakePlugin
{
    public class FakeForm : Form
    {
        private Button ok;
        private Label caption;

        public FakeForm()
        {
            this.ok = new Button();
            this.ok.Text = ""OK"";
            this.ok.Location = new Point(12, 12);
            this.caption = new Label();
            this.caption.Text = ""Fake"";
            this.caption.Location = new Point(12, 48);
            this.Controls.Add(this.ok);
            this.Controls.Add(this.caption);
            this.ClientSize = new Size(320, 200);
        }
    }

    public class BrokenForm : Form
    {
        public BrokenForm()
        {
            throw new InvalidOperationException(""the constructor is not design-safe"");
        }
    }
}
";

        private const string KitSource = @"
using System.Windows.Forms;

namespace FakeKit
{
    public class FancyButton : Button
    {
    }

    internal class HiddenButton : Button
    {
    }

    public abstract class AbstractPanel : Panel
    {
    }

    public class NeedsArguments : Control
    {
        public NeedsArguments(string name)
        {
        }
    }

    public class FakeSettingsForm : Form
    {
    }
}
";

        private static readonly Lazy<Assembly> FakeAssembly =
            new Lazy<Assembly>(() => Assembly.LoadFrom(Compile("FakePlugin", FormsSource)));

        [Fact]
        public void Toolbox_StartsWithTheWindowsFormsControls()
        {
            DesignerToolbox toolbox = new DesignerToolbox();

            Assert.Contains(DesignerToolbox.WinFormsCategory, toolbox.Categories);
            Assert.True(toolbox.Count >= 20);
            Assert.NotNull(toolbox.Find("Button", DesignerToolbox.WinFormsCategory));
        }

        [Fact]
        public void Toolbox_AddAssembly_AddsOnlyUsableControls()
        {
            DesignerToolbox toolbox = new DesignerToolbox();
            string path = Compile("FakeKit", KitSource);

            int added = toolbox.AddAssembly(path);

            Assert.Equal(1, added);
            Assert.Contains("FakeKit", toolbox.Categories);
            Assert.NotNull(toolbox.Find("FancyButton", "FakeKit"));
            Assert.Null(toolbox.Find("HiddenButton", "FakeKit"));
            Assert.Null(toolbox.Find("AbstractPanel", "FakeKit"));
            Assert.Null(toolbox.Find("NeedsArguments", "FakeKit"));
            Assert.Null(toolbox.Find("FakeSettingsForm", "FakeKit"));
        }

        [Fact]
        public void Toolbox_MissingAssembly_Throws()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                DesignerException error = Assert.Throws<DesignerException>(
                    () => new DesignerToolbox().AddAssembly(Path.Combine(temp.Path, "nope.dll")));

                Assert.Contains("not found", error.Message);
            }
        }

        [Fact]
        public void Load_CreatesTheRootTheViewAndTheServices()
        {
            OnSta(() =>
            {
                Type formType = FakeAssembly.Value.GetType("FakePlugin.FakeForm", true);

                using (DesignHost host = new DesignHost())
                {
                    Assert.True(host.Load(formType));
                    Assert.False(host.IsFallback);
                    Assert.Null(host.LoadError);
                    Assert.Equal("FakePlugin.FakeForm", host.RootType.FullName);
                    Assert.Equal(2, host.RootControlCount);
                    Assert.NotNull(host.View);
                    Assert.NotNull(host.Host);
                    Assert.NotNull(host.Selection);
                    Assert.Same(host.Toolbox, host.Host.GetService(typeof(IToolboxService)));
                }
            });
        }

        [Fact]
        public void Load_FallsBackToAPlainForm_WhenTheConstructorThrows()
        {
            OnSta(() =>
            {
                Type formType = FakeAssembly.Value.GetType("FakePlugin.BrokenForm", true);

                using (DesignHost host = new DesignHost())
                {
                    Assert.False(host.Load(formType));
                    Assert.True(host.IsFallback);
                    Assert.NotNull(host.LoadError);
                    Assert.Contains("design-safe", host.LoadError.ToString());
                    Assert.Equal(typeof(Form), host.RootType);
                    Assert.NotNull(host.View);
                }
            });
        }

        [Fact]
        public void AddFromToolbox_CreatesAndSelectsAControl()
        {
            OnSta(() =>
            {
                Type formType = FakeAssembly.Value.GetType("FakePlugin.FakeForm", true);

                using (DesignHost host = new DesignHost())
                {
                    host.Load(formType);
                    ToolboxItem button = host.Toolbox.Find("Button", DesignerToolbox.WinFormsCategory);

                    System.ComponentModel.IComponent created = host.AddFromToolbox(button);

                    Assert.NotNull(created);
                    Assert.Equal(3, host.RootControlCount);
                    Assert.Same(created, host.Selection.PrimarySelection);
                }
            });
        }

        [Fact]
        public void AddFromToolbox_WithoutAForm_Throws()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    Assert.Throws<DesignerException>(() => host.AddFromToolbox(new ToolboxItem(typeof(Button))));
                }
            });
        }

        [Fact]
        public void Dispose_IsIdempotent()
        {
            DesignHost host = new DesignHost();
            host.Dispose();
            host.Dispose();
        }

        [Fact]
        public void Load_RealForm_WhenConfigured()
        {
            // Machine-specific check, like the project host tests: set GTABRIDGE_DESIGNER_PROJECT.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(output.TargetPath);
                Type formType = assembly.GetTypes().First(type =>
                    typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);

                OnSta(() =>
                {
                    DesignerToolbox toolbox = new DesignerToolbox();
                    string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
                    if (File.Exists(kit))
                        toolbox.AddAssembly(kit);

                    using (DesignHost host = new DesignHost(toolbox))
                    {
                        bool loaded = host.Load(formType);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());
                        Assert.True(host.RootControlCount > 0, "the real form has no controls");
                        Assert.NotNull(host.View);

                        string kitCategory = toolbox.Categories.FirstOrDefault(category =>
                            !string.Equals(category, DesignerToolbox.WinFormsCategory, StringComparison.OrdinalIgnoreCase) &&
                            toolbox.GetItems(category).Count > 0);

                        if (kitCategory != null)
                        {
                            int before = host.RootControlCount;
                            object added = host.AddFromToolbox(toolbox.GetItems(kitCategory)[0]);
                            Assert.NotNull(added);
                            Assert.Equal(before + 1, host.RootControlCount);
                        }
                    }
                });
            }
        }

        private static void OnSta(Action action)
        {
            Exception failure = null;
            Thread thread = new Thread(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (failure != null)
                throw new Xunit.Sdk.XunitException(failure.ToString());
        }

        private static string Compile(string assemblyName, string source)
        {
            string directory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-designhost");
            Directory.CreateDirectory(directory);

            string path = Path.Combine(directory, assemblyName + ".dll");
            if (File.Exists(path))
                File.Delete(path);

            using (CSharpCodeProvider provider = new CSharpCodeProvider())
            {
                CompilerParameters parameters = new CompilerParameters
                {
                    OutputAssembly = path,
                    GenerateExecutable = false,
                    GenerateInMemory = false,
                    CompilerOptions = "/target:library"
                };
                parameters.ReferencedAssemblies.Add("System.dll");
                parameters.ReferencedAssemblies.Add("System.Drawing.dll");
                parameters.ReferencedAssemblies.Add("System.Windows.Forms.dll");

                CompilerResults results = provider.CompileAssemblyFromSource(parameters, source);
                Assert.False(results.Errors.HasErrors,
                    assemblyName + ": " + string.Join(Environment.NewLine, results.Errors.Cast<CompilerError>().Select(e => e.ToString())));
            }

            return path;
        }
    }
}
