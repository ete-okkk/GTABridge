using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Drawing.Design;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// The toolbox of the designer: the WinForms controls plus the controls found in the
    /// plugin's own assemblies (for a GTABridge mod, <c>UiKit.dll</c>).
    /// </summary>
    /// <remarks>
    /// It is a real <see cref="IToolboxService"/>, so the design surface can create a control
    /// from a selected item; the window only has to show the categories and call
    /// <see cref="DesignHost.AddFromToolbox"/>. Because the host is 32-bit, nothing has to be
    /// hidden: the x86 plugin assemblies load and their controls appear like any other.
    /// </remarks>
    public sealed class DesignerToolbox : IToolboxService
    {
        /// <summary>Category of the standard Windows Forms controls.</summary>
        public const string WinFormsCategory = "Windows Forms";

        private static readonly Type[] WinFormsControls =
        {
            typeof(Button), typeof(CheckBox), typeof(CheckedListBox), typeof(ComboBox),
            typeof(DateTimePicker), typeof(FlowLayoutPanel), typeof(GroupBox), typeof(Label),
            typeof(LinkLabel), typeof(ListBox), typeof(ListView), typeof(MonthCalendar),
            typeof(NumericUpDown), typeof(Panel), typeof(PictureBox), typeof(ProgressBar),
            typeof(RadioButton), typeof(RichTextBox), typeof(SplitContainer), typeof(TabControl),
            typeof(TableLayoutPanel), typeof(TextBox), typeof(TrackBar), typeof(TreeView)
        };

        private readonly List<string> _categories = new List<string>();
        private readonly Dictionary<string, List<ToolboxItem>> _items =
            new Dictionary<string, List<ToolboxItem>>(StringComparer.OrdinalIgnoreCase);
        private ToolboxItem _selected;

        /// <summary>Creates the toolbox with the standard Windows Forms controls.</summary>
        public DesignerToolbox()
        {
            AddCategory(WinFormsCategory);
            foreach (Type type in WinFormsControls)
                Add(WinFormsCategory, type);
        }

        /// <summary>Category names, in the order they were added.</summary>
        public IReadOnlyList<string> Categories
        {
            get { return _categories; }
        }

        /// <summary>Items of a category (empty when it does not exist).</summary>
        public IReadOnlyList<ToolboxItem> GetItems(string category)
        {
            List<ToolboxItem> items;
            return _items.TryGetValue(category ?? string.Empty, out items)
                ? items
                : (IReadOnlyList<ToolboxItem>)Array.Empty<ToolboxItem>();
        }

        /// <summary>Total number of controls in the toolbox.</summary>
        public int Count
        {
            get { return _items.Values.Sum(list => list.Count); }
        }

        /// <summary>Adds a category if it is not there yet.</summary>
        public void AddCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
                throw new ArgumentException("A category name is required.", nameof(category));

            if (!_categories.Contains(category, StringComparer.OrdinalIgnoreCase))
            {
                _categories.Add(category);
                _items[category] = new List<ToolboxItem>();
            }
        }

        /// <summary>Adds <paramref name="type"/> as a toolbox item.</summary>
        public ToolboxItem Add(string category, Type type)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));

            AddCategory(category);
            ToolboxItem item = new ToolboxItem(type);
            _items[category].Add(item);
            return item;
        }

        /// <summary>
        /// Loads an assembly and adds every public, concrete control with a parameterless
        /// constructor under a category named after the assembly (for example <c>UiKit</c>).
        /// </summary>
        /// <returns>How many controls were added.</returns>
        /// <exception cref="DesignerException">The file is missing or is not a 32-bit assembly.</exception>
        public int AddAssembly(string assemblyPath)
        {
            if (string.IsNullOrWhiteSpace(assemblyPath))
                throw new ArgumentException("An assembly path is required.", nameof(assemblyPath));
            if (!File.Exists(assemblyPath))
                throw new DesignerException("Toolbox assembly not found: " + assemblyPath);

            Assembly assembly;
            try
            {
                assembly = Assembly.LoadFrom(assemblyPath);
            }
            catch (BadImageFormatException ex)
            {
                throw new DesignerException(
                    "'" + assemblyPath + "' is not a 32-bit managed assembly: the designer is x86, " +
                    "the same as the game.", ex);
            }

            string category = Path.GetFileNameWithoutExtension(assemblyPath);

            Type[] controls = GetLoadableTypes(assembly).Where(IsToolboxControl).ToArray();
            if (controls.Length == 0)
                return 0;

            AddCategory(category);
            foreach (Type type in controls)
                Add(category, type);

            return controls.Length;
        }

        /// <summary>Finds an item by its display name, optionally inside a category.</summary>
        public ToolboxItem Find(string displayName, string category = null)
        {
            IEnumerable<ToolboxItem> source = category == null
                ? _items.Values.SelectMany(list => list)
                : GetItems(category);

            return source.FirstOrDefault(item => string.Equals(item.DisplayName, displayName, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsToolboxControl(Type type)
        {
            // A Form is a Control, but it is not something you drop on another form.
            return typeof(Control).IsAssignableFrom(type)
                   && !typeof(Form).IsAssignableFrom(type)
                   && type.IsPublic
                   && !type.IsAbstract
                   && !type.IsGenericTypeDefinition
                   && type.GetConstructor(Type.EmptyTypes) != null;
        }

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(type => type != null);
            }
        }

        // ---- IToolboxService -------------------------------------------------------------

        CategoryNameCollection IToolboxService.CategoryNames
        {
            get { return new CategoryNameCollection(_categories.ToArray()); }
        }

        string IToolboxService.SelectedCategory
        {
            get { return _categories.Count > 0 ? _categories[0] : string.Empty; }
            set
            {
                // The window drives the category; the surface only needs a stable answer.
            }
        }

        ToolboxItemCollection IToolboxService.GetToolboxItems(string category, IDesignerHost host)
        {
            return ((IToolboxService)this).GetToolboxItems(category);
        }

        ToolboxItemCollection IToolboxService.GetToolboxItems(string category)
        {
            return new ToolboxItemCollection(GetItems(category).ToArray());
        }

        ToolboxItemCollection IToolboxService.GetToolboxItems(IDesignerHost host)
        {
            return ((IToolboxService)this).GetToolboxItems();
        }

        ToolboxItemCollection IToolboxService.GetToolboxItems()
        {
            return new ToolboxItemCollection(_items.Values.SelectMany(list => list).ToArray());
        }

        void IToolboxService.AddToolboxItem(ToolboxItem toolboxItem, string category)
        {
            if (toolboxItem == null)
                throw new ArgumentNullException(nameof(toolboxItem));

            AddCategory(category);
            _items[category].Add(toolboxItem);
        }

        void IToolboxService.AddToolboxItem(ToolboxItem toolboxItem)
        {
            ((IToolboxService)this).AddToolboxItem(toolboxItem, WinFormsCategory);
        }

        void IToolboxService.AddLinkedToolboxItem(ToolboxItem toolboxItem, IDesignerHost host)
        {
            ((IToolboxService)this).AddToolboxItem(toolboxItem);
        }

        void IToolboxService.AddLinkedToolboxItem(ToolboxItem toolboxItem, string category, IDesignerHost host)
        {
            ((IToolboxService)this).AddToolboxItem(toolboxItem, category);
        }

        void IToolboxService.AddCreator(ToolboxItemCreatorCallback creator, string format)
        {
            // Linked items are not supported: every item is a real ToolboxItem.
        }

        void IToolboxService.AddCreator(ToolboxItemCreatorCallback creator, string format, IDesignerHost host)
        {
        }

        void IToolboxService.RemoveCreator(string format)
        {
        }

        void IToolboxService.RemoveCreator(string format, IDesignerHost host)
        {
        }

        ToolboxItem IToolboxService.GetSelectedToolboxItem()
        {
            return _selected;
        }

        ToolboxItem IToolboxService.GetSelectedToolboxItem(IDesignerHost host)
        {
            return _selected;
        }

        bool IToolboxService.IsToolboxItem(object serializedObject, IDesignerHost host)
        {
            return serializedObject is ToolboxItem;
        }

        bool IToolboxService.IsToolboxItem(object serializedObject)
        {
            return serializedObject is ToolboxItem;
        }

        bool IToolboxService.IsSupported(object serializedObject, IDesignerHost host)
        {
            return serializedObject is ToolboxItem;
        }

        bool IToolboxService.IsSupported(object serializedObject, ICollection filterAttributes)
        {
            return serializedObject is ToolboxItem;
        }

        void IToolboxService.RemoveToolboxItem(ToolboxItem toolboxItem, string category)
        {
            List<ToolboxItem> items;
            if (toolboxItem != null && _items.TryGetValue(category ?? string.Empty, out items))
                items.Remove(toolboxItem);
        }

        void IToolboxService.RemoveToolboxItem(ToolboxItem toolboxItem)
        {
            foreach (List<ToolboxItem> items in _items.Values)
                items.Remove(toolboxItem);
        }

        void IToolboxService.SelectedToolboxItemUsed()
        {
            _selected = null;
        }

        void IToolboxService.SetSelectedToolboxItem(ToolboxItem toolboxItem)
        {
            _selected = toolboxItem;
        }

        bool IToolboxService.SetCursor()
        {
            return _selected != null;
        }

        void IToolboxService.Refresh()
        {
        }

        object IToolboxService.SerializeToolboxItem(ToolboxItem toolboxItem)
        {
            return toolboxItem;
        }

        ToolboxItem IToolboxService.DeserializeToolboxItem(object serializedObject)
        {
            return serializedObject as ToolboxItem;
        }

        ToolboxItem IToolboxService.DeserializeToolboxItem(object serializedObject, IDesignerHost host)
        {
            return serializedObject as ToolboxItem;
        }
    }
}
