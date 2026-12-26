using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum OledActivityMode
    {
        None,
        TypingChallenge5Min,
        FruitNinja5Min,
        SpaceAlien5Min,
        FlappyBird5Min,
        Snake5Min,
        Puzzle40965Min,
        Arkanoid5Min
    }

    public partial class OledGameControl : Control
    {
        private class FruitEntity
        {
            public float X, Y, Vx, Vy, Radius;
            public int Kind; // 0=Apple, 1=Orange, 2=Lemon, 3=Grape, 4=Watermelon, 5=GoldenStar, 9=Bomb
            public Color MainColor, AccentColor;
            public bool Sliced;
        }

        private class SlicedHalf
        {
            public float X, Y, Vx, Vy, Radius, Alpha;
            public Color Color;
            public bool LeftHalf;
        }

        private class GlowRing
        {
            public float X, Y, Radius, Alpha;
            public Color Color;
        }

        private class TrailPoint
        {
            public PointF Pt;
            public int LifeMs;
        }

        private class FloatText
        {
            public float X, Y, Alpha;
            public string Text;
            public Color Color;
        }

        private class KeySpark
        {
            public float X, Y, Vx, Vy, Alpha, Size;
            public Color Color;
            public string Glyph;
        }

        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint uPeriod);
        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);

        private readonly Timer _gameTimer;
        private readonly Stopwatch _frameClock = new Stopwatch();
        private long _lastFrameMs = 0;
        private bool _timerHiResActive = false;
        private readonly Random _rng = new Random();

        private static readonly Font HudFontCache = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private static readonly Font SubFontCache = new Font("Segoe UI", 9f);
        private static readonly Font FloatFontCache = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private static readonly Font SparkFontCache = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private static readonly Dictionary<int, SolidBrush> BrushCache = new Dictionary<int, SolidBrush>(64);
        private static readonly Dictionary<long, Pen> PenCache = new Dictionary<long, Pen>(48);

        private static SolidBrush GetGameBrush(Color c)
        {
            int key = c.ToArgb();
            SolidBrush br;
            if (!BrushCache.TryGetValue(key, out br))
            {
                if (BrushCache.Count > 160) BrushCache.Clear();
                br = new SolidBrush(c);
                BrushCache[key] = br;
            }
            return br;
        }

        private static Pen GetGamePen(Color c, float width)
        {
            long key = ((long)(uint)c.ToArgb() << 16) | (uint)Math.Max(1, (int)(width * 10f));
            Pen p;
            if (!PenCache.TryGetValue(key, out p))
            {
                if (PenCache.Count > 96) PenCache.Clear();
                p = new Pen(c, width);
                PenCache[key] = p;
            }
            return p;
        }

        private void StartHiResGameLoop()
        {
            try { if (!_timerHiResActive) { timeBeginPeriod(1); _timerHiResActive = true; } } catch { }
            _frameClock.Restart();
            _lastFrameMs = 0;
            _gameTimer.Interval = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline ? 20 : 16;
            _gameTimer.Start();
        }

        private void StopHiResGameLoop()
        {
            _gameTimer.Stop();
            if (_timerHiResActive)
            {
                _timerHiResActive = false;
                try { timeEndPeriod(1); } catch { }
            }
        }

        private OledActivityMode _mode = OledActivityMode.None;
        private OledActivityMode _lastStartedMode = OledActivityMode.None;
        private int _score = 0;
        private int _combo = 1;
        private int _bestCombo = 1;
        private int _previousHighScore = 0;
        private int _elapsedMs = 0;
        private bool _isGameOver = false;
        private bool _isPaused = false;
        public bool IsPaused { get { return _isPaused; } }

        public void TogglePause()
        {
            if (_mode == OledActivityMode.None || _isGameOver) return;
            _isPaused = !_isPaused;
            if (!_isPaused) _lastFrameMs = _frameClock.ElapsedMilliseconds;
            Invalidate();
        }
        private string _gameOverReason = "";
        private string _langCode = "vi";
        private const int FiveMinutesMs = 5 * 60 * 1000;

        public void SetLanguage(string lang)
        {
            _langCode = AppL10n.NormalizeCode(lang);
            if (_btnFinishEarly != null) _btnFinishEarly.Text = AppL10n.Pick(_langCode, "Dừng & Nhận Gold", "Stop & Claim Gold", "停止并领金币", "終了して報酬受取", "종료 및 골드 받기", "Stopp & Gold holen", "Arrêter & Prendre Or", "Parar y Reclamar Oro");
            if (_btnRetryGame != null) _btnRetryGame.Text = AppL10n.Pick(_langCode, "Chơi lại ngay", "Play Again", "再来一局", "もう一度遊ぶ", "다시 플레이", "Nochmal spielen", "Rejouer", "Jugar otra vez");
            Invalidate();
        }

        public void SetPreviousHighScore(int highScore)
        {
            _previousHighScore = Math.Max(0, highScore);
        }

        private void AddBurstSparks(float x, float y, Color col, int count, string glyph)
        {
            for (int i = 0; i < count; i++)
            {
                if (_keySparks.Count >= 64) break;
                double ang = _rng.NextDouble() * Math.PI * 2.0;
                float spd = 1.6f + (float)_rng.NextDouble() * 4.2f;
                _keySparks.Add(new KeySpark
                {
                    X = x,
                    Y = y,
                    Vx = (float)Math.Cos(ang) * spd,
                    Vy = (float)Math.Sin(ang) * spd - 0.8f,
                    Alpha = 255f,
                    Size = 2.4f + (float)_rng.NextDouble() * 2.8f,
                    Color = col,
                    Glyph = (i == 0 ? glyph : "")
                });
            }
        }

        // Shared controls
        private readonly Button _btnFinishEarly;
        private readonly Button _btnRetryGame;

        // 1. Typing Challenge 5 Min
        private readonly TextBox _txtTypingInput;
        private readonly List<KeySpark> _keySparks = new List<KeySpark>();
        private string _targetSentence = "";
        private string _lastSentence = "";
        private int _typingCompletedCount = 0;
        private int _typingCorrectChars = 0;
        private int _typingTotalKeystrokes = 0;
        private int _typingPrevInputLen = 0;
        private int _typingMistakesInSentence = 0;
        private int _typingFlashMs = 0;
        private int _typingPulseMs = 0;
        private int _typingSentenceElapsedMs = 0;
        private int _typingSentenceLimitMs = 9000;
        private bool _typingSuppressChange = false;

        // 2. Fruit Ninja 5 Min (Hover Mouse swipe — no hold needed)
        private readonly List<FruitEntity> _fruits = new List<FruitEntity>();
        private readonly List<SlicedHalf> _halves = new List<SlicedHalf>();
        private readonly List<GlowRing> _rings = new List<GlowRing>();
        private readonly List<TrailPoint> _trail = new List<TrailPoint>();
        private readonly List<FloatText> _floatTexts = new List<FloatText>();
        private PointF _lastMousePt;
        private bool _hasLastMousePt = false;
        private int _spawnWaveMs = 0;
        private int _fruitsSlicedCount = 0;
        private int _livesRemaining = 3;
        private int _multiSliceWindowMs = 0;
        private int _multiSliceBurstCount = 0;

        public bool IsGameOver { get { return _isGameOver; } }

        /// <summary>
        /// Fires when Typing 5m or Fruit Ninja 5m completes or stops early:
        /// (gameTitle, score, goldEarned, completedFull5Min)
        /// </summary>
        public event Action<string, int, int, bool> ChallengeGameFinished;
        public event Action CancelRequested;

        public OledActivityMode ActiveMode { get { return _mode; } }

        private static readonly string[] TypingSeedBank = new string[]
        {
            "Kiểm soát tâm trí hôm nay là tự do cho chính mình ngày mai.",
            "Hít thở sâu ba giây giúp bạn làm chủ mọi cảm xúc nhất thời.",
            "Mỗi lần thắng một cơn cám dỗ là một lần bản lĩnh mạnh mẽ hơn.",
            "Tập trung làm xong việc quan trọng trước khi giải trí lành mạnh.",
            "Kỷ luật tự giác tạo nên sức mạnh bền bỉ vượt qua mọi thói quen xấu.",
            "Ngồi thẳng lưng, giữ khoảng cách mắt và gõ thật đều nhịp tay.",
            "Thời gian quý giá nhất là lúc bạn hoàn toàn làm chủ sự chú ý của mình.",
            "Đừng đổi tương lai rực rỡ lấy vài phút thỏa mãn ngắn ngủi trên màn hình.",
            "Một ngày sạch sẽ, đầu óc tỉnh táo và tràn đầy năng lượng tích cực.",
            "Khi thấy chán nản, hãy đứng dậy uống nước lọc và vận động nhẹ nhàng.",
            "Người chiến thắng là người biết dừng đúng lúc và kiên trì từng bước nhỏ.",
            "Viết code sạch, học điều mới và bảo vệ sức khỏe đôi mắt mỗi ngày.",
            "Tắt bớt xao nhãng để nghe rõ mục tiêu mà bản thân đã đặt ra.",
            "Sự bình tĩnh luôn thắng sự bốc đồng nếu bạn cho mình vài giây suy nghĩ.",
            "Cơ thể khỏe mạnh, tinh thần sáng suốt bắt đầu từ giấc ngủ đúng giờ.",
            "Không ai có thể ngăn bạn tiến bộ khi bạn quyết tâm thay đổi từ hôm nay.",
            "Từng dòng chữ gõ chính xác rèn luyện đôi tay nhanh và trí óc sắc bén.",
            "Hãy tự hào vì bạn đã chọn con đường khó nhưng xứng đáng hơn nhiều."
        };

        private static readonly string[] TypingDynamicVerbs = new string[]
        {
            "quyết tâm giữ vững", "tập trung hoàn thành", "chủ động rèn luyện", "kiên trì bảo vệ", "tỉnh táo kiểm soát"
        };
        private static readonly string[] TypingDynamicObjects = new string[]
        {
            "chuỗi ngày kỷ luật", "sự tập trung sâu", "mục tiêu công việc", "thói quen buổi tối", "sức khỏe tinh thần"
        };
        private static readonly string[] TypingHardPatterns = new string[]
        {
            "Mục tiêu #1 lúc {0:00}:{1:00} — Không mở tab 18+ & hoàn thành {2}% bài tập!",
            "Combo Tập Trung [x{2}]: Gõ chính xác 100% trong {0} giây (Deadline {1}/12).",
            "Kỷ luật thép @RoboGuard: Tắt xao nhãng, giữ vững nhịp độ {2} WPM!",
            "Ghi chú nhanh #{0}: Đứng dậy uống {1}ml nước & làm việc sâu {2} phút liên tục."
        };

        public OledGameControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.Black;
            Cursor = Cursors.Hand;

            _btnFinishEarly = new Button
            {
                Text = "Dừng & Nhận Gold",
                Size = new Size(134, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 83, 9),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false,
                TabStop = false,
                UseMnemonic = false
            };
            _btnFinishEarly.FlatAppearance.BorderSize = 1;
            _btnFinishEarly.FlatAppearance.BorderColor = Color.FromArgb(251, 191, 36);
            _btnFinishEarly.Click += delegate { FinishCurrentGame(false); };
            Controls.Add(_btnFinishEarly);

            _btnRetryGame = new Button
            {
                Text = "Chơi lại ngay",
                Size = new Size(134, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false,
                TabStop = false,
                UseMnemonic = false
            };
            _btnRetryGame.FlatAppearance.BorderSize = 1;
            _btnRetryGame.FlatAppearance.BorderColor = Color.FromArgb(110, 231, 183);
            _btnRetryGame.Click += delegate
            {
                SoundFx.PlaySelect();
                if (_lastStartedMode == OledActivityMode.TypingChallenge5Min) StartTypingChallenge5Min();
                else if (_lastStartedMode == OledActivityMode.FruitNinja5Min) StartFruitNinja5Min();
                else StartArcadeMode(_lastStartedMode);
            };
            Controls.Add(_btnRetryGame);

            _txtTypingInput = new TextBox
            {
                Visible = false,
                BackColor = Color.FromArgb(16, 24, 38),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle
            };
            _txtTypingInput.TextChanged += OnTypingTextChanged;
            _txtTypingInput.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Escape)
                {
                    ke.SuppressKeyPress = true;
                    FinishCurrentGame(false);
                }
            };
            Controls.Add(_txtTypingInput);

            _gameTimer = new Timer { Interval = 16 };
            _gameTimer.Tick += OnGameTick;

            SizeChanged += delegate { LayoutSubControls(); };
        }

        private void LayoutSubControls()
        {
            if (_btnFinishEarly != null)
            {
                if (_isGameOver)
                    _btnFinishEarly.Location = new Point(Math.Max(10, Width / 2 + 10), Math.Max(60, Height / 2 + 54));
                else
                    _btnFinishEarly.Location = new Point(Math.Max(10, Width - _btnFinishEarly.Width - 12), 10);
            }
            if (_btnRetryGame != null)
            {
                _btnRetryGame.Location = new Point(Math.Max(10, Width / 2 - _btnRetryGame.Width - 10), Math.Max(60, Height / 2 + 54));
            }
            if (_txtTypingInput != null && _mode == OledActivityMode.TypingChallenge5Min)
            {
                int boxW = Math.Max(260, Width - 64);
                _txtTypingInput.SetBounds(32, Math.Max(140, Height - 52), boxW, 32);
            }
        }

        public static int CalculateGoldFromScore(int score, bool completedFull5Min)
        {
            if (score <= 0) return 0;
            return Math.Max(1, (int)Math.Round(score / 8.0) + (completedFull5Min ? 15 : 0));
        }

        public void StartTypingChallenge5Min()
        {
            _mode = OledActivityMode.TypingChallenge5Min;
            _lastStartedMode = OledActivityMode.TypingChallenge5Min;
            _isGameOver = false; _gameOverReason = "";
            _score = 0; _combo = 1; _bestCombo = 1; _elapsedMs = 0;
            _typingCompletedCount = 0; _typingCorrectChars = 0; _typingTotalKeystrokes = 0;
            _typingMistakesInSentence = 0;
            _typingFlashMs = 0; _typingPulseMs = 0;
            _rings.Clear(); _floatTexts.Clear(); _keySparks.Clear();
            PickNextRandomSentence();

            _btnRetryGame.Visible = false;
            _btnFinishEarly.Text = _langCode == "en" ? "Stop & Claim Gold" : "Dừng & Nhận Gold";
            _btnFinishEarly.Visible = true;
            _txtTypingInput.Visible = true;
            _typingSuppressChange = true;
            _txtTypingInput.Text = "";
            _typingPrevInputLen = 0;
            _typingSuppressChange = false;

            LayoutSubControls();
            _txtTypingInput.Focus();
            Cursor = Cursors.Default;
            StartHiResGameLoop();
            Invalidate();
        }

        public void StartFruitNinja5Min()
        {
            _mode = OledActivityMode.FruitNinja5Min;
            _lastStartedMode = OledActivityMode.FruitNinja5Min;
            _isGameOver = false; _gameOverReason = "";
            _score = 0; _combo = 1; _bestCombo = 1; _elapsedMs = 0;
            _fruits.Clear(); _halves.Clear(); _rings.Clear(); _trail.Clear(); _floatTexts.Clear(); _keySparks.Clear();
            _hasLastMousePt = false;
            _spawnWaveMs = 220; _fruitsSlicedCount = 0; _livesRemaining = 3;
            _multiSliceWindowMs = 0; _multiSliceBurstCount = 0;

            _txtTypingInput.Visible = false;
            _btnRetryGame.Visible = false;
            _btnFinishEarly.Text = AppL10n.Pick(_langCode, "Dừng & Nhận Gold", "Stop & Claim Gold", "停止并领金币", "終了して報酬受取", "종료 및 골드 받기", "Stopp & Gold holen", "Arrêter & Prendre Or", "Parar y Reclamar Oro");
            _btnFinishEarly.Visible = true;
            LayoutSubControls();
            SpawnFruitWave(3);
            Cursor = Cursors.Cross;
            StartHiResGameLoop();
            Invalidate();
        }

        public void StopActivity()
        {
            _mode = OledActivityMode.None;
            _isGameOver = false; _gameOverReason = "";
            StopHiResGameLoop();
            _txtTypingInput.Visible = false;
            _btnFinishEarly.Visible = false;
            if (_btnRetryGame != null) _btnRetryGame.Visible = false;
            _fruits.Clear();
            _halves.Clear();
            _trail.Clear();
            _rings.Clear();
            _floatTexts.Clear();
            _keySparks.Clear();
            Invalidate();
        }

        public void TriggerGameOver(string reason)
        {
            if (_mode == OledActivityMode.None || _isGameOver) return;
            _isGameOver = true;
            _gameOverReason = reason ?? "GAME OVER!";
            StopHiResGameLoop();
            if (_txtTypingInput != null) _txtTypingInput.Visible = false;
            SoundFx.PlayMiss();
            _btnFinishEarly.Text = AppL10n.Pick(_langCode, "Lưu điểm & Đóng", "Save & Close", "保存并关闭", "保存して閉じる", "저장 및 닫기", "Speichern & Zu", "Sauver & Fermer", "Guardar y Cerrar");
            _btnFinishEarly.Visible = true;
            if (_btnRetryGame != null) _btnRetryGame.Visible = true;
            Cursor = Cursors.Default;
            LayoutSubControls();
            Invalidate();
        }

        public string PickRandomSentenceForTest()
        {
            return GenerateRandomSentence();
        }

        private static readonly string[] TypingSeedBankEn = new string[]
        {
            "Discipline today builds calm freedom for your future self.",
            "Three steady breaths help you master any passing impulse.",
            "Every distraction overcome makes your focus twice as sharp.",
            "Finish one meaningful task before opening social entertainment.",
            "Sit tall, relax your shoulders, and type with clean steady rhythm.",
            "Deep work creates real confidence that scrolling can never give.",
            "Calm thinking always defeats sudden cravings within seconds.",
            "Guard your attention like gold and build real momentum today."
        };

        private static readonly string[] TypingSeedBankZh = new string[]
        {
            "今天的自律练习是为了明天拥有更清醒自由的人生。",
            "三次深呼吸就能帮你稳住情绪，克制短暂的冲动。",
            "每一次战胜分心诱惑，你的专注力都会加倍成长。",
            "先专注完成手头最重要的事，再享受健康的放松。",
            "挺直腰背保持平静节奏，打字准度与速度齐飞。",
            "深度工作带来的成就感，远胜无意识刷屏的空虚。"
        };

        private static readonly string[] TypingSeedBankJa = new string[]
        {
            "今日の小さな自制が、明日の強い集中力を作ります。",
            "3回の深呼吸で、一時的な衝動を落ち着いて乗り越えよう。",
            "誘惑に勝つたびに、あなたの目標に一歩近づきます。",
            "まずは大切な作業を一つ片付けてから休憩しましょう。"
        };
        private static readonly string[] TypingSeedBankKo = new string[]
        {
            "오늘의 작은 절제가 내일의 강한 집중력을 만듭니다.",
            "세 번의 깊은 호흡으로 순간의 충동을 차분히 넘기세요.",
            "방해 요소를 이길 때마다 집중력이 두 배로 강해집니다.",
            "가장 중요한 목표 하나를 끝낸 뒤에 기분 좋게 쉬세요."
        };
        private static readonly string[] TypingSeedBankDe = new string[]
        {
            "Disziplin heute schenkt dir morgen ruhige Freiheit.",
            "Drei tiefe Atemzüge besiegen jeden kurzen Impuls.",
            "Jede überwundene Ablenkung stärkt deinen klaren Fokus.",
            "Beende erst eine wichtige Aufgabe vor der Pause."
        };
        private static readonly string[] TypingSeedBankFr = new string[]
        {
            "La discipline d'aujourd'hui forge ta liberté de demain.",
            "Trois respirations calmes suffisent pour dominer l'impulsion.",
            "Chaque distraction évitée renforce ta concentration profonde.",
            "Termine d'abord une tâche essentielle avant la pause."
        };
        private static readonly string[] TypingSeedBankEs = new string[]
        {
            "La disciplina de hoy construye tu libertad de mañana.",
            "Tres respiraciones profundas calman cualquier impulso breve.",
            "Cada distracción vencida hace tu enfoque el doble de fuerte.",
            "Completa primero una tarea clave antes de descansar."
        };

        private string GenerateRandomSentence()
        {
            string[] customBank = null;
            switch (_langCode)
            {
                case "en": customBank = TypingSeedBankEn; break;
                case "zh": customBank = TypingSeedBankZh; break;
                case "ja": customBank = TypingSeedBankJa; break;
                case "ko": customBank = TypingSeedBankKo; break;
                case "de": customBank = TypingSeedBankDe; break;
                case "fr": customBank = TypingSeedBankFr; break;
                case "es": customBank = TypingSeedBankEs; break;
            }
            if (customBank != null)
            {
                for (int tries = 0; tries < 6; tries++)
                {
                    string c = customBank[_rng.Next(customBank.Length)];
                    if (!string.Equals(c, _lastSentence, StringComparison.Ordinal)) { _lastSentence = c; return c; }
                }
                return customBank[0];
            }
            double progress = Math.Min(1.0, (double)_elapsedMs / FiveMinutesMs);
            bool allowHard = progress > 0.06 || _typingCompletedCount >= 1;
            for (int tries = 0; tries < 8; tries++)
            {
                string candidate;
                int roll = _rng.Next(100);
                if (allowHard && roll < 58)
                {
                    string tmpl = TypingHardPatterns[_rng.Next(TypingHardPatterns.Length)];
                    candidate = string.Format(tmpl, 10 + _rng.Next(49), 15 + _rng.Next(44), 60 + _rng.Next(40));
                }
                else if (roll < 84)
                {
                    candidate = TypingSeedBank[_rng.Next(TypingSeedBank.Length)];
                }
                else
                {
                    int mins = 10 + _rng.Next(45);
                    int num = 5 + _rng.Next(90);
                    string v = TypingDynamicVerbs[_rng.Next(TypingDynamicVerbs.Length)];
                    string o = TypingDynamicObjects[_rng.Next(TypingDynamicObjects.Length)];
                    candidate = string.Format("Hôm nay tôi sẽ {0} {1} trong {2} phút với {3}% quyết tâm.", v, o, mins, num);
                }
                if (!string.Equals(candidate, _lastSentence, StringComparison.Ordinal))
                {
                    _lastSentence = candidate;
                    return candidate;
                }
            }
            return TypingSeedBank[0];
        }

        private void PickNextRandomSentence()
        {
            _targetSentence = GenerateRandomSentence();
            double progress = Math.Min(1.0, (double)_elapsedMs / FiveMinutesMs);
            int perCharMs = (int)(118 - progress * 44);
            int calcLimit = 2800 + _targetSentence.Length * Math.Max(70, perCharMs);
            _typingSentenceLimitMs = Math.Max(4200, Math.Min(9800, calcLimit));
            _typingSentenceElapsedMs = 0;
            _typingMistakesInSentence = 0;
        }

        private void SpawnKeySparks(Color c, string glyph, int count)
        {
            float baseX = Math.Max(40f, Math.Min(Width - 40f, 36f + ((_txtTypingInput != null ? _txtTypingInput.TextLength : 0) * 10f) % Math.Max(120f, Width - 80f)));
            float baseY = Math.Max(120f, Height - 58f);
            for (int i = 0; i < count; i++)
            {
                if (_keySparks.Count >= 40) _keySparks.RemoveAt(0);
                _keySparks.Add(new KeySpark
                {
                    X = baseX + (float)(_rng.NextDouble() * 14.0 - 7.0),
                    Y = baseY,
                    Vx = (float)(_rng.NextDouble() * 3.8 - 1.9),
                    Vy = -2.2f - (float)_rng.NextDouble() * 2.8f,
                    Alpha = 255f,
                    Size = 2.6f + (float)_rng.NextDouble() * 2.4f,
                    Color = c,
                    Glyph = (i == 0 ? glyph : "")
                });
            }
        }

        private void OnTypingTextChanged(object sender, EventArgs e)
        {
            if (_typingSuppressChange || _mode != OledActivityMode.TypingChallenge5Min || _isGameOver) return;
            string typed = _txtTypingInput.Text ?? "";
            int len = typed.Length;

            if (len > _typingPrevInputLen)
            {
                _typingTotalKeystrokes++;
                int checkIdx = len - 1;
                if (checkIdx < _targetSentence.Length)
                {
                    if (typed[checkIdx] == _targetSentence[checkIdx])
                    {
                        _typingCorrectChars++;
                        _typingPulseMs = 130;
                        SoundFx.PlayClick();
                        Color sc = checkIdx % 2 == 0 ? Color.FromArgb(0, 240, 255) : Color.FromArgb(52, 211, 153);
                        SpawnKeySparks(sc, typed[checkIdx].ToString(), 3);
                    }
                    else
                    {
                        _typingFlashMs = 260;
                        _combo = 1;
                        _typingMistakesInSentence++;
                        SoundFx.PlayMiss();
                        SpawnKeySparks(Color.FromArgb(244, 63, 94), "!", 4);
                        AddGlowRing(Width / 2f, Math.Max(90f, Height - 52f), Color.FromArgb(244, 63, 94));
                        if (_typingMistakesInSentence >= 5)
                        {
                            _typingPrevInputLen = len;
                            TriggerGameOver("SAI QUÁ 5 LỖI TRONG 1 CÂU!");
                            return;
                        }
                    }
                }
            }
            _typingPrevInputLen = len;

            if (string.Equals(typed, _targetSentence, StringComparison.Ordinal))
            {
                _typingCompletedCount++;
                int gained = 22 + Math.Min(28, _combo * 4);
                _score += gained;
                _combo = Math.Min(10, _combo + 1);
                if (_combo > _bestCombo) _bestCombo = _combo;

                SoundFx.PlaySelect();
                AddGlowRing(Width / 2f, Height / 2f, Color.FromArgb(52, 211, 153));
                AddGlowRing(Width / 2f, Height / 2f, Color.FromArgb(0, 240, 255));
                SpawnKeySparks(Color.Gold, "★", 8);
                _floatTexts.Add(new FloatText
                {
                    X = Width / 2f,
                    Y = Math.Max(60f, Height * 0.36f),
                    Alpha = 255f,
                    Text = string.Format("+{0} ĐIỂM! (Combo x{1})", gained, _combo),
                    Color = Color.FromArgb(52, 211, 153)
                });

                PickNextRandomSentence();
                _typingSuppressChange = true;
                _txtTypingInput.Text = "";
                _typingPrevInputLen = 0;
                _typingSuppressChange = false;
            }
            Invalidate();
        }

        private void SpawnFruitWave(int count)
        {
            float w = Math.Max(320f, Width);
            float h = Math.Max(220f, Height);
            double progress = Math.Min(1.0, (double)_elapsedMs / FiveMinutesMs);
            int bombChance = _elapsedMs < 2000 ? 0 : (int)(26 + progress * 16);
            float speedBoost = 1.15f + (float)(progress * 0.50);

            for (int i = 0; i < count; i++)
            {
                int roll = _rng.Next(100);
                int kind;
                Color mainCol, accCol;
                float r;
                if (roll < bombChance)
                {
                    kind = 9; // Bomb
                    mainCol = Color.FromArgb(30, 34, 44);
                    accCol = Color.FromArgb(244, 63, 94);
                    r = 17f;
                }
                else if (roll < bombChance + 8)
                {
                    kind = 5; // Golden Starfruit
                    mainCol = Color.FromArgb(250, 204, 21);
                    accCol = Color.FromArgb(254, 249, 195);
                    r = 12.5f;
                }
                else
                {
                    kind = _rng.Next(5);
                    if (kind == 0) { mainCol = Color.FromArgb(239, 68, 68); accCol = Color.FromArgb(254, 202, 202); r = 13f; }
                    else if (kind == 1) { mainCol = Color.FromArgb(249, 115, 22); accCol = Color.FromArgb(254, 215, 170); r = 13.5f; }
                    else if (kind == 2) { mainCol = Color.FromArgb(234, 179, 8); accCol = Color.FromArgb(254, 240, 138); r = 11.5f; }
                    else if (kind == 3) { mainCol = Color.FromArgb(168, 85, 247); accCol = Color.FromArgb(233, 213, 255); r = 12.5f; }
                    else { mainCol = Color.FromArgb(16, 185, 129); accCol = Color.FromArgb(244, 63, 94); r = 15.5f; }
                }

                float startX = 45f + (float)_rng.NextDouble() * Math.Max(100f, w - 90f);
                float targetCenterX = w * (0.15f + (float)_rng.NextDouble() * 0.70f);
                float vx = (targetCenterX - startX) * (0.022f + (float)_rng.NextDouble() * 0.018f) * speedBoost;
                float peakScale = 0.72f + (float)_rng.NextDouble() * 0.26f;
                float vy = -(float)Math.Sqrt(2.0 * 0.42 * (h * peakScale));

                _fruits.Add(new FruitEntity
                {
                    X = startX,
                    Y = h + r + 4f,
                    Vx = vx,
                    Vy = vy,
                    Radius = r,
                    Kind = kind,
                    MainColor = mainCol,
                    AccentColor = accCol
                });
            }
        }

        private void AddGlowRing(float x, float y, Color c)
        {
            if (_rings.Count >= 16) _rings.RemoveAt(0);
            _rings.Add(new GlowRing { X = x, Y = y, Radius = 8f, Alpha = 235f, Color = c });
        }

        private void OnGameTick(object sender, EventArgs e)
        {
            if (_mode == OledActivityMode.None || _isGameOver) { StopHiResGameLoop(); return; }
            if (_isPaused) { _lastFrameMs = _frameClock.ElapsedMilliseconds; return; }
            long nowMs = _frameClock.ElapsedMilliseconds;
            int dt = (int)Math.Max(6, Math.Min(42, nowMs - _lastFrameMs));
            _lastFrameMs = nowMs;
            float s = dt / 33.333f;
            _elapsedMs += dt;

            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                _rings[i].Radius += 2.8f * s;
                _rings[i].Alpha -= 15f * s;
                if (_rings[i].Alpha <= 0f) _rings.RemoveAt(i);
            }
            for (int i = _floatTexts.Count - 1; i >= 0; i--)
            {
                _floatTexts[i].Y -= 1.2f * s;
                _floatTexts[i].Alpha -= 9f * s;
                if (_floatTexts[i].Alpha <= 0f) _floatTexts.RemoveAt(i);
            }
            for (int i = _keySparks.Count - 1; i >= 0; i--)
            {
                _keySparks[i].X += _keySparks[i].Vx * s;
                _keySparks[i].Y += _keySparks[i].Vy * s;
                _keySparks[i].Vy += 0.14f * s;
                _keySparks[i].Alpha -= 14f * s;
                if (_keySparks[i].Alpha <= 0f) _keySparks.RemoveAt(i);
            }

            if (_mode == OledActivityMode.TypingChallenge5Min)
            {
                if (_typingFlashMs > 0) _typingFlashMs = Math.Max(0, _typingFlashMs - dt);
                if (_typingPulseMs > 0) _typingPulseMs = Math.Max(0, _typingPulseMs - dt);
                _typingSentenceElapsedMs += dt;
                if (_typingSentenceElapsedMs >= _typingSentenceLimitMs)
                {
                    TriggerGameOver(_langCode == "zh" ? "输入超时！" : (_langCode == "en" ? "SENTENCE TIME UP!" : "HẾT GIỜ CÂU ĐÁNH MÁY!"));
                    return;
                }
                if (_elapsedMs >= FiveMinutesMs) { FinishCurrentGame(true); return; }
                Invalidate();
                return;
            }

            if (_mode == OledActivityMode.FruitNinja5Min)
            {
                if (_elapsedMs >= FiveMinutesMs) { FinishCurrentGame(true); return; }

                if (_multiSliceWindowMs > 0)
                {
                    _multiSliceWindowMs -= dt;
                    if (_multiSliceWindowMs <= 0) _multiSliceBurstCount = 0;
                }

                for (int i = _trail.Count - 1; i >= 0; i--)
                {
                    _trail[i].LifeMs -= dt;
                    if (_trail[i].LifeMs <= 0) _trail.RemoveAt(i);
                }

                float h = Math.Max(220f, Height);
                for (int i = _fruits.Count - 1; i >= 0; i--)
                {
                    FruitEntity f = _fruits[i];
                    f.X += f.Vx * s;
                    f.Y += f.Vy * s;
                    f.Vy += 0.42f * s;
                    if (f.Y > h + 55f && f.Vy > 0f)
                    {
                        _fruits.RemoveAt(i);
                        if (f.Kind != 9)
                        {
                            _combo = 1;
                            _livesRemaining--;
                            SoundFx.PlayMiss();
                            if (_livesRemaining <= 0)
                            {
                                TriggerGameOver(_langCode == "zh" ? "掉落超过 3 个水果！" : (_langCode == "en" ? "DROPPED 3 FRUITS!" : "ĐỂ RƠI QUÁ 3 TRÁI CÂY!"));
                                return;
                            }
                        }
                    }
                }

                for (int i = _halves.Count - 1; i >= 0; i--)
                {
                    SlicedHalf sh = _halves[i];
                    sh.X += sh.Vx * s;
                    sh.Y += sh.Vy * s;
                    sh.Vy += 0.36f * s;
                    sh.Alpha -= 7f * s;
                    if (sh.Alpha <= 0f || sh.Y > h + 50f) _halves.RemoveAt(i);
                }

                _spawnWaveMs -= dt;
                if (_spawnWaveMs <= 0)
                {
                    double progress = Math.Min(1.0, (double)_elapsedMs / FiveMinutesMs);
                    int waveCount = progress > 0.55 ? (4 + _rng.Next(3)) : (progress > 0.20 ? (3 + _rng.Next(3)) : (2 + _rng.Next(3)));
                    SpawnFruitWave(waveCount);
                    int nextGap = (int)(860 - progress * 460) + _rng.Next(220);
                    _spawnWaveMs = Math.Max(340, nextGap);
                }
                Invalidate();
            }
            else
            {
                TickArcadeGame(dt, s);
            }
        }

        private void FinishCurrentGame(bool completedFull5Min)
        {
            OledActivityMode endedMode = _mode;
            int finalScore = _score;
            int gold = CalculateGoldFromScore(finalScore, completedFull5Min);
            string title;
            switch (endedMode)
            {
                case OledActivityMode.TypingChallenge5Min: title = "Luyện Gõ Đánh Máy 5 Phút"; break;
                case OledActivityMode.FruitNinja5Min: title = "Chém Hoa Quả OLED 5 Phút"; break;
                case OledActivityMode.SpaceAlien5Min: title = "Bắn Alien Không Gian 5 Phút"; break;
                case OledActivityMode.FlappyBird5Min: title = "Flappy Bird OLED 5 Phút"; break;
                case OledActivityMode.Snake5Min: title = "Rắn Săn Mồi OLED 5 Phút"; break;
                case OledActivityMode.Puzzle40965Min: title = "Ghép Số 4096 OLED"; break;
                case OledActivityMode.Arkanoid5Min: title = "Phá Gạch Arkanoid 5 Phút"; break;
                default: title = "Trò chơi OLED"; break;
            }

            StopActivity();
            if (ChallengeGameFinished != null)
                ChallengeGameFinished(title, finalScore, gold, completedFull5Min);
            else if (CancelRequested != null)
                CancelRequested();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hasLastMousePt = false;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hasLastMousePt = false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isGameOver) return;
            if (_mode == OledActivityMode.SpaceAlien5Min || _mode == OledActivityMode.Arkanoid5Min)
            {
                HandleArcadeMouseMove(e.X, e.Y);
                return;
            }
            if (_mode != OledActivityMode.FruitNinja5Min) return;

            var cur = new PointF(e.X, e.Y);
            AddTrailPoint(cur);
            if (_hasLastMousePt)
            {
                CheckSliceSegment(_lastMousePt, cur);
            }
            _lastMousePt = cur;
            _hasLastMousePt = true;
        }

        private void AddTrailPoint(PointF pt)
        {
            _trail.Add(new TrailPoint { Pt = pt, LifeMs = 150 });
            if (_trail.Count > 24) _trail.RemoveAt(0);
        }

        private static bool SegmentIntersectsCircle(PointF a, PointF b, float cx, float cy, float r)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq < 0.001f)
            {
                float d = (cx - a.X) * (cx - a.X) + (cy - a.Y) * (cy - a.Y);
                return d <= r * r;
            }
            float t = Math.Max(0f, Math.Min(1f, ((cx - a.X) * dx + (cy - a.Y) * dy) / lenSq));
            float px = a.X + t * dx;
            float py = a.Y + t * dy;
            return ((cx - px) * (cx - px) + (cy - py) * (cy - py)) <= r * r;
        }

        private void CheckSliceSegment(PointF a, PointF b)
        {
            for (int i = _fruits.Count - 1; i >= 0; i--)
            {
                FruitEntity f = _fruits[i];
                if (f.Sliced) continue;
                if (!SegmentIntersectsCircle(a, b, f.X, f.Y, f.Radius + 8f)) continue;

                f.Sliced = true;
                _fruits.RemoveAt(i);

                if (f.Kind == 9) // Bomb -> Instant Game Over!
                {
                    AddGlowRing(f.X, f.Y, Color.FromArgb(244, 63, 94));
                    _floatTexts.Add(new FloatText { X = f.X, Y = f.Y - 12f, Alpha = 255f, Text = "BÙM! GAME OVER", Color = Color.FromArgb(248, 113, 113) });
                    TriggerGameOver("CHẠM BOM ĐEN!");
                    return;
                }

                _fruitsSlicedCount++;
                _multiSliceWindowMs = 260;
                _multiSliceBurstCount++;

                int basePts = f.Kind == 5 ? 40 : (10 + f.Kind * 3);
                int gained = basePts + (_multiSliceBurstCount >= 2 ? _multiSliceBurstCount * 8 : 0) + Math.Min(15, (_combo - 1) * 2);
                _score += gained;
                _combo = Math.Min(8, _combo + 1);
                if (_combo > _bestCombo) _bestCombo = _combo;

                if (f.Kind == 5) SoundFx.PlaySelect();
                else SoundFx.PlayHit();

                AddGlowRing(f.X, f.Y, f.MainColor);
                AddBurstSparks(f.X, f.Y, f.MainColor, 8, "");
                _halves.Add(new SlicedHalf { X = f.X - 6, Y = f.Y, Vx = f.Vx - 2.6f, Vy = f.Vy - 1.2f, Radius = f.Radius, Alpha = 255f, Color = f.MainColor, LeftHalf = true });
                _halves.Add(new SlicedHalf { X = f.X + 6, Y = f.Y, Vx = f.Vx + 2.6f, Vy = f.Vy - 1.2f, Radius = f.Radius, Alpha = 255f, Color = f.MainColor, LeftHalf = false });

                string pop = _multiSliceBurstCount >= 2
                    ? string.Format("+{0} CHÉM ĐÔI x{1}!", gained, _multiSliceBurstCount)
                    : ("+" + gained);
                _floatTexts.Add(new FloatText { X = f.X, Y = f.Y - 14f, Alpha = 255f, Text = pop, Color = f.Kind == 5 ? Color.Gold : Color.FromArgb(52, 211, 153) });
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.InterpolationMode = InterpolationMode.Low;
            g.Clear(Color.Black);

            g.DrawRectangle(GetGamePen(Color.FromArgb(0, 200, 225), 2f), 2, 2, Width - 5, Height - 5);

            foreach (GlowRing r in _rings)
            {
                g.DrawEllipse(GetGamePen(Color.FromArgb(Math.Max(0, (int)r.Alpha), r.Color), 2.2f), r.X - r.Radius, r.Y - r.Radius, r.Radius * 2f, r.Radius * 2f);
            }

            if (_isGameOver)
                PaintGameOverOverlay(g);
            else if (_isPaused)
            {
                if (_mode == OledActivityMode.TypingChallenge5Min) PaintTypingGame(g);
                else if (_mode == OledActivityMode.FruitNinja5Min) PaintFruitNinjaGame(g);
                else PaintArcadeGame(g);
                using (var br = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(br, 0, 0, Width, Height);
                using (var f = new Font("Segoe UI", 18f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("⏸ ĐÃ TẠM DỪNG (Nhấn P để tiếp tục)", f, Brushes.Gold, new RectangleF(0, 0, Width, Height), sf);
            }
            else if (_mode == OledActivityMode.TypingChallenge5Min)
                PaintTypingGame(g);
            else if (_mode == OledActivityMode.FruitNinja5Min)
                PaintFruitNinjaGame(g);
            else
                PaintArcadeGame(g);

            foreach (KeySpark ks in _keySparks)
            {
                int ka = Math.Max(0, Math.Min(255, (int)ks.Alpha));
                SolidBrush kb = GetGameBrush(Color.FromArgb(ka, ks.Color));
                g.FillEllipse(kb, ks.X - ks.Size, ks.Y - ks.Size, ks.Size * 2f, ks.Size * 2f);
                if (!string.IsNullOrEmpty(ks.Glyph))
                    g.DrawString(ks.Glyph, SparkFontCache, kb, ks.X + 4f, ks.Y - 12f);
            }

            foreach (FloatText ft in _floatTexts)
            {
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(ft.Text, FloatFontCache, GetGameBrush(Color.FromArgb(Math.Max(0, (int)ft.Alpha), ft.Color)), ft.X, ft.Y, sf);
            }
        }

        private void PaintTypingGame(Graphics g)
        {
            int secLeft = Math.Max(0, (FiveMinutesMs - _elapsedMs + 999) / 1000);
            int goldNow = CalculateGoldFromScore(_score, false);
            double minsElapsed = Math.Max(0.08, _elapsedMs / 60000.0);
            int wpm = (int)Math.Round((_typingCorrectChars / 5.0) / minsElapsed);
            int acc = _typingTotalKeystrokes > 0 ? Math.Min(100, (int)Math.Round(100.0 * _typingCorrectChars / _typingTotalKeystrokes)) : 100;

            using (var targetFont = new Font("Segoe UI", 13.5f, FontStyle.Bold))
            {
                SolidBrush cyanBr = GetGameBrush(Color.FromArgb(0, 240, 255));
                SolidBrush goldBr = GetGameBrush(Color.FromArgb(251, 191, 36));
                g.DrawString(
                    string.Format(AppL10n.Pick(_langCode,
                        "LUYỆN GÕ ĐÁNH MÁY 5P • ĐIỂM: {0}  |  +{1} GOLD  |  {2} WPM ({3}%)",
                        "NEON TYPING 5M • SCORE: {0}  |  +{1} GOLD  |  {2} WPM ({3}%)",
                        "霓虹打字 5分钟 • 分数: {0}  |  +{1} 金币  |  {2} 字/分 ({3}%)",
                        "ネオンタイピング 5分 • スコア: {0} | +{1} G | {2} WPM ({3}%)",
                        "네온 타자 5분 • 점수: {0} | +{1} 골드 | {2} WPM ({3}%)",
                        "NEON-TIPPEN 5M • PUNKTE: {0} | +{1} GOLD | {2} WPM ({3}%)",
                        "FRAPPE NÉON 5M • SCORE: {0} | +{1} OR | {2} MPM ({3}%)",
                        "MECANOGRAFÍA 5M • PTS: {0} | +{1} ORO | {2} PPM ({3}%)"),
                        _score, goldNow, wpm, acc),
                    HudFontCache, cyanBr, 14, 12);
                g.DrawString(
                    string.Format(AppL10n.Pick(_langCode,
                        "Thời gian còn: {0:00}:{1:00}  •  Câu hiện tại: {2:0.0}s  •  Đã xong {3} câu  •  Combo x{4}",
                        "Time left: {0:00}:{1:00}  •  Sentence: {2:0.0}s  •  Done: {3}  •  Combo x{4}",
                        "剩余时间: {0:00}:{1:00}  •  本句倒计时: {2:0.0}s  •  已完成 {3} 句  •  连击 x{4}",
                        "残り: {0:00}:{1:00} • 制限: {2:0.0}s • 完了 {3} • コンボ x{4}",
                        "남은 시간: {0:00}:{1:00} • 문장: {2:0.0}s • 완료 {3} • 콤보 x{4}",
                        "Restzeit: {0:00}:{1:00} • Satz: {2:0.0}s • Fertig: {3} • Kombo x{4}",
                        "Reste: {0:00}:{1:00} • Phrase: {2:0.0}s • Fait: {3} • Combo x{4}",
                        "Restante: {0:00}:{1:00} • Frase: {2:0.0}s • Hecho: {3} • Combo x{4}"),
                        secLeft / 60, secLeft % 60, Math.Max(0, (_typingSentenceLimitMs - _typingSentenceElapsedMs) / 1000.0), _typingCompletedCount, _combo),
                    SubFontCache, goldBr, 14, 34);

                RectangleF box = new RectangleF(24, 60, Math.Max(200, Width - 48), Math.Max(60, Height - 154));
                Color boxBorder = _typingFlashMs > 0
                    ? Color.FromArgb(244, 63, 94)
                    : (_typingPulseMs > 0 ? Color.FromArgb(52, 211, 153) : Color.FromArgb(80, 0, 240, 255));
                using (var bg = new SolidBrush(_typingFlashMs > 0 ? Color.FromArgb(60, 18, 28) : (_typingPulseMs > 0 ? Color.FromArgb(14, 34, 46) : Color.FromArgb(14, 20, 32))))
                using (var pen = new Pen(boxBorder, _typingPulseMs > 0 ? 2.4f : 1.5f))
                {
                    g.FillRectangle(bg, box);
                    g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                }
                float ratioLeft = Math.Max(0f, Math.Min(1f, 1f - (float)_typingSentenceElapsedMs / Math.Max(1, _typingSentenceLimitMs)));
                using (var barBg = new SolidBrush(Color.FromArgb(30, 41, 59)))
                using (var barFg = new SolidBrush(ratioLeft < 0.30f ? Color.FromArgb(244, 63, 94) : Color.FromArgb(0, 240, 255)))
                {
                    g.FillRectangle(barBg, box.X, box.Bottom + 3, box.Width, 5);
                    g.FillRectangle(barFg, box.X, box.Bottom + 3, box.Width * ratioLeft, 5);
                }

                string typed = _txtTypingInput.Text ?? "";
                int matchLen = 0;
                while (matchLen < typed.Length && matchLen < _targetSentence.Length && typed[matchLen] == _targetSentence[matchLen])
                    matchLen++;

                bool hasMismatch = typed.Length > matchLen;

                using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near })
                using (var targetDoneBr = new SolidBrush(Color.FromArgb(52, 211, 153)))
                using (var mismatchBr = new SolidBrush(Color.FromArgb(248, 113, 113)))
                using (var whiteBr = new SolidBrush(Color.White))
                {
                    RectangleF tr = new RectangleF(box.X + 14, box.Y + 12, box.Width - 28, box.Height - 24);
                    g.DrawString(_targetSentence, targetFont, whiteBr, tr, sf);
                    if (matchLen > 0)
                    {
                        float doneRatio = Math.Min(1f, (float)matchLen / Math.Max(1, _targetSentence.Length));
                        using (var progBg = new SolidBrush(Color.FromArgb(40, 16, 185, 129)))
                            g.FillRectangle(progBg, box.X + 2, box.Bottom - 8, (box.Width - 4) * doneRatio, 6);
                    }

                    string statusHint = hasMismatch
                        ? string.Format(AppL10n.Pick(_langCode,
                            "⚠ Sai ở ký tự {0} (Lỗi câu: {1}/5 — Quá 5 lỗi là GAME OVER!)",
                            "⚠ Typo at char {0} (Errors: {1}/5 — 5 = Game Over!)",
                            "⚠ 第 {0} 字有误（本句失误: {1}/5）",
                            "⚠ {0}文字目ミス (ミス {1}/5)",
                            "⚠ {0}번째 글자 오타 (오류 {1}/5)",
                            "⚠ Tippfehler bei {0} (Fehler {1}/5)",
                            "⚠ Erreur car. {0} (Fautes {1}/5)",
                            "⚠ Error pos. {0} (Fallos {1}/5)"), matchLen + 1, _typingMistakesInSentence)
                        : string.Format(AppL10n.Pick(_langCode,
                            "✓ Đúng {0}/{1} ký tự • Cố lên, gõ nhanh kẻo hết giờ!",
                            "✓ Correct {0}/{1} chars • Keep going!",
                            "✓ 已正确 {0}/{1} 字 • 加油！",
                            "✓ {0}/{1}文字 正解！",
                            "✓ {0}/{1}자 정확!",
                            "✓ {0}/{1} Zeichen richtig!",
                            "✓ {0}/{1} car. justes !",
                            "✓ {0}/{1} car. bien!"), matchLen, _targetSentence.Length);
                    g.DrawString(statusHint, HudFontCache, hasMismatch ? mismatchBr : targetDoneBr, 26, Math.Max(120, Height - 82));
                }
            }
        }

        private void PaintGameOverOverlay(Graphics g)
        {
            int goldEarned = CalculateGoldFromScore(_score, false);
            bool newRecord = _score > _previousHighScore && _score > 0;
            int bestNow = Math.Max(_score, _previousHighScore);
            using (var titleF = new Font("Segoe UI", 18f, FontStyle.Bold))
            using (var reasonF = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var scoreF = new Font("Segoe UI", 12.2f, FontStyle.Bold))
            using (var recF = new Font("Segoe UI", 9.2f, FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                float cw = Math.Min(Width - 40, 440);
                float ch = 205;
                float cx = (Width - cw) / 2f;
                float cy = Math.Max(14f, (Height - ch) / 2f - 10f);
                g.FillRectangle(GetGameBrush(Color.FromArgb(24, 14, 24)), cx, cy, cw, ch);
                g.DrawRectangle(GetGamePen(newRecord ? Color.FromArgb(250, 204, 21) : Color.FromArgb(244, 63, 94), 2.5f), cx, cy, cw, ch);
                g.DrawString(newRecord
                    ? AppL10n.Pick(_langCode, "🏆 GAME OVER • KỶ LỤC MỚI!", "🏆 GAME OVER • NEW RECORD!", "🏆 GAME OVER • 新纪录！", "🏆 GAME OVER • 新記録！", "🏆 GAME OVER • 신기록!", "🏆 GAME OVER • NEUER REKORD!", "🏆 GAME OVER • RECORD !", "🏆 GAME OVER • ¡NUEVO RÉCORD!")
                    : "💥 GAME OVER",
                    titleF, GetGameBrush(newRecord ? Color.FromArgb(251, 191, 36) : Color.FromArgb(251, 113, 133)), new RectangleF(cx, cy + 10, cw, 34), sf);
                g.DrawString(_gameOverReason, reasonF, GetGameBrush(Color.White), new RectangleF(cx + 12, cy + 44, cw - 24, 24), sf);
                g.DrawString(string.Format(AppL10n.Pick(_langCode,
                        "ĐIỂM SỐ: {0}   •   COMBO x{1}   •   +{2} GOLD",
                        "SCORE: {0}   •   COMBO x{1}   •   +{2} GOLD",
                        "得分: {0}   •   连击 x{1}   •   +{2} 金币",
                        "スコア: {0} • コンボ x{1} • +{2} G",
                        "점수: {0} • 콤보 x{1} • +{2} 골드",
                        "PUNKTE: {0} • KOMBO x{1} • +{2} GOLD",
                        "SCORE : {0} • COMBO x{1} • +{2} OR",
                        "PUNTOS: {0} • COMBO x{1} • +{2} ORO"),
                        _score, _bestCombo, goldEarned),
                    scoreF, GetGameBrush(Color.FromArgb(251, 191, 36)), new RectangleF(cx + 10, cy + 72, cw - 20, 28), sf);
                g.DrawString(string.Format(AppL10n.Pick(_langCode,
                        "Kỷ lục cá nhân cao nhất: {0} điểm",
                        "Personal Best: {0} pts",
                        "个人最高纪录: {0} 分",
                        "自己ベスト: {0} 点",
                        "개인 최고 기록: {0} 점",
                        "Persönliche Bestleistung: {0}",
                        "Record personnel : {0}",
                        "Récord personal: {0} pts"), bestNow),
                    recF, GetGameBrush(Color.FromArgb(56, 189, 248)), new RectangleF(cx + 10, cy + 102, cw - 20, 22), sf);
            }
        }

        private void PaintFruitNinjaGame(Graphics g)
        {
            int secLeft = Math.Max(0, (FiveMinutesMs - _elapsedMs + 999) / 1000);
            int goldNow = CalculateGoldFromScore(_score, false);
            string hearts = new string('♥', Math.Max(0, _livesRemaining)) + new string('♡', Math.Max(0, 3 - _livesRemaining));

            using (var hudFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (var cyanBr = new SolidBrush(Color.FromArgb(0, 240, 255)))
            using (var goldBr = new SolidBrush(Color.FromArgb(251, 191, 36)))
            {
                g.DrawString(
                    string.Format("CHÉM HOA QUẢ OLED 5P • ĐIỂM: {0}  COMBO: x{1}  MẠNG: {2}  |  +{3} GOLD", _score, _combo, hearts, goldNow),
                    hudFont, cyanBr, 14, 12);
                g.DrawString(
                    string.Format("Còn: {0:00}:{1:00}  •  Đã chém: {2} quả  •  Rê chuột chém — Chạm BOM hoặc rơi 3 quả = GAME OVER!",
                        secLeft / 60, secLeft % 60, _fruitsSlicedCount),
                    hudFont, goldBr, 14, 34);
            }

            // Draw sliced halves
            foreach (SlicedHalf s in _halves)
            {
                int a = Math.Max(0, (int)s.Alpha);
                using (var br = new SolidBrush(Color.FromArgb(a, s.Color)))
                {
                    float startAng = s.LeftHalf ? 90f : 270f;
                    g.FillPie(br, s.X - s.Radius, s.Y - s.Radius, s.Radius * 2f, s.Radius * 2f, startAng, 180f);
                }
            }

            // Draw flying fruits & bombs
            foreach (FruitEntity f in _fruits)
            {
                if (f.Kind == 9)
                {
                    using (var halo = new SolidBrush(Color.FromArgb(75, 244, 63, 94)))
                    using (var body = new SolidBrush(Color.FromArgb(28, 32, 42)))
                    using (var rim = new Pen(Color.FromArgb(244, 63, 94), 2.5f))
                    using (var spark = new SolidBrush(Color.FromArgb(251, 191, 36)))
                    {
                        g.FillEllipse(halo, f.X - f.Radius - 5, f.Y - f.Radius - 5, (f.Radius + 5) * 2f, (f.Radius + 5) * 2f);
                        g.FillEllipse(body, f.X - f.Radius, f.Y - f.Radius, f.Radius * 2f, f.Radius * 2f);
                        g.DrawEllipse(rim, f.X - f.Radius, f.Y - f.Radius, f.Radius * 2f, f.Radius * 2f);
                        g.DrawLine(rim, f.X, f.Y - f.Radius, f.X + 7, f.Y - f.Radius - 7);
                        g.FillEllipse(spark, f.X + 4, f.Y - f.Radius - 10, 6f, 6f);
                    }
                    continue;
                }

                using (var halo = new SolidBrush(Color.FromArgb(55, f.MainColor)))
                using (var fill = new SolidBrush(f.MainColor))
                using (var shine = new SolidBrush(Color.FromArgb(170, f.AccentColor)))
                using (var leaf = new SolidBrush(Color.FromArgb(34, 197, 94)))
                {
                    g.FillEllipse(halo, f.X - f.Radius - 5, f.Y - f.Radius - 5, (f.Radius + 5) * 2f, (f.Radius + 5) * 2f);
                    g.FillEllipse(fill, f.X - f.Radius, f.Y - f.Radius, f.Radius * 2f, f.Radius * 2f);
                    g.FillEllipse(shine, f.X - f.Radius * 0.48f, f.Y - f.Radius * 0.52f, f.Radius * 0.55f, f.Radius * 0.42f);
                    g.FillEllipse(leaf, f.X - 2f, f.Y - f.Radius - 5f, 9f, 5f);
                }
            }

            // Draw katana blade trail
            if (_trail.Count >= 2)
            {
                for (int i = 1; i < _trail.Count; i++)
                {
                    float frac = Math.Max(0.1f, _trail[i].LifeMs / 150f);
                    using (var outerPen = new Pen(Color.FromArgb((int)(160 * frac), 0, 240, 255), 7f * frac) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var innerPen = new Pen(Color.FromArgb((int)(240 * frac), 255, 255, 255), 2.8f * frac) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawLine(outerPen, _trail[i - 1].Pt, _trail[i].Pt);
                        g.DrawLine(innerPen, _trail[i - 1].Pt, _trail[i].Pt);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopHiResGameLoop();
                if (_gameTimer != null) _gameTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
