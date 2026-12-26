using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    [DataContract]
    public class CalendarEventItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string DateKey { get; set; } // yyyy-MM-dd
        [DataMember] public string TimeHm { get; set; }  // HH:mm
        [DataMember] public string Title { get; set; }
        [DataMember] public string ColorHex { get; set; }
        [DataMember] public string Priority { get; set; } // Thấp / Vừa / Cao
        [DataMember] public bool Bookmarked { get; set; }
        [DataMember] public string ReminderRule { get; set; } // "5 phút trước", "2 ngày nữa", "Hằng ngày", "Không"
    }

    [DataContract]
    public class GoalPlanItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Horizon { get; set; } // Hôm nay, Ngày mai, Tuần này, Tháng này, Năm nay, 10 năm, Tùy chỉnh
        [DataMember] public string CustomTimeframe { get; set; }
        [DataMember] public string Title { get; set; }
        [DataMember] public bool Completed { get; set; }
    }

    [DataContract]
    public class PlannerStoreData
    {
        [DataMember] public List<CalendarEventItem> Events { get; set; }
        [DataMember] public List<GoalPlanItem> Goals { get; set; }

        public PlannerStoreData()
        {
            Events = new List<CalendarEventItem>();
            Goals = new List<GoalPlanItem>();
        }

        public static string GetPath()
        {
            return Path.Combine(AppConfig.GetAppDataDir(), "planner_data.json");
        }

        public static PlannerStoreData Load()
        {
            var d = new PlannerStoreData();
            try
            {
                string p = GetPath();
                if (File.Exists(p))
                {
                    var ser = new DataContractJsonSerializer(typeof(PlannerStoreData));
                    using (var fs = File.OpenRead(p))
                    {
                        var loaded = (PlannerStoreData)ser.ReadObject(fs);
                        if (loaded != null) d = loaded;
                    }
                }
            }
            catch { }
            if (d.Events == null) d.Events = new List<CalendarEventItem>();
            if (d.Goals == null) d.Goals = new List<GoalPlanItem>();
            return d;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppConfig.GetAppDataDir());
                var ser = new DataContractJsonSerializer(typeof(PlannerStoreData));
                using (var fs = File.Create(GetPath()))
                    ser.WriteObject(fs, this);
            }
            catch { }
        }
    }

    public sealed class CalendarForm : Form
    {
        private readonly PlannerStoreData _store;
        private readonly MonthCalendar _calendar;
        private readonly ListBox _lstEvents;
        private readonly TextBox _txtTitle;
        private readonly TextBox _txtTime;
        private readonly ComboBox _cboColor;
        private readonly ComboBox _cboPriority;
        private readonly ComboBox _cboReminder;
        private readonly CheckBox _chkStar;
        private DateTime _selectedDate = DateTime.Today;

        public CalendarForm(PlannerStoreData store)
        {
            _store = store ?? PlannerStoreData.Load();
            Text = "📅 Lịch Sự Kiện & Nhắc Nhở — RoboGuard OLED";
            Size = new Size(760, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var left = new Panel { Dock = DockStyle.Left, Width = 270, Padding = new Padding(12), BackColor = Color.FromArgb(15, 22, 36) };
            _calendar = new MonthCalendar
            {
                MaxSelectionCount = 1,
                Location = new Point(16, 16)
            };
            _calendar.DateChanged += delegate
            {
                _selectedDate = _calendar.SelectionStart.Date;
                RefreshEvents();
            };
            left.Controls.Add(_calendar);

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
            var lblHdr = new Label
            {
                Text = "SỰ KIỆN TRONG NGÀY (Phân màu • Ưu tiên • Đánh dấu • Nhắc nhở)",
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold)
            };

            _lstEvents = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(16, 23, 38),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f),
                ItemHeight = 24
            };

            var addPanel = new Panel { Dock = DockStyle.Bottom, Height = 152, BackColor = Color.FromArgb(16, 23, 38), Padding = new Padding(10) };
            _txtTitle = new TextBox { Location = new Point(10, 12), Width = 340, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtTime = new TextBox { Location = new Point(360, 12), Width = 78, Text = DateTime.Now.ToString("HH:mm"), BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            _cboColor = new ComboBox { Location = new Point(10, 48), Width = 128, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            _cboColor.Items.AddRange(new object[] { "Xanh Cyan (#00f0ff)", "Xanh lá (#22c55e)", "Vàng (#facc15)", "Hồng (#f472b6)", "Đỏ (#ef4444)" });
            _cboColor.SelectedIndex = 0;

            _cboPriority = new ComboBox { Location = new Point(148, 48), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            _cboPriority.Items.AddRange(new object[] { "Thấp", "Vừa", "Cao" });
            _cboPriority.SelectedIndex = 1;

            _cboReminder = new ComboBox { Location = new Point(278, 48), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            _cboReminder.Items.AddRange(new object[] { "5 phút trước", "30 phút trước", "2 ngày nữa", "Hằng ngày", "Không nhắc" });
            _cboReminder.SelectedIndex = 0;

            _chkStar = new CheckBox { Text = "⭐ Đánh dấu quan trọng", Location = new Point(10, 82), AutoSize = true, ForeColor = Color.FromArgb(250, 204, 21) };

            var btnAdd = new Button { Text = "+ Thêm sự kiện", Location = new Point(10, 110), Size = new Size(140, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(16, 185, 129), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnAdd.FlatAppearance.BorderSize = 0;
            btnAdd.Click += delegate { AddEvent(); };

            var btnDel = new Button { Text = "🗑 Xóa chọn", Location = new Point(160, 110), Size = new Size(110, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(153, 27, 27), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnDel.FlatAppearance.BorderSize = 0;
            btnDel.Click += delegate { DeleteSelected(); };

            addPanel.Controls.Add(_txtTitle);
            addPanel.Controls.Add(_txtTime);
            addPanel.Controls.Add(_cboColor);
            addPanel.Controls.Add(_cboPriority);
            addPanel.Controls.Add(_cboReminder);
            addPanel.Controls.Add(_chkStar);
            addPanel.Controls.Add(btnAdd);
            addPanel.Controls.Add(btnDel);

            right.Controls.Add(_lstEvents);
            right.Controls.Add(addPanel);
            right.Controls.Add(lblHdr);

            Controls.Add(right);
            Controls.Add(left);
            RefreshEvents();
        }

        private void AddEvent()
        {
            string title = (_txtTitle.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title)) return;
            _store.Events.Add(new CalendarEventItem
            {
                Id = Guid.NewGuid().ToString("N"),
                DateKey = _selectedDate.ToString("yyyy-MM-dd"),
                TimeHm = (_txtTime.Text ?? "09:00").Trim(),
                Title = title,
                ColorHex = _cboColor.Text,
                Priority = _cboPriority.Text,
                ReminderRule = _cboReminder.Text,
                Bookmarked = _chkStar.Checked
            });
            _store.Save();
            _txtTitle.Clear();
            SoundFx.PlayCoin();
            RefreshEvents();
        }

        private void DeleteSelected()
        {
            string key = _selectedDate.ToString("yyyy-MM-dd");
            var dayList = _store.Events.FindAll(delegate(CalendarEventItem ev) { return ev.DateKey == key; });
            int idx = _lstEvents.SelectedIndex;
            if (idx < 0 || idx >= dayList.Count) return;
            _store.Events.Remove(dayList[idx]);
            _store.Save();
            RefreshEvents();
        }

        private void RefreshEvents()
        {
            string key = _selectedDate.ToString("yyyy-MM-dd");
            _lstEvents.Items.Clear();
            for (int i = 0; i < _store.Events.Count; i++)
            {
                CalendarEventItem ev = _store.Events[i];
                if (ev.DateKey != key) continue;
                string star = ev.Bookmarked ? "⭐ " : "";
                _lstEvents.Items.Add(string.Format("{0}[{1}] ({2} • {3}) {4}", star, ev.TimeHm, ev.Priority, ev.ReminderRule, ev.Title));
            }
            if (_lstEvents.Items.Count == 0)
                _lstEvents.Items.Add("(Chưa có sự kiện nào cho ngày " + key + ")");
        }
    }

    public sealed class GoalsPlanForm : Form
    {
        private readonly PlannerStoreData _store;
        private readonly ComboBox _cboHorizon;
        private readonly TextBox _txtCustom;
        private readonly TextBox _txtGoal;
        private readonly CheckedListBox _chkList;
        private static readonly string[] Horizons = new string[]
        {
            "Hôm nay", "Ngày mai", "Tuần này", "Tháng này", "Năm nay", "10 năm", "Tùy chỉnh"
        };

        public GoalsPlanForm(PlannerStoreData store)
        {
            _store = store ?? PlannerStoreData.Load();
            Text = "🎯 Kế Hoạch & Mục Tiêu (Hôm nay → 10 năm)";
            Size = new Size(680, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(16, 23, 38), Padding = new Padding(10) };
            _cboHorizon = new ComboBox { Location = new Point(10, 15), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            _cboHorizon.Items.AddRange(Horizons);
            _cboHorizon.SelectedIndex = 0;
            _cboHorizon.SelectedIndexChanged += delegate
            {
                _txtCustom.Visible = (_cboHorizon.Text == "Tùy chỉnh");
                RefreshGoals();
            };

            _txtCustom = new TextBox { Location = new Point(138, 15), Width = 110, Visible = false, Text = "6 tháng tới", BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtGoal = new TextBox { Location = new Point(138, 15), Width = 380, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var btnAdd = new Button { Text = "+ Thêm mục tiêu", Location = new Point(526, 12), Size = new Size(128, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(126, 34, 206), ForeColor = Color.White, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnAdd.FlatAppearance.BorderSize = 0;
            btnAdd.Click += delegate { AddGoal(); };
            _txtGoal.KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; AddGoal(); } };

            top.Controls.Add(_cboHorizon);
            top.Controls.Add(_txtCustom);
            top.Controls.Add(_txtGoal);
            top.Controls.Add(btnAdd);

            _chkList = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 20, 32),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10f),
                CheckOnClick = true
            };
            _chkList.ItemCheck += delegate(object s, ItemCheckEventArgs e)
            {
                string hz = _cboHorizon.Text;
                var list = _store.Goals.FindAll(delegate(GoalPlanItem g) { return g.Horizon == hz; });
                if (e.Index >= 0 && e.Index < list.Count)
                {
                    list[e.Index].Completed = (e.NewValue == CheckState.Checked);
                    _store.Save();
                }
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = Color.FromArgb(16, 23, 38), Padding = new Padding(10, 6, 10, 6) };
            var btnDel = new Button { Text = "🗑 Xóa mục đã chọn", Dock = DockStyle.Left, Width = 150, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(127, 29, 29), ForeColor = Color.White, Cursor = Cursors.Hand };
            btnDel.FlatAppearance.BorderSize = 0;
            btnDel.Click += delegate { DeleteSelected(); };
            bottom.Controls.Add(btnDel);

            Controls.Add(_chkList);
            Controls.Add(top);
            Controls.Add(bottom);
            RefreshGoals();
        }

        private void AddGoal()
        {
            string t = (_txtGoal.Text ?? "").Trim();
            if (string.IsNullOrEmpty(t)) return;
            _store.Goals.Add(new GoalPlanItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Horizon = _cboHorizon.Text,
                CustomTimeframe = _cboHorizon.Text == "Tùy chỉnh" ? _txtCustom.Text.Trim() : "",
                Title = t,
                Completed = false
            });
            _store.Save();
            _txtGoal.Clear();
            SoundFx.PlayCoin();
            RefreshGoals();
        }

        private void DeleteSelected()
        {
            string hz = _cboHorizon.Text;
            var list = _store.Goals.FindAll(delegate(GoalPlanItem g) { return g.Horizon == hz; });
            int idx = _chkList.SelectedIndex;
            if (idx < 0 || idx >= list.Count) return;
            _store.Goals.Remove(list[idx]);
            _store.Save();
            RefreshGoals();
        }

        private void RefreshGoals()
        {
            string hz = _cboHorizon.Text;
            _txtGoal.Left = (hz == "Tùy chỉnh") ? 256 : 138;
            _txtGoal.Width = (hz == "Tùy chỉnh") ? 262 : 380;
            _chkList.Items.Clear();
            for (int i = 0; i < _store.Goals.Count; i++)
            {
                GoalPlanItem g = _store.Goals[i];
                if (g.Horizon != hz) continue;
                string label = string.IsNullOrEmpty(g.CustomTimeframe) ? g.Title : ("[" + g.CustomTimeframe + "] " + g.Title);
                _chkList.Items.Add(label, g.Completed);
            }
        }
    }

    public sealed class DeepBreatheForm : Form
    {
        private readonly Timer _timer;
        private int _sec = 0;
        private float _radius = 48f;
        private string _phase = "HÍT VÀO (4s)";
        private Color _col = Color.FromArgb(0, 240, 255);

        public DeepBreatheForm()
        {
            Text = "🌬 Thở Sâu 4-4-6 — RoboGuard OLED";
            Size = new Size(380, 380);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(6, 10, 18);
            ForeColor = Color.White;
            DoubleBuffered = true;

            _timer = new Timer { Interval = 50 };
            int tick = 0;
            _timer.Tick += delegate
            {
                tick++;
                int cycle = tick % 280; // 14s total: 4s in (80), 4s hold (80), 6s out (120)
                if (cycle < 80)
                {
                    _phase = "HÍT VÀO CHẬM... (4s)";
                    _col = Color.FromArgb(0, 240, 255);
                    _radius = 48f + (cycle / 80f) * 62f;
                }
                else if (cycle < 160)
                {
                    _phase = "GIỮ NHẸ HƠI THỞ... (4s)";
                    _col = Color.FromArgb(168, 85, 247);
                    _radius = 110f;
                }
                else
                {
                    _phase = "THỞ RA THẬT ÊM... (6s)";
                    _col = Color.FromArgb(52, 211, 153);
                    _radius = 110f - ((cycle - 160) / 120f) * 62f;
                }
                _sec = tick / 20;
                Invalidate();
            };
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width / 2f;
            float cy = Height / 2f - 10f;
            using (var glow = new SolidBrush(Color.FromArgb(45, _col)))
                e.Graphics.FillEllipse(glow, cx - _radius - 16, cy - _radius - 16, (_radius + 16) * 2, (_radius + 16) * 2);
            using (var pen = new Pen(_col, 3.5f))
                e.Graphics.DrawEllipse(pen, cx - _radius, cy - _radius, _radius * 2, _radius * 2);
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                e.Graphics.DrawString(_phase, f, Brushes.White, new RectangleF(20, Height - 76, Width - 40, 34), sf);
            }
            using (var f2 = new Font("Segoe UI", 8.8f))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center })
            {
                e.Graphics.DrawString(string.Format("Đã thư giãn: {0}s • Đóng cửa sổ khi thấy bình tĩnh", _sec), f2, Brushes.Silver, new RectangleF(10, Height - 42, Width - 20, 22), sf);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            base.OnFormClosed(e);
        }
    }

    public sealed class PomodoroTransitionForm : Form
    {
        private readonly Timer _autoClose;
        private readonly bool _toBreak;

        public PomodoroTransitionForm(bool toBreak, int minutes)
        {
            _toBreak = toBreak;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            Size = new Size(460, 230);
            BackColor = toBreak ? Color.FromArgb(14, 24, 34) : Color.FromArgb(20, 16, 36);
            ForeColor = Color.White;
            DoubleBuffered = true;

            Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color accent = toBreak ? Color.FromArgb(251, 207, 232) : Color.FromArgb(125, 211, 252);
                using (var pen = new Pen(accent, 2.5f))
                    pe.Graphics.DrawRectangle(pen, 2, 2, Width - 4, Height - 4);
                using (var f = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    pe.Graphics.DrawString(toBreak ? "🌸 お疲れ様です — NGHỈ NGƠI THÔI" : "⛩ 集中モード — QUAY LẠI TẬP TRUNG", f, new SolidBrush(accent), new RectangleF(16, 48, Width - 32, 36), sf);
                }
                using (var f2 = new Font("Segoe UI", 10.5f))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    string body = toBreak
                        ? string.Format("Bạn làm tốt lắm! Tự động chuyển sang {0} phút nghỉ ngơi nhẹ nhàng...", minutes)
                        : string.Format("Hết giờ nghỉ rồi! Tự động bắt đầu phiên tập trung {0} phút tiếp theo...", minutes);
                    pe.Graphics.DrawString(body, f2, Brushes.WhiteSmoke, new RectangleF(24, 102, Width - 48, 52), sf);
                }
            };

            PlayGentleJapaneseChime();
            _autoClose = new Timer { Interval = 3600 };
            _autoClose.Tick += delegate { _autoClose.Stop(); Close(); };
            _autoClose.Start();
            Click += delegate { _autoClose.Stop(); Close(); };
        }

        public static void PlayGentleJapaneseChime()
        {
            // Synthesize soft Japanese pentatonic bell chime (C5-E5-G5-B5-D6) in memory WAV
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int sr = 22050;
                    double[] freqs = new double[] { 523.25, 659.25, 783.99, 987.77 };
                    double noteDur = 0.42;
                    int totalSamples = (int)(sr * (noteDur * freqs.Length + 0.55));
                    using (var ms = new MemoryStream())
                    using (var bw = new BinaryWriter(ms))
                    {
                        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                        bw.Write(36 + totalSamples * 2);
                        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                        bw.Write(16);
                        bw.Write((short)1);
                        bw.Write((short)1);
                        bw.Write(sr);
                        bw.Write(sr * 2);
                        bw.Write((short)2);
                        bw.Write((short)16);
                        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                        bw.Write(totalSamples * 2);

                        for (int i = 0; i < totalSamples; i++)
                        {
                            double t = i / (double)sr;
                            double val = 0;
                            for (int n = 0; n < freqs.Length; n++)
                            {
                                double nt = t - n * 0.28;
                                if (nt >= 0)
                                {
                                    double env = Math.Exp(-nt * 3.8) * Math.Min(1.0, nt / 0.015);
                                    val += Math.Sin(2.0 * Math.PI * freqs[n] * nt) * env * 0.26;
                                }
                            }
                            short s = (short)Math.Max(-32767, Math.Min(32767, val * 32767));
                            bw.Write(s);
                        }
                        ms.Position = 0;
                        using (var sp = new SoundPlayer(ms))
                        {
                            sp.PlaySync();
                        }
                    }
                }
                catch { }
            });
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _autoClose.Stop();
            _autoClose.Dispose();
            base.OnFormClosed(e);
        }
    }
}
