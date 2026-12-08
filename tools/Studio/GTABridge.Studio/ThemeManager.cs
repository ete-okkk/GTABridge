using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    /// <summary>
    /// Light/dark UI theme. WinForms has no themes, so the custom controls are painted
    /// (panels, lists, boxes, buttons and tabs) and DWM is asked for a dark title
    /// bar. Anything native that cannot be painted (scrollbars, column headers)
    /// follows the Windows theme; it is documented in docs/studio.md §13.
    /// </summary>
    internal static class ThemeManager
    {
        public static StudioTheme Current { get; private set; } = StudioTheme.Light;

        private static bool Dark
        {
            get { return Current == StudioTheme.Dark; }
        }

        private static Color Window
        {
            get { return Dark ? Color.FromArgb(30, 31, 34) : SystemColors.Control; }
        }

        private static Color Surface
        {
            get { return Dark ? Color.FromArgb(38, 40, 44) : SystemColors.Window; }
        }

        private static Color Input
        {
            get { return Dark ? Color.FromArgb(45, 47, 52) : SystemColors.Window; }
        }

        private static Color Text
        {
            get { return Dark ? Color.FromArgb(230, 231, 234) : SystemColors.ControlText; }
        }

        private static Color Muted
        {
            get { return Dark ? Color.FromArgb(168, 173, 182) : SystemColors.GrayText; }
        }

        private static Color Border
        {
            get { return Dark ? Color.FromArgb(74, 78, 85) : SystemColors.ControlDark; }
        }

        private static Color ButtonBack
        {
            get { return Dark ? Color.FromArgb(52, 55, 61) : SystemColors.Control; }
        }

        private static Color Accent
        {
            get { return Dark ? Color.FromArgb(224, 164, 88) : SystemColors.Highlight; }
        }

        public static void Apply(Form form)
        {
            Apply(form, Current);
        }

        /// <summary>Applies the theme to a window and to all its controls.</summary>
        public static void Apply(Form form, StudioTheme theme)
        {
            if (form == null)
                return;

            Current = theme;

            form.SuspendLayout();
            try
            {
                form.BackColor = Window;
                form.ForeColor = Text;
                ApplyControl(form);
            }
            finally
            {
                form.ResumeLayout(false);
            }

            ApplyTitleBar(form);
            form.Invalidate(true);
        }

        private static void ApplyControl(Control control)
        {
            if (control == null)
                return;

            var tab = control as TabControl;
            if (tab != null)
            {
                tab.BackColor = Window;
                tab.ForeColor = Text;
                tab.DrawMode = TabDrawMode.OwnerDrawFixed;
                tab.DrawItem -= DrawTab;
                tab.DrawItem += DrawTab;
            }
            else if (control is TabPage)
            {
                control.BackColor = Window;
                control.ForeColor = Text;
            }
            else if (control is ListView)
            {
                control.BackColor = Surface;
                control.ForeColor = Text;
                ApplyListView((ListView)control);
            }
            else if (control is TextBoxBase)
            {
                control.BackColor = Input;
                control.ForeColor = Text;
                var box = control as TextBox;
                if (box != null && box.BorderStyle != BorderStyle.None)
                    box.BorderStyle = BorderStyle.FixedSingle;
            }
            else if (control is ComboBox)
            {
                var combo = (ComboBox)control;
                combo.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
                combo.BackColor = Input;
                combo.ForeColor = Text;
            }
            else if (control is Button)
            {
                var button = (Button)control;
                button.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
                button.BackColor = ButtonBack;
                button.ForeColor = Text;
                if (Dark)
                {
                    button.FlatAppearance.BorderColor = Border;
                    button.FlatAppearance.MouseOverBackColor = Color.FromArgb(62, 65, 72);
                    button.FlatAppearance.MouseDownBackColor = Color.FromArgb(72, 76, 84);
                }
            }
            else if (control is CheckBox || control is RadioButton)
            {
                control.BackColor = Window;
                control.ForeColor = Text;
            }
            else if (control is Label)
            {
                control.ForeColor = Text;
                if (Dark)
                    control.BackColor = Window;
                else
                    control.BackColor = Color.Transparent;
            }
            else if (control is StatusStrip)
            {
                var strip = (StatusStrip)control;
                strip.BackColor = Surface;
                strip.ForeColor = Text;
                strip.SizingGrip = Dark ? false : strip.SizingGrip;
                strip.Renderer = new ToolStripProfessionalRenderer(new ThemeColorTable());
            }
            else if (control is ToolStrip)
            {
                var strip = (ToolStrip)control;
                strip.BackColor = Surface;
                strip.ForeColor = Text;
                strip.Renderer = new ToolStripProfessionalRenderer(new ThemeColorTable());
            }
            else if (control is GroupBox)
            {
                control.ForeColor = Text;
                control.BackColor = Window;
            }
            else if (control is DataGridView)
            {
                var grid = (DataGridView)control;
                grid.BackgroundColor = Surface;
                grid.GridColor = Border;
                grid.DefaultCellStyle.BackColor = Surface;
                grid.DefaultCellStyle.ForeColor = Text;
                grid.DefaultCellStyle.SelectionBackColor = Accent;
                grid.DefaultCellStyle.SelectionForeColor = Dark ? Color.Black : SystemColors.HighlightText;
                grid.ColumnHeadersDefaultCellStyle.BackColor = ButtonBack;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
            }
            else if (control is Panel || control is SplitContainer || control is TableLayoutPanel
                || control is FlowLayoutPanel || control is UserControl || control is SplitterPanel)
            {
                control.BackColor = Window;
                control.ForeColor = Text;
            }
            else
            {
                control.ForeColor = Text;
            }

            foreach (Control child in control.Controls)
                ApplyControl(child);
        }

        /// <summary>
        /// ListView headers are native and stay white; in dark mode the whole list is painted
        /// (header, rows and selection) so there is no light rectangle.
        /// </summary>
        private static void ApplyListView(ListView list)
        {
            list.OwnerDraw = Dark;
            list.DrawColumnHeader -= DrawListHeader;
            list.DrawItem -= DrawListItem;
            list.DrawSubItem -= DrawListSubItem;
            list.Resize -= FitLastColumn;

            if (!Dark)
                return;

            list.DrawColumnHeader += DrawListHeader;
            list.DrawItem += DrawListItem;
            list.DrawSubItem += DrawListSubItem;
            list.Resize += FitLastColumn;
            FitLastColumn(list, EventArgs.Empty);
        }

        /// <summary>Stretches the last column so no white gap is left in the header.</summary>
        private static void FitLastColumn(object sender, EventArgs e)
        {
            var list = sender as ListView;
            if (list == null || list.Columns.Count == 0 || !Dark)
                return;

            int used = 0;
            for (int i = 0; i < list.Columns.Count - 1; i++)
                used += list.Columns[i].Width;

            int last = list.ClientSize.Width - used - 2;
            if (last > 80 && list.Columns[list.Columns.Count - 1].Width != last)
                list.Columns[list.Columns.Count - 1].Width = last;

            // The last column covers the width, so the horizontal bar is unnecessary: it is hidden
            // (WinForms shows it again when the width changes unless told otherwise).
            if (list.IsHandleCreated)
                ShowScrollBar(list.Handle, SbHorz, false);
        }

        private static void DrawListHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (var brush = new SolidBrush(Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);

            using (var pen = new Pen(Border))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                | (e.Header.TextAlign == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left);

            Rectangle bounds = e.Bounds;
            bounds.X += 4;
            bounds.Width -= 8;
            TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, bounds, Muted, flags);
        }

        private static void DrawListItem(object sender, DrawListViewItemEventArgs e)
        {
            using (var brush = new SolidBrush(e.Item.Selected ? Accent : Surface))
                e.Graphics.FillRectangle(brush, e.Bounds);
        }

        private static void DrawListSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            var list = (ListView)sender;
            bool selected = e.Item.Selected;

            Color fore = selected
                ? Color.FromArgb(24, 24, 24)
                : (e.Item.ForeColor.IsEmpty ? Text : e.Item.ForeColor);

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            if (e.ColumnIndex >= 0 && e.ColumnIndex < list.Columns.Count
                && list.Columns[e.ColumnIndex].TextAlign == HorizontalAlignment.Right)
            {
                flags |= TextFormatFlags.Right;
            }
            else
            {
                flags |= TextFormatFlags.Left;
            }

            Rectangle bounds = e.Bounds;
            bounds.X += 4;
            bounds.Width -= 8;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.SubItem.Font, bounds, fore, flags);
        }

        private static void DrawTab(object sender, DrawItemEventArgs e)
        {
            var tab = (TabControl)sender;
            if (e.Index < 0 || e.Index >= tab.TabPages.Count)
                return;

            bool selected = e.Index == tab.SelectedIndex;
            Rectangle bounds = tab.GetTabRect(e.Index);

            using (var brush = new SolidBrush(selected ? Surface : Window))
                e.Graphics.FillRectangle(brush, bounds);

            TextRenderer.DrawText(
                e.Graphics,
                tab.TabPages[e.Index].Text,
                tab.Font,
                bounds,
                selected ? Accent : Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private sealed class ThemeColorTable : ProfessionalColorTable
        {
            public override Color ToolStripBorder
            {
                get { return Border; }
            }

            public override Color ToolStripGradientBegin
            {
                get { return Surface; }
            }

            public override Color ToolStripGradientMiddle
            {
                get { return Surface; }
            }

            public override Color ToolStripGradientEnd
            {
                get { return Surface; }
            }

            public override Color StatusStripGradientBegin
            {
                get { return Surface; }
            }

            public override Color StatusStripGradientEnd
            {
                get { return Surface; }
            }
        }

        // Dark title bar (Windows 10 1809+). Best effort: if DWM does not accept it,
        // the window keeps working with the native bar.
        private const int DwmUseImmersiveDarkMode = 20;

        [DllImport("user32.dll")]
        private static extern int ShowScrollBar(IntPtr hwnd, int bar, bool show);

        private const int SbHorz = 0;

        [DllImport("dwmapi.dll", PreserveSig = true)]        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, int attribute, ref int value, int size);

        private static void ApplyTitleBar(Form form)
        {
            if (!OperatingSystem.IsWindows())
                return;

            Action apply = delegate
            {
                try
                {
                    int value = Dark ? 1 : 0;
                    DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, ref value, sizeof(int));
                }
                catch (Exception)
                {
                    // Without DWM (or old Windows) the bar stays as it is.
                }
            };

            if (form.IsHandleCreated)
                apply();
            else
                form.HandleCreated += (s, e) => apply();
        }
    }
}
