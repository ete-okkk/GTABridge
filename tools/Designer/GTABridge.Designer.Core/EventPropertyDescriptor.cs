using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Globalization;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// A public event of a control exposed as a property so the events tab of the property grid
    /// can list it and show its handler name.
    /// </summary>
    /// <remarks>
    /// The value is the name of the handler attached to the event. <see cref="DesignerEventBindingService"/>
    /// reads it from the compiled form and writes a new name to the <c>*.Designer.cs</c> and the
    /// code-behind. The converter lists the methods of the form whose signature matches the event,
    /// so the grid offers them in a drop-down and still accepts a new name.
    /// </remarks>
    public sealed class EventPropertyDescriptor : PropertyDescriptor
    {
        private readonly EventDescriptor _event;
        private readonly DesignerEventBindingService _service;
        private TypeConverter _converter;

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
        public override TypeConverter Converter
        {
            get
            {
                if (_converter == null)
                    _converter = new EventHandlerNameConverter(this, _service, _event);

                return _converter;
            }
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

    /// <summary>
    /// Converts the handler name of an event to and from a string and offers the methods of the
    /// form that match the event signature as standard values.
    /// </summary>
    /// <remarks>
    /// The grid uses this converter for the value cell: the drop-down lists the handlers already
    /// written in the code-behind and the modder can still type a new name. The event itself is
    /// never converted to a delegate, because the design surface works with names, not instances.
    /// </remarks>
    internal sealed class EventHandlerNameConverter : TypeConverter
    {
        private readonly EventPropertyDescriptor _descriptor;
        private readonly DesignerEventBindingService _service;
        private readonly EventDescriptor _event;

        public EventHandlerNameConverter(EventPropertyDescriptor descriptor,
            DesignerEventBindingService service, EventDescriptor e)
        {
            _descriptor = descriptor;
            _service = service;
            _event = e;
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string text = value as string;
            if (text != null)
                return text;

            return base.ConvertFrom(context, culture, value);
        }

        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            return destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture,
            object value, Type destinationType)
        {
            if (destinationType == typeof(string))
                return value as string ?? string.Empty;

            return base.ConvertTo(context, culture, value, destinationType);
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return _service != null && _event != null;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> names = new List<string>();
            if (_service != null && _event != null)
            {
                foreach (object method in _service.GetCompatibleMethods(_event))
                {
                    string name = method as string;
                    if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                        names.Add(name);
                }
            }

            // The current value may be a handler that was just created and is not compiled yet;
            // keep it in the list so the drop-down shows it instead of an empty cell.
            if (context != null && context.Instance != null && _descriptor != null)
            {
                string current = _descriptor.GetValue(context.Instance) as string;
                if (!string.IsNullOrEmpty(current) && !names.Contains(current))
                    names.Insert(0, current);
            }

            names.Sort(StringComparer.Ordinal);
            return new StandardValuesCollection(names);
        }
    }
}
