using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// The "New form" scaffold: it writes the pair Visual Studio writes, the compiler accepts it
    /// and the designer's save path can edit it without special cases.
    /// </summary>
    public sealed class DesignerFormScaffoldTests
    {
        private const string ProjectXml =
            "<Project Sdk=\"Microsoft.NET.Sdk\">" +
            "  <PropertyGroup>" +
            "    <TargetFramework>net48</TargetFramework>" +
            "    <RootNamespace>mimenu</RootNamespace>" +
            "  </PropertyGroup>" +
            "</Project>";

        [Theory]
        [InlineData("MainForm")]
        [InlineData("MenuForm")]
        [InlineData("_form")]
        [InlineData("Form2")]
        public void Valid_names_are_accepted(string name)
        {
            Assert.True(DesignerFormScaffold.IsValidName(name));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("1Form")]
        [InlineData("Menu Form")]
        [InlineData("Menu-Form")]
        [InlineData("Menu.Form")]
        [InlineData("class")]
        [InlineData("void")]
        [InlineData("NUL")]
        [InlineData("com1")]
        public void Invalid_names_are_rejected(string name)
        {
            Assert.False(DesignerFormScaffold.IsValidName(name));
        }

        [Fact]
        public void Create_writes_the_pair_with_the_project_namespace_and_the_winforms_defaults()
        {
            string project = CreateProject();
            try
            {
                string folder = Path.Combine(Path.GetDirectoryName(project), "Menus");
                FormScaffoldResult result = DesignerFormScaffold.Create(project, folder, "MenuForm");

                Assert.True(File.Exists(result.CodePath));
                Assert.True(File.Exists(result.DesignerPath));
                Assert.Equal("MenuForm.cs", Path.GetFileName(result.CodePath));
                Assert.Equal("MenuForm.Designer.cs", Path.GetFileName(result.DesignerPath));
                Assert.Equal("mimenu.Menus", result.Namespace);

                string code = File.ReadAllText(result.CodePath);
                Assert.Contains("public partial class MenuForm : Form", code);
                Assert.Contains("namespace mimenu.Menus", code);
                Assert.Contains("InitializeComponent();", code);

                string designer = File.ReadAllText(result.DesignerPath);
                Assert.Contains("partial class MenuForm", designer);
                Assert.Contains("private void InitializeComponent()", designer);
                Assert.Contains("this.ClientSize = new System.Drawing.Size(300, 300);", designer);
                Assert.Contains("private System.ComponentModel.IContainer components = null;", designer);
                Assert.Contains("#region Windows Form Designer generated code", designer);

                // Visual Studio's encoding and line endings: the save path keeps them.
                byte[] bytes = File.ReadAllBytes(result.DesignerPath);
                Assert.False(bytes.Length > 2 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                    "the file must be UTF-8 without BOM");
                Assert.Contains("\r\n", designer);
            }
            finally
            {
                Delete(project);
            }
        }

        [Fact]
        public void Namespace_appends_the_folders_between_the_project_and_the_form()
        {
            string project = CreateProject();
            try
            {
                string folder = Path.Combine(Path.GetDirectoryName(project), "Menus", "Screens");
                string namespaceName = DesignerFormScaffold.NamespaceFor(project, folder);
                Assert.Equal("mimenu.Menus.Screens", namespaceName);
            }
            finally
            {
                Delete(project);
            }
        }

        [Fact]
        public void FullNameFor_reads_the_namespace_and_the_class_from_the_file()
        {
            string project = CreateProject();
            try
            {
                FormScaffoldResult result = DesignerFormScaffold.Create(
                    project, Path.Combine(Path.GetDirectoryName(project), "Menus"), "MenuForm");

                Assert.Equal("mimenu.Menus.MenuForm", DesignerFormScaffold.FullNameFor(result.DesignerPath));

                File.WriteAllText(result.DesignerPath,
                    "namespace Otro\r\n{\r\n    partial class MainForm\r\n    {\r\n" +
                    "        private void InitializeComponent()\r\n        {\r\n        }\r\n    }\r\n}\r\n",
                    new UTF8Encoding(false));
                Assert.Equal("Otro.MainForm", DesignerFormScaffold.FullNameFor(result.DesignerPath));

                File.WriteAllText(result.DesignerPath,
                    "partial class NoNamespace\r\n{\r\n    private void InitializeComponent()\r\n    {\r\n    }\r\n}\r\n",
                    new UTF8Encoding(false));
                Assert.Equal("NoNamespace", DesignerFormScaffold.FullNameFor(result.DesignerPath));

                Assert.Null(DesignerFormScaffold.FullNameFor(Path.Combine(Path.GetDirectoryName(project), "Nope.Designer.cs")));
            }
            finally
            {
                Delete(project);
            }
        }

        [Fact]
        public void Create_refuses_a_file_that_already_exists()
        {
            string project = CreateProject();
            try
            {
                string folder = Path.GetDirectoryName(project);
                DesignerFormScaffold.Create(project, folder, "MenuForm");

                DesignerException error = Assert.Throws<DesignerException>(
                    () => DesignerFormScaffold.Create(project, folder, "MenuForm"));
                Assert.Contains("already exists", error.Message);

                // The failed attempt leaves no half pair behind either.
                Assert.True(File.Exists(Path.Combine(folder, "MenuForm.cs")));
                Assert.True(File.Exists(Path.Combine(folder, "MenuForm.Designer.cs")));
            }
            finally
            {
                Delete(project);
            }
        }

        [Fact]
        public void Create_refuses_a_folder_outside_the_project()
        {
            string project = CreateProject();
            try
            {
                string outside = Path.Combine(Path.GetDirectoryName(project), "..", "outside");
                DesignerException error = Assert.Throws<DesignerException>(
                    () => DesignerFormScaffold.Create(project, outside, "MenuForm"));
                Assert.Contains("inside the project folder", error.Message);
            }
            finally
            {
                Delete(project);
            }
        }

        [Fact]
        public void Create_refuses_a_missing_project()
        {
            Assert.Throws<DesignerException>(() => DesignerFormScaffold.Create(
                Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid().ToString("N") + ".csproj"),
                Path.GetTempPath(),
                "MenuForm"));
        }

        [Fact]
        public void The_generated_pair_compiles_and_the_save_path_edits_it()
        {
            string project = CreateProject();
            try
            {
                string folder = Path.Combine(Path.GetDirectoryName(project), "Menus");
                FormScaffoldResult result = DesignerFormScaffold.Create(project, folder, "MenuForm");

                // 1. The pair compiles as written.
                string assemblyPath = FakePluginAssembly.Compile("NewFormScaffoldA",
                    File.ReadAllText(result.CodePath), File.ReadAllText(result.DesignerPath));
                Type formType = LoadFormType(assemblyPath);

                using (Form form = (Form)Activator.CreateInstance(formType))
                {
                    Assert.Equal("MenuForm", form.Name);
                    Assert.Equal("MenuForm", form.Text);
                    Assert.Equal(new Size(300, 300), form.ClientSize);

                    // 2. The designer writes a control into the generated file.
                    DesignerSnapshot before = DesignerSnapshot.Capture(form);
                    Button ok = new Button
                    {
                        Name = "ok",
                        Text = "OK",
                        Location = new Point(12, 12),
                        Size = new Size(75, 23),
                        TabIndex = 0
                    };
                    form.Controls.Add(ok);

                    string updated = DesignerWriter.Write(form, before, File.ReadAllText(result.DesignerPath));

                    Assert.Contains("private System.Windows.Forms.Button ok;", updated);
                    Assert.Contains("this.ok = new System.Windows.Forms.Button();", updated);
                    Assert.Contains("this.Controls.Add(this.ok);", updated);
                    // The form's own block is still there and keeps its order.
                    Assert.Contains("this.ClientSize = new System.Drawing.Size(300, 300);", updated);
                    Assert.Contains("this.Text = \"MenuForm\";", updated);

                    // 3. The edited pair still compiles.
                    string updatedPath = FakePluginAssembly.Compile("NewFormScaffoldB",
                        File.ReadAllText(result.CodePath), updated);
                    using (Form reloaded = (Form)Activator.CreateInstance(LoadFormType(updatedPath)))
                    {
                        Assert.Single(reloaded.Controls.OfType<Button>());
                    }
                }
            }
            finally
            {
                Delete(project);
            }
        }

        [Fact]
        public void The_generated_form_loads_on_the_surface_and_saves_the_first_control()
        {
            string project = CreateProject();
            try
            {
                FormScaffoldResult result = DesignerFormScaffold.Create(
                    project, Path.Combine(Path.GetDirectoryName(project), "Menus"), "MenuForm");

                string assemblyPath = FakePluginAssembly.Compile("NewFormScaffoldC",
                    File.ReadAllText(result.CodePath), File.ReadAllText(result.DesignerPath));
                Type formType = LoadFormType(assemblyPath);

                StaThread.Run(() =>
                {
                    using (DesignHost host = new DesignHost())
                    {
                        Assert.True(host.Load(formType));
                        Assert.Equal("mimenu.Menus.MenuForm", host.RootType.FullName);
                        Assert.Equal(0, host.RootControlCount);
                        host.CaptureSnapshot();

                        Control created = host.AddFromToolbox(
                            host.Toolbox.Find("Button", DesignerToolbox.WinFormsCategory)) as Control;
                        Assert.NotNull(created);
                        Assert.True(host.IsModified);

                        string saved = Path.Combine(Path.GetDirectoryName(result.DesignerPath),
                            "MenuForm.Saved.Designer.cs");
                        File.Copy(result.DesignerPath, saved, true);
                        host.Save(saved);
                        Assert.False(host.IsModified);

                        string text = File.ReadAllText(saved);
                        Assert.Contains("private System.Windows.Forms.Button " + created.Name + ";", text);
                        Assert.Contains("this." + created.Name + " = new System.Windows.Forms.Button();", text);
                        Assert.Contains("this.Controls.Add(this." + created.Name + ");", text);

                        // The saved file still compiles next to the generated code-behind.
                        string recompiled = FakePluginAssembly.Compile("NewFormScaffoldD",
                            File.ReadAllText(result.CodePath), text);
                        using (Form form = (Form)Activator.CreateInstance(LoadFormType(recompiled)))
                        {
                            Assert.Single(form.Controls.OfType<Button>());
                        }
                    }
                });
            }
            finally
            {
                Delete(project);
            }
        }

        private static Type LoadFormType(string assemblyPath)
        {
            Assembly assembly = Assembly.LoadFrom(assemblyPath);
            Type type = assembly.GetTypes().FirstOrDefault(candidate =>
                typeof(Form).IsAssignableFrom(candidate) && !candidate.IsAbstract);
            Assert.NotNull(type);
            return type;
        }

        private static string CreateProject()
        {
            string directory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-scaffold",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string project = Path.Combine(directory, "mimenu.csproj");
            File.WriteAllText(project, ProjectXml, new UTF8Encoding(false));
            return project;
        }

        private static void Delete(string project)
        {
            try
            {
                string directory = Path.GetDirectoryName(project);
                if (System.IO.Directory.Exists(directory))
                    System.IO.Directory.Delete(directory, true);
            }
            catch (Exception)
            {
                // A locked file must not fail the test after its assertions passed.
            }
        }
    }
}
