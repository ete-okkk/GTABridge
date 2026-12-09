using System;
using System.ComponentModel;
using System.ComponentModel.Design;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// A public event of a control exposed as a property so the events tab of the property grid
    /// can list it and show its handler name.
    /// </summary>
    /// <remarks>
    /// The value is the name of the handler attached to the event. <see cref="DesignerEventBindingService"/>
    /// reads it from the compiled form and records changes in memory; writing the method and the
    /// <c>+=</c> line into the source is D1.5.
    /// </remarks>
    public sealed class EventPropertyDescriptor : PropertyDescriptor
    {
        private readonly EventDescriptor _event;
        private readonly DesignerEventBindingService _service;

        /// <summary>Creates the descriptor for <paramref name="e"/>.</summary>
        public EventPropertyDescriptor(EventDescriptor e, DesignerEventBindingService service)
            : base(e == null ? throw new ArgumentNullException(nameof(e)) : e.Name, CopyAttributes(e))
        {
            _event = e;
            _service = service;
        }

        /// <summary>The event this property represents.</summary>
        public EventDescriptor Event
        {
            get { return _event; }
        }

        /// <inheritdoc />
        public override Type ComponentType
        {
            get { return _event.ComponentType; }
        }

        /// <inheritdoc />
        public override Type PropertyType
        {
            get { return _event.EventType; }
        }

        /// <inheritdoc />
        public override bool IsReadOnly
        {
            get { return _service == null; }
        }

        /// <inheritdoc />
        public override object GetValue(object component)
        {
            if (_service == null)
                return null;

            return _service.GetHandlerName(component as IComponent, _event);
        }

        /// <inheritdoc />
        public override void SetValue(object component, object value)
        {
            if (_service == null)
                return;

            _service.SetHandlerName(component as IComponent, _event, value as string);
        }

        /// <inheritdoc />
        public override bool CanResetValue(object component)
        {
            return !string.IsNullOrEmpty(GetValue(component) as string);
        }

        /// <inheritdoc />
        public override void ResetValue(object component)
        {
            SetValue(component, null);
        }

        /// <inheritdoc />
        public override bool ShouldSerializeValue(object component)
        {
            return false;
        }

        private static Attribute[] CopyAttributes(EventDescriptor e)
        {
            if (e == null || e.Attributes == null || e.Attributes.Count == 0)
                return new Attribute[0];

            Attribute[] attributes = new Attribute[e.Attributes.Count];
            e.Attributes.CopyTo(attributes, 0);
            return attributes;
        }
    }
}
