using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class SpotlightStep
    {
        public Control Target { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
    }

    public sealed class SpotlightGuideForm : Form
    {
        private readonly List<SpotlightStep> _steps;
        private readonly Panel _card;
        private readonly Label _lblStep;
        private readonly Label _lblTitle;
        private readonly Label _lblDesc;
        private readonly Button _btnPrev;
        private readonly Button _btnNext;
        private int _index = 0;

        public SpotlightGuideForm(Form ownerForm, List<SpotlightStep> steps)
        {
            _steps = steps ?? new List<SpotlightStep>();
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = ownerForm != null ? ownerForm.Bounds : Screen.PrimaryScreen.WorkingArea;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(4, 6, 12);
            Opacity = 0.88;
            KeyPreview = true;

            _card = new Panel
            {
                Size = new Size(340, 148),
                BackColor = Color.FromArgb(15, 23, 42)
            };
            _card.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var pen = new Pen(Color.FromArgb(0, 240, 255), 2f))
                    pe.Graphics.DrawRectangle(pen, 1, 1, _card.Width - 2, _card.Height - 2);
            };

            _lblStep = new Label
            {
                Location = new Point(14, 10),
                Size = new Size(260, 18),
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                UseMnemonic = false
            };
            _lblTitle = new Label
            {
                Location = new Point(14, 29),
                Size = new Size(312, 24),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                UseMnemonic = false
            };
            _lblDesc = new Label
            {
                Location = new Point(14, 56),
                Size = new Size(312, 46),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9.0f),
                UseMnemonic = false
            };

            _btnPrev = MakeBtn("← Trước", Color.FromArgb(51, 65, 85), 82);
            _btnPrev.Location = new Point(14, 108);
            _btnPrev.Click += delegate { if (_index > 0) { _index--; RefreshStep(); } };

            _btnNext = MakeBtn("Tiếp →", Color.FromArgb(14, 165, 233), 94);
            _btnNext.Location = new Point(104, 108);
            _btnNext.Click += delegate
            {
                if (_index + 1 < _steps.Count) { _index++; RefreshStep(); }
                else Close();
            };

            var btnSkip = MakeBtn("Bỏ qua", Color.FromArgb(127, 29, 29), 74);
            btnSkip.Location = new Point(252, 108);
            btnSkip.Click += delegate { Close(); };

            _card.Controls.Add(_lblStep);
            _card.Controls.Add(_lblTitle);
            _card.Controls.Add(_lblDesc);
            _card.Controls.Add(_btnPrev);
            _card.Controls.Add(_btnNext);
            _card.Controls.Add(btnSkip);
            Controls.Add(_card);

            KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Escape) Close();
                else if (ke.KeyCode == Keys.Right || ke.KeyCode == Keys.Enter) _btnNext.PerformClick();
                else if (ke.KeyCode == Keys.Left) _btnPrev.PerformClick();
            };

            RefreshStep();
        }

        private Rectangle GetCurrentTargetRect()
        {
            if (_steps.Count == 0 || _index < 0 || _index >= _steps.Count) return Rectangle.Empty;
            Control t = _steps[_index].Target;
            if (t == null || t.IsDisposed || !t.Visible)
                return new Rectangle(Width / 2 - 60, Height / 2 - 30, 120, 60);
            Point scr = t.PointToScreen(Point.Empty);
            Point loc = PointToClient(scr);
            return new Rectangle(loc.X - 8, loc.Y - 8, t.Width + 16, t.Height + 16);
        }

        private void RefreshStep()
        {
            if (_steps.Count == 0) { Close(); return; }
            SpotlightStep st = _steps[_index];
            _lblStep.Text = string.Format("HƯỚNG DẪN {0}/{1}", _index + 1, _steps.Count);
            _lblTitle.Text = st.Title ?? "";
            _lblDesc.Text = st.Description ?? "";
            _btnPrev.Enabled = _index > 0;
            _btnNext.Text = (_index + 1 < _steps.Count) ? "Tiếp →" : "Xong ✔";

            Rectangle r = GetCurrentTargetRect();
            int cx = Math.Max(12, Math.Min(Width - _card.Width - 12, r.Left));
            int cy = (r.Bottom + 16 + _card.Height < Height) ? (r.Bottom + 16) : Math.Max(12, r.Top - _card.Height - 16);
            _card.Location = new Point(cx, cy);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle r = GetCurrentTargetRect();
            if (r.IsEmpty) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var gp = new GraphicsPath())
            {
                gp.AddRectangle(new Rectangle(0, 0, Width, Height));
                gp.AddEllipse(r.X - 6, r.Y - 6, r.Width + 12, r.Height + 12);
                using (var dim = new SolidBrush(Color.FromArgb(190, 2, 6, 18)))
                    e.Graphics.FillPath(dim, gp);
            }
            using (var glow = new Pen(Color.FromArgb(120, 0, 240, 255), 8f))
                e.Graphics.DrawEllipse(glow, r.X - 6, r.Y - 6, r.Width + 12, r.Height + 12);
            using (var ring = new Pen(Color.FromArgb(0, 240, 255), 2.5f))
                e.Graphics.DrawEllipse(ring, r.X - 6, r.Y - 6, r.Width + 12, r.Height + 12);
        }

        private static Button MakeBtn(string text, Color bg, int w)
        {
            var b = new Button
            {
                Text = text,
                Width = w,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}
