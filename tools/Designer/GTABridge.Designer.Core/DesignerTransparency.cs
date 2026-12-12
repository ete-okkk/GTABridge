using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Shows the form background as transparent in the canvas and in the preview.
    /// </summary>
    /// <remarks>
    /// A top-level window cannot take <c>Color.Transparent</c> (Windows Forms throws
    /// <c>Control does not support transparent background colors</c>): the transparent background
    /// of a form is a <see cref="Form.TransparencyKey"/> equal to its <see cref="Control.BackColor"/>,
    /// the color-keyed layered window the game supports. In the designer the form is a child of the
    /// canvas and that key does nothing, so the canvas paints a checkerboard over the background
    /// instead: what the user sees is what the game will show through.
    /// <para>
    /// The checkerboard is painted in the form's <see cref="Control.Paint"/> event, after its
    /// background and before its controls, so the rest of the design surface (grid, snap lines,
    /// selection) still draws on top and a form with a real <c>BackgroundImage</c> is left alone.
    /// It covers the form's own background; a control that paints the key color is see-through in
    /// the game but keeps its color on the canvas, because the designer cannot intercept every
    /// child paint.
    /// </para>
    /// </remarks>
    internal static class DesignerTransparency
    {
        private const int Tile = 8;

        private static TextureBrush _brush;

        /// <summary>
        /// Whether <paramref name="root"/> has a transparent background: a non-empty key equal to
        /// the background color.
        /// </summary>
        public static bool IsTransparent(Control root)
        {
            Form form = root as Form;
            if (form == null)
                return false;

            Color key = form.TransparencyKey;
            return !key.IsEmpty && key.ToArgb() == form.BackColor.ToArgb();
        }

        /// <summary>Paints the checkerboard while the form is transparent. Idempotent.</summary>
        public static void Attach(Control root)
        {
            if (root == null)
                return;

            root.Paint -= OnPaint;
            root.Paint += OnPaint;
        }

        /// <summary>Stops painting the checkerboard on <paramref name="root"/>.</summary>
        public static void Detach(Control root)
        {
            if (root != null)
                root.Paint -= OnPaint;
        }

        private static void OnPaint(object sender, PaintEventArgs e)
        {
            Control control = sender as Control;
            if (control == null || !IsTransparent(control))
                return;

            // A background image is painted over the color: the form would not be transparent
            // there, so the checkerboard must not hide it.
            Form form = (Form)control;
            if (form.BackgroundImage != null)
                return;

            e.Graphics.FillRectangle(Brush, form.ClientRectangle);
        }

        private static TextureBrush Brush
        {
            get
            {
                if (_brush != null)
                    return _brush;

                Bitmap tile = new Bitmap(Tile * 2, Tile * 2);
                using (Graphics graphics = Graphics.FromImage(tile))
                {
                    graphics.Clear(Color.FromArgb(255, 250, 250, 250));
                    using (SolidBrush dark = new SolidBrush(Color.FromArgb(255, 223, 226, 230)))
                    {
                        graphics.FillRectangle(dark, 0, 0, Tile, Tile);
                        graphics.FillRectangle(dark, Tile, Tile, Tile, Tile);
                    }
                }

                _brush = new TextureBrush(tile);
                return _brush;
            }
        }
    }
}
