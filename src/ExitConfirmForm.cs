using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum ExitDecision
    {
        StayAndPlayGame,
        StayProtected,
        TimedPause15Min,
        ConfirmExit,
        PermanentPaidExit
    }

    public class ExitConfirmForm : Form
    {
        private readonly OledRobotControl _oled;
        private readonly Timer _cooldownTimer;
        private readonly Label _lblCountdown;
        private readonly TextBox _txtConfirmPhrase;
        private readonly Button _btnPause15;
        private readonly Button _btnConfirmExit;
        private readonly Button _btnPaidExitNow;
        private int _secondsRemaining = 60;
        private const string RequiredPhrase = "toi can lam viec";

        public ExitDecision Decision { get; private set; }

        public ExitConfirmForm(RobotCharacter ch, int cleanDays, int xp, int coins)
        {
            Decision = ExitDecision.StayProtected;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = Color.FromArgb(16, 20, 30);
            Size = new Size(600, 444);
            DoubleBuffered = true;

            Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(251, 146, 60), 2.5f))
                    e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            };

            _oled = new OledRobotControl
            {
                Location = new Point(16, 16), Size = new Size(200, 185),
                Character = ch, Mood = OledMood.Pleading, IsSpeaking = true, ShowCaptionInsideOled = false
            };
            Controls.Add(_oled);

            Controls.Add(new Label
            {
                Text = "CHỜ HẠ NHIỆT 60 GIÂY (BẢO VỆ KỶ LUẬT)",
                ForeColor = Color.FromArgb(253, 186, 116), Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                Location = new Point(230, 16), Size = new Size(354, 28), UseMnemonic = false
            });

            Controls.Add(new Label
            {
                Text = string.Format(
                    "Bạn đang có chuỗi {0} ngày • {1} XP • {2} Gold.\nCơn bốc đồng thường tự biến mất sau 60 giây. Nếu bạn thật sự cần tạm nghỉ hoặc thoát để làm việc/họp, hãy đợi hết 60s (giữ cửa sổ này đang mở) và gõ: \"toi can lam viec\".",
                    cleanDays, xp, coins),
                ForeColor = Color.FromArgb(241, 245, 249), Font = new Font("Segoe UI", 9.2f),
                Location = new Point(230, 48), Size = new Size(352, 86), UseMnemonic = false
            });

            _lblCountdown = new Label
            {
                Text = "⏳ Đếm ngược hạ nhiệt: 60 giây...",
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(230, 138), Size = new Size(352, 24), UseMnemonic = false
            };
            Controls.Add(_lblCountdown);

            Controls.Add(new Label
            {
                Text = "Gõ chính xác câu cam kết để mở khóa nút:",
                ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f),
                Location = new Point(230, 164), Size = new Size(352, 18), UseMnemonic = false
            });

            _txtConfirmPhrase = new TextBox
            {
                Location = new Point(230, 184), Size = new Size(352, 26),
                BackColor = Color.FromArgb(28, 36, 52), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f), BorderStyle = BorderStyle.FixedSingle
            };
            _txtConfirmPhrase.TextChanged += delegate { UpdateUnlockButtons(); };
            Controls.Add(_txtConfirmPhrase);

            var btnStayPlay = new Button
            {
                Text = "🎮 Ở lại & Chơi trò chơi ngay",
                Size = new Size(278, 38), Location = new Point(16, 224), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 185, 129), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false
            };
            btnStayPlay.FlatAppearance.BorderSize = 0;
            btnStayPlay.Click += delegate { SoundFx.PlaySelect(); Decision = ExitDecision.StayAndPlayGame; DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnStayPlay);

            var btnStay = new Button
            {
                Text = "🛡 Ở lại tiếp tục tập trung",
                Size = new Size(280, 38), Location = new Point(304, 224), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 184, 212), ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false
            };
            btnStay.FlatAppearance.BorderSize = 0;
            btnStay.Click += delegate { SoundFx.PlaySelect(); Decision = ExitDecision.StayProtected; DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnStay);

            _btnPause15 = new Button
            {
                Text = "⏸ Tạm nghỉ 15 phút (Tự bật lại) — Chờ 60s",
                Size = new Size(568, 36), Location = new Point(16, 274), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 48, 66), ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand, Enabled = false, UseMnemonic = false
            };
            _btnPause15.FlatAppearance.BorderSize = 0;
            _btnPause15.Click += delegate { SoundFx.PlayClick(); Decision = ExitDecision.TimedPause15Min; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(_btnPause15);

            _btnConfirmExit = new Button
            {
                Text = "🔌 Thoát hẳn hợp lệ (Không bị phạt) — Chờ 60s",
                Size = new Size(568, 34), Location = new Point(16, 320), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 34, 40), ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.8f), Cursor = Cursors.Hand, Enabled = false, UseMnemonic = false
            };
            _btnConfirmExit.FlatAppearance.BorderSize = 0;
            _btnConfirmExit.Click += delegate { SoundFx.PlayClick(); Decision = ExitDecision.ConfirmExit; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(_btnConfirmExit);

            _btnPaidExitNow = new Button
            {
                Text = "⚠ Thoát hẳn NGAY (Không tự bật lại — Mất hết Gold & Lùi 1 ngày ĐỎ)",
                Size = new Size(568, 36), Location = new Point(16, 362), FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(127, 29, 29), ForeColor = Color.FromArgb(254, 226, 226),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Cursor = Cursors.Hand, UseMnemonic = false
            };
            _btnPaidExitNow.FlatAppearance.BorderSize = 1;
            _btnPaidExitNow.FlatAppearance.BorderColor = Color.FromArgb(248, 113, 113);
            _btnPaidExitNow.Click += delegate { SoundFx.PlayClick(); Decision = ExitDecision.PermanentPaidExit; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(_btnPaidExitNow);

            Controls.Add(new Label
            {
                Text = "Lưu ý: End Task bằng Task Manager sẽ tự mở lại ngay (-50 Gold & lùi 1 ngày Hào quang)!",
                ForeColor = Color.FromArgb(248, 113, 113), Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
                Location = new Point(16, 408), Size = new Size(568, 22), TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false
            });

            _cooldownTimer = new Timer { Interval = 1000 };
            _cooldownTimer.Tick += OnCooldownTick;
            _cooldownTimer.Start();
            UpdateUnlockButtons();
        }

        private void OnCooldownTick(object sender, EventArgs e)
        {
            if (_secondsRemaining <= 0)
            {
                _cooldownTimer.Stop();
                UpdateUnlockButtons();
                return;
            }

            if (ContainsFocus || Form.ActiveForm == this)
            {
                _secondsRemaining--;
            }
            else
            {
                _lblCountdown.Text = string.Format("⏸ Tạm dừng ở {0}s (Hãy bấm vào cửa sổ này để đếm tiếp!)", _secondsRemaining);
                _lblCountdown.ForeColor = Color.FromArgb(251, 191, 36);
                return;
            }

            UpdateUnlockButtons();
        }

        public void SetInitialCooldownSeconds(int seconds)
        {
            _secondsRemaining = Math.Max(15, seconds);
            UpdateUnlockButtons();
        }

        public void SetCooldownForTest(int seconds, string phrase)
        {
            _secondsRemaining = seconds;
            _txtConfirmPhrase.Text = phrase ?? "";
            UpdateUnlockButtons();
        }

        private void UpdateUnlockButtons()
        {
            bool timeDone = _secondsRemaining <= 0;
            bool phraseOk = string.Equals((_txtConfirmPhrase.Text ?? "").Trim(), RequiredPhrase, StringComparison.OrdinalIgnoreCase);

            if (timeDone && phraseOk)
            {
                _lblCountdown.Text = "✅ Đã mở khóa! Bạn có thể chọn Tạm nghỉ 15p hoặc Thoát hợp lệ.";
                _lblCountdown.ForeColor = Color.FromArgb(52, 211, 153);

                _btnPause15.Enabled = true;
                _btnPause15.BackColor = Color.FromArgb(217, 119, 6);
                _btnPause15.ForeColor = Color.White;
                _btnPause15.Text = "⏸ Tạm nghỉ 15 phút (Sau 15p tự bật bảo vệ lại)";

                _btnConfirmExit.Enabled = true;
                _btnConfirmExit.BackColor = Color.FromArgb(153, 27, 27);
                _btnConfirmExit.ForeColor = Color.White;
                _btnConfirmExit.Text = "🔌 Thoát hẳn hợp lệ (Không bị phạt)";
            }
            else
            {
                if (timeDone)
                {
                    _lblCountdown.Text = "✅ Hết 60s! Hãy gõ đúng: \"toi can lam viec\"";
                    _lblCountdown.ForeColor = Color.FromArgb(250, 204, 21);
                }
                else
                {
                    _lblCountdown.Text = string.Format("⏳ Đếm ngược hạ nhiệt: Còn {0} giây...", _secondsRemaining);
                    _lblCountdown.ForeColor = Color.FromArgb(0, 240, 255);
                }

                _btnPause15.Enabled = false;
                _btnPause15.BackColor = Color.FromArgb(40, 48, 66);
                _btnPause15.ForeColor = Color.FromArgb(148, 163, 184);
                _btnPause15.Text = timeDone ? "⏸ Tạm nghỉ 15p (Gõ câu cam kết ở trên)" : string.Format("⏸ Tạm nghỉ 15 phút — Chờ {0}s", _secondsRemaining);

                _btnConfirmExit.Enabled = false;
                _btnConfirmExit.BackColor = Color.FromArgb(52, 34, 40);
                _btnConfirmExit.ForeColor = Color.FromArgb(148, 163, 184);
                _btnConfirmExit.Text = timeDone ? "🔌 Thoát hẳn (Gõ câu cam kết ở trên)" : string.Format("🔌 Thoát hẳn hợp lệ — Chờ {0}s", _secondsRemaining);
            }
        }

        public void SetSpeaking(bool speaking) { if (!IsDisposed && _oled != null) _oled.IsSpeaking = speaking; }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _cooldownTimer != null) { _cooldownTimer.Stop(); _cooldownTimer.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
