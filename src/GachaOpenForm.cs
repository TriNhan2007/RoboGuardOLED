using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class GachaRollResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public RpgShopItem WonItem { get; set; }
        public bool WasDuplicate { get; set; }
        public int DuplicateGoldRefund { get; set; }
    }

    public class GachaOpenForm : Form
    {
        private class Spark
        {
            public float X, Y, Vx, Vy, Size, Alpha;
            public Color Col;
        }

        private readonly GachaRollResult _result;
        private readonly string _lang;
        private readonly Timer _animTimer;
        private readonly Random _rng = new Random();
        private readonly List<Spark> _sparks = new List<Spark>();
        private readonly Button _btnClaim;
        private int _frame = 0;
        private bool _revealed = false;
        private float _flashAlpha = 0f;
        private float _ringRadius = 0f;
        private float _ringAlpha = 0f;
        private Color _rarityColor;
        private string _rarityLabel;
        private string _itemName;

        private static readonly Color[] SpinPalette = new Color[]
        {
            Color.FromArgb(148, 163, 184),
            Color.FromArgb(52, 211, 153),
            Color.FromArgb(56, 189, 248),
            Color.FromArgb(167, 139, 250),
            Color.FromArgb(244, 114, 182),
            Color.FromArgb(250, 204, 21),
            Color.FromArgb(239, 68, 68)
        };

        public GachaOpenForm(GachaRollResult result, string lang)
        {
            _result = result;
            _lang = AppL10n.NormalizeCode(lang);
            _rarityColor = result != null && result.WonItem != null
                ? RpgCatalog.GetRarityColor(result.WonItem.Rarity)
                : Color.FromArgb(0, 240, 255);
            _rarityLabel = result != null && result.WonItem != null
                ? RpgCatalog.GetRarityLabel(result.WonItem.Rarity)
                : "UNKNOWN";
            _itemName = result != null && result.WonItem != null
                ? RpgCatalog.GetShopItemName(result.WonItem, _lang)
                : "Mystery Item";

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            TopMost = true;
            DoubleBuffered = true;
            Size = new Size(560, 440);
            BackColor = Color.FromArgb(5, 8, 15);
            ForeColor = Color.White;
            Text = "RoboGuard OLED - GACHA REVEAL";

            _btnClaim = new Button
            {
                Text = AppL10n.Pick(_lang, "✨ TUYỆT VỜI! NHẬN NGAY", "✨ AWESOME! CLAIM", "✨ 太棒了！收下", "✨ 最高！受け取る", "✨ 멋져요! 받기", "✨ KLASSE! ANNEHMEN", "✨ SUPER ! PRENDRE", "✨ ¡GENIAL! RECLAMAR"),
                Size = new Size(240, 40),
                Location = new Point((Width - 240) / 2, Height - 64),
                FlatStyle = FlatStyle.Flat,
                BackColor = _rarityColor,
                ForeColor = (_rarityColor.R * 0.299 + _rarityColor.G * 0.587 + _rarityColor.B * 0.114 > 170) ? Color.Black : Color.White,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false,
                UseMnemonic = false
            };
            _btnClaim.FlatAppearance.BorderSize = 1;
            _btnClaim.FlatAppearance.BorderColor = Color.White;
            _btnClaim.Click += delegate { SoundFx.PlayCoin(); DialogResult = DialogResult.OK; Close(); };
            Controls.Add(_btnClaim);

            Click += delegate { if (_revealed) { DialogResult = DialogResult.OK; Close(); } };

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += OnTick;
            _animTimer.Start();
            SoundFx.PlaySelect();
        }

        private void OnTick(object sender, EventArgs e)
        {
            _frame++;
            if (_frame == 92 && !_revealed)
            {
                _revealed = true;
                _flashAlpha = 255f;
                _ringRadius = 18f;
                _ringAlpha = 255f;
                SpawnExplosionSparks(58);
                _btnClaim.Visible = true;
                SoundFx.PlayWin();
            }
            if (_revealed)
            {
                if (_flashAlpha > 0f) _flashAlpha = Math.Max(0f, _flashAlpha - 12f);
                if (_ringAlpha > 0f)
                {
                    _ringRadius += 9.5f;
                    _ringAlpha = Math.Max(0f, _ringAlpha - 7f);
                }
            }
            else if (_frame % 3 == 0 && _sparks.Count < 40)
            {
                float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float dist = 95f + (float)_rng.NextDouble() * 45f;
                _sparks.Add(new Spark
                {
                    X = Width * 0.5f + (float)Math.Cos(angle) * dist,
                    Y = Height * 0.45f + (float)Math.Sin(angle) * dist,
                    Vx = -(float)Math.Cos(angle) * 2.8f,
                    Vy = -(float)Math.Sin(angle) * 2.8f,
                    Size = 2.5f + (float)_rng.NextDouble() * 3.5f,
                    Alpha = 220f,
                    Col = SpinPalette[_frame % SpinPalette.Length]
                });
            }

            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                Spark sp = _sparks[i];
                sp.X += sp.Vx;
                sp.Y += sp.Vy;
                if (_revealed) sp.Vy += 0.08f;
                sp.Alpha -= _revealed ? 3.8f : 7.5f;
                if (sp.Alpha <= 0f) _sparks.RemoveAt(i);
            }
            Invalidate();
        }

        private void SpawnExplosionSparks(int count)
        {
            float cx = Width * 0.5f;
            float cy = Height * 0.44f;
            for (int i = 0; i < count; i++)
            {
                double ang = (Math.PI * 2.0 * i / count) + _rng.NextDouble() * 0.16;
                float spd = 2.5f + (float)_rng.NextDouble() * 7.8f;
                _sparks.Add(new Spark
                {
                    X = cx,
                    Y = cy,
                    Vx = (float)Math.Cos(ang) * spd,
                    Vy = (float)Math.Sin(ang) * spd,
                    Size = 3f + (float)_rng.NextDouble() * 5.5f,
                    Alpha = 255f,
                    Col = (i % 3 == 0) ? Color.White : (i % 2 == 0 ? _rarityColor : Color.FromArgb(250, 204, 21))
                });
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width * 0.5f;
            float cy = Height * 0.44f;

            Color activeColor = _revealed ? _rarityColor : SpinPalette[(_frame / 5) % SpinPalette.Length];

            using (var border = new Pen(activeColor, 3f))
                g.DrawRectangle(border, 1, 1, Width - 3, Height - 3);

            // Rotating radial god-rays
            int rayCount = 12;
            float baseAngle = _frame * (_revealed ? 0.018f : 0.06f);
            for (int i = 0; i < rayCount; i++)
            {
                double a = baseAngle + (Math.PI * 2.0 * i / rayCount);
                float len = _revealed ? 260f : 150f + (float)Math.Sin(_frame * 0.25 + i) * 30f;
                using (var rayPen = new Pen(Color.FromArgb(_revealed ? 55 : 42, activeColor), _revealed ? 12f : 6f))
                {
                    g.DrawLine(rayPen, cx, cy, cx + (float)Math.Cos(a) * len, cy + (float)Math.Sin(a) * len);
                }
            }

            if (!_revealed)
            {
                float progress = Math.Min(1f, _frame / 92f);
                float shake = progress * progress * 11f;
                float ox = (float)(Math.Sin(_frame * 1.9) * shake);
                float oy = (float)(Math.Cos(_frame * 2.3) * shake * 0.7f) - (float)Math.Sin(_frame * 0.14) * 6f;

                using (var halo = new SolidBrush(Color.FromArgb(45 + (int)(progress * 80), activeColor)))
                    g.FillEllipse(halo, cx - 78 + ox, cy - 78 + oy, 156, 156);

                // Mystery gift box
                RectangleF box = new RectangleF(cx - 48 + ox, cy - 38 + oy, 96, 82);
                using (var boxBr = new LinearGradientBrush(box, Color.FromArgb(24, 34, 54), Color.FromArgb(12, 18, 30), 90f))
                using (var ribBr = new SolidBrush(activeColor))
                using (var boxPen = new Pen(activeColor, 3f))
                {
                    g.FillRectangle(boxBr, box);
                    g.FillRectangle(ribBr, cx - 9 + ox, box.Y, 18, box.Height);
                    g.FillRectangle(ribBr, box.X, cy - 4 + oy, box.Width, 16);
                    g.DrawRectangle(boxPen, box.X, box.Y, box.Width, box.Height);
                    // Lid
                    float lidLift = progress * progress * 16f;
                    RectangleF lid = new RectangleF(cx - 56 + ox, cy - 58 + oy - lidLift, 112, 24);
                    g.FillRectangle(boxBr, lid);
                    g.FillRectangle(ribBr, cx - 10 + ox, lid.Y, 20, lid.Height);
                    g.DrawRectangle(boxPen, lid.X, lid.Y, lid.Width, lid.Height);
                }

                using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
                using (var br = new SolidBrush(Color.White))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                    g.DrawString(AppL10n.Pick(_lang, "🎲 ĐANG MỞ HỘP GACHA BÍ ẨN...", "🎲 OPENING MYSTERY GACHA...", "🎲 正在开启神秘盲盒...", "🎲 ガチャ開封中...", "🎲 가챠 상자 여는 중...", "🎲 GACHA WIRD GEÖFFNET...", "🎲 OUVERTURE DU COFFRE...", "🎲 ABRIENDO CAJA GACHA..."), f, br, cx, Height - 76, sf);
            }
            else
            {
                if (_ringAlpha > 0f)
                {
                    using (var rp = new Pen(Color.FromArgb((int)_ringAlpha, _rarityColor), 5f))
                        g.DrawEllipse(rp, cx - _ringRadius, cy - _ringRadius, _ringRadius * 2f, _ringRadius * 2f);
                }

                // Glowing medallion around reward
                using (var halo = new SolidBrush(Color.FromArgb(65, _rarityColor)))
                    g.FillEllipse(halo, cx - 92, cy - 92, 184, 184);
                using (var core = new Pen(_rarityColor, 3.5f))
                    g.DrawEllipse(core, cx - 64, cy - 64, 128, 128);

                using (var iconF = new Font("Segoe UI Emoji", 42f, FontStyle.Regular))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (var wb = new SolidBrush(Color.White))
                    g.DrawString(_result != null && _result.WonItem != null && _result.WonItem.IsBadgeAccessory ? "🎖️" : "👑", iconF, wb, new RectangleF(cx - 60, cy - 60, 120, 120), sf);

                using (var rarF = new Font("Segoe UI", 11.5f, FontStyle.Bold))
                using (var nameF = new Font("Segoe UI", 17f, FontStyle.Bold))
                using (var subF = new Font("Segoe UI", 9.6f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center })
                using (var rb = new SolidBrush(_rarityColor))
                using (var wb = new SolidBrush(Color.White))
                using (var gb = new SolidBrush(Color.FromArgb(250, 204, 21)))
                {
                    g.DrawString("★ " + _rarityLabel + " ★", rarF, rb, cx, 26, sf);
                    g.DrawString(_itemName, nameF, wb, new RectangleF(24, cy + 78, Width - 48, 38), sf);
                    string note = _result != null && _result.WasDuplicate
                        ? string.Format(AppL10n.Pick(_lang,
                            "Trùng vật phẩm — Hoàn lại +{0} Gold may mắn! (Cửa hàng khóa tới ngày mai)",
                            "Duplicate item — +{0} Gold refunded! (Shop locked until tomorrow)",
                            "重复物品 — 返还 +{0} 金币！（商店锁定至明天）",
                            "重複アイテム — +{0} G 返還！（ショップは明日までロック）",
                            "중복 아이템 — +{0} 골드 환급! (상점은 내일까지 잠금)",
                            "Duplikat — +{0} Gold zurück! (Shop bis morgen gesperrt)",
                            "Doublon — +{0} Or remboursé ! (Boutique fermée jusqu'à demain)",
                            "Duplicado — ¡+{0} Oro devuelto! (Tienda cerrada hasta mañana)"), _result.DuplicateGoldRefund)
                        : AppL10n.Pick(_lang,
                            "✓ Đã mở khóa & tự động đeo lên Robot OLED! (Cửa hàng khóa tới ngày mai)",
                            "✓ Unlocked & equipped on Robot OLED! (Shop locked until tomorrow)",
                            "✓ 已解锁并自动佩戴在 Robot OLED！（商店锁定至明天）",
                            "✓ 獲得＆OLEDに自動装備しました！（明日までショップロック）",
                            "✓ 획득 및 OLED 자동 장착! (상점은 내일까지 잠금)",
                            "✓ Freigeschaltet & ausgerüstet! (Shop bis morgen gesperrt)",
                            "✓ Débloqué et équipé sur OLED ! (Boutique fermée jusqu'à demain)",
                            "✓ ¡Desbloqueado y equipado! (Tienda cerrada hasta mañana)");
                    g.DrawString(note, subF, gb, new RectangleF(18, cy + 120, Width - 36, 36), sf);
                }
            }

            // Draw particles
            for (int i = 0; i < _sparks.Count; i++)
            {
                Spark sp = _sparks[i];
                using (var sb = new SolidBrush(Color.FromArgb(Math.Max(0, Math.Min(255, (int)sp.Alpha)), sp.Col)))
                    g.FillEllipse(sb, sp.X - sp.Size * 0.5f, sp.Y - sp.Size * 0.5f, sp.Size, sp.Size);
            }

            if (_flashAlpha > 0f)
            {
                using (var fb = new SolidBrush(Color.FromArgb(Math.Min(255, (int)_flashAlpha), Color.White)))
                    g.FillRectangle(fb, 0, 0, Width, Height);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _animTimer.Stop();
            _animTimer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
