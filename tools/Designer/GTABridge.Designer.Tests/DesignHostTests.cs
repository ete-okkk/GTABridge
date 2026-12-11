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
        private const string MinimalDesigner =
            "namespace FakePlugin\n" +
            "{\n" +
            "    partial class FakeForm\n" +
            "    {\n" +
            "        private void InitializeComponent()\n" +
            "        {\n" +
            "            this.SuspendLayout();\n" +
            "            this.ClientSize = new System.Drawing.Size(320, 200);\n" +
            "            this.Name = \"fakeForm1\";\n" +
            "            this.ResumeLayout(false);\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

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
        public void LayoutOptions_ComeFromSettings()
        {
            OnSta(() =>
            {
                DesignerSettings settings = new DesignerSettings
                {
                    ShowGrid = false,
                    SnapToGrid = false,
                    GridSize = 16,
                    SnapLines = false,
                    SmartTags = true
                };

                using (DesignHost host = new DesignHost(null, settings))
                {
                    Assert.Equal(new System.Drawing.Size(16, 16), host.Options.CompatibilityOptions.GridSize);
                    Assert.False(host.Options.CompatibilityOptions.ShowGrid);
                    Assert.False(host.Options.CompatibilityOptions.SnapToGrid);
                    Assert.False(host.Options.CompatibilityOptions.UseSnapLines);
                    Assert.True(host.Options.CompatibilityOptions.UseSmartTags);

                    // The settings dialog applies changes to the live surface, not only to a
                    // host created from scratch.
                    host.ApplySettings(new DesignerSettings
                    {
                        ShowGrid = true,
                        SnapToGrid = true,
                        GridSize = 4,
                        SnapLines = true,
                        SmartTags = false
                    });

                    Assert.Equal(new System.Drawing.Size(4, 4), host.Options.CompatibilityOptions.GridSize);
                    Assert.True(host.Options.CompatibilityOptions.ShowGrid);
                    Assert.True(host.Options.CompatibilityOptions.SnapToGrid);
                    Assert.True(host.Options.CompatibilityOptions.UseSnapLines);
                    Assert.False(host.Options.CompatibilityOptions.UseSmartTags);
                }
            });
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
                        if (items != null)
                        {
                            UITypeEditor editor = items.GetEditor(typeof(UITypeEditor)) as UITypeEditor;
                            Assert.NotNull(editor);
                            Assert.Equal("StringArrayEditor", editor.GetType().Name);
                        }
                        else
                        {
                            // Not every form has a list: UiKitDemo does, MENUTEST only has tabs.
                            PropertyDescriptor style = FindProperty(host.RootComponent as Control, "Style", null);
                            if (style != null)
                                Assert.True(style.PropertyType.IsEnum);
                        }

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

        [Fact]
        public void Save_RealForm_WithoutChanges_LeavesTheFileIdentical()
        {
            // Machine-specific check: set GTABRIDGE_DESIGNER_PROJECT to the mod's .csproj.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");
            string directory = Path.GetDirectoryName(Path.GetFullPath(project));
            string formPath = Directory.GetFiles(directory, "*.Designer.cs").FirstOrDefault();
            Assert.NotNull(formPath);

            string original = File.ReadAllText(formPath);

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(output.TargetPath);
                Type formType = assembly.GetTypes().First(type =>
                    typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);

                OnSta(() =>
                {
                    using (DesignHost host = new DesignHost())
                    {
                        bool loaded = host.Load(formType);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        string updated = DesignerWriter.Write(
                            host.RootComponent as Control, host.Snapshot, original);

                        Assert.Equal(original, updated);
                    }
                });
            }
        }

        [Fact]
        public void Save_RealForm_WithAChange_WritesTheFile()
        {
            // Machine-specific check: set GTABRIDGE_DESIGNER_PROJECT to the mod's .csproj.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");
            string directory = Path.GetDirectoryName(Path.GetFullPath(project));
            string formPath = Directory.GetFiles(directory, "*.Designer.cs").FirstOrDefault();
            Assert.NotNull(formPath);

            string tempDirectory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-save");
            Directory.CreateDirectory(tempDirectory);
            string tempPath = Path.Combine(tempDirectory, Path.GetFileName(formPath));
            File.Copy(formPath, tempPath, true);

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(output.TargetPath);
                Type formType = assembly.GetTypes().First(type =>
                    typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);

                OnSta(() =>
                {
                    using (DesignHost host = new DesignHost())
                    {
                        bool loaded = host.Load(formType);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        Control root = host.RootComponent as Control;
                        Control target = FindNamed(root, "lblHealth") ?? FindNamed(root, "btnClose") ??
                                         FindLabel(root);
                        Assert.NotNull(target);

                        string before = target.Text ?? string.Empty;
                        target.Text = before + "!";

                        host.Save(tempPath);

                        string saved = File.ReadAllText(tempPath);
                        Assert.Contains("this." + target.Name + ".Text = \"" + before + "!\";", saved);
                        Assert.False(host.IsModified);
                    }
                });
            }
        }

        [Fact]
        public void Editing_RealForm_MoveAndSaveWritesTheNewLocation()
        {
            // Machine-specific check: set GTABRIDGE_DESIGNER_PROJECT to the mod's .csproj.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");
            string directory = Path.GetDirectoryName(Path.GetFullPath(project));
            string formPath = Directory.GetFiles(directory, "*.Designer.cs").FirstOrDefault();
            Assert.NotNull(formPath);

            string tempDirectory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-save");
            Directory.CreateDirectory(tempDirectory);
            string tempPath = Path.Combine(tempDirectory, "moved-" + Path.GetFileName(formPath));
            File.Copy(formPath, tempPath, true);

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(output.TargetPath);
                Type formType = assembly.GetTypes().First(type =>
                    typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);

                OnSta(() =>
                {
                    using (DesignHost host = new DesignHost())
                    {
                        bool loaded = host.Load(formType);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        Control root = host.RootComponent as Control;
                        Control target = FindNamed(root, "btnClose") ?? FindNamed(root, "lblHealth");
                        if (target == null && root != null)
                        {
                            // A sample such as MENUTEST has no btnClose/lblHealth: move the first
                            // child instead, which still exercises the command and the save path.
                            foreach (Control child in root.Controls)
                            {
                                target = child;
                                break;
                            }
                        }
                        Assert.NotNull(target);

                        host.ResetUndo();
                        host.Selection.SetSelectedComponents(new object[] { target });

                        int x = target.Location.X;
                        int y = target.Location.Y;

                        Assert.True(host.Commands.Invoke(MenuCommands.KeyMoveRight));
                        Assert.Equal(x + 1, target.Location.X);
                        Assert.Equal(y, target.Location.Y);

                        host.Save(tempPath);

                        string saved = File.ReadAllText(tempPath);
                        Assert.Contains("this." + target.Name + ".Location = new System.Drawing.Point(" +
                                        target.Location.X + ", " + target.Location.Y + ");", saved);
                        Assert.False(host.IsModified);
                    }
                });
            }
        }

        [Fact]
        public void Save_RealForm_WithANewControl_WritesIt()
        {
            // Machine-specific check: set GTABRIDGE_DESIGNER_PROJECT to the mod's .csproj.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");
            string directory = Path.GetDirectoryName(Path.GetFullPath(project));
            string formPath = Directory.GetFiles(directory, "*.Designer.cs").FirstOrDefault();
            Assert.NotNull(formPath);

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            string tempDirectory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-save");
            Directory.CreateDirectory(tempDirectory);
            string tempPath = Path.Combine(tempDirectory, "new-" + Path.GetFileName(formPath));
            File.Copy(formPath, tempPath, true);

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(output.TargetPath);
                Type formType = assembly.GetTypes().First(type =>
                    typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);

                OnSta(() =>
                {
                    DesignerToolbox toolbox = new DesignerToolbox();
                    toolbox.AddAssembly(kit);

                    using (DesignHost host = new DesignHost(toolbox))
                    {
                        bool loaded = host.Load(formType);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        string category = toolbox.Categories.First(c =>
                            !string.Equals(c, DesignerToolbox.WinFormsCategory, StringComparison.OrdinalIgnoreCase));
                        ToolboxItem item = toolbox.GetItems(category)[0];
                        Control created = host.AddFromToolbox(item) as Control;
                        Assert.NotNull(created);

                        string name = created.Site != null && !string.IsNullOrEmpty(created.Site.Name)
                            ? created.Site.Name
                            : created.Name;
                        Assert.False(string.IsNullOrEmpty(name));

                        // Per-control UiKit colors are plain properties with ShouldSerialize, so the
                        // designer writes them only when the mod changes them.
                        PropertyInfo surface = created.GetType().GetProperty("SurfaceColor");
                        if (surface != null)
                            surface.SetValue(created, System.Drawing.Color.FromArgb(1, 2, 3), null);

                        host.Save(tempPath);

                        string saved = File.ReadAllText(tempPath);
                        Assert.Contains("private " + created.GetType().FullName + " " + name + ";", saved);
                        Assert.Contains("this." + name + " = new " + created.GetType().FullName + "();", saved);
                        Assert.Contains("// " + name, saved);
                        Assert.Contains("this.Controls.Add(this." + name + ");", saved);

                        if (surface != null)
                            Assert.Contains("this." + name + ".SurfaceColor = System.Drawing.Color.FromArgb(", saved);
                    }
                });
            }
        }

        [Fact]
        public void SaveTwice_KeepsTheControlAddedOnceAndWritesLaterEdits()
        {
            OnSta(() =>
            {
                using (TempDirectory temp = new TempDirectory())
                {
                    string path = Path.Combine(temp.Path, "FakeForm.Designer.cs");
                    File.WriteAllText(path, MinimalDesigner);

                    using (DesignHost host = new DesignHost())
                    {
                        Assert.True(host.Load(FakePluginAssembly.Form));

                        // The file is the source of truth; a save without edits leaves it alone.
                        host.Save(path);
                        Assert.Equal(MinimalDesigner, File.ReadAllText(path));

                        IComponent created = host.AddFromToolbox(
                            host.Toolbox.Find("Button", DesignerToolbox.WinFormsCategory));
                        Assert.NotNull(created);

                        host.Save(path);
                        string once = File.ReadAllText(path);
                        Assert.Equal(1, CountOccurrences(once, "Button button1;"));

                        // The baseline moved to what was saved: a property changed after the first
                        // save is written, and the control is not declared a second time.
                        Button button = (Button)FindNamed((Control)host.RootComponent, "button1");
                        Assert.NotNull(button);
                        button.Text = "Changed";

                        host.Save(path);
                        string twice = File.ReadAllText(path);
                        Assert.Equal(1, CountOccurrences(twice, "Button button1;"));
                        Assert.Contains("this.button1.Text = \"Changed\";", twice);
                    }
                }
            });
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }

            return count;
        }

        private static Control FindNamed(Control root, string name)
        {
            if (root == null)
                return null;
            if (string.Equals(root.Name, name, StringComparison.Ordinal))
                return root;

            foreach (Control child in root.Controls)
            {
                Control found = FindNamed(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static Control FindLabel(Control root)
        {
            if (root is Label && !string.IsNullOrEmpty(root.Name))
                return root;

            foreach (Control child in root.Controls)
            {
                Control found = FindLabel(child);
                if (found != null)
                    return found;
            }

            return null;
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
