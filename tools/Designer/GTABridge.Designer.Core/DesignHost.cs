using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Drawing.Design;
using System.Reflection;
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
        private DesignerSettings _settings;
        private DesignSurface _surface;
        private DesignerEventBindingService _events;
        private IComponentChangeService _changes;
        private MenuCommandService _menu;
        private WindowsFormsDesignerOptionService _options;
        private ComponentSerializationService _serialization;
        private DesignerChangeService _changeFilter;
        private DesignerUndoEngine _undo;
        private DesignerCommands _commands;
        private int _cascade;
        private bool _disposed;
        private bool _changingTransparency;

        /// <summary>Creates the host with <paramref name="toolbox"/> (a default one if null).</summary>
        public DesignHost(DesignerToolbox toolbox = null, DesignerSettings settings = null)
        {
            _toolbox = toolbox ?? new DesignerToolbox();
            _settings = settings ?? new DesignerSettings();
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

        /// <summary>Edit commands (move, resize, align, z-order, clipboard) and their state.</summary>
        public DesignerCommands Commands
        {
            get { return _commands; }
        }

        /// <summary>Undo/redo engine of the loaded form.</summary>
        public DesignerUndoEngine Undo
        {
            get { return _undo; }
        }

        /// <summary>Layout options (grid size, snap lines) the surface was created with.</summary>
        public WindowsFormsDesignerOptionService Options
        {
            get { return _options; }
        }

        /// <summary>The menu command service the designer registered its commands in.</summary>
        public IMenuCommandService MenuCommands
        {
            get { return _menu; }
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
        /// Drops the undo history. The window calls it after docking the form and taking the
        /// baseline snapshot, so the layout performed while showing it is not undoable.
        /// </summary>
        public void ResetUndo()
        {
            if (_undo != null)
                _undo.Clear();
        }

        /// <summary>
        /// Applies new layout preferences (grid, snap lines, smart tags) to the live surface.
        /// The window calls it when the settings dialog is accepted, so the canvas changes
        /// without rebuilding or reopening the form.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="settings"/> is null.</exception>
        public void ApplySettings(DesignerSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            _settings = settings;
            ApplyLayoutOptions();

            Control root = RootComponent as Control;
            if (root != null)
            {
                root.Invalidate(true);
                Control view = View;
                if (view != null)
                    view.Invalidate(true);
            }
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

            // What is on disk is the new baseline. Without this, a second save in the same
            // session would see every control added since the load as "new" again and write a
            // duplicate field, creation and Controls.Add line, leaving a file that cannot compile.
            CaptureSnapshot();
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
        /// Whether the loaded form has a transparent background, i.e. a
        /// <see cref="Form.TransparencyKey"/> equal to its background color (see
        /// <see cref="SetTransparentBackground"/>). False when no form is loaded.
        /// </summary>
        public bool IsTransparentBackground
        {
            get { return DesignerTransparency.IsTransparent(RootComponent as Control); }
        }

        /// <summary>
        /// Switches the transparent background of the form on or off.
        /// </summary>
        /// <remarks>
        /// The transparent background of a top-level window is a color key, not
        /// <c>Color.Transparent</c>: Windows Forms rejects the latter on a form. Turning it on
        /// sets <see cref="Form.TransparencyKey"/> to the form's <see cref="Control.BackColor"/>,
        /// so the background disappears and the game shows through it (the same rule as
        /// <c>Window &gt; Transparent background</c> in the window). Every control that paints that
        /// same background color is part of the background too; a card or a panel with its own
        /// surface keeps painting it. Turning it off clears the key and the background is painted
        /// again. The property goes through the change service, so undo and the save path see it.
        /// </remarks>
        public void SetTransparentBackground(bool transparent)
        {
            Form form = RootComponent as Form;
            if (form == null)
                return;

            PropertyDescriptor transparencyKey = TypeDescriptor.GetProperties(form)["TransparencyKey"];
            if (transparencyKey == null)
                return;

            Color wanted = transparent ? form.BackColor : Color.Empty;
            if (form.TransparencyKey == wanted)
                return;

            _changingTransparency = true;
            try
            {
                SetProperty(form, transparencyKey, wanted);
            }
            finally
            {
                _changingTransparency = false;
            }

            form.Invalidate(true);
            SetModified(true);
        }

        /// <summary>
        /// Writes <paramref name="value"/> through the change service, so the undo engine records
        /// it and the property grid, the preview and the save path see the new value.
        /// </summary>
        private void SetProperty(Component component, PropertyDescriptor property, object value)
        {
            if (component == null || property == null || property.IsReadOnly)
                return;

            object current;
            try
            {
                current = property.GetValue(component);
            }
            catch (Exception)
            {
                return;
            }

            if (Equals(current, value))
                return;

            if (_changes != null)
                _changes.OnComponentChanging(component, property);

            property.SetValue(component, value);

            if (_changes != null)
                _changes.OnComponentChanged(component, property, current, value);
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

            SelectVisibleTabPage();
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

        /// <summary>
        /// When the primary selection is inside a tab page that is not the visible one, selects
        /// the page the canvas is showing before creating the control.
        /// </summary>
        /// <remarks>
        /// The framework creates a toolbox control on the designer of the <b>selected</b>
        /// component. A selection left on a control of another page (or on a nested tab control)
        /// makes the new control land there, hidden behind the visible page; from the user's point
        /// of view it "goes back to the previous page". The visible page is what the toolbox means.
        /// The tab host is found by its <c>SelectedPage</c> property, so the core stays free of a
        /// reference to the kit.
        /// </remarks>
        private void SelectVisibleTabPage()
        {
            ISelectionService selection = Selection;
            Control selected = selection == null ? null : selection.PrimarySelection as Control;
            if (selected == null)
                return;

            Control visible = null;
            Control child = selected;
            while (child != null)
            {
                Control host = child.Parent;
                Control selectedPage = TabHostSelectedPage(host);
                if (selectedPage != null && !ReferenceEquals(child, selectedPage))
                    visible = selectedPage;

                child = host;
            }

            if (visible != null)
                selection.SetSelectedComponents(new object[] { visible }, SelectionTypes.Primary);
        }

        /// <summary>The selected page of <paramref name="host"/> when it is a tab container, or null.</summary>
        private static Control TabHostSelectedPage(Control host)
        {
            if (host == null)
                return null;

            PropertyInfo property = host.GetType().GetProperty("SelectedPage");
            if (property == null || !typeof(Control).IsAssignableFrom(property.PropertyType))
                return null;

            Control page;
            try
            {
                page = property.GetValue(host, null) as Control;
            }
            catch (Exception)
            {
                return null;
            }

            return page != null && page.Parent == host ? page : null;
        }

        /// <summary>Removes the loaded form and frees the surface.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            UnhookChanges();
            if (_commands != null)
            {
                _commands.Dispose();
                _commands = null;
            }

            if (_events != null)
            {
                _events.Changed -= OnEventBindingChanged;
                _events = null;
            }

            if (_changeFilter != null)
            {
                _changeFilter.Dispose();
                _changeFilter = null;
            }

            if (_undo != null)
            {
                _undo.Dispose();
                _undo = null;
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

            // The form is transparent when its key equals its background; the canvas paints a
            // checkerboard for it (a form cannot take Color.Transparent).
            DesignerTransparency.Attach(root);

            // The constructor created the controls, so the framework marks them inherited and
            // read-only; make them owned by the designer so they can be edited and moved.
            MakeComponentsEditable();
            CreateUndoAndCommands();

            HookChanges();
        }

        /// <summary>
        /// Creates the undo engine and the command facade once the host and the change service
        /// exist. The undo engine receives a filtered view of the change service: the
        /// <c>Controls</c> notifications are not recorded because the framework cannot restore
        /// that member for a form loaded from a compiled type.
        /// </summary>
        private void CreateUndoAndCommands()
        {
            IComponentChangeService changes =
                _surface.GetService(typeof(IComponentChangeService)) as IComponentChangeService;
            if (changes != null)
            {
                _changeFilter = new DesignerChangeService(changes);
                _undo = new DesignerUndoEngine(new UndoServiceProvider(_surface, _changeFilter), changes);
                _changeFilter.IgnoreChanges = _undo.IsNewControl;
            }

            _commands = new DesignerCommands(_surface, _menu, _undo);
            _commands.Attach();
        }

        /// <summary>
        /// Turns the controls the form constructor created into designer-owned components.
        /// </summary>
        /// <remarks>
        /// <see cref="DesignSurface.BeginLoad(Type)"/> runs the constructor and the framework
        /// marks those controls <see cref="InheritanceLevel.InheritedReadOnly"/>, which makes the
        /// property grid read-only and removes the move/resize rules. The inheritance service is
        /// replaced with one that answers <see cref="InheritanceAttribute.NotInherited"/>, the
        /// attribute cached by each designer is cleared and the type descriptors are refreshed, so
        /// the property grid and the standard commands work on the form the plugin already has.
        /// </remarks>
        private void MakeComponentsEditable()
        {
            IDesignerHost host = Host;
            if (host == null)
                return;

            IServiceContainer container = _surface.GetService(typeof(IServiceContainer)) as IServiceContainer;
            if (container != null)
            {
                IInheritanceService current = _surface.GetService(typeof(IInheritanceService)) as IInheritanceService;
                container.RemoveService(typeof(IInheritanceService));
                container.AddService(typeof(IInheritanceService), new DesignerInheritanceService(current));
            }

            // ComponentDesigner caches the attribute the first time it is asked; clearing the
            // field makes the next query reach the new inheritance service.
            FieldInfo cached = typeof(ComponentDesigner).GetField("inheritanceAttribute",
                BindingFlags.Instance | BindingFlags.NonPublic);

            System.Collections.Generic.HashSet<object> seen =
                new System.Collections.Generic.HashSet<object>();

            System.ComponentModel.ComponentCollection components = null;
            try
            {
                components = host.Container == null ? null : host.Container.Components;
            }
            catch (Exception)
            {
                // A half-loaded container can throw; the control tree below still covers it.
            }

            if (components != null)
            {
                foreach (IComponent component in components)
                    MakeEditable(host, component, cached, seen);
            }

            Control root = host.RootComponent as Control;
            if (root != null)
                MakeEditableTree(host, root, cached, seen);
        }

        private static void MakeEditableTree(IDesignerHost host, Control control, FieldInfo cached,
            System.Collections.Generic.HashSet<object> seen)
        {
            MakeEditable(host, control, cached, seen);
            foreach (Control child in control.Controls)
                MakeEditableTree(host, child, cached, seen);
        }

        private static void MakeEditable(IDesignerHost host, IComponent component, FieldInfo cached,
            System.Collections.Generic.HashSet<object> seen)
        {
            if (component == null || !seen.Add(component))
                return;

            IDesigner designer = host.GetDesigner(component);
            if (designer != null && cached != null)
            {
                try
                {
                    cached.SetValue(designer, null);
                }
                catch (Exception)
                {
                    // A designer without the field (or a different runtime) keeps its cache.
                }
            }

            TypeDescriptor.Refresh(component);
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
            if (_commands != null)
            {
                _commands.Dispose();
                _commands = null;
            }

            if (_events != null)
            {
                _events.Changed -= OnEventBindingChanged;
                _events = null;
            }

            if (_changeFilter != null)
            {
                _changeFilter.Dispose();
                _changeFilter = null;
            }

            if (_undo != null)
            {
                _undo.Dispose();
                _undo = null;
            }

            _menu = null;
            _options = null;
            _serialization = null;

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

            // The designer registers cut/copy/paste, align, z-order and the keyboard move and
            // resize commands in the menu service of the surface, but the runtime design surface
            // does not create one.
            _menu = new MenuCommandService(_surface);
            container.AddService(typeof(IMenuCommandService), _menu);

            // Layout options: the surface reads them through DesignerUtils. Snap lines are the
            // Visual Studio default; they are also what ControlDesigner.GetSnapLines feeds.
            _options = new WindowsFormsDesignerOptionService();
            container.AddService(typeof(DesignerOptionService), _options);
            container.AddService(typeof(IDesignerOptionService), _options);
            ApplyLayoutOptions();

            // Clipboard and undo both serialize components. The surface provides the
            // component service but not the designer-facing adapter; the undo engine is
            // created after the load, when the change service exists.
            _serialization = new CodeDomComponentSerializationService(_surface);
            container.AddService(typeof(ComponentSerializationService), _serialization);
            container.AddService(typeof(IDesignerSerializationService),
                new DesignerSerializationService(_serialization));
        }

        /// <summary>Pushes the grid preferences into the option service of the surface.</summary>
        private void ApplyLayoutOptions()
        {
            if (_options == null)
                return;

            int size = _settings.GridSize < 2 ? 2 : _settings.GridSize;
            _options.CompatibilityOptions.GridSize = new Size(size, size);
            _options.CompatibilityOptions.ShowGrid = _settings.ShowGrid;
            _options.CompatibilityOptions.SnapToGrid = _settings.SnapToGrid;
            _options.CompatibilityOptions.UseSnapLines = _settings.SnapLines;
            _options.CompatibilityOptions.UseSmartTags = _settings.SmartTags;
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
            KeepTransparencyKey(e);
            SetModified(true);
        }

        /// <summary>
        /// While the form background is transparent, changing the background color moves the
        /// transparency key with it: the two must stay equal or the new background would be
        /// painted instead of the game showing through.
        /// </summary>
        private void KeepTransparencyKey(ComponentChangedEventArgs e)
        {
            if (_changingTransparency || e == null || e.Member == null)
                return;

            Form form = e.Component as Form;
            if (form == null || !ReferenceEquals(form, RootComponent))
                return;
            if (!string.Equals(e.Member.Name, "BackColor", StringComparison.Ordinal))
                return;

            Color oldBackground = e.OldValue is Color ? (Color)e.OldValue : Color.Empty;
            Color key = form.TransparencyKey;
            if (oldBackground.IsEmpty || key.IsEmpty || key.ToArgb() != oldBackground.ToArgb())
                return;
            if (form.BackColor.ToArgb() == key.ToArgb())
                return;

            PropertyDescriptor transparencyKey = TypeDescriptor.GetProperties(form)["TransparencyKey"];
            _changingTransparency = true;
            try
            {
                SetProperty(form, transparencyKey, form.BackColor);
            }
            finally
            {
                _changingTransparency = false;
            }

            form.Invalidate(true);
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
