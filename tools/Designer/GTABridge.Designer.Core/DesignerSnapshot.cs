using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// A point-in-time copy of a form and its controls, used to compute what the user changed
    /// before writing the <c>*.Designer.cs</c>.
    /// </summary>
    /// <remarks>
    /// The designer loads the compiled form, so the design surface cannot serialize the controls
    /// that the constructor already created (the framework marks them as inherited and read-only).
    /// The save path therefore compares the live state at load with the live state at save and
    /// writes only the differences. A save without edits produces exactly the same file.
    /// </remarks>
    public sealed class DesignerSnapshot
    {
        private readonly List<DesignerComponent> _components;

        /// <summary>Creates a snapshot from already captured components.</summary>
        public DesignerSnapshot(string rootName, string rootTypeName, IEnumerable<DesignerComponent> components)
        {
            if (components == null)
                throw new ArgumentNullException(nameof(components));

            RootName = rootName ?? string.Empty;
            RootTypeName = rootTypeName ?? string.Empty;
            _components = new List<DesignerComponent>(components);
        }

        /// <summary>Name of the root form (the <c>Name</c> property).</summary>
        public string RootName { get; }

        /// <summary>Full name of the root type.</summary>
        public string RootTypeName { get; }

        /// <summary>Root first, then its controls in depth-first order.</summary>
        public IReadOnlyList<DesignerComponent> Components
        {
            get { return _components; }
        }

        /// <summary>The root form, or <c>null</c> when the snapshot is empty.</summary>
        public DesignerComponent Root
        {
            get { return _components.Count == 0 ? null : _components[0]; }
        }

        /// <summary>Captures <paramref name="root"/> and every control below it.</summary>
        public static DesignerSnapshot Capture(Control root)
        {
            if (root == null)
                throw new ArgumentNullException(nameof(root));

            List<DesignerComponent> components = new List<DesignerComponent>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            string rootName = Capture(root, null, null, 0, keys, components);
            return new DesignerSnapshot(rootName, root.GetType().FullName, components);
        }

        private static string Capture(Control control, string parentName, string parentKey, int index,
            HashSet<string> keys, List<DesignerComponent> components)
        {
            // The design surface names a control through its site; Control.Name is hidden from the
            // property grid and may be empty for a control created from the toolbox without a name
            // creation service, so fall back to the site.
            string name = !string.IsNullOrEmpty(control.Name)
                ? control.Name
                : (control.Site != null && !string.IsNullOrEmpty(control.Site.Name)
                    ? control.Site.Name
                    : control.GetType().Name);

            // Name is what the file writes; Key identifies the control inside the designer even
            // when two controls share a name (or have none). The preview pairs by Key.
            string key = UniqueKey(name, control.GetType().Name, keys);

            Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);
            Dictionary<string, PropertyDescriptor> descriptors =
                new Dictionary<string, PropertyDescriptor>(StringComparer.Ordinal);

            bool isRoot = parentName == null;
            foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(control))
            {
                if (!DesignerPropertyFilter.IsCandidate(property, isRoot))
                    continue;

                object value;
                try
                {
                    value = property.GetValue(control);
                }
                catch (Exception)
                {
                    continue;
                }

                if (!DesignerValueWriter.CanWrite(value))
                    continue;

                values[property.Name] = value;
                descriptors[property.Name] = property;
            }

            // Control.Name is hidden from the property grid (the designer shows the site name),
            // but it is the name the file uses. Capture it explicitly.
            values["Name"] = name;
            descriptors["Name"] = null;

            // Visible returns the effective visibility: false as soon as a parent is hidden, and
            // the form is not shown while designing. The local flag is what the designer edits.
            // A control can hide the property (UiTabPage does: its tab control owns it), and then
            // it must not enter the snapshot at all, or walking the tabs would write it.
            PropertyDescriptor visible = TypeDescriptor.GetProperties(control)["Visible"];
            if (visible != null && visible.IsBrowsable)
            {
                values["Visible"] = ControlState.GetVisible(control);
                if (!descriptors.ContainsKey("Visible"))
                    descriptors["Visible"] = visible;
            }

            // ClientSize is [Browsable(false)] in Control, so the generic pass skips it, but for
            // the form itself it is the property the designer writes (Size and Location are left
            // out for the root): without this, resizing the form was never saved and it reopened
            // at the old size.
            if (isRoot)
            {
                PropertyDescriptor clientSize = TypeDescriptor.GetProperties(control)["ClientSize"];
                if (clientSize != null)
                {
                    values["ClientSize"] = clientSize.GetValue(control);
                    descriptors["ClientSize"] = clientSize;
                }
            }

            components.Add(new DesignerComponent(control, name, key, control.GetType().FullName,
                parentName, parentKey, index, isRoot, values, descriptors));

            for (int i = 0; i < control.Controls.Count; i++)
                Capture(control.Controls[i], name, key, i, keys, components);

            return name;
        }

        private static string UniqueKey(string name, string typeName, HashSet<string> keys)
        {
            string baseKey = string.IsNullOrEmpty(name) ? typeName : name;
            string key = baseKey;
            int suffix = 2;

            while (!keys.Add(key))
                key = baseKey + "#" + suffix++;

            return key;
        }
    }

    /// <summary>One control in a <see cref="DesignerSnapshot"/>.</summary>
    public sealed class DesignerComponent
    {
        /// <summary>Creates a component entry.</summary>
        public DesignerComponent(object component, string name, string key, string typeName,
            string parentName, string parentKey, int index, bool isRoot,
            IReadOnlyDictionary<string, object> values,
            IReadOnlyDictionary<string, PropertyDescriptor> descriptors)
        {
            Component = component;
            Name = name ?? string.Empty;
            Key = key ?? Name;
            TypeName = typeName ?? string.Empty;
            ParentName = parentName;
            ParentKey = parentKey;
            Index = index;
            IsRoot = isRoot;
            Values = values ?? new Dictionary<string, object>(StringComparer.Ordinal);
            Descriptors = descriptors ?? new Dictionary<string, PropertyDescriptor>(StringComparer.Ordinal);
        }

        /// <summary>The live control, used to pair the component between two snapshots.</summary>
        public object Component { get; }

        /// <summary>Value of the <c>Name</c> property (or the type name when it is empty).</summary>
        public string Name { get; }

        /// <summary>
        /// Unique key of the control inside the design surface. It is <see cref="Name"/> unless
        /// that name is empty or repeated; the preview pairs the design tree with the fresh
        /// instance by this key, so a form that creates two unnamed panels still previews them.
        /// </summary>
        public string Key { get; }

        /// <summary>Full name of the control type.</summary>
        public string TypeName { get; }

        /// <summary>Name of the parent control, or <c>null</c> for the root.</summary>
        public string ParentName { get; }

        /// <summary>Unique key of the parent control, or <c>null</c> for the root.</summary>
        public string ParentKey { get; }

        /// <summary>Position inside the parent's <c>Controls</c> collection.</summary>
        public int Index { get; }

        /// <summary>Whether this is the form itself.</summary>
        public bool IsRoot { get; }

        /// <summary>Serializable property values, keyed by property name.</summary>
        public IReadOnlyDictionary<string, object> Values { get; }

        /// <summary>Descriptors of the captured properties.</summary>
        public IReadOnlyDictionary<string, PropertyDescriptor> Descriptors { get; }

        /// <summary>The control, or <c>null</c> when the component is not a control.</summary>
        public Control Control
        {
            get { return Component as Control; }
        }

        /// <summary>
        /// Whether the control wants <paramref name="name"/> written, i.e. whether its own
        /// <c>ShouldSerializeXxx</c> says so.
        /// </summary>
        /// <remarks>
        /// Some properties are derived from another one: a UiKit control resolves
        /// <c>FillColor</c> from <c>SurfaceColor</c>, <c>TextColor</c> from <c>ForeColor</c> and
        /// the hover/press/disabled colors from the fill. The getters change when the base
        /// property changes, so the snapshot sees them as edited and used to write them; from
        /// then on the copy was explicit and later changes to the base property did nothing at
        /// runtime. The control's <c>ShouldSerializeXxx</c> is the authority on whether the value
        /// was really set.
        /// </remarks>
        public bool ShouldSerialize(string name)
        {
            PropertyDescriptor descriptor;
            if (Component == null || !Descriptors.TryGetValue(name, out descriptor) || descriptor == null)
                return true;

            try
            {
                return descriptor.ShouldSerializeValue(Component);
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    /// <summary>Reads the local visible flag of a control, which is what the designer edits.</summary>
    /// <remarks>
    /// <see cref="Control.Visible"/> is the effective visibility: it is <c>false</c> while the
    /// form is not shown, which is the normal state of a design surface. The local flag lives in
    /// the control's private state, so it is read through reflection; if the method is not there,
    /// the effective value is the best answer available.
    /// </remarks>
    internal static class ControlState
    {
        private const int StateVisible = 0x00000002;

        private static readonly MethodInfo GetState = typeof(Control).GetMethod(
            "GetState", BindingFlags.Instance | BindingFlags.NonPublic, null,
            new[] { typeof(int) }, null);

        public static bool GetVisible(Control control)
        {
            if (GetState == null)
                return control.Visible;

            try
            {
                return (bool)GetState.Invoke(control, new object[] { StateVisible });
            }
            catch (Exception)
            {
                return control.Visible;
            }
        }
    }

    /// <summary>Decides which properties of a control belong in the designer file.</summary>
    internal static class DesignerPropertyFilter
    {
        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.Ordinal)
        {
            // Structural or runtime-only state: writing it would duplicate what the tree already
            // says, or capture a handle that does not exist at design time.
            "Bounds", "ClientRectangle", "DisplayRectangle", "Handle", "IsHandleCreated",
            "Created", "Focused", "ContainsFocus", "IsDisposed", "Disposing", "Site",
            "Container", "Parent", "TopLevel", "WindowTarget", "Region", "Controls",
            "Children", "MdiChildren", "ActiveControl", "ActiveMdiChild", "Menu",
            "ContextMenu", "ContextMenuStrip", "Owner", "IsMdiContainer", "Capture",
            "AutoScrollPosition", "IsMirrored", "PreferredSize", "PreferredHeight",
            "PreferredWidth", "DeviceDpi", "ScaleChildren"
        };

        /// <summary>Whether the property should be considered for serialization.</summary>
        public static bool IsCandidate(PropertyDescriptor property, bool isRoot)
        {
            if (property == null)
                return false;
            if (!property.IsBrowsable)
                return false;

            DesignerSerializationVisibilityAttribute visibility =
                (DesignerSerializationVisibilityAttribute)property.Attributes[typeof(DesignerSerializationVisibilityAttribute)];
            if (visibility != null && visibility.Visibility == DesignerSerializationVisibility.Hidden)
                return false;

            // Design-only properties (Locked, DrawGrid, GridSize, CurrentGridSize, ...) are
            // provided by the designer, not by the control: writing them would not compile.
            DesignOnlyAttribute designOnly =
                (DesignOnlyAttribute)property.Attributes[typeof(DesignOnlyAttribute)];
            if (designOnly != null && designOnly.IsDesignOnly)
                return false;

            if (Ignored.Contains(property.Name))
                return false;

            // A form is positioned by StartPosition, not by Location/Size: the designer writes
            // ClientSize instead.
            if (isRoot && (string.Equals(property.Name, "Location", StringComparison.Ordinal) ||
                           string.Equals(property.Name, "Size", StringComparison.Ordinal)))
                return false;

            if (!isRoot && (string.Equals(property.Name, "AutoScaleDimensions", StringComparison.Ordinal) ||
                            string.Equals(property.Name, "AutoScaleMode", StringComparison.Ordinal)))
                return false;

            if (property.IsReadOnly)
            {
                // The design surface marks every property of a control that the constructor
                // created as read-only (it is an inherited component), even when the underlying
                // property has a setter. Ask the real type instead of trusting that flag.
                bool content = visibility != null &&
                               visibility.Visibility == DesignerSerializationVisibility.Content;
                if (!content && !HasPublicSetter(property))
                    return false;
            }

            // A property that points at another component is a reference, not a value: the
            // designer resolves those through the container, not by writing the object.
            if (typeof(IComponent).IsAssignableFrom(property.PropertyType))
                return false;

            return true;
        }

        private static bool HasPublicSetter(PropertyDescriptor property)
        {
            try
            {
                PropertyInfo info = property.ComponentType.GetProperty(property.Name,
                    BindingFlags.Public | BindingFlags.Instance);
                return info != null && info.GetSetMethod() != null;
            }
            catch (AmbiguousMatchException)
            {
                return true;
            }
        }
    }
}
