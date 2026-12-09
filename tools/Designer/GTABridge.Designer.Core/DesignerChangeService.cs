using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Forwards the change notifications of the design surface to the framework undo engine but
    /// hides the notifications it cannot restore for a form loaded from a compiled type.
    /// </summary>
    /// <remarks>
    /// The undo engine records a <c>Controls</c> or <c>Parent</c> change by serializing the form
    /// with <see cref="System.ComponentModel.Design.Serialization.ComponentSerializationService"/>;
    /// with a form that was not created by the designer, that CodeDom store does not deserialize
    /// back and an undo can clear every control. Add and remove notifications are also hidden:
    /// <see cref="DesignerUndoEngine"/> records those itself, with the parent and the index, which
    /// is what makes undoing a paste or a delete keep the other controls in place.
    /// <para>
    /// The rest of the host keeps using the real service: this wrapper is only the
    /// <see cref="IServiceProvider"/> that <see cref="DesignerUndoEngine"/> receives.
    /// </para>
    /// </remarks>
    internal sealed class DesignerChangeService : IComponentChangeService, IDisposable
    {
        private readonly IComponentChangeService _inner;
        private bool _disposed;

        /// <summary>
        /// Predicate for components whose property changes must not be recorded: the controls
        /// added by the current transaction, which the custom engine records as one add step.
        /// </summary>
        public Func<object, bool> IgnoreChanges { get; set; }

        /// <summary>Subscribes to the notifications of <paramref name="inner"/>.</summary>
        public DesignerChangeService(IComponentChangeService inner)
        {
            if (inner == null)
                throw new ArgumentNullException(nameof(inner));

            _inner = inner;
            _inner.ComponentChanged += OnInnerChanged;
            _inner.ComponentChanging += OnInnerChanging;
            _inner.ComponentRename += OnInnerRename;
        }

        // The custom engine records add and remove operations itself, so the base UndoEngine
        // must not receive those notifications (it would create a second, broken unit).
        event ComponentEventHandler IComponentChangeService.ComponentAdded
        {
            add { }
            remove { }
        }

        event ComponentEventHandler IComponentChangeService.ComponentAdding
        {
            add { }
            remove { }
        }

        event ComponentEventHandler IComponentChangeService.ComponentRemoved
        {
            add { }
            remove { }
        }

        event ComponentEventHandler IComponentChangeService.ComponentRemoving
        {
            add { }
            remove { }
        }

        /// <summary>Raised after a component changed (except structural members).</summary>
        public event ComponentChangedEventHandler ComponentChanged;

        /// <summary>Raised before a component changes (except structural members).</summary>
        public event ComponentChangingEventHandler ComponentChanging;

        /// <summary>Raised when a component is renamed.</summary>
        public event ComponentRenameEventHandler ComponentRename;

        /// <summary>
        /// Whether <paramref name="member"/> is one of the structural members that the undo engine
        /// must not restore: the <c>Controls</c> collection and the <c>Parent</c> reference.
        /// </summary>
        public static bool IsStructuralChange(object component, MemberDescriptor member)
        {
            return component is Control && member != null &&
                   (string.Equals(member.Name, "Controls", StringComparison.Ordinal) ||
                    string.Equals(member.Name, "Parent", StringComparison.Ordinal));
        }

        /// <summary>Forwards the notification unless it is structural.</summary>
        public void OnComponentChanging(object component, MemberDescriptor member)
        {
            if (IsStructuralChange(component, member))
                return;

            _inner.OnComponentChanging(component, member);
        }

        /// <summary>Forwards the notification unless it is structural.</summary>
        public void OnComponentChanged(object component, MemberDescriptor member, object oldValue, object newValue)
        {
            if (IsStructuralChange(component, member))
                return;

            _inner.OnComponentChanged(component, member, oldValue, newValue);
        }

        /// <summary>Stops listening to the real service.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _inner.ComponentChanged -= OnInnerChanged;
            _inner.ComponentChanging -= OnInnerChanging;
            _inner.ComponentRename -= OnInnerRename;
        }

        private void OnInnerChanged(object sender, ComponentChangedEventArgs e)
        {
            if (IsStructuralChange(e.Component, e.Member) || IsIgnored(e.Component))
                return;

            ComponentChangedEventHandler handler = ComponentChanged;
            if (handler != null)
                handler(this, e);
        }

        private void OnInnerChanging(object sender, ComponentChangingEventArgs e)
        {
            if (IsStructuralChange(e.Component, e.Member) || IsIgnored(e.Component))
                return;

            ComponentChangingEventHandler handler = ComponentChanging;
            if (handler != null)
                handler(this, e);
        }

        private bool IsIgnored(object component)
        {
            Func<object, bool> predicate = IgnoreChanges;
            return predicate != null && predicate(component);
        }

        private void OnInnerRename(object sender, ComponentRenameEventArgs e)
        {
            ComponentRenameEventHandler handler = ComponentRename;
            if (handler != null)
                handler(this, e);
        }
    }

    /// <summary>
    /// Service provider that hands the undo engine the filtered change service and everything
    /// else to the design surface.
    /// </summary>
    internal sealed class UndoServiceProvider : IServiceProvider
    {
        private readonly IServiceProvider _inner;
        private readonly IComponentChangeService _changes;

        /// <summary>Creates the provider.</summary>
        public UndoServiceProvider(IServiceProvider inner, IComponentChangeService changes)
        {
            _inner = inner;
            _changes = changes;
        }

        /// <summary>Resolves the change service to the filter and the rest to the surface.</summary>
        public object GetService(Type serviceType)
        {
            if (serviceType == typeof(IComponentChangeService))
                return _changes;

            return _inner == null ? null : _inner.GetService(serviceType);
        }
    }
}
