using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// D1.5: wiring an event writes the <c>+=</c> line to the designer file and the handler method
    /// to the code-behind, without reformatting either file.
    /// </summary>
    public sealed class DesignerEventWiringTests
    {
        private const string Designer =
            "namespace Sample\r\n" +
            "{\r\n" +
            "    partial class SampleForm\r\n" +
            "    {\r\n" +
            "        private void InitializeComponent()\r\n" +
            "        {\r\n" +
            "            this.ok = new System.Windows.Forms.Button();\r\n" +
            "            this.caption = new System.Windows.Forms.Label();\r\n" +
            "            this.SuspendLayout();\r\n" +
            "            //\r\n" +
            "            // ok\r\n" +
            "            //\r\n" +
            "            this.ok.Location = new System.Drawing.Point(12, 12);\r\n" +
            "            this.ok.Name = \"ok\";\r\n" +
            "            this.ok.Size = new System.Drawing.Size(75, 23);\r\n" +
            "            this.ok.TabIndex = 0;\r\n" +
            "            this.ok.Text = \"OK\";\r\n" +
            "            //\r\n" +
            "            // caption\r\n" +
            "            //\r\n" +
            "            this.caption.Location = new System.Drawing.Point(12, 48);\r\n" +
            "            this.caption.Name = \"caption\";\r\n" +
            "            this.caption.Size = new System.Drawing.Size(100, 23);\r\n" +
            "            this.caption.TabIndex = 1;\r\n" +
            "            this.caption.Text = \"Caption\";\r\n" +
            "            //\r\n" +
            "            // SampleForm\r\n" +
            "            //\r\n" +
            "            this.ClientSize = new System.Drawing.Size(320, 200);\r\n" +
            "            this.Controls.Add(this.ok);\r\n" +
            "            this.Controls.Add(this.caption);\r\n" +
            "            this.Name = \"SampleForm\";\r\n" +
            "            this.Text = \"Sample\";\r\n" +
            "            this.ResumeLayout(false);\r\n" +
            "        }\r\n" +
            "\r\n" +
            "        private System.Windows.Forms.Button ok;\r\n" +
            "        private System.Windows.Forms.Label caption;\r\n" +
            "    }\r\n" +
            "}\r\n";

        private const string Code =
            "using System;\r\n" +
            "using System.Windows.Forms;\r\n" +
            "\r\n" +
            "namespace Sample\r\n" +
            "{\r\n" +
            "    public partial class SampleForm : Form\r\n" +
            "    {\r\n" +
            "        public SampleForm()\r\n" +
            "        {\r\n" +
            "            InitializeComponent();\r\n" +
            "        }\r\n" +
            "    }\r\n" +
            "}\r\n";

        [Fact]
        public void Add_WritesThePlusEqualsLineAndTheMethod()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                string codePath = temp.Write("SampleForm.cs", Code);

                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);
                bool changed = wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click",
                    typeof(EventHandler)));

                Assert.True(changed);
                Assert.Equal(codePath, wiring.CodeBehindPath);

                string designer = File.ReadAllText(designerPath);
                Assert.Contains("this.ok.Click += new System.EventHandler(this.ok_Click);", designer);
                Assert.True(
                    designer.IndexOf("this.ok.Text = \"OK\";", StringComparison.Ordinal) <
                    designer.IndexOf("this.ok.Click", StringComparison.Ordinal),
                    "the event must come after the properties of the block");
                Assert.True(
                    designer.IndexOf("this.ok.Click", StringComparison.Ordinal) <
                    designer.IndexOf("// caption", StringComparison.Ordinal),
                    "the event must stay inside the ok block");

                string code = File.ReadAllText(codePath);
                Assert.Contains("private void ok_Click(object sender, System.EventArgs e)", code);
                Assert.True(
                    code.IndexOf("public SampleForm()", StringComparison.Ordinal) <
                    code.IndexOf("private void ok_Click", StringComparison.Ordinal),
                    "the method must be after the constructor");
            }
        }

        [Fact]
        public void Add_IsIdempotent()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                string codePath = temp.Write("SampleForm.cs", Code);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);
                DesignerEventBinding binding = new DesignerEventBinding("ok", "Click", "ok_Click",
                    typeof(EventHandler));

                Assert.True(wiring.Apply(binding));
                string designer = File.ReadAllText(designerPath);
                string code = File.ReadAllText(codePath);

                Assert.False(wiring.Apply(binding));
                Assert.Equal(designer, File.ReadAllText(designerPath));
                Assert.Equal(code, File.ReadAllText(codePath));
                Assert.Equal(1, Count(designer, "this.ok.Click"));
                Assert.Equal(1, Count(code, "void ok_Click"));
            }
        }

        [Fact]
        public void Replace_ChangesTheHandlerAndKeepsTheOldMethod()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                string codePath = temp.Write("SampleForm.cs", Code);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click", typeof(EventHandler)));
                wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click2", typeof(EventHandler)));

                string designer = File.ReadAllText(designerPath);
                Assert.Contains("this.ok.Click += new System.EventHandler(this.ok_Click2);", designer);
                Assert.DoesNotContain("this.ok_Click)", designer);

                string code = File.ReadAllText(codePath);
                Assert.Contains("void ok_Click(", code);
                Assert.Contains("void ok_Click2(", code);
            }
        }

        [Fact]
        public void Unbind_RemovesTheLineAndKeepsTheMethod()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                string codePath = temp.Write("SampleForm.cs", Code);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click", typeof(EventHandler)));
                wiring.Apply(new DesignerEventBinding("ok", "Click", string.Empty, typeof(EventHandler)));

                string designer = File.ReadAllText(designerPath);
                Assert.DoesNotContain("this.ok.Click", designer);
                Assert.Contains("this.ok.Text = \"OK\";", designer);

                string code = File.ReadAllText(codePath);
                Assert.Contains("void ok_Click(", code);
            }
        }

        [Fact]
        public void RootEvent_UsesThisEventWithoutTheControlPrefix()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                temp.Write("SampleForm.cs", Code);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                wiring.Apply(new DesignerEventBinding("SampleForm", "Load", "SampleForm_Load",
                    typeof(EventHandler), true));

                string designer = File.ReadAllText(designerPath);
                Assert.Contains("this.Load += new System.EventHandler(this.SampleForm_Load);", designer);
                Assert.DoesNotContain("this.SampleForm.Load", designer);
                Assert.True(
                    designer.IndexOf("this.Text = \"Sample\";", StringComparison.Ordinal) <
                    designer.IndexOf("this.Load", StringComparison.Ordinal),
                    "the form event must come after the form properties");
                Assert.True(
                    designer.IndexOf("this.Load", StringComparison.Ordinal) <
                    designer.IndexOf("this.ResumeLayout", StringComparison.Ordinal),
                    "the form event must come before ResumeLayout");
            }
        }

        [Fact]
        public void MouseHandler_UsesTheDelegateSignature()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                string codePath = temp.Write("SampleForm.cs", Code);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                wiring.Apply(new DesignerEventBinding("ok", "MouseDown", "ok_MouseDown",
                    typeof(MouseEventHandler)));

                string designer = File.ReadAllText(designerPath);
                Assert.Contains(
                    "this.ok.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ok_MouseDown);",
                    designer);

                string code = File.ReadAllText(codePath);
                Assert.Contains(
                    "private void ok_MouseDown(object sender, System.Windows.Forms.MouseEventArgs e)", code);
            }
        }

        [Fact]
        public void MissingCodeBehind_ThrowsAndLeavesTheDesignerUntouched()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                DesignerException error = Assert.Throws<DesignerException>(() =>
                    wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click", typeof(EventHandler))));

                Assert.Contains("code-behind", error.Message);
                Assert.Equal(Designer, File.ReadAllText(designerPath));
            }
        }

        [Fact]
        public void ControlNotInTheFile_ThrowsAndLeavesTheDesignerUntouched()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                temp.Write("SampleForm.cs", Code);
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                DesignerException error = Assert.Throws<DesignerException>(() =>
                    wiring.Apply(new DesignerEventBinding("extra", "Click", "extra_Click", typeof(EventHandler))));

                Assert.Contains("not in the .Designer.cs", error.Message);
                Assert.Equal(Designer, File.ReadAllText(designerPath));
            }
        }

        [Fact]
        public void ExistingMethod_IsNotDuplicated()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                string codePath = temp.Write("SampleForm.cs",
                    Code.Replace("        public SampleForm()",
                        "        private void ok_Click(object sender, EventArgs e)\r\n" +
                        "        {\r\n" +
                        "        }\r\n" +
                        "\r\n" +
                        "        public SampleForm()"));
                DesignerEventWiring wiring = new DesignerEventWiring(designerPath);

                wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click", typeof(EventHandler)));

                Assert.Equal(1, Count(File.ReadAllText(codePath), "void ok_Click"));
            }
        }

        [Fact]
        public void EncodingAndBomArePreserved()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string path = Path.Combine(temp.Path, "SampleForm.Designer.cs");
                string text = Designer.Replace("// ok", "// ok \u00f1and\u00fa");
                File.WriteAllText(path, text, new UTF8Encoding(true));
                temp.Write("SampleForm.cs", Code);

                DesignerEventWiring wiring = new DesignerEventWiring(path);
                wiring.Apply(new DesignerEventBinding("ok", "Click", "ok_Click", typeof(EventHandler)));

                byte[] bytes = File.ReadAllBytes(path);
                Assert.Equal(0xEF, bytes[0]);
                Assert.Equal(0xBB, bytes[1]);
                Assert.Equal(0xBF, bytes[2]);
                Assert.Contains("\u00f1and\u00fa", File.ReadAllText(path));
            }
        }

        [Fact]
        public void Service_WritesImmediatelyAndDoesNotMarkTheDocument()
        {
            OnSta(() =>
            {
                using (TempDirectory temp = new TempDirectory())
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = ((Control)host.RootComponent).Controls.OfType<Button>().First();
                    button.Name = "ok";
                    host.CaptureSnapshot();

                    string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                    string codePath = temp.Write("SampleForm.cs", Code);

                    host.AttachSource(designerPath);
                    host.Events.Wiring.FileOpener = delegate(string path, int line) { return true; };

                    DesignerEventBinding applied = null;
                    host.Events.Applied += delegate(object sender, DesignerEventBindingEventArgs e)
                    {
                        applied = e.Binding;
                    };

                    EventDescriptor click = TypeDescriptor.GetEvents(button)["Click"];
                    host.Events.SetHandlerName(button, click, "ok_Click2");

                    Assert.False(host.IsModified);
                    Assert.NotNull(applied);
                    Assert.Equal("ok_Click2", applied.HandlerName);

                    Assert.Contains("this.ok.Click += new System.EventHandler(this.ok_Click2);",
                        File.ReadAllText(designerPath));
                    Assert.Contains("void ok_Click2(", File.ReadAllText(codePath));
                }
            });
        }

        [Fact]
        public void Service_WithoutSource_KeepsTheChangePendingUntilSave()
        {
            OnSta(() =>
            {
                using (TempDirectory temp = new TempDirectory())
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = ((Control)host.RootComponent).Controls.OfType<Button>().First();
                    button.Name = "ok";
                    host.CaptureSnapshot();

                    string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                    string codePath = temp.Write("SampleForm.cs", Code);

                    EventDescriptor click = TypeDescriptor.GetEvents(button)["Click"];
                    host.Events.SetHandlerName(button, click, "ok_Click2");

                    Assert.True(host.IsModified);
                    Assert.DoesNotContain("ok_Click2", File.ReadAllText(designerPath));

                    host.AttachSource(designerPath);
                    host.Save(designerPath);

                    Assert.False(host.IsModified);
                    Assert.Contains("this.ok.Click += new System.EventHandler(this.ok_Click2);",
                        File.ReadAllText(designerPath));
                    Assert.Contains("void ok_Click2(", File.ReadAllText(codePath));
                }
            });
        }

        [Fact]
        public void ShowCode_OpensTheHandlerLine()
        {
            OnSta(() =>
            {
                using (TempDirectory temp = new TempDirectory())
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = ((Control)host.RootComponent).Controls.OfType<Button>().First();
                    button.Name = "ok";
                    host.CaptureSnapshot();

                    string designerPath = temp.Write("SampleForm.Designer.cs", Designer);
                    string codePath = temp.Write("SampleForm.cs", Code);

                    host.AttachSource(designerPath);
                    string opened = null;
                    int line = -1;
                    host.Events.Wiring.FileOpener = delegate(string path, int number)
                    {
                        opened = path;
                        line = number;
                        return true;
                    };

                    EventDescriptor click = TypeDescriptor.GetEvents(button)["Click"];
                    host.Events.SetHandlerName(button, click, "ok_Click2");

                    Assert.True(host.Events.ShowCode(button, click));
                    Assert.Equal(codePath, opened);
                    Assert.True(line > 0, "the handler line was not found");
                }
            });
        }

        [Fact]
        public void EventWiring_RealForm_ReplacesTheHandlerInACopy()
        {
            // Machine-specific check: set GTABRIDGE_DESIGNER_PROJECT to the mod's .csproj.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");
            string directory = Path.GetDirectoryName(Path.GetFullPath(project));
            string formPath = Directory.GetFiles(directory, "*.Designer.cs").FirstOrDefault();
            Assert.NotNull(formPath);

            string className = Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(formPath));
            string codePath = Path.Combine(directory, className + ".cs");
            Assert.True(File.Exists(codePath), "the code-behind was not found: " + codePath);

            string tempDirectory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-events-real",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            string designerCopy = Path.Combine(tempDirectory, Path.GetFileName(formPath));
            string codeCopy = Path.Combine(tempDirectory, Path.GetFileName(codePath));
            File.Copy(formPath, designerCopy, true);
            File.Copy(codePath, codeCopy, true);

            try
            {
                using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
                {
                    System.Reflection.Assembly assembly = System.Reflection.Assembly.LoadFrom(output.TargetPath);
                    Type formType = assembly.GetTypes().First(type =>
                        typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);

                    OnSta(() =>
                    {
                        using (DesignHost host = new DesignHost())
                        {
                            Assert.True(host.Load(formType), host.LoadError == null ? "fallback" : host.LoadError.ToString());
                            host.AttachSource(designerCopy);

                            Control target = FindNamed(host.RootComponent as Control, "btnClose");
                            if (target == null)
                            {
                                // MENUTEST has no button with a compiled Click handler; the check
                                // only makes sense for a form such as MiUI or UiKitDemo.
                                return;
                            }

                            EventDescriptor click = TypeDescriptor.GetEvents(target)["Click"];
                            string oldHandler = host.Events.GetHandlerName(target, click);
                            Assert.False(string.IsNullOrEmpty(oldHandler), "btnClose has no compiled Click handler");

                            string newHandler = oldHandler + "_designer";
                            host.Events.SetHandlerName(target, click, newHandler);

                            Assert.False(host.IsModified);
                            Assert.Contains(
                                "this." + target.Name + ".Click += new System.EventHandler(this." + newHandler + ");",
                                File.ReadAllText(designerCopy));
                            Assert.Contains("void " + newHandler + "(", File.ReadAllText(codeCopy));
                        }
                    });
                }
            }
            finally
            {
                try
                {
                    Directory.Delete(tempDirectory, true);
                }
                catch (Exception)
                {
                    // A locked file must not hide the test result.
                }
            }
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

        private static int Count(string text, string value)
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

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }

        private sealed class TempDirectory : IDisposable
        {
            public TempDirectory()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                    "gtabridge-designer-events", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            public string Path { get; }

            public string Write(string name, string text)
            {
                string path = System.IO.Path.Combine(Path, name);
                File.WriteAllText(path, text, new UTF8Encoding(true));
                return path;
            }

            public void Dispose()
            {
                try
                {
                    Directory.Delete(Path, true);
                }
                catch (Exception)
                {
                    // A locked file must not hide the test result.
                }
            }
        }
    }
}
