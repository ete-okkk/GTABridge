using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Shows the real form, as the game would run it, outside the game: a second instance of the
    /// compiled type hosted in a panel, without selection handles, snap lines or design-time
    /// values.
    /// </summary>
    /// <remarks>
    /// The design surface already runs the form constructor, but it draws the designer over it
    /// (grid, selection, snap lines) and its controls are design-owned. This preview is a clean
    /// instance: the constructor builds the form, <see cref="Sync"/> copies the current designer
    /// values over it, and the panel shows what the plugin paints. The game is not involved.
    /// <para>
    /// A form whose constructor is not design-safe throws here too; <see cref="Load"/> catches it
    /// and returns <c>false</c> with the reason in <see cref="Error"/>, so the window falls back to
    /// the design canvas instead of taking the process down.
    /// </para>
    /// <para>
    /// The preview is interactive: it is the compiled form, so its controls behave like any
    /// Windows Forms control (a tab switches with a click, a toggle toggles, a slider drags) and
    /// the plugin's handlers run, exactly as in game. A handler that expects the game can fault
    /// the designer process, so <see cref="Interactive"/> can be turned off: the form is then
    /// read-only and its mouse, wheel and keyboard messages are swallowed per control, which is
    /// what a layout check needs.
    /// </para>
    /// </remarks>
    public sealed class DesignerPreview : IDisposable
    {
        private readonly Panel _view;
        private readonly Dictionary<Control, InputBlocker> _blockers =
            new Dictionary<Control, InputBlocker>();
        private Control _root;
        private bool _interactive = true;
        private bool _disposed;

        /// <summary>
        /// Whether the preview behaves as the real form. When it is <c>true</c> (the default) the
        /// controls receive the mouse, the wheel and the keyboard and the plugin's handlers run.
        /// When it is <c>false</c> the form only paints: the input is swallowed per control and no
        /// handler runs, which keeps a handler that expects the game from running.
        /// </summary>
        public bool Interactive
        {
            get { return _interactive; }
            set
            {
                if (_interactive == value)
                    return;

                _interactive = value;
                ApplyInputMode(_root);
            }
        }

        /// <summary>Creates the preview panel (empty until <see cref="Load"/>).</summary>
        public DesignerPreview()
        {
            _view = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = SystemColors.AppWorkspace
            };
            _view.Resize += OnViewResize;
        }

        /// <summary>The panel to put in the window.</summary>
        public Control View
        {
            get { return _view; }
        }

        /// <summary>The embedded form, or <c>null</c> when nothing was loaded or the load failed.</summary>
        public Control Root
        {
            get { return _root; }
        }

        /// <summary>Whether a form is being shown.</summary>
        public bool IsLoaded
        {
            get { return _root != null && !_root.IsDisposed; }
        }

        /// <summary>Why the last <see cref="Load"/> failed, or <c>null</c> when it worked.</summary>
        public Exception Error { get; private set; }

        /// <summary>
        /// Creates a clean instance of <paramref name="formType"/> and shows it in the panel.
        /// Returns <c>false</c> when the constructor throws; <see cref="Error"/> keeps the reason
        /// and the panel stays empty.
        /// </summary>
        public bool Load(Type formType)
        {
            if (formType == null)
                throw new ArgumentNullException(nameof(formType));

            DisposeRoot();
            Error = null;

            Control created = null;
            try
            {
                object instance = Activator.CreateInstance(formType);
                created = instance as Control;
                if (created == null)
                    throw new DesignerException(formType.FullName + " is not a control, so it cannot be previewed.");

                Form form = created as Form;
                if (form != null)
                {
                    // A form is embedded as a borderless child, which is what the game shows: no
                    // title bar, no caption and no window border. TopLevel has to go first.
                    form.TopLevel = false;
                    form.FormBorderStyle = FormBorderStyle.None;
                    form.StartPosition = FormStartPosition.Manual;
                    form.ShowInTaskbar = false;
                    form.Location = Point.Empty;
                }

                _view.Controls.Add(created);
                if (form != null)
                    form.Show();

                _root = created;
                DesignerTransparency.Attach(created);
                ApplyInputMode(created);
                Center();
                return true;
            }
            catch (Exception ex)
            {
                Error = ex;
                _root = null;

                if (created != null)
                {
                    _view.Controls.Remove(created);
                    try
                    {
                        created.Dispose();
                    }
                    catch (Exception)
                    {
                        // A half-constructed form may fail while it is being released.
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Copies the current state of the design root (the values <see cref="DesignerWriter"/>
        /// would save) over the preview, so unsaved edits show at once. Controls added in the
        /// designer are created, removed ones disappear and the z-order follows.
        /// </summary>
        public void Sync(Control designRoot)
        {
            if (designRoot == null || _root == null || _root.IsDisposed)
                return;

            DesignerSnapshot snapshot = DesignerSnapshot.Capture(designRoot);
            if (snapshot.Root == null)
                return;

            Dictionary<string, List<DesignerComponent>> children =
                new Dictionary<string, List<DesignerComponent>>(StringComparer.Ordinal);
            foreach (DesignerComponent component in snapshot.Components)
            {
                if (component.IsRoot || component.ParentKey == null)
                    continue;

                List<DesignerComponent> list;
                if (!children.TryGetValue(component.ParentKey, out list))
                {
                    list = new List<DesignerComponent>();
                    children.Add(component.ParentKey, list);
                }

                list.Add(component);
            }

            foreach (List<DesignerComponent> list in children.Values)
                list.Sort((left, right) => left.Index.CompareTo(right.Index));

            SyncComponent(snapshot.Root, _root, children);

            // ClientSize is not a browsable property in Control, but the snapshot carries it for
            // the root, so SyncComponent already applies it; the explicit check keeps the preview
            // in step even if that value could not be set above.
            if (_root.ClientSize != designRoot.ClientSize)
                _root.ClientSize = designRoot.ClientSize;

            ApplyInputMode(_root);
            Center();
        }

        /// <summary>Releases the form and stops watching its controls.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _view.Resize -= OnViewResize;
            DisposeRoot();
            _view.Dispose();
        }

        private void DisposeRoot()
        {
            DetachBlockers();

            Control root = _root;
            _root = null;
            if (root == null)
                return;

            DesignerTransparency.Detach(root);
            _view.Controls.Remove(root);
            if (root.IsDisposed)
                return;

            try
            {
                root.Dispose();
            }
            catch (Exception)
            {
                // The panel is going away anyway.
            }
        }

        private void SyncComponent(DesignerComponent component, Control target,
            Dictionary<string, List<DesignerComponent>> children)
        {
            ApplyValues(component, target);

            List<DesignerComponent> designChildren;
            if (!children.TryGetValue(component.Key, out designChildren))
                designChildren = new List<DesignerComponent>();

            // Pair the fresh instance's controls with the design ones. The names match for
            // designer-created controls; a control created by the form constructor may have no
            // name (or share it), so type and position are the fallback. The key is stamped on
            // the preview control so later syncs are unambiguous.
            HashSet<Control> used = new HashSet<Control>();
            List<Control> matches = new List<Control>(designChildren.Count);
            foreach (DesignerComponent child in designChildren)
            {
                Control match = FindDirect(target, child, used);
                if (match != null)
                    used.Add(match);

                matches.Add(match);
            }

            // Drop what the designer removed.
            for (int i = target.Controls.Count - 1; i >= 0; i--)
            {
                Control existing = target.Controls[i];
                if (used.Contains(existing))
                    continue;

                target.Controls.RemoveAt(i);
                existing.Dispose();
            }

            // Update what is there and create what is new.
            for (int i = 0; i < designChildren.Count; i++)
            {
                DesignerComponent child = designChildren[i];
                Control control = matches[i];

                if (control != null &&
                    !string.Equals(control.GetType().FullName, child.TypeName, StringComparison.Ordinal))
                {
                    target.Controls.Remove(control);
                    control.Dispose();
                    control = null;
                }

                if (control == null)
                {
                    control = CreateControl(child);
                    if (control == null)
                        continue;

                    target.Controls.Add(control);
                }

                control.Name = child.Key;
                SyncComponent(child, control, children);
            }

            // Controls[0] is the front-most control; the snapshot index is the z-order.
            for (int i = 0; i < designChildren.Count; i++)
            {
                Control control = FindDirect(target, designChildren[i], new HashSet<Control>());
                if (control != null)
                    target.Controls.SetChildIndex(control, i);
            }
        }

        private static Control CreateControl(DesignerComponent component)
        {
            Control design = component.Control;
            if (design == null)
                return null;

            try
            {
                Control control = Activator.CreateInstance(design.GetType()) as Control;
                if (control == null)
                    return null;

                control.Name = component.Key;
                return control;
            }
            catch (Exception)
            {
                // A control with no parameterless constructor cannot be rebuilt for the preview.
                return null;
            }
        }

        private static void ApplyValues(DesignerComponent component, Control target)
        {
            PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(target);
            foreach (KeyValuePair<string, object> pair in component.Values)
            {
                if (string.Equals(pair.Key, "Name", StringComparison.Ordinal))
                    continue;
                if (component.IsRoot && IsRootWindowState(pair.Key))
                    continue;

                PropertyDescriptor property = properties[pair.Key];
                if (property == null || property.IsReadOnly)
                    continue;

                try
                {
                    object current = property.GetValue(target);
                    if (ValuesEqual(current, pair.Value))
                        continue;

                    property.SetValue(target, pair.Value);
                }
                catch (Exception)
                {
                    // A value that does not fit the fresh instance keeps its constructor value.
                }
            }
        }

        /// <summary>
        /// Window state of the root is not copied: the preview is a borderless child, so
        /// <c>Visible</c> or <c>WindowState</c> from the design surface would hide or resize it.
        /// </summary>
        private static bool IsRootWindowState(string property)
        {
            return string.Equals(property, "Visible", StringComparison.Ordinal) ||
                   string.Equals(property, "WindowState", StringComparison.Ordinal) ||
                   string.Equals(property, "StartPosition", StringComparison.Ordinal) ||
                   string.Equals(property, "FormBorderStyle", StringComparison.Ordinal) ||
                   string.Equals(property, "TopMost", StringComparison.Ordinal) ||
                   string.Equals(property, "ShowInTaskbar", StringComparison.Ordinal) ||
                   string.Equals(property, "IsMdiContainer", StringComparison.Ordinal) ||
                   string.Equals(property, "MdiParent", StringComparison.Ordinal);
        }

        private static bool ValuesEqual(object left, object right)
        {
            if (ReferenceEquals(left, right))
                return true;
            if (left == null || right == null)
                return false;

            Array leftArray = left as Array;
            Array rightArray = right as Array;
            if (leftArray != null || rightArray != null)
            {
                if (leftArray == null || rightArray == null || leftArray.Length != rightArray.Length)
                    return false;

                for (int i = 0; i < leftArray.Length; i++)
                {
                    if (!ValuesEqual(leftArray.GetValue(i), rightArray.GetValue(i)))
                        return false;
                }

                return true;
            }

            return left.Equals(right);
        }

        private static Control FindDirect(Control parent, DesignerComponent component,
            HashSet<Control> used)
        {
            // A designer-created control carries the key as its name.
            foreach (Control child in parent.Controls)
            {
                if (!used.Contains(child) &&
                    string.Equals(NameOf(child), component.Key, StringComparison.Ordinal))
                    return child;
            }

            // A control created by the form constructor may have no name: same type and position.
            if (component.Index >= 0 && component.Index < parent.Controls.Count)
            {
                Control at = parent.Controls[component.Index];
                if (!used.Contains(at) &&
                    string.Equals(at.GetType().FullName, component.TypeName, StringComparison.Ordinal))
                    return at;
            }

            // Last resort: the first unused control of the same type.
            foreach (Control child in parent.Controls)
            {
                if (!used.Contains(child) &&
                    string.Equals(child.GetType().FullName, component.TypeName, StringComparison.Ordinal))
                    return child;
            }

            return null;
        }

        private static string NameOf(Control control)
        {
            if (!string.IsNullOrEmpty(control.Name))
                return control.Name;
            if (control.Site != null && !string.IsNullOrEmpty(control.Site.Name))
                return control.Site.Name;
            return control.GetType().Name;
        }

        private void Center()
        {
            Control root = _root;
            if (root == null)
                return;

            Size area = _view.ClientSize;
            int x = Math.Max(8, (area.Width - root.Width) / 2);
            int y = Math.Max(8, (area.Height - root.Height) / 2);
            root.Location = new Point(x, y);
        }

        private void OnViewResize(object sender, EventArgs e)
        {
            Center();
        }

        /// <summary>
        /// Shows or swallows the input of the preview according to <see cref="Interactive"/>.
        /// A read-only preview still paints the real form, but no handler runs.
        /// </summary>
        private void ApplyInputMode(Control root)
        {
            if (root == null || _disposed)
                return;

            if (_interactive)
                DetachBlockers();
            else
                BlockInput(root);
        }

        private void DetachBlockers()
        {
            foreach (KeyValuePair<Control, InputBlocker> pair in _blockers)
            {
                pair.Key.ControlAdded -= OnPreviewControlAdded;
                pair.Value.Detach();
            }

            _blockers.Clear();
        }

        private void BlockInput(Control control)
        {
            if (control == null || _disposed)
                return;

            if (!_blockers.ContainsKey(control))
            {
                _blockers.Add(control, new InputBlocker(control));
                control.ControlAdded += OnPreviewControlAdded;
            }

            foreach (Control child in control.Controls)
                BlockInput(child);
        }

        private void OnPreviewControlAdded(object sender, ControlEventArgs e)
        {
            if (e != null)
                BlockInput(e.Control);
        }

        /// <summary>
        /// Swallows the input of one control for a read-only preview: the form paints the real
        /// layout, but a click does not run a handler that may expect the game.
        /// </summary>
        private sealed class InputBlocker : NativeWindow
        {
            private const int WmKeyDown = 0x0100;
            private const int WmKeyUp = 0x0101;
            private const int WmChar = 0x0102;
            private const int WmSysKeyDown = 0x0104;
            private const int WmSysKeyUp = 0x0105;
            private const int WmSysChar = 0x0106;
            private const int WmSysCommand = 0x0112;
            private const int WmLButtonDown = 0x0201;
            private const int WmLButtonUp = 0x0202;
            private const int WmLButtonDblClk = 0x0203;
            private const int WmRButtonDown = 0x0204;
            private const int WmRButtonUp = 0x0205;
            private const int WmRButtonDblClk = 0x0206;
            private const int WmMButtonDown = 0x0207;
            private const int WmMButtonUp = 0x0208;
            private const int WmMButtonDblClk = 0x0209;
            private const int WmMouseWheel = 0x020A;
            private const int WmMouseHWheel = 0x020E;
            private const int WmNcLButtonDown = 0x00A1;
            private const int WmNcLButtonUp = 0x00A2;
            private const int WmNcLButtonDblClk = 0x00A3;
            private const int WmNcRButtonDown = 0x00A4;
            private const int WmNcRButtonUp = 0x00A5;
            private const int WmNcRButtonDblClk = 0x00A6;

            private readonly Control _control;

            public InputBlocker(Control control)
            {
                _control = control;
                control.HandleCreated += OnHandleCreated;
                control.HandleDestroyed += OnHandleDestroyed;
                Attach();
            }

            public void Detach()
            {
                _control.HandleCreated -= OnHandleCreated;
                _control.HandleDestroyed -= OnHandleDestroyed;
                Release();
            }

            protected override void WndProc(ref Message m)
            {
                if (IsBlocked(m.Msg))
                {
                    m.Result = IntPtr.Zero;
                    return;
                }

                base.WndProc(ref m);
            }

            private static bool IsBlocked(int message)
            {
                switch (message)
                {
                    case WmKeyDown:
                    case WmKeyUp:
                    case WmChar:
                    case WmSysKeyDown:
                    case WmSysKeyUp:
                    case WmSysChar:
                    case WmSysCommand:
                    case WmLButtonDown:
                    case WmLButtonUp:
                    case WmLButtonDblClk:
                    case WmRButtonDown:
                    case WmRButtonUp:
                    case WmRButtonDblClk:
                    case WmMButtonDown:
                    case WmMButtonUp:
                    case WmMButtonDblClk:
                    case WmMouseWheel:
                    case WmMouseHWheel:
                    case WmNcLButtonDown:
                    case WmNcLButtonUp:
                    case WmNcLButtonDblClk:
                    case WmNcRButtonDown:
                    case WmNcRButtonUp:
                    case WmNcRButtonDblClk:
                        return true;
                    default:
                        return false;
                }
            }

            private void OnHandleCreated(object sender, EventArgs e)
            {
                Attach();
            }

            private void OnHandleDestroyed(object sender, EventArgs e)
            {
                Release();
            }

            private void Attach()
            {
                if (Handle != IntPtr.Zero || !_control.IsHandleCreated)
                    return;

                IntPtr handle = _control.Handle;
                if (handle != IntPtr.Zero)
                    AssignHandle(handle);
            }

            private void Release()
            {
                if (Handle != IntPtr.Zero)
                    ReleaseHandle();
            }
        }
    }
}
