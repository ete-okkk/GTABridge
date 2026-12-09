using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// D1.6: the constructor's controls become editable and the standard move, resize, align,
    /// z-order, clipboard and undo commands work on them.
    /// </summary>
    public sealed class DesignerEditingTests
    {
        [Fact]
        public void Load_MakesTheConstructorControlsEditable()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    Assert.True(host.Load(FakePluginAssembly.Form));

                    Button button = Find<Button>(host);
                    PropertyDescriptor location = TypeDescriptor.GetProperties(button)["Location"];
                    PropertyDescriptor size = TypeDescriptor.GetProperties(button)["Size"];

                    Assert.False(location.IsReadOnly);
                    Assert.False(size.IsReadOnly);

                    ControlDesigner designer = (ControlDesigner)host.Host.GetDesigner(button);
                    Assert.True((designer.SelectionRules & SelectionRules.Moveable) != 0);
                    Assert.True((designer.SelectionRules & SelectionRules.AllSizeable) != 0);
                }
            });
        }

        [Fact]
        public void MoveAndResize_WithTheStandardCommands_AndUndoRestoresThem()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.ResetUndo();

                    Button button = Find<Button>(host);
                    Point location = button.Location;
                    Size size = button.Size;

                    host.Selection.SetSelectedComponents(new object[] { button });

                    Assert.True(host.Commands.Invoke(MenuCommands.KeyMoveRight));
                    Assert.Equal(location.X + 1, button.Location.X);
                    Assert.Equal(location.Y, button.Location.Y);

                    Assert.True(host.Commands.Invoke(MenuCommands.KeySizeWidthIncrease));
                    Assert.True(size.Width + 1 == button.Size.Width,
                        "size=" + button.Size + " rules=" +
                        ((ControlDesigner)host.Host.GetDesigner(button)).SelectionRules +
                        " readOnly=" + TypeDescriptor.GetProperties(button)["Size"].IsReadOnly +
                        " canUndo=" + host.Commands.CanUndo);
                    Assert.Equal(size.Height, button.Size.Height);

                    Assert.True(host.Commands.CanUndo);
                    while (host.Commands.CanUndo)
                        host.Commands.Undo();

                    Assert.Equal(location, button.Location);
                    Assert.Equal(size, button.Size);
                    Assert.True(host.Commands.CanRedo);

                    host.Commands.Redo();
                    Assert.Equal(location.X + 1, button.Location.X);

                    host.Commands.Redo();
                    Assert.Equal(size.Width + 1, button.Size.Width);
                }
            });
        }

        [Fact]
        public void AlignAndZOrder_UseTheStandardCommands()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.ResetUndo();

                    Button button = Find<Button>(host);
                    Label caption = Find<Label>(host);
                    Form form = (Form)host.RootComponent;

                    caption.Location = new Point(100, caption.Location.Y);
                    host.Selection.SetSelectedComponents(new object[] { button, caption });

                    Assert.True(host.Commands.CanInvoke(StandardCommands.AlignLeft));
                    Assert.True(host.Commands.Invoke(StandardCommands.AlignLeft));
                    Assert.Equal(button.Left, caption.Left);

                    host.Selection.SetSelectedComponents(new object[] { caption });
                    Assert.True(host.Commands.Invoke(StandardCommands.BringToFront));
                    Assert.Equal(0, form.Controls.GetChildIndex(caption));

                    Assert.True(host.Commands.Invoke(StandardCommands.SendToBack));
                    Assert.Equal(form.Controls.Count - 1, form.Controls.GetChildIndex(caption));
                }
            });
        }

        [Fact]
        public void ZOrder_UndoAndRedoRestoreTheOrder()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.ResetUndo();

                    Form form = (Form)host.RootComponent;
                    Label caption = Find<Label>(host);
                    int before = form.Controls.GetChildIndex(caption);

                    host.Selection.SetSelectedComponents(new object[] { caption });
                    Assert.True(host.Commands.Invoke(StandardCommands.BringToFront));
                    Assert.Equal(0, form.Controls.GetChildIndex(caption));

                    host.Commands.Undo();
                    Assert.Equal(before, form.Controls.GetChildIndex(caption));

                    host.Commands.Redo();
                    Assert.Equal(0, form.Controls.GetChildIndex(caption));
                }
            });
        }

        [Fact]
        public void Clipboard_CopyPasteDelete_AndUndo()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.ResetUndo();

                    Form form = (Form)host.RootComponent;
                    Button button = Find<Button>(host);
                    int count = form.Controls.Count;

                    host.Selection.SetSelectedComponents(new object[] { button });
                    Assert.True(host.Commands.Invoke(StandardCommands.Copy));
                    Assert.True(host.Commands.Invoke(StandardCommands.Paste));

                    Assert.Equal(count + 1, form.Controls.Count);
                    Control pasted = host.Selection.PrimarySelection as Control;
                    Assert.NotNull(pasted);
                    Assert.NotSame(button, pasted);
                    Assert.False(string.IsNullOrEmpty(pasted.Name));

                    string units = "undo=" + string.Join("|", host.Commands.UndoEngine.UndoNames) +
                                   " redo=" + string.Join("|", host.Commands.UndoEngine.RedoNames);

                    Assert.True(host.Commands.UndoEngine.CanUndo);
                    host.Commands.Undo();
                    Assert.True(count == form.Controls.Count,
                        "after undo paste: count=" + form.Controls.Count +
                        " before: " + units +
                        " last=" + host.Commands.UndoEngine.LastAction +
                        " undo=" + string.Join("|", host.Commands.UndoEngine.UndoNames) +
                        " redo=" + string.Join("|", host.Commands.UndoEngine.RedoNames) +
                        " container=" + host.Host.Container.Components.Count +
                        " names=" + string.Join(",", form.Controls.Cast<Control>().Select(control => control.Name)));

                    host.Commands.Redo();
                    Assert.True(count + 1 == form.Controls.Count,
                        "after redo paste: count=" + form.Controls.Count +
                        " before: " + units +
                        " last=" + host.Commands.UndoEngine.LastAction +
                        " canRedo=" + host.Commands.CanRedo +
                        " undo=" + string.Join("|", host.Commands.UndoEngine.UndoNames) +
                        " redo=" + string.Join("|", host.Commands.UndoEngine.RedoNames) +
                        " container=" + host.Host.Container.Components.Count +
                        " names=" + string.Join(",", form.Controls.Cast<Control>().Select(control => control.Name)));

                    host.Selection.SetSelectedComponents(new object[] { button });
                    Assert.True(host.Commands.Invoke(StandardCommands.Delete));
                    Assert.Equal(count, form.Controls.Count);

                    host.Commands.Undo();
                    Assert.True(count + 1 == form.Controls.Count,
                        "after undo delete: count=" + form.Controls.Count + " names=" +
                        string.Join(",", form.Controls.Cast<Control>().Select(control => control.Name)));
                }
            });
        }

        [Fact]
        public void ResetUndo_StartsAnEmptyHistory()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);

                    Button button = Find<Button>(host);
                    host.Selection.SetSelectedComponents(new object[] { button });
                    host.Commands.Invoke(MenuCommands.KeyMoveRight);
                    Assert.True(host.Commands.CanUndo);

                    host.ResetUndo();

                    Assert.False(host.Commands.CanUndo);
                    Assert.False(host.Commands.CanRedo);
                }
            });
        }

        [Fact]
        public void Commands_WithoutASelection_AreDisabled()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.Selection.SetSelectedComponents(null);

                    Assert.False(host.Commands.CanInvoke(MenuCommands.KeyMoveRight));
                    Assert.False(host.Commands.CanInvoke(StandardCommands.Delete));
                    Assert.False(host.Commands.CanInvoke(StandardCommands.AlignLeft));
                }
            });
        }

        [Fact]
        public void MoveCommand_Mapping_CoversArrowsAndModifiers()
        {
            Assert.Same(MenuCommands.KeyMoveLeft, DesignerCommands.MoveCommand(Keys.Left, false));
            Assert.Same(MenuCommands.KeyMoveRight, DesignerCommands.MoveCommand(Keys.Right, false));
            Assert.Same(MenuCommands.KeyNudgeUp, DesignerCommands.MoveCommand(Keys.Up, true));
            Assert.Same(MenuCommands.KeyNudgeDown, DesignerCommands.MoveCommand(Keys.Down, true));

            Assert.Same(MenuCommands.KeySizeWidthDecrease, DesignerCommands.SizeCommand(Keys.Left, false));
            Assert.Same(MenuCommands.KeySizeWidthIncrease, DesignerCommands.SizeCommand(Keys.Right, false));
            Assert.Same(MenuCommands.KeyNudgeHeightDecrease, DesignerCommands.SizeCommand(Keys.Up, true));
            Assert.Same(MenuCommands.KeyNudgeHeightIncrease, DesignerCommands.SizeCommand(Keys.Down, true));

            Assert.Null(DesignerCommands.MoveCommand(Keys.A, false));
            Assert.Null(DesignerCommands.SizeCommand(Keys.A, true));
        }

        [Fact]
        public void AddFromToolbox_UndoAndRedoRestoreTheControl()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.ResetUndo();

                    Form form = (Form)host.RootComponent;
                    int count = form.Controls.Count;
                    ToolboxItem item = host.Toolbox.Find("Button", DesignerToolbox.WinFormsCategory);

                    Control created = host.AddFromToolbox(item) as Control;
                    Assert.NotNull(created);
                    Assert.Equal(count + 1, form.Controls.Count);

                    host.Commands.Undo();
                    Assert.Equal(count, form.Controls.Count);
                    Assert.Null(created.Parent);

                    host.Commands.Redo();
                    Assert.Equal(count + 1, form.Controls.Count);
                    Assert.Same(created, form.Controls[0]);
                }
            });
        }

        [Fact]
        public void Delete_UndoRestoresTheControlAtItsIndex()
        {
            OnSta(() =>
            {
                using (DesignHost host = new DesignHost())
                {
                    host.Load(FakePluginAssembly.Form);
                    host.ResetUndo();

                    Form form = (Form)host.RootComponent;
                    Button button = Find<Button>(host);
                    int index = form.Controls.GetChildIndex(button);
                    string name = button.Name;

                    host.Selection.SetSelectedComponents(new object[] { button });
                    Assert.True(host.Commands.Invoke(StandardCommands.Delete));
                    Assert.Null(form.Controls[name]);

                    host.Commands.Undo();

                    Control restored = form.Controls[name];
                    Assert.NotNull(restored);
                    Assert.Equal(index, form.Controls.GetChildIndex(restored));
                    Assert.Equal(button.Text, ((Button)restored).Text);
                }
            });
        }

        private static T Find<T>(DesignHost host) where T : Control
        {
            Control form = host.RootComponent as Control;
            return form == null ? null : form.Controls.OfType<T>().FirstOrDefault();
        }

        private static void OnSta(Action action)
        {
            StaThread.Run(action);
        }
    }
}
