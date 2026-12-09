using System;
using System.ComponentModel.Design;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// The edit commands of the design surface, with the undo engine and a single change event.
    /// </summary>
    /// <remarks>
    /// The WinForms designer registers its standard commands (cut/copy/paste, delete, select all,
    /// align, size, spacing, z-order, tab order, lock, keyboard move and resize) in the
    /// <see cref="IMenuCommandService"/> of the surface once a <see cref="MenuCommandService"/>
    /// exists. <see cref="DesignHost"/> registers it, and this class is the small facade the
    /// window uses: it asks for a <see cref="CommandID"/>, checks <see cref="MenuCommand.Enabled"/>
    /// and invokes it. Undo and redo do not have a <see cref="MenuCommand"/>; they go to
    /// <see cref="DesignerUndoEngine"/>.
    /// </remarks>
    public sealed class DesignerCommands : IDisposable
    {
        private readonly IServiceProvider _provider;
        private readonly IMenuCommandService _menu;
        private readonly DesignerUndoEngine _undo;
        private ISelectionService _selection;
        private bool _disposed;

        /// <summary>Creates the facade over the menu and undo services of the surface.</summary>
        public DesignerCommands(IServiceProvider provider, IMenuCommandService menu, DesignerUndoEngine undo)
        {
            if (provider == null)
                throw new ArgumentNullException(nameof(provider));
            if (menu == null)
                throw new ArgumentNullException(nameof(menu));

            _provider = provider;
            _menu = menu;
            _undo = undo;

            if (_undo != null)
                _undo.Changed += OnUndoChanged;
        }

        /// <summary>Raised when the state of the commands may have changed.</summary>
        public event EventHandler Changed;

        /// <summary>Whether there is a unit to undo.</summary>
        public bool CanUndo
        {
            get { return _undo != null && _undo.CanUndo; }
        }

        /// <summary>Whether there is a unit to redo.</summary>
        public bool CanRedo
        {
            get { return _undo != null && _undo.CanRedo; }
        }

        /// <summary>The undo engine behind <see cref="Undo"/> and <see cref="Redo"/>.</summary>
        public DesignerUndoEngine UndoEngine
        {
            get { return _undo; }
        }

        /// <summary>Starts listening to the selection of the loaded form.</summary>
        public void Attach()
        {
            Detach();

            _selection = _provider.GetService(typeof(ISelectionService)) as ISelectionService;
            if (_selection != null)
                _selection.SelectionChanged += OnSelectionChanged;
        }

        /// <summary>Stops listening to the selection.</summary>
        public void Detach()
        {
            if (_selection != null)
            {
                _selection.SelectionChanged -= OnSelectionChanged;
                _selection = null;
            }
        }

        /// <summary>Undoes the last change.</summary>
        public void Undo()
        {
            if (_undo == null)
                return;

            _undo.Undo();
        }

        /// <summary>Redoes the last undone change.</summary>
        public void Redo()
        {
            if (_undo == null)
                return;

            _undo.Redo();
        }

        /// <summary>The command with that id, or <c>null</c> when the designer does not register it.</summary>
        public MenuCommand Find(CommandID command)
        {
            return command == null ? null : _menu.FindCommand(command);
        }

        /// <summary>Whether the command exists and is enabled for the current selection.</summary>
        public bool CanInvoke(CommandID command)
        {
            MenuCommand found = Find(command);
            if (found == null)
                return false;

            try
            {
                return found.Enabled;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Invokes the command when it is enabled; returns whether it ran.</summary>
        public bool Invoke(CommandID command)
        {
            MenuCommand found = Find(command);
            if (found == null)
                return false;

            try
            {
                if (!found.Enabled)
                    return false;

                // The framework command changes the child index of the parent; the undo engine
                // filters the Controls notification, so the order is captured here.
                bool zOrder = command.Equals(StandardCommands.BringToFront) ||
                              command.Equals(StandardCommands.SendToBack);
                Control parent = null;
                Control[] before = null;
                if (zOrder)
                {
                    Control primary = _selection == null ? null : _selection.PrimarySelection as Control;
                    parent = primary == null ? null : primary.Parent;
                    if (parent != null)
                        before = parent.Controls.Cast<Control>().ToArray();
                }

                found.Invoke();

                if (zOrder && parent != null && before != null)
                {
                    Control[] after = parent.Controls.Cast<Control>().ToArray();
                    if (!before.SequenceEqual(after))
                    {
                        Control[] undoOrder = before;
                        Control[] redoOrder = after;
                        PushStep("Z-order",
                            delegate { RestoreOrder(parent, undoOrder); },
                            delegate { RestoreOrder(parent, redoOrder); });
                    }
                }

                OnChanged();
                return true;
            }
            catch (Exception)
            {
                OnChanged();
                throw;
            }
        }

        /// <summary>Re-evaluates the menu and raises <see cref="Changed"/>.</summary>
        public void Refresh()
        {
            OnChanged();
        }

        /// <summary>
        /// Records a custom undo step (used for changes that the framework engine does not
        /// capture, such as a z-order move).
        /// </summary>
        public void PushStep(string name, Action undo, Action redo)
        {
            if (_undo != null)
                _undo.PushStep(name, undo, redo);
        }

        /// <summary>Releases the subscriptions.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            Detach();
            if (_undo != null)
                _undo.Changed -= OnUndoChanged;
        }

        /// <summary>
        /// The arrow command for a direction: a plain arrow moves one pixel, <paramref name="nudge"/>
        /// (Ctrl) asks the snap-line engine for the next position.
        /// </summary>
        public static CommandID MoveCommand(Keys direction, bool nudge)
        {
            if (nudge)
            {
                if (direction == Keys.Left)
                    return MenuCommands.KeyNudgeLeft;
                if (direction == Keys.Right)
                    return MenuCommands.KeyNudgeRight;
                if (direction == Keys.Up)
                    return MenuCommands.KeyNudgeUp;
                if (direction == Keys.Down)
                    return MenuCommands.KeyNudgeDown;
            }
            else
            {
                if (direction == Keys.Left)
                    return MenuCommands.KeyMoveLeft;
                if (direction == Keys.Right)
                    return MenuCommands.KeyMoveRight;
                if (direction == Keys.Up)
                    return MenuCommands.KeyMoveUp;
                if (direction == Keys.Down)
                    return MenuCommands.KeyMoveDown;
            }

            return null;
        }

        /// <summary>
        /// The arrow command that resizes: Shift grows or shrinks one pixel, Shift+Ctrl asks the
        /// snap-line engine for the next size.
        /// </summary>
        public static CommandID SizeCommand(Keys direction, bool nudge)
        {
            if (nudge)
            {
                if (direction == Keys.Left)
                    return MenuCommands.KeyNudgeWidthDecrease;
                if (direction == Keys.Right)
                    return MenuCommands.KeyNudgeWidthIncrease;
                if (direction == Keys.Up)
                    return MenuCommands.KeyNudgeHeightDecrease;
                if (direction == Keys.Down)
                    return MenuCommands.KeyNudgeHeightIncrease;
            }
            else
            {
                if (direction == Keys.Left)
                    return MenuCommands.KeySizeWidthDecrease;
                if (direction == Keys.Right)
                    return MenuCommands.KeySizeWidthIncrease;
                if (direction == Keys.Up)
                    return MenuCommands.KeySizeHeightDecrease;
                if (direction == Keys.Down)
                    return MenuCommands.KeySizeHeightIncrease;
            }

            return null;
        }

        private void OnSelectionChanged(object sender, EventArgs e)
        {
            OnChanged();
        }

        private static void RestoreOrder(Control parent, Control[] order)
        {
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i].Parent == parent)
                    parent.Controls.SetChildIndex(order[i], i);
            }
        }

        private void OnUndoChanged(object sender, EventArgs e)
        {
            OnChanged();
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
