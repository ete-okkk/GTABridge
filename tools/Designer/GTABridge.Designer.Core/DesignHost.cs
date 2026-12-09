using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Owns a <see cref="DesignSurface"/> with one form loaded and the services the designer
    /// needs (toolbox, selection). It is UI-agnostic: the window only hosts <see cref="View"/>.
    /// </summary>
    /// <remarks>
    /// The root is the compiled form type, so the designer shows the same layout the game will
    /// run. If the constructor is not design-safe (it touches <c>Player</c>, <c>Game</c> or a
    /// native address), <see cref="Load"/> falls back to a plain <see cref="Form"/> and keeps the
    /// reason in <see cref="LoadError"/> instead of taking the process down.
    /// </remarks>
    public sealed class DesignHost : IDisposable
    {
        private readonly DesignerToolbox _toolbox;
        private DesignSurface _surface;
        private DesignerEventBindingService _events;
        private IComponentChangeService _changes;
        private int _cascade;
        private bool _disposed;

        /// <summary>Creates the host with <paramref name="toolbox"/> (a default one if null).</summary>
        public DesignHost(DesignerToolbox toolbox = null)
        {
            _toolbox = toolbox ?? new DesignerToolbox();
            CreateSurface();
        }

        /// <summary>Toolbox offered to the design surface.</summary>
        public DesignerToolbox Toolbox
        {
            get { return _toolbox; }
        }

        /// <summary>The design surface; needed for services such as <c>ISelectionService</c>.</summary>
        public DesignSurface Surface
        {
            get { return _surface; }
        }

        /// <summary>Designer host of the loaded form, or <c>null</c> before loading.</summary>
        public IDesignerHost Host
        {
            get { return _surface.GetService(typeof(IDesignerHost)) as IDesignerHost; }
        }

        /// <summary>Root component (the form), or <c>null</c> before loading.</summary>
        public IComponent RootComponent
        {
            get
            {
                IDesignerHost host = Host;
                return host == null ? null : host.RootComponent;
            }
        }

        /// <summary>Type of the loaded root.</summary>
        public Type RootType
        {
            get
            {
                IComponent root = RootComponent;
                return root == null ? null : root.GetType();
            }
        }

        /// <summary>The control to put in the window, or <c>null</c> before loading.</summary>
        public Control View
        {
            get
            {
                object view = _surface.View;
                return view as Control;
            }
        }

        /// <summary>Selection service of the loaded form (for the property grid).</summary>
        public ISelectionService Selection
        {
            get { return _surface.GetService(typeof(ISelectionService)) as ISelectionService; }
        }

        /// <summary>Event binding service of the loaded form (for the events tab).</summary>
        public DesignerEventBindingService Events
        {
            get { return _events; }
        }

        /// <summary>Change service of the loaded form, or <c>null</c> before loading.</summary>
        public IComponentChangeService Changes
        {
            get { return _changes; }
        }

        /// <summary>Whether the form was changed after loading or after the last <see cref="MarkSaved"/>.</summary>
        public bool IsModified { get; private set; }

        /// <summary>Raised when <see cref="IsModified"/> changes.</summary>
        public event EventHandler Modified;

        /// <summary>Marks the current state as saved, so <see cref="IsModified"/> returns to <c>false</c>.</summary>
        public void MarkSaved()
        {
            SetModified(false);
        }

        /// <summary>Whether the last load fell back to a plain <see cref="Form"/>.</summary>
        public bool IsFallback { get; private set; }

        /// <summary>Why the last load fell back, or <c>null</c> when it loaded the real form.</summary>
        public Exception LoadError { get; private set; }

        /// <summary>
        /// State of the form right after loading. <see cref="Save"/> compares it with the live
        /// form to write only what the user changed.
        /// </summary>
        public DesignerSnapshot Snapshot { get; private set; }

        /// <summary>
        /// Takes a new baseline snapshot. The window calls it once the form is docked in the
        /// canvas, so layout performed while showing it is not mistaken for an edit.
        /// </summary>
        public void CaptureSnapshot()
        {
            Control root = RootComponent as Control;
            Snapshot = root == null ? null : DesignerSnapshot.Capture(root);
        }

        /// <summary>
        /// Saves the current form to <paramref name="path"/> (its <c>*.Designer.cs</c>), writes
        /// any pending event handler and marks the document as saved.
        /// </summary>
        /// <exception cref="DesignerException">There is no form, no snapshot or the file is missing.</exception>
        public void Save(string path)
        {
            Control root = RootComponent as Control;
            if (root == null)
                throw new DesignerException("No form is loaded.");
            if (Snapshot == null)
                throw new DesignerException("The form has no baseline snapshot; load it again.");

            DesignerWriter.Save(root, Snapshot, path);
            if (_events != null)
                _events.FlushPending();
            MarkSaved();
        }

        /// <summary>
        /// Attaches the <c>*.Designer.cs</c> of the loaded form so the events tab can write the
        /// handler method and the <c>+=</c> line. Without it, event changes stay in memory and are
        /// written by <see cref="Save"/> only if a source is attached before saving.
        /// </summary>
        /// <exception cref="DesignerException">The designer file is missing or has no class.</exception>
        public void AttachSource(string designerPath)
        {
            if (_events == null)
                throw new DesignerException("The design surface is not ready.");

            _events.AttachSource(designerPath);
        }

        /// <summary>Number of child controls of the root (0 when nothing is loaded).</summary>
        public int RootControlCount
        {
            get
            {
                Control form = RootComponent as Control;
                return form == null ? 0 : form.Controls.Count;
            }
        }

        /// <summary>
        /// Loads <paramref name="formType"/>. Returns <c>true</c> when the real form was loaded
        /// and <c>false</c> when it had to fall back to a plain <see cref="Form"/>.
        /// </summary>
        /// <exception cref="DesignerException">
        /// The surface could not be created even with a plain <see cref="Form"/>.
        /// </exception>
        public bool Load(Type formType)
        {
            if (formType == null)
                throw new ArgumentNullException(nameof(formType));

            IsFallback = false;
            LoadError = null;

            try
            {
                BeginLoad(formType);
                ResetModified();
                CaptureSnapshot();
                return true;
            }
            catch (Exception ex)
            {
                LoadError = ex;
                IsFallback = true;

                // A failed BeginLoad leaves the surface unusable: start a clean one.
                RecreateSurface();
                try
                {
                    BeginLoad(typeof(Form));
                    ResetModified();
                    CaptureSnapshot();
                }
                catch (Exception fallback)
                {
                    throw new DesignerException(
                        "The design surface could not be created, not even with a plain Form.", fallback);
                }

                return false;
            }
        }

        /// <summary>
        /// Creates a control from a toolbox item and selects it. The designer places it on the
        /// form, so this is the same path a drop would take.
        /// </summary>
        /// <exception cref="DesignerException">No form is loaded or the designer cannot create controls.</exception>
        public IComponent AddFromToolbox(ToolboxItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            IDesignerHost host = Host;
            if (host == null || host.RootComponent == null)
                throw new DesignerException("No form is loaded.");

            IToolboxUser user = host.GetDesigner(host.RootComponent) as IToolboxUser;
            if (user == null)
                throw new DesignerException("The current designer cannot create controls.");

            user.ToolPicked(item);

            ISelectionService selection = Selection;
            IComponent created = selection == null ? null : selection.PrimarySelection as IComponent;

            Control control = created as Control;
            if (control != null && control.Location.IsEmpty)
            {
                _cascade = (_cascade + 1) % 10;
                control.Location = new Point(12 + _cascade * 16, 12 + _cascade * 16);
            }

            return created;
        }

        /// <summary>Removes the loaded form and frees the surface.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            UnhookChanges();
            if (_events != null)
            {
                _events.Changed -= OnEventBindingChanged;
                _events = null;
            }

            try
            {
                _surface.Dispose();
            }
            catch (Exception)
            {
                // The surface may already be broken after a failed load; nothing else to do.
            }
        }

        private void BeginLoad(Type type)
        {
            _surface.BeginLoad(type);

            IDesignerHost host = Host;
            if (host == null)
                throw new DesignerException("The design surface did not provide IDesignerHost." + DescribeLoadErrors());
            if (host.RootComponent == null)
                throw new DesignerException("The design surface did not create a root component." + DescribeLoadErrors());

            if (View == null)
                throw new DesignerException("The design surface did not create a view." + DescribeLoadErrors());

            // The name service gives the root a generated name (miForm1); keep the form's own
            // name so the property grid and the events tab speak of MiForm, not miForm1.
            Control root = host.RootComponent as Control;
            if (root != null && !string.IsNullOrEmpty(root.Name) && root.Site != null)
                root.Site.Name = root.Name;

            HookChanges();
        }

        /// <summary>
        /// The surface swallows the constructor exception into <c>LoadErrors</c>; without it the
        /// fallback would hide the real reason (a <c>Player</c> access, a native call, ...).
        /// </summary>
        private string DescribeLoadErrors()
        {
            System.Collections.ICollection errors = _surface.LoadErrors;
            if (errors == null || errors.Count == 0)
                return string.Empty;

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            foreach (object error in errors)
                builder.AppendLine().Append("  ").Append(error);

            return Environment.NewLine + "Load errors:" + builder;
        }

        private void RecreateSurface()
        {
            UnhookChanges();
            if (_events != null)
            {
                _events.Changed -= OnEventBindingChanged;
                _events = null;
            }

            try
            {
                _surface.Dispose();
            }
            catch (Exception)
            {
                // Disposing a half-loaded surface can fail; the new one is what matters.
            }

            CreateSurface();
        }

        private void CreateSurface()
        {
            _surface = new DesignSurface();

            // The surface does not expose its container publicly; this is the documented way in.
            IServiceContainer container = _surface.GetService(typeof(IServiceContainer)) as IServiceContainer;
            if (container == null)
                throw new DesignerException("The design surface did not provide an IServiceContainer.");

            container.AddService(typeof(IToolboxService), _toolbox);

            // The design surface loaded from a type has no name creation service, so a control
            // created from the toolbox would be nameless. The save path needs a name.
            container.AddService(typeof(INameCreationService), new DesignerNameCreationService());

            // The events tab of the property grid only exists when the host answers
            // IEventBindingService; the runtime design surface does not provide one.
            _events = new DesignerEventBindingService(_surface);
            _events.Changed += OnEventBindingChanged;
            container.AddService(typeof(IEventBindingService), _events);
        }

        private void HookChanges()
        {
            if (_changes != null)
                return;

            _changes = _surface.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
            if (_changes == null)
                return;

            _changes.ComponentChanged += OnComponentChanged;
            _changes.ComponentAdded += OnComponentAdded;
            _changes.ComponentRemoved += OnComponentRemoved;
            _changes.ComponentRename += OnComponentRenamed;
        }

        private void UnhookChanges()
        {
            if (_changes == null)
                return;

            _changes.ComponentChanged -= OnComponentChanged;
            _changes.ComponentAdded -= OnComponentAdded;
            _changes.ComponentRemoved -= OnComponentRemoved;
            _changes.ComponentRename -= OnComponentRenamed;
            _changes = null;
        }

        private void OnComponentChanged(object sender, ComponentChangedEventArgs e)
        {
            SetModified(true);
        }

        private void OnComponentAdded(object sender, ComponentEventArgs e)
        {
            SetModified(true);
        }

        private void OnComponentRemoved(object sender, ComponentEventArgs e)
        {
            SetModified(true);
        }

        private void OnComponentRenamed(object sender, ComponentRenameEventArgs e)
        {
            SetModified(true);
        }

        private void OnEventBindingChanged(object sender, EventArgs e)
        {
            SetModified(true);
        }

        private void SetModified(bool value)
        {
            if (IsModified == value)
                return;

            IsModified = value;
            EventHandler handler = Modified;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private void ResetModified()
        {
            // The initial layout is not an edit; no event is needed because nobody is listening yet.
            IsModified = false;
        }
    }
}
