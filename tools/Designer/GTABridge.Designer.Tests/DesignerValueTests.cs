using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// D1.4: value formatting. The file is written on a Spanish machine too, so floats must use
    /// a dot and arrays must keep the CodeDom layout.
    /// </summary>
    public sealed class DesignerValueTests
    {
        private const string Sample =
            "namespace Sample\n" +
            "{\n" +
            "    partial class ValueForm\n" +
            "    {\n" +
            "        private void InitializeComponent()\n" +
            "        {\n" +
            "            this.kit = new KitControl();\n" +
            "            this.SuspendLayout();\n" +
            "            //\n" +
            "            // kit\n" +
            "            //\n" +
            "            this.kit.Location = new System.Drawing.Point(0, 0);\n" +
            "            this.kit.Name = \"kit\";\n" +
            "            this.kit.Size = new System.Drawing.Size(100, 50);\n" +
            "            this.kit.TabIndex = 0;\n" +
            "            this.kit.Value = 1000F;\n" +
            "            //\n" +
            "            // ValueForm\n" +
            "            //\n" +
            "            this.ClientSize = new System.Drawing.Size(300, 200);\n" +
            "            this.Controls.Add(this.kit);\n" +
            "            this.Name = \"ValueForm\";\n" +
            "            this.Text = \"Value\";\n" +
            "            this.ResumeLayout(false);\n" +
            "        }\n" +
            "\n" +
            "        private KitControl kit;\n" +
            "    }\n" +
            "}\n";

        [Fact]
        public void Float_UsesTheInvariantCulture()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("es-ES");
            try
            {
                using (Form form = CreateForm())
                {
                    DesignerSnapshot before = DesignerSnapshot.Capture(form);

                    KitControl kit = (KitControl)form.Controls[0];
                    kit.Value = 1234.5F;

                    string updated = DesignerWriter.Write(form, before, Sample);

                    Assert.Contains("this.kit.Value = 1234.5F;", updated);
                    Assert.DoesNotContain("1234,5F", updated);
                }
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Items_KeepsTheCodeDomArrayLayout()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                KitControl kit = (KitControl)form.Controls[0];
                kit.Items = new[] { "Uno", "Dos" };

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("this.kit.Items = new string[] {", updated);
                Assert.Contains("\"Uno\",", updated);
                Assert.Contains("\"Dos\"};", updated);
            }
        }

        [Fact]
        public void Color_KeepsTheFromArgbForm()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                KitControl kit = (KitControl)form.Controls[0];
                kit.BackColor = Color.FromArgb(20, 22, 26);

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("this.kit.BackColor = System.Drawing.Color.FromArgb(", updated);
            }
        }

        private static Form CreateForm()
        {
            Form form = new Form
            {
                Name = "ValueForm",
                Text = "Value",
                ClientSize = new Size(300, 200)
            };

            KitControl kit = new KitControl
            {
                Name = "kit",
                Location = new Point(0, 0),
                Size = new Size(100, 50),
                TabIndex = 0,
                Value = 1000F
            };
            form.Controls.Add(kit);

            return form;
        }

        private sealed class KitControl : Control
        {
            private string[] _items = new string[0];
            private float _value;

            public float Value
            {
                get { return _value; }
                set { _value = value; }
            }

            [Category("Data")]
            public string[] Items
            {
                get { return _items; }
                set { _items = value; }
            }
        }
    }
}
