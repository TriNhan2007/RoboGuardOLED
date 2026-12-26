using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace RoboGuardOLED
{
    /// <summary>
    /// Renders an offline OLED-styled PNG achievement card (Robot face + Aura + Streak + Currency tier).
    /// </summary>
    public static class AchievementCardExporter
    {
        public static Bitmap RenderCard(RecoveryData recovery, RobotCharacter character, string lang = "vi")
        {
            int w = 820, h = 440;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            AuraVisualSpec aura = RpgCatalog.GetAuraForDay(recovery != null ? recovery.AuraDay : 0, lang);
            int streak = recovery != null ? recovery.GetCurrentCleanDays() : 0;
            int level = recovery != null ? recovery.GetLevel() : 0;
            long coins = recovery != null ? recovery.Coins : 0;
            string money = CurrencyFormatter.Format(coins);
            string rank = recovery != null ? recovery.GetRankTitle(lang) : "Khởi đầu";

            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bg = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                    Color.FromArgb(4, 7, 15), Color.FromArgb(14, 22, 42), 35f))
                {
                    g.FillRectangle(bg, 0, 0, w, h);
                }

                // Glowing Aura backdrop rings
                PointF faceCenter = new PointF(215, 220);
                for (int r = 0; r < 3; r++)
                {
                    float rad = 112f + r * 26f;
                    using (var pen = new Pen(Color.FromArgb(145 - r * 38, r % 2 == 0 ? aura.Primary : aura.Secondary), 3.5f - r * 0.8f))
                        g.DrawEllipse(pen, faceCenter.X - rad, faceCenter.Y - rad, rad * 2f, rad * 2f);
                }

                // OLED Robot Face
                Rectangle oledRect = new Rectangle(115, 148, 200, 136);
                using (var br = new SolidBrush(Color.Black)) g.FillRectangle(br, oledRect);
                using (var pen = new Pen(aura.Primary, 4f)) g.DrawRectangle(pen, oledRect);
                using (var eyeBr = new SolidBrush(aura.Primary))
                {
                    g.FillEllipse(eyeBr, oledRect.X + 44, oledRect.Y + 34, 34, 48);
                    g.FillEllipse(eyeBr, oledRect.Right - 78, oledRect.Y + 34, 34, 48);
                }
                using (var mPen = new Pen(aura.Secondary, 4f))
                    g.DrawArc(mPen, oledRect.X + 72, oledRect.Y + 74, 56, 34, 0, 180);

                // Outer Card Border
                using (var border = new Pen(Color.FromArgb(180, aura.Primary), 3f))
                    g.DrawRectangle(border, 12, 12, w - 25, h - 25);

                // Right-side Stats
                int tx = 380;
                using (var fTitle = new Font("Segoe UI", 22f, FontStyle.Bold))
                using (var fSub = new Font("Segoe UI", 12.5f, FontStyle.Bold))
                using (var fVal = new Font("Segoe UI", 14.5f, FontStyle.Bold))
                using (var fFoot = new Font("Segoe UI", 9.5f))
                {
                    g.DrawString("THẺ THÀNH TÍCH KỶ LUẬT", fTitle, new SolidBrush(aura.Primary), tx, 54);
                    g.DrawString("RoboGuard OLED v" + RpgCatalog.LatestVersion + " • " + character.ToString().ToUpperInvariant(), fSub, Brushes.Silver, tx, 98);

                    g.DrawString("🔥 Chuỗi ngày sạch: " + streak + " ngày", fVal, Brushes.White, tx, 154);
                    g.DrawString("⭐ Cấp độ: Cấp " + level + " (" + rank + ")", fVal, Brushes.White, tx, 198);
                    g.DrawString("🌟 Hào quang: Ngày " + (recovery != null ? recovery.AuraDay : 0) + "/365 (" + aura.TierName + ")", fSub, new SolidBrush(aura.Secondary), tx, 244);
                    g.DrawString("💰 Tài sản: " + money, fVal, Brushes.Gold, tx, 286);
                    g.DrawString("❄ Đóng băng chuỗi: " + (recovery != null ? recovery.GraceFreezeTokens : 0) + " vé", fSub, Brushes.SkyBlue, tx, 332);

                    g.DrawString("Xuất offline ngày " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"), fFoot, Brushes.Gray, tx, 384);
                }
            }
            return bmp;
        }

        public static bool ExportPng(RecoveryData recovery, RobotCharacter character, string outputPath, string lang = "vi")
        {
            try
            {
                using (Bitmap bmp = RenderCard(recovery, character, lang))
                {
                    bmp.Save(outputPath, ImageFormat.Png);
                }
                return true;
            }
            catch { return false; }
        }
    }
}
