using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Undo and redo for the design surface, built on the framework's <see cref="UndoEngine"/>
    /// plus a small custom layer for adding and removing controls.
    /// </summary>
    /// <remarks>
    /// The framework engine records property changes, renames and transactions. It also tries to
    /// restore the <c>Controls</c>/<c>Parent</c> members by serializing the form, which does not
    /// work when the form comes from a compiled type: an undo can clear every control. Those
    /// notifications are filtered out (see <see cref="DesignerChangeService"/>) and this class
    /// records add and remove operations itself, with the parent control and the child index, so
    /// undoing a paste or a delete puts the control back in the right place and leaves the rest
    /// untouched.
    /// <para>
    /// The engine needs a <see cref="ComponentSerializationService"/> (registered by
    /// <see cref="DesignHost"/>) to store a control before it is destroyed.
    /// </para>
    /// </remarks>
    public sealed class DesignerUndoEngine : UndoEngine
    {
        private interface IStep
        {
            string Name { get; }
            void Undo();
            void Redo();
        }

        private sealed class UnitStep : IStep
        {
            private readonly UndoUnit _unit;

            public UnitStep(UndoUnit unit)
            {
                _unit = unit;
            }

            public string Name
            {
                get { return _unit.Name; }
            }

            // The framework unit reverses itself and flips its direction, so undo and redo are
            // the same call.
            public void Undo()
            {
                _unit.Undo();
            }

            public void Redo()
            {
                _unit.Undo();
            }
        }

        private sealed class ActionStep : IStep
        {
            private readonly Action _undo;
            private readonly Action _redo;

            public ActionStep(string name, Action undo, Action redo)
            {
                Name = name;
                _undo = undo;
                _redo = redo;
            }

            public string Name { get; }

            public void Undo()
            {
                if (_undo != null)
                    _undo();
            }

            public void Redo()
            {
                if (_redo != null)
                    _redo();
            }
        }

        private readonly List<IStep> _undo = new List<IStep>();
        private readonly List<IStep> _redo = new List<IStep>();
        private readonly List<Control> _pendingAdds = new List<Control>();
        private readonly HashSet<Control> _newInTransaction = new HashSet<Control>();
        private readonly IComponentChangeService _rawChanges;
        private readonly ComponentSerializationService _serialization;
        private readonly IDesignerHost _host;
        private bool _applying;
        private bool _disposed;

        /// <summary>
        /// Creates the engine. <paramref name="provider"/> is the filtered view used by the base
        /// class; <paramref name="rawChanges"/> is the real change service, used to see the add
        /// and remove notifications the base class must not record.
        /// </summary>
        public DesignerUndoEngine(IServiceProvider provider, IComponentChangeService rawChanges)
            : base(provider)
        {
            if (provider == null)
                throw new ArgumentNullException(nameof(provider));

            _rawChanges = rawChanges;
            _serialization = provider.GetService(typeof(ComponentSerializationService))
                as ComponentSerializationService;
            _host = provider.GetService(typeof(IDesignerHost)) as IDesignerHost;

            if (_rawChanges != null)
            {
                _rawChanges.ComponentAdded += OnComponentAdded;
                _rawChanges.ComponentRemoving += OnComponentRemoving;
                _rawChanges.ComponentChanged += OnComponentChanged;
            }

            if (_host != null)
                _host.TransactionClosed += OnTransactionClosed;
        }

        /// <summary>Whether there is a step to undo.</summary>
        public bool CanUndo
        {
            get { return _undo.Count > 0; }
        }

        /// <summary>Whether there is a step to redo.</summary>
        public bool CanRedo
        {
            get { return _redo.Count > 0; }
        }

        /// <summary>Number of pending undo steps (diagnostics and tests).</summary>
        public int UndoCount
        {
            get { return _undo.Count; }
        }

        /// <summary>Number of pending redo steps (diagnostics and tests).</summary>
        public int RedoCount
        {
            get { return _redo.Count; }
        }

        /// <summary>Names of the pending undo steps (diagnostics and tests).</summary>
        public string[] UndoNames
        {
            get { return Names(_undo); }
        }

        /// <summary>Names of the pending redo steps (diagnostics and tests).</summary>
        public string[] RedoNames
        {
            get { return Names(_redo); }
        }

        /// <summary>Last operation performed by the engine (diagnostics and tests).</summary>
        public string LastAction { get; private set; }

        /// <summary>
        /// Whether <paramref name="component"/> is a control added by the transaction in progress.
        /// The property changes of such a control are part of its creation and are not recorded
        /// separately: the add step removes and re-adds the whole control.
        /// </summary>
        public bool IsNewControl(object component)
        {
            Control control = component as Control;
            return control != null && _newInTransaction.Contains(control);
        }

        /// <summary>Raised when a step is recorded, undone, redone or cleared.</summary>
        public event EventHandler Changed;

        /// <summary>Undoes the last step, if there is one.</summary>
        public void Undo()
        {
            if (_applying || _undo.Count == 0)
            {
                LastAction = "undo skipped: applying=" + _applying + " count=" + _undo.Count;
                return;
            }

            IStep step = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            LastAction = "undo " + step.Name;
            Apply(step, _redo, true);
        }

        /// <summary>Redoes the last undone step, if there is one.</summary>
        public void Redo()
        {
            if (_applying || _redo.Count == 0)
            {
                LastAction = "redo skipped: applying=" + _applying + " count=" + _redo.Count;
                return;
            }

            IStep step = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            LastAction = "redo " + step.Name;
            Apply(step, _undo, false);
        }

        /// <summary>Drops every step; the window calls it after the load and the first layout.</summary>
        public void Clear()
        {
            _pendingAdds.Clear();
            _newInTransaction.Clear();
            if (_undo.Count == 0 && _redo.Count == 0)
                return;

            _undo.Clear();
            _redo.Clear();
            LastAction = "clear";
            OnChanged();
        }

        /// <summary>
        /// Records a custom step for a change the framework engine does not capture. The
        /// <paramref name="undo"/> action is called to undo it and <paramref name="redo"/> to
        /// redo it; the step is not recorded while an undo or redo is in progress.
        /// </summary>
        public void PushStep(string name, Action undo, Action redo)
        {
            if (undo == null && redo == null)
                return;

            Push(string.IsNullOrEmpty(name) ? "Edit" : name, undo, redo);
        }

        /// <summary>Records a framework unit; a new change invalidates the redo stack.</summary>
        protected override void AddUndoUnit(UndoUnit unit)
        {
            if (unit == null)
                return;

            _undo.Add(new UnitStep(unit));
            _redo.Clear();
            LastAction = "add " + unit.Name;
            OnChanged();
        }

        /// <summary>Releases the steps and the subscriptions.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                if (_rawChanges != null)
                {
                    _rawChanges.ComponentAdded -= OnComponentAdded;
                    _rawChanges.ComponentRemoving -= OnComponentRemoving;
                    _rawChanges.ComponentChanged -= OnComponentChanged;
                }

                if (_host != null)
                    _host.TransactionClosed -= OnTransactionClosed;

                _undo.Clear();
                _redo.Clear();
                _pendingAdds.Clear();
                _newInTransaction.Clear();
            }

            base.Dispose(disposing);
        }

        private void Apply(IStep step, List<IStep> destination, bool undo)
        {
            _applying = true;
            try
            {
                if (undo)
                    step.Undo();
                else
                    step.Redo();

                destination.Add(step);
            }
            finally
            {
                _applying = false;
                OnChanged();
            }
        }

        private void OnComponentAdded(object sender, ComponentEventArgs e)
        {
            if (_applying)
                return;

            Control control = e.Component as Control;
            if (control == null)
                return;

            _pendingAdds.Add(control);
            if (_host != null && _host.InTransaction)
                _newInTransaction.Add(control);
        }

        private void OnTransactionClosed(object sender, DesignerTransactionCloseEventArgs e)
        {
            // The transaction is over: the next changes of the new controls are edits.
            _newInTransaction.Clear();
        }

        private void OnComponentChanged(object sender, ComponentChangedEventArgs e)
        {
            if (_applying || e.Member == null ||
                !string.Equals(e.Member.Name, "Controls", StringComparison.Ordinal))
            {
                return;
            }

            Control parent = e.Component as Control;
            if (parent == null)
                return;

            for (int i = _pendingAdds.Count - 1; i >= 0; i--)
            {
                Control control = _pendingAdds[i];
                if (control.Parent == parent && !control.IsDisposed)
                {
                    _pendingAdds.RemoveAt(i);
                    RecordAdd(control, parent);
                }
            }
        }

        private void OnComponentRemoving(object sender, ComponentEventArgs e)
        {
            if (_applying)
                return;

            Control control = e.Component as Control;
            if (control != null && control.Parent != null)
                RecordRemove(control);
        }

        private void RecordAdd(Control control, Control parent)
        {
            int index = parent.Controls.GetChildIndex(control);
            string name = NameOf(control);

            Push("Add " + name,
                delegate
                {
                    if (control.Parent == parent)
                        parent.Controls.Remove(control);
                },
                delegate
                {
                    if (control.Parent == null && !control.IsDisposed)
                    {
                        parent.Controls.Add(control);
                        parent.Controls.SetChildIndex(control,
                            Math.Min(index, parent.Controls.Count - 1));
                    }
                });
        }

        private void RecordRemove(Control control)
        {
            if (_serialization == null || _host == null)
                return;

            Control parent = control.Parent;
            int index;
            try
            {
                index = parent.Controls.GetChildIndex(control);
            }
            catch (ArgumentException)
            {
                return;
            }

            string name = NameOf(control);
            if (string.IsNullOrEmpty(name))
                return;

            SerializationStore store;
            try
            {
                store = _serialization.CreateStore();
                using (store)
                    _serialization.Serialize(store, control);
            }
            catch (Exception)
            {
                // Some controls cannot be serialized; the delete stays without undo instead of
                // taking the designer down.
                return;
            }

            Push("Remove " + name,
                delegate
                {
                    try
                    {
                        _serialization.DeserializeTo(store, _host.Container);
                        Control restored = FindControl(name);
                        if (restored != null)
                        {
                            parent.Controls.Add(restored);
                            parent.Controls.SetChildIndex(restored,
                                Math.Min(index, parent.Controls.Count - 1));
                        }
                    }
                    catch (Exception)
                    {
                        // The control cannot be restored; keep the designer alive.
                    }
                },
                delegate
                {
                    Control current = FindControl(name);
                    if (current != null)
                    {
                        if (current.Parent != null)
                            current.Parent.Controls.Remove(current);
                        _host.DestroyComponent(current);
                    }
                });
        }

        private void Push(string name, Action undo, Action redo)
        {
            _undo.Add(new ActionStep(name, undo, redo));
            _redo.Clear();
            LastAction = "add " + name;
            OnChanged();
        }

        private Control FindControl(string name)
        {
            if (_host == null || _host.Container == null || string.IsNullOrEmpty(name))
                return null;

            Control byName = _host.Container.Components[name] as Control;
            if (byName != null)
                return byName;

            foreach (IComponent component in _host.Container.Components)
            {
                Control control = component as Control;
                if (control != null && string.Equals(control.Name, name, StringComparison.Ordinal))
                    return control;
            }

            return null;
        }

        private static string NameOf(Control control)
        {
            if (control.Site != null && !string.IsNullOrEmpty(control.Site.Name))
                return control.Site.Name;
            return control.Name;
        }

        private static string[] Names(List<IStep> steps)
        {
            string[] names = new string[steps.Count];
            for (int i = 0; i < steps.Count; i++)
                names[i] = steps[i].Name;
            return names;
        }

        private void OnChanged()
        {
            if (_disposed)
                return;

            EventHandler handler = Changed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }
    }
}
