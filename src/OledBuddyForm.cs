using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class OledBuddyForm : Form
    {
        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);
        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        private readonly OledRobotControl _oled;
        private readonly Button _btnSos;
        private readonly Button _btnPlan;
        private readonly Button _btnBreathe;
        private readonly Button _btnVolume;
        private readonly OledCircleCloseButton _btnCloseBuddy;
        private readonly OledCircleCloseButton _btnPermanentExit;
        private bool _permanentExitHidden = false;
        private readonly Timer _haloTimer;
        private readonly Stopwatch _animClock = Stopwatch.StartNew();
        private float _phaseSec = 0f;
        private DateTime _lastBatteryCheckUtc = DateTime.MinValue;
        private bool _cachedOnBattery = false;
        private bool _timerPeriodAcquired = false;
        private string _langCode = "vi";
        private static readonly Font BubbleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private int _volumePercent = 88;
        private int _lastNonZeroVolume = 88;
        private ToolStripDropDown _volumePopup;
        private Label _lblVolumeHeader;
        private OledVolumeSlider _volumeSlider;

        private int _haloTick = 0;
        private int _auraDay = 0;
        private string _equippedAccessoryId = "";
        private string _speechBubbleText = "";
        private Color _speechBubbleColor = Color.FromArgb(0, 240, 255);
        private int _speechBubbleTicks = 0;
        private int _measuredBubbleH = 0;

        private Point _dragStart;
        private bool _dragging = false;
        private bool _moved = false;
        private bool _allowClose = false;
        private bool _isHovered = false;
        private bool _isMuted = false;
        private bool _miniPetMode = false;
        private Size _savedNormalSize = new Size(330, 290);
        private DateTime _speechBubbleUntilUtc = DateTime.MinValue;
        private ToolStripMenuItem _openDashMenuItem;
        private ToolStripMenuItem _animalsMenuItem;
        private ToolStripMenuItem _tutorSelMenuItem;
        private ToolStripMenuItem _tutorSnipMenuItem;
        private ToolStripMenuItem _qrScanMenuItem;
        private ToolStripMenuItem _sosCameraMenuItem;
        private ToolStripMenuItem _sleepMenuItem;
        private ToolStripMenuItem _muteMenuItem;
        private ToolStripMenuItem _miniPetMenuItem;
        private ToolStripMenuItem _alwaysOnMenuItem;
        private int _petLastX = -1;
        private int _petLastDir = 0;
        private int _petReversals = 0;
        private DateTime _petResetUtc = DateTime.MinValue;
        private int _shakeLastDx = 0;
        private int _shakeCount = 0;
        private DateTime _shakeResetUtc = DateTime.MinValue;
        private DateTime _lastPetReactUtc = DateTime.MinValue;
        private DateTime _petWaveUntilUtc = DateTime.MinValue;
        private Color _petWaveColor = Color.FromArgb(244, 114, 182);
        private int _petCycleIdx = 0;
        private int _lastPetStyleIdx = 0;

        public event Action BuddyClicked;
        public event Action OpenDashboardRequested;
        public event Action CuteAnimalsRequested;
        public event Action SosCameraRequested;
        public event Action CalendarRequested;
        public event Action PlanGoalsRequested;
        public event Action DeepBreatheRequested;
        public event Action PaintOverlayRequested;
        public event Action<Rectangle> BuddyMoved;
        public event Action ToggleSleepRequested;
        public event Action ToggleMuteRequested;
        public event Action CloseBuddyRequested;
        public event Action PermanentExitRequested;
        public event Action<int, bool> VolumeChanged;
        public event Action<int, int> BuddyResized;
        public event Action BuddyPetted;
        public event Action BuddyShaken;
        public event Action TutorExplainSelectionRequested;
        public event Action TutorSnipRequested;
        public event Action QrScanScreenRequested;

        public void AllowClose() { _allowClose = true; }

        protected override bool ShowWithoutActivation { get { return true; } }

        public OledBuddyForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            MinimumSize = new Size(148, 130);
            MaximumSize = new Size(720, 660);
            Size = new Size(330, 290);
            Color chroma = Color.FromArgb(1, 2, 3);
            BackColor = chroma;
            TransparencyKey = chroma;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(workArea.Right - Width - 12, workArea.Bottom - Height - 12);

            _oled = new OledRobotControl
            {
                Location = new Point(78, 106),
                Size = new Size(174, 112),
                Mood = OledMood.Guarding,
                ShowCaptionInsideOled = false,
                DrawGearInside = false,
                ExternalClockOnly = true
            };
            Controls.Add(_oled);

            _btnSos = new Button
            {
                Text = "Lịch",
                Size = new Size(72, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(14, 116, 144),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false,
                TabStop = false
            };
            _btnSos.FlatAppearance.BorderSize = 1;
            _btnSos.FlatAppearance.BorderColor = Color.FromArgb(56, 189, 248);
            _btnSos.FlatAppearance.MouseOverBackColor = Color.FromArgb(2, 132, 199);
            _btnSos.Click += delegate
            {
                SoundFx.PlaySelect();
                if (CalendarRequested != null) CalendarRequested();
                else if (SosCameraRequested != null) SosCameraRequested();
            };
            var tip = new ToolTip();
            tip.SetToolTip(_btnSos, "Mở Lịch sự kiện & nhắc nhở");
            Controls.Add(_btnSos);

            _btnPlan = new Button
            {
                Text = "Kế hoạch",
                Size = new Size(76, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(88, 28, 135),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false,
                TabStop = false
            };
            _btnPlan.FlatAppearance.BorderSize = 1;
            _btnPlan.FlatAppearance.BorderColor = Color.FromArgb(192, 132, 252);
            _btnPlan.FlatAppearance.MouseOverBackColor = Color.FromArgb(107, 33, 168);
            _btnPlan.Click += delegate
            {
                SoundFx.PlaySelect();
                if (PlanGoalsRequested != null) PlanGoalsRequested();
            };
            tip.SetToolTip(_btnPlan, "Mục tiêu & Kế hoạch (Hôm nay → 10 năm)");
            Controls.Add(_btnPlan);

            _btnBreathe = new Button
            {
                Text = "Thở sâu",
                Size = new Size(72, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(6, 95, 70),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false,
                TabStop = false
            };
            _btnBreathe.FlatAppearance.BorderSize = 1;
            _btnBreathe.FlatAppearance.BorderColor = Color.FromArgb(52, 211, 153);
            _btnBreathe.FlatAppearance.MouseOverBackColor = Color.FromArgb(4, 120, 87);
            _btnBreathe.Click += delegate
            {
                SoundFx.PlaySelect();
                _oled.TriggerBurst(Color.FromArgb(52, 211, 153), 12);
                if (DeepBreatheRequested != null) DeepBreatheRequested();
            };
            tip.SetToolTip(_btnBreathe, "Bài tập thở sâu 4-4-6 cắt cơn căng thẳng");
            Controls.Add(_btnBreathe);

            _btnVolume = new Button
            {
                Name = "btnFloatingVolume",
                Text = "🔊",
                Size = new Size(24, 22),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(14, 34, 52),
                ForeColor = Color.FromArgb(125, 249, 255),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false,
                TabStop = false
            };
            _btnVolume.FlatAppearance.BorderSize = 1;
            _btnVolume.FlatAppearance.BorderColor = Color.FromArgb(0, 184, 212);
            _btnVolume.FlatAppearance.MouseOverBackColor = Color.FromArgb(20, 52, 78);
            _btnVolume.FlatAppearance.MouseDownBackColor = Color.FromArgb(12, 26, 40);
            _btnVolume.MouseDown += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Right)
                {
                    int next = _volumePercent > 0 ? 0 : Math.Max(25, _lastNonZeroVolume);
                    ApplyVolumeFromUi(next, true);
                    SoundFx.PlayClick();
                    return;
                }
                if (me.Button == MouseButtons.Left)
                {
                    SoundFx.PlayClick();
                    ToggleVolumePopup();
                }
            };
            tip.SetToolTip(_btnVolume, "Bấm trái: Chỉnh âm lượng (0–100%) • Bấm phải: Tắt/Bật tiếng nhanh");
            Controls.Add(_btnVolume);

            _btnPermanentExit = new OledCircleCloseButton
            {
                Name = "btnFloatingPermanentExit",
                Size = new Size(22, 22),
                CircleBackColor = Color.FromArgb(220, 38, 38),
                CircleHoverColor = Color.FromArgb(239, 68, 68),
                CircleDownColor = Color.FromArgb(153, 27, 27),
                CircleBorderColor = Color.FromArgb(254, 202, 202),
                CrossColor = Color.White,
                TabStop = false
            };
            _btnPermanentExit.Click += delegate
            {
                SoundFx.PlayClick();
                var h = PermanentExitRequested;
                if (h != null) h();
            };
            tip.SetToolTip(_btnPermanentExit, "Thoát hẳn RoboGuard (Xác nhận bỏ cuộc • Lùi 1 ngày đỏ & mất Gold & khóa Shop hôm nay)");
            Controls.Add(_btnPermanentExit);

            _btnCloseBuddy = new OledCircleCloseButton
            {
                Name = "btnFloatingClose",
                Text = "✕",
                Size = new Size(22, 22),
                CircleBackColor = Color.FromArgb(24, 30, 46),
                CircleHoverColor = Color.FromArgb(51, 65, 85),
                CircleDownColor = Color.FromArgb(15, 23, 42),
                CircleBorderColor = Color.FromArgb(100, 116, 139),
                CrossColor = Color.FromArgb(226, 232, 240),
                TabStop = false
            };
            _btnCloseBuddy.Click += delegate
            {
                SoundFx.PlayClick();
                var h = CloseBuddyRequested;
                if (h != null) h();
            };
            tip.SetToolTip(_btnCloseBuddy, "Ẩn OLED nổi & Mở màn hình RoboGuard OLED");
            Controls.Add(_btnCloseBuddy);

            LayoutBuddyControls();

            var menu = new ContextMenuStrip();
            _openDashMenuItem = new ToolStripMenuItem("Mở màn hình RoboGuard OLED", null, delegate { SoundFx.PlayClick(); if (OpenDashboardRequested != null) OpenDashboardRequested(); });
            _animalsMenuItem = new ToolStripMenuItem("🐾 Chọn Động vật dễ thương", null, delegate { SoundFx.PlayClick(); if (CuteAnimalsRequested != null) CuteAnimalsRequested(); });
            _sosCameraMenuItem = new ToolStripMenuItem("SOS — Chọn trò chơi giải tỏa (5 phút)", null, delegate { SoundFx.PlaySelect(); if (SosCameraRequested != null) SosCameraRequested(); });
            _tutorSelMenuItem = new ToolStripMenuItem("Gia sư AI: Giải thích chữ đang chọn", null, delegate { SoundFx.PlayClick(); if (TutorExplainSelectionRequested != null) TutorExplainSelectionRequested(); });
            _tutorSnipMenuItem = new ToolStripMenuItem("Gia sư AI: Chụp vùng tài liệu & Giải thích", null, delegate { SoundFx.PlayClick(); if (TutorSnipRequested != null) TutorSnipRequested(); });
            _qrScanMenuItem = new ToolStripMenuItem("Quét mã QR trên màn hình", null, delegate { SoundFx.PlayClick(); if (QrScanScreenRequested != null) QrScanScreenRequested(); });
            _sleepMenuItem = new ToolStripMenuItem("😴 Cho Robot ngủ tạm 5 phút", null, delegate { SoundFx.PlayClick(); if (ToggleSleepRequested != null) ToggleSleepRequested(); });
            _muteMenuItem = new ToolStripMenuItem("Im lặng (Không trò chuyện)", null, delegate { SoundFx.PlayClick(); if (ToggleMuteRequested != null) ToggleMuteRequested(); });
            _miniPetMenuItem = new ToolStripMenuItem("Thu gọn Mini-Pet góc Taskbar", null, delegate { SoundFx.PlayClick(); ToggleMiniPetMode(); });
            _alwaysOnMenuItem = new ToolStripMenuItem("Luôn đồng hành (Tắt khi Sleep / Shutdown)") { Enabled = false };
            menu.Items.Add(_openDashMenuItem);
            menu.Items.Add(new ToolStripMenuItem("🖍 Paint / Highlight nổi", null, delegate { SoundFx.PlayClick(); if (PaintOverlayRequested != null) PaintOverlayRequested(); }));
            menu.Items.Add(_sosCameraMenuItem);
            menu.Items.Add(_animalsMenuItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_tutorSelMenuItem);
            menu.Items.Add(_tutorSnipMenuItem);
            menu.Items.Add(_qrScanMenuItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_sleepMenuItem);
            menu.Items.Add(_muteMenuItem);
            menu.Items.Add(_miniPetMenuItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_alwaysOnMenuItem);
            ContextMenuStrip = menu;

            MouseDown += StartDrag;
            MouseMove += ContinueDrag;
            MouseUp += EndDrag;
            MouseEnter += delegate { _isHovered = true; UpdateHaloInterval(); };
            MouseLeave += delegate { _isHovered = false; UpdateHaloInterval(); };
            LocationChanged += delegate
            {
                var h = BuddyMoved;
                if (h != null && !IsDisposed) h(Bounds);
            };

            _oled.MouseDown += StartDrag;
            _oled.MouseMove += ContinueDrag;
            _oled.MouseMove += OnMousePetMove;
            _oled.MouseUp += EndDrag;
            _oled.MouseEnter += delegate { _isHovered = true; UpdateHaloInterval(); };
            _oled.MouseLeave += delegate { _isHovered = false; UpdateHaloInterval(); };
            _oled.DoubleClick += delegate { if (OpenDashboardRequested != null) OpenDashboardRequested(); };

            try { if (!_timerPeriodAcquired) { timeBeginPeriod(2); _timerPeriodAcquired = true; } } catch { }
            _haloTimer = new Timer { Interval = 16 };
            _haloTimer.Tick += delegate
            {
                if (!Visible) return;
                UpdateHaloInterval();

                _phaseSec = (float)_animClock.Elapsed.TotalSeconds;
                bool oledStep = _oled.StepExternalFrame(_phaseSec);

                bool hasBubble = !string.IsNullOrEmpty(_speechBubbleText) && DateTime.UtcNow < _speechBubbleUntilUtc;
                if (!hasBubble && !string.IsNullOrEmpty(_speechBubbleText))
                {
                    _speechBubbleText = "";
                    _speechBubbleTicks = 0;
                    LayoutBuddyControls();
                    Invalidate(false);
                    if (oledStep) _oled.Invalidate();
                    return;
                }

                bool hasPetWave = DateTime.UtcNow < _petWaveUntilUtc;
                bool hasExterior = (_auraDay > 0 || !string.IsNullOrEmpty(_equippedAccessoryId) || hasPetWave);
                if (!hasBubble && !hasExterior && !_isHovered && !oledStep) return;

                _haloTick++;
                if (oledStep) _oled.Invalidate();
                if (hasBubble)
                {
                    Invalidate(false);
                }
                else if (hasExterior || _isHovered)
                {
                    Rectangle dirty = Rectangle.Inflate(_oled.Bounds, 40, 44);
                    dirty.Intersect(ClientRectangle);
                    Invalidate(dirty, false);
                }
            };
            _haloTimer.Start();
        }

        private void StartDrag(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _dragging = true; _moved = false; _dragStart = Cursor.Position; }
        }

        private void ContinueDrag(object s, MouseEventArgs e)
        {
            if (_dragging)
            {
                Point cur = Cursor.Position;
                int dx = cur.X - _dragStart.X;
                int dy = cur.Y - _dragStart.Y;
                if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3)
                {
                    _moved = true;
                    Location = new Point(Location.X + dx, Location.Y + dy);
                    _dragStart = cur;

                    DateTime now = DateTime.UtcNow;
                    if (now > _shakeResetUtc) _shakeCount = 0;
                    _shakeResetUtc = now.AddMilliseconds(900);
                    if ((dx > 12 && _shakeLastDx < -12) || (dx < -12 && _shakeLastDx > 12))
                    {
                        _shakeCount++;
                        if (_shakeCount >= 4 && (now - _lastPetReactUtc).TotalSeconds > 2.5)
                        {
                            _shakeCount = 0;
                            _lastPetReactUtc = now;
                            _oled.ShowExpression(OledMood.Dizzy, Color.FromArgb(251, 191, 36), 70);
                            if (BuddyShaken != null) BuddyShaken();
                        }
                    }
                    if (Math.Abs(dx) > 10) _shakeLastDx = dx;
                }
            }
        }

        private void OnMousePetMove(object sender, MouseEventArgs e)
        {
            if (_dragging) return;
            DateTime now = DateTime.UtcNow;
            if (now > _petResetUtc) { _petReversals = 0; _petLastDir = 0; }
            _petResetUtc = now.AddMilliseconds(1300);

            if (_petLastX >= 0)
            {
                int dx = e.X - _petLastX;
                if (Math.Abs(dx) >= 6)
                {
                    int dir = dx > 0 ? 1 : -1;
                    if (_petLastDir != 0 && dir != _petLastDir)
                    {
                        _petReversals++;
                        if (_petReversals >= 4 && (now - _lastPetReactUtc).TotalSeconds > 2.0)
                        {
                            _petReversals = 0;
                            _lastPetReactUtc = now;
                            TriggerDiversePetEffect();
                            if (BuddyPetted != null) BuddyPetted();
                        }
                    }
                    _petLastDir = dir;
                    _petLastX = e.X;
                }
            }
            else
            {
                _petLastX = e.X;
            }
        }

        public void ToggleMiniPetMode()
        {
            _miniPetMode = !_miniPetMode;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (_miniPetMode)
            {
                _savedNormalSize = Size;
                Size = new Size(162, 142);
                Location = new Point(wa.Right - Width - 8, wa.Bottom - Height - 6);
                if (_miniPetMenuItem != null) _miniPetMenuItem.Text = "Phóng lại kích thước bình thường";
            }
            else
            {
                Size = new Size(Math.Max(220, _savedNormalSize.Width), Math.Max(200, _savedNormalSize.Height));
                Location = new Point(Math.Max(wa.Left + 4, wa.Right - Width - 12), Math.Max(wa.Top + 4, wa.Bottom - Height - 12));
                if (_miniPetMenuItem != null) _miniPetMenuItem.Text = "Thu gọn Mini-Pet góc Taskbar";
            }
            LayoutBuddyControls();
            Invalidate();
        }

        public void SetSosLockedStyle(bool locked)
        {
            if (IsDisposed || _btnSos == null) return;
            // Kept for backward compatibility; button is now "Xem lịch" (Calendar) on the 3-button bar.
            _btnSos.Text = Width < 210 ? "Lịch" : "Xem lịch";
            _btnSos.BackColor = Color.FromArgb(14, 116, 144);
            _btnSos.ForeColor = Color.White;
            _btnSos.FlatAppearance.BorderColor = Color.FromArgb(56, 189, 248);
        }

        private static string FormatSosMenu(string l)
        {
            switch (l)
            {
                case "en": return "SOS — Choose Focus Mini-Game (5 min)";
                case "zh": return "SOS — 选择解压专注小游戏（5分钟）";
                case "ja": return "SOS — 集中ミニゲームを選ぶ（5分）";
                case "ko": return "SOS — 집중 미니게임 선택 (5분)";
                case "de": return "SOS — Fokus-Minispiel wählen (5 Min.)";
                case "fr": return "SOS — Choisir un mini-jeu focus (5 min)";
                case "es": return "SOS — Elegir minijuego de enfoque (5 min)";
                default: return "SOS — Chọn trò chơi giải tỏa (5 phút)";
            }
        }

        private static string FormatAlwaysOnMenu(string l)
        {
            switch (l)
            {
                case "en": return "Always active (Closes only on Sleep/Shutdown)";
                case "zh": return "始终陪伴（仅睡眠/关机时关闭）";
                case "ja": return "常時待機（スリープ・終了時のみオフ）";
                case "ko": return "항상 동행 (절전/종료 시에만 꺼짐)";
                case "de": return "Immer aktiv (Nur bei Ruhezustand/Aus beendet)";
                case "fr": return "Toujours actif (Veille/Arrêt uniquement)";
                case "es": return "Siempre activo (Solo al suspender/apagar)";
                default: return "Luôn đồng hành (Tắt khi Sleep / Shutdown)";
            }
        }

        private static string FormatVolumeLabel(string l, int pct)
        {
            switch (l)
            {
                case "en": return string.Format("VOLUME: {0}%", pct);
                case "zh": return string.Format("音量: {0}%", pct);
                case "ja": return string.Format("音量: {0}%", pct);
                case "ko": return string.Format("음량: {0}%", pct);
                case "de": return string.Format("LAUTSTÄRKE: {0}%", pct);
                case "fr": return string.Format("VOLUME : {0}%", pct);
                case "es": return string.Format("VOLUMEN: {0}%", pct);
                default: return string.Format("ÂM LƯỢNG: {0}%", pct);
            }
        }

        public void ApplyLanguage(string lang)
        {
            string l = AppL10n.NormalizeCode(lang);
            _langCode = l;
            if (_openDashMenuItem != null) _openDashMenuItem.Text = AppL10n.T(l, "buddy_open");
            if (_sosCameraMenuItem != null) _sosCameraMenuItem.Text = FormatSosMenu(l);
            if (_animalsMenuItem != null) _animalsMenuItem.Text = AppL10n.T(l, "buddy_animals");
            if (_tutorSelMenuItem != null) _tutorSelMenuItem.Text = AppL10n.T(l, "buddy_tutor_sel");
            if (_tutorSnipMenuItem != null) _tutorSnipMenuItem.Text = AppL10n.T(l, "buddy_tutor_snip");
            if (_qrScanMenuItem != null) _qrScanMenuItem.Text = AppL10n.T(l, "buddy_qr");
            if (_miniPetMenuItem != null) _miniPetMenuItem.Text = AppL10n.T(l, "buddy_mini");
            if (_muteMenuItem != null) _muteMenuItem.Text = _isMuted
                ? AppL10n.T(l, "buddy_unmute")
                : AppL10n.T(l, "buddy_mute");
            if (_alwaysOnMenuItem != null)
                _alwaysOnMenuItem.Text = FormatAlwaysOnMenu(l);
            if (_lblVolumeHeader != null && !_lblVolumeHeader.IsDisposed)
                _lblVolumeHeader.Text = FormatVolumeLabel(l, _volumePercent);
            LayoutBuddyControls();
        }

        public void ClearSpeechBubble()
        {
            _speechBubbleText = "";
            _speechBubbleTicks = 0;
            _speechBubbleUntilUtc = DateTime.MinValue;
            if (!IsDisposed)
            {
                LayoutBuddyControls();
                UpdateHaloInterval();
                Invalidate();
            }
        }

        public void SetPomodoroText(string txt)
        {
            if (!IsDisposed && _oled != null) _oled.PomodoroText = txt;
        }

        private void EndDrag(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                bool wasMoved = _moved;
                _dragging = false;
                if (!wasMoved) { SoundFx.PlayClick(); _oled.TriggerHappyWink(); if (BuddyClicked != null) BuddyClicked(); }
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            LayoutBuddyControls();
            Invalidate();
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            if (BuddyResized != null) BuddyResized(Width, Height);
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x0084;
            const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                Point pt = PointToClient(new Point(m.LParam.ToInt32() & 0xFFFF, (m.LParam.ToInt32() >> 16) & 0xFFFF));
                const int grip = 14;
                bool left = pt.X <= grip;
                bool right = pt.X >= Width - grip;
                bool top = pt.Y <= grip;
                bool bottom = pt.Y >= Height - grip;

                if (left && top) { m.Result = (IntPtr)HTTOPLEFT; return; }
                if (right && top) { m.Result = (IntPtr)HTTOPRIGHT; return; }
                if (left && bottom) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
                if (right && bottom) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
                if (left) { m.Result = (IntPtr)HTLEFT; return; }
                if (right) { m.Result = (IntPtr)HTRIGHT; return; }
                if (top) { m.Result = (IntPtr)HTTOP; return; }
                if (bottom) { m.Result = (IntPtr)HTBOTTOM; return; }
                return;
            }
            base.WndProc(ref m);
        }

        private void LayoutBuddyControls()
        {
            if (_oled == null || IsDisposed || Width < 100 || Height < 100) return;

            bool hasBubble = !string.IsNullOrEmpty(_speechBubbleText) && DateTime.UtcNow < _speechBubbleUntilUtc;
            _measuredBubbleH = 0;
            if (hasBubble)
            {
                int textW = Math.Max(120, Width - 38);
                Size measured = TextRenderer.MeasureText("» " + _speechBubbleText, BubbleFont,
                    new Size(textW, 400), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                _measuredBubbleH = Math.Max(48, Math.Min(Math.Max(52, Height - 148), measured.Height + 18));
            }

            bool compact = (Width < 210 || Height < 175);
            int rowH = compact ? 22 : 26;
            int gap = compact ? 3 : 5;
            int totalMaxW = Math.Max(140, Width - (compact ? 14 : 24));
            int eachW = Math.Max(46, Math.Min(82, (totalMaxW - gap * 2) / 3));
            int totalRowW = eachW * 3 + gap * 2;
            int sosBand = rowH + (compact ? 10 : 14);

            int marginW = Width < 200 ? 34 : 96;
            int topStart = hasBubble ? (_measuredBubbleH + 20) : Math.Max(compact ? 16 : 32, (int)(Height * 0.19));
            int availW = Math.Max(82, Width - marginW);
            int availH = Math.Max(54, Height - topStart - sosBand);

            int oledW = Math.Min(availW, (int)(availH * 1.56));
            int oledH = Math.Min(availH, (int)(oledW / 1.56));
            int oledX = (Width - oledW) / 2;
            int oledY = topStart + Math.Max(0, (availH - oledH) / 2);

            _oled.SetBounds(oledX, oledY, oledW, oledH);

            int rowX = Math.Max(4, (Width - totalRowW) / 2);
            int btnY = Math.Max(oledY + oledH + 4, Height - rowH - 6);
            if (_btnPlan != null)
            {
                _btnPlan.Text = compact ? "KH" : "Kế hoạch";
                _btnPlan.SetBounds(rowX, btnY, eachW, rowH);
                _btnPlan.BringToFront();
            }
            if (_btnSos != null)
            {
                _btnSos.Text = compact ? "Lịch" : "Xem lịch";
                _btnSos.SetBounds(rowX + eachW + gap, btnY, eachW, rowH);
                _btnSos.BringToFront();
            }
            if (_btnBreathe != null)
            {
                _btnBreathe.Text = compact ? "Thở" : "Thở sâu";
                _btnBreathe.SetBounds(rowX + (eachW + gap) * 2, btnY, eachW, rowH);
                _btnBreathe.BringToFront();
            }
            if (_btnPermanentExit != null)
            {
                int exSz = compact ? 18 : 22;
                int exX = Math.Max(2, _oled.Left - 4);
                int exY = Math.Max(2, _oled.Top - 4);
                _btnPermanentExit.SetBounds(exX, exY, exSz, exSz);
                _btnPermanentExit.Visible = !_permanentExitHidden;
                _btnPermanentExit.Enabled = !_permanentExitHidden;
                if (!_permanentExitHidden) _btnPermanentExit.BringToFront();
            }
            if (_btnCloseBuddy != null)
            {
                int closeSz = compact ? 18 : 22;
                int closeX = Math.Max(4, Math.Min(Width - closeSz - 2, _oled.Right - closeSz + 4));
                int closeY = Math.Max(2, _oled.Top - 4);
                _btnCloseBuddy.SetBounds(closeX, closeY, closeSz, closeY >= 0 ? closeSz : closeSz);
                _btnCloseBuddy.BringToFront();
            }
            if (_btnVolume != null)
            {
                int vSz = compact ? 18 : 22;
                _btnVolume.Text = _volumePercent == 0 ? "🔇" : "🔊";
                _btnVolume.SetBounds(Math.Max(4, _oled.Right - vSz * 2 - 4), Math.Max(2, _oled.Top - 4), vSz, vSz);
                _btnVolume.BringToFront();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            OledExteriorDecorator.PaintExterior(e.Graphics, _oled.Bounds, _phaseSec, _auraDay, _equippedAccessoryId, true);

            if (DateTime.UtcNow < _petWaveUntilUtc)
            {
                double remMs = (_petWaveUntilUtc - DateTime.UtcNow).TotalMilliseconds;
                float prog = Math.Max(0f, Math.Min(1f, (float)(1.0 - remMs / 1600.0)));
                float grow = 6f + prog * 28f;
                int a = Math.Max(25, Math.Min(235, (int)((1f - prog) * 235f)));
                Rectangle rOled = _oled.Bounds;
                using (var wavePen = new Pen(Color.FromArgb(a, _petWaveColor), Math.Max(1.2f, 3.2f * (1f - prog))))
                using (var wavePen2 = new Pen(Color.FromArgb(a / 2, Color.White), 1.4f))
                {
                    e.Graphics.DrawEllipse(wavePen, rOled.Left - grow, rOled.Top - grow * 0.8f, rOled.Width + grow * 2f, rOled.Height + grow * 1.6f);
                    if (prog < 0.75f)
                        e.Graphics.DrawEllipse(wavePen2, rOled.Left - grow * 0.5f, rOled.Top - grow * 0.4f, rOled.Width + grow, rOled.Height + grow * 0.8f);
                }
            }

            if (!string.IsNullOrEmpty(_speechBubbleText) && DateTime.UtcNow < _speechBubbleUntilUtc)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                int bh = Math.Max(50, _measuredBubbleH);
                Rectangle box = new Rectangle(8, 4, Width - 16, bh);
                using (var path = CreateRoundedRect(box, 10))
                using (var bg = new SolidBrush(Color.FromArgb(14, 20, 32)))
                using (var border = new Pen(_speechBubbleColor, 2f))
                using (var txtBr = new SolidBrush(Color.White))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.Word })
                {
                    e.Graphics.FillPath(bg, path);
                    e.Graphics.DrawPath(border, path);

                    // Speech pointer triangle pointing down toward the floating OLED robot
                    int cx = Width / 2;
                    Point[] tri = new Point[]
                    {
                        new Point(cx - 8, box.Bottom - 1),
                        new Point(cx + 8, box.Bottom - 1),
                        new Point(cx, box.Bottom + 9)
                    };
                    e.Graphics.FillPolygon(bg, tri);
                    e.Graphics.DrawLine(border, cx - 8, box.Bottom, cx, box.Bottom + 9);
                    e.Graphics.DrawLine(border, cx + 8, box.Bottom, cx, box.Bottom + 9);

                    Rectangle textRect = new Rectangle(box.X + 10, box.Y + 6, box.Width - 20, box.Height - 12);
                    e.Graphics.DrawString("» " + _speechBubbleText, BubbleFont, txtBr, textRect, sf);
                }
            }

            if (_isHovered)
            {
                using (var gripPen = new Pen(Color.FromArgb(180, 0, 240, 255), 1.6f))
                {
                    e.Graphics.DrawLine(gripPen, Width - 15, Height - 4, Width - 4, Height - 15);
                    e.Graphics.DrawLine(gripPen, Width - 10, Height - 4, Width - 4, Height - 10);
                    e.Graphics.DrawLine(gripPen, Width - 6, Height - 4, Width - 4, Height - 6);
                }
            }
        }

        private static GraphicsPath CreateRoundedRect(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public void SetCharacter(RobotCharacter ch) { if (!IsDisposed) _oled.Character = ch; }
        public void SetMood(OledMood mood) { if (!IsDisposed) _oled.Mood = mood; }
        public void SetSpeaking(bool speaking) { if (!IsDisposed) _oled.IsSpeaking = speaking; }
        public void SetSilentAnimationBoost(bool boost) { if (!IsDisposed) _oled.SilentAnimationBoost = boost; }
        public void SetAuraAndAccessory(int auraDay, string accessoryId)
        {
            _auraDay = auraDay;
            _equippedAccessoryId = accessoryId ?? "";
            if (!IsDisposed)
            {
                _oled.AuraDay = auraDay;
                _oled.EquippedAccessoryId = _equippedAccessoryId;
                Invalidate();
            }
        }
        public void TriggerHappyWink() { if (!IsDisposed) _oled.TriggerHappyWink(); }
        public void TriggerBurst(Color color, int count = 12) { if (!IsDisposed) _oled.TriggerBurst(color, count); }
        public void TriggerCelebrationBurst(Color color, int count, int style) { if (!IsDisposed) _oled.TriggerCelebrationBurst(color, count, style); }

        public int LastPetStyleIndex { get { return _lastPetStyleIdx; } }

        public void TriggerDiversePetEffect()
        {
            if (IsDisposed) return;
            int idx = _petCycleIdx % 7;
            _lastPetStyleIdx = idx;
            _petCycleIdx++;

            OledMood[] moods = new OledMood[]
            {
                OledMood.LoveHeart, OledMood.SparkleStar, OledMood.CheeringJoy,
                OledMood.WinkLeft, OledMood.CoolSunglasses, OledMood.DeterminedFire, OledMood.ChillCalm
            };
            Color[] colors = new Color[]
            {
                Color.FromArgb(244, 114, 182), Color.FromArgb(250, 204, 21), Color.FromArgb(52, 211, 153),
                Color.FromArgb(167, 139, 250), Color.FromArgb(0, 240, 255), Color.FromArgb(251, 146, 60), Color.FromArgb(56, 189, 248)
            };
            int[] burstStyles = new int[] { 2, 1, 3, 2, 1, 0, 3 };

            Color col = colors[idx];
            _petWaveColor = col;
            _petWaveUntilUtc = DateTime.UtcNow.AddMilliseconds(1600);
            _oled.ShowExpression(moods[idx], col, 130);
            _oled.TriggerCelebrationBurst(col, 22, burstStyles[idx]);
            if (idx % 3 == 0) SoundFx.PlayCutePick();
            else if (idx % 3 == 1) SoundFx.PlayWin();
            else SoundFx.PlaySelect();
            UpdateHaloInterval();
            Invalidate(false);
        }

        private void UpdateHaloInterval()
        {
            if (_haloTimer == null || IsDisposed) return;
            DateTime nowUtc = DateTime.UtcNow;
            if ((nowUtc - _lastBatteryCheckUtc).TotalSeconds >= 10.0)
            {
                _lastBatteryCheckUtc = nowUtc;
                _cachedOnBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
            }
            bool onBattery = _cachedOnBattery;
            bool hasBubble = !string.IsNullOrEmpty(_speechBubbleText) && nowUtc < _speechBubbleUntilUtc;
            bool hasExterior = (_auraDay > 0 || !string.IsNullOrEmpty(_equippedAccessoryId));

            int desired;
            if (hasBubble || _isHovered)
                desired = onBattery ? 24 : 16;
            else if (hasExterior)
                desired = onBattery ? 26 : 16;
            else
                desired = 48;

            if (_haloTimer.Interval != desired) _haloTimer.Interval = desired;
        }

        public void SetSleepMenuState(string lang, bool sleeping, bool locked, TimeSpan rem)
        {
            if (IsDisposed || _sleepMenuItem == null) return;
            string l = AppL10n.NormalizeCode(lang);
            string mmss = string.Format("{0:00}:{1:00}", (int)Math.Max(0, rem.TotalMinutes), Math.Max(0, rem.Seconds));
            if (sleeping)
            {
                _sleepMenuItem.Text = string.Format(AppL10n.T(l, "buddy_sleep_wake"), mmss);
                _sleepMenuItem.ForeColor = Color.FromArgb(16, 185, 129);
            }
            else if (locked)
            {
                _sleepMenuItem.Text = string.Format(AppL10n.T(l, "buddy_sleep_locked"), mmss);
                _sleepMenuItem.ForeColor = Color.FromArgb(248, 113, 113);
            }
            else
            {
                _sleepMenuItem.Text = AppL10n.T(l, "buddy_sleep_ready");
                _sleepMenuItem.ForeColor = SystemColors.MenuText;
            }
        }

        public bool IsMuted { get { return _isMuted; } }
        public bool HasActiveSpeechBubble { get { return !string.IsNullOrEmpty(_speechBubbleText) && DateTime.UtcNow < _speechBubbleUntilUtc; } }

        public void SetMutedUi(bool muted)
        {
            _isMuted = muted;
            if (IsDisposed) return;
            if (_muteMenuItem != null)
                _muteMenuItem.Text = muted ? AppL10n.T(_langCode, "buddy_unmute") : AppL10n.T(_langCode, "buddy_mute");
            if (muted)
            {
                _speechBubbleText = "";
                _speechBubbleTicks = 0;
                _speechBubbleUntilUtc = DateTime.MinValue;
                LayoutBuddyControls();
                UpdateHaloInterval();
                Invalidate();
            }
        }

        public void SetPermanentExitHidden(bool hidden)
        {
            _permanentExitHidden = hidden;
            if (_btnPermanentExit != null && !_btnPermanentExit.IsDisposed)
            {
                _btnPermanentExit.Visible = !hidden;
                _btnPermanentExit.Enabled = !hidden;
            }
        }

        public void ShowSpeechBubble(string text, Color accentColor, int durationTicks = 120)
        {
            ShowSpeechBubble(text, accentColor, durationTicks, false);
        }

        public void ShowSpeechBubble(string text, Color accentColor, int durationTicks, bool forceShow)
        {
            if (IsDisposed) return;
            // Fixed: explicit user chat/system bubbles still display even when Robot is muted!
            if (_isMuted && !forceShow) return;
            _speechBubbleText = text ?? "";
            _speechBubbleColor = accentColor;
            _speechBubbleTicks = Math.Max(40, durationTicks);
            _speechBubbleUntilUtc = DateTime.UtcNow.AddMilliseconds(Math.Max(4500, durationTicks * 75));
            LayoutBuddyControls();
            UpdateHaloInterval();
            Invalidate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason != CloseReason.WindowsShutDown && e.CloseReason != CloseReason.ApplicationExitCall)
            {
                e.Cancel = true;
                if (!Visible) Show();
                return;
            }
            base.OnFormClosing(e);
        }

        public void SetVolumePercent(int percent)
        {
            int p = Math.Max(0, Math.Min(100, percent));
            _volumePercent = p;
            if (p > 0) _lastNonZeroVolume = p;
            if (IsDisposed) return;
            RefreshVolumeButtonVisual();
            if (_volumeSlider != null && !_volumeSlider.IsDisposed)
                _volumeSlider.Value = p;
            if (_lblVolumeHeader != null && !_lblVolumeHeader.IsDisposed)
                _lblVolumeHeader.Text = FormatVolumeLabel(_langCode, _volumePercent);
        }

        private void ApplyVolumeFromUi(int percent, bool saveNow)
        {
            SetVolumePercent(percent);
            var h = VolumeChanged;
            if (h != null) h(_volumePercent, saveNow);
        }

        private void RefreshVolumeButtonVisual()
        {
            if (_btnVolume == null || _btnVolume.IsDisposed) return;
            bool compact = (Width < 210 || Height < 175);
            string icon = _volumePercent <= 0 ? "🔇" : (_volumePercent < 45 ? "🔉" : "🔊");
            _btnVolume.Text = compact ? string.Format("{0}{1}", icon, _volumePercent) : string.Format("{0} {1}%", icon, _volumePercent);
            if (_volumePercent <= 0)
            {
                _btnVolume.BackColor = Color.FromArgb(52, 24, 34);
                _btnVolume.ForeColor = Color.FromArgb(252, 165, 165);
                _btnVolume.FlatAppearance.BorderColor = Color.FromArgb(185, 70, 90);
            }
            else
            {
                _btnVolume.BackColor = Color.FromArgb(14, 34, 52);
                _btnVolume.ForeColor = Color.FromArgb(125, 249, 255);
                _btnVolume.FlatAppearance.BorderColor = Color.FromArgb(0, 184, 212);
            }
        }

        private void EnsureVolumePopup()
        {
            if (_volumePopup != null && !_volumePopup.IsDisposed) return;

            var card = new Panel
            {
                Size = new Size(216, 98),
                BackColor = Color.FromArgb(11, 16, 28),
                Padding = new Padding(8, 6, 8, 6)
            };
            card.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var p = new Pen(Color.FromArgb(0, 184, 212), 1f))
                    pe.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
            };

            _lblVolumeHeader = new Label
            {
                Location = new Point(8, 6),
                Size = new Size(200, 18),
                ForeColor = Color.FromArgb(125, 249, 255),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                Text = FormatVolumeLabel(_langCode, _volumePercent)
            };

            _volumeSlider = new OledVolumeSlider
            {
                Location = new Point(8, 28),
                Size = new Size(200, 26),
                Value = _volumePercent
            };
            _volumeSlider.ValueChanged += delegate(int val, bool finalCommit)
            {
                ApplyVolumeFromUi(val, finalCommit);
                if (finalCommit) SoundFx.PlayClick();
            };

            var presetsPanel = new FlowLayoutPanel
            {
                Location = new Point(6, 59),
                Size = new Size(204, 30),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            int[] presets = new int[] { 0, 25, 50, 75, 100 };
            for (int i = 0; i < presets.Length; i++)
            {
                int pv = presets[i];
                var b = new Button
                {
                    Text = pv == 0 ? "Tắt" : (pv + "%"),
                    Size = new Size(37, 24),
                    Margin = new Padding(1, 2, 2, 0),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = pv == 0 ? Color.FromArgb(55, 24, 34) : Color.FromArgb(22, 34, 54),
                    ForeColor = pv == 0 ? Color.FromArgb(252, 165, 165) : Color.FromArgb(226, 232, 240),
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    UseMnemonic = false,
                    TabStop = false
                };
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
                b.Click += delegate
                {
                    ApplyVolumeFromUi(pv, true);
                    SoundFx.PlayClick();
                };
                presetsPanel.Controls.Add(b);
            }

            card.Controls.Add(_lblVolumeHeader);
            card.Controls.Add(_volumeSlider);
            card.Controls.Add(presetsPanel);

            var host = new ToolStripControlHost(card)
            {
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                AutoSize = false,
                Size = card.Size
            };

            _volumePopup = new ToolStripDropDown
            {
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                BackColor = Color.FromArgb(11, 16, 28),
                AutoClose = true,
                DropShadowEnabled = false
            };
            _volumePopup.Items.Add(host);
        }

        private void ToggleVolumePopup()
        {
            if (_volumePopup != null && _volumePopup.Visible)
            {
                _volumePopup.Close();
                return;
            }
            EnsureVolumePopup();
            _volumeSlider.Value = _volumePercent;
            _lblVolumeHeader.Text = string.Format(_langCode == "en" ? "VOLUME: {0}%" : "ÂM LƯỢNG: {0}%", _volumePercent);

            Rectangle wa = Screen.FromControl(this).WorkingArea;
            Point btnScreen = _btnVolume.PointToScreen(Point.Empty);
            int popW = _volumePopup.PreferredSize.Width;
            int popH = _volumePopup.PreferredSize.Height;
            int popX = Math.Max(wa.Left + 4, Math.Min(wa.Right - popW - 4, btnScreen.X + _btnVolume.Width - popW));
            int popY = btnScreen.Y - popH - 6;
            if (popY < wa.Top + 4) popY = Math.Min(wa.Bottom - popH - 4, btnScreen.Y + _btnVolume.Height + 6);
            _volumePopup.Show(new Point(popX, popY));
        }

        public void ShowExpression(OledMood mood, Color accentColor, int holdTicks = 180)
        {
            if (!IsDisposed) _oled.ShowExpression(mood, accentColor, holdTicks);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_haloTimer != null) { _haloTimer.Stop(); _haloTimer.Dispose(); }
                if (_volumePopup != null && !_volumePopup.IsDisposed) { _volumePopup.Dispose(); _volumePopup = null; }
                if (_timerPeriodAcquired)
                {
                    _timerPeriodAcquired = false;
                    try { timeEndPeriod(2); } catch { }
                }
            }
            base.Dispose(disposing);
        }
    }

    public sealed class OledCircleCloseButton : Button
    {
        private bool _hover = false;
        private bool _down = false;

        public Color CircleBackColor { get; set; }
        public Color CircleHoverColor { get; set; }
        public Color CircleDownColor { get; set; }
        public Color CircleBorderColor { get; set; }
        public Color CrossColor { get; set; }

        public OledCircleCloseButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
            CircleBackColor = Color.FromArgb(220, 38, 38);
            CircleHoverColor = Color.FromArgb(239, 68, 68);
            CircleDownColor = Color.FromArgb(153, 27, 27);
            CircleBorderColor = Color.FromArgb(254, 202, 202);
            CrossColor = Color.White;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width > 4 && Height > 4)
            {
                using (var gp = new GraphicsPath())
                {
                    gp.AddEllipse(0, 0, Width, Height);
                    Region = new Region(gp);
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _down = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs mevent) { base.OnMouseDown(mevent); if (mevent.Button == MouseButtons.Left) { _down = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); _down = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.Black);

            Color fillCol = _down ? CircleDownColor : (_hover ? CircleHoverColor : CircleBackColor);
            RectangleF rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            using (var br = new SolidBrush(fillCol))
            using (var rim = new Pen(CircleBorderColor, 1.3f))
            {
                g.FillEllipse(br, rect);
                g.DrawEllipse(rim, rect);
            }

            float cx = (Width - 1f) * 0.5f;
            float cy = (Height - 1f) * 0.5f;
            float arm = Math.Max(3.2f, Math.Min(Width, Height) * 0.23f);
            using (var xPen = new Pen(CrossColor, Math.Max(1.8f, Math.Min(Width, Height) * 0.105f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(xPen, cx - arm, cy - arm, cx + arm, cy + arm);
                g.DrawLine(xPen, cx + arm, cy - arm, cx - arm, cy + arm);
            }
        }
    }

    internal sealed class OledVolumeSlider : Control
    {
        private int _value = 88;
        private bool _dragging = false;

        public event Action<int, bool> ValueChanged;

        public OledVolumeSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.Hand;
            BackColor = Color.FromArgb(11, 16, 28);
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(0, Math.Min(100, value));
                if (_value != v) { _value = v; Invalidate(); }
            }
        }

        private void UpdateFromMouse(int x, bool finalCommit)
        {
            int pad = 9;
            int usable = Math.Max(1, Width - pad * 2);
            int next = (int)Math.Round(((x - pad) / (double)usable) * 100.0);
            next = Math.Max(0, Math.Min(100, next));
            bool changed = (_value != next);
            _value = next;
            if (changed) Invalidate();
            if (changed || finalCommit)
            {
                var h = ValueChanged;
                if (h != null) h(_value, finalCommit);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                Focus();
                UpdateFromMouse(e.X, false);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) UpdateFromMouse(e.X, false);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                UpdateFromMouse(e.X, true);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int step = e.Delta > 0 ? 5 : -5;
            int next = Math.Max(0, Math.Min(100, _value + step));
            if (next != _value)
            {
                _value = next;
                Invalidate();
                var h = ValueChanged;
                if (h != null) h(_value, true);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int pad = 9;
            int trackY = Height / 2;
            int trackW = Math.Max(10, Width - pad * 2);
            int fillW = (int)Math.Round(trackW * (_value / 100.0));

            using (var trackBg = new SolidBrush(Color.FromArgb(30, 41, 59)))
            using (var fillBr = new SolidBrush(_value <= 0 ? Color.FromArgb(190, 24, 52) : Color.FromArgb(0, 184, 212)))
            using (var glowPen = new Pen(Color.FromArgb(90, 0, 240, 255), 2f))
            using (var thumbBr = new SolidBrush(Color.White))
            {
                g.FillRectangle(trackBg, pad, trackY - 3, trackW, 6);
                if (fillW > 0) g.FillRectangle(fillBr, pad, trackY - 3, fillW, 6);
                int tx = pad + fillW;
                g.DrawEllipse(glowPen, tx - 7, trackY - 7, 14, 14);
                g.FillEllipse(thumbBr, tx - 5, trackY - 5, 10, 10);
            }
        }
    }
}
