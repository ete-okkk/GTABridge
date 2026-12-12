using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// The transparent background of a form: Windows Forms has no <c>BackColor = Transparent</c>
    /// for a top-level window, so the designer sets up a color key (<c>TransparencyKey</c> equal
    /// to the background) and saves both statements.
    /// </summary>
    public sealed class DesignerTransparencyTests
    {
        private const string Sample =
            "namespace Sample\n" +
            "{\n" +
            "    partial class TransparencySampleForm\n" +
            "    {\n" +
            "        private void InitializeComponent()\n" +
            "        {\n" +
            "            this.SuspendLayout();\n" +
            "            this.ClientSize = new System.Drawing.Size(320, 200);\n" +
            "            this.Name = \"TransparencySampleForm\";\n" +
            "            this.Text = \"Sample\";\n" +
            "            this.ResumeLayout(false);\n" +
            "        }\n" +
            "    }\n" +
            "}\n";

        [Fact]
        public void Enable_KeysTheBackground_AndDisablePaintsItAgain()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    Assert.True(host.Load(typeof(TransparencySampleForm)),
                        host.LoadError == null ? "fallback" : host.LoadError.ToString());

                    Form form = (Form)host.RootComponent;
                    Color original = form.BackColor;

                    Assert.False(host.IsTransparentBackground);

                    host.SetTransparentBackground(true);

                    Assert.True(host.IsTransparentBackground);
                    Assert.Equal(original.ToArgb(), form.BackColor.ToArgb());
                    Assert.Equal(original.ToArgb(), form.TransparencyKey.ToArgb());
                    Assert.True(host.IsModified);

                    host.SetTransparentBackground(false);

                    Assert.False(host.IsTransparentBackground);
                    Assert.True(form.TransparencyKey.IsEmpty);
                    Assert.Equal(original.ToArgb(), form.BackColor.ToArgb());
                }
            });
        }

        [Fact]
        public void ChangingTheBackground_WhileTransparent_MovesTheKeyWithIt()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    Assert.True(host.Load(typeof(TransparencySampleForm)), "load");
                    Form form = (Form)host.RootComponent;
                    host.SetTransparentBackground(true);

                    IComponentChangeService changes =
                        host.Surface.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
                    PropertyDescriptor backColor = TypeDescriptor.GetProperties(form)["BackColor"];
                    Assert.NotNull(changes);
                    Assert.NotNull(backColor);

                    object old = backColor.GetValue(form);
                    Color wanted = Color.FromArgb(255, 12, 34, 56);
                    changes.OnComponentChanging(form, backColor);
                    backColor.SetValue(form, wanted);
                    changes.OnComponentChanged(form, backColor, old, wanted);

                    Assert.Equal(wanted.ToArgb(), form.BackColor.ToArgb());
                    Assert.Equal(wanted.ToArgb(), form.TransparencyKey.ToArgb());
                    Assert.True(host.IsTransparentBackground);
                }
            });
        }

        [Fact]
        public void Save_WritesTheKey()
        {
            OnSta(() =>
            {
                using (TempDirectory temp = new TempDirectory())
                {
                    string path = Path.Combine(temp.Path, "TransparencySampleForm.Designer.cs");
                    File.WriteAllText(path, Sample);

                    using (DesignHost host = new DesignHost())
                    {
                        Assert.True(host.Load(typeof(TransparencySampleForm)), "load");
                        host.SetTransparentBackground(true);
                        host.Save(path);
                    }

                    string saved = File.ReadAllText(path);
                    Assert.Contains("this.TransparencyKey = System.Drawing.", saved);
                }
            });
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }

        /// <summary>Minimal form the design surface can host (public, parameterless constructor).</summary>
        public sealed class TransparencySampleForm : Form
        {
            public TransparencySampleForm()
            {
                Name = "TransparencySampleForm";
                Text = "Sample";
                ClientSize = new Size(320, 200);
            }
        }
    }
}
