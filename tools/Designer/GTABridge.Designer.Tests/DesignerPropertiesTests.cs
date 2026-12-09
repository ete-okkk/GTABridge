using System;
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class DesignerPropertiesTests
    {
        [Fact]
        public void DesignHost_ProvidesTheEventBindingAndChangeServices()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    Assert.True(host.Load(FakePluginAssembly.Form));

                    Assert.NotNull(host.Events);
                    Assert.Same(host.Events, host.Surface.GetService(typeof(IEventBindingService)));
                    Assert.Same(host.Events,
                        ((IServiceProvider)host.Host).GetService(typeof(IEventBindingService)));
                    Assert.NotNull(host.Changes);
                    Assert.Same(host.Changes, host.Surface.GetService(typeof(IComponentChangeService)));
                }
            });
        }

        [Fact]
        public void EventBinding_ReadsTheHandlersTheCompiledFormAlreadyWired()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);

                    Button button = Find<Button>(host);
                    PropertyDescriptor click = host.Events.GetEventProperties(
                        TypeDescriptor.GetEvents(button))["Click"];

                    Assert.NotNull(click);
                    Assert.Equal("ok_Click", click.GetValue(button));

                    // A direct event field (the C# default, as UiKit declares them).
                    Control fancy = Find(host, FakePluginAssembly.FancyControl);
                    PropertyDescriptor fancyEvent = host.Events.GetEventProperties(
                        TypeDescriptor.GetEvents(fancy))["Fancy"];

                    Assert.NotNull(fancyEvent);
                    Assert.Equal("fancy_Fancy", fancyEvent.GetValue(fancy));
                }
            });
        }

        [Fact]
        public void EventBinding_ListsCompatibleMethodsAndSuggestsUniqueNames()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = Find<Button>(host);
                    EventDescriptor click = TypeDescriptor.GetEvents(button)["Click"];

                    string[] compatible = host.Events.GetCompatibleMethods(click)
                        .Cast<string>().ToArray();
                    Assert.Contains("ok_Click", compatible);
                    Assert.Contains("fancy_Fancy", compatible);

                    string name = host.Events.CreateUniqueMethodName(button, click);
                    Assert.False(string.IsNullOrEmpty(name));
                    Assert.Contains("Click", name);

                    string second = host.Events.CreateUniqueMethodName(button, click);
                    Assert.Equal(name, second);
                }
            });
        }

        [Fact]
        public void EventBinding_SettingANameMarksTheDocumentAndResettingClearsIt()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = Find<Button>(host);
                    EventDescriptor click = TypeDescriptor.GetEvents(button)["Click"];
                    PropertyDescriptor property = host.Events.GetEventProperty(click);

                    int modified = 0;
                    host.Modified += delegate { modified++; };

                    property.SetValue(button, "ok_Click2");

                    Assert.Equal("ok_Click2", property.GetValue(button));
                    Assert.True(host.IsModified);
                    Assert.Equal(1, modified);

                    // An empty name unbinds the event; it does not fall back to the compiled
                    // handler, because the save path has to remove the += line.
                    property.ResetValue(button);

                    Assert.Equal(string.Empty, property.GetValue(button));
                    Assert.False(property.CanResetValue(button));
                    Assert.True(host.IsModified);

                    host.MarkSaved();

                    Assert.False(host.IsModified);
                    Assert.Equal(2, modified);
                }
            });
        }

        [Fact]
        public void DesignHost_MarksTheDocumentOnComponentChanges()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = Find<Button>(host);
                    PropertyDescriptor text = TypeDescriptor.GetProperties(button)["Text"];

                    int modified = 0;
                    host.Modified += delegate { modified++; };

                    Assert.False(host.IsModified);

                    host.Changes.OnComponentChanging(button, text);
                    host.Changes.OnComponentChanged(button, text, "OK", "Cancel");

                    Assert.True(host.IsModified);
                    Assert.Equal(1, modified);

                    host.MarkSaved();

                    Assert.False(host.IsModified);
                    Assert.Equal(2, modified);
                }
            });
        }

        [Fact]
        public void PropertyGrid_BindsTheSelectionIncludingMultipleControls()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (PropertyGrid grid = new PropertyGrid())
                {
                    host.Load(FakePluginAssembly.Form);

                    Button button = Find<Button>(host);
                    Control fancy = Find(host, FakePluginAssembly.FancyControl);

                    using (DesignerPropertyGrid binder = new DesignerPropertyGrid(grid, host))
                    {
                        Assert.NotNull(grid.SelectedObjects);
                        Assert.Single(grid.SelectedObjects);
                        Assert.Same(host.RootComponent, grid.SelectedObjects[0]);

                        host.Selection.SetSelectedComponents(new object[] { button, fancy });

                        Assert.True(grid.SelectedObjects.Length == 2,
                            "selection=" + host.Selection.SelectionCount +
                            " primary=" + host.Selection.PrimarySelection +
                            " grid=" + string.Join(",", grid.SelectedObjects.Select(value => value.GetType().Name)) +
                            " selected=" + string.Join(",",
                                host.Selection.GetSelectedComponents().Cast<object>()
                                    .Select(value => value.GetType().Name)));
                        Assert.Contains((object)button, grid.SelectedObjects);
                        Assert.Contains((object)fancy, grid.SelectedObjects);

                        host.Selection.SetSelectedComponents(null);
                        Assert.Empty(grid.SelectedObjects);
                    }
                }
            });
        }

        [Fact]
        public void PropertyGrid_CanEditTheConstructorControls()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (PropertyGrid grid = new PropertyGrid())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = Find<Button>(host);

                    using (new DesignerPropertyGrid(grid, host))
                    {
                        host.Selection.SetSelectedComponents(new object[] { button });

                        PropertyDescriptor text = TypeDescriptor.GetProperties(button)["Text"];
                        Assert.False(text.IsReadOnly);
                        Assert.Equal("OK", text.GetValue(button));

                        text.SetValue(button, "Changed");

                        Assert.Equal("Changed", button.Text);
                    }
                }
            });
        }

        [Fact]
        public void PropertyGrid_HasTheEventsTab()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (Form window = new Form())
                using (PropertyGrid grid = new PropertyGrid())
                {
                    window.Controls.Add(grid);
                    grid.Dock = DockStyle.Fill;
                    window.Show();

                    host.Load(FakePluginAssembly.Form);
                    using (new DesignerPropertyGrid(grid, host))
                    {
                        object tabs = typeof(PropertyGrid)
                            .GetProperty("PropertyTabs")
                            .GetValue(grid, null);

                        bool events = false;
                        int count = 0;
                        foreach (object tab in (IEnumerable)tabs)
                        {
                            count++;
                            if (tab is EventsTab)
                                events = true;
                        }

                        Assert.True(count >= 2, "the properties and events tabs are expected");
                        Assert.True(events, "the events tab was not added");

                        Button button = Find<Button>(host);
                        EventsTab eventsTab = (EventsTab)FindEventsTab(tabs);
                        Assert.True(eventsTab.CanExtend(button));
                        Assert.True(eventsTab.CanExtend(host.RootComponent));

                        // The toolbar has to show the events button, not only the tab in the collection.
                        FieldInfo buttonsField = typeof(PropertyGrid).GetField("viewTabButtons",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        ToolStripButton[] buttons = buttonsField == null
                            ? null
                            : buttonsField.GetValue(grid) as ToolStripButton[];
                        Assert.NotNull(buttons);
                        Assert.True(buttons.Length >= 2, "the events button is not in the toolbar");
                        Assert.True(buttons[1].Visible, "the events button is hidden");
                    }
                }
            });
        }

        [Fact]
        public void PropertyGrid_WireSelectedEvent_CreatesAHandlerForTheEventRow()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                using (Form window = new Form())
                using (PropertyGrid grid = new PropertyGrid())
                {
                    window.Controls.Add(grid);
                    grid.Dock = DockStyle.Fill;
                    window.Show();

                    host.Load(FakePluginAssembly.Form);
                    Button button = Find<Button>(host);

                    using (DesignerPropertyGrid binder = new DesignerPropertyGrid(grid, host))
                    {
                        host.Selection.SetSelectedComponents(new object[] { button });

                        // The events tab is the second toolbar button.
                        FieldInfo buttonsField = typeof(PropertyGrid).GetField("viewTabButtons",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        ToolStripButton[] buttons = buttonsField == null
                            ? null
                            : buttonsField.GetValue(grid) as ToolStripButton[];
                        Assert.NotNull(buttons);
                        Assert.True(buttons.Length >= 2);
                        buttons[1].PerformClick();

                        GridItem clickItem = FindEventItem(grid, "MouseDown");
                        Assert.True(clickItem != null, Describe(grid) + "\n" + DescribeButtons(buttons));                        grid.SelectedGridItem = clickItem;

                        EventDescriptor click = TypeDescriptor.GetEvents(button)["MouseDown"];
                        string before = host.Events.GetHandlerName(button, click);
                        Assert.True(string.IsNullOrEmpty(before));

                        // The row is painted by an internal PropertyGridView child; raise its
                        // MouseDoubleClick the way the real mouse does.
                        Control view = grid.Controls.Cast<Control>()
                            .First(control => control.GetType().Name == "PropertyGridView");
                        MethodInfo onDoubleClick = typeof(Control).GetMethod("OnMouseDoubleClick",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        Assert.NotNull(onDoubleClick);
                        onDoubleClick.Invoke(view, new object[]
                        {
                            new MouseEventArgs(MouseButtons.Left, 2, 0, 0, 0)
                        });

                        Assert.True(host.IsModified);
                        Assert.False(string.IsNullOrEmpty(host.Events.GetHandlerName(button, click)));
                    }
                }
            });
        }

        [Fact]
        public void EventProperty_UsesTheHandlerNameConverter()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    Button button = Find<Button>(host);
                    EventDescriptor click = TypeDescriptor.GetEvents(button)["Click"];
                    PropertyDescriptor property = host.Events.GetEventProperty(click);

                    TypeConverter converter = property.Converter;
                    Assert.True(converter.GetStandardValuesSupported());
                    Assert.False(converter.GetStandardValuesExclusive());
                    Assert.Contains("ok_Click",
                        converter.GetStandardValues(null).Cast<string>());

                    Assert.Equal("ok_Click", converter.ConvertTo(property.GetValue(button), typeof(string)));
                    Assert.Equal("newHandler", converter.ConvertFrom("newHandler"));
                }
            });
        }

        [Fact]
        public void PropertyGrid_UsesTheStandardStyleAndItemsEditors()
        {
            Control styled = (Control)Activator.CreateInstance(FakePluginAssembly.StyledControl);

            PropertyDescriptor items = TypeDescriptor.GetProperties(styled)["Items"];
            UITypeEditor itemsEditor = items.GetEditor(typeof(UITypeEditor)) as UITypeEditor;

            Assert.NotNull(itemsEditor);
            Assert.Equal("StringArrayEditor", itemsEditor.GetType().Name);

            PropertyDescriptor style = TypeDescriptor.GetProperties(styled)["Style"];
            Assert.IsType<EnumConverter>(style.Converter);
            Assert.True(style.Converter.GetStandardValuesSupported());
        }

        private static object FindEventsTab(object tabs)
        {
            foreach (object tab in (IEnumerable)tabs)
            {
                if (tab is EventsTab)
                    return tab;
            }

            return null;
        }

        private static GridItem FindEventItem(PropertyGrid grid, string name)
        {
            GridItem selected = grid.SelectedGridItem;
            if (selected == null)
                return null;

            GridItem root = selected;
            while (root.Parent != null)
                root = root.Parent;

            return FindEventItem(root, name);
        }

        private static GridItem FindEventItem(GridItem item, string name)
        {
            if (item.GridItemType == GridItemType.Property &&
                string.Equals(item.Label, name, StringComparison.Ordinal) &&
                item.PropertyDescriptor is EventPropertyDescriptor)
            {
                return item;
            }

            foreach (GridItem child in item.GridItems)
            {
                GridItem found = FindEventItem(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static string Describe(PropertyGrid grid)
        {
            GridItem selected = grid.SelectedGridItem;
            if (selected == null)
                return "no selected grid item";

            GridItem root = selected;
            while (root.Parent != null)
                root = root.Parent;

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.Append("selected=").Append(selected.Label).Append("; tab=")
                .Append(grid.SelectedTab == null ? "<null>" : grid.SelectedTab.TabName)
                .Append("; objects=");
            object[] objects = grid.SelectedObjects ?? new object[0];
            foreach (object item in objects)
                builder.Append(item.GetType().Name).Append(' ');
            builder.Append("; items=");
            Describe(root, builder, 0);
            return builder.ToString();
        }

        private static void Describe(GridItem item, System.Text.StringBuilder builder, int depth)
        {
            builder.Append(new string(' ', depth * 2)).Append(item.Label).Append(" [")
                .Append(item.GridItemType).Append("; ")
                .Append(item.PropertyDescriptor == null ? "null" : item.PropertyDescriptor.GetType().Name)
                .Append("]\n");
            foreach (GridItem child in item.GridItems)
                Describe(child, builder, depth + 1);
        }

        private static string DescribeButtons(ToolStripButton[] buttons)
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder("buttons:");
            for (int i = 0; i < buttons.Length; i++)
            {
                builder.Append("\n  ").Append(i).Append(": text='").Append(buttons[i].Text)
                    .Append("' tip='").Append(buttons[i].ToolTipText)
                    .Append("' visible=").Append(buttons[i].Visible)
                    .Append(" enabled=").Append(buttons[i].Enabled)
                    .Append(" checked=").Append(buttons[i].Checked);
            }

            return builder.ToString();
        }

        private static T Find<T>(DesignHost host) where T : class
        {
            Control form = host.RootComponent as Control;
            return form == null ? null : form.Controls.OfType<T>().FirstOrDefault();
        }

        private static Control Find(DesignHost host, Type type)
        {
            Control form = host.RootComponent as Control;
            return form == null
                ? null
                : form.Controls.Cast<Control>().FirstOrDefault(type.IsInstanceOfType);
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }
    }
}
