using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    // Lightweight region-drag screen snipping overlay (0% idle cost; captures cropped region as JPEG for AI)
    public class ScreenSnipForm : Form
    {
        private Bitmap _bgCapture;
        private Point _startPt;
        private Point _curPt;
        private bool _dragging = false;

        public byte[] CapturedJpegBytes { get; private set; }

        public ScreenSnipForm()
        {
            Rectangle bounds = SystemInformation.VirtualScreen;
            _bgCapture = new Bitmap(Math.Max(1, bounds.Width), Math.Max(1, bounds.Height), PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(_bgCapture))
                g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;

            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };

            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
                }
                if (e.Button == MouseButtons.Left)
                {
                    _dragging = true;
                    _startPt = e.Location;
                    _curPt = e.Location;
                    Invalidate();
                }
            };

            MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (_dragging) { _curPt = e.Location; Invalidate(); }
            };

            MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (!_dragging || e.Button != MouseButtons.Left) return;
                _dragging = false;
                Rectangle sel = GetSelectionRect();
                if (sel.Width >= 16 && sel.Height >= 16)
                {
                    using (var crop = new Bitmap(sel.Width, sel.Height, PixelFormat.Format24bppRgb))
                    using (var g = Graphics.FromImage(crop))
                    {
                        g.DrawImage(_bgCapture, new Rectangle(0, 0, sel.Width, sel.Height), sel, GraphicsUnit.Pixel);
                        CapturedJpegBytes = ImageCompressionHelper.CompressToJpegBytes(crop, 1280, 86L);
                    }
                    DialogResult = (CapturedJpegBytes != null && CapturedJpegBytes.Length > 0) ? DialogResult.OK : DialogResult.Cancel;
                    Close();
                }
                else
                {
                    Invalidate();
                }
            };
        }

        private Rectangle GetSelectionRect()
        {
            int x = Math.Min(_startPt.X, _curPt.X);
            int y = Math.Min(_startPt.Y, _curPt.Y);
            int w = Math.Abs(_curPt.X - _startPt.X);
            int h = Math.Abs(_curPt.Y - _startPt.Y);
            return new Rectangle(x, y, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_bgCapture != null)
                e.Graphics.DrawImageUnscaled(_bgCapture, 0, 0);

            using (var dim = new SolidBrush(Color.FromArgb(115, 6, 10, 18)))
                e.Graphics.FillRectangle(dim, ClientRectangle);

            if (_dragging)
            {
                Rectangle sel = GetSelectionRect();
                if (sel.Width > 2 && sel.Height > 2 && _bgCapture != null)
                {
                    e.Graphics.DrawImage(_bgCapture, sel, sel, GraphicsUnit.Pixel);
                    using (var pen = new Pen(Color.FromArgb(0, 240, 255), 2f))
                        e.Graphics.DrawRectangle(pen, sel);
                }
            }

            using (var f = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var bg = new SolidBrush(Color.FromArgb(200, 14, 18, 28)))
            using (var br = new SolidBrush(Color.FromArgb(0, 240, 255)))
            {
                string tip = "Kéo chuột khoanh vùng màn hình muốn gửi cho AI  •  Nhấn ESC hoặc chuột phải để hủy";
                SizeF sz = e.Graphics.MeasureString(tip, f);
                float bx = Math.Max(20f, (Width - sz.Width) / 2f - 14f);
                e.Graphics.FillRectangle(bg, bx, 20f, sz.Width + 28f, sz.Height + 14f);
                e.Graphics.DrawString(tip, f, br, bx + 14f, 27f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _bgCapture != null) { _bgCapture.Dispose(); _bgCapture = null; }
            base.Dispose(disposing);
        }
    }
}
