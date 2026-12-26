using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    // Animated RPG Monster Boss panel with 7 DayOfWeek Boss archetypes (Mon..Sun) x 4 distinct HP stages (100% -> 0%)
    public class MonsterBattleControl : Control
    {
        private static readonly Font TitleFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        private static readonly Font SmallFont = new Font("Segoe UI", 8f, FontStyle.Bold);
        private static readonly Font PopFont = new Font("Segoe UI", 11f, FontStyle.Bold);

        private readonly Timer _animTimer;
        private int _tick = 0;
        private int _hp = 100;
        private string _bossName = "Thứ 2 • Slime Cám Dỗ";
        private DailyBossKind _bossKind = DailyBossKind.Slime;
        private int _hitShakeTicks = 0;
        private int _slashTicks = 0;
        private string _damagePopup = "";
        private int _popupTicks = 0;
        private string _langCode = "vi";

        public void SetLanguage(string lang)
        {
            _langCode = AppL10n.NormalizeCode(lang);
            Invalidate();
        }

        public int BossHp
        {
            get { return _hp; }
            set { _hp = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public string BossName
        {
            get { return _bossName; }
            set { _bossName = string.IsNullOrEmpty(value) ? "Quái Vật Cám Dỗ" : value; Invalidate(); }
        }

        public DailyBossKind BossKind
        {
            get { return _bossKind; }
            set { _bossKind = value; Invalidate(); }
        }

        public void SetDailyBoss(DailyBossSpec spec)
        {
            if (spec == null) return;
            _bossKind = spec.Kind;
            _bossName = spec.BossName;
            Invalidate();
        }

        public MonsterBattleControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                true);
            BackColor = Color.FromArgb(14, 18, 28);
            Cursor = Cursors.Hand;

            DailyBossSpec todaySpec = RpgCatalog.GetDailyBossSpec(DateTime.Now);
            _bossKind = todaySpec.Kind;
            _bossName = todaySpec.BossName;

            _animTimer = new Timer { Interval = 135 };
            _animTimer.Tick += delegate
            {
                if (!Visible) { _animTimer.Stop(); return; }
                _tick++;
                if (_hitShakeTicks > 0) _hitShakeTicks--;
                if (_slashTicks > 0) _slashTicks--;
                if (_popupTicks > 0) { _popupTicks--; if (_popupTicks == 0) _damagePopup = ""; }
                int desired = (_hitShakeTicks > 0 || _slashTicks > 0 || _popupTicks > 0)
                    ? 55
                    : (SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline ? 210 : 125);
                if (_animTimer.Interval != desired) _animTimer.Interval = desired;
                Invalidate();
            };
            _animTimer.Start();

            Click += delegate
            {
                SoundFx.PlayClick();
                string strikeHint, defeatedHint;
                switch (_langCode)
                {
                    case "en": strikeHint = "Complete quests to strike Boss!"; defeatedHint = "✨ BOSS DEFEATED!"; break;
                    case "zh": strikeHint = "完成每日任务即可攻击 Boss！"; defeatedHint = "✨ Boss 已被击败！"; break;
                    case "ja": strikeHint = "クエスト完了でボスを攻撃！"; defeatedHint = "✨ ボス撃破！"; break;
                    case "ko": strikeHint = "퀘스트 완료로 보스를 공격하세요!"; defeatedHint = "✨ 보스 처치 완료!"; break;
                    case "de": strikeHint = "Quests abschließen für Schaden!"; defeatedHint = "✨ BOSS BESIEGT!"; break;
                    case "fr": strikeHint = "Finis tes quêtes pour frapper !"; defeatedHint = "✨ BOSS VAINCU !"; break;
                    case "es": strikeHint = "¡Completa misiones para golpear!"; defeatedHint = "✨ ¡JEFE DERROTADO!"; break;
                    default: strikeHint = "Tích nhiệm vụ để đánh Boss!"; defeatedHint = "✨ BOSS ĐÃ BỊ HẠ GỤC!"; break;
                }
                ShowDamageEffect(_hp > 0 ? strikeHint : defeatedHint);
            };
        }

        public void TriggerBossHit(int dmg, int newHp)
        {
            _hp = Math.Max(0, Math.Min(100, newHp));
            _hitShakeTicks = 14;
            _slashTicks = 10;
            string koTxt;
            switch (_langCode)
            {
                case "en": koTxt = "💥 KO! BOSS DOWN!"; break;
                case "zh": koTxt = "💥 KO! 击败 Boss!"; break;
                case "ja": koTxt = "💥 KO! ボス撃破！"; break;
                case "ko": koTxt = "💥 KO! 보스 격파!"; break;
                case "de": koTxt = "💥 K.O.! BOSS BESIEGT!"; break;
                case "fr": koTxt = "💥 K.O. ! BOSS VAINCU !"; break;
                case "es": koTxt = "💥 ¡KO! ¡JEFE DERROTADO!"; break;
                default: koTxt = "💥 KO! BOSS GỤC!"; break;
            }
            _damagePopup = _hp == 0 ? koTxt : string.Format("-{0} HP!", dmg);
            _popupTicks = 36;
            Invalidate();
        }

        private void ShowDamageEffect(string txt)
        {
            _hitShakeTicks = 6;
            _damagePopup = txt;
            _popupTicks = 28;
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) { if (!_animTimer.Enabled) _animTimer.Start(); }
            else _animTimer.Stop();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float w = Width;
            float h = Height;
            if (w < 80 || h < 80) return;

            // Stage index: 0=Hung du (75-100), 1=Trong thuong (45-74), 2=Suy yeu (1-44), 3=Ha guc (0)
            int stage = _hp >= 75 ? 0 : (_hp >= 45 ? 1 : (_hp >= 1 ? 2 : 3));
            Color borderCol = stage == 0 ? Color.FromArgb(239, 68, 68)
                : (stage == 1 ? Color.FromArgb(245, 158, 11)
                : (stage == 2 ? Color.FromArgb(168, 85, 247) : Color.FromArgb(52, 211, 153)));

            using (var bg = new SolidBrush(Color.FromArgb(12, 16, 26)))
            using (var borderPen = new Pen(Color.FromArgb(_hitShakeTicks > 0 ? 245 : 130, _hitShakeTicks > 0 ? Color.White : borderCol), 2f))
            {
                g.FillRectangle(bg, 0, 0, w, h);
                g.DrawRectangle(borderPen, 1, 1, w - 3, h - 3);
            }

            string stageText;
            string hpFmt;
            switch (_langCode)
            {
                case "en": stageText = stage == 0 ? "FIERCE" : (stage == 1 ? "WOUNDED" : (stage == 2 ? "WEAKENED" : "DEFEATED ✨")); hpFmt = "BOSS HP: {0} / 100"; break;
                case "zh": stageText = stage == 0 ? "狂暴" : (stage == 1 ? "重伤" : (stage == 2 ? "虚弱" : "已击败 ✨")); hpFmt = "BOSS 血量 (HP): {0} / 100"; break;
                case "ja": stageText = stage == 0 ? "凶暴" : (stage == 1 ? "負傷" : (stage == 2 ? "弱体" : "撃破 ✨")); hpFmt = "BOSS HP: {0} / 100"; break;
                case "ko": stageText = stage == 0 ? "광폭" : (stage == 1 ? "부상" : (stage == 2 ? "약화" : "격파 ✨")); hpFmt = "BOSS HP: {0} / 100"; break;
                case "de": stageText = stage == 0 ? "WILD" : (stage == 1 ? "VERLETZT" : (stage == 2 ? "GESCHWÄCHT" : "BESIEGT ✨")); hpFmt = "BOSS LP: {0} / 100"; break;
                case "fr": stageText = stage == 0 ? "FÉROCE" : (stage == 1 ? "BLESSÉ" : (stage == 2 ? "AFFAIBLI" : "VAINCU ✨")); hpFmt = "PV BOSS : {0} / 100"; break;
                case "es": stageText = stage == 0 ? "FEROZ" : (stage == 1 ? "HERIDO" : (stage == 2 ? "DEBILITADO" : "DERROTADO ✨")); hpFmt = "PS JEFE: {0} / 100"; break;
                default: stageText = stage == 0 ? "HUNG DỮ" : (stage == 1 ? "TRỌNG THƯƠNG" : (stage == 2 ? "SUY YẾU" : "HẠ GỤC ✨")); hpFmt = "MÁU BOSS (HP): {0} / 100"; break;
            }
            using (var titleBr = new SolidBrush(borderCol))
            using (var whiteBr = new SolidBrush(Color.White))
            using (var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                SizeF sz = g.MeasureString(stageText, SmallFont);
                float stageW = Math.Min(w * 0.42f, sz.Width + 6f);
                g.DrawString("👾 " + _bossName, TitleFont, titleBr, new RectangleF(8, 6, Math.Max(40f, w - stageW - 14f), 20), sfLeft);
                g.DrawString(stageText, SmallFont, whiteBr, new RectangleF(w - stageW - 8f, 6, stageW, 20), sfRight);

                float barX = 10f, barY = 30f, barW = w - 20f, barH = 16f;
                using (var hpBg = new SolidBrush(Color.FromArgb(30, 38, 54)))
                using (var hpFill = new SolidBrush(borderCol))
                using (var hpPen = new Pen(Color.FromArgb(95, borderCol), 1f))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.FillRectangle(hpBg, barX, barY, barW, barH);
                    if (_hp > 0) g.FillRectangle(hpFill, barX, barY, barW * (_hp / 100f), barH);
                    g.DrawRectangle(hpPen, barX, barY, barW, barH);
                    g.DrawString(string.Format(hpFmt, _hp), SmallFont, whiteBr, new RectangleF(barX, barY, barW, barH), sf);
                }
            }

            float shakeX = (_hitShakeTicks > 0) ? (float)Math.Sin(_tick * 2.5) * 6f : (stage == 2 ? (float)Math.Sin(_tick * 1.5) * 2.2f : 0f);
            float shakeY = (_hitShakeTicks > 0) ? (float)Math.Cos(_tick * 2.9) * 3.5f : 0f;
            float cx = w / 2f + shakeX;
            float cy = 54f + (h - 68f) * 0.54f + shakeY;

            if (stage == 3) DrawBossDefeated(g, cx, cy);
            else DrawBossBodyByKind(g, _bossKind, stage, cx, cy);

            // Animated slash arc when Boss takes damage!
            if (_slashTicks > 0)
            {
                int a = Math.Min(255, _slashTicks * 26);
                using (var slashPen = new Pen(Color.FromArgb(a, 0, 240, 255), 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var slashCore = new Pen(Color.FromArgb(a, 255, 255, 255), 1.4f))
                {
                    float offset = (10 - _slashTicks) * 2.5f;
                    g.DrawLine(slashPen, cx - 32f + offset, cy - 28f, cx + 28f - offset * 0.4f, cy + 26f);
                    g.DrawLine(slashCore, cx - 30f + offset, cy - 26f, cx + 26f - offset * 0.4f, cy + 24f);
                }
            }

            if (!string.IsNullOrEmpty(_damagePopup) && _popupTicks > 0)
            {
                int a = Math.Min(255, _popupTicks * 10);
                float rise = (36 - _popupTicks) * 0.7f;
                using (var popBr = new SolidBrush(Color.FromArgb(a, _hp == 0 ? Color.FromArgb(250, 204, 21) : Color.FromArgb(255, 92, 120))))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(_damagePopup, PopFont, popBr, cx, cy - 46f - rise, sf);
            }
        }

        private void DrawBossBodyByKind(Graphics g, DailyBossKind kind, int stage, float cx, float cy)
        {
            float scale = stage == 0 ? 1.0f : (stage == 1 ? 0.90f : 0.76f);
            float bounce = stage == 0 ? (float)Math.Abs(Math.Sin(_tick * 0.17)) * -8f : (stage == 1 ? (float)Math.Sin(_tick * 0.22) * 3f : 4f);
            float by = cy + bounce;

            // Ground shadow
            using (var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                g.FillEllipse(shadow, cx - 34f * scale, cy + 27f, 68f * scale, 12f);

            switch (kind)
            {
                case DailyBossKind.Slime: DrawSlime(g, stage, cx, by, scale); break;
                case DailyBossKind.Skeleton: DrawSkeleton(g, stage, cx, by, scale); break;
                case DailyBossKind.Wizard: DrawWizard(g, stage, cx, by, scale); break;
                case DailyBossKind.Dragon: DrawDragon(g, stage, cx, by, scale); break;
                case DailyBossKind.Godzilla: DrawGodzilla(g, stage, cx, by, scale); break;
                case DailyBossKind.Goblin: DrawGoblin(g, stage, cx, by, scale); break;
                default: DrawKing(g, stage, cx, by, scale); break;
            }

            DrawStageStatusEffects(g, stage, cx, by, scale);
        }

        private void DrawSlime(Graphics g, int stage, float cx, float by, float scale)
        {
            float wobble = (float)Math.Sin(_tick * 0.28) * 3.5f * scale;
            float rw = (36f + wobble) * scale;
            float rh = (29f - wobble * 0.5f) * scale;
            Color cTop = stage == 0 ? Color.FromArgb(192, 132, 252) : (stage == 1 ? Color.FromArgb(167, 139, 250) : Color.FromArgb(100, 116, 139));
            Color cBot = stage == 0 ? Color.FromArgb(109, 40, 217) : Color.FromArgb(76, 29, 149);

            using (var aura = new SolidBrush(Color.FromArgb(46, cTop)))
            using (var body = new LinearGradientBrush(new PointF(cx, by - rh), new PointF(cx, by + rh), cTop, cBot))
            using (var core = new SolidBrush(Color.FromArgb(120, 52, 211, 153)))
            using (var sheen = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
            {
                g.FillEllipse(aura, cx - rw - 8, by - rh - 6, (rw + 8) * 2f, (rh + 6) * 2f);
                g.FillPie(body, cx - rw, by - rh * 1.1f, rw * 2f, rh * 2.15f, 180f, 180f);
                g.FillEllipse(body, cx - rw, by - 4f, rw * 2f, rh * 0.95f);
                g.FillEllipse(core, cx - 14f * scale, by - 12f * scale, 10f * scale, 10f * scale);
                g.FillEllipse(core, cx + 10f * scale, by + 2f * scale, 7f * scale, 7f * scale);
                g.FillEllipse(sheen, cx - rw * 0.55f, by - rh * 0.65f, 14f * scale, 7f * scale);
                DrawMonsterEyes(g, stage, cx, by - 4f * scale, 14f * scale, Color.FromArgb(250, 204, 21));
            }
        }

        private void DrawSkeleton(Graphics g, int stage, float cx, float by, float scale)
        {
            float sw = 26f * scale;
            Color boneCol = stage == 2 ? Color.FromArgb(148, 163, 184) : Color.FromArgb(226, 232, 240);
            using (var bone = new SolidBrush(boneCol))
            using (var rim = new Pen(Color.FromArgb(71, 85, 105), 2f))
            using (var dark = new SolidBrush(Color.FromArgb(15, 23, 42)))
            {
                // Crossed floating bones behind skull
                float rot = (float)Math.Sin(_tick * 0.14) * 3f;
                g.DrawLine(new Pen(boneCol, 4.5f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round }, cx - 34f * scale, by + 20f - rot, cx + 34f * scale, by - 22f + rot);
                g.DrawLine(new Pen(boneCol, 4.5f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round }, cx - 34f * scale, by - 22f + rot, cx + 34f * scale, by + 20f - rot);
                // Skull dome & jaw
                g.FillEllipse(bone, cx - sw, by - 30f * scale, sw * 2f, 44f * scale);
                g.FillRectangle(bone, cx - sw * 0.58f, by + 6f * scale, sw * 1.16f, 18f * scale);
                g.DrawEllipse(rim, cx - sw, by - 30f * scale, sw * 2f, 44f * scale);
                // Hollow eye sockets + glowing pupils
                g.FillEllipse(dark, cx - 16f * scale, by - 14f * scale, 12f * scale, 12f * scale);
                g.FillEllipse(dark, cx + 4f * scale, by - 14f * scale, 12f * scale, 12f * scale);
                DrawMonsterEyes(g, stage, cx, by - 8f * scale, 10f * scale, Color.FromArgb(244, 63, 94));
                // Teeth slits
                for (int t = -2; t <= 2; t++)
                    g.FillRectangle(dark, cx + t * 5.2f * scale - 1f, by + 13f * scale, 2f, 8f * scale);
            }
        }

        private void DrawWizard(Graphics g, int stage, float cx, float by, float scale)
        {
            float hover = (float)Math.Sin(_tick * 0.2) * 3f;
            using (var robe = new SolidBrush(Color.FromArgb(88, 28, 135)))
            using (var hat = new SolidBrush(Color.FromArgb(124, 58, 237)))
            using (var trim = new SolidBrush(Color.FromArgb(250, 204, 21)))
            using (var orb = new SolidBrush(Color.FromArgb(34, 211, 238)))
            {
                // Wizard robe cloak
                g.FillPolygon(robe, new PointF[]
                {
                    new PointF(cx - 26f * scale, by + 26f * scale),
                    new PointF(cx - 16f * scale, by - 10f * scale),
                    new PointF(cx + 16f * scale, by - 10f * scale),
                    new PointF(cx + 26f * scale, by + 26f * scale)
                });
                // Shadow face hood
                g.FillEllipse(new SolidBrush(Color.FromArgb(20, 24, 42)), cx - 16f * scale, by - 16f * scale, 32f * scale, 24f * scale);
                // Pointed Witch/Wizard Hat + golden band
                g.FillEllipse(hat, cx - 32f * scale, by - 19f * scale, 64f * scale, 11f * scale);
                g.FillPolygon(hat, new PointF[] { new PointF(cx - 17f * scale, by - 15f * scale), new PointF(cx + 4f * scale, by - 46f * scale), new PointF(cx + 17f * scale, by - 15f * scale) });
                g.FillRectangle(trim, cx - 15f * scale, by - 18f * scale, 30f * scale, 4f * scale);
                // Floating arcane crystal orb
                float ox = cx + 32f * scale;
                float oy = by - 2f + hover;
                g.FillEllipse(new SolidBrush(Color.FromArgb(70, 34, 211, 238)), ox - 11f, oy - 11f, 22f, 22f);
                g.FillEllipse(orb, ox - 6f * scale, oy - 6f * scale, 12f * scale, 12f * scale);
                DrawMonsterEyes(g, stage, cx, by - 4f * scale, 9f * scale, Color.FromArgb(34, 211, 238));
            }
        }

        private void DrawDragon(Graphics g, int stage, float cx, float by, float scale)
        {
            float flap = (float)Math.Sin(_tick * 0.25) * 6f * scale;
            using (var wing = new SolidBrush(Color.FromArgb(153, 27, 27)))
            using (var body = new LinearGradientBrush(new PointF(cx, by - 28f), new PointF(cx, by + 26f), Color.FromArgb(239, 68, 68), Color.FromArgb(153, 27, 27)))
            using (var horn = new SolidBrush(Color.FromArgb(251, 191, 36)))
            {
                // Bat/Dragon Wings
                g.FillPolygon(wing, new PointF[] { new PointF(cx - 14f * scale, by), new PointF(cx - 46f * scale, by - 22f * scale + flap), new PointF(cx - 38f * scale, by + 12f * scale) });
                g.FillPolygon(wing, new PointF[] { new PointF(cx + 14f * scale, by), new PointF(cx + 46f * scale, by - 22f * scale + flap), new PointF(cx + 38f * scale, by + 12f * scale) });
                // Swept Horns
                g.FillPolygon(horn, new PointF[] { new PointF(cx - 14f * scale, by - 16f * scale), new PointF(cx - 28f * scale, by - 40f * scale), new PointF(cx - 6f * scale, by - 22f * scale) });
                g.FillPolygon(horn, new PointF[] { new PointF(cx + 14f * scale, by - 16f * scale), new PointF(cx + 28f * scale, by - 40f * scale), new PointF(cx + 6f * scale, by - 22f * scale) });
                // Dragon Head & Snout
                g.FillEllipse(body, cx - 26f * scale, by - 24f * scale, 52f * scale, 44f * scale);
                g.FillPolygon(horn, new PointF[] { new PointF(cx - 12f * scale, by + 12f * scale), new PointF(cx - 8f * scale, by + 22f * scale), new PointF(cx - 4f * scale, by + 12f * scale) });
                g.FillPolygon(horn, new PointF[] { new PointF(cx + 4f * scale, by + 12f * scale), new PointF(cx + 8f * scale, by + 22f * scale), new PointF(cx + 12f * scale, by + 12f * scale) });
                DrawMonsterEyes(g, stage, cx, by - 6f * scale, 11f * scale, Color.FromArgb(254, 240, 138));
            }
        }

        private void DrawGodzilla(Graphics g, int stage, float cx, float by, float scale)
        {
            bool chargeAtomic = (_tick % 12) < 6 && stage < 2;
            Color spikeCol = chargeAtomic ? Color.FromArgb(0, 240, 255) : Color.FromArgb(56, 189, 248);
            using (var kaiju = new SolidBrush(Color.FromArgb(30, 58, 70)))
            using (var belly = new SolidBrush(Color.FromArgb(51, 85, 95)))
            using (var spike = new SolidBrush(spikeCol))
            {
                // Glowing dorsal spikes along top/back
                for (int i = -2; i <= 2; i++)
                {
                    float sx = cx + i * 10f * scale;
                    float sh = (18f - Math.Abs(i) * 3f) * scale;
                    g.FillPolygon(spike, new PointF[] { new PointF(sx - 5f, by - 16f * scale), new PointF(sx, by - 16f * scale - sh), new PointF(sx + 5f, by - 16f * scale) });
                }
                // Heavy Kaiju torso & tail
                g.FillPolygon(kaiju, new PointF[] { new PointF(cx + 18f * scale, by + 12f * scale), new PointF(cx + 46f * scale, by + 22f * scale), new PointF(cx + 24f * scale, by + 26f * scale) });
                g.FillEllipse(kaiju, cx - 28f * scale, by - 22f * scale, 56f * scale, 50f * scale);
                g.FillEllipse(belly, cx - 16f * scale, by - 2f * scale, 32f * scale, 26f * scale);
                DrawMonsterEyes(g, stage, cx - 2f * scale, by - 8f * scale, 10f * scale, spikeCol);
            }
        }

        private void DrawGoblin(Graphics g, int stage, float cx, float by, float scale)
        {
            using (var skin = new SolidBrush(Color.FromArgb(34, 197, 94)))
            using (var earIn = new SolidBrush(Color.FromArgb(22, 163, 74)))
            using (var gold = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                // Long pointed Goblin ears
                g.FillPolygon(skin, new PointF[] { new PointF(cx - 20f * scale, by - 10f * scale), new PointF(cx - 46f * scale, by - 24f * scale), new PointF(cx - 22f * scale, by + 4f * scale) });
                g.FillPolygon(skin, new PointF[] { new PointF(cx + 20f * scale, by - 10f * scale), new PointF(cx + 46f * scale, by - 24f * scale), new PointF(cx + 22f * scale, by + 4f * scale) });
                g.FillEllipse(gold, cx - 36f * scale, by - 6f * scale, 7f, 7f); // Gold earring!
                // Head
                g.FillEllipse(skin, cx - 25f * scale, by - 22f * scale, 50f * scale, 42f * scale);
                g.FillEllipse(earIn, cx - 5f * scale, by - 2f * scale, 10f * scale, 8f * scale);
                DrawMonsterEyes(g, stage, cx, by - 9f * scale, 12f * scale, Color.FromArgb(254, 240, 138));
                // Mischievous grin
                using (var tooth = new SolidBrush(Color.White))
                {
                    g.FillPolygon(tooth, new PointF[] { new PointF(cx - 10f * scale, by + 10f), new PointF(cx - 6f * scale, by + 4f), new PointF(cx - 2f * scale, by + 10f) });
                    g.FillPolygon(tooth, new PointF[] { new PointF(cx + 2f * scale, by + 10f), new PointF(cx + 6f * scale, by + 4f), new PointF(cx + 10f * scale, by + 10f) });
                }
            }
        }

        private void DrawKing(Graphics g, int stage, float cx, float by, float scale)
        {
            using (var cape = new SolidBrush(Color.FromArgb(157, 23, 77)))
            using (var body = new LinearGradientBrush(new PointF(cx, by - 26f), new PointF(cx, by + 26f), Color.FromArgb(88, 28, 135), Color.FromArgb(30, 27, 75)))
            using (var crown = new SolidBrush(Color.FromArgb(250, 204, 21)))
            using (var gem = new SolidBrush(Color.FromArgb(244, 63, 94)))
            {
                // Royal Cape
                g.FillPolygon(cape, new PointF[] { new PointF(cx - 38f * scale, by + 26f * scale), new PointF(cx - 24f * scale, by - 8f * scale), new PointF(cx + 24f * scale, by - 8f * scale), new PointF(cx + 38f * scale, by + 26f * scale) });
                // Armored Body
                g.FillEllipse(body, cx - 28f * scale, by - 20f * scale, 56f * scale, 46f * scale);
                // Jeweled Royal Crown
                float cw = 42f * scale;
                float cyCrown = by - 18f * scale;
                g.FillPolygon(crown, new PointF[]
                {
                    new PointF(cx - cw * 0.5f, cyCrown),
                    new PointF(cx - cw * 0.55f, cyCrown - 20f * scale),
                    new PointF(cx - cw * 0.22f, cyCrown - 9f * scale),
                    new PointF(cx, cyCrown - 26f * scale),
                    new PointF(cx + cw * 0.22f, cyCrown - 9f * scale),
                    new PointF(cx + cw * 0.55f, cyCrown - 20f * scale),
                    new PointF(cx + cw * 0.5f, cyCrown)
                });
                g.FillEllipse(gem, cx - 3.5f, cyCrown - 12f * scale, 7f, 7f);
                DrawMonsterEyes(g, stage, cx, by - 4f * scale, 12f * scale, Color.FromArgb(250, 204, 21));
            }
        }

        private void DrawMonsterEyes(Graphics g, int stage, float cx, float eyeY, float spread, Color fierceCol)
        {
            if (stage == 0)
            {
                using (var eye = new SolidBrush(fierceCol))
                {
                    g.FillPolygon(eye, new PointF[] { new PointF(cx - spread - 7f, eyeY - 4f), new PointF(cx - spread + 7f, eyeY + 1f), new PointF(cx - spread - 4f, eyeY + 5f) });
                    g.FillPolygon(eye, new PointF[] { new PointF(cx + spread + 7f, eyeY - 4f), new PointF(cx + spread - 7f, eyeY + 1f), new PointF(cx + spread + 4f, eyeY + 5f) });
                }
            }
            else if (stage == 1)
            {
                using (var wBr = new SolidBrush(Color.White))
                using (var pBr = new SolidBrush(Color.Black))
                using (var squint = new Pen(Color.White, 2f))
                {
                    g.DrawLine(squint, cx - spread - 6f, eyeY - 4f, cx - spread + 5f, eyeY);
                    g.DrawLine(squint, cx - spread - 6f, eyeY + 4f, cx - spread + 5f, eyeY);
                    g.FillEllipse(wBr, cx + spread - 5f, eyeY - 5f, 10f, 10f);
                    g.FillEllipse(pBr, cx + spread - 2f, eyeY - 2f, 4f, 4f);
                }
            }
            else
            {
                using (var pen = new Pen(Color.White, 2f))
                {
                    g.DrawLine(pen, cx - spread - 5f, eyeY - 4f, cx - spread + 5f, eyeY + 4f);
                    g.DrawLine(pen, cx - spread + 5f, eyeY - 4f, cx - spread - 5f, eyeY + 4f);
                    g.DrawLine(pen, cx + spread - 5f, eyeY - 4f, cx + spread + 5f, eyeY + 4f);
                    g.DrawLine(pen, cx + spread + 5f, eyeY - 4f, cx + spread - 5f, eyeY + 4f);
                }
            }
        }

        private void DrawStageStatusEffects(Graphics g, int stage, float cx, float by, float scale)
        {
            if (stage == 1)
            {
                using (var crackPen = new Pen(Color.FromArgb(220, 255, 255, 200), 2f))
                using (var starBr = new SolidBrush(Color.FromArgb(250, 204, 21)))
                {
                    g.DrawLine(crackPen, cx - 10f, by - 14f, cx - 2f, by - 2f);
                    g.DrawLine(crackPen, cx - 2f, by - 2f, cx - 9f, by + 6f);
                    for (int s = 0; s < 3; s++)
                    {
                        double a = _tick * 0.22 + s * 2.09;
                        float sx = cx + (float)Math.Cos(a) * 26f;
                        float sy = by - 34f * scale + (float)Math.Sin(a) * 6f;
                        g.FillEllipse(starBr, sx - 3f, sy - 3f, 6f, 6f);
                    }
                }
            }
            else if (stage == 2)
            {
                using (var sweat = new SolidBrush(Color.FromArgb(56, 189, 248)))
                {
                    float dropY = by - 18f - (_tick % 16) * 1.1f;
                    g.FillEllipse(sweat, cx + 22f, dropY, 5f, 8f);
                }
            }
        }

        private void DrawBossDefeated(Graphics g, float cx, float cy)
        {
            float ghostY = cy - (_tick % 28) * 0.7f;
            int alpha = Math.Max(40, 190 - (_tick % 28) * 5);

            using (var puff = new SolidBrush(Color.FromArgb(80, 52, 211, 153)))
            using (var ghost = new SolidBrush(Color.FromArgb(alpha, 148, 163, 184)))
            using (var star = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                g.FillEllipse(puff, cx - 34f, cy + 12f, 68f, 18f);
                g.FillEllipse(ghost, cx - 15f, ghostY - 12f, 30f, 24f);
                for (int i = 0; i < 6; i++)
                {
                    double a = _tick * 0.14 + i * 1.047;
                    float sx = cx + (float)Math.Cos(a) * 38f;
                    float sy = cy + (float)Math.Sin(a) * 20f;
                    g.FillEllipse(star, sx - 3.5f, sy - 3.5f, 7f, 7f);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
