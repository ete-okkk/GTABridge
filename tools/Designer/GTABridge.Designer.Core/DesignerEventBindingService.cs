using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Event binding for the designer: makes the <c>Events</c> tab of the property grid
    /// available and answers which handler (if any) is already attached to an event.
    /// </summary>
    /// <remarks>
    /// The design surface does not provide <see cref="IEventBindingService"/> on its own, so the
    /// property grid hides its events tab. This implementation is registered in the surface
    /// container (see <see cref="DesignHost"/>); the tab then lists every public event of the
    /// selected control and shows the handler name that the compiled form already wired in
    /// <c>InitializeComponent</c>.
    /// <para>
    /// Reading the attached handler is done by reflection because the form is loaded as a
    /// compiled type, not from source: direct event fields (the C# default) and the WinForms
    /// <see cref="EventHandlerList"/> keys are both covered. Writing a handler name writes the
    /// method and the <c>+=</c> line when a source is attached (see
    /// <see cref="DesignerEventWiring"/>); without a source the change stays pending until
    /// <see cref="FlushPending"/> runs.
    /// </para>
    /// </remarks>
    public sealed class DesignerEventBindingService : IEventBindingService
    {
        private readonly IServiceProvider _provider;
        private readonly Dictionary<IComponent, Dictionary<string, string>> _names =
            new Dictionary<IComponent, Dictionary<string, string>>();
        private readonly Dictionary<string, DesignerEventBinding> _pending =
            new Dictionary<string, DesignerEventBinding>(StringComparer.Ordinal);
        private DesignerEventWiring _wiring;

        /// <summary>Creates the service on top of <paramref name="provider"/> (the design surface).</summary>
        public DesignerEventBindingService(IServiceProvider provider)
        {
            if (provider == null)
                throw new ArgumentNullException(nameof(provider));

            _provider = provider;
        }

        /// <summary>Raised when an event is bound or unbound through the property grid.</summary>
        public event EventHandler Changed;

        /// <summary>Raised after a binding was written to the source files.</summary>
        public event EventHandler<DesignerEventBindingEventArgs> Applied;

        /// <summary>The source files the bindings are written to, or <c>null</c> before attaching.</summary>
        public DesignerEventWiring Wiring
        {
            get { return _wiring; }
        }

        /// <summary>Why the last immediate write failed, or <c>null</c> when it worked.</summary>
        public Exception LastError { get; private set; }

        /// <summary>
        /// Attaches the <c>*.Designer.cs</c> and its code-behind. From then on a new handler is
        /// written as soon as it is picked, like Visual Studio does; without a source the change
        /// stays in memory and is marked as modified.
        /// </summary>
        /// <exception cref="DesignerException">The designer file is missing or has no class.</exception>
        public void AttachSource(string designerPath)
        {
            _wiring = new DesignerEventWiring(designerPath);
        }

        /// <summary>
        /// Writes the bindings that could not be written when they were picked (no source attached,
        /// or a control that had not been saved yet).
        /// </summary>
        /// <exception cref="DesignerException">A pending binding still cannot be written.</exception>
        public void FlushPending()
        {
            if (_pending.Count == 0)
                return;

            if (_wiring == null)
                throw new DesignerException(
                    "There are event handlers to write, but no .Designer.cs is attached.");

            foreach (DesignerEventBinding binding in _pending.Values.ToList())
            {
                try
                {
                    _wiring.Apply(binding);
                }
                catch (Exception ex)
                {
                    LastError = ex;
                    throw;
                }

                _pending.Remove(binding.Key);
            }

            LastError = null;
        }

        /// <summary>
        /// Returns the handler name attached to <paramref name="e"/> on <paramref name="component"/>,
        /// or <c>null</c>/an empty string when the event is not wired.
        /// </summary>
        public string GetHandlerName(IComponent component, EventDescriptor e)
        {
            if (component == null || e == null)
                return null;

            string recorded;
            Dictionary<string, string> perComponent;
            if (_names.TryGetValue(component, out perComponent) && perComponent.TryGetValue(e.Name, out recorded))
                return recorded; // may be empty: the user unbound the event

            return FindCompiledHandler(component, e);
        }

        /// <summary>
        /// Records <paramref name="handlerName"/> for <paramref name="e"/> (an empty name unbinds it).
        /// When a source is attached the files are written at once; otherwise the change stays
        /// pending and marks the document as modified until <see cref="FlushPending"/> runs.
        /// </summary>
        public void SetHandlerName(IComponent component, EventDescriptor e, string handlerName)
        {
            if (component == null || e == null)
                return;

            string oldName = GetHandlerName(component, e);
            if (string.Equals(oldName, handlerName, StringComparison.Ordinal))
                return;

            Dictionary<string, string> perComponent;
            if (!_names.TryGetValue(component, out perComponent))
            {
                perComponent = new Dictionary<string, string>(StringComparer.Ordinal);
                _names.Add(component, perComponent);
            }

            // An explicit empty string is different from "no override": it means the user cleared
            // the event, so GetHandlerName must not fall back to the compiled handler again.
            perComponent[e.Name] = handlerName ?? string.Empty;

            DesignerEventBinding binding = CreateBinding(component, e, handlerName ?? string.Empty);
            if (TryApply(binding))
            {
                _pending.Remove(binding.Key);
                LastError = null;

                EventHandler<DesignerEventBindingEventArgs> applied = Applied;
                if (applied != null)
                    applied(this, new DesignerEventBindingEventArgs(binding));

                // The files are already on disk: this is not an unsaved change.
                return;
            }

            _pending[binding.Key] = binding;
            NotifyChanged(component, e, oldName, handlerName ?? string.Empty);
        }

        /// <summary>
        /// Every handler currently wired in the form, in container order. Useful to report what
        /// the save path will write and to test the discovery of compiled handlers.
        /// </summary>
        public IReadOnlyList<DesignerEventBinding> GetBindings()
        {
            List<DesignerEventBinding> bindings = new List<DesignerEventBinding>();
            IDesignerHost host = GetService<IDesignerHost>();
            if (host == null || host.Container == null)
                return bindings;

            foreach (IComponent component in host.Container.Components)
            {
                if (component == null)
                    continue;

                bool isRoot = ReferenceEquals(host.RootComponent, component);
                string name = isRoot && _wiring != null ? _wiring.ClassName : ComponentName(component);
                foreach (EventDescriptor e in TypeDescriptor.GetEvents(component))
                {
                    string handler = GetHandlerName(component, e);
                    if (!string.IsNullOrEmpty(handler))
                        bindings.Add(new DesignerEventBinding(name, e.Name, handler, e.EventType, isRoot));
                }
            }

            return bindings;
        }

        // ---- IEventBindingService -------------------------------------------------------

        /// <summary>Suggests <c>control_Event</c> and appends a number when it is already taken.</summary>
        public string CreateUniqueMethodName(IComponent component, EventDescriptor e)
        {
            string owner = component == null ? "control" : ComponentName(component);
            string baseName = ToIdentifier(owner) + "_" + ToIdentifier(e == null ? "Event" : e.Name);
            string name = baseName;
            int suffix = 1;
            while (IsTaken(name))
                name = baseName + "_" + suffix++;

            return name;
        }

        /// <summary>Methods of the root form whose signature matches the event handler.</summary>
        public ICollection GetCompatibleMethods(EventDescriptor e)
        {
            List<string> names = new List<string>();
            IDesignerHost host = GetService<IDesignerHost>();
            object root = host == null ? null : host.RootComponent;
            if (root == null || e == null || e.EventType == null)
                return names;

            MethodInfo invoke = e.EventType.GetMethod("Invoke");
            if (invoke == null)
                return names;

            ParameterInfo[] expected = invoke.GetParameters();
            foreach (MethodInfo method in root.GetType().GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (method.IsSpecialName || method.IsAbstract || method.ReturnType != invoke.ReturnType)
                    continue;
                if (string.Equals(method.Name, "Finalize", StringComparison.Ordinal))
                    continue;

                ParameterInfo[] actual = method.GetParameters();
                if (actual.Length != expected.Length)
                    continue;

                bool matches = true;
                for (int i = 0; i < actual.Length; i++)
                {
                    if (!actual[i].ParameterType.IsAssignableFrom(expected[i].ParameterType))
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                    names.Add(method.Name);
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>Returns the wrapped event of a property created by this service.</summary>
        public EventDescriptor GetEvent(PropertyDescriptor property)
        {
            EventPropertyDescriptor descriptor = property as EventPropertyDescriptor;
            return descriptor == null ? null : descriptor.Event;
        }

        /// <summary>Wraps every event as a property the grid can show.</summary>
        public PropertyDescriptorCollection GetEventProperties(EventDescriptorCollection events)
        {
            if (events == null || events.Count == 0)
                return new PropertyDescriptorCollection(null);

            PropertyDescriptor[] properties = new PropertyDescriptor[events.Count];
            for (int i = 0; i < events.Count; i++)
                properties[i] = new EventPropertyDescriptor(events[i], this);

            return new PropertyDescriptorCollection(properties, true);
        }

        /// <summary>Wraps one event as a property the grid can show.</summary>
        public PropertyDescriptor GetEventProperty(EventDescriptor e)
        {
            return e == null ? null : new EventPropertyDescriptor(e, this);
        }

        /// <summary>Opens the code-behind of the form at the top.</summary>
        public bool ShowCode()
        {
            return _wiring != null && _wiring.OpenFile(0);
        }

        /// <summary>Opens the code-behind of the form at <paramref name="lineNumber"/> (1-based).</summary>
        public bool ShowCode(int lineNumber)
        {
            return _wiring != null && _wiring.OpenFile(lineNumber);
        }

        /// <summary>
        /// Opens the code-behind at the handler of <paramref name="e"/>. When the event is not
        /// wired yet, nothing is opened; the grid first creates a name with
        /// <see cref="CreateUniqueMethodName"/>.
        /// </summary>
        public bool ShowCode(IComponent component, EventDescriptor e)
        {
            if (component == null || e == null || _wiring == null)
                return false;

            string handler = GetHandlerName(component, e);
            if (string.IsNullOrEmpty(handler))
                return false;

            try
            {
                DesignerEventBinding binding = CreateBinding(component, e, handler);
                _wiring.EnsureHandler(binding);
                return _wiring.OpenHandler(handler);
            }
            catch (Exception ex)
            {
                LastError = ex;
                return false;
            }
        }

        // ---- Handler discovery ----------------------------------------------------------

        private static string FindCompiledHandler(IComponent component, EventDescriptor e)
        {
            string direct = FindDirectEventField(component, e);
            if (direct != null)
                return direct;

            return FindEventHandlerList(component, e);
        }

        /// <summary>
        /// C# turns <c>public event EventHandler Foo;</c> into a private field named <c>Foo</c>.
        /// UiKit declares its events that way.
        /// </summary>
        private static string FindDirectEventField(IComponent component, EventDescriptor e)
        {
            for (Type type = component.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(e.Name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null || !typeof(Delegate).IsAssignableFrom(field.FieldType))
                    continue;

                Delegate handler = field.GetValue(component) as Delegate;
                if (handler != null)
                    return handler.Method.Name;
            }

            return null;
        }

        /// <summary>
        /// WinForms stores most events in a <see cref="EventHandlerList"/> under a static key field.
        /// The key names are not uniform (<c>EventClick</c>, <c>EVENT_SELECTEDINDEXCHANGED</c>), so
        /// they are compared after removing separators and the <c>Event</c> prefix.
        /// </summary>
        private static string FindEventHandlerList(IComponent component, EventDescriptor e)
        {
            PropertyInfo property = typeof(Component).GetProperty("Events",
                BindingFlags.Instance | BindingFlags.NonPublic);
            EventHandlerList list = property == null
                ? null
                : property.GetValue(component, null) as EventHandlerList;
            if (list == null)
                return null;

            string eventKey = Normalize(e.Name);
            string withoutChanged = eventKey.EndsWith("changed", StringComparison.Ordinal)
                ? eventKey.Substring(0, eventKey.Length - "changed".Length)
                : null;

            for (Type type = component.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType != typeof(object))
                        continue;

                    string fieldKey = Normalize(field.Name);
                    if (fieldKey.StartsWith("event", StringComparison.Ordinal))
                        fieldKey = fieldKey.Substring("event".Length);
                    if (fieldKey.Length == 0)
                        continue;

                    bool matches = fieldKey == eventKey ||
                                   (withoutChanged != null && fieldKey == withoutChanged);
                    if (!matches)
                        continue;

                    Delegate handler = list[field.GetValue(null)] as Delegate;
                    if (handler != null)
                        return handler.Method.Name;
                }
            }

            return null;
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (char.IsLetterOrDigit(c))
                    builder.Append(char.ToLowerInvariant(c));
            }

            return builder.ToString();
        }

        private static string ToIdentifier(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "handler";

            System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length);
            foreach (char c in value)
                builder.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');

            if (builder.Length == 0)
                return "handler";
            if (char.IsDigit(builder[0]))
                builder.Insert(0, '_');

            return builder.ToString();
        }

        private bool IsTaken(string name)
        {
            IDesignerHost host = GetService<IDesignerHost>();
            object root = host == null ? null : host.RootComponent;
            if (root != null &&
                root.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null)
            {
                return true;
            }

            foreach (Dictionary<string, string> perComponent in _names.Values)
            {
                foreach (string recorded in perComponent.Values)
                {
                    if (string.Equals(recorded, name, StringComparison.Ordinal))
                        return true;
                }
            }

            return false;
        }

        private DesignerEventBinding CreateBinding(IComponent component, EventDescriptor e, string handlerName)
        {
            IDesignerHost host = GetService<IDesignerHost>();
            bool isRoot = host != null && ReferenceEquals(host.RootComponent, component);

            // A form event is 'this.Load', not 'this.form.Load': the class name is what the
            // designer file uses as the block header for the root.
            string name = isRoot && _wiring != null ? _wiring.ClassName : ComponentName(component);
            return new DesignerEventBinding(name, e.Name, handlerName, e.EventType, isRoot);
        }

        private static string ComponentName(IComponent component)
        {
            Control control = component as Control;
            if (control != null && !string.IsNullOrEmpty(control.Name))
                return control.Name;
            if (component.Site != null && !string.IsNullOrEmpty(component.Site.Name))
                return component.Site.Name;

            return component.GetType().Name;
        }

        private bool TryApply(DesignerEventBinding binding)
        {
            if (_wiring == null)
                return false;

            try
            {
                _wiring.Apply(binding);
                return true;
            }
            catch (Exception ex)
            {
                // A missing code-behind or a control that is not in the file yet: keep the change
                // pending so Save can retry it and report the reason.
                LastError = ex;
                return false;
            }
        }

        private void NotifyChanged(IComponent component, EventDescriptor e, string oldValue, string newValue)
        {
            IComponentChangeService changes = GetService<IComponentChangeService>();
            if (changes != null)
            {
                try
                {
                    changes.OnComponentChanging(component, e);
                    changes.OnComponentChanged(component, e, oldValue, newValue);
                }
                catch (Exception)
                {
                    // The change service refuses a transaction in some states; the name is
                    // already recorded and the Changed event below still marks the document.
                }
            }

            EventHandler handler = Changed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private T GetService<T>() where T : class
        {
            return _provider.GetService(typeof(T)) as T;
        }
    }
}
