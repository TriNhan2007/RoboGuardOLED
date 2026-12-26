using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class OledAlertForm : Form
    {
        private readonly Timer _closeTimer;
        private readonly ProgressBar _countdownBar;
        private readonly OledRobotControl _oled;
        private int _remainingMs = 5600;
        private const int TotalMs = 5600;

        public event Action DefenseBreathingRequested;
        public event Action DefenseCuteAnimalsRequested;
        public event Action DefenseChatRequested;

        protected override bool ShowWithoutActivation { get { return true; } }

        public OledAlertForm(RobotCharacter character, string titleText, string sourceText, string reasonText, string actionText)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(14, 10, 14);
            Size = new Size(640, 272);
            DoubleBuffered = true;

            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(workArea.Left + (workArea.Width - Width) / 2, workArea.Top + 34);

            Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(255, 46, 76), 2.5f))
                    e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            };

            _oled = new OledRobotControl
            {
                Location = new Point(14, 14), Size = new Size(216, 174),
                Character = character, Mood = OledMood.Alert18Plus, IsSpeaking = true, ShowCaptionInsideOled = false
            };
            Controls.Add(_oled);

            Controls.Add(new Label
            {
                Text = "CẢNH BÁO: PHÁT HIỆN NỘI DUNG NHẠY CẢM",
                ForeColor = Color.FromArgb(255, 75, 100), Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Location = new Point(244, 18), Size = new Size(350, 26)
            });

            var btnClose = new Button
            {
                Text = "X", FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 20, 28), Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(Width - 40, 14), Size = new Size(26, 26), TabStop = false
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            Controls.Add(new Label
            {
                Text = "\"Đừng để cám dỗ nhất thời làm mất chuỗi ngày sạch của bạn! Mình đóng ngay để bảo vệ bạn nha!\"",
                ForeColor = Color.FromArgb(254, 226, 226), Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                Location = new Point(244, 48), Size = new Size(380, 42)
            });

            Controls.Add(new Label { Text = "Nguồn: " + sourceText, ForeColor = Color.FromArgb(252, 165, 165), Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(244, 96), Size = new Size(380, 22) });
            Controls.Add(new Label { Text = "Cửa sổ: " + Truncate(titleText, 54), ForeColor = Color.FromArgb(209, 213, 219), Font = new Font("Segoe UI", 9f), Location = new Point(244, 120), Size = new Size(380, 20) });
            Controls.Add(new Label { Text = "Dấu hiệu (đã che): " + reasonText, ForeColor = Color.FromArgb(156, 163, 175), Font = new Font("Segoe UI", 9f), Location = new Point(244, 142), Size = new Size(380, 20) });
            Controls.Add(new Label { Text = "Xử lý: " + actionText, ForeColor = Color.FromArgb(0, 240, 255), Font = new Font("Segoe UI", 10f, FontStyle.Bold), Location = new Point(244, 166), Size = new Size(380, 24) });

            _countdownBar = new ProgressBar { Location = new Point(14, 198), Size = new Size(612, 8), Maximum = TotalMs, Value = TotalMs };
            Controls.Add(_countdownBar);

            // 3-Minute Rapid Defense quick actions right inside alert popup
            Controls.Add(new Label
            {
                Text = "Phòng thủ nhanh 3 phút (Cắt cơn ngay):",
                ForeColor = Color.FromArgb(248, 250, 252), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Location = new Point(14, 214), Size = new Size(230, 20)
            });

            var btnBreathe = MakeDefenseBtn("Chơi trò 5p", Color.FromArgb(124, 58, 237), 246, 212, 114);
            btnBreathe.Click += delegate { _closeTimer.Stop(); if (DefenseBreathingRequested != null) DefenseBreathingRequested(); Close(); };
            var btnCute = MakeDefenseBtn("Động vật cute", Color.FromArgb(219, 39, 119), 368, 212, 124);
            btnCute.Click += delegate { _closeTimer.Stop(); if (DefenseCuteAnimalsRequested != null) DefenseCuteAnimalsRequested(); Close(); };
            var btnTalk = MakeDefenseBtn("Kể Robot nghe", Color.FromArgb(0, 184, 212), 500, 212, 126);
            btnTalk.Click += delegate { _closeTimer.Stop(); if (DefenseChatRequested != null) DefenseChatRequested(); Close(); };
            Controls.Add(btnBreathe);
            Controls.Add(btnCute);
            Controls.Add(btnTalk);

            Controls.Add(new Label
            {
                Text = "RoboGuard OLED tự động thu gọn thông báo sau vài giây.",
                ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.2f),
                Location = new Point(14, 246), Size = new Size(420, 18)
            });

            _closeTimer = new Timer { Interval = 100 };
            _closeTimer.Tick += delegate
            {
                _remainingMs -= 100;
                if (_remainingMs <= 0) { _closeTimer.Stop(); Close(); }
                else _countdownBar.Value = Math.Max(0, _remainingMs);
            };
            _closeTimer.Start();
        }

        private static Button MakeDefenseBtn(string text, Color bg, int x, int y, int w)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(w, 28),
                BackColor = bg, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Cursor = Cursors.Hand, TabStop = false
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public void SetSpeaking(bool speaking) { if (!IsDisposed && _oled != null) _oled.IsSpeaking = speaking; }

        private static string Truncate(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return "(Không xác định)";
            return s.Length <= maxLen ? s : s.Substring(0, maxLen - 3) + "...";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _closeTimer != null) _closeTimer.Dispose();
            base.Dispose(disposing);
        }
    }
}
