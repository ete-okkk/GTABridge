using System;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Design;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// D1.7: the real form is shown in a panel outside the game, the design changes are copied
    /// over it and a constructor that is not design-safe falls back to the canvas.
    /// </summary>
    public sealed class DesignerPreviewTests
    {
        [Fact]
        public void Load_ShowsTheRealFormAsABorderlessChild()
        {
            OnSta(() =>
            {
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.True(preview.Load(FakePluginAssembly.Form));
                    Assert.True(preview.IsLoaded);
                    Assert.Null(preview.Error);
                    Assert.Same(preview.Root, preview.View.Controls[0]);

                    Form form = Assert.IsAssignableFrom<Form>(preview.Root);
                    Assert.False(form.TopLevel);
                    Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
                    Assert.Equal(3, form.Controls.Count);
                    Assert.Equal("OK", form.Controls.OfType<Button>().First().Text);
                    Assert.Equal("Fake", form.Controls.OfType<Label>().First().Text);
                }
            });
        }

        [Fact]
        public void Interactive_IsTheDefault()
        {
            using (DesignerPreview preview = new DesignerPreview())
                Assert.True(preview.Interactive);
        }

        [Fact]
        public void Interactive_PreviewLetsTheControlHandleTheMouse()
        {
            OnSta(() =>
            {
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.True(preview.Load(FakePluginAssembly.ClickForm));

                    Control pad = ((Form)preview.Root).Controls["pad"];
                    SendLeftButtonDown(pad);

                    Assert.True(Pressed(pad));
                }
            });
        }

        [Fact]
        public void ReadOnlyPreview_SwallowsTheMouse()
        {
            OnSta(() =>
            {
                using (DesignerPreview preview = new DesignerPreview { Interactive = false })
                {
                    Assert.True(preview.Load(FakePluginAssembly.ClickForm));

                    Control pad = ((Form)preview.Root).Controls["pad"];
                    SendLeftButtonDown(pad);

                    Assert.False(Pressed(pad));
                }
            });
        }

        [Fact]
        public void Interactive_CanBeTurnedOffOnALoadedPreview()
        {
            OnSta(() =>
            {
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.True(preview.Load(FakePluginAssembly.ClickForm));

                    Control pad = ((Form)preview.Root).Controls["pad"];
                    SendLeftButtonDown(pad);
                    Assert.True(Pressed(pad));

                    preview.Interactive = false;
                    pad.GetType().GetField("Pressed").SetValue(pad, false);

                    SendLeftButtonDown(pad);
                    Assert.False(Pressed(pad));
                }
            });
        }

        [Fact]
        public void Load_Fails_WhenTheConstructorThrows()
        {
            OnSta(() =>
            {
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.False(preview.Load(FakePluginAssembly.BrokenForm));
                    Assert.False(preview.IsLoaded);
                    Assert.Null(preview.Root);
                    Assert.NotNull(preview.Error);
                    Assert.Contains("design-safe", preview.Error.ToString());
                    Assert.Empty(preview.View.Controls);
                }
            });
        }

        [Fact]
        public void Sync_CopiesTheCurrentDesignerValues()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.True(host.Load(FakePluginAssembly.Form));

                    Form design = (Form)host.RootComponent;
                    Button button = (Button)design.Controls["ok"];
                    button.Text = "Run";
                    button.Location = new Point(40, 50);
                    design.ClientSize = new Size(400, 260);

                    Assert.True(preview.Load(host.RootType));
                    preview.Sync(design);

                    Form shown = (Form)preview.Root;
                    Assert.Equal(new Size(400, 260), shown.ClientSize);
                    Assert.Equal("Run", ((Button)shown.Controls["ok"]).Text);
                    Assert.Equal(new Point(40, 50), shown.Controls["ok"].Location);
                }
            });
        }

        [Fact]
        public void Sync_AddsAndRemovesControls()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.True(host.Load(FakePluginAssembly.Form));
                    Assert.True(preview.Load(host.RootType));

                    Form design = (Form)host.RootComponent;
                    Form shown = (Form)preview.Root;
                    preview.Sync(design);
                    Assert.Equal(3, shown.Controls.Count);

                    ToolboxItem item = host.Toolbox.Find("Button", DesignerToolbox.WinFormsCategory);
                    Control added = (Control)host.AddFromToolbox(item);
                    string name = added.Site != null && !string.IsNullOrEmpty(added.Site.Name)
                        ? added.Site.Name
                        : added.Name;

                    preview.Sync(design);

                    Assert.Equal(4, shown.Controls.Count);
                    Control mirrored = shown.Controls[name];
                    Assert.NotNull(mirrored);
                    Assert.IsType<Button>(mirrored);
                    Assert.Equal(added.Location, mirrored.Location);

                    host.Selection.SetSelectedComponents(new object[] { added });
                    Assert.True(host.Commands.Invoke(StandardCommands.Delete));

                    preview.Sync(design);

                    Assert.Equal(3, shown.Controls.Count);
                    Assert.Null(shown.Controls[name]);
                }
            });
        }

        [Fact]
        public void Sync_FollowsTheZOrder()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (DesignerPreview preview = new DesignerPreview())
                {
                    Assert.True(host.Load(FakePluginAssembly.Form));
                    Assert.True(preview.Load(host.RootType));

                    Form design = (Form)host.RootComponent;
                    Form shown = (Form)preview.Root;

                    Control caption = design.Controls["caption"];
                    host.Selection.SetSelectedComponents(new object[] { caption });
                    Assert.True(host.Commands.Invoke(StandardCommands.BringToFront));

                    preview.Sync(design);

                    Assert.Equal(0, shown.Controls.GetChildIndex(shown.Controls["caption"]));
                }
            });
        }

        [Fact]
        public void Sync_KeepsTwoUnnamedControlsApart()
        {
            OnSta(() =>
            {
                using (Form design = new Form())
                using (DesignerPreview preview = new DesignerPreview())
                {
                    // Constructor-created controls often have no Name; two of the same type used to
                    // collapse into one because the preview paired only by name.
                    Panel first = new Panel { Location = new Point(1, 1), Size = new Size(20, 20) };
                    Panel second = new Panel { Location = new Point(40, 40), Size = new Size(20, 20) };
                    design.Controls.Add(first);
                    design.Controls.Add(second);

                    Assert.True(preview.Load(typeof(Form)));
                    preview.Sync(design);

                    Form shown = (Form)preview.Root;
                    Assert.Equal(2, shown.Controls.Count);
                    Assert.Equal(new Point(1, 1), shown.Controls[0].Location);
                    Assert.Equal(new Point(40, 40), shown.Controls[1].Location);
                }
            });
        }

        [Fact]
        public void Dispose_IsIdempotent()
        {
            DesignerPreview preview = new DesignerPreview();
            preview.Dispose();
            preview.Dispose();
        }

        [Fact]
        public void Preview_RealForm_WhenConfigured()
        {
            // Machine-specific check, like the design host tests: set GTABRIDGE_DESIGNER_PROJECT.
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
                    using (DesignerPreview preview = new DesignerPreview())
                    using (Form window = new Form())
                    {
                        // Host the preview panel in a real, visible window: a button-like control
                        // only raises Click when its window hierarchy is on screen.
                        window.ClientSize = new Size(900, 700);
                        preview.View.Dock = DockStyle.Fill;
                        window.Controls.Add(preview.View);
                        window.Show();

                        bool loaded = host.Load(formType);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        Assert.True(preview.Load(formType),
                            preview.Error == null ? "preview failed" : preview.Error.ToString());
                        preview.Sync(host.RootComponent as Control);

                        Assert.True(host.RootControlCount > 0, "the real form has no controls");
                        Assert.Equal(host.RootControlCount, ((Control)preview.Root).Controls.Count);

                        // The preview is interactive: a real UiTabControl switches page with a
                        // click on its strip, exactly as it does in game.
                        Control tabs = FindByTypeName((Control)preview.Root, "UiTabControl");
                        if (tabs != null && tabs.Controls.Count > 1)
                        {
                            PropertyInfo selected = tabs.GetType().GetProperty("SelectedIndex");
                            Assert.NotNull(selected);
                            selected.SetValue(tabs, 0, null);

                            // The strip splits its width in one segment per page: the far right
                            // one selects the last page.
                            int last = tabs.Controls.Count - 1;
                            int lParam = (5 << 16) | (tabs.Width - 2);
                            SendMessage(tabs.Handle, WmLeftButtonDown, (IntPtr)1, (IntPtr)lParam);

                            Assert.Equal(last, (int)selected.GetValue(tabs, null));
                        }

                        // A toggle flips and runs its handler, as in a real window.
                        Control toggle = FindByTypeName((Control)preview.Root, "UiToggle");
                        if (toggle != null)
                        {
                            PropertyInfo isChecked = toggle.GetType().GetProperty("Checked");
                            Assert.NotNull(isChecked);

                            // Select the page that holds the toggle first: the other pages are
                            // clipped, so a real click could not reach it.
                            Control page = toggle;
                            while (page != null && page.Parent != null && page.Parent != tabs)
                                page = page.Parent;
                            if (page != null && page.Parent == tabs && tabs != null)
                                tabs.GetType().GetProperty("SelectedIndex").SetValue(
                                    tabs, tabs.Controls.GetChildIndex(page), null);

                            bool before = (bool)isChecked.GetValue(toggle, null);
                            SendMessage(toggle.Handle, WmLeftButtonDown, (IntPtr)1, (IntPtr)0);
                            SendMessage(toggle.Handle, WmLeftButtonUp, IntPtr.Zero, IntPtr.Zero);

                            Assert.NotEqual(before, (bool)isChecked.GetValue(toggle, null));
                        }
                    }
                });
            }
        }

        private static Control FindByTypeName(Control root, string typeName)
        {
            foreach (Control child in root.Controls)
            {
                if (child.GetType().Name == typeName)
                    return child;

                Control nested = FindByTypeName(child, typeName);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }

        private const int WmLeftButtonDown = 0x0201;
        private const int WmLeftButtonUp = 0x0202;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static void SendLeftButtonDown(Control control)
        {
            int lParam = (10 << 16) | 10;
            SendMessage(control.Handle, WmLeftButtonDown, (IntPtr)1, (IntPtr)lParam);
        }

        private static bool Pressed(Control pad)
        {
            return (bool)pad.GetType().GetField("Pressed").GetValue(pad);
        }
    }
}
