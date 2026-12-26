using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum OledPaintTool
    {
        FreeDraw = 0,
        Highlighter = 1,
        Eraser = 2
    }

    public sealed class OledPaintCanvasForm : Form
    {
        private readonly Bitmap _canvas;
        private readonly Color _chroma = Color.FromArgb(2, 3, 4);
        private bool _drawing = false;
        private Point _lastPt;

        public OledPaintTool ActiveTool { get; set; }
        public Color ActiveColor { get; set; }
        public int BrushSize { get; set; }

        public OledPaintCanvasForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = _chroma;
            TransparencyKey = _chroma;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;

            _canvas = new Bitmap(Math.Max(1, Bounds.Width), Math.Max(1, Bounds.Height));
            using (var g = Graphics.FromImage(_canvas)) g.Clear(_chroma);

            ActiveTool = OledPaintTool.Highlighter;
            ActiveColor = Color.FromArgb(250, 204, 21);
            BrushSize = 4;

            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                _drawing = true;
                _lastPt = e.Location;
                DrawStroke(_lastPt, e.Location);
            };
            MouseMove += delegate(object s, MouseEventArgs e)
            {
                if (!_drawing) return;
                DrawStroke(_lastPt, e.Location);
                _lastPt = e.Location;
            };
            MouseUp += delegate { _drawing = false; };
        }

        private void DrawStroke(Point p1, Point p2)
        {
            using (var g = Graphics.FromImage(_canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (ActiveTool == OledPaintTool.Eraser)
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    using (var pen = new Pen(_chroma, 28f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, p1, p2);
                    }
                }
                else if (ActiveTool == OledPaintTool.Highlighter)
                {
                    // Translucent-look neon highlighter over chroma
                    Color hiCol = Color.FromArgb(210, ActiveColor.R, ActiveColor.G, ActiveColor.B);
                    using (var pen = new Pen(hiCol, 18f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, p1, p2);
                    }
                }
                else
                {
                    using (var pen = new Pen(ActiveColor, Math.Max(2f, BrushSize)))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, p1, p2);
                    }
                }
            }
            int pad = 34;
            int x = Math.Min(p1.X, p2.X) - pad;
            int y = Math.Min(p1.Y, p2.Y) - pad;
            int w = Math.Abs(p2.X - p1.X) + pad * 2;
            int h = Math.Abs(p2.Y - p1.Y) + pad * 2;
            Invalidate(new Rectangle(x, y, w, h));
        }

        public void ClearAll()
        {
            using (var g = Graphics.FromImage(_canvas)) g.Clear(_chroma);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.DrawImageUnscaled(_canvas, 0, 0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _canvas != null) _canvas.Dispose();
            base.Dispose(disposing);
        }
    }

    public sealed class OledPaintToolbarForm : Form
    {
        private readonly OledPaintCanvasForm _canvas;
        private readonly Button _btnHighlight;
        private readonly Button _btnDraw;
        private readonly Button _btnErase;
        private readonly Button _btnColor;

        public OledPaintToolbarForm(Point startLocation)
        {
            _canvas = new OledPaintCanvasForm();
            _canvas.Show();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = startLocation;
            Size = new Size(344, 48);
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(12, 18, 30);
            ForeColor = Color.White;

            Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var pen = new Pen(Color.FromArgb(0, 240, 255), 1.5f))
                    pe.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(6, 7, 6, 6),
                BackColor = Color.Transparent
            };

            _btnHighlight = MakeToolBtn("🖍 Highlight", Color.FromArgb(161, 98, 7), 80);
            _btnHighlight.Click += delegate { _canvas.ActiveTool = OledPaintTool.Highlighter; RefreshToolButtons(); };

            _btnDraw = MakeToolBtn("✏ Vẽ", Color.FromArgb(30, 41, 59), 54);
            _btnDraw.Click += delegate { _canvas.ActiveTool = OledPaintTool.FreeDraw; RefreshToolButtons(); };

            _btnErase = MakeToolBtn("⌫ Tẩy", Color.FromArgb(30, 41, 59), 58);
            _btnErase.Click += delegate { _canvas.ActiveTool = OledPaintTool.Eraser; RefreshToolButtons(); };

            _btnColor = MakeToolBtn("● Màu", _canvas.ActiveColor, 54);
            _btnColor.ForeColor = Color.Black;
            _btnColor.Click += delegate
            {
                using (var cd = new ColorDialog { Color = _canvas.ActiveColor, FullOpen = true })
                {
                    if (cd.ShowDialog(this) == DialogResult.OK)
                    {
                        _canvas.ActiveColor = cd.Color;
                        _btnColor.BackColor = cd.Color;
                        _btnColor.ForeColor = (cd.Color.R * 0.299 + cd.Color.G * 0.587 + cd.Color.B * 0.114 > 140) ? Color.Black : Color.White;
                    }
                }
            };

            var btnClear = MakeToolBtn("🗑 Xóa", Color.FromArgb(127, 29, 29), 52);
            btnClear.Click += delegate { _canvas.ClearAll(); SoundFx.PlayClick(); };

            var btnClose = MakeToolBtn("✕", Color.FromArgb(185, 28, 28), 30);
            btnClose.Click += delegate { Close(); };

            flow.Controls.Add(_btnHighlight);
            flow.Controls.Add(_btnDraw);
            flow.Controls.Add(_btnErase);
            flow.Controls.Add(_btnColor);
            flow.Controls.Add(btnClear);
            flow.Controls.Add(btnClose);
            Controls.Add(flow);

            RefreshToolButtons();
            BringToFront();
        }

        private void RefreshToolButtons()
        {
            _btnHighlight.BackColor = _canvas.ActiveTool == OledPaintTool.Highlighter ? Color.FromArgb(202, 138, 4) : Color.FromArgb(30, 41, 59);
            _btnDraw.BackColor = _canvas.ActiveTool == OledPaintTool.FreeDraw ? Color.FromArgb(14, 165, 233) : Color.FromArgb(30, 41, 59);
            _btnErase.BackColor = _canvas.ActiveTool == OledPaintTool.Eraser ? Color.FromArgb(168, 85, 247) : Color.FromArgb(30, 41, 59);
        }

        private static Button MakeToolBtn(string text, Color bg, int w)
        {
            var b = new Button
            {
                Text = text,
                Width = w,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 3, 0),
                UseMnemonic = false
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (!_canvas.IsDisposed) _canvas.Close(); } catch { }
            base.OnFormClosed(e);
        }
    }

    /// <summary>
    /// Lightweight click-through glowing focus border around the primary screen during Deep Work Lock-in.
    /// </summary>
    public sealed class DeepWorkBorderForm : Form
    {
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x20 | 0x80; // WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        public DeepWorkBorderForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            Color chroma = Color.FromArgb(2, 3, 4);
            BackColor = chroma;
            TransparencyKey = chroma;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var glow = new Pen(Color.FromArgb(140, 0, 240, 255), 8f))
                e.Graphics.DrawRectangle(glow, 3, 3, Width - 7, Height - 7);
            using (var inner = new Pen(Color.FromArgb(255, 56, 189, 248), 2.5f))
                e.Graphics.DrawRectangle(inner, 3, 3, Width - 7, Height - 7);
        }
    }
}
