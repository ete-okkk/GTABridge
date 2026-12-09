using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Reflection;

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
    /// <see cref="EventHandlerList"/> keys are both covered. Writing a handler name only records
    /// it for now; creating the method and the <c>+=</c> line is milestone D1.5.
    /// </para>
    /// </remarks>
    public sealed class DesignerEventBindingService : IEventBindingService
    {
        private readonly IServiceProvider _provider;
        private readonly Dictionary<IComponent, Dictionary<string, string>> _names =
            new Dictionary<IComponent, Dictionary<string, string>>();

        /// <summary>Creates the service on top of <paramref name="provider"/> (the design surface).</summary>
        public DesignerEventBindingService(IServiceProvider provider)
        {
            if (provider == null)
                throw new ArgumentNullException(nameof(provider));

            _provider = provider;
        }

        /// <summary>Raised when an event is bound or unbound through the property grid.</summary>
        public event EventHandler Changed;

        /// <summary>
        /// Returns the handler name attached to <paramref name="e"/> on <paramref name="component"/>,
        /// or <c>null</c> when the event is not wired.
        /// </summary>
        public string GetHandlerName(IComponent component, EventDescriptor e)
        {
            if (component == null || e == null)
                return null;

            string recorded;
            Dictionary<string, string> perComponent;
            if (_names.TryGetValue(component, out perComponent) && perComponent.TryGetValue(e.Name, out recorded))
                return recorded;

            return FindCompiledHandler(component, e);
        }

        /// <summary>
        /// Records <paramref name="handlerName"/> for <paramref name="e"/> (an empty name unbinds it)
        /// and notifies the change service so the document is marked as modified.
        /// </summary>
        public void SetHandlerName(IComponent component, EventDescriptor e, string handlerName)
        {
            if (component == null || e == null)
                return;

            string oldName = GetHandlerName(component, e);
            if (string.Equals(oldName, handlerName, StringComparison.Ordinal))
                return;

            if (string.IsNullOrEmpty(handlerName))
            {
                Dictionary<string, string> perComponent;
                if (_names.TryGetValue(component, out perComponent))
                {
                    perComponent.Remove(e.Name);
                    if (perComponent.Count == 0)
                        _names.Remove(component);
                }
            }
            else
            {
                Dictionary<string, string> perComponent;
                if (!_names.TryGetValue(component, out perComponent))
                {
                    perComponent = new Dictionary<string, string>(StringComparer.Ordinal);
                    _names.Add(component, perComponent);
                }

                perComponent[e.Name] = handlerName;
            }

            NotifyChanged(component, e, oldName, handlerName);
        }

        // ---- IEventBindingService -------------------------------------------------------

        /// <summary>Suggests <c>control_Event</c> and appends a number when it is already taken.</summary>
        public string CreateUniqueMethodName(IComponent component, EventDescriptor e)
        {
            string owner = "control";
            if (component != null)
            {
                owner = component.Site != null && !string.IsNullOrEmpty(component.Site.Name)
                    ? component.Site.Name
                    : component.GetType().Name;
            }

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

        /// <summary>Opening the source file is D1.5; until then the grid stays in place.</summary>
        public bool ShowCode()
        {
            return false;
        }

        /// <summary>Opening the source file is D1.5; until then the grid stays in place.</summary>
        public bool ShowCode(int lineNumber)
        {
            return false;
        }

        /// <summary>Opening the source file is D1.5; until then the grid stays in place.</summary>
        public bool ShowCode(IComponent component, EventDescriptor e)
        {
            return false;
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
