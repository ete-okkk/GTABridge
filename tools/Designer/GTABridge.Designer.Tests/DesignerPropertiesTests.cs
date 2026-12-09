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
        public void EventBinding_SettingANameMarksTheDocumentAndResettingRestoresTheCompiledHandler()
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

                    property.ResetValue(button);

                    Assert.Equal("ok_Click", property.GetValue(button));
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

                        Assert.Equal(2, grid.SelectedObjects.Length);
                        Assert.Contains((object)button, grid.SelectedObjects);
                        Assert.Contains((object)fancy, grid.SelectedObjects);

                        host.Selection.SetSelectedComponents(null);
                        Assert.Empty(grid.SelectedObjects);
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
