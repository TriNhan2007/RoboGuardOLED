using System;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    [DataContract]
    public class FocusStatsData
    {
        [DataMember] public string TodayKey { get; set; }
        [DataMember] public int SessionsToday { get; set; }
        [DataMember] public int MinutesToday { get; set; }
        [DataMember] public int BestDayMinutes { get; set; }
        [DataMember] public int TotalSessions { get; set; }
        [DataMember] public string LastGoal { get; set; }

        public FocusStatsData()
        {
            TodayKey = DateTime.Now.ToString("yyyy-MM-dd");
            LastGoal = "";
        }

        public static string GetPath()
        {
            return Path.Combine(AppConfig.GetAppDataDir(), "focus_stats.json");
        }

        public static FocusStatsData Load()
        {
            FocusStatsData d = new FocusStatsData();
            try
            {
                string p = GetPath();
                if (File.Exists(p))
                {
                    var ser = new DataContractJsonSerializer(typeof(FocusStatsData));
                    using (var fs = File.OpenRead(p))
                    {
                        var loaded = (FocusStatsData)ser.ReadObject(fs);
                        if (loaded != null) d = loaded;
                    }
                }
            }
            catch { }
            d.EnsureToday();
            return d;
        }

        public void EnsureToday()
        {
            string key = DateTime.Now.ToString("yyyy-MM-dd");
            if (!string.Equals(TodayKey, key, StringComparison.Ordinal))
            {
                if (MinutesToday > BestDayMinutes) BestDayMinutes = MinutesToday;
                TodayKey = key;
                SessionsToday = 0;
                MinutesToday = 0;
            }
        }

        public void RecordCompleted(int focusMinutes)
        {
            EnsureToday();
            SessionsToday++;
            MinutesToday += Math.Max(1, focusMinutes);
            TotalSessions++;
            if (MinutesToday > BestDayMinutes) BestDayMinutes = MinutesToday;
            Save();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppConfig.GetAppDataDir());
                var ser = new DataContractJsonSerializer(typeof(FocusStatsData));
                using (var fs = File.Create(GetPath()))
                    ser.WriteObject(fs, this);
            }
            catch { }
        }
    }

    public class PomodoroStartRequest
    {
        public int FocusMinutes { get; set; }
        public int BreakMinutes { get; set; }
        public string GoalText { get; set; }
        public bool StrictShield { get; set; }
        public bool AutoCycleBreak { get; set; }
    }

    public class PomodoroFocusForm : Form
    {
        public PomodoroStartRequest StartRequest { get; private set; }
        public bool StopCurrentRequested { get; private set; }

        public PomodoroFocusForm(FocusStatsData stats, bool isRunning, int secondsLeft, bool isBreakPhase, string lang)
        {
            string l = AppL10n.NormalizeCode(lang);
            stats.EnsureToday();

            Text = AppL10n.Pick(l,
                "Trung tâm Tập trung Thông minh (Pomodoro Pro)",
                "Smart Focus Hub (Pomodoro Pro)",
                "智能专注中心 (番茄钟增强版)",
                "スマート集中ハブ (ポモドーロ Pro)",
                "스마트 집중 허브 (뽀모도로 Pro)",
                "Smarter Fokus-Hub (Pomodoro Pro)",
                "Hub Focus Intelligent (Pomodoro Pro)",
                "Centro de Enfoque (Pomodoro Pro)");
            Size = new Size(490, 410);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(12, 16, 26);
            ForeColor = Color.White;

            var pnlStats = new Panel { Location = new Point(16, 14), Size = new Size(442, 54), BackColor = Color.FromArgb(20, 28, 42) };
            pnlStats.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var p = new Pen(Color.FromArgb(90, 0, 240, 255), 1f))
                    pe.Graphics.DrawRectangle(p, 0, 0, pnlStats.Width - 1, pnlStats.Height - 1);
            };
            pnlStats.Controls.Add(new Label
            {
                Text = string.Format(AppL10n.Pick(l,
                    "📊 Hôm nay: {0} phiên • {1} phút tập trung  |  Kỷ lục ngày: {2} phút  |  Tổng: {3} phiên",
                    "📊 Today: {0} sessions • {1} min  |  Best day: {2} min  |  Total: {3}",
                    "📊 今日：{0} 轮 • {1} 分钟  |  单日最佳：{2} 分钟  |  总计：{3} 轮",
                    "📊 今日：{0}回 • {1}分  |  最高：{2}分  |  合計：{3}回",
                    "📊 오늘: {0}회 • {1}분  |  최고: {2}분  |  누적: {3}회",
                    "📊 Heute: {0} Sitzungen • {1} Min.  |  Rekord: {2} Min.  |  Gesamt: {3}",
                    "📊 Aujourd'hui : {0} sessions • {1} min  |  Record : {2} min  |  Total : {3}",
                    "📊 Hoy: {0} sesiones • {1} min  |  Récord: {2} min  |  Total: {3}"),
                    stats.SessionsToday, stats.MinutesToday, stats.BestDayMinutes, stats.TotalSessions),
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(103, 232, 249),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            });
            Controls.Add(pnlStats);

            var lblGoal = new Label
            {
                Text = AppL10n.Pick(l, "🎯 Mục tiêu phiên tập trung này (sẽ hiện trên OLED nổi):", "🎯 What are you focusing on?", "🎯 本轮专注目标：", "🎯 今回の集中目標：", "🎯 이번 집중 목표:", "🎯 Fokus-Ziel dieser Sitzung:", "🎯 Objectif de cette session :", "🎯 ¿En qué te vas a enfocar?"),
                Location = new Point(16, 78),
                Size = new Size(442, 20),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                UseMnemonic = false
            };
            var txtGoal = new TextBox
            {
                Location = new Point(16, 102),
                Size = new Size(442, 26),
                BackColor = Color.FromArgb(22, 30, 46),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.6f),
                Text = stats.LastGoal ?? ""
            };
            Controls.Add(lblGoal);
            Controls.Add(txtGoal);

            var nudFocus = new NumericUpDown { Minimum = 5, Maximum = 120, Value = 25, Location = new Point(130, 206), Size = new Size(64, 24), BackColor = Color.FromArgb(22, 30, 46), ForeColor = Color.White };
            var nudBreak = new NumericUpDown { Minimum = 1, Maximum = 30, Value = 5, Location = new Point(320, 206), Size = new Size(64, 24), BackColor = Color.FromArgb(22, 30, 46), ForeColor = Color.White };

            var lblPreset = new Label
            {
                Text = AppL10n.Pick(l, "⚡ Chọn nhanh chế độ:", "⚡ Quick Presets:", "⚡ 快捷模式：", "⚡ プリセット：", "⚡ 빠른 프리셋:", "⚡ Schnellwahl:", "⚡ Préréglages :", "⚡ Modos rápidos:"),
                Location = new Point(16, 138),
                Size = new Size(200, 18),
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                UseMnemonic = false
            };
            Controls.Add(lblPreset);

            int[] pFocus = new int[] { 15, 25, 50, 90 };
            int[] pBreak = new int[] { 3, 5, 10, 20 };
            string[] pNames = new string[] { "15/3 ⚡", "25/5 🍅", "50/10 📚", "90/20 🧠" };
            for (int i = 0; i < 4; i++)
            {
                int fVal = pFocus[i], bVal = pBreak[i];
                var pb = new Button
                {
                    Text = pNames[i],
                    Location = new Point(16 + i * 112, 160),
                    Size = new Size(106, 34),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(24, 38, 60),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    UseMnemonic = false
                };
                pb.FlatAppearance.BorderColor = Color.FromArgb(0, 184, 212);
                pb.Click += delegate { SoundFx.PlayClick(); nudFocus.Value = fVal; nudBreak.Value = bVal; };
                Controls.Add(pb);
            }

            Controls.Add(new Label { Text = AppL10n.Pick(l, "Tập trung (phút):", "Focus (min):", "专注(分):", "集中(分):", "집중(분):", "Fokus (Min):", "Focus (min) :", "Enfoque (m):"), Location = new Point(16, 209), Size = new Size(110, 20), ForeColor = Color.FromArgb(203, 213, 225) });
            Controls.Add(nudFocus);
            Controls.Add(new Label { Text = AppL10n.Pick(l, "Nghỉ (phút):", "Break (min):", "休息(分):", "休憩(分):", "휴식(분):", "Pause (Min):", "Pause (min) :", "Descanso (m):"), Location = new Point(220, 209), Size = new Size(96, 20), ForeColor = Color.FromArgb(203, 213, 225) });
            Controls.Add(nudBreak);

            var chkStrict = new CheckBox
            {
                Text = AppL10n.Pick(l, "🛡 Chế độ Tập trung Nghiêm (khóa chặt MXH trong phiên này)", "🛡 Strict Focus Shield (block social media harder during session)", "🛡 严格专注盾（本轮强化拦截社交网站）", "🛡 集中シールド強化（SNSを厳格ブロック）", "🛡 집중 방패 강화 (세션 중 SNS 엄격 차단)", "🛡 Strenger Fokus-Schild (Social Media blockieren)", "🛡 Bouclier Focus strict (bloquer réseaux)", "🛡 Escudo Estricto (bloquear redes)"),
                Location = new Point(16, 246),
                Size = new Size(442, 24),
                Checked = true,
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
            };
            var chkAutoBreak = new CheckBox
            {
                Text = AppL10n.Pick(l, "🔄 Tự động chuyển sang giờ nghỉ & nhắc hít thở sau khi xong", "🔄 Auto-switch to break timer & stretch reminder when done", "🔄 结束后自动进入休息倒计时并提醒伸展", "🔄 終了後に自動で休憩＆ストレッチ通知へ切替", "🔄 완료 시 자동 휴식 타이머 및 스트레칭 알림", "🔄 Automatisch zur Pause & Dehnen wechseln", "🔄 Passer automatiquement à la pause ensuite", "🔄 Pasar automáticamente al descanso al acabar"),
                Location = new Point(16, 274),
                Size = new Size(442, 24),
                Checked = true,
                ForeColor = Color.FromArgb(147, 197, 253),
                Font = new Font("Segoe UI", 8.8f)
            };
            Controls.Add(chkStrict);
            Controls.Add(chkAutoBreak);

            var btnStart = new Button
            {
                Text = AppL10n.Pick(l, "🚀 BẮT ĐẦU TẬP TRUNG NGAY", "🚀 START FOCUS SESSION", "🚀 立即开始专注", "🚀 集中スタート", "🚀 집중 시작하기", "🚀 FOKUS STARTEN", "🚀 DÉMARRER", "🚀 INICIAR ENFOQUE"),
                Location = new Point(16, 314),
                Size = new Size(isRunning ? 290 : 442, 42),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(234, 88, 12),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            btnStart.FlatAppearance.BorderSize = 0;
            btnStart.Click += delegate
            {
                StartRequest = new PomodoroStartRequest
                {
                    FocusMinutes = (int)nudFocus.Value,
                    BreakMinutes = (int)nudBreak.Value,
                    GoalText = (txtGoal.Text ?? "").Trim(),
                    StrictShield = chkStrict.Checked,
                    AutoCycleBreak = chkAutoBreak.Checked
                };
                stats.LastGoal = StartRequest.GoalText;
                stats.Save();
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnStart);

            if (isRunning)
            {
                var btnStop = new Button
                {
                    Text = string.Format(AppL10n.Pick(l, "⏹ Dừng ({0:00}:{1:00})", "⏹ Stop ({0:00}:{1:00})", "⏹ 停止 ({0:00}:{1:00})", "⏹ 停止 ({0:00}:{1:00})", "⏹ 중지 ({0:00}:{1:00})", "⏹ Stopp ({0:00}:{1:00})", "⏹ Stop ({0:00}:{1:00})", "⏹ Parar ({0:00}:{1:00})"), secondsLeft / 60, secondsLeft % 60),
                    Location = new Point(316, 314),
                    Size = new Size(142, 42),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(185, 28, 28),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnStop.FlatAppearance.BorderSize = 0;
                btnStop.Click += delegate { StopCurrentRequested = true; DialogResult = DialogResult.Abort; Close(); };
                Controls.Add(btnStop);
            }
        }
    }

    // Native Windows 10/11 RichEdit 4.1+ (RICHEDIT50W via msftedit.dll): eliminates blank boxes (□)
    // when mixing Vietnamese diacritics with Japanese/Chinese/Korean/European text and Emoji.
    public class UnicodeRichTextBox : RichTextBox
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        private static bool _msftEditLoaded;

        protected override CreateParams CreateParams
        {
            get
            {
                if (!_msftEditLoaded)
                {
                    try { LoadLibrary("msftedit.dll"); } catch { }
                    _msftEditLoaded = true;
                }
                CreateParams cp = base.CreateParams;
                cp.ClassName = "RICHEDIT50W";
                return cp;
            }
        }
    }
}
