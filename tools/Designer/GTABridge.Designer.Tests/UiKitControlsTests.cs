using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    /// End-to-end checks for the four UiKit controls added in 0.5.0 (UiComboBox, UiRadioGroup,
    /// UiAccordion and UiToolTip). They are machine-specific, like the other real-project tests:
    /// set <c>GTABRIDGE_DESIGNER_PROJECT</c> to UiKitDemo (or any mod that copies UiKit.dll to
    /// its output) to run them.
    /// </summary>
    public sealed class UiKitControlsTests
    {
        [Fact]
        public void Toolbox_ListsTheNewControls()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            DesignerToolbox toolbox = new DesignerToolbox();
            int added = toolbox.AddAssembly(kit);

            Assert.True(added >= 17, "UiKit controls added to the toolbox: " + added);
            Assert.NotNull(toolbox.Find("UiComboBox", "UiKit"));
            Assert.NotNull(toolbox.Find("UiRadioGroup", "UiKit"));
            Assert.NotNull(toolbox.Find("UiAccordion", "UiKit"));
            Assert.NotNull(toolbox.Find("UiToolTip", "UiKit"));
            Assert.NotNull(toolbox.Find("UiLabel", "UiKit"));
        }

        [Fact]
        public void Catalog_LoadsWithTheNewControlsAndSavesUnchanged()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            string source = FindCatalogSource(output);
            if (!File.Exists(kit) || source == null)
                return;

            string original = File.ReadAllText(source);
            string temp = Path.Combine(Path.GetTempPath(),
                "gtabridge-uikit-catalog-" + Guid.NewGuid().ToString("N") + ".Designer.cs");
            File.Copy(source, temp, true);

            try
            {
                using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
                {
                    Assembly assembly = Assembly.LoadFrom(kit);
                    Type catalog = assembly.GetTypes().FirstOrDefault(type => type.Name == "UiKitCatalog");
                    if (catalog == null)
                        return;

                    OnSta(() =>
                    {
                        DesignerToolbox toolbox = new DesignerToolbox();
                        toolbox.AddAssembly(kit);

                        using (DesignHost host = new DesignHost(toolbox))
                        {
                            bool loaded = host.Load(catalog);
                            Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                            Control root = host.RootComponent as Control;
                            Assert.NotNull(FindByTypeName(root, "UiComboBox"));
                            Assert.NotNull(FindByTypeName(root, "UiRadioGroup"));
                            Assert.NotNull(FindByTypeName(root, "UiAccordion"));
                            Assert.NotNull(FindByTypeName(root, "UiToolTip"));

                            host.Save(temp);
                        }
                    });
                }

                Assert.Equal(original, File.ReadAllText(temp));
            }
            finally
            {
                File.Delete(temp);
            }
        }

        [Fact]
        public void NewControls_CanBeDroppedAndSaved()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            string source = FindCatalogSource(output);
            if (!File.Exists(kit) || source == null)
                return;

            string temp = Path.Combine(Path.GetTempPath(),
                "gtabridge-uikit-dropped-" + Guid.NewGuid().ToString("N") + ".Designer.cs");
            File.Copy(source, temp, true);

            try
            {
                using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
                {
                    Assembly assembly = Assembly.LoadFrom(kit);
                    Type catalog = assembly.GetTypes().FirstOrDefault(type => type.Name == "UiKitCatalog");
                    if (catalog == null)
                        return;

                    OnSta(() =>
                    {
                        DesignerToolbox toolbox = new DesignerToolbox();
                        toolbox.AddAssembly(kit);

                        using (DesignHost host = new DesignHost(toolbox))
                        {
                            bool loaded = host.Load(catalog);
                            Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                            Control combo = Add(host, toolbox, "UiComboBox", "e2eCombo");
                            Set(combo, "Items", new[] { "Uno", "Dos" });
                            Set(combo, "SelectedIndex", 1);
                            Set(combo, "Style", EnumValue(combo, "UiComboBoxStyle", "Pill"));

                            Control radio = Add(host, toolbox, "UiRadioGroup", "e2eRadio");
                            Set(radio, "Items", new[] { "A", "B" });
                            Set(radio, "SelectedIndex", 0);

                            Control accordion = Add(host, toolbox, "UiAccordion", "e2eAccordion");
                            Set(accordion, "Text", "Seccion E2E");
                            Set(accordion, "Expanded", false);

                            Label inside = new Label();
                            inside.Name = "e2eInside";
                            inside.Text = "Dentro";
                            inside.Location = new System.Drawing.Point(4, 4);
                            accordion.Controls.Add(inside);

                            Control tip = Add(host, toolbox, "UiToolTip", "e2eTip");
                            Set(tip, "TipText", "Ayuda E2E");

                            host.Save(temp);
                        }
                    });
                }

                string saved = File.ReadAllText(temp);
                Assert.Contains("e2eCombo", saved);
                Assert.Contains("e2eRadio", saved);
                Assert.Contains("e2eAccordion", saved);
                Assert.Contains("e2eTip", saved);
                Assert.Contains("new UiKit.UiComboBox()", saved);
                Assert.Contains("new UiKit.UiRadioGroup()", saved);
                Assert.Contains("new UiKit.UiAccordion()", saved);
                Assert.Contains("new UiKit.UiToolTip()", saved);
                Assert.Contains("this.e2eAccordion.Text = \"Seccion E2E\";", saved);
                Assert.Contains("this.e2eAccordion.Expanded = false;", saved);
                Assert.Contains("this.e2eAccordion.Controls.Add(this.e2eInside);", saved);
                Assert.Contains("this.e2eInside.Location = new System.Drawing.Point(4, 40);", saved);
                Assert.Contains("this.e2eTip.TipText = \"Ayuda E2E\";", saved);
            }
            finally
            {
                File.Delete(temp);
            }
        }

        [Fact]
        public void Controls_WorkOutsideTheDesigner()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(kit);
                Type comboType = assembly.GetType("UiKit.UiComboBox");
                Type radioType = assembly.GetType("UiKit.UiRadioGroup");
                Type accordionType = assembly.GetType("UiKit.UiAccordion");
                Type tipType = assembly.GetType("UiKit.UiToolTip");
                if (comboType == null || radioType == null || accordionType == null || tipType == null)
                    return;

                OnSta(() =>
                {
                    using (Form form = new Form())
                    {
                        form.ClientSize = new System.Drawing.Size(420, 320);
                        form.Show();

                        Control combo = (Control)Activator.CreateInstance(comboType);
                        combo.Location = new System.Drawing.Point(10, 10);
                        form.Controls.Add(combo);
                        Set(combo, "Items", new[] { "Uno", "Dos", "Tres" });
                        Set(combo, "SelectedIndex", 1);
                        Assert.Equal("Dos", Get(combo, "SelectedItem"));

                        Invoke(combo, "OpenDropDown");
                        Assert.True((bool)Get(combo, "DroppedDown"));
                        Invoke(combo, "CloseDropDown");
                        Assert.False((bool)Get(combo, "DroppedDown"));

                        Control radio = (Control)Activator.CreateInstance(radioType);
                        form.Controls.Add(radio);
                        Set(radio, "Items", new[] { "Facil", "Normal" });
                        Set(radio, "SelectedIndex", 0);
                        Assert.Equal("Facil", Get(radio, "SelectedItem"));

                        Control accordion = (Control)Activator.CreateInstance(accordionType);
                        Label below = new Label();
                        below.Text = "Debajo";
                        below.Location = new System.Drawing.Point(0, 200);
                        form.Controls.Add(below);
                        form.Controls.Add(accordion);
                        accordion.CreateControl();
                        Set(accordion, "AnimationEnabled", false);
                        Label inside = new Label();
                        inside.Text = "Contenido";
                        accordion.Controls.Add(inside);
                        Assert.Same(accordion.Controls, Get(accordion, "Content"));
                        Assert.Equal(160, accordion.Height);

                        // 0.7.0: el alto es el estado visible, asi que se encoge de verdad y empuja
                        // a los controles de debajo; el lienzo del disenador sigue la misma regla.
                        Set(accordion, "Expanded", false);
                        Assert.Null(accordion.Region);
                        Assert.Equal(40, accordion.Height);
                        Assert.Equal(80, below.Top);

                        Set(accordion, "Expanded", true);
                        Assert.Null(accordion.Region);
                        Assert.Equal(160, accordion.Height);
                        Assert.Equal(200, below.Top);

                        Control tip = (Control)Activator.CreateInstance(tipType);
                        tip.Location = new System.Drawing.Point(0, 0);
                        form.Controls.Add(tip);
                        Set(tip, "TipText", "Ayuda");
                        Invoke(tip, "SetToolTip", combo, "Ayuda del combo");
                        Invoke(tip, "ShowFor", combo, "Ayuda visible");
                        Assert.True(tip.Visible);
                        Invoke(tip, "HideTip");
                        Assert.False(tip.Visible);

                        form.Close();
                    }
                });
            }
        }

        [Fact]
        public void PrivateFonts_WorkInTheFormAndInTheDesigner()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            string fontsFolder = Path.Combine(output.OutputDirectory, "Fonts");
            if (!File.Exists(kit) || !Directory.Exists(fontsFolder))
                return;

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(kit);
                Type fonts = assembly.GetType("UiKit.UiFonts");
                Type demo = assembly.GetTypes().FirstOrDefault(type => type.Name == "DemoForm");
                if (fonts == null || demo == null)
                    return;

                OnSta(() =>
                {
                    MethodInfo loadDefault = fonts.GetMethod("LoadDefault");
                    Assert.NotNull(loadDefault);
                    loadDefault.Invoke(null, null);

                    IReadOnlyList<string> names =
                        (IReadOnlyList<string>)fonts.GetProperty("FamilyNames").GetValue(null, null);
                    Assert.Contains("Silkscreen", names);

                    object created = fonts.GetMethod("Create").Invoke(null,
                        new object[] { "Silkscreen", 9f, FontStyle.Regular });
                    using (Font font = (Font)created)
                    {
                        Assert.Equal("Silkscreen", font.FontFamily.Name);
                        Assert.True(TextRenderer.MeasureText("Hola", font).Width > 0);
                    }
                });

                OnSta(() =>
                {
                    using (DesignHost host = new DesignHost())
                    {
                        bool loaded = host.Load(demo);
                        Assert.True(loaded, host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        Control label = FindByName((Control)host.RootComponent, "lblFontPreview");
                        Assert.NotNull(label);
                        Assert.Equal("Silkscreen", label.Font.FontFamily.Name);
                    }
                });
            }
        }

        [Fact]
        public void UiLabel_PrioritizesTheUiKitFontProperties()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            string fontsFolder = Path.Combine(output.OutputDirectory, "Fonts");
            if (!File.Exists(kit) || !Directory.Exists(fontsFolder))
                return;

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(kit);
                Type labelType = assembly.GetType("UiKit.UiLabel");
                Type fonts = assembly.GetType("UiKit.UiFonts");
                if (labelType == null || fonts == null)
                    return;

                OnSta(() =>
                {
                    fonts.GetMethod("LoadDefault").Invoke(null, null);

                    Control label = (Control)Activator.CreateInstance(labelType);
                    try
                    {
                        PropertyInfo family = labelType.GetProperty("FontFamily");
                        PropertyInfo size = labelType.GetProperty("FontSize");
                        PropertyInfo style = labelType.GetProperty("FontStyle");
                        PropertyInfo font = labelType.GetProperty("Font");
                        Assert.NotNull(family);
                        Assert.NotNull(size);
                        Assert.NotNull(style);
                        Assert.NotNull(font);

                        BrowsableAttribute browsable = font.GetCustomAttribute<BrowsableAttribute>();
                        Assert.NotNull(browsable);
                        Assert.False(browsable.Browsable, "The standard Font stays out of the grid.");

                        family.SetValue(label, "Silkscreen");
                        size.SetValue(label, 14f);
                        style.SetValue(label, FontStyle.Regular);

                        Assert.Equal("Silkscreen", label.Font.FontFamily.Name);
                        Assert.Equal(14f, label.Font.Size);

                        PropertyDescriptor descriptor = TypeDescriptor.GetProperties(label)["FontFamily"];
                        Assert.NotNull(descriptor);
                        StringConverter converter = descriptor.Converter as StringConverter;
                        Assert.NotNull(converter);
                        Assert.Contains("Silkscreen", converter.GetStandardValues(null).Cast<string>());

                        // The UiKit family wins even after assigning the standard Font.
                        using (Font standard = new Font("Arial", 20f))
                        {
                            label.Font = standard;
                            Assert.Equal("Silkscreen", label.Font.FontFamily.Name);
                        }

                        // Clearing every UiKit font property returns to the standard font.
                        family.SetValue(label, string.Empty);
                        size.SetValue(label, 0f);
                        style.SetValue(label, FontStyle.Regular);
                        Assert.Equal("Arial", label.Font.FontFamily.Name);
                        Assert.Equal(20f, label.Font.Size);
                    }
                    finally
                    {
                        label.Dispose();
                    }
                });
            }
        }

        [Fact]
        public void UiInput_BackspaceKeepsTheCaretAtTheEnd()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(kit);
                Type inputType = assembly.GetType("UiKit.UiInput");
                if (inputType == null)
                    return;

                OnSta(() =>
                {
                    Control input = (Control)Activator.CreateInstance(inputType);
                    try
                    {
                        MethodInfo keyDown = inputType.GetMethod("OnKeyDown",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        Assert.NotNull(keyDown);
                        MethodInfo gotFocus = inputType.GetMethod("OnGotFocus",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        Assert.NotNull(gotFocus);
                        FieldInfo caret = inputType.GetField("_caret",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        Assert.NotNull(caret);

                        input.Text = "abc";

                        // Focusing puts the caret at the end, which is the state the user is in
                        // after typing.
                        gotFocus.Invoke(input, new object[] { EventArgs.Empty });
                        Assert.Equal(3, (int)caret.GetValue(input));

                        keyDown.Invoke(input, new object[] { new KeyEventArgs(Keys.Back) });

                        // Deleting the last character leaves the caret after the new last one.
                        // It used to end one position early (clamped by OnTextChanged and then
                        // decremented again), so the final character stayed to its right.
                        Assert.Equal("ab", input.Text);
                        Assert.Equal(2, (int)caret.GetValue(input));

                        keyDown.Invoke(input, new object[] { new KeyEventArgs(Keys.Back) });
                        Assert.Equal("a", input.Text);
                        Assert.Equal(1, (int)caret.GetValue(input));
                    }
                    finally
                    {
                        input.Dispose();
                    }
                });
            }
        }

        [Fact]
        public void TabControl_HonorsASelectedIndexSavedBeforeItsPages()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            using (AssemblyResolver resolver = new AssemblyResolver(output.OutputDirectory))
            {
                Assembly assembly = Assembly.LoadFrom(kit);
                Type tabsType = assembly.GetType("UiKit.UiTabControl");
                Type pageType = assembly.GetType("UiKit.UiTabPage");
                if (tabsType == null || pageType == null)
                    return;

                OnSta(() =>
                {
                    Control tabs = (Control)Activator.CreateInstance(tabsType);
                    try
                    {
                        PropertyInfo selectedIndex = tabsType.GetProperty("SelectedIndex");
                        PropertyInfo selectedPage = tabsType.GetProperty("SelectedPage");

                        // The *.Designer.cs writes SelectedIndex in the control's block, before
                        // the Controls.Add lines of its pages.
                        selectedIndex.SetValue(tabs, 1, null);

                        Control first = (Control)Activator.CreateInstance(pageType);
                        Control second = (Control)Activator.CreateInstance(pageType);
                        tabs.Controls.Add(first);
                        tabs.Controls.Add(second);

                        Assert.Equal(1, (int)selectedIndex.GetValue(tabs, null));
                        Assert.Same(second, selectedPage.GetValue(tabs, null));

                        // An index beyond the pages is clamped, not kept broken.
                        selectedIndex.SetValue(tabs, 0, null);
                        selectedIndex.SetValue(tabs, 9, null);
                        Assert.Equal(1, (int)selectedIndex.GetValue(tabs, null));
                        Assert.Same(second, selectedPage.GetValue(tabs, null));
                    }
                    finally
                    {
                        tabs.Dispose();
                    }
                });
            }
        }

        [Fact]
        public void NewControl_DroppedOnATabControl_GoesToItsSelectedPage()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            // The shadow copy is what lets the design surface resolve the custom
            // UiTabControlDesigner, which is the designer the toolbox talks to.
            using (AssemblyShadow shadow = AssemblyShadow.Create(output.OutputDirectory))
            using (AssemblyResolver resolver = new AssemblyResolver(shadow.Directory))
            {
                Assembly assembly = Assembly.LoadFrom(Path.Combine(shadow.Directory, "UiKit.dll"));
                Type tabsType = assembly.GetType("UiKit.UiTabControl");
                if (tabsType == null)
                    return;

                OnSta(() =>
                {
                    DesignerToolbox toolbox = new DesignerToolbox();
                    toolbox.AddAssembly(Path.Combine(shadow.Directory, "UiKit.dll"));

                    using (DesignHost host = new DesignHost(toolbox))
                    {
                        Assert.True(host.Load(typeof(Form)),
                            host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        Control tabs = (Control)host.AddFromToolbox(toolbox.Find("UiTabControl", "UiKit"));
                        Assert.NotNull(tabs);
                        Assert.Equal(2, tabs.Controls.Count); // Tab 1 and Tab 2

                        tabsType.GetProperty("SelectedIndex").SetValue(tabs, 1, null);
                        object page = tabsType.GetProperty("SelectedPage").GetValue(tabs, null);
                        Assert.NotNull(page);

                        Select(host, tabs);
                        Control input = (Control)host.AddFromToolbox(toolbox.Find("UiInput", "UiKit"));

                        Assert.NotNull(input);
                        Assert.NotSame(tabs, input);
                        Assert.Same(page, input.Parent);
                    }
                });
            }
        }

        [Fact]
        public void Toolbox_UsesTheVisibleTabPage_EvenWhenTheSelectionIsOnAHiddenPage()
        {
            ProjectOutput output = BuildConfiguredProject();
            if (output == null)
                return;

            string kit = Path.Combine(output.OutputDirectory, "UiKit.dll");
            if (!File.Exists(kit))
                return;

            using (AssemblyShadow shadow = AssemblyShadow.Create(output.OutputDirectory))
            using (AssemblyResolver resolver = new AssemblyResolver(shadow.Directory))
            {
                Assembly assembly = Assembly.LoadFrom(Path.Combine(shadow.Directory, "UiKit.dll"));
                Type tabsType = assembly.GetType("UiKit.UiTabControl");
                if (tabsType == null)
                    return;

                OnSta(() =>
                {
                    DesignerToolbox toolbox = new DesignerToolbox();
                    toolbox.AddAssembly(Path.Combine(shadow.Directory, "UiKit.dll"));

                    using (DesignHost host = new DesignHost(toolbox))
                    {
                        Assert.True(host.Load(typeof(Form)),
                            host.LoadError == null ? "fallback" : host.LoadError.ToString());

                        Control tabs = Add(host, toolbox, "UiTabControl", "tabHost");
                        Control first = tabs.Controls[0];
                        Control second = tabs.Controls[1];

                        Select(host, first);
                        Control input = Add(host, toolbox, "UiInput", "pageOneInput");
                        Assert.Same(first, input.Parent);

                        // The user switches to the second tab and the control of the first one
                        // stays selected; the toolbox must use the page that is on screen.
                        tabsType.GetProperty("SelectedIndex").SetValue(tabs, 1, null);
                        Select(host, input);

                        Control card = Add(host, toolbox, "UiCard", "visiblePageCard");
                        Assert.Same(second, card.Parent);
                        Assert.NotSame(input, card);
                    }
                });
            }
        }

        private static void Select(DesignHost host, object component)
        {
            ISelectionService selection = host.Selection;
            Assert.NotNull(selection);
            selection.SetSelectedComponents(new object[] { component }, SelectionTypes.Primary);
        }

        private static ProjectOutput BuildConfiguredProject()
        {
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return null;

            return new ProjectHost().Build(project, "Debug");
        }

        private static string FindCatalogSource(ProjectOutput output)
        {
            string project = Path.GetDirectoryName(Path.GetFullPath(output.TargetPath));
            string root = Path.GetFullPath(Path.Combine(project, "..", ".."));

            // UiKitDemo lives next to UiKit in this machine; any other project simply skips the
            // catalog round-trip (the toolbox and the live controls still run).
            string source = Path.Combine(root, "..", "UiKit", "UiKitCatalog.Designer.cs");
            return File.Exists(source) ? Path.GetFullPath(source) : null;
        }

        private static Control Add(DesignHost host, DesignerToolbox toolbox, string name, string field)
        {
            ToolboxItem item = toolbox.Find(name, "UiKit");
            Assert.NotNull(item);

            Control control = host.AddFromToolbox(item) as Control;
            Assert.NotNull(control);
            control.Name = field;
            if (control.Site != null)
                control.Site.Name = field;

            return control;
        }

        private static Control FindByName(Control root, string name)
        {
            if (root == null)
                return null;

            if (string.Equals(root.Name, name, StringComparison.Ordinal))
                return root;

            foreach (Control child in root.Controls)
            {
                Control found = FindByName(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static Control FindByTypeName(Control root, string typeName)
        {
            if (root == null)
                return null;

            if (root.GetType().Name == typeName)
                return root;

            foreach (Control child in root.Controls)
            {
                Control found = FindByTypeName(child, typeName);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static object Get(object target, string property)
        {
            return target.GetType().GetProperty(property).GetValue(target, null);
        }

        private static void Set(object target, string property, object value)
        {
            target.GetType().GetProperty(property).SetValue(target, value, null);
        }

        private static object EnumValue(object target, string enumName, string value)
        {
            Type type = target.GetType().Assembly.GetType("UiKit." + enumName);
            Assert.NotNull(type);
            return Enum.Parse(type, value);
        }

        private static void Invoke(object target, string method, params object[] arguments)
        {
            target.GetType().GetMethod(method).Invoke(target, arguments);
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }
    }
}
