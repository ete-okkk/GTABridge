using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// D1.4: the save path edits only what changed and leaves the rest of the file alone.
    /// </summary>
    public sealed class DesignerSaveTests
    {
        private const string Sample =
            "namespace Sample\n" +
            "{\n" +
            "    partial class SampleForm\n" +
            "    {\n" +
            "        private void InitializeComponent()\n" +
            "        {\n" +
            "            this.ok = new System.Windows.Forms.Button();\n" +
            "            this.caption = new System.Windows.Forms.Label();\n" +
            "            this.SuspendLayout();\n" +
            "            //\n" +
            "            // ok\n" +
            "            //\n" +
            "            this.ok.Location = new System.Drawing.Point(12, 12);\n" +
            "            this.ok.Name = \"ok\";\n" +
            "            this.ok.Size = new System.Drawing.Size(75, 23);\n" +
            "            this.ok.TabIndex = 0;\n" +
            "            this.ok.Text = \"OK\";\n" +
            "            //\n" +
            "            // caption\n" +
            "            //\n" +
            "            this.caption.Location = new System.Drawing.Point(12, 48);\n" +
            "            this.caption.Name = \"caption\";\n" +
            "            this.caption.Size = new System.Drawing.Size(100, 23);\n" +
            "            this.caption.TabIndex = 1;\n" +
            "            this.caption.Text = \"Caption\";\n" +
            "            //\n" +
            "            // SampleForm\n" +
            "            //\n" +
            "            this.ClientSize = new System.Drawing.Size(320, 200);\n" +
            "            this.Controls.Add(this.ok);\n" +
            "            this.Controls.Add(this.caption);\n" +
            "            this.Name = \"SampleForm\";\n" +
            "            this.Text = \"Sample\";\n" +
            "            this.ResumeLayout(false);\n" +
            "        }\n" +
            "\n" +
            "        private System.Windows.Forms.Button ok;\n" +
            "        private System.Windows.Forms.Label caption;\n" +
            "    }\n" +
            "}\n";

        [Fact]
        public void SaveWithoutChanges_ReturnsTheSameText()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);
                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Equal(Sample, updated);
            }
        }

        [Fact]
        public void ChangedProperty_ReplacesOnlyTheValue()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Button ok = form.Controls.OfType<Button>().Single();
                ok.Text = "Changed";

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("this.ok.Text = \"Changed\";", updated);
                Assert.DoesNotContain("this.ok.Text = \"OK\";", updated);
                Assert.Contains("this.caption.Text = \"Caption\";", updated);
                Assert.Equal(CountLines(Sample), CountLines(updated));
            }
        }

        [Fact]
        public void VisibleChange_WritesTheLocalFlag()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Label caption = form.Controls.OfType<Label>().Single();
                caption.Visible = false;

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("this.caption.Visible = false;", updated);
            }
        }

        [Fact]
        public void NewProperty_IsInsertedInAlphabeticalOrder()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Button ok = form.Controls.OfType<Button>().Single();
                ok.Enabled = false;

                string updated = DesignerWriter.Write(form, before, Sample);

                int enabled = updated.IndexOf("this.ok.Enabled", StringComparison.Ordinal);
                int location = updated.IndexOf("this.ok.Location", StringComparison.Ordinal);

                Assert.True(enabled > 0, "Enabled was not written");
                Assert.True(enabled < location, "Enabled must come before Location");
            }
        }

        [Fact]
        public void AddedControl_WritesFieldCreationBlockAndControlsAdd()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Label extra = new Label
                {
                    Name = "extra",
                    Text = "Extra",
                    Location = new Point(12, 84),
                    Size = new Size(100, 23),
                    TabIndex = 2
                };
                form.Controls.Add(extra);

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("private System.Windows.Forms.Label extra;", updated);
                Assert.Contains("this.extra = new System.Windows.Forms.Label();", updated);
                Assert.Contains("// extra", updated);
                Assert.Contains("this.extra.Name = \"extra\";", updated);
                Assert.Contains("this.extra.Text = \"Extra\";", updated);
                Assert.Contains("this.Controls.Add(this.extra);", updated);
            }
        }

        [Fact]
        public void RemovedControl_RemovesItsFieldCreationBlockAndControlsAdd()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Label caption = form.Controls.OfType<Label>().Single();
                form.Controls.Remove(caption);

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.DoesNotContain("caption", updated);
                Assert.DoesNotContain("this.Controls.Add(this.caption);", updated);
            }
        }

        [Fact]
        public void RenamedControl_RenamesTheFieldAndTheReferences()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Button ok = form.Controls.OfType<Button>().Single();
                ok.Name = "accept";

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("private System.Windows.Forms.Button accept;", updated);
                Assert.Contains("this.accept = new System.Windows.Forms.Button();", updated);
                Assert.Contains("this.accept.Name = \"accept\";", updated);
                Assert.Contains("// accept", updated);
                Assert.Contains("this.Controls.Add(this.accept);", updated);
                Assert.DoesNotContain("this.ok", updated);
                Assert.DoesNotContain("private System.Windows.Forms.Button ok;", updated);
            }
        }

        [Fact]
        public void EventLine_IsPreservedOnASaveAndRemovedWithItsControl()
        {
            string sample = Sample.Replace(
                "            this.ok.Text = \"OK\";\n",
                "            this.ok.Text = \"OK\";\n" +
                "            this.ok.Click += new System.EventHandler(this.ok_Click);\n");

            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                // The event line is not a property: an untouched save must keep it as is.
                Assert.Equal(sample, DesignerWriter.Write(form, before, sample));

                Button ok = form.Controls.OfType<Button>().Single();
                form.Controls.Remove(ok);

                string updated = DesignerWriter.Write(form, before, sample);

                Assert.DoesNotContain("this.ok.Click", updated);
                Assert.DoesNotContain("ok_Click", updated);
                Assert.Contains("this.caption.Text = \"Caption\";", updated);
            }
        }

        [Fact]
        public void ZOrderChange_ReordersTheControlsAddLines()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Label caption = form.Controls.OfType<Label>().Single();
                form.Controls.SetChildIndex(caption, 0);

                string updated = DesignerWriter.Write(form, before, Sample);

                int captionAdd = updated.IndexOf("this.Controls.Add(this.caption);", StringComparison.Ordinal);
                int okAdd = updated.IndexOf("this.Controls.Add(this.ok);", StringComparison.Ordinal);

                Assert.True(captionAdd > 0, "the caption add line is missing");
                Assert.True(okAdd > 0, "the ok add line is missing");
                Assert.True(captionAdd < okAdd, "the Controls.Add lines were not reordered");
            }
        }

        [Fact]
        public void RestoredControl_AfterUndoKeepsTheFileIdentical()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Label caption = form.Controls.OfType<Label>().Single();
                Point location = caption.Location;
                Size size = caption.Size;
                int tabIndex = caption.TabIndex;
                form.Controls.Remove(caption);

                // Undoing a delete restores a new instance with the same name and values.
                Label restored = new Label
                {
                    Name = "caption",
                    Text = "Caption",
                    Location = location,
                    Size = size,
                    TabIndex = tabIndex
                };
                form.Controls.Add(restored);

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Equal(Sample, updated);
            }
        }

        [Fact]
        public void SaveWithTheSameStaleBaseline_DoesNotDuplicateAControl()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Button added = new Button
                {
                    Name = "extra",
                    Text = "Extra",
                    Location = new Point(12, 84),
                    Size = new Size(75, 23),
                    TabIndex = 2
                };
                form.Controls.Add(added);

                string once = DesignerWriter.Write(form, before, Sample);
                Assert.Equal(1, CountOccurrences(once, "private System.Windows.Forms.Button extra;"));

                // Saving again without refreshing the baseline (the old behaviour) used to write
                // the same control a second time and leave a file that did not compile.
                string twice = DesignerWriter.Write(form, before, once);
                Assert.Equal(once, twice);
                Assert.Equal(1, CountOccurrences(twice, "private System.Windows.Forms.Button extra;"));
            }
        }

        private static Form CreateForm()
        {
            Form form = new Form
            {
                Name = "SampleForm",
                Text = "Sample",
                ClientSize = new Size(320, 200)
            };

            Button ok = new Button
            {
                Name = "ok",
                Text = "OK",
                Location = new Point(12, 12),
                Size = new Size(75, 23),
                TabIndex = 0
            };
            form.Controls.Add(ok);

            Label caption = new Label
            {
                Name = "caption",
                Text = "Caption",
                Location = new Point(12, 48),
                Size = new Size(100, 23),
                TabIndex = 1
            };
            form.Controls.Add(caption);

            return form;
        }

        private static int CountLines(string text)
        {
            return text.Split('\n').Length;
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
    }
}
