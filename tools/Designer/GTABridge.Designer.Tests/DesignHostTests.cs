using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class DesignHostTests
    {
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
            string path = FakePluginAssembly.Compile("FakeKit", FakePluginAssembly.KitSource);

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
                Type formType = FakePluginAssembly.Form;

                using (DesignHost host = new DesignHost())
                {
                    Assert.True(host.Load(formType));
                    Assert.False(host.IsFallback);
                    Assert.Null(host.LoadError);
                    Assert.Equal("FakePlugin.FakeForm", host.RootType.FullName);
                    Assert.Equal(3, host.RootControlCount);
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
                Type formType = FakePluginAssembly.BrokenForm;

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
                Type formType = FakePluginAssembly.Form;

                using (DesignHost host = new DesignHost())
                {
                    host.Load(formType);
                    ToolboxItem button = host.Toolbox.Find("Button", DesignerToolbox.WinFormsCategory);

                    System.ComponentModel.IComponent created = host.AddFromToolbox(button);

                    Assert.NotNull(created);
                    Assert.Equal(4, host.RootControlCount);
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

                        // UiKit declares Items as string[] and Style as an enum; the grid uses
                        // the standard collection editor and the enum drop-down for them.
                        PropertyDescriptor items = FindProperty(
                            host.RootComponent as Control, "Items", typeof(string[]));
                        Assert.NotNull(items);
                        UITypeEditor editor = items.GetEditor(typeof(UITypeEditor)) as UITypeEditor;
                        Assert.NotNull(editor);
                        Assert.Equal("StringArrayEditor", editor.GetType().Name);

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

                        // The events tab must reach the toolbar, not only the tab collection.
                        using (Form window = new Form())
                        using (PropertyGrid grid = new PropertyGrid())
                        {
                            window.Controls.Add(grid);
                            grid.Dock = DockStyle.Fill;
                            window.Show();

                            using (new DesignerPropertyGrid(grid, host))
                            {
                                FieldInfo buttonsField = typeof(PropertyGrid).GetField("viewTabButtons",
                                    BindingFlags.Instance | BindingFlags.NonPublic);
                                ToolStripButton[] buttons = buttonsField == null
                                    ? null
                                    : buttonsField.GetValue(grid) as ToolStripButton[];

                                Assert.NotNull(buttons);
                                Assert.True(buttons.Length >= 2, "the real form did not get the events button");
                            }
                        }
                    }
                });
            }
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }

        private static PropertyDescriptor FindProperty(Control root, string name, Type type)
        {
            if (root == null)
                return null;

            PropertyDescriptor property = TypeDescriptor.GetProperties(root)[name];
            if (property != null && (type == null || property.PropertyType == type))
                return property;

            foreach (Control child in root.Controls)
            {
                property = FindProperty(child, name, type);
                if (property != null)
                    return property;
            }

            return null;
        }
    }
}
