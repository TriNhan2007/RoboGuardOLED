using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum OledMood
    {
        Guarding,
        Scanning,
        HappyWink,
        Sleeping,
        Alert18Plus,
        Pleading,
        SparkleStar,
        LoveHeart,
        CoolSunglasses,
        DeterminedFire,
        ChillCalm,
        WinkLeft,
        CheeringJoy,
        CuriousTilt,
        Dizzy,
        CodingFocus,
        Charging
    }

    public class OledRobotControl : Control
    {
        private class SparkParticle
        {
            public float X, Y, Vx, Vy, Life, MaxLife, Size;
            public Color Color;
            public int ShapeKind; // 0=circle, 1=star/diamond, 2=heart
        }

        private readonly Timer _animTimer;
        private readonly Random _rng = new Random();
        private readonly List<SparkParticle> _sparks = new List<SparkParticle>();

        private RobotCharacter _character = RobotCharacter.Aura;
        private OledMood _mood = OledMood.Guarding;
        private bool _isSpeaking = false;
        private int _tick = 0;
        private int _blinkFrames = 0;
        private int _nextBlinkTick = 40;
        private DateTime _nextBlinkUtc = DateTime.UtcNow.AddSeconds(3);
        private DateTime _nextGlanceUtc = DateTime.UtcNow.AddSeconds(4);
        private int _winkFrames = 0;
        private float _lookTargetX = 0f;
        private float _lookCurrentX = 0f;
        private string _speechCaption = "";
        private string _badgeText = "";
        private OledMood _expressiveMood = OledMood.Guarding;
        private Color? _expressiveColor = null;
        private int _expressiveHoldTicks = 0;
        private int _auraDay = 0;
        private string _equippedAccessoryId = "";
        private string _pomodoroText = "";
        private float _phaseSec = 0f;
        private float _lastStepPhaseSec = 0f;
        private bool _externalClockOnly = false;
        private bool _silentAnimationBoost = false;
        private DateTime _winkUntilUtc = DateTime.MinValue;
        private DateTime _blinkUntilUtc = DateTime.MinValue;
        private DateTime _expressiveUntilUtc = DateTime.MinValue;
        private DateTime _nextIdleExprUtc = DateTime.UtcNow.AddSeconds(4);
        private int _idleExprIdx = 0;
        private Bitmap _cachedStaticBg;
        private int _cachedBgW, _cachedBgH, _cachedRimArgb;
        private OledMood _cachedBgMood;
        private bool _cachedAuraTier30;

        [ThreadStatic]
        private static Dictionary<int, SolidBrush> _sbCache;
        [ThreadStatic]
        private static Dictionary<long, Pen> _penCache;

        private static SolidBrush GetBrush(Color c)
        {
            if (_sbCache == null) _sbCache = new Dictionary<int, SolidBrush>(48);
            int key = c.ToArgb();
            SolidBrush br;
            if (!_sbCache.TryGetValue(key, out br))
            {
                if (_sbCache.Count > 128)
                {
                    foreach (var kv in _sbCache) { try { kv.Value.Dispose(); } catch { } }
                    _sbCache.Clear();
                }
                br = new SolidBrush(c);
                _sbCache[key] = br;
            }
            return br;
        }

        private static Pen GetPen(Color c, float w, bool roundCap = false)
        {
            if (_penCache == null) _penCache = new Dictionary<long, Pen>(48);
            long wk = (long)Math.Round(w * 10f);
            long key = (((long)(uint)c.ToArgb()) << 13) | ((wk & 0xFFF) << 1) | (roundCap ? 1L : 0L);
            Pen p;
            if (!_penCache.TryGetValue(key, out p))
            {
                if (_penCache.Count > 128)
                {
                    foreach (var kv in _penCache) { try { kv.Value.Dispose(); } catch { } }
                    _penCache.Clear();
                }
                p = new Pen(c, w);
                if (roundCap) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; }
                _penCache[key] = p;
            }
            return p;
        }

        public bool DrawGearInside { get; set; }
        public bool SilentAnimationBoost
        {
            get { return _silentAnimationBoost; }
            set
            {
                _silentAnimationBoost = value;
                if (value && DateTime.UtcNow.AddSeconds(2) < _nextIdleExprUtc)
                    _nextIdleExprUtc = DateTime.UtcNow.AddSeconds(1.5);
            }
        }
        public bool ExternalClockOnly
        {
            get { return _externalClockOnly; }
            set
            {
                _externalClockOnly = value;
                if (value && _animTimer != null) _animTimer.Stop();
                else UpdateTimerInterval();
            }
        }

        public string PomodoroText
        {
            get { return _pomodoroText; }
            set { string v = value ?? ""; if (_pomodoroText != v) { _pomodoroText = v; Invalidate(); } }
        }

        public int AuraDay
        {
            get { return _auraDay; }
            set { if (_auraDay != value) { _auraDay = Math.Max(0, Math.Min(365, value)); Invalidate(); } }
        }

        public string EquippedAccessoryId
        {
            get { return _equippedAccessoryId; }
            set { string v = value ?? ""; if (_equippedAccessoryId != v) { _equippedAccessoryId = v; Invalidate(); } }
        }

        public RobotCharacter Character
        {
            get { return _character; }
            set { if (_character != value) { _character = value; Invalidate(); } }
        }

        public OledMood Mood
        {
            get { return _mood; }
            set { if (_mood != value) { _mood = value; UpdateTimerInterval(); Invalidate(); } }
        }

        public bool IsSpeaking
        {
            get { return _isSpeaking; }
            set { if (_isSpeaking != value) { _isSpeaking = value; UpdateTimerInterval(); Invalidate(); } }
        }

        public string SpeechCaption
        {
            get { return _speechCaption; }
            set { _speechCaption = value ?? ""; Invalidate(); }
        }

        public string BadgeText
        {
            get { return _badgeText; }
            set { _badgeText = value ?? ""; Invalidate(); }
        }

        public bool ShowCaptionInsideOled { get; set; }

        public OledRobotControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                true);

            BackColor = Color.FromArgb(12, 15, 22);
            Size = new Size(340, 220);
            Cursor = Cursors.Hand;
            ShowCaptionInsideOled = true;

            _animTimer = new Timer { Interval = 85 };
            _animTimer.Tick += OnTick;
            _animTimer.Start();
        }

        public void TriggerHappyWink()
        {
            _winkFrames = 26;
            _winkUntilUtc = DateTime.UtcNow.AddMilliseconds(900);
            TriggerBurst(GetOledAccent(GetEffectiveMood()), 10);
            UpdateTimerInterval();
            Invalidate();
        }

        public void TriggerBurst(Color color, int count = 12)
        {
            TriggerCelebrationBurst(color, count, 0);
        }

        public void TriggerCelebrationBurst(Color color, int count, int style)
        {
            if (Width < 40 || Height < 40) return;
            float cx = Width / 2f;
            float cy = Height * 0.45f;
            for (int i = 0; i < count; i++)
            {
                if (_sparks.Count >= 42) break;
                double ang = (_rng.NextDouble() * Math.PI * 2.0);
                float spd = 1.6f + (float)_rng.NextDouble() * 3.8f;
                Color c = color;
                if (style == 3)
                {
                    // Rainbow confetti palette
                    c = RpgCatalog.FromHsv((i * 42 + _rng.Next(25)) % 360, 0.92, 1.0);
                }
                else if (i % 3 == 1)
                {
                    c = Color.FromArgb(Math.Min(255, color.R + 55), Math.Min(255, color.G + 55), Math.Min(255, color.B + 55));
                }
                int shape = style == 2 ? 2 : (style == 1 ? 1 : (style == 3 ? (i % 3) : 0));
                _sparks.Add(new SparkParticle
                {
                    X = cx + (float)(Math.Cos(ang) * 14f),
                    Y = cy + (float)(Math.Sin(ang) * 10f),
                    Vx = (float)Math.Cos(ang) * spd,
                    Vy = (float)Math.Sin(ang) * spd - 0.65f,
                    Life = 1f,
                    MaxLife = 1f,
                    Size = 2.8f + (float)_rng.NextDouble() * 3.4f,
                    Color = c,
                    ShapeKind = shape
                });
            }
            UpdateTimerInterval();
        }

        public void ShowExpression(OledMood mood, Color accentColor, int holdTicks = 180)
        {
            _expressiveMood = mood;
            _expressiveColor = accentColor;
            _expressiveHoldTicks = Math.Max(30, holdTicks);
            _expressiveUntilUtc = DateTime.UtcNow.AddMilliseconds(Math.Max(1200, holdTicks * 28));
            _winkFrames = 0;
            _winkUntilUtc = DateTime.MinValue;
            TriggerBurst(accentColor, 14);
            UpdateTimerInterval();
            Invalidate();
        }

        private OledMood GetEffectiveMood()
        {
            if (_mood == OledMood.Alert18Plus || _mood == OledMood.Pleading || _mood == OledMood.Sleeping)
                return _mood;
            if (_expressiveHoldTicks > 0 && DateTime.UtcNow < _expressiveUntilUtc)
                return _expressiveMood;
            return _mood;
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimerInterval();
        }

        private void UpdateTimerInterval()
        {
            if (_externalClockOnly || !Visible) { _animTimer.Stop(); return; }

            bool onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
            bool isAnimated = _isSpeaking || _sparks.Count > 0 || _mood == OledMood.Alert18Plus ||
                _mood == OledMood.Pleading || _winkFrames > 0 || _expressiveHoldTicks > 0 ||
                _mood == OledMood.Scanning || _blinkFrames > 0 || Math.Abs(_lookTargetX - _lookCurrentX) > 0.03f;

            if (isAnimated)
                _animTimer.Interval = onBattery ? 48 : 36;
            else if (_mood == OledMood.Sleeping)
                _animTimer.Interval = onBattery ? 400 : 250;
            else
                _animTimer.Interval = onBattery ? 380 : 220;

            if (!_animTimer.Enabled) _animTimer.Start();
        }

        public bool StepExternalFrame(float phaseSec)
        {
            float dt = Math.Max(0.005f, Math.Min(0.08f, phaseSec - _lastStepPhaseSec));
            _lastStepPhaseSec = phaseSec;
            _phaseSec = phaseSec;
            return AdvanceSimulationStep(dt);
        }

        private void OnTick(object sender, EventArgs e)
        {
            float dt = _animTimer != null ? (_animTimer.Interval / 1000f) : 0.033f;
            _phaseSec += dt;
            if (AdvanceSimulationStep(dt)) Invalidate();
        }

        private static readonly OledMood[] SilentIdleMoods = new OledMood[]
        {
            OledMood.WinkLeft,
            OledMood.ChillCalm,
            OledMood.CuriousTilt,
            OledMood.CoolSunglasses,
            OledMood.SparkleStar,
            OledMood.LoveHeart,
            OledMood.CodingFocus,
            OledMood.CheeringJoy
        };

        private static readonly Color[] SilentIdleColors = new Color[]
        {
            Color.FromArgb(0, 240, 255),
            Color.FromArgb(52, 211, 153),
            Color.FromArgb(56, 189, 248),
            Color.FromArgb(167, 139, 250),
            Color.FromArgb(250, 204, 21),
            Color.FromArgb(244, 114, 182),
            Color.FromArgb(56, 189, 248),
            Color.FromArgb(52, 211, 153)
        };

        private bool AdvanceSimulationStep(float dtSec)
        {
            _tick++;
            DateTime now = DateTime.UtcNow;
            bool needRepaint = true;

            if (_winkFrames > 0)
            {
                if (now >= _winkUntilUtc)
                {
                    _winkFrames = 0;
                    UpdateTimerInterval();
                }
            }
            if (_expressiveHoldTicks > 0)
            {
                if (now >= _expressiveUntilUtc)
                {
                    _expressiveHoldTicks = 0;
                    _expressiveColor = null;
                    UpdateTimerInterval();
                }
            }

            // Rich Silent-Mode / Quiet-Idle visual expressions (0 sound, pure living OLED personality!)
            if (_mood == OledMood.Guarding && !_isSpeaking && _winkFrames == 0 && _expressiveHoldTicks == 0 && now >= _nextIdleExprUtc)
            {
                int gapMs = _silentAnimationBoost ? (3400 + _rng.Next(2600)) : (6500 + _rng.Next(4500));
                int holdMs = _silentAnimationBoost ? (2000 + _rng.Next(1100)) : (1800 + _rng.Next(800));
                _nextIdleExprUtc = now.AddMilliseconds(gapMs + holdMs);
                _idleExprIdx = (_idleExprIdx + 1 + _rng.Next(SilentIdleMoods.Length - 1)) % SilentIdleMoods.Length;
                _expressiveMood = SilentIdleMoods[_idleExprIdx];
                _expressiveColor = SilentIdleColors[_idleExprIdx];
                _expressiveHoldTicks = 60;
                _expressiveUntilUtc = now.AddMilliseconds(holdMs);
                UpdateTimerInterval();
            }

            if (_blinkFrames > 0)
            {
                if (now >= _blinkUntilUtc)
                {
                    _blinkFrames = 0;
                    UpdateTimerInterval();
                }
            }
            else if (now >= _nextBlinkUtc)
            {
                _blinkFrames = 3;
                _blinkUntilUtc = now.AddMilliseconds(125);
                _nextBlinkUtc = now.AddMilliseconds(2800 + _rng.Next(3000));
                _nextBlinkTick = _tick + 35;
                UpdateTimerInterval();
            }

            if (now >= _nextGlanceUtc)
            {
                _nextGlanceUtc = now.AddMilliseconds(2400 + _rng.Next(2800));
                float newTarget = (_mood == OledMood.Sleeping || _mood == OledMood.Alert18Plus || _mood == OledMood.Pleading)
                    ? 0f
                    : (float)(_rng.NextDouble() * 2.0 - 1.0);
                if (Math.Abs(newTarget - _lookTargetX) > 0.03f)
                {
                    _lookTargetX = newTarget;
                    UpdateTimerInterval();
                }
            }
            if (Math.Abs(_lookTargetX - _lookCurrentX) > 0.008f)
            {
                _lookCurrentX += (_lookTargetX - _lookCurrentX) * Math.Min(1f, dtSec * 9.5f);
                if (Math.Abs(_lookTargetX - _lookCurrentX) <= 0.008f)
                {
                    _lookCurrentX = _lookTargetX;
                    UpdateTimerInterval();
                }
            }
            float spStep = dtSec * 30f;
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                SparkParticle sp = _sparks[i];
                sp.X += sp.Vx * spStep;
                sp.Y += sp.Vy * spStep;
                sp.Vy += 0.06f * spStep;
                sp.Life -= 0.045f * spStep;
                if (sp.Life <= 0f) { _sparks.RemoveAt(i); if (_sparks.Count == 0) UpdateTimerInterval(); }
            }

            if (_mood == OledMood.Sleeping && !_isSpeaking && _sparks.Count == 0 && (_tick % 6 != 0))
                needRepaint = false;

            return needRepaint;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float w = Width;
            float h = Height;
            if (w < 60 || h < 50) return;

            float bezelPad = Math.Max(4f, Math.Min(w, h) * 0.03f);
            float cornerR = Math.Min(w, h) * 0.16f;
            OledMood effMood = GetEffectiveMood();
            AuraVisualSpec auraSpec = RpgCatalog.GetAuraForDay(_auraDay);
            Color accent = GetOledAccent(effMood);
            Color rimColor = (_auraDay > 0 && effMood == OledMood.Guarding && _expressiveHoldTicks <= 0) ? auraSpec.Primary : accent;

            float sx = bezelPad;
            float sy = bezelPad;
            float sw = w - bezelPad * 2f;
            float sh = h - bezelPad * 2f;
            float screenR = Math.Max(8f, cornerR - bezelPad * 0.6f);

            EnsureStaticBackground(Width, Height, bezelPad, cornerR, screenR, sx, sy, sw, sh, effMood, rimColor);
            if (_cachedStaticBg != null) g.DrawImageUnscaled(_cachedStaticBg, 0, 0);

            using (var screenPath = CreateRoundedPath(sx, sy, sw, sh, screenR))
            {
                g.SetClip(screenPath);

                // Ambient living OLED fireflies (cached brush, 0 allocations)
                SolidBrush ambBrush = GetBrush(Color.FromArgb(42, accent));
                for (int p = 0; p < 6; p++)
                {
                    float px = sx + sw * (0.10f + 0.16f * p) + (float)Math.Sin(_phaseSec * 1.1 + p * 1.4) * 14f;
                    float py = sy + sh * 0.25f + (float)Math.Cos(_phaseSec * 1.3 + p * 1.9) * (sh * 0.18f);
                    float pr = 2.0f + (float)Math.Sin(_phaseSec * 2.4 + p) * 1.0f;
                    g.FillEllipse(ambBrush, px - pr, py - pr, pr * 2f, pr * 2f);
                }

                if (ShowCaptionInsideOled && !string.IsNullOrEmpty(_badgeText))
                {
                    using (var badgeFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (var badgeBrush = new SolidBrush(Color.FromArgb(190, accent)))
                        g.DrawString(_badgeText, badgeFont, badgeBrush, sx + 14f, sy + 10f);
                }

                if (!string.IsNullOrEmpty(_pomodoroText))
                {
                    using (var pomoFont = new Font("Segoe UI", Math.Max(8f, Math.Min(10.5f, sh * 0.055f)), FontStyle.Bold))
                    {
                        SizeF psz = g.MeasureString(_pomodoroText, pomoFont);
                        float px = sx + sw - psz.Width - 16f;
                        float py = sy + 9f;
                        using (var pBg = new SolidBrush(Color.FromArgb(160, 24, 34, 52)))
                        using (var pPen = new Pen(Color.FromArgb(251, 146, 60), 1.4f))
                        using (var pBr = new SolidBrush(Color.FromArgb(253, 186, 116)))
                        {
                            FillRoundedRect(g, pBg, px - 6f, py - 2f, psz.Width + 12f, psz.Height + 4f, 6f);
                            using (var pp = CreateRoundedPath(px - 6f, py - 2f, psz.Width + 12f, psz.Height + 4f, 6f))
                                g.DrawPath(pPen, pp);
                            g.DrawString(_pomodoroText, pomoFont, pBr, px, py);
                        }
                    }
                }

                float floatBob = (float)Math.Sin(_phaseSec * 2.4) * (effMood == OledMood.Sleeping ? 1.0f : 3.2f);
                float cx = sx + sw / 2f;
                float eyeCenterY = sy + sh * (ShowCaptionInsideOled && !string.IsNullOrEmpty(_speechCaption) ? 0.39f : 0.44f) + floatBob;
                float eyeSpread = sw * 0.21f;
                float eyeW = Math.Min(sw * 0.20f, sh * 0.33f);
                float eyeH = eyeW * 1.15f;
                float lookOffset = _lookCurrentX * (sw * 0.045f);

                DrawCharacterEmblem(g, cx, sy + floatBob, sw, sh, accent, effMood);
                if (DrawGearInside)
                {
                    DrawProgressiveAura(g, cx, eyeCenterY, Math.Min(sw, sh), auraSpec);
                    DrawEquippedAccessory(g, cx + lookOffset * 0.3f, eyeCenterY, eyeSpread, eyeW, eyeH, auraSpec);
                }

                bool blinking = (_blinkFrames > 0) && effMood != OledMood.Alert18Plus && effMood != OledMood.Sleeping && effMood != OledMood.CoolSunglasses;
                bool isHappy = (_winkFrames > 0) || (effMood == OledMood.HappyWink);

                if (effMood == OledMood.CoolSunglasses)
                {
                    DrawCoolSunglassesEyes(g, cx + lookOffset * 0.5f, eyeCenterY, eyeSpread, eyeW, eyeH, accent);
                }
                else if (effMood == OledMood.CodingFocus)
                {
                    DrawOledEye(g, cx - eyeSpread + lookOffset, eyeCenterY, eyeW * 0.92f, eyeH * 0.92f, accent, effMood, blinking, false, true);
                    DrawOledEye(g, cx + eyeSpread + lookOffset, eyeCenterY, eyeW * 0.92f, eyeH * 0.92f, accent, effMood, blinking, false, false);
                    // Crisp thin nerd/focus glasses frame
                    float gw = eyeW * 1.18f, gh = eyeH * 0.96f;
                    using (var gPen = new Pen(Color.FromArgb(215, 56, 189, 248), 2.2f))
                    {
                        g.DrawRectangle(gPen, cx - eyeSpread + lookOffset - gw / 2f, eyeCenterY - gh / 2f, gw, gh);
                        g.DrawRectangle(gPen, cx + eyeSpread + lookOffset - gw / 2f, eyeCenterY - gh / 2f, gw, gh);
                        g.DrawLine(gPen, cx - eyeSpread + lookOffset + gw / 2f, eyeCenterY - 2f, cx + eyeSpread + lookOffset - gw / 2f, eyeCenterY - 2f);
                    }
                }
                else
                {
                    DrawOledEye(g, cx - eyeSpread + lookOffset, eyeCenterY, eyeW, eyeH, accent, effMood, blinking, isHappy, true);
                    DrawOledEye(g, cx + eyeSpread + lookOffset, eyeCenterY, eyeW, eyeH, accent, effMood, blinking, isHappy, false);
                }

                if (isHappy || effMood == OledMood.LoveHeart || effMood == OledMood.CheeringJoy || _character == RobotCharacter.Mochi)
                {
                    float cheekY = eyeCenterY + eyeH * 0.54f;
                    float cheekR = eyeW * 0.24f;
                    int cheekAlpha = (isHappy || effMood == OledMood.LoveHeart) ? 105 : 48;
                    Color cheekCol = effMood == OledMood.LoveHeart ? accent : Color.FromArgb(244, 114, 182);
                    using (var cheekBrush = new SolidBrush(Color.FromArgb(cheekAlpha, cheekCol)))
                    {
                        g.FillEllipse(cheekBrush, cx - eyeSpread * 1.38f - cheekR, cheekY, cheekR * 2f, cheekR * 1.1f);
                        g.FillEllipse(cheekBrush, cx + eyeSpread * 1.38f - cheekR, cheekY, cheekR * 2f, cheekR * 1.1f);
                    }
                }

                if (effMood == OledMood.Sleeping)
                {
                    float zPhase = (_tick % 16) / 16f;
                    using (var zFont = new Font("Segoe UI", Math.Max(8f, sh * 0.07f), FontStyle.Bold))
                    using (var zBrush = new SolidBrush(Color.FromArgb((int)(200 * (1f - zPhase * 0.6f)), accent)))
                        g.DrawString("Z", zFont, zBrush, cx + eyeSpread * 1.45f, eyeCenterY - eyeH * 0.6f - zPhase * 16f);
                }

                float mouthY = sy + sh * (ShowCaptionInsideOled && !string.IsNullOrEmpty(_speechCaption) ? 0.68f : 0.78f) + floatBob * 0.65f;
                DrawOledMouth(g, cx, mouthY, sw * 0.34f, sh, accent, effMood);

                for (int i = 0; i < _sparks.Count; i++)
                {
                    SparkParticle sp = _sparks[i];
                    int alpha = Math.Max(0, Math.Min(255, (int)(sp.Life * 235)));
                    using (var halo = new SolidBrush(Color.FromArgb(alpha / 3, sp.Color)))
                    using (var core = new SolidBrush(Color.FromArgb(alpha, sp.Color)))
                    {
                        float r = sp.Size * sp.Life;
                        g.FillEllipse(halo, sp.X - r * 1.8f, sp.Y - r * 1.8f, r * 3.6f, r * 3.6f);
                        if (sp.ShapeKind == 1)
                        {
                            float sr = r * 1.45f;
                            g.FillPolygon(core, new PointF[]
                            {
                                new PointF(sp.X, sp.Y - sr),
                                new PointF(sp.X + sr * 0.85f, sp.Y),
                                new PointF(sp.X, sp.Y + sr),
                                new PointF(sp.X - sr * 0.85f, sp.Y)
                            });
                        }
                        else if (sp.ShapeKind == 2)
                        {
                            float hr = r * 1.1f;
                            g.FillEllipse(core, sp.X - hr, sp.Y - hr * 0.7f, hr * 1.05f, hr * 1.05f);
                            g.FillEllipse(core, sp.X - hr * 0.05f, sp.Y - hr * 0.7f, hr * 1.05f, hr * 1.05f);
                            g.FillPolygon(core, new PointF[] { new PointF(sp.X - hr * 0.95f, sp.Y), new PointF(sp.X + hr * 0.95f, sp.Y), new PointF(sp.X, sp.Y + hr * 1.25f) });
                        }
                        else
                        {
                            g.FillEllipse(core, sp.X - r, sp.Y - r, r * 2f, r * 2f);
                        }
                    }
                }

                if (ShowCaptionInsideOled && !string.IsNullOrEmpty(_speechCaption))
                {
                    var capRect = new RectangleF(sx + 18f, sy + sh * 0.74f, sw - 36f, sh * 0.24f);
                    Color textCol = _expressiveHoldTicks > 0 ? Color.FromArgb(245, Math.Min(255, accent.R + 90), Math.Min(255, accent.G + 90), Math.Min(255, accent.B + 90)) : Color.FromArgb(230, 232, 244, 255);
                    using (var capFont = new Font("Segoe UI", Math.Max(8.5f, Math.Min(10.5f, sh * 0.052f)), _expressiveHoldTicks > 0 ? FontStyle.Bold : FontStyle.Regular))
                    using (var capBrush = new SolidBrush(textCol))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.Word })
                        g.DrawString(_speechCaption, capFont, capBrush, capRect, sf);
                }

                g.FillRectangle(GetBrush(Color.FromArgb(14, 255, 255, 255)), sx, sy, sw, sh * 0.22f);

                g.ResetClip();
            }
        }

        private void DrawCharacterEmblem(Graphics g, float cx, float sy, float sw, float sh, Color accent, OledMood effMood)
        {
            if (effMood == OledMood.Alert18Plus || effMood == OledMood.Pleading) return;

            if (effMood == OledMood.CuriousTilt)
            {
                using (var qFont = new Font("Segoe UI", Math.Max(10f, sh * 0.09f), FontStyle.Bold))
                using (var qBrush = new SolidBrush(accent))
                    g.DrawString("?", qFont, qBrush, cx + sw * 0.27f, sy + sh * 0.14f);
            }
            else if (effMood == OledMood.SparkleStar || effMood == OledMood.CheeringJoy)
            {
                float d = (float)Math.Sin(_tick * 0.25) * 2f;
                DrawSparkStar(g, cx - sw * 0.34f, sy + sh * 0.22f + d, 6f, accent);
                DrawSparkStar(g, cx + sw * 0.34f, sy + sh * 0.22f - d, 6f, accent);
            }
            else if (_character == RobotCharacter.Zen)
            {
                float y = sy + sh * 0.16f;
                using (var halo = new SolidBrush(Color.FromArgb(55, accent)))
                using (var core = new SolidBrush(accent))
                {
                    g.FillEllipse(halo, cx - 10f, y - 10f, 20f, 20f);
                    g.FillEllipse(core, cx - 4f, y - 4f, 8f, 8f);
                }
            }
            else if (_character == RobotCharacter.Titan)
            {
                float y = sy + sh * 0.18f;
                using (var pen = new Pen(Color.FromArgb(140, accent), 3f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - sw * 0.22f, y, cx + sw * 0.22f, y);
                }
            }
            else if (_character == RobotCharacter.Mochi)
            {
                float x = cx + sw * 0.34f;
                float y = sy + sh * 0.16f;
                using (var pen = new Pen(Color.FromArgb(180, accent), 2f))
                {
                    g.DrawLine(pen, x - 5f, y, x + 5f, y);
                    g.DrawLine(pen, x, y - 5f, x, y + 5f);
                }
            }
        }

        private void DrawCoolSunglassesEyes(Graphics g, float cx, float ey, float spread, float ew, float eh, Color accent)
        {
            float lensW = ew * 1.28f;
            float lensH = eh * 0.78f;
            float lx = cx - spread - lensW / 2f;
            float rx = cx + spread - lensW / 2f;
            float topY = ey - lensH / 2f;

            using (var halo = new SolidBrush(Color.FromArgb(45, accent)))
            using (var framePen = new Pen(accent, 3f))
            using (var fill = new SolidBrush(Color.FromArgb(215, 16, 22, 34)))
            using (var sheenPen = new Pen(Color.FromArgb(200, Color.White), 3f))
            {
                sheenPen.StartCap = LineCap.Round; sheenPen.EndCap = LineCap.Round;
                FillRoundedRect(g, halo, lx - 5, topY - 5, lensW + 10, lensH + 10, 8f);
                FillRoundedRect(g, halo, rx - 5, topY - 5, lensW + 10, lensH + 10, 8f);
                FillRoundedRect(g, fill, lx, topY, lensW, lensH, 6f);
                FillRoundedRect(g, fill, rx, topY, lensW, lensH, 6f);
                using (var pL = CreateRoundedPath(lx, topY, lensW, lensH, 6f)) g.DrawPath(framePen, pL);
                using (var pR = CreateRoundedPath(rx, topY, lensW, lensH, 6f)) g.DrawPath(framePen, pR);
                g.DrawLine(framePen, lx + lensW, ey - lensH * 0.12f, rx, ey - lensH * 0.12f);

                float shift = ((_tick % 36) / 36f) * lensW * 0.45f;
                g.DrawLine(sheenPen, lx + lensW * 0.22f + shift * 0.5f, topY + lensH * 0.22f, lx + lensW * 0.46f + shift * 0.5f, topY + lensH * 0.72f);
                g.DrawLine(sheenPen, rx + lensW * 0.22f + shift * 0.5f, topY + lensH * 0.22f, rx + lensW * 0.46f + shift * 0.5f, topY + lensH * 0.72f);
            }
        }

        private static void DrawSparkStar(Graphics g, float x, float y, float r, Color accent)
        {
            var pts = new PointF[]
            {
                new PointF(x, y - r), new PointF(x + r * 0.28f, y - r * 0.28f),
                new PointF(x + r, y), new PointF(x + r * 0.28f, y + r * 0.28f),
                new PointF(x, y + r), new PointF(x - r * 0.28f, y + r * 0.28f),
                new PointF(x - r, y), new PointF(x - r * 0.28f, y - r * 0.28f)
            };
            using (var halo = new SolidBrush(Color.FromArgb(65, accent)))
            using (var brush = new SolidBrush(accent))
            {
                g.FillEllipse(halo, x - r * 1.1f, y - r * 1.1f, r * 2.2f, r * 2.2f);
                g.FillPolygon(brush, pts);
            }
        }

        private void DrawOledEye(
            Graphics g, float ex, float ey, float ew, float eh,
            Color accent, OledMood effMood, bool blinking, bool isHappy, bool isLeft)
        {
            if (effMood == OledMood.Dizzy)
            {
                float rot = (_phaseSec * 320f) % 360f;
                Pen dPen = GetPen(accent, Math.Max(2.6f, ew * 0.12f), true);
                for (int ring = 0; ring < 3; ring++)
                {
                    float rr = ew * (0.48f - ring * 0.13f);
                    g.DrawArc(dPen, ex - rr, ey - rr, rr * 2f, rr * 2f, rot + ring * 110f, 250f);
                }
                return;
            }

            if (effMood == OledMood.Charging)
            {
                float bw = ew * 0.42f, bh = eh * 0.55f;
                var pts = new PointF[]
                {
                    new PointF(ex + bw * 0.15f, ey - bh),
                    new PointF(ex - bw * 0.65f, ey + bh * 0.1f),
                    new PointF(ex + bw * 0.05f, ey + bh * 0.1f),
                    new PointF(ex - bw * 0.25f, ey + bh),
                    new PointF(ex + bw * 0.70f, ey - bh * 0.15f),
                    new PointF(ex - bw * 0.05f, ey - bh * 0.15f)
                };
                using (var fill = new SolidBrush(Color.FromArgb(250, 204, 21)))
                    g.FillPolygon(fill, pts);
                return;
            }

            if (effMood == OledMood.SparkleStar && !blinking)
            {
                float r = ew * 0.58f + (float)Math.Sin(_phaseSec * 4.5) * 2.5f;
                DrawSparkStar(g, ex, ey, r, accent);
                return;
            }

            if (effMood == OledMood.LoveHeart && !blinking)
            {
                float s = ew * 0.52f + (float)Math.Abs(Math.Sin(_phaseSec * 3.4)) * 2.5f;
                using (var gp = new GraphicsPath())
                {
                    gp.AddBezier(ex, ey + s * 0.72f, ex - s * 1.1f, ey + s * 0.1f, ex - s * 0.85f, ey - s * 0.85f, ex, ey - s * 0.28f);
                    gp.AddBezier(ex, ey - s * 0.28f, ex + s * 0.85f, ey - s * 0.85f, ex + s * 1.1f, ey + s * 0.1f, ex, ey + s * 0.72f);
                    gp.CloseFigure();
                    using (var halo = new SolidBrush(Color.FromArgb(65, accent)))
                    using (var fill = new SolidBrush(accent))
                    {
                        g.FillEllipse(halo, ex - s * 1.1f, ey - s * 0.9f, s * 2.2f, s * 1.9f);
                        g.FillPath(fill, gp);
                    }
                }
                return;
            }

            if (effMood == OledMood.ChillCalm && !blinking)
            {
                float penW = Math.Max(3.5f, ew * 0.15f);
                using (var glowPen = new Pen(Color.FromArgb(75, accent), penW + 4f))
                using (var corePen = new Pen(accent, penW))
                {
                    glowPen.StartCap = LineCap.Round; glowPen.EndCap = LineCap.Round;
                    corePen.StartCap = LineCap.Round; corePen.EndCap = LineCap.Round;
                    g.DrawArc(glowPen, ex - ew * 0.50f, ey - eh * 0.30f, ew, eh * 0.65f, 15f, 150f);
                    g.DrawArc(corePen, ex - ew * 0.50f, ey - eh * 0.30f, ew, eh * 0.65f, 15f, 150f);
                }
                return;
            }

            if ((effMood == OledMood.WinkLeft && isLeft) || isHappy || effMood == OledMood.CheeringJoy)
            {
                float penW = Math.Max(3.5f, ew * 0.16f);
                for (int layer = 0; layer < 3; layer++)
                {
                    int alpha = layer == 0 ? 35 : (layer == 1 ? 85 : 255);
                    using (var pen = new Pen(Color.FromArgb(alpha, accent), penW + (2 - layer) * 3.5f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                        g.DrawArc(pen, ex - ew * 0.52f, ey - eh * 0.22f, ew * 1.04f, eh * 0.72f, 195f, 150f);
                    }
                }
                return;
            }

            if (effMood == OledMood.Sleeping || blinking)
            {
                float penW = Math.Max(3f, ew * 0.14f);
                using (var glowPen = new Pen(Color.FromArgb(70, accent), penW + 4f))
                using (var corePen = new Pen(accent, penW))
                {
                    glowPen.StartCap = LineCap.Round; glowPen.EndCap = LineCap.Round;
                    corePen.StartCap = LineCap.Round; corePen.EndCap = LineCap.Round;
                    g.DrawLine(glowPen, ex - ew * 0.5f, ey, ex + ew * 0.5f, ey);
                    g.DrawLine(corePen, ex - ew * 0.5f, ey, ex + ew * 0.5f, ey);
                }
                return;
            }

            if (effMood == OledMood.Pleading)
            {
                float r = ew * 1.15f;
                float pulse = (float)Math.Sin(_tick * 0.35) * 1.2f;
                using (var halo = new SolidBrush(Color.FromArgb(50, accent)))
                using (var eyeBrush = new SolidBrush(accent))
                using (var shine = new SolidBrush(Color.FromArgb(230, Color.White)))
                {
                    g.FillEllipse(halo, ex - r * 0.7f, ey - r * 0.7f, r * 1.4f, r * 1.4f);
                    g.FillEllipse(eyeBrush, ex - r * 0.52f, ey - r * 0.52f + pulse * 0.3f, r * 1.04f, r * 1.04f);
                    g.FillEllipse(shine, ex - r * 0.28f, ey - r * 0.30f, r * 0.34f, r * 0.34f);
                    g.FillEllipse(shine, ex + r * 0.10f, ey + r * 0.10f, r * 0.15f, r * 0.15f);
                }
                using (var browPen = new Pen(accent, Math.Max(2.5f, ew * 0.11f)))
                {
                    browPen.StartCap = LineCap.Round; browPen.EndCap = LineCap.Round;
                    if (isLeft)
                        g.DrawLine(browPen, ex - ew * 0.55f, ey - eh * 0.52f, ex + ew * 0.45f, ey - eh * 0.76f);
                    else
                        g.DrawLine(browPen, ex - ew * 0.45f, ey - eh * 0.76f, ex + ew * 0.55f, ey - eh * 0.52f);
                }
                return;
            }

            if (effMood == OledMood.Alert18Plus)
            {
                PointF[] eyePoly = isLeft
                    ? new PointF[]
                    {
                        new PointF(ex - ew * 0.58f, ey - eh * 0.44f),
                        new PointF(ex + ew * 0.58f, ey - eh * 0.04f),
                        new PointF(ex + ew * 0.44f, ey + eh * 0.40f),
                        new PointF(ex - ew * 0.50f, ey + eh * 0.30f)
                    }
                    : new PointF[]
                    {
                        new PointF(ex - ew * 0.58f, ey - eh * 0.04f),
                        new PointF(ex + ew * 0.58f, ey - eh * 0.44f),
                        new PointF(ex + ew * 0.50f, ey + eh * 0.30f),
                        new PointF(ex - ew * 0.44f, ey + eh * 0.40f)
                    };

                using (var haloBrush = new SolidBrush(Color.FromArgb(55, accent)))
                    g.FillEllipse(haloBrush, ex - ew * 0.85f, ey - eh * 0.75f, ew * 1.7f, eh * 1.5f);
                using (var eyeBrush = new SolidBrush(accent))
                    g.FillPolygon(eyeBrush, eyePoly);
                return;
            }

            float pulseG = (effMood == OledMood.Guarding) ? (float)Math.Sin(_phaseSec * 2.5) * 1.5f : 0f;
            float wUse, hUse, rad;

            if (effMood == OledMood.CuriousTilt)
            {
                wUse = isLeft ? ew * 1.15f : ew * 0.80f;
                hUse = isLeft ? eh * 1.08f : eh * 0.68f;
                rad = wUse * 0.46f;
            }
            else if (effMood == OledMood.DeterminedFire)
            {
                wUse = ew * 1.10f; hUse = eh * 0.78f; rad = wUse * 0.20f;
            }
            else if (_character == RobotCharacter.Titan) { wUse = ew * 1.25f; hUse = eh * 0.68f; rad = wUse * 0.16f; }
            else if (_character == RobotCharacter.Mochi) { wUse = ew * 1.08f; hUse = eh * 1.08f; rad = wUse * 0.48f; }
            else if (_character == RobotCharacter.Zen) { wUse = ew * 1.05f; hUse = eh * 0.82f; rad = wUse * 0.42f; }
            else { wUse = ew; hUse = eh; rad = ew * 0.32f; }

            float rx = ex - wUse / 2f;
            float ry = ey - hUse / 2f;

            FillRoundedRect(g, GetBrush(Color.FromArgb(24, accent)), rx - 8f - pulseG, ry - 8f - pulseG, wUse + 16f + pulseG * 2f, hUse + 16f + pulseG * 2f, rad + 6f);
            FillRoundedRect(g, GetBrush(Color.FromArgb(65, accent)), rx - 3f, ry - 3f, wUse + 6f, hUse + 6f, rad + 3f);
            FillRoundedRect(g, GetBrush(accent), rx, ry, wUse, hUse, rad);
            FillRoundedRect(g, GetBrush(Color.FromArgb(48, 255, 255, 255)), rx + 2f, ry + 1.5f, wUse - 4f, hUse * 0.42f, Math.Max(4f, rad * 0.75f));

            SolidBrush spec = GetBrush(Color.FromArgb(175, 255, 255, 255));
            g.FillEllipse(spec, rx + wUse * 0.18f, ry + hUse * 0.16f, wUse * 0.22f, hUse * 0.22f);
            if (_character == RobotCharacter.Mochi)
                g.FillEllipse(spec, rx + wUse * 0.58f, ry + hUse * 0.58f, wUse * 0.12f, hUse * 0.12f);

            if (effMood == OledMood.DeterminedFire)
            {
                using (var browPen = new Pen(accent, Math.Max(3f, ew * 0.14f)))
                {
                    browPen.StartCap = LineCap.Round; browPen.EndCap = LineCap.Round;
                    if (isLeft) g.DrawLine(browPen, ex - ew * 0.60f, ry - 8f, ex + ew * 0.46f, ry + 4f);
                    else g.DrawLine(browPen, ex - ew * 0.46f, ry + 4f, ex + ew * 0.60f, ry - 8f);
                }
            }
        }

        private void DrawOledMouth(Graphics g, float cx, float my, float mouthW, float sh, Color accent, OledMood effMood)
        {
            if (_isSpeaking)
            {
                const int bars = 9;
                float barW = Math.Max(3f, mouthW / (bars * 1.85f));
                float gap = (mouthW - bars * barW) / (bars - 1);
                float startX = cx - mouthW / 2f;
                float maxBarH = Math.Max(14f, sh * 0.15f);

                SolidBrush glowBrush = GetBrush(Color.FromArgb(60, accent));
                SolidBrush barBrush = GetBrush(accent);
                for (int i = 0; i < bars; i++)
                {
                    double centerWeight = 1.0 - Math.Abs(i - (bars - 1) / 2.0) / 5.5;
                    double wave = Math.Abs(Math.Sin(_phaseSec * 12.0 + i * 0.88));
                    float bh = 4f + (float)(wave * centerWeight * maxBarH);
                    float bx = startX + i * (barW + gap);
                    FillRoundedRect(g, glowBrush, bx - 1.5f, my - bh / 2f - 1.5f, barW + 3f, bh + 3f, 3f);
                    FillRoundedRect(g, barBrush, bx, my - bh / 2f, barW, bh, 2.5f);
                }
                return;
            }

            float stroke = Math.Max(2.5f, sh * 0.016f);
            using (var glowPen = new Pen(Color.FromArgb(75, accent), stroke + 4f))
            using (var corePen = new Pen(accent, stroke))
            {
                glowPen.StartCap = LineCap.Round; glowPen.EndCap = LineCap.Round;
                corePen.StartCap = LineCap.Round; corePen.EndCap = LineCap.Round;

                if (effMood == OledMood.Alert18Plus || effMood == OledMood.Pleading)
                {
                    g.DrawArc(glowPen, cx - mouthW * 0.28f, my - 2f, mouthW * 0.56f, sh * 0.09f, 200f, 140f);
                    g.DrawArc(corePen, cx - mouthW * 0.28f, my - 2f, mouthW * 0.56f, sh * 0.09f, 200f, 140f);
                }
                else if (effMood == OledMood.Sleeping)
                {
                    g.DrawLine(glowPen, cx - mouthW * 0.18f, my, cx + mouthW * 0.18f, my);
                    g.DrawLine(corePen, cx - mouthW * 0.18f, my, cx + mouthW * 0.18f, my);
                }
                else if (effMood == OledMood.CuriousTilt)
                {
                    g.DrawEllipse(corePen, cx - 6f, my - 6f, 12f, 12f);
                }
                else if (_character == RobotCharacter.Mochi || effMood == OledMood.LoveHeart)
                {
                    float r = mouthW * 0.14f;
                    g.DrawArc(corePen, cx - r * 2f, my - r * 0.4f, r * 2f, r * 1.4f, 0f, 180f);
                    g.DrawArc(corePen, cx, my - r * 0.4f, r * 2f, r * 1.4f, 0f, 180f);
                }
                else
                {
                    float arcH = Math.Max(10f, sh * 0.075f);
                    g.DrawArc(glowPen, cx - mouthW * 0.30f, my - arcH * 0.55f, mouthW * 0.60f, arcH, 18f, 144f);
                    g.DrawArc(corePen, cx - mouthW * 0.30f, my - arcH * 0.55f, mouthW * 0.60f, arcH, 18f, 144f);
                }
            }
        }

        private Color GetOledAccent(OledMood effMood)
        {
            if (effMood == OledMood.Alert18Plus) return Color.FromArgb(255, 46, 76);
            if (effMood == OledMood.Pleading) return Color.FromArgb(251, 146, 60);
            if (effMood == OledMood.Sleeping) return Color.FromArgb(255, 176, 32);
            if (_expressiveHoldTicks > 0 && _expressiveColor.HasValue) return _expressiveColor.Value;

            switch (_character)
            {
                case RobotCharacter.Titan: return Color.FromArgb(56, 189, 248);
                case RobotCharacter.Mochi: return Color.FromArgb(244, 114, 182);
                case RobotCharacter.Zen: return Color.FromArgb(52, 211, 153);
                default: return Color.FromArgb(0, 240, 255);
            }
        }

        private void DrawProgressiveAura(Graphics g, float cx, float cy, float scale, AuraVisualSpec spec)
        {
            if (spec == null || spec.Day <= 0) return;

            for (int rIdx = 0; rIdx < spec.RingCount; rIdx++)
            {
                float rad = scale * (0.42f + rIdx * 0.11f);
                Color ringC = (rIdx % 2 == 0) ? spec.Primary : spec.Secondary;
                using (var pen = new Pen(Color.FromArgb(Math.Max(32, 95 - rIdx * 18), ringC), 2.2f))
                {
                    if (rIdx >= 1) pen.DashStyle = DashStyle.Dash;
                    float startA = (_tick * (rIdx % 2 == 0 ? 3.5f : -2.8f) + rIdx * 45f) % 360f;
                    g.DrawArc(pen, cx - rad, cy - rad * 0.72f, rad * 2f, rad * 1.44f, startA, 250f);
                }
            }

            if (spec.ParticleCount > 0)
            {
                float orbitW = scale * 0.52f;
                float orbitH = scale * 0.35f;
                for (int i = 0; i < spec.ParticleCount; i++)
                {
                    double a = _tick * 0.07 + i * (Math.PI * 2.0 / spec.ParticleCount);
                    float px = cx + (float)Math.Cos(a) * orbitW;
                    float py = cy + (float)Math.Sin(a) * orbitH;
                    Color pc = (i % 2 == 0) ? spec.Primary : spec.Secondary;
                    using (var pBr = new SolidBrush(Color.FromArgb(170, pc)))
                        g.FillEllipse(pBr, px - 2.5f, py - 2.5f, 5f, 5f);
                }
            }
        }

        private void DrawEquippedAccessory(Graphics g, float cx, float eyeY, float spread, float ew, float eh, AuraVisualSpec aura)
        {
            RpgShopItem item = RpgCatalog.FindItemById(_equippedAccessoryId);
            AccessoryVisualKind kind = item != null ? item.VisualKind : AccessoryVisualKind.None;
            Color col = item != null ? item.PrimaryColor : (aura != null ? aura.Primary : Color.Gold);

            // Auto-milestone accessory preview if none manually bought/equipped yet cleanly rewards higher streak days!
            if (kind == AccessoryVisualKind.None && _auraDay > 0)
            {
                if (_auraDay >= 180) { kind = AccessoryVisualKind.RoyalCrown; col = aura.Primary; }
                else if (_auraDay >= 60) { kind = AccessoryVisualKind.AngelHalo; col = aura.Primary; }
                else if (_auraDay >= 14) { kind = AccessoryVisualKind.StarAntenna; col = aura.Primary; }
                else if (_auraDay >= 1) { kind = AccessoryVisualKind.FocusBand; col = aura.Primary; }
            }
            if (kind == AccessoryVisualKind.None) return;

            if (item != null && item.Rarity == ItemRarity.NullRarity && (_tick % 6 == 0))
                col = Color.FromArgb(34, 211, 238);

            float topY = eyeY - eh * 0.85f;
            using (var fill = new SolidBrush(col))
            using (var glow = new SolidBrush(Color.FromArgb(55, col)))
            using (var pen = new Pen(col, 2.5f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                if (kind == AccessoryVisualKind.RoyalCrown || kind == AccessoryVisualKind.PhoenixCrown || kind == AccessoryVisualKind.NullGlitchCrown)
                {
                    float cw = ew * 1.4f, ch = eh * 0.55f;
                    var pts = new PointF[]
                    {
                        new PointF(cx - cw * 0.5f, topY + 6),
                        new PointF(cx - cw * 0.55f, topY - ch * 0.7f),
                        new PointF(cx - cw * 0.22f, topY - ch * 0.15f),
                        new PointF(cx, topY - ch),
                        new PointF(cx + cw * 0.22f, topY - ch * 0.15f),
                        new PointF(cx + cw * 0.55f, topY - ch * 0.7f),
                        new PointF(cx + cw * 0.5f, topY + 6)
                    };
                    g.FillPolygon(glow, pts);
                    g.FillPolygon(fill, pts);
                }
                else if (kind == AccessoryVisualKind.CatEars)
                {
                    float s = ew * 0.48f;
                    g.FillPolygon(fill, new PointF[] { new PointF(cx - spread - s * 0.6f, topY + 10), new PointF(cx - spread, topY - s), new PointF(cx - spread + s * 0.6f, topY + 8) });
                    g.FillPolygon(fill, new PointF[] { new PointF(cx + spread - s * 0.6f, topY + 8), new PointF(cx + spread, topY - s), new PointF(cx + spread + s * 0.6f, topY + 10) });
                }
                else if (kind == AccessoryVisualKind.DragonHorns)
                {
                    g.FillPolygon(fill, new PointF[] { new PointF(cx - spread * 0.7f, topY + 6), new PointF(cx - spread * 1.25f, topY - eh * 0.75f), new PointF(cx - spread * 0.35f, topY + 2) });
                    g.FillPolygon(fill, new PointF[] { new PointF(cx + spread * 0.7f, topY + 6), new PointF(cx + spread * 1.25f, topY - eh * 0.75f), new PointF(cx + spread * 0.35f, topY + 2) });
                }
                else if (kind == AccessoryVisualKind.AngelHalo || kind == AccessoryVisualKind.VoidBlackHole)
                {
                    using (var haloPen = new Pen(Color.FromArgb(80, col), 5f))
                        g.DrawEllipse(haloPen, cx - ew * 0.9f, topY - 12f, ew * 1.8f, 12f);
                    g.DrawEllipse(pen, cx - ew * 0.85f, topY - 11f, ew * 1.7f, 10f);
                }
                else if (kind == AccessoryVisualKind.AngelWings)
                {
                    float wx = spread * 1.55f;
                    g.FillPolygon(glow, new PointF[] { new PointF(cx - wx * 0.85f, eyeY), new PointF(cx - wx * 1.35f, eyeY - eh * 0.7f), new PointF(cx - wx * 1.20f, eyeY + eh * 0.35f) });
                    g.FillPolygon(glow, new PointF[] { new PointF(cx + wx * 0.85f, eyeY), new PointF(cx + wx * 1.35f, eyeY - eh * 0.7f), new PointF(cx + wx * 1.20f, eyeY + eh * 0.35f) });
                }
                else if (kind == AccessoryVisualKind.WizardHat)
                {
                    g.FillEllipse(fill, cx - ew * 1.1f, topY, ew * 2.2f, 10f);
                    g.FillPolygon(fill, new PointF[] { new PointF(cx - ew * 0.65f, topY + 4), new PointF(cx + 6f, topY - eh * 0.85f), new PointF(cx + ew * 0.65f, topY + 4) });
                }
                else if (kind == AccessoryVisualKind.CyberHeadset)
                {
                    using (var arcPen = new Pen(col, 3.5f))
                        g.DrawArc(arcPen, cx - spread * 1.45f, topY - 4f, spread * 2.9f, eh * 1.6f, 185f, 170f);
                    g.FillEllipse(fill, cx - spread * 1.55f, eyeY - 10f, 12f, 22f);
                    g.FillEllipse(fill, cx + spread * 1.55f - 12f, eyeY - 10f, 12f, 22f);
                }
                else if (kind == AccessoryVisualKind.NeonGlasses)
                {
                    g.DrawRectangle(pen, cx - spread - ew * 0.58f, eyeY - eh * 0.42f, ew * 1.16f, eh * 0.84f);
                    g.DrawRectangle(pen, cx + spread - ew * 0.58f, eyeY - eh * 0.42f, ew * 1.16f, eh * 0.84f);
                    g.DrawLine(pen, cx - spread + ew * 0.58f, eyeY, cx + spread - ew * 0.58f, eyeY);
                }
                else if (kind == AccessoryVisualKind.SportCap)
                {
                    g.FillPie(fill, cx - ew * 0.9f, topY - 12f, ew * 1.8f, 22f, 180f, 180f);
                    g.FillRectangle(fill, cx, topY - 2f, ew * 1.1f, 5f);
                }
                else if (kind == AccessoryVisualKind.MedalBadge || kind == AccessoryVisualKind.ShieldBadge || kind == AccessoryVisualKind.RoyalBadge)
                {
                    float bx = cx - spread * 1.38f;
                    float by = topY + 6f;
                    float br = Math.Max(7f, ew * 0.34f);
                    g.FillEllipse(glow, bx - br - 3f, by - br - 3f, (br + 3f) * 2f, (br + 3f) * 2f);
                    if (kind == AccessoryVisualKind.ShieldBadge)
                    {
                        PointF[] shPts = new PointF[]
                        {
                            new PointF(bx - br, by - br * 0.7f),
                            new PointF(bx + br, by - br * 0.7f),
                            new PointF(bx + br * 0.8f, by + br * 0.3f),
                            new PointF(bx, by + br * 1.1f),
                            new PointF(bx - br * 0.8f, by + br * 0.3f)
                        };
                        g.FillPolygon(fill, shPts);
                        g.DrawPolygon(pen, shPts);
                    }
                    else
                    {
                        g.FillEllipse(fill, bx - br, by - br, br * 2f, br * 2f);
                        using (var inner = new SolidBrush(Color.White))
                            g.FillEllipse(inner, bx - br * 0.42f, by - br * 0.42f, br * 0.84f, br * 0.84f);
                    }
                }
                else
                {
                    using (var bandPen = new Pen(col, 4f))
                        g.DrawLine(bandPen, cx - spread * 1.2f, topY + 4f, cx + spread * 1.2f, topY + 4f);
                    g.DrawLine(pen, cx, topY + 4f, cx, topY - 12f);
                    g.FillEllipse(fill, cx - 4f, topY - 16f, 8f, 8f);
                }
            }
        }

        private static GraphicsPath CreateRoundedPath(float x, float y, float w, float h, float r)
        {
            float d = Math.Min(r * 2f, Math.Min(w, h));
            var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            using (var p = CreateRoundedPath(x, y, w, h, r)) g.FillPath(brush, p);
        }

        private void EnsureStaticBackground(int w, int h, float bezelPad, float cornerR, float screenR, float sx, float sy, float sw, float sh, OledMood effMood, Color rimColor)
        {
            int rimArgb = rimColor.ToArgb();
            bool tier30 = (_auraDay >= 30);
            if (_cachedStaticBg != null && _cachedBgW == w && _cachedBgH == h &&
                _cachedRimArgb == rimArgb && _cachedBgMood == effMood && _cachedAuraTier30 == tier30)
                return;

            if (_cachedStaticBg != null) { _cachedStaticBg.Dispose(); _cachedStaticBg = null; }
            _cachedBgW = w;
            _cachedBgH = h;
            _cachedRimArgb = rimArgb;
            _cachedBgMood = effMood;
            _cachedAuraTier30 = tier30;

            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.SmoothingMode = SmoothingMode.AntiAlias;
                bg.Clear(BackColor);

                using (var bezelPath = CreateRoundedPath(1f, 1f, w - 2f, h - 2f, cornerR))
                using (var bezelBrush = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(0, h),
                    Color.FromArgb(34, 41, 54), Color.FromArgb(16, 20, 28)))
                using (var auraRim = new Pen(Color.FromArgb(effMood == OledMood.Alert18Plus ? 110 : (_auraDay > 0 ? 85 : 48), rimColor), tier30 ? 6.5f : 5f))
                using (var rimPen = new Pen(Color.FromArgb(effMood == OledMood.Alert18Plus ? 210 : 145, rimColor), 2f))
                {
                    bg.FillPath(bezelBrush, bezelPath);
                    bg.DrawPath(auraRim, bezelPath);
                    bg.DrawPath(rimPen, bezelPath);
                }

                using (var screenPath = CreateRoundedPath(sx, sy, sw, sh, screenR))
                using (var oledBlack = new SolidBrush(Color.Black))
                using (var scanPen = new Pen(Color.FromArgb(10, 255, 255, 255), 1f))
                {
                    bg.FillPath(oledBlack, screenPath);
                    bg.SetClip(screenPath);
                    for (float yLine = sy; yLine < sy + sh; yLine += 4f)
                        bg.DrawLine(scanPen, sx, yLine, sx + sw, yLine);
                    bg.ResetClip();
                }
            }
            _cachedStaticBg = bmp;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); }
                if (_cachedStaticBg != null) { _cachedStaticBg.Dispose(); _cachedStaticBg = null; }
            }
            base.Dispose(disposing);
        }
    }
}
