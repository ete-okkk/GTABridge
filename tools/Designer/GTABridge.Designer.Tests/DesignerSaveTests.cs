using System;
using System.ComponentModel.Design;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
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

        private const string ContainerSample =
            "namespace Sample\n" +
            "{\n" +
            "    partial class SampleForm\n" +
            "    {\n" +
            "        private void InitializeComponent()\n" +
            "        {\n" +
            "            this.panel = new System.Windows.Forms.Panel();\n" +
            "            this.panel.SuspendLayout();\n" +
            "            this.inner = new System.Windows.Forms.Label();\n" +
            "            this.ok = new System.Windows.Forms.Button();\n" +
            "            this.SuspendLayout();\n" +
            "            //\n" +
            "            // panel\n" +
            "            //\n" +
            "            this.panel.Name = \"panel\";\n" +
            "            this.panel.Controls.Add(this.inner);\n" +
            "            this.panel.ResumeLayout(false);\n" +
            "            //\n" +
            "            // inner\n" +
            "            //\n" +
            "            this.inner.Location = new System.Drawing.Point(6, 6);\n" +
            "            this.inner.Name = \"inner\";\n" +
            "            this.inner.Size = new System.Drawing.Size(100, 23);\n" +
            "            this.inner.TabIndex = 0;\n" +
            "            this.inner.Text = \"Inner\";\n" +
            "            //\n" +
            "            // ok\n" +
            "            //\n" +
            "            this.ok.Location = new System.Drawing.Point(12, 12);\n" +
            "            this.ok.Name = \"ok\";\n" +
            "            this.ok.Size = new System.Drawing.Size(75, 23);\n" +
            "            this.ok.TabIndex = 1;\n" +
            "            this.ok.Text = \"OK\";\n" +
            "            //\n" +
            "            // SampleForm\n" +
            "            //\n" +
            "            this.ClientSize = new System.Drawing.Size(320, 200);\n" +
            "            this.Controls.Add(this.panel);\n" +
            "            this.Controls.Add(this.ok);\n" +
            "            this.Name = \"SampleForm\";\n" +
            "            this.Text = \"Sample\";\n" +
            "            this.ResumeLayout(false);\n" +
            "        }\n" +
            "\n" +
            "        private System.Windows.Forms.Panel panel;\n" +
            "        private System.Windows.Forms.Label inner;\n" +
            "        private System.Windows.Forms.Button ok;\n" +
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
        public void ResizedForm_WritesTheClientSize()
        {
            // ClientSize is not browsable on Control, so it used to be left out of the snapshot
            // and the form reopened at its old size in the designer.
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);
                form.ClientSize = new Size(500, 420);

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("this.ClientSize = new System.Drawing.Size(500, 420);", updated);
                Assert.DoesNotContain("new System.Drawing.Size(320, 200)", updated);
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
        public void AddedControls_OnAFormWithoutFields_KeepTheDesignerLayout()
        {
            // The file a new form starts with has no fields and no creation statements, so the
            // writer used to insert every creation right after the opening brace (one blank line
            // per control) and the fields at ClassBodyEnd - 1 (the class brace lost its
            // indentation). MENUTEST/MenuDemo exposed both when the first controls were added.
            const string emptyForm =
                "namespace Sample\n" +
                "{\n" +
                "    partial class SampleForm\n" +
                "    {\n" +
                "        private void InitializeComponent()\n" +
                "        {\n" +
                "            this.SuspendLayout();\n" +
                "            //\n" +
                "            // SampleForm\n" +
                "            //\n" +
                "            this.ClientSize = new System.Drawing.Size(320, 200);\n" +
                "            this.Name = \"SampleForm\";\n" +
                "            this.Text = \"Sample\";\n" +
                "            this.ResumeLayout(false);\n" +
                "        }\n" +
                "    }\n" +
                "}\n";

            using (Form form = new Form())
            {
                form.Name = "SampleForm";
                form.ClientSize = new Size(320, 200);
                form.Text = "Sample";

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

                Label caption = new Label
                {
                    Name = "caption",
                    Text = "Caption",
                    Location = new Point(12, 48),
                    Size = new Size(100, 23),
                    TabIndex = 1
                };
                form.Controls.Add(caption);

                string updated = DesignerWriter.Write(form, before, emptyForm);

                Assert.Contains(
                    "            this.ok = new System.Windows.Forms.Button();\n" +
                    "            this.caption = new System.Windows.Forms.Label();\n" +
                    "            this.SuspendLayout();\n",
                    updated);

                Assert.Contains(
                    "        }\n" +
                    "\n" +
                    "        private System.Windows.Forms.Button ok;\n" +
                    "        private System.Windows.Forms.Label caption;\n" +
                    "    }\n" +
                    "}\n",
                    updated);

                Assert.DoesNotContain("\n\n\n", updated);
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
        public void RemovedContainer_RemovesItsChildrenWithoutOverlappingEdits()
        {
            // Deleting a UiTabControl also deletes its pages and their controls. The page's
            // this.tabs.Controls.Add(this.page) line belongs to the tab control's statements and to
            // the page's own Controls.Add, so it used to be recorded twice and the save failed with
            // "Two edits overlap at offset ..." (MENUTEST, 2026-12-10).
            using (Form form = CreateContainerForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                Panel panel = form.Controls.OfType<Panel>().Single();
                form.Controls.Remove(panel);

                string updated = DesignerWriter.Write(form, before, ContainerSample);

                Assert.DoesNotContain("panel", updated);
                Assert.DoesNotContain("inner", updated);
                Assert.Contains("this.ok.Text = \"OK\";", updated);
                Assert.Contains("this.Controls.Add(this.ok);", updated);
            }
        }

        [Fact]
        public void Save_RealForm_DeletingAContainer_RemovesItsWholeSubtree()
        {
            // Machine-specific check: set GTABRIDGE_DESIGNER_PROJECT to the mod's .csproj. It was
            // MENUTEST that exposed the overlap: deleting its UiTabControl also deletes the pages.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");
            string directory = Path.GetDirectoryName(Path.GetFullPath(project));
            string formPath = Directory.GetFiles(directory, "*.Designer.cs").FirstOrDefault();
            Assert.NotNull(formPath);

            string tempDirectory = Path.Combine(Path.GetTempPath(), "gtabridge-designer-save");
            Directory.CreateDirectory(tempDirectory);
            string tempPath = Path.Combine(tempDirectory, "deleted-" + Path.GetFileName(formPath));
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
                        Control container = FindContainer(root);
                        if (container == null)
                            return;

                        string name = container.Name;
                        string sibling = root.Controls.Cast<Control>()
                            .Where(control => control != container && !string.IsNullOrEmpty(control.Name))
                            .Select(control => control.Name)
                            .FirstOrDefault();

                        host.Selection.SetSelectedComponents(new object[] { container });
                        Assert.True(host.Commands.Invoke(StandardCommands.Delete));

                        host.Save(tempPath);

                        string saved = File.ReadAllText(tempPath);
                        Assert.DoesNotContain(name, saved);
                        Assert.DoesNotContain("UiTabPage", saved);
                        Assert.Contains("void InitializeComponent()", saved);
                        if (sibling != null)
                            Assert.Contains("this." + sibling, saved);
                    }
                });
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

        [Fact]
        public void DerivedColor_FollowsTheBaseInsteadOfBeingWritten()
        {
            // FillColor follows SurfaceColor and shouldSerialize is false while it was not set:
            // writing the derived value froze it and later changes to SurfaceColor (from code,
            // like a Click handler) stopped repainting the control.
            using (Form form = CreateForm())
            using (DerivedColorControl tint = new DerivedColorControl
            {
                Name = "tint",
                Location = new Point(12, 84),
                Size = new Size(100, 23),
                TabIndex = 2
            })
            {
                form.Controls.Add(tint);
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                tint.SurfaceColor = Color.Purple;

                string updated = DesignerWriter.Write(form, before, Sample);

                Assert.Contains("this.tint.SurfaceColor = System.Drawing.Color.Purple;", updated);
                Assert.DoesNotContain("this.tint.FillColor", updated);
            }
        }

        [Fact]
        public void NewControl_WritesOnlyThePropertiesItSerializes()
        {
            using (Form form = CreateForm())
            {
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                using (DerivedColorControl tint = new DerivedColorControl
                {
                    Name = "tint",
                    Location = new Point(12, 84),
                    Size = new Size(100, 23),
                    TabIndex = 2
                })
                {
                    tint.SurfaceColor = Color.Purple;
                    form.Controls.Add(tint);

                    string updated = DesignerWriter.Write(form, before, Sample);

                    Assert.Contains("this.tint.SurfaceColor = System.Drawing.Color.Purple;", updated);
                    Assert.DoesNotContain("this.tint.FillColor", updated);
                }
            }
        }

        [Fact]
        public void ResetColor_StillUpdatesAnExistingStatement()
        {
            // A statement that is already in the file must be written even when the value goes
            // back to the default: otherwise the old colour stays in the file.
            string sample = Sample.Replace(
                "            this.ok.Text = \"OK\";",
                "            this.ok.BackColor = System.Drawing.Color.Red;\n" +
                "            this.ok.Text = \"OK\";");

            using (Form form = CreateForm())
            {
                Button ok = form.Controls.OfType<Button>().Single();
                ok.BackColor = Color.Red;
                DesignerSnapshot before = DesignerSnapshot.Capture(form);

                ok.BackColor = Control.DefaultBackColor;

                string updated = DesignerWriter.Write(form, before, sample);

                Assert.DoesNotContain("this.ok.BackColor = System.Drawing.Color.Red;", updated);
                Assert.Contains("this.ok.BackColor = System.Drawing.", updated);
            }
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }

        private static Control FindContainer(Control root)
        {
            Control tabs = FindByTypeName(root, "UiTabControl");
            return tabs != null && tabs.Controls.Count > 1 ? tabs : null;
        }

        private static Control FindByTypeName(Control root, string typeName)
        {
            if (root == null)
                return null;

            foreach (Control child in root.Controls)
            {
                if (string.Equals(child.GetType().Name, typeName, StringComparison.Ordinal))
                    return child;

                Control nested = FindByTypeName(child, typeName);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        private static Form CreateContainerForm()
        {
            Form form = new Form
            {
                Name = "SampleForm",
                Text = "Sample",
                ClientSize = new Size(320, 200)
            };

            Panel panel = new Panel
            {
                Name = "panel",
                Location = new Point(12, 12),
                Size = new Size(160, 120)
            };

            Label inner = new Label
            {
                Name = "inner",
                Text = "Inner",
                Location = new Point(6, 6),
                Size = new Size(100, 23),
                TabIndex = 0
            };
            panel.Controls.Add(inner);
            form.Controls.Add(panel);

            Button ok = new Button
            {
                Name = "ok",
                Text = "OK",
                Location = new Point(12, 140),
                Size = new Size(75, 23),
                TabIndex = 1
            };
            form.Controls.Add(ok);

            return form;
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

        private static int CountOccurrences(string text, string value)        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }

            return count;
        }

        /// <summary>
        /// Minimal copy of a UiKit control: <see cref="FillColor"/> follows
        /// <see cref="SurfaceColor"/> and only counts as set when it was assigned.
        /// </summary>
        public sealed class DerivedColorControl : Control
        {
            private Color _surface = SystemColors.Control;
            private Color? _fill;

            public Color SurfaceColor
            {
                get { return _surface; }
                set
                {
                    _surface = value;
                    Invalidate();
                }
            }

            public Color FillColor
            {
                get { return _fill ?? _surface; }
                set
                {
                    _fill = value;
                    Invalidate();
                }
            }

            public bool ShouldSerializeSurfaceColor()
            {
                return !_surface.Equals(SystemColors.Control);
            }

            public bool ShouldSerializeFillColor()
            {
                return _fill.HasValue;
            }
        }
    }
}
