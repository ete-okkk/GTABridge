using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CSharp;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// The plugin sources the designer tests compile once per run: a real form with a button,
    /// a label and a custom control (direct event field), a form whose constructor throws and a
    /// kit with the control variations the toolbox has to filter.
    /// </summary>
    internal static class FakePluginAssembly
    {
        public const string KitSource = @"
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

        private const string FormsSource = @"
using System;
using System.Drawing;
using System.Windows.Forms;

namespace FakePlugin
{
    public enum FakeStyle { Plain, Fancy }

    public class StyledControl : Control
    {
        private string[] items = new string[0];

        public FakeStyle Style { get; set; }

        [System.ComponentModel.Category(""Data"")]
        public string[] Items
        {
            get { return this.items; }
            set { this.items = value; }
        }
    }

    public class FancyControl : Control
    {
        public event EventHandler Fancy;

        public void RaiseFancy()
        {
            if (this.Fancy != null)
                this.Fancy(this, EventArgs.Empty);
        }
    }

    public class FakeForm : Form
    {
        private Button ok;
        private Label caption;
        private FancyControl fancy;

        public FakeForm()
        {
            this.ok = new Button();
            this.ok.Text = ""OK"";
            this.ok.Location = new Point(12, 12);
            this.ok.Click += this.ok_Click;

            this.caption = new Label();
            this.caption.Text = ""Fake"";
            this.caption.Location = new Point(12, 48);

            this.fancy = new FancyControl();
            this.fancy.Location = new Point(12, 84);
            this.fancy.Fancy += this.fancy_Fancy;

            this.Controls.Add(this.ok);
            this.Controls.Add(this.caption);
            this.Controls.Add(this.fancy);
            this.ClientSize = new Size(320, 200);
        }

        private void ok_Click(object sender, EventArgs e)
        {
        }

        private void fancy_Fancy(object sender, EventArgs e)
        {
        }
    }

    public class BrokenForm : Form
    {
        public BrokenForm()
        {
            throw new InvalidOperationException(""the constructor is not design-safe"");
        }
    }

    public class ClickPad : Control
    {
        public bool Pressed;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.Pressed = true;
        }
    }

    public class ClickForm : Form
    {
        public ClickForm()
        {
            ClickPad pad = new ClickPad();
            pad.Name = ""pad"";
            pad.Location = new Point(8, 8);
            pad.Size = new Size(120, 80);
            this.Controls.Add(pad);
            this.ClientSize = new Size(220, 140);
        }
    }
}
";

        private static readonly Lazy<Assembly> Plugin =
            new Lazy<Assembly>(() => Assembly.LoadFrom(Compile("FakePlugin", FormsSource)));

        public static Assembly Assembly
        {
            get { return Plugin.Value; }
        }

        public static Type Form
        {
            get { return Assembly.GetType("FakePlugin.FakeForm", true); }
        }

        public static Type BrokenForm
        {
            get { return Assembly.GetType("FakePlugin.BrokenForm", true); }
        }

        public static Type ClickForm
        {
            get { return Assembly.GetType("FakePlugin.ClickForm", true); }
        }

        public static Type StyledControl
        {
            get { return Assembly.GetType("FakePlugin.StyledControl", true); }
        }

        public static Type FancyControl
        {
            get { return Assembly.GetType("FakePlugin.FancyControl", true); }
        }

        public static string Compile(string assemblyName, params string[] sources)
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

                CompilerResults results = provider.CompileAssemblyFromSource(parameters, sources);
                Assert.False(results.Errors.HasErrors,
                    assemblyName + ": " + string.Join(Environment.NewLine,
                        results.Errors.Cast<CompilerError>().Select(e => e.ToString())));
            }

            return path;
        }
    }
}
