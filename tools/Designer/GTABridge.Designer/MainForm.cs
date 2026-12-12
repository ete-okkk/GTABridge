using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Design;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using GTABridge.Designer.Core;

namespace GTABridge.Designer
{
    /// <summary>
    /// The designer window: toolbox on the left, canvas in the middle, properties on the right.
    /// The heavy work (build, assembly resolution, design surface) lives in
    /// <see cref="GTABridge.Designer.Core"/>; this class only arranges it.
    /// </summary>
    internal sealed class MainForm : Form
    {
        private static readonly string[] IgnoredToolboxAssemblies =
        {
            "GTABridge", "EasyHook", "EasyHook32", "EasyHook32Svc", "EasyLoad32"
        };

        private readonly DesignerOptions _options;
        private readonly ProjectHost _projectHost = new ProjectHost();

        private DesignerSettings _settings;
        private string _projectPath;
        private string _formPath;
        private DesignerToolbox _toolbox;
        private DesignHost _designHost;
        private DesignerPreview _preview;
        private bool _previewMode;
        private bool _previewInteractive = true;
        private DesignerPropertyGrid _propertyGrid;
        private AssemblyResolver _resolver;
        private AssemblyShadow _shadow;
        private ProjectOutput _output;
        private bool _building;
        private Exception _eventWiringError;

        private Button _openButton;
        private Button _newFormButton;
        private Button _buildButton;
        private Button _saveButton;
        private Button _previewButton;
        private Label _targetLabel;
        private TreeView _toolboxTree;
        private Label _toolboxTitle;
        private Panel _canvas;
        private Label _hint;
        private PropertyGrid _properties;
        private SplitContainer _outer;
        private SplitContainer _inner;
        private ToolStripStatusLabel _status;
        private MenuStrip _menu;
        private ToolStripMenuItem _undoItem;
        private ToolStripMenuItem _redoItem;
        private ToolStripMenuItem _controlMenu;
        private ToolStripMenuItem _previewHandlersItem;
        private ToolStripMenuItem _transparentItem;
        private ContextMenuStrip _designMenu;
        private readonly List<ToolStripMenuItem> _commandItems = new List<ToolStripMenuItem>();

        public MainForm(DesignerOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            _options = options;
            _settings = DesignerSettings.Load(DesignerSettings.GetDefaultPath());
            _previewInteractive = _settings.RunHandlersInPreview;
            _projectPath = options.ProjectPath;
            _formPath = options.FormPath;
            BuildLayout();
            UpdateTitle();
        }

        private void BuildLayout()
        {
            SuspendLayout();

            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(246, 246, 246);
            ClientSize = new Size(1080, 660);
            MinimumSize = new Size(820, 520);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Text = ProgramInfo.Title;

            _menu = BuildMenu();
            MainMenuStrip = _menu;

            Panel toolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.FromArgb(250, 250, 250),
                Padding = new Padding(8, 7, 8, 7)
            };

            _openButton = new Button { Text = "Open...", Location = new Point(8, 8), Size = new Size(84, 28) };
            _openButton.Click += Open_Click;

            _newFormButton = new Button { Text = "New form", Location = new Point(100, 8), Size = new Size(84, 28) };
            _newFormButton.Click += NewForm_Click;

            _buildButton = new Button { Text = "Build", Location = new Point(192, 8), Size = new Size(84, 28) };
            _buildButton.Click += Build_Click;

            _saveButton = new Button { Text = "Save", Location = new Point(284, 8), Size = new Size(84, 28), Enabled = false };
            _saveButton.Click += Save_Click;

            _previewButton = new Button { Text = "Preview", Location = new Point(376, 8), Size = new Size(84, 28), Enabled = false };
            _previewButton.Click += Preview_Click;

            _targetLabel = new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(468, 13),
                Size = new Size(600, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.FromArgb(80, 80, 80),
                Text = _options.HasTarget ? _options.ProjectPath : "No project: use Open... or --project/--form."
            };

            toolbar.Controls.Add(_openButton);
            toolbar.Controls.Add(_newFormButton);
            toolbar.Controls.Add(_buildButton);
            toolbar.Controls.Add(_saveButton);
            toolbar.Controls.Add(_previewButton);
            toolbar.Controls.Add(_targetLabel);

            _toolboxTree = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = false,
                BorderStyle = BorderStyle.None
            };
            _toolboxTree.NodeMouseDoubleClick += Toolbox_NodeMouseDoubleClick;

            Panel toolboxPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 6, 6, 6) };
            _toolboxTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Text = "Toolbox",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            toolboxPanel.Controls.Add(_toolboxTree);
            toolboxPanel.Controls.Add(_toolboxTitle);

            _canvas = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(190, 195, 200),
                Padding = new Padding(0)
            };

            _hint = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(70, 70, 70),
                Text = "Open a GTABridge plugin project to design its form.\r\n\r\n" +
                       "GTABridge.Designer.exe --project <mod.csproj> --form <Form.Designer.cs>"
            };
            _canvas.Controls.Add(_hint);

            _properties = new PropertyGrid
            {
                Dock = DockStyle.Fill,
                ToolbarVisible = true,
                HelpVisible = true,
                PropertySort = _settings.PropertySort == DesignerPropertySort.Alphabetical
                    ? PropertySort.Alphabetical
                    : PropertySort.Categorized,
                CommandsVisibleIfAvailable = true
            };

            _inner = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel2,
                Size = new Size(960, 620),
                SplitterWidth = 5
            };
            // Minimums after Size: on the default 150 px control they would throw.
            _inner.Panel1MinSize = 240;
            _inner.Panel2MinSize = 220;
            _inner.Panel1.Controls.Add(_canvas);
            _inner.Panel2.Controls.Add(_properties);

            _outer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                FixedPanel = FixedPanel.Panel1,
                Size = new Size(1080, 620),
                SplitterWidth = 5
            };
            _outer.Panel1MinSize = 150;
            _outer.Panel2MinSize = 400;
            _outer.Panel1.Controls.Add(toolboxPanel);
            _outer.Panel2.Controls.Add(_inner);

            StatusStrip statusStrip = new StatusStrip { SizingGrip = true };
            _status = new ToolStripStatusLabel
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Ready."
            };
            ToolStripStatusLabel bits = new ToolStripStatusLabel
            {
                Text = (IntPtr.Size * 8) + "-bit" + (IntPtr.Size == 4 ? " (x86)" : " (x64!)"),
                ForeColor = IntPtr.Size == 4 ? SystemColors.ControlText : Color.Firebrick
            };
            statusStrip.Items.Add(_status);
            statusStrip.Items.Add(bits);

            Controls.Add(_outer);
            Controls.Add(toolbar);
            Controls.Add(_menu);
            Controls.Add(statusStrip);

            ResumeLayout(false);
            PerformLayout();
        }

        private MenuStrip BuildMenu()
        {
            MenuStrip menu = new MenuStrip
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(250, 250, 250)
            };

            ToolStripMenuItem file = new ToolStripMenuItem("&File");
            file.DropDownItems.Add(TextItem("New form...", Keys.Control | Keys.N, NewForm_Click));
            file.DropDownItems.Add(TextItem("Open...", Keys.Control | Keys.O, Open_Click));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(TextItem("Save", Keys.Control | Keys.S, Save_Click));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(TextItem("Settings...", Keys.Control | Keys.Oemcomma, Settings_Click));
            file.DropDownItems.Add(TextItem("Fonts folder...", Keys.None, FontsFolder_Click));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(TextItem("Exit", Keys.None, delegate { Close(); }));
            menu.Items.Add(file);

            ToolStripMenuItem edit = new ToolStripMenuItem("&Edit");
            _undoItem = TextItem("Undo", Keys.Control | Keys.Z, delegate { ExecuteUndo(); });
            _redoItem = TextItem("Redo", Keys.Control | Keys.Y, delegate { ExecuteRedo(); });
            _undoItem.Enabled = false;
            _redoItem.Enabled = false;
            edit.DropDownItems.Add(_undoItem);
            edit.DropDownItems.Add(_redoItem);
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(CommandItem("Cut", StandardCommands.Cut, "Ctrl+X"));
            edit.DropDownItems.Add(CommandItem("Copy", StandardCommands.Copy, "Ctrl+C"));
            edit.DropDownItems.Add(CommandItem("Paste", StandardCommands.Paste, "Ctrl+V"));
            edit.DropDownItems.Add(CommandItem("Delete", StandardCommands.Delete, "Del"));
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(CommandItem("Select All", StandardCommands.SelectAll, "Ctrl+A"));
            menu.Items.Add(edit);

            ToolStripMenuItem format = new ToolStripMenuItem("F&ormat");

            ToolStripMenuItem align = new ToolStripMenuItem("Align");
            align.DropDownItems.Add(CommandItem("Left", StandardCommands.AlignLeft));
            align.DropDownItems.Add(CommandItem("Right", StandardCommands.AlignRight));
            align.DropDownItems.Add(CommandItem("Top", StandardCommands.AlignTop));
            align.DropDownItems.Add(CommandItem("Bottom", StandardCommands.AlignBottom));
            align.DropDownItems.Add(CommandItem("Horizontal Centers", StandardCommands.AlignHorizontalCenters));
            align.DropDownItems.Add(CommandItem("Vertical Centers", StandardCommands.AlignVerticalCenters));
            format.DropDownItems.Add(align);

            ToolStripMenuItem size = new ToolStripMenuItem("Make Same Size");
            size.DropDownItems.Add(CommandItem("Width", StandardCommands.SizeToControlWidth));
            size.DropDownItems.Add(CommandItem("Height", StandardCommands.SizeToControlHeight));
            size.DropDownItems.Add(CommandItem("Both", StandardCommands.SizeToControl));
            format.DropDownItems.Add(size);

            format.DropDownItems.Add(CommandItem("Size to Grid", StandardCommands.SizeToGrid));

            ToolStripMenuItem center = new ToolStripMenuItem("Center in Form");
            center.DropDownItems.Add(CommandItem("Horizontally", StandardCommands.CenterHorizontally));
            center.DropDownItems.Add(CommandItem("Vertically", StandardCommands.CenterVertically));
            format.DropDownItems.Add(center);

            ToolStripMenuItem spacing = new ToolStripMenuItem("Spacing");
            spacing.DropDownItems.Add(CommandItem("Make Equal Horizontally", StandardCommands.HorizSpaceMakeEqual));
            spacing.DropDownItems.Add(CommandItem("Make Equal Vertically", StandardCommands.VertSpaceMakeEqual));
            spacing.DropDownItems.Add(CommandItem("Increase Horizontally", StandardCommands.HorizSpaceIncrease));
            spacing.DropDownItems.Add(CommandItem("Increase Vertically", StandardCommands.VertSpaceIncrease));
            spacing.DropDownItems.Add(CommandItem("Decrease Horizontally", StandardCommands.HorizSpaceDecrease));
            spacing.DropDownItems.Add(CommandItem("Decrease Vertically", StandardCommands.VertSpaceDecrease));
            format.DropDownItems.Add(spacing);

            format.DropDownItems.Add(new ToolStripSeparator());
            format.DropDownItems.Add(CommandItem("Bring to Front", StandardCommands.BringToFront));
            format.DropDownItems.Add(CommandItem("Send to Back", StandardCommands.SendToBack));
            format.DropDownItems.Add(new ToolStripSeparator());
            format.DropDownItems.Add(CommandItem("Lock Controls", StandardCommands.LockControls));
            format.DropDownItems.Add(CommandItem("Tab Order", StandardCommands.TabOrder));
            menu.Items.Add(format);

            // Designer verbs and modal property editors of the selected control. This is where
            // "Add page"/"Remove page" of UiTabControl live: the runtime PropertyGrid of this
            // host does not draw its command links, and the verbs must be reachable.
            _controlMenu = new ToolStripMenuItem("&Control");
            _controlMenu.DropDownOpening += delegate { PopulateDesignerActions(_controlMenu.DropDownItems); };
            menu.Items.Add(_controlMenu);

            ToolStripMenuItem view = new ToolStripMenuItem("&View");
            view.DropDownItems.Add(TextItem("Preview", Keys.F5, Preview_Click));
            view.DropDownItems.Add(new ToolStripSeparator());
            _previewHandlersItem = new ToolStripMenuItem("Run handlers in preview")
            {
                Checked = _previewInteractive,
                CheckOnClick = true
            };
            _previewHandlersItem.CheckedChanged += PreviewHandlers_CheckedChanged;
            view.DropDownItems.Add(_previewHandlersItem);
            menu.Items.Add(view);

            // Window-wide options of the form: the transparent background is a form property
            // (TransparencyKey), but WinForms rejects Color.Transparent in a top-level window, so
            // it gets a menu that sets up the color key and keeps the canvas honest.
            ToolStripMenuItem window = new ToolStripMenuItem("&Window");
            window.DropDownOpening += delegate { RefreshWindowMenu(); };
            _transparentItem = new ToolStripMenuItem("Transparent background");
            _transparentItem.Click += TransparentBackground_Click;
            window.DropDownItems.Add(_transparentItem);
            menu.Items.Add(window);

            return menu;
        }

        private void RefreshWindowMenu()
        {
            bool hasForm = _designHost != null && _designHost.RootComponent is Form;
            _transparentItem.Enabled = hasForm;
            _transparentItem.Checked = hasForm && _designHost.IsTransparentBackground;
        }

        private void TransparentBackground_Click(object sender, EventArgs e)
        {
            if (_designHost == null || !(_designHost.RootComponent is Form))
                return;

            try
            {
                bool enable = !_designHost.IsTransparentBackground;
                _designHost.SetTransparentBackground(enable);
                SetStatus(enable
                    ? "Transparent background: save to write TransparencyKey."
                    : "Background painted again: save to write the change.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static ToolStripMenuItem TextItem(string text, Keys shortcut, EventHandler click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            if (shortcut != Keys.None)
                item.ShortcutKeyDisplayString = new KeysConverter().ConvertToString(shortcut);
            item.Click += click;
            return item;
        }

        private ToolStripMenuItem CommandItem(string text, CommandID command, string shortcut = null)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text) { Tag = command, Enabled = false };
            if (!string.IsNullOrEmpty(shortcut))
                item.ShortcutKeyDisplayString = shortcut;
            item.Click += Command_Click;
            _commandItems.Add(item);
            return item;
        }

        private void Command_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            if (item != null)
                Execute(item.Tag as CommandID);
        }

        private void Execute(CommandID command)
        {
            if (command == null || _designHost == null || _designHost.Commands == null)
                return;

            try
            {
                _designHost.Commands.Invoke(command);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            UpdateCommandStates();
        }

        private void ExecuteUndo()
        {
            if (_designHost == null || _designHost.Commands == null)
                return;

            _designHost.Commands.Undo();
            UpdateCommandStates();
        }

        private void ExecuteRedo()
        {
            if (_designHost == null || _designHost.Commands == null)
                return;

            _designHost.Commands.Redo();
            UpdateCommandStates();
        }

        /// <summary>
        /// Fills a menu with the designer verbs of the selected control and the properties that
        /// open a modal editor (for example <c>UiTabControl.TabPages</c>). The runtime
        /// <see cref="PropertyGrid"/> of this host does not paint its command links, so this is
        /// the discoverable path for "Add page"/"Remove page" and the page list.
        /// </summary>
        private void PopulateDesignerActions(ToolStripItemCollection items)
        {
            items.Clear();

            if (_designHost == null || _designHost.Host == null || _designHost.Selection == null)
            {
                items.Add(new ToolStripMenuItem("No form loaded") { Enabled = false });
                return;
            }

            IComponent selected = _designHost.Selection.PrimarySelection as IComponent;
            if (selected == null)
                selected = _designHost.RootComponent;
            if (selected == null)
            {
                items.Add(new ToolStripMenuItem("No selection") { Enabled = false });
                return;
            }

            int count = 0;
            IDesigner designer = _designHost.Host.GetDesigner(selected);
            if (designer != null && designer.Verbs != null)
            {
                foreach (DesignerVerb verb in designer.Verbs)
                {
                    if (verb == null)
                        continue;

                    DesignerVerb captured = verb;
                    ToolStripMenuItem item = new ToolStripMenuItem(verb.Text) { Enabled = verb.Enabled };
                    item.Click += delegate { InvokeDesignerVerb(captured); };
                    items.Add(item);
                    count++;
                }
            }

            foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(selected))
            {
                if (!property.IsBrowsable)
                    continue;

                UITypeEditor editor = property.GetEditor(typeof(UITypeEditor)) as UITypeEditor;
                if (editor == null || editor.GetEditStyle(null) != UITypeEditorEditStyle.Modal)
                    continue;

                // The standard pickers are already reachable from the property grid and would
                // bury the verbs. The menu keeps the collection editors (TabPages, Items, ...).
                string editorName = editor.GetType().Name;
                if (string.Equals(editorName, "FontEditor", StringComparison.Ordinal) ||
                    string.Equals(editorName, "ImageEditor", StringComparison.Ordinal) ||
                    string.Equals(editorName, "CursorEditor", StringComparison.Ordinal))
                    continue;

                PropertyDescriptor captured = property;
                ToolStripMenuItem item = new ToolStripMenuItem(property.DisplayName + "...");
                item.Click += delegate { InvokePropertyEditor(selected, captured); };
                items.Add(item);
                count++;
            }

            if (count == 0)
            {
                Control control = selected as Control;
                string name = control != null && !string.IsNullOrEmpty(control.Name)
                    ? control.Name
                    : selected.GetType().Name;
                items.Add(new ToolStripMenuItem("No actions for " + name) { Enabled = false });
            }
        }

        private void InvokeDesignerVerb(DesignerVerb verb)
        {
            if (verb == null)
                return;

            try
            {
                verb.Invoke();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            RefreshAfterDesignerAction();
        }

        private void InvokePropertyEditor(object selected, PropertyDescriptor property)
        {
            if (_designHost == null)
                return;

            UITypeEditor editor = property.GetEditor(typeof(UITypeEditor)) as UITypeEditor;
            if (editor == null)
                return;

            try
            {
                object value = property.GetValue(selected);
                editor.EditValue(new SelectionContext(selected), _designHost.Surface, value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            RefreshAfterDesignerAction();
        }

        private void RefreshAfterDesignerAction()
        {
            if (_propertyGrid != null)
                _propertyGrid.RefreshSelection();

            UpdateCommandStates();
            UpdateSelectionStatus();

            if (_designHost != null && _designHost.View != null)
                _designHost.View.Focus();
        }

        /// <summary>Puts the designer actions menu on the canvas and on every control in it.</summary>
        private void AttachDesignContextMenu(Control control)
        {
            if (control == null)
                return;

            if (_designMenu != null && control.ContextMenuStrip == null)
                control.ContextMenuStrip = _designMenu;

            control.ControlAdded -= ControlAddedForContextMenu;
            control.ControlAdded += ControlAddedForContextMenu;

            foreach (Control child in control.Controls)
                AttachDesignContextMenu(child);
        }

        private void ControlAddedForContextMenu(object sender, ControlEventArgs e)
        {
            AttachDesignContextMenu(e.Control);
        }

        /// <summary>
        /// Minimal <see cref="ITypeDescriptorContext"/> for the property editors that the host
        /// invokes from the menu: the editor only needs the selected instance and the services.
        /// </summary>
        private sealed class SelectionContext : ITypeDescriptorContext
        {
            private readonly object _instance;

            public SelectionContext(object instance)
            {
                _instance = instance;
            }

            public IContainer Container
            {
                get { return null; }
            }

            public object Instance
            {
                get { return _instance; }
            }

            public PropertyDescriptor PropertyDescriptor
            {
                get { return null; }
            }

            public bool OnComponentChanging()
            {
                return true;
            }

            public void OnComponentChanged()
            {
            }

            public object GetService(Type serviceType)
            {
                return null;
            }
        }

        private void UpdateCommandStates()
        {
            bool ready = _designHost != null && _designHost.Commands != null;

            if (_undoItem != null)
                _undoItem.Enabled = ready && _designHost.Commands.CanUndo;
            if (_redoItem != null)
                _redoItem.Enabled = ready && _designHost.Commands.CanRedo;

            foreach (ToolStripMenuItem item in _commandItems)
            {
                CommandID command = item.Tag as CommandID;
                item.Enabled = ready && command != null && _designHost.Commands.CanInvoke(command);
            }
        }

        private void OnCommandsChanged(object sender, EventArgs e)
        {
            UpdateCommandStates();
            UpdateSelectionStatus();
        }

        private void UpdateSelectionStatus()
        {
            if (_designHost == null || _designHost.Selection == null)
                return;

            IComponent selected = _designHost.Selection.PrimarySelection as IComponent;
            Control control = selected as Control;
            if (control != null && !(control is Form))
            {
                string name = string.IsNullOrEmpty(control.Name)
                    ? control.GetType().Name
                    : control.Name;
                SetStatus("Selected " + name + " · (" + control.Left + ", " + control.Top + ") · " +
                          control.Width + "×" + control.Height);
            }
            else if (selected != null)
            {
                SetStatus("Selected " + selected.GetType().Name);
            }
            else
            {
                SetStatus("Ready.");
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            try
            {
                int outerDistance = Math.Min(210, _outer.Width - _outer.Panel2MinSize - _outer.SplitterWidth);
                if (outerDistance >= _outer.Panel1MinSize)
                    _outer.SplitterDistance = outerDistance;

                int innerDistance = Math.Max(_inner.Panel1MinSize, _inner.Width - 320);
                innerDistance = Math.Min(innerDistance, _inner.Width - _inner.Panel2MinSize - _inner.SplitterWidth);
                if (innerDistance >= _inner.Panel1MinSize)
                    _inner.SplitterDistance = innerDistance;
            }
            catch (InvalidOperationException)
            {
                // The window is too small for the requested distances; the defaults are fine.
            }

            // Also here for a window built without Program.Main (the GUI checks do that).
            DesignerFonts.Register();

            RestoreWindowLayout();
            UpdateButtons();
            UpdateCommandStates();

            if (_options.HasNewForm)
                CreateInitialForm();
            else if (_options.HasTarget)
                StartBuild();
        }

        /// <summary>
        /// <c>--new-form</c>: writes the pair before the first build, so opening it is the same as
        /// opening any other designer file.
        /// </summary>
        private void CreateInitialForm()
        {
            try
            {
                FormScaffoldResult result = DesignerFormScaffold.Create(
                    _options.ProjectPath, _options.NewFormFolder, _options.NewFormName);
                SetTarget(result.ProjectPath, result.DesignerPath);
            }
            catch (Exception ex)
            {
                SetStatus("Could not create the form.");
                MessageBox.Show(this, ex.Message, ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_settings.ConfirmSaveOnClose && _designHost != null && _designHost.IsModified &&
                e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult result = MessageBox.Show(this,
                    "Save the changes to " + Path.GetFileName(_formPath) + "?",
                    ProgramInfo.Title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

                if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    return;
                }

                if (result == DialogResult.Yes)
                {
                    Save_Click(this, EventArgs.Empty);
                    if (_designHost.IsModified)
                    {
                        e.Cancel = true;
                        return;
                    }
                }
            }

            base.OnFormClosing(e);

            // The layout is captured before disposing the containers: after that the splitters
            // no longer exist, and the next session would start with the default window.
            CaptureWindowLayout();
            SaveSettings();

            if (_preview != null)
            {
                _preview.Dispose();
                _preview = null;
            }

            if (_propertyGrid != null)
            {
                _propertyGrid.Dispose();
                _propertyGrid = null;
            }

            if (_designHost != null)
            {
                _designHost.Modified -= OnModified;
                if (_designHost.Commands != null)
                    _designHost.Commands.Changed -= OnCommandsChanged;
                if (_designHost.Events != null)
                    _designHost.Events.Applied -= OnEventApplied;
                _designHost.Dispose();
                _designHost = null;
            }

            if (_resolver != null)
            {
                _resolver.Dispose();
                _resolver = null;
            }

            if (_shadow != null)
            {
                _shadow.Dispose();
                _shadow = null;
            }
        }

        private void NewForm_Click(object sender, EventArgs e)
        {
            if (_building)
                return;

            using (NewFormForm dialog = new NewFormForm(_projectPath))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    FormScaffoldResult result = DesignerFormScaffold.Create(
                        dialog.ProjectPath, dialog.Directory, dialog.FormName);

                    if (_designHost != null)
                    {
                        // Assemblies cannot be unloaded, so this window keeps designing the form
                        // it already has. The pair is on disk and opens in the next session.
                        MessageBox.Show(this,
                            "Created:" + Environment.NewLine + result.CodePath + Environment.NewLine +
                            result.DesignerPath + Environment.NewLine + Environment.NewLine +
                            "This window is already designing " + Path.GetFileName(_formPath) +
                            ". Restart the designer to open the new form.",
                            ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    SetTarget(result.ProjectPath, result.DesignerPath);
                }
                catch (Exception ex)
                {
                    SetStatus("Could not create the form.");
                    MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Open_Click(object sender, EventArgs e)
        {
            if (_building)
                return;

            using (OpenFileDialog projectDialog = new OpenFileDialog())
            {
                projectDialog.Title = "Open a GTABridge plugin project";
                projectDialog.Filter = "C# project (*.csproj)|*.csproj";
                if (projectDialog.ShowDialog(this) != DialogResult.OK)
                    return;

                using (OpenFileDialog formDialog = new OpenFileDialog())
                {
                    formDialog.Title = "Open the form to design";
                    formDialog.Filter = "Designer file (*.Designer.cs)|*.Designer.cs";
                    formDialog.InitialDirectory = Path.GetDirectoryName(projectDialog.FileName);
                    if (formDialog.ShowDialog(this) != DialogResult.OK)
                        return;

                    SetTarget(projectDialog.FileName, formDialog.FileName);
                }
            }
        }

        private void SetTarget(string projectPath, string formPath)
        {
            _projectPath = projectPath;
            _formPath = formPath;
            _targetLabel.Text = projectPath;
            UpdateTitle();
            StartBuild();
        }

        private void Build_Click(object sender, EventArgs e)
        {
            if (_designHost != null)
            {
                SetStatus("A form is already loaded. Restart the designer to load a new build.");
                return;
            }

            StartBuild();
        }

        private void Save_Click(object sender, EventArgs e)
        {
            if (_building || _designHost == null || string.IsNullOrEmpty(_formPath))
                return;

            try
            {
                _designHost.Save(_formPath);
                SetStatus("Saved " + Path.GetFileName(_formPath) + ".");
                UpdateTitle();
            }
            catch (DesignerException ex)
            {
                SetStatus("Could not save.");
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                SetStatus("Could not save.");
                MessageBox.Show(this, ex.ToString(), ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Settings_Click(object sender, EventArgs e)
        {
            OpenSettings();
        }

        /// <summary>
        /// Opens the designer's private-font folder in Explorer. A font dropped there is loaded
        /// by the next build (and copied to the project output, so the game sees it too).
        /// </summary>
        private void FontsFolder_Click(object sender, EventArgs e)
        {
            try
            {
                string folder = DesignerFonts.EnsureFolder();
                DesignerFonts.Register();

                int count = DesignerFonts.FontFiles().Count;
                SetStatus("Custom fonts: " + count + " file(s) in " + folder +
                          ". Drop .ttf, .otf or .ttc there and build.");

                Process.Start("explorer.exe", "\"" + folder + "\"");
            }
            catch (Exception ex)
            {
                SetStatus("Could not open the fonts folder.");
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Opens the preferences dialog. The accepted values are applied to the running window
        /// (property order, grid, preview handlers) and written to disk, so the next session
        /// starts the same way.
        /// </summary>
        private void OpenSettings()
        {
            using (SettingsForm dialog = new SettingsForm(_settings))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null)
                    return;

                ApplySettings(dialog.Result);
                SaveSettings();
                SetStatus("Settings saved to " + DesignerSettings.GetDefaultPath() + ".");
            }
        }

        private void ApplySettings(DesignerSettings settings)
        {
            _settings = settings;
            _previewInteractive = settings.RunHandlersInPreview;

            if (_previewHandlersItem != null)
                _previewHandlersItem.Checked = _previewInteractive;

            if (_properties != null)
            {
                _properties.PropertySort = settings.PropertySort == DesignerPropertySort.Alphabetical
                    ? PropertySort.Alphabetical
                    : PropertySort.Categorized;
            }

            if (_preview != null)
                _preview.Interactive = _previewInteractive;

            if (_designHost != null)
                _designHost.ApplySettings(settings);

            if (_previewMode && _designHost != null)
                SetStatus(PreviewStatus());
        }

        private void SaveSettings()
        {
            try
            {
                _settings.Save(DesignerSettings.GetDefaultPath());
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    SetStatus("Could not save settings: " + FirstLine(ex));
            }
        }

        /// <summary>Moves and resizes the window to the stored rectangle, when it is usable.</summary>
        private void RestoreWindowLayout()
        {
            if (!_settings.RememberWindowLayout || !_settings.HasWindowLayout)
                return;

            Rectangle bounds = new Rectangle(_settings.WindowLeft, _settings.WindowTop,
                _settings.WindowWidth, _settings.WindowHeight);
            if (!IsOnScreen(bounds))
                return;

            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            if (_settings.WindowMaximized)
                WindowState = FormWindowState.Maximized;

            RestoreSplitters();
        }

        private void RestoreSplitters()
        {
            try
            {
                if (_settings.ToolboxWidth > 0)
                {
                    int maximum = _outer.Width - _outer.Panel2MinSize - _outer.SplitterWidth;
                    _outer.SplitterDistance = Math.Max(_outer.Panel1MinSize,
                        Math.Min(_settings.ToolboxWidth, maximum));
                }

                if (_settings.PropertiesWidth > 0)
                {
                    int distance = _inner.Width - _settings.PropertiesWidth - _inner.SplitterWidth;
                    int maximum = _inner.Width - _inner.Panel2MinSize - _inner.SplitterWidth;
                    _inner.SplitterDistance = Math.Max(_inner.Panel1MinSize,
                        Math.Min(distance, maximum));
                }
            }
            catch (InvalidOperationException)
            {
                // The window is too small for those distances; the current ones stay.
            }
            catch (ArgumentOutOfRangeException)
            {
                // Same case, reported by a different SplitterDistance code path.
            }
        }

        private void CaptureWindowLayout()
        {
            if (!_settings.RememberWindowLayout)
                return;

            Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (bounds.Width < 640 || bounds.Height < 480)
                return;

            _settings.WindowLeft = bounds.X;
            _settings.WindowTop = bounds.Y;
            _settings.WindowWidth = bounds.Width;
            _settings.WindowHeight = bounds.Height;
            _settings.WindowMaximized = WindowState == FormWindowState.Maximized;

            if (_outer != null && _outer.Width > 0)
                _settings.ToolboxWidth = _outer.Panel1.Width;
            if (_inner != null && _inner.Width > 0)
                _settings.PropertiesWidth = _inner.Panel2.Width;
        }

        private static bool IsOnScreen(Rectangle bounds)
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle overlap = Rectangle.Intersect(screen.WorkingArea, bounds);
                if (overlap.Width >= 120 && overlap.Height >= 60)
                    return true;
            }

            return false;
        }

        private void Preview_Click(object sender, EventArgs e)
        {
            TogglePreview();
        }

        private void TogglePreview()
        {
            if (_previewMode)
            {
                ShowCanvas();
                return;
            }

            if (_designHost == null)
            {
                SetStatus("Open a form first.");
                return;
            }

            if (_designHost.IsFallback)
            {
                SetStatus("Preview unavailable: the form constructor is not design-safe.");
                MessageBox.Show(this,
                    "The form constructor is not design-safe, so there is nothing to preview." +
                    Environment.NewLine + Environment.NewLine + _designHost.LoadError,
                    ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_preview == null)
                _preview = new DesignerPreview();

            _preview.Interactive = _previewInteractive;

            if (!_preview.IsLoaded && !_preview.Load(_designHost.RootType))
            {
                SetStatus("Preview unavailable: " + FirstLine(_preview.Error));
                MessageBox.Show(this,
                    "The real form could not be created for the preview, so the canvas stays." +
                    Environment.NewLine + Environment.NewLine + _preview.Error,
                    ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // The preview is a second instance: copy the designer's current state so unsaved
            // edits show before the next build. When it is interactive it is the real form:
            // its controls handle the input and the plugin's handlers run.
            _preview.Sync(_designHost.RootComponent as Control);

            _previewMode = true;
            _canvas.Controls.Clear();
            _canvas.Controls.Add(_preview.View);
            if (_preview.Root != null)
                _preview.Root.Focus();
            _previewButton.Text = "Design";
            SetStatus(PreviewStatus());
        }

        private void PreviewHandlers_CheckedChanged(object sender, EventArgs e)
        {
            _previewInteractive = _previewHandlersItem != null && _previewHandlersItem.Checked;

            if (_preview != null)
                _preview.Interactive = _previewInteractive;

            if (_previewMode)
                SetStatus(PreviewStatus());
        }

        private string PreviewStatus()
        {
            return "Preview: " + _designHost.RootType.FullName + " · " +
                   _designHost.RootControlCount + " controls · " +
                   (_previewInteractive ? "interactive, handlers run" : "read-only, handlers off") +
                   " · F5 returns to the designer";
        }

        private void ShowCanvas()
        {
            _previewMode = false;
            _previewButton.Text = "Preview";

            if (_designHost == null || _designHost.View == null)
            {
                UpdateButtons();
                return;
            }

            _canvas.Controls.Clear();
            Control view = _designHost.View;
            view.Dock = DockStyle.Fill;
            _canvas.Controls.Add(view);
            view.Focus();
            UpdateSelectionStatus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                Save_Click(this, EventArgs.Empty);
                return true;
            }

            if (keyData == (Keys.Control | Keys.Oemcomma))
            {
                OpenSettings();
                return true;
            }

            if (keyData == Keys.F5)
            {
                TogglePreview();
                return true;
            }

            // While the preview is visible its keys belong to the form, not to the design commands
            // of the hidden surface.
            if (_previewMode)
                return base.ProcessCmdKey(ref msg, keyData);

            if (_designHost == null || _designHost.Commands == null)
                return base.ProcessCmdKey(ref msg, keyData);

            // Editing keys belong to the canvas. The property grid keeps its own undo/copy/delete
            // for the text editors, and the toolbox keeps the arrows for its tree.
            if (_properties != null && _properties.ContainsFocus)
                return base.ProcessCmdKey(ref msg, keyData);
            if (_canvas == null || !_canvas.ContainsFocus)
                return base.ProcessCmdKey(ref msg, keyData);

            bool control = (keyData & Keys.Control) != 0;
            bool shift = (keyData & Keys.Shift) != 0;
            bool alt = (keyData & Keys.Alt) != 0;
            Keys key = keyData & Keys.KeyCode;

            if (alt)
                return base.ProcessCmdKey(ref msg, keyData);

            if (control && !shift)
            {
                switch (key)
                {
                    case Keys.Z:
                        ExecuteUndo();
                        return true;
                    case Keys.Y:
                        ExecuteRedo();
                        return true;
                    case Keys.X:
                        Execute(StandardCommands.Cut);
                        return true;
                    case Keys.C:
                        Execute(StandardCommands.Copy);
                        return true;
                    case Keys.V:
                        Execute(StandardCommands.Paste);
                        return true;
                    case Keys.A:
                        Execute(StandardCommands.SelectAll);
                        return true;
                }
            }

            if (control && shift && key == Keys.Z)
            {
                ExecuteRedo();
                return true;
            }

            if (!control && !shift && key == Keys.Delete)
            {
                Execute(StandardCommands.Delete);
                return true;
            }

            if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down)
            {
                CommandID command = shift
                    ? DesignerCommands.SizeCommand(key, control)
                    : DesignerCommands.MoveCommand(key, control);
                if (command != null)
                    Execute(command);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void StartBuild()
        {
            if (_building || string.IsNullOrEmpty(_projectPath) || string.IsNullOrEmpty(_formPath))
            {
                UpdateButtons();
                return;
            }

            _building = true;
            UpdateButtons();
            SetStatus("Building " + Path.GetFileName(_projectPath) + "...");

            string project = _projectPath;
            string configuration = _options.ConfigurationSpecified
                ? _options.Configuration
                : _settings.Configuration;

            Task.Run(delegate
            {
                try
                {
                    return new BuildOutcome(_projectHost.Build(project, configuration), null);
                }
                catch (Exception ex)
                {
                    return new BuildOutcome(null, ex);
                }
            }).ContinueWith(delegate (Task<BuildOutcome> task)
            {
                if (IsDisposed)
                    return;

                try
                {
                    BeginInvoke(new Action(delegate { OnBuilt(task.Result); }));
                }
                catch (InvalidOperationException)
                {
                    // The window closed while the build was running.
                }
            });
        }

        private void OnBuilt(BuildOutcome outcome)
        {
            _building = false;
            UpdateButtons();

            if (outcome.Error != null)
            {
                SetStatus("Build failed.");
                MessageBox.Show(this, outcome.Error.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _output = outcome.Output;

            // The form's UiFonts reads <output>\Fonts (next to UiKit.dll), and the shadow copy
            // takes the whole folder: copying here makes the private fonts available on the
            // canvas and leaves them ready for the next Deploy to the game.
            int fonts = DesignerFonts.CopyTo(_output.OutputDirectory);

            SetStatus("Built " + Path.GetFileName(_output.TargetPath) +
                      (fonts > 0 ? " · " + fonts + " custom font(s)" : string.Empty) + ". Loading...");
            LoadForm();
        }

        private void LoadForm()
        {
            if (_designHost != null)
                return;

            try
            {
                // The assemblies are loaded from a copy: Windows keeps a loaded assembly mapped and
                // the next dotnet build would fail with "being used by another process" (MSB3026).
                // With the copy in %TEMP% the dev loop can rebuild while the designer is open.
                _shadow = AssemblyShadow.Create(_output.OutputDirectory);
                _resolver = new AssemblyResolver(_shadow.Directory);

                Assembly assembly = Assembly.LoadFrom(_shadow.PathFor(Path.GetFileName(_output.TargetPath)));
                Type formType = FindFormType(assembly, _formPath);
                if (formType == null)
                {
                    throw new DesignerException(
                        "No Form type was found in '" + _output.TargetPath + "' for " +
                        Path.GetFileName(_formPath) + ".");
                }

                _toolbox = new DesignerToolbox();
                AddToolboxAssemblies(_shadow.Directory);

                _designHost = new DesignHost(_toolbox, _settings);
                bool loaded = _designHost.Load(formType);

                _propertyGrid = new DesignerPropertyGrid(_properties, _designHost);
                _properties.PropertySort = _settings.PropertySort == DesignerPropertySort.Alphabetical
                    ? PropertySort.Alphabetical
                    : PropertySort.Categorized;
                _designHost.Modified += OnModified;
                _designHost.Commands.Changed += OnCommandsChanged;

                _canvas.Controls.Clear();
                Control view = _designHost.View;
                view.Dock = DockStyle.Fill;
                _canvas.Controls.Add(view);

                _designMenu = new ContextMenuStrip();
                _designMenu.Opening += delegate { PopulateDesignerActions(_designMenu.Items); };
                AttachDesignContextMenu(view);

                // The form is docked now: take the baseline here so any layout performed while
                // showing it is not written back as an edit.
                _designHost.CaptureSnapshot();
                _designHost.ResetUndo();
                view.Focus();

                // From here on the events tab can write the handler method and the += line.
                try
                {
                    _designHost.AttachSource(_formPath);
                    _designHost.Events.Applied += OnEventApplied;
                }
                catch (DesignerException ex)
                {
                    _eventWiringError = ex;
                }

                PopulateToolbox();
                UpdateCommandStates();
                UpdateSelectionStatus();

                if (loaded)
                {
                    string status = _designHost.RootType.FullName + " · " + _designHost.RootControlCount +
                                    " controls · " + _output.OutputDirectory;
                    if (_toolbox.Categories.Count <= 1)
                        status += " · the output has no control library: add the UiKit reference to the project";
                    if (_eventWiringError != null)
                        status += " · event wiring disabled: " + FirstLine(_eventWiringError);
                    SetStatus(status);
                }
                else
                {
                    SetStatus("Fallback to a plain Form: " + FirstLine(_designHost.LoadError));
                    MessageBox.Show(this,
                        "The form constructor is not design-safe, so the canvas shows a plain Form." +
                        Environment.NewLine + Environment.NewLine + _designHost.LoadError,
                        ProgramInfo.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                UpdateTitle();
                UpdateButtons();
            }
            catch (DesignerException ex)
            {
                if (_designHost == null)
                    ResetResolver();

                SetStatus("Could not open the form.");
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                if (_designHost == null)
                    ResetResolver();

                SetStatus("Could not open the form.");
                MessageBox.Show(this, ex.ToString(), ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetResolver()
        {
            if (_resolver != null)
            {
                _resolver.Dispose();
                _resolver = null;
            }

            if (_shadow != null)
            {
                _shadow.Dispose();
                _shadow = null;
            }
        }

        private static Type FindFormType(Assembly assembly, string formPath)
        {
            string file = Path.GetFileName(formPath);
            const string suffix = ".Designer.cs";
            string name = file.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                ? file.Substring(0, file.Length - suffix.Length)
                : Path.GetFileNameWithoutExtension(file);

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(type => type != null).ToArray();
            }

            // Two forms can have the same class name in different folders and namespaces, so the
            // namespace written in the file decides; the name alone is the fallback.
            string fullName = DesignerFormScaffold.FullNameFor(formPath);
            if (!string.IsNullOrEmpty(fullName))
            {
                Type exact = types.FirstOrDefault(type =>
                    string.Equals(type.FullName, fullName, StringComparison.Ordinal));
                if (exact != null)
                    return exact;
            }

            Type byName = types.FirstOrDefault(type =>
                string.Equals(type.Name, name, StringComparison.OrdinalIgnoreCase) &&
                typeof(Control).IsAssignableFrom(type) &&
                !type.IsAbstract);

            if (byName != null)
                return byName;

            return types.FirstOrDefault(type =>
                typeof(Form).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic);
        }

        private void AddToolboxAssemblies(string outputDirectory)
        {
            foreach (string path in Directory.GetFiles(outputDirectory, "*.dll"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (IgnoredToolboxAssemblies.Contains(name, StringComparer.OrdinalIgnoreCase) ||
                    name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    _toolbox.AddAssembly(path);
                }
                catch (Exception ex) when (ex is DesignerException || ex is BadImageFormatException || ex is FileLoadException)
                {
                    // Native or 64-bit DLL in the output: not a toolbox source.
                }
            }
        }

        private void PopulateToolbox()
        {
            _toolboxTree.BeginUpdate();
            try
            {
                _toolboxTree.Nodes.Clear();
                foreach (string category in _toolbox.Categories)
                {
                    TreeNode node = new TreeNode(category);
                    foreach (ToolboxItem item in _toolbox.GetItems(category))
                        node.Nodes.Add(new TreeNode(item.DisplayName) { Tag = item });

                    node.Expand();
                    _toolboxTree.Nodes.Add(node);
                }

                // Only the standard controls: the project does not reference a control library
                // (for a GTABridge menu, UiKit), so its assembly is not in the output the toolbox
                // reads. Saying it here saves a round of "the kit disappeared".
                _toolboxTitle.Text = _toolbox.Categories.Count > 1 ? "Toolbox" : "Toolbox (WinForms only)";
            }
            finally
            {
                _toolboxTree.EndUpdate();
            }
        }

        private void OnModified(object sender, EventArgs e)
        {
            UpdateTitle();
            UpdateButtons();
            UpdateCommandStates();

            // The preview is a second instance: keep it in step with unsaved edits.
            if (_previewMode && _preview != null && _preview.IsLoaded && _designHost != null)
                _preview.Sync(_designHost.RootComponent as Control);

            if (_designHost != null && _designHost.Events != null && _designHost.Events.LastError != null)
            {
                SetStatus("Event not written: " + FirstLine(_designHost.Events.LastError));
                return;
            }

            SetStatus(_designHost != null && _designHost.IsModified
                ? "Modified: press Ctrl+S or Save to write the .Designer.cs."
                : "Ready.");
        }

        private void OnEventApplied(object sender, DesignerEventBindingEventArgs e)
        {
            if (e == null || e.Binding == null || _designHost == null || _designHost.Events.Wiring == null)
                return;

            string target = e.Binding.IsRoot
                ? e.Binding.EventName
                : e.Binding.ComponentName + "." + e.Binding.EventName;
            SetStatus("Wired " + target + " -> " + e.Binding.HandlerName + " (" +
                      Path.GetFileName(_designHost.Events.Wiring.CodeBehindPath) + ").");
        }

        private void Toolbox_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            ToolboxItem item = e.Node.Tag as ToolboxItem;
            if (item == null || _designHost == null)
                return;

            try
            {
                _designHost.AddFromToolbox(item);
                if (!_previewMode && _designHost.View != null)
                    _designHost.View.Focus();
                UpdateCommandStates();
                SetStatus(_designHost.RootType.FullName + " · " + _designHost.RootControlCount + " controls");
            }
            catch (DesignerException ex)
            {
                MessageBox.Show(this, ex.Message, ProgramInfo.Title,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateButtons()
        {
            bool hasTarget = !string.IsNullOrEmpty(_projectPath) && !string.IsNullOrEmpty(_formPath);
            _buildButton.Enabled = hasTarget && !_building;
            _openButton.Enabled = !_building;
            _newFormButton.Enabled = !_building;
            _saveButton.Enabled = _designHost != null && !_building;
            _previewButton.Enabled = _designHost != null && !_building && !_designHost.IsFallback;
            if (!_previewMode)
                _previewButton.Text = "Preview";
        }

        private void SetStatus(string text)
        {
            _status.Text = text;
        }

        private void UpdateTitle()
        {
            string target = _formPath == null ? null : Path.GetFileName(_formPath);
            string dirty = _designHost != null && _designHost.IsModified ? " *" : string.Empty;
            Text = ProgramInfo.Title + (target == null ? string.Empty : " - " + target) + dirty;
        }

        private static string FirstLine(Exception exception)
        {
            if (exception == null)
                return "(no detail)";

            string message = exception.Message ?? exception.GetType().Name;
            int newLine = message.IndexOfAny(new[] { '\r', '\n' });
            return newLine < 0 ? message : message.Substring(0, newLine);
        }

        private sealed class BuildOutcome
        {
            public BuildOutcome(ProjectOutput output, Exception error)
            {
                Output = output;
                Error = error;
            }

            public ProjectOutput Output { get; }
            public Exception Error { get; }
        }
    }
}
