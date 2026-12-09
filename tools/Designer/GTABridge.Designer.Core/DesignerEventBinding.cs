using System;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// One event handler wiring: <c>component.Event += new Delegate(this.Handler)</c>.
    /// </summary>
    /// <remarks>
    /// The designer reads the handler that the compiled form already attached (a direct event
    /// field or a WinForms <c>EventHandlerList</c> key). When the modder picks another name, the
    /// service records it here and <see cref="DesignerEventWiring"/> writes the <c>+=</c> line to
    /// the <c>*.Designer.cs</c> and the method to the code-behind <c>*.cs</c>.
    /// <para>
    /// An empty <see cref="HandlerName"/> means "unbind": the line is removed from the designer
    /// file and the method is left in the code file, as Visual Studio does.
    /// </para>
    /// </remarks>
    public sealed class DesignerEventBinding
    {
        /// <summary>Creates a binding for one event of one component.</summary>
        /// <param name="componentName">Field name of the control, or the class name for the form.</param>
        /// <param name="eventName">Name of the event (<c>Click</c>, <c>Load</c>, …).</param>
        /// <param name="handlerName">Handler method, or an empty string to unbind the event.</param>
        /// <param name="eventType">Delegate type of the event (for the signature and the <c>new</c>).</param>
        /// <param name="isRoot">Whether the event belongs to the form itself.</param>
        public DesignerEventBinding(string componentName, string eventName, string handlerName, Type eventType,
            bool isRoot = false)
        {
            ComponentName = componentName ?? string.Empty;
            EventName = eventName ?? string.Empty;
            HandlerName = handlerName ?? string.Empty;
            EventType = eventType;
            IsRoot = isRoot;
        }

        /// <summary>Field name of the control, or the class name for the form.</summary>
        public string ComponentName { get; }

        /// <summary>Name of the event.</summary>
        public string EventName { get; }

        /// <summary>Handler method; empty means the event is not wired.</summary>
        public string HandlerName { get; }

        /// <summary>Delegate type of the event, or <c>null</c> when it is not known.</summary>
        public Type EventType { get; }

        /// <summary>Whether the event belongs to the form itself (<c>this.Load</c>, …).</summary>
        public bool IsRoot { get; }

        /// <summary>Identity used to keep one pending edit per component and event.</summary>
        public string Key
        {
            get { return (IsRoot ? string.Empty : ComponentName) + "." + EventName; }
        }

        /// <summary>Readable form, for logs and the status bar.</summary>
        public override string ToString()
        {
            string target = IsRoot ? EventName : ComponentName + "." + EventName;
            return string.IsNullOrEmpty(HandlerName) ? target + " (unwired)" : target + " -> " + HandlerName;
        }
    }

    /// <summary>Carries the binding that was just written to the source files.</summary>
    public sealed class DesignerEventBindingEventArgs : EventArgs
    {
        /// <summary>Creates the event data for <paramref name="binding"/>.</summary>
        public DesignerEventBindingEventArgs(DesignerEventBinding binding)
        {
            Binding = binding;
        }

        /// <summary>The binding that was written.</summary>
        public DesignerEventBinding Binding { get; }
    }
}
