using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum HabitKind
    {
        Water = 0,
        EyeBreak = 1,
        Posture = 2,
        Stretch = 3,
        DeepBreath = 4,
        Walk = 5,
        FaceWash = 6
    }

    public class HabitDefinition
    {
        public HabitKind Kind { get; set; }
        public string Id { get; set; }
        public string Icon { get; set; }
        public int DefaultIntervalMin { get; set; }
        public int DailyTarget { get; set; }
        public Color Accent { get; set; }

        public string GetTitle(string lang)
        {
            switch (Kind)
            {
                case HabitKind.Water:
                    return AppL10n.Pick(lang, "Uống 1 ly nước lọc", "Drink a glass of water", "喝一杯温开水", "水を1杯飲む", "물 한 잔 마시기", "Ein Glas Wasser trinken", "Boire un verre d'eau", "Beber un vaso de agua");
                case HabitKind.EyeBreak:
                    return AppL10n.Pick(lang, "Nghỉ mắt 20-20-20", "20-20-20 Eye Break", "20-20-20 护眼休息", "20-20-20 目の休憩", "20-20-20 눈 휴식", "20-20-20 Augenpause", "Pause yeux 20-20-20", "Descanso visual 20-20-20");
                case HabitKind.Posture:
                    return AppL10n.Pick(lang, "Chỉnh tư thế ngồi & hạ vai", "Fix posture & relax shoulders", "调整坐姿并放松双肩", "姿勢を正して肩の力を抜く", "자세 교정 및 어깨 이완", "Haltung korrigieren & Schultern lockern", "Corriger la posture", "Corregir postura y hombros");
                case HabitKind.Stretch:
                    return AppL10n.Pick(lang, "Đứng dậy vươn vai giãn cổ", "Stand up & stretch neck/back", "起身伸展肩颈背部", "立ち上がって首・肩を伸ばす", "일어나 목·어깨 스트레칭", "Aufstehen & Nacken dehnen", "Se lever et s'étirer", "Levantarse y estirarse");
                case HabitKind.DeepBreath:
                    return AppL10n.Pick(lang, "Hít thở sâu 5 nhịp (4-4-6)", "5 deep breaths (4-4-6)", "5 次深呼吸（4-4-6）", "深呼吸5回（4-4-6）", "깊은 호흡 5회 (4-4-6)", "5 tiefe Atemzüge (4-4-6)", "5 grandes respirations (4-4-6)", "5 respiraciones profundas");
                case HabitKind.Walk:
                    return AppL10n.Pick(lang, "Đi lại vận động nhẹ 3 phút", "Light 3-minute walk", "轻松走动 3 分钟", "3分間軽く歩く", "3분간 가볍게 걷기", "3 Min. leicht bewegen", "Marcher légèrement 3 min", "Caminar ligero 3 min");
                default:
                    return AppL10n.Pick(lang, "Rửa mặt & thư giãn đầu óc", "Splash cool water & reset", "洗脸放松清醒一下", "顔を洗ってリフレッシュ", "세수하고 리프레시", "Gesicht erfrischen", "Se rafraîchir le visage", "Refrescar el rostro");
            }
        }

        public string GetReason(string lang)
        {
            switch (Kind)
            {
                case HabitKind.Water:
                    return AppL10n.Pick(lang,
                        "Não bộ mất nước nhẹ sẽ giảm tập trung và dễ mỏi đầu. Uống 150–250ml nước ngay nhé!",
                        "Mild dehydration drops focus and causes fatigue. Drink 150–250ml right now!",
                        "轻微缺水会降低专注力并引发疲劳，现在喝一口水吧！",
                        "軽い脱水でも集中力が落ちます。コップ1杯の水でリフレッシュ！",
                        "가벼운 탈수도 집중력을 떨어뜨려요. 지금 물 한 잔 마셔요!",
                        "Leichter Wassermangel senkt den Fokus. Trink jetzt ein Glas Wasser!",
                        "La déshydratation légère réduit la concentration. Bois un verre maintenant !",
                        "La deshidratación leve baja el enfoque. ¡Bebe un vaso ahora!");
                case HabitKind.EyeBreak:
                    return AppL10n.Pick(lang,
                        "Nhìn ra xa 6 mét trong 20 giây và chớp mắt 10 lần để mắt không bị khô và cận tăng!",
                        "Look 6m away for 20s and blink gently 10 times to prevent eye strain.",
                        "远眺 6 米 20 秒并轻眨眼睛 10 次，预防干眼与视疲劳。",
                        "6m先を20秒見つめて10回まばたきし、目の疲れを防ぎましょう。",
                        "6m 먼 곳을 20초 바라보고 10번 깜박여 눈의 피로를 풀어주세요.",
                        "Schau 20 Sek. 6 m in die Ferne und blinzle 10-mal sanft.",
                        "Regarde à 6 m pendant 20 s et cligne doucement 10 fois.",
                        "Mira a 6 m durante 20 s y parpadea suavemente 10 veces.");
                case HabitKind.Posture:
                    return AppL10n.Pick(lang,
                        "Thẳng lưng, thu cằm nhẹ, thả lỏng vai và giữ màn hình cách mắt 50–70cm!",
                        "Straighten spine, tuck chin slightly, relax shoulders, screen 50–70cm away.",
                        "挺直腰背、微收下巴、放松双肩，屏幕保持 50-70cm 距离。",
                        "背筋を伸ばし顎を引いて、画面との距離を50〜70cm保ちましょう。",
                        "허리를 펴고 턱을 당기며 화면 거리를 50~70cm로 맞추세요.",
                        "Rücken gerade, Schultern locker, Bildschirm 50–70 cm entfernt.",
                        "Dos droit, épaules relâchées, écran à 50–70 cm des yeux.",
                        "Espalda recta, hombros relajados y pantalla a 50-70 cm.");
                case HabitKind.Stretch:
                    return AppL10n.Pick(lang,
                        "Ngồi lâu làm cứng cổ vai gáy & lưng dưới. Đứng dậy vươn vai xoay cổ 1–2 phút nha!",
                        "Long sitting stiffens neck and back. Stand up and stretch for 1–2 minutes.",
                        "久坐容易肩颈僵硬，起身伸展腰背与颈部 1-2 分钟吧！",
                        "座りっぱなしは首・肩こりの原因です。1〜2分伸ばしましょう。",
                        "오래 앉아 있으면 목과 허리가 뻐근해져요. 1~2분 스트레칭하세요!",
                        "Langes Sitzen verspannt Nacken und Rücken. Kurz aufstehen & dehnen!",
                        "Rester assis raidit le dos. Lève-toi pour t'étirer 1 à 2 minutes !",
                        "Estar sentado entumece el cuello. ¡Levántate y estírate 1-2 min!");
                case HabitKind.DeepBreath:
                    return AppL10n.Pick(lang,
                        "Hít vào 4s • Giữ 4s • Thở ra chậm 6s giúp giảm căng thẳng và lấy lại sự tỉnh táo!",
                        "Inhale 4s • Hold 4s • Exhale slowly 6s to calm stress and restore clarity.",
                        "吸气 4 秒 • 屏息 4 秒 • 慢呼气 6 秒，快速舒缓压力恢复清醒。",
                        "4秒吸って・4秒止めて・6秒吐く呼吸で頭をクリアにリセット。",
                        "4초 들이마시고 4초 멈춘 뒤 6초 천천히 내쉬며 마음을 안정시켜요.",
                        "4s einatmen • 4s halten • 6s ausatmen für sofortige Ruhe.",
                        "Inspire 4s • Retiens 4s • Expire 6s pour apaiser le stress.",
                        "Inhala 4s • Sostén 4s • Exhala 6s para calmar la mente.");
                case HabitKind.Walk:
                    return AppL10n.Pick(lang,
                        "Đi lại quanh phòng 3 phút giúp máu lưu thông tốt hơn và giảm đau lưng rõ rệt!",
                        "A 3-minute walk boosts circulation and wakes your mind right back up!",
                        "起身走动 3 分钟，促进血液循环，让头脑重新充满活力！",
                        "3分歩くだけで血流が良くなり、気分も一気にリセットされます。",
                        "3분만 걸어도 혈액순환이 좋아지고 머리가 맑아집니다!",
                        "3 Minuten gehen bringt den Kreislauf sofort wieder in Schwung!",
                        "3 minutes de marche relancent la circulation et l'énergie !",
                        "Caminar 3 min reactiva la circulación y despierta la mente.");
                default:
                    return AppL10n.Pick(lang,
                        "Rửa mặt nước mát hoặc nhắm mắt nghỉ 1 phút để đầu óc sáng suốt làm việc tiếp!",
                        "Splash cool water on your face or rest eyes 1 min to refresh your energy!",
                        "用凉水洗脸或闭眼小憩 1 分钟，重新恢复最佳状态！",
                        "冷水で顔を洗うか1分目を閉じて、頭をリフレッシュしましょう！",
                        "시원한 물로 세수하거나 1분 눈을 감고 에너지를 되찾으세요!",
                        "Kurz kalt Wasser ins Gesicht oder 1 Min. Augen schließen zum Auftanken!",
                        "Rafraîchis ton visage à l'eau fraîche ou ferme les yeux 1 min !",
                        "Refresca tu cara con agua fría o descansa la vista 1 minuto.");
            }
        }
    }

    [DataContract]
    public class HabitConfigItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public bool Enabled { get; set; }
        [DataMember] public int IntervalMinutes { get; set; }
    }

    [DataContract]
    public class HabitDailyRecord
    {
        [DataMember] public string DateKey { get; set; }
        [DataMember] public Dictionary<string, int> Counts { get; set; }

        public HabitDailyRecord()
        {
            DateKey = DateTime.Now.ToString("yyyy-MM-dd");
            Counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }
    }

    [DataContract]
    public class HabitStoreData
    {
        [DataMember] public List<HabitConfigItem> Settings { get; set; }
        [DataMember] public List<HabitDailyRecord> History { get; set; }

        public HabitStoreData()
        {
            Settings = new List<HabitConfigItem>();
            History = new List<HabitDailyRecord>();
        }
    }

    public class HabitReminderService
    {
        public static readonly HabitDefinition[] AllHabits = new HabitDefinition[]
        {
            new HabitDefinition { Kind = HabitKind.Water, Id = "water", Icon = "💧", DefaultIntervalMin = 45, DailyTarget = 8, Accent = Color.FromArgb(56, 189, 248) },
            new HabitDefinition { Kind = HabitKind.EyeBreak, Id = "eye", Icon = "👀", DefaultIntervalMin = 25, DailyTarget = 8, Accent = Color.FromArgb(0, 240, 255) },
            new HabitDefinition { Kind = HabitKind.Posture, Id = "posture", Icon = "🪑", DefaultIntervalMin = 35, DailyTarget = 8, Accent = Color.FromArgb(52, 211, 153) },
            new HabitDefinition { Kind = HabitKind.Stretch, Id = "stretch", Icon = "🧍", DefaultIntervalMin = 60, DailyTarget = 6, Accent = Color.FromArgb(167, 139, 250) },
            new HabitDefinition { Kind = HabitKind.DeepBreath, Id = "breath", Icon = "🌬", DefaultIntervalMin = 90, DailyTarget = 5, Accent = Color.FromArgb(244, 114, 182) },
            new HabitDefinition { Kind = HabitKind.Walk, Id = "walk", Icon = "🚶", DefaultIntervalMin = 120, DailyTarget = 4, Accent = Color.FromArgb(251, 191, 36) },
            new HabitDefinition { Kind = HabitKind.FaceWash, Id = "wash", Icon = "🧼", DefaultIntervalMin = 150, DailyTarget = 3, Accent = Color.FromArgb(45, 212, 191) }
        };

        private readonly Dictionary<string, int> _elapsedMinutes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _nextAutoMinutes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Random _rng = new Random();
        public HabitStoreData Data { get; private set; }
        public bool SuppressPersistence { get; set; }

        private static int PickSmartAutoInterval(HabitDefinition def, Random rng, bool isInitialStartup)
        {
            if (isInitialStartup)
            {
                // Stagger initial automatic reminders so the user experiences smart proactive coaching quickly without waiting 45-120 min!
                switch (def.Kind)
                {
                    case HabitKind.EyeBreak: return rng.Next(4, 8);
                    case HabitKind.Posture: return rng.Next(10, 16);
                    case HabitKind.Water: return rng.Next(15, 24);
                    case HabitKind.Stretch: return rng.Next(28, 40);
                    case HabitKind.DeepBreath: return rng.Next(42, 58);
                    case HabitKind.Walk: return rng.Next(65, 85);
                    default: return rng.Next(90, 120);
                }
            }
            int minM = Math.Max(15, (int)Math.Round(def.DefaultIntervalMin * 0.8));
            int maxM = Math.Max(minM + 5, (int)Math.Round(def.DefaultIntervalMin * 1.15));
            return rng.Next(minM, maxM + 1);
        }

        public int GetMinutesUntilNext(string id)
        {
            int elapsed = 0;
            int target = 30;
            _elapsedMinutes.TryGetValue(id, out elapsed);
            if (!_nextAutoMinutes.TryGetValue(id, out target))
            {
                HabitDefinition def = FindById(id);
                target = def.DefaultIntervalMin;
            }
            return Math.Max(1, target - elapsed);
        }

        public HabitReminderService()
        {
            Data = new HabitStoreData();
            EnsureDefaults();
        }

        public static string GetStorePath()
        {
            return Path.Combine(AppConfig.GetAppDataDir(), "habits.json");
        }

        public static HabitReminderService Load()
        {
            var svc = new HabitReminderService();
            try
            {
                string path = GetStorePath();
                if (File.Exists(path))
                {
                    var ser = new DataContractJsonSerializer(typeof(HabitStoreData));
                    using (var fs = File.OpenRead(path))
                    {
                        var loaded = (HabitStoreData)ser.ReadObject(fs);
                        if (loaded != null) svc.Data = loaded;
                    }
                }
            }
            catch { }
            svc.EnsureDefaults();
            return svc;
        }

        public void Save()
        {
            if (SuppressPersistence) return;
            try
            {
                string dir = AppConfig.GetAppDataDir();
                Directory.CreateDirectory(dir);
                string path = GetStorePath();
                var ser = new DataContractJsonSerializer(typeof(HabitStoreData));
                using (var fs = File.Create(path))
                    ser.WriteObject(fs, Data);
            }
            catch { }
        }

        private void EnsureDefaults()
        {
            if (Data == null) Data = new HabitStoreData();
            if (Data.Settings == null) Data.Settings = new List<HabitConfigItem>();
            if (Data.History == null) Data.History = new List<HabitDailyRecord>();
            for (int i = 0; i < AllHabits.Length; i++)
            {
                HabitDefinition def = AllHabits[i];
                HabitConfigItem cfg = GetSetting(def.Id);
                if (cfg == null)
                {
                    cfg = new HabitConfigItem
                    {
                        Id = def.Id,
                        Enabled = true,
                        IntervalMinutes = def.DefaultIntervalMin
                    };
                    Data.Settings.Add(cfg);
                }
                else
                {
                    // System always manages habits automatically — no manual toggle needed.
                    cfg.Enabled = true;
                }
                if (!_elapsedMinutes.ContainsKey(def.Id))
                    _elapsedMinutes[def.Id] = 0;
                if (!_nextAutoMinutes.ContainsKey(def.Id))
                    _nextAutoMinutes[def.Id] = SuppressPersistence ? def.DefaultIntervalMin : PickSmartAutoInterval(def, _rng, true);
            }
        }

        public HabitConfigItem GetSetting(string id)
        {
            for (int i = 0; i < Data.Settings.Count; i++)
            {
                if (string.Equals(Data.Settings[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return Data.Settings[i];
            }
            return null;
        }

        public HabitDailyRecord GetTodayRecord()
        {
            string key = DateTime.Now.ToString("yyyy-MM-dd");
            for (int i = 0; i < Data.History.Count; i++)
            {
                if (string.Equals(Data.History[i].DateKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    if (Data.History[i].Counts == null)
                        Data.History[i].Counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    return Data.History[i];
                }
            }
            var rec = new HabitDailyRecord { DateKey = key };
            Data.History.Add(rec);
            if (Data.History.Count > 60) Data.History.RemoveAt(0);
            return rec;
        }

        public int GetTodayCount(string id)
        {
            var rec = GetTodayRecord();
            int c;
            return rec.Counts.TryGetValue(id, out c) ? c : 0;
        }

        public int MarkHabitDone(string id)
        {
            var rec = GetTodayRecord();
            int cur;
            rec.Counts.TryGetValue(id, out cur);
            cur++;
            rec.Counts[id] = cur;
            _elapsedMinutes[id] = 0;
            HabitDefinition def = FindById(id);
            _nextAutoMinutes[id] = SuppressPersistence ? def.DefaultIntervalMin : PickSmartAutoInterval(def, _rng, false);
            Save();
            return cur;
        }

        public List<HabitDefinition> AdvanceOneMinuteAndGetDue()
        {
            var due = new List<HabitDefinition>();
            for (int i = 0; i < AllHabits.Length; i++)
            {
                HabitDefinition def = AllHabits[i];
                int limit;
                if (SuppressPersistence)
                {
                    HabitConfigItem cfg = GetSetting(def.Id);
                    limit = (cfg != null && cfg.IntervalMinutes > 0) ? cfg.IntervalMinutes : def.DefaultIntervalMin;
                }
                else
                {
                    if (!_nextAutoMinutes.TryGetValue(def.Id, out limit) || limit < 1)
                        limit = PickSmartAutoInterval(def, _rng, false);
                }
                int cur;
                _elapsedMinutes.TryGetValue(def.Id, out cur);
                cur++;
                if (cur >= limit)
                {
                    _elapsedMinutes[def.Id] = 0;
                    _nextAutoMinutes[def.Id] = SuppressPersistence ? def.DefaultIntervalMin : PickSmartAutoInterval(def, _rng, false);
                    due.Add(def);
                }
                else
                {
                    _elapsedMinutes[def.Id] = cur;
                }
            }
            return due;
        }

        public string GetWaterSummaryText()
        {
            return string.Format("💧 {0}/8", GetTodayCount("water"));
        }

        public static HabitDefinition FindById(string id)
        {
            for (int i = 0; i < AllHabits.Length; i++)
            {
                if (string.Equals(AllHabits[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return AllHabits[i];
            }
            return AllHabits[0];
        }
    }

    // Persistent OLED Habit Reminder Popup: stays visible until the user explicitly completes and clicks "✓ Đã làm xong"!
    public class HabitReminderPopupForm : Form
    {
        private readonly HabitDefinition _habit;
        private readonly Timer _pulseTimer;
        private bool _completed = false;
        private int _pulseTick = 0;

        public bool IsCompleted { get { return _completed; } }
        public HabitDefinition Habit { get { return _habit; } }
        public event Action<HabitDefinition> HabitCompleted;

        public HabitReminderPopupForm(HabitDefinition habit, int todayCount, string lang, Rectangle? anchorBounds)
        {
            _habit = habit ?? HabitReminderService.AllHabits[0];
            string l = AppL10n.NormalizeCode(lang);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;
            Size = new Size(344, 178);
            Text = "RoboGuard OLED - " + _habit.GetTitle(l);

            PositionNearAnchor(anchorBounds);

            Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int glowAlpha = 140 + (int)(Math.Sin(_pulseTick * 0.35) * 95);
                using (var outer = new Pen(Color.FromArgb(Math.Max(60, Math.Min(255, glowAlpha)), _habit.Accent), 3f))
                    e.Graphics.DrawRectangle(outer, 1, 1, Width - 3, Height - 3);
                using (var inner = new Pen(Color.FromArgb(70, _habit.Accent), 1f))
                    e.Graphics.DrawRectangle(inner, 5, 5, Width - 11, Height - 11);
            };

            var lblBadge = new Label
            {
                Text = AppL10n.Pick(l,
                    "🔔 NHẮC THÓI QUEN • KHÔNG TỰ TẮT",
                    "🔔 HABIT REMINDER • STAYS UNTIL DONE",
                    "🔔 健康习惯提醒 • 完成后点击关闭",
                    "🔔 習慣リマインダー • 完了まで表示",
                    "🔔 건강 습관 알림 • 완료 전까지 유지",
                    "🔔 GEWOHNHEIT • BLEIBT BIS ERLEDIGT",
                    "🔔 RAPPEL SANTÉ • RESTE JUSQU'À FAIT",
                    "🔔 HÁBITO DIARIO • NO SE CIERRA SOLO"),
                Font = new Font("Segoe UI", 7.6f, FontStyle.Bold),
                ForeColor = _habit.Accent,
                Location = new Point(14, 10),
                Size = new Size(Width - 28, 16),
                UseMnemonic = false
            };

            var lblTitle = new Label
            {
                Text = _habit.Icon + "  " + _habit.GetTitle(l),
                Font = new Font("Segoe UI", 12.2f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(14, 29),
                Size = new Size(Width - 28, 28),
                UseMnemonic = false
            };

            var lblReason = new Label
            {
                Text = _habit.GetReason(l),
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(14, 59),
                Size = new Size(Width - 28, 46),
                UseMnemonic = false
            };

            var lblProgress = new Label
            {
                Text = string.Format(AppL10n.Pick(l,
                    "Hôm nay đã làm: {0}/{1} lần — Làm xong hãy bấm nút bên dưới!",
                    "Today: {0}/{1} done — Click below once completed!",
                    "今日已完成：{0}/{1} 次 — 完成后点击下方按钮！",
                    "今日の達成：{0}/{1} 回 — 終わったら下のボタンを押してね",
                    "오늘 완료: {0}/{1}회 — 끝낸 뒤 아래 버튼을 누르세요!",
                    "Heute: {0}/{1} erledigt — Danach unten klicken!",
                    "Aujourd'hui : {0}/{1} — Clique une fois terminé !",
                    "Hoy: {0}/{1} hechos — ¡Pulsa abajo al terminar!"),
                    todayCount, _habit.DailyTarget),
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 204, 21),
                Location = new Point(14, 107),
                Size = new Size(Width - 28, 18),
                UseMnemonic = false
            };

            var btnDone = new Button
            {
                Text = AppL10n.Pick(l,
                    "✓ ĐÃ LÀM XONG",
                    "✓ I DID IT!",
                    "✓ 我已完成",
                    "✓ 完了しました！",
                    "✓ 완료했어요!",
                    "✓ ERLEDIGT!",
                    "✓ C'EST FAIT !",
                    "✓ ¡YA LO HICE!"),
                Location = new Point(14, 130),
                Size = new Size(Width - 28, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            btnDone.FlatAppearance.BorderColor = Color.FromArgb(110, 231, 183);
            btnDone.FlatAppearance.BorderSize = 1;
            btnDone.Click += delegate { MarkCompleted(); };

            Controls.Add(lblBadge);
            Controls.Add(lblTitle);
            Controls.Add(lblReason);
            Controls.Add(lblProgress);
            Controls.Add(btnDone);

            _pulseTimer = new Timer { Interval = 240 };
            _pulseTimer.Tick += delegate
            {
                _pulseTick++;
                if (!IsDisposed) Invalidate();
            };
            _pulseTimer.Start();
        }

        private void PositionNearAnchor(Rectangle? anchor)
        {
            Rectangle wa = anchor.HasValue
                ? Screen.FromRectangle(anchor.Value).WorkingArea
                : Screen.PrimaryScreen.WorkingArea;
            if (anchor.HasValue)
            {
                int xLeft = anchor.Value.Left - Width - 10;
                int xRight = anchor.Value.Right + 10;
                int x = xLeft >= wa.Left + 4 ? xLeft : Math.Min(wa.Right - Width - 8, xRight);
                int y = Math.Max(wa.Top + 8, Math.Min(anchor.Value.Top + 20, wa.Bottom - Height - 8));
                Location = new Point(x, y);
            }
            else
            {
                Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);
            }
        }

        public void FollowAnchor(Rectangle anchorBounds)
        {
            if (IsDisposed) return;
            PositionNearAnchor((Rectangle?)anchorBounds);
        }

        public void MarkCompleted()
        {
            if (_completed) return;
            _completed = true;
            _pulseTimer.Stop();
            SoundFx.PlayCoin();
            Action<HabitDefinition> cb = HabitCompleted;
            if (cb != null) cb(_habit);
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Never allow auto-close or Alt+F4 bypass; user MUST click "✓ Đã làm xong"!
            if (!_completed && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                SoundFx.PlayMiss();
                return;
            }
            _pulseTimer.Stop();
            _pulseTimer.Dispose();
            base.OnFormClosing(e);
        }
    }

    public class HabitDashboardForm : Form
    {
        public event Action<HabitDefinition> TriggerReminderNowRequested;

        public HabitDashboardForm(HabitReminderService service, string lang)
        {
            string l = AppL10n.NormalizeCode(lang);
            Text = AppL10n.Pick(l,
                "Nhắc thói quen sức khỏe (Uống nước • Nghỉ mắt • Giãn cơ)",
                "Healthy Habit Reminders (Water • Eye Break • Stretch)",
                "健康习惯提醒（喝水 • 护眼 • 伸展）",
                "健康習慣リマインダー（水分・目・ストレッチ）",
                "건강 습관 알림 (물 마시기 • 눈 휴식 • 스트레칭)",
                "Gesunde Gewohnheiten (Wasser • Augen • Dehnen)",
                "Rappels Santé (Eau • Yeux • Étirements)",
                "Hábitos Saludables (Agua • Vista • Estirar)");
            Size = new Size(560, 490);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(12, 16, 26);
            ForeColor = Color.White;

            var lblHdr = new Label
            {
                Text = AppL10n.Pick(l,
                    "🤖 Hệ thống TỰ ĐỘNG chọn giờ thông minh & tự nhắc cạnh Robot (không cần bật/cài tay)!",
                    "🤖 Automatically scheduled by RoboGuard — no manual setup needed!",
                    "🤖 系统自动智能排程提醒，无需手动开关或设置！",
                    "🤖 システムが自動で最適な時間を決めて通知します（手動設定不要）！",
                    "🤖 시스템이 자동으로 최적 시간을 선택해 알려줍니다 (수동 설정 불필요)!",
                    "🤖 Automatisch geplant — keine manuelle Einstellung nötig!",
                    "🤖 Planifié automatiquement — aucun réglage manuel requis !",
                    "🤖 Programado automáticamente — ¡sin configuración manual!"),
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(12, 8, 12, 4),
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                UseMnemonic = false
            };

            var listPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12, 4, 12, 8) };
            int y = 6;
            for (int i = 0; i < HabitReminderService.AllHabits.Length; i++)
            {
                HabitDefinition def = HabitReminderService.AllHabits[i];
                int doneCount = service.GetTodayCount(def.Id);
                int minsLeft = service.GetMinutesUntilNext(def.Id);
                DateTime nextAt = DateTime.Now.AddMinutes(minsLeft);

                var row = new Panel
                {
                    Location = new Point(12, y),
                    Size = new Size(518, 52),
                    BackColor = Color.FromArgb(20, 27, 40)
                };
                row.Paint += delegate(object s, PaintEventArgs pe)
                {
                    using (var p = new Pen(Color.FromArgb(80, def.Accent), 1f))
                        pe.Graphics.DrawRectangle(p, 0, 0, row.Width - 1, row.Height - 1);
                };

                var lblAutoDot = new Label
                {
                    Text = "●",
                    Location = new Point(10, 14),
                    Size = new Size(20, 22),
                    ForeColor = Color.FromArgb(52, 211, 153),
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    BackColor = Color.Transparent
                };

                var lblName = new Label
                {
                    Text = string.Format("{0} {1}  ({2}/{3})", def.Icon, def.GetTitle(l), doneCount, def.DailyTarget),
                    Location = new Point(32, 7),
                    Size = new Size(340, 22),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    UseMnemonic = false
                };

                var lblAutoInfo = new Label
                {
                    Text = AppL10n.Pick(l,
                        string.Format("🤖 Tự động nhắc sau ~{0} phút ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 Auto next reminder in ~{0}m ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 自动提醒：约 {0} 分钟后 ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 自動通知：約{0}分後 ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 자동 알림: 약 {0}분 후 ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 Automatisch in ~{0} Min. ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 Auto dans ~{0} min ({1:HH:mm})", minsLeft, nextAt),
                        string.Format("🤖 Auto en ~{0} min ({1:HH:mm})", minsLeft, nextAt)),
                    Location = new Point(32, 29),
                    Size = new Size(340, 18),
                    ForeColor = Color.FromArgb(110, 231, 183),
                    Font = new Font("Segoe UI", 8.0f, FontStyle.Regular),
                    UseMnemonic = false
                };

                var btnTest = new Button
                {
                    Text = AppL10n.Pick(l, "👁 Xem thử", "👁 Preview", "👁 预览", "👁 プレビュー", "👁 미리보기", "👁 Vorschau", "👁 Aperçu", "👁 Vista"),
                    Location = new Point(402, 11),
                    Size = new Size(104, 30),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(18, 100, 128),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    UseMnemonic = false
                };
                btnTest.FlatAppearance.BorderColor = def.Accent;
                btnTest.Click += delegate
                {
                    SoundFx.PlayClick();
                    Action<HabitDefinition> h = TriggerReminderNowRequested;
                    if (h != null) h(def);
                };

                row.Controls.Add(lblAutoDot);
                row.Controls.Add(lblName);
                row.Controls.Add(lblAutoInfo);
                row.Controls.Add(btnTest);
                listPanel.Controls.Add(row);
                y += 58;
            }

            var btnClose = new Button
            {
                Text = AppL10n.T(l, "btn_close"),
                Dock = DockStyle.Bottom,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += delegate { Close(); };

            Controls.Add(listPanel);
            Controls.Add(lblHdr);
            Controls.Add(btnClose);
        }
    }
}
