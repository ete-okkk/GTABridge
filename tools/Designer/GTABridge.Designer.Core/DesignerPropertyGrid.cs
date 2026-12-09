using System;
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Binds a <see cref="PropertyGrid"/> to the design surface: selection (including multiple
    /// controls), the events tab and the property/event editors that the grid offers by default.
    /// </summary>
    /// <remarks>
    /// The runtime <see cref="PropertyGrid"/> only adds its properties tab; the events tab is a
    /// design-time tab that the host has to add. The collection that owns it is internal, so it is
    /// reached through reflection, which is stable on .NET Framework 4.8. The grid reads the
    /// <c>Style</c> enum and the <c>Items</c> array with its standard editors once the selected
    /// object exposes them.
    /// </remarks>
    public sealed class DesignerPropertyGrid : IDisposable
    {
        private readonly PropertyGrid _grid;
        private readonly DesignHost _host;
        private ISelectionService _selection;
        private bool _disposed;

        /// <summary>Binds <paramref name="grid"/> to <paramref name="host"/>.</summary>
        public DesignerPropertyGrid(PropertyGrid grid, DesignHost host)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            if (host == null)
                throw new ArgumentNullException(nameof(host));

            _grid = grid;
            _host = host;

            _grid.ToolbarVisible = true;
            _grid.HelpVisible = true;
            _grid.CommandsVisibleIfAvailable = true;
            _grid.PropertySort = PropertySort.Categorized;

            // The events tab is created with the grid's site as its service provider; the grid
            // is not sited by the window, so the surface is exposed through a small ISite.
            _grid.Site = new GridSite(_host.Surface, _grid);

            AddEventsTab(_grid);

            // The grid may already follow the design host; clear the selection so the next one
            // counts as a change and the toolbar picks up the events tab.
            _grid.SelectedObjects = null;
            HookSelection();
            RefreshTabVisibility(_grid);
        }

        /// <summary>The bound grid.</summary>
        public PropertyGrid Grid
        {
            get { return _grid; }
        }

        /// <summary>
        /// Adds the design-time events tab to <paramref name="grid"/>. It is idempotent: a grid
        /// that already has one is left untouched.
        /// </summary>
        public static bool AddEventsTab(PropertyGrid grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            try
            {
                PropertyInfo property = typeof(PropertyGrid).GetProperty("PropertyTabs",
                    BindingFlags.Instance | BindingFlags.Public);
                object tabs = property == null ? null : property.GetValue(grid, null);
                if (tabs == null)
                    return false;

                foreach (object tab in (IEnumerable)tabs)
                {
                    if (tab is EventsTab)
                        return true;
                }

                MethodInfo add = tabs.GetType().GetMethod("AddTabType",
                    new[] { typeof(Type), typeof(PropertyTabScope) });
                if (add == null)
                    return false;

                add.Invoke(tabs, new object[] { typeof(EventsTab), PropertyTabScope.Document });
                return true;
            }
            catch (Exception)
            {
                // The events tab is a convenience; properties still work without it.
                return false;
            }
        }

        /// <summary>Re-reads the selection and pushes it to the grid.</summary>
        public void RefreshSelection()
        {
            OnSelectionChanged(null, EventArgs.Empty);
        }

        /// <summary>Stops listening to the selection service.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            if (_selection != null)
            {
                _selection.SelectionChanged -= OnSelectionChanged;
                _selection = null;
            }
        }

        private void HookSelection()
        {
            _selection = _host.Selection;
            if (_selection == null)
                return;

            _selection.SelectionChanged += OnSelectionChanged;
            OnSelectionChanged(null, EventArgs.Empty);
        }

        private void OnSelectionChanged(object sender, EventArgs e)
        {
            if (_disposed)
                return;

            ICollection components = _selection == null ? null : _selection.GetSelectedComponents();
            if (components == null || components.Count == 0)
            {
                _grid.SelectedObjects = null;
                return;
            }

            object[] selected = new object[components.Count];
            components.CopyTo(selected, 0);
            _grid.SelectedObjects = selected;
        }

        /// <summary>
        /// The events button is created when the tab is added after the toolbar exists; this
        /// makes the grid re-evaluate which tabs apply to the current selection.
        /// </summary>
        private static void RefreshTabVisibility(PropertyGrid grid)
        {
            try
            {
                MethodInfo enable = typeof(PropertyGrid).GetMethod("EnableTabs",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (enable != null)
                    enable.Invoke(grid, null);
            }
            catch (Exception)
            {
                // Visibility is cosmetic; the tab is still in the collection.
            }
        }

        /// <summary>Minimal site that forwards service requests to the design surface.</summary>
        private sealed class GridSite : ISite
        {
            private readonly IServiceProvider _provider;
            private readonly IComponent _component;

            public GridSite(IServiceProvider provider, IComponent component)
            {
                _provider = provider;
                _component = component;
            }

            public IComponent Component
            {
                get { return _component; }
            }

            public IContainer Container
            {
                get { return null; }
            }

            public bool DesignMode
            {
                get { return true; }
            }

            public string Name { get; set; }

            public object GetService(Type serviceType)
            {
                return _provider == null ? null : _provider.GetService(serviceType);
            }
        }
    }
}
