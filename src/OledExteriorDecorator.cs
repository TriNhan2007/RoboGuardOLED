using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RoboGuardOLED
{
    // Draws progressive 365-day glowing Auras and crisp Shop Accessories OUTSIDE around the OLED body
    // Optimized for ~24-30 FPS silky motion with ThreadStatic Pen/Brush caches & precomputed sin/cos LUT.
    public static class OledExteriorDecorator
    {
        private const int LutSize = 256;
        private static readonly float[] CosLut = new float[LutSize];
        private static readonly float[] SinLut = new float[LutSize];

        [ThreadStatic]
        private static Dictionary<long, Pen> _penCache;
        [ThreadStatic]
        private static Dictionary<int, SolidBrush> _brushCache;

        static OledExteriorDecorator()
        {
            for (int i = 0; i < LutSize; i++)
            {
                double rad = i * (Math.PI * 2.0 / LutSize);
                CosLut[i] = (float)Math.Cos(rad);
                SinLut[i] = (float)Math.Sin(rad);
            }
        }

        private static float FastCos(double radians)
        {
            int idx = (int)Math.Floor(radians * (LutSize / (Math.PI * 2.0))) & (LutSize - 1);
            return CosLut[idx];
        }

        private static float FastSin(double radians)
        {
            int idx = (int)Math.Floor(radians * (LutSize / (Math.PI * 2.0))) & (LutSize - 1);
            return SinLut[idx];
        }

        private static Pen GetCachedPen(Color c, float width)
        {
            if (_penCache == null) _penCache = new Dictionary<long, Pen>(48);
            long wKey = (long)Math.Round(width * 10f);
            long key = (((long)(uint)c.ToArgb()) << 12) | (wKey & 0xFFF);
            Pen p;
            if (!_penCache.TryGetValue(key, out p))
            {
                if (_penCache.Count > 96)
                {
                    foreach (var kv in _penCache) { try { kv.Value.Dispose(); } catch { } }
                    _penCache.Clear();
                }
                p = new Pen(c, width);
                _penCache[key] = p;
            }
            return p;
        }

        private static SolidBrush GetCachedBrush(Color c)
        {
            if (_brushCache == null) _brushCache = new Dictionary<int, SolidBrush>(48);
            int key = c.ToArgb();
            SolidBrush br;
            if (!_brushCache.TryGetValue(key, out br))
            {
                if (_brushCache.Count > 96)
                {
                    foreach (var kv in _brushCache) { try { kv.Value.Dispose(); } catch { } }
                    _brushCache.Clear();
                }
                br = new SolidBrush(c);
                _brushCache[key] = br;
            }
            return br;
        }

        public static void PaintExterior(
            Graphics g,
            Rectangle boxRect,
            int tick,
            int auraDay,
            string equippedAccessoryId,
            bool transparentCanvas)
        {
            PaintExterior(g, boxRect, tick * 0.045f, auraDay, equippedAccessoryId, transparentCanvas);
        }

        public static void PaintExterior(
            Graphics g,
            Rectangle boxRect,
            float phaseSec,
            int auraDay,
            string equippedAccessoryId,
            bool transparentCanvas)
        {
            if (boxRect.Width < 40 || boxRect.Height < 30) return;

            g.SmoothingMode = transparentCanvas ? SmoothingMode.None : SmoothingMode.AntiAlias;

            AuraVisualSpec aura = RpgCatalog.GetAuraForDay(auraDay);
            float cx = boxRect.Left + boxRect.Width / 2f;
            float cy = boxRect.Top + boxRect.Height / 2f;

            // 1. Progressive 365-Day Exterior Radiating Aura (continuous phaseSec = 0 jitter!)
            if (aura.Day > 0)
            {
                int rings = Math.Max(1, Math.Min(3, aura.RingCount));
                for (int rIdx = 0; rIdx < rings; rIdx++)
                {
                    float expand = 7f + rIdx * 7.5f;
                    float rx = boxRect.Left - expand;
                    float ry = boxRect.Top - expand;
                    float rw = boxRect.Width + expand * 2f;
                    float rh = boxRect.Height + expand * 2f;
                    Color ringCol = (rIdx % 2 == 0) ? aura.Primary : aura.Secondary;
                    if (!transparentCanvas) ringCol = Color.FromArgb(Math.Max(75, 195 - rIdx * 36), ringCol);

                    Pen pen = GetCachedPen(ringCol, rIdx == 0 ? 2.2f : 1.6f);
                    float spin = (phaseSec * (rIdx % 2 == 0 ? 38f : -28f) + rIdx * 38f) % 360f;
                    g.DrawArc(pen, rx, ry, rw, rh, spin, 138f);
                    g.DrawArc(pen, rx, ry, rw, rh, spin + 180f, 138f);
                }

                // Radiant aura rays pulsing smoothly around OLED perimeter
                int rayCount = Math.Min(8, aura.HasCrownOrbs ? 8 : (aura.HasSparkRays ? 6 : Math.Min(5, 2 + aura.Day / 4)));
                float baseRx = boxRect.Width * 0.55f;
                float baseRy = boxRect.Height * 0.55f;
                for (int i = 0; i < rayCount; i++)
                {
                    double ang = phaseSec * 0.52 + i * (Math.PI * 2.0 / rayCount);
                    float ca = FastCos(ang);
                    float sa = FastSin(ang);
                    float pulse = 4.5f + Math.Abs(FastSin(phaseSec * 1.65 + i)) * 7f;
                    float x1 = cx + ca * baseRx;
                    float y1 = cy + sa * baseRy;
                    float x2 = cx + ca * (baseRx + pulse);
                    float y2 = cy + sa * (baseRy + pulse);
                    Color rayCol = (i % 2 == 0) ? aura.Primary : aura.Secondary;
                    g.DrawLine(GetCachedPen(rayCol, 2.0f), x1, y1, x2, y2);
                }

                // Orbiting energy spheres outside the OLED body
                int orbs = Math.Max(2, Math.Min(8, aura.ParticleCount));
                float orbRx = boxRect.Width * 0.60f + 9f;
                float orbRy = boxRect.Height * 0.60f + 9f;
                for (int i = 0; i < orbs; i++)
                {
                    double ang = phaseSec * 0.78 + i * (Math.PI * 2.0 / orbs);
                    float ox = cx + FastCos(ang) * orbRx;
                    float oy = cy + FastSin(ang) * orbRy;
                    Color oc = (i % 2 == 0) ? aura.Primary : aura.Secondary;
                    float rOrb = (i % 3 == 0) ? 3.8f : 2.6f;
                    g.FillEllipse(GetCachedBrush(oc), ox - rOrb, oy - rOrb, rOrb * 2f, rOrb * 2f);
                }
            }

            // 2. Crisp Exterior Physical RPG Accessory perched AROUND / ATOP the OLED frame
            RpgShopItem item = RpgCatalog.FindItemById(equippedAccessoryId);
            AccessoryVisualKind kind = item != null ? item.VisualKind : AccessoryVisualKind.None;
            Color col = item != null ? item.PrimaryColor : aura.Primary;

            if (kind == AccessoryVisualKind.None && auraDay > 0)
            {
                if (auraDay >= 180) kind = AccessoryVisualKind.RoyalCrown;
                else if (auraDay >= 60) kind = AccessoryVisualKind.AngelHalo;
                else if (auraDay >= 14) kind = AccessoryVisualKind.StarAntenna;
                else kind = AccessoryVisualKind.FocusBand;
            }
            if (kind == AccessoryVisualKind.None) return;

            if (item != null && item.Rarity == ItemRarity.NullRarity && (((int)(phaseSec * 6f)) % 4 == 0))
                col = Color.FromArgb(34, 211, 238);
            else if (item != null && item.Rarity == ItemRarity.Rainbow)
                col = RpgCatalog.FromHsv((phaseSec * 110f) % 360f, 0.88, 1.0);
            else if (item != null && item.Rarity == ItemRarity.Enchanted && (((int)(phaseSec * 4f)) % 2 == 1))
                col = Color.FromArgb(103, 232, 249);

            float bob = FastSin(phaseSec * 2.0) * 2.2f;
            float topY = boxRect.Top + 2f + bob;
            float bw = boxRect.Width;
            float bh = boxRect.Height;
            Color darkTrim = Color.FromArgb(18, 24, 38);

            SolidBrush fill = GetCachedBrush(col);
            SolidBrush accentFill = GetCachedBrush(ControlPaintLight(col));
            SolidBrush darkFill = GetCachedBrush(darkTrim);
            Pen penTrim = GetCachedPen(darkTrim, 1.5f);
            {
                if (kind == AccessoryVisualKind.RoyalCrown || kind == AccessoryVisualKind.PhoenixCrown || kind == AccessoryVisualKind.NullGlitchCrown)
                {
                    float cw = Math.Min(92f, bw * 0.56f);
                    float ch = Math.Min(36f, bh * 0.34f);
                    var pts = new PointF[]
                    {
                        new PointF(cx - cw * 0.46f, topY + 2),
                        new PointF(cx - cw * 0.54f, topY - ch * 0.72f),
                        new PointF(cx - cw * 0.22f, topY - ch * 0.28f),
                        new PointF(cx, topY - ch),
                        new PointF(cx + cw * 0.22f, topY - ch * 0.28f),
                        new PointF(cx + cw * 0.54f, topY - ch * 0.72f),
                        new PointF(cx + cw * 0.46f, topY + 2)
                    };
                    g.FillPolygon(fill, pts);
                    g.DrawPolygon(penTrim, pts);
                    g.FillEllipse(accentFill, cx - 4f, topY - ch - 3f, 8f, 8f);
                    g.FillEllipse(accentFill, cx - cw * 0.54f - 3f, topY - ch * 0.72f - 3f, 6f, 6f);
                    g.FillEllipse(accentFill, cx + cw * 0.54f - 3f, topY - ch * 0.72f - 3f, 6f, 6f);
                    if (kind == AccessoryVisualKind.NullGlitchCrown)
                    {
                        g.DrawRectangle(GetCachedPen(Color.FromArgb(34, 211, 238), 2f), cx - cw * 0.55f, topY - ch, cw * 1.1f, ch * 0.9f);
                    }
                }
                else if (kind == AccessoryVisualKind.CatEars)
                {
                    float ew = Math.Min(36f, bw * 0.24f);
                    float eh = Math.Min(32f, bh * 0.30f);
                    float lx = boxRect.Left + bw * 0.22f;
                    float rx = boxRect.Right - bw * 0.22f;
                    PointF[] earL = new PointF[] { new PointF(lx - ew * 0.55f, topY + 4), new PointF(lx - ew * 0.1f, topY - eh), new PointF(lx + ew * 0.55f, topY + 2) };
                    PointF[] earR = new PointF[] { new PointF(rx - ew * 0.55f, topY + 2), new PointF(rx + ew * 0.1f, topY - eh), new PointF(rx + ew * 0.55f, topY + 4) };
                    g.FillPolygon(fill, earL);
                    g.FillPolygon(fill, earR);
                    PointF[] inL = new PointF[] { new PointF(lx - ew * 0.28f, topY + 1), new PointF(lx - ew * 0.08f, topY - eh * 0.6f), new PointF(lx + ew * 0.28f, topY + 1) };
                    PointF[] inR = new PointF[] { new PointF(rx - ew * 0.28f, topY + 1), new PointF(rx + ew * 0.08f, topY - eh * 0.6f), new PointF(rx + ew * 0.28f, topY + 1) };
                    g.FillPolygon(accentFill, inL);
                    g.FillPolygon(accentFill, inR);
                }
                else if (kind == AccessoryVisualKind.DragonHorns)
                {
                    float lx = boxRect.Left + bw * 0.24f;
                    float rx = boxRect.Right - bw * 0.24f;
                    float hH = Math.Min(36f, bh * 0.34f);
                    PointF[] hornL = new PointF[] { new PointF(lx - 8, topY + 3), new PointF(lx - 26, topY - hH), new PointF(lx + 10, topY + 1) };
                    PointF[] hornR = new PointF[] { new PointF(rx - 10, topY + 1), new PointF(rx + 26, topY - hH), new PointF(rx + 8, topY + 3) };
                    g.FillPolygon(fill, hornL);
                    g.FillPolygon(fill, hornR);
                    g.FillEllipse(accentFill, lx - 28, topY - hH - 2, 6, 6);
                    g.FillEllipse(accentFill, rx + 22, topY - hH - 2, 6, 6);
                }
                else if (kind == AccessoryVisualKind.AngelHalo || kind == AccessoryVisualKind.VoidBlackHole)
                {
                    float hw = Math.Min(86f, bw * 0.52f);
                    float hy = topY - 20f;
                    if (kind == AccessoryVisualKind.VoidBlackHole)
                    {
                        g.FillEllipse(darkFill, cx - hw * 0.45f, hy - 4f, hw * 0.9f, 16f);
                        g.DrawEllipse(GetCachedPen(Color.FromArgb(232, 121, 249), 3f), cx - hw * 0.52f, hy - 6f, hw * 1.04f, 18f);
                    }
                    else
                    {
                        g.DrawEllipse(GetCachedPen(col, 4.5f), cx - hw / 2f, hy, hw, 13f);
                        g.DrawEllipse(GetCachedPen(Color.White, 1.5f), cx - hw / 2f + 3f, hy + 2f, hw - 6f, 9f);
                    }
                }
                else if (kind == AccessoryVisualKind.AngelWings)
                {
                    float flap = FastSin(phaseSec * 2.3) * 4.5f;
                    float midY = cy + bob * 0.5f;
                    float span = Math.Min(36f, bw * 0.25f);
                    PointF[] wL = new PointF[]
                    {
                        new PointF(boxRect.Left + 2, midY - 6),
                        new PointF(boxRect.Left - span, midY - 26 + flap),
                        new PointF(boxRect.Left - span * 0.85f, midY + 4 + flap * 0.5f),
                        new PointF(boxRect.Left - span * 0.55f, midY + 20),
                        new PointF(boxRect.Left + 2, midY + 12)
                    };
                    PointF[] wR = new PointF[]
                    {
                        new PointF(boxRect.Right - 2, midY - 6),
                        new PointF(boxRect.Right + span, midY - 26 + flap),
                        new PointF(boxRect.Right + span * 0.85f, midY + 4 + flap * 0.5f),
                        new PointF(boxRect.Right + span * 0.55f, midY + 20),
                        new PointF(boxRect.Right - 2, midY + 12)
                    };
                    g.FillPolygon(fill, wL);
                    g.FillPolygon(fill, wR);
                }
                else if (kind == AccessoryVisualKind.WizardHat)
                {
                    float brimW = Math.Min(104f, bw * 0.64f);
                    float hatH = Math.Min(38f, bh * 0.36f);
                    g.FillEllipse(fill, cx - brimW / 2f, topY - 6f, brimW, 13f);
                    PointF[] cone = new PointF[] { new PointF(cx - brimW * 0.32f, topY), new PointF(cx + 8f, topY - hatH), new PointF(cx + brimW * 0.32f, topY) };
                    g.FillPolygon(fill, cone);
                    g.FillEllipse(accentFill, cx + 4f, topY - hatH - 3f, 8f, 8f);
                }
                else if (kind == AccessoryVisualKind.CyberHeadset)
                {
                    g.DrawArc(GetCachedPen(col, 4.5f), boxRect.Left - 8f, topY - 12f, bw + 16f, bh * 0.72f, 185f, 170f);
                    g.FillRectangle(fill, boxRect.Left - 12f, cy - 16f, 13f, 32f);
                    g.FillRectangle(fill, boxRect.Right - 1f, cy - 16f, 13f, 32f);
                    g.FillRectangle(accentFill, boxRect.Left - 10f, cy - 8f, 5f, 16f);
                    g.FillRectangle(accentFill, boxRect.Right + 5f, cy - 8f, 5f, 16f);
                }
                else if (kind == AccessoryVisualKind.SportCap)
                {
                    float cw = Math.Min(86f, bw * 0.54f);
                    g.FillPie(fill, cx - cw / 2f, topY - 22f, cw, 38f, 180f, 180f);
                    g.FillRectangle(accentFill, cx - 4f, topY - 4f, cw * 0.72f, 6f);
                }
                else if (kind == AccessoryVisualKind.NinjaBand || kind == AccessoryVisualKind.FocusBand)
                {
                    g.DrawLine(GetCachedPen(col, 5f), boxRect.Left + 6f, topY + 2f, boxRect.Right - 6f, topY + 2f);
                    float wave = FastSin(phaseSec * 2.8) * 4.5f;
                    PointF[] tail1 = new PointF[] { new PointF(boxRect.Right - 4f, topY + 2f), new PointF(boxRect.Right + 22f, topY - 8f + wave), new PointF(boxRect.Right + 16f, topY + 3f + wave) };
                    PointF[] tail2 = new PointF[] { new PointF(boxRect.Right - 4f, topY + 4f), new PointF(boxRect.Right + 20f, topY + 12f - wave), new PointF(boxRect.Right + 14f, topY + 18f - wave) };
                    g.FillPolygon(fill, tail1);
                    g.FillPolygon(accentFill, tail2);
                }
                else if (kind == AccessoryVisualKind.NeonGlasses)
                {
                    Pen gPen = GetCachedPen(col, 3f);
                    float gw = bw * 0.26f, gh = bh * 0.22f;
                    float gy = cy - bh * 0.08f;
                    g.DrawRectangle(gPen, cx - bw * 0.22f - gw / 2f, gy - gh / 2f, gw, gh);
                    g.DrawRectangle(gPen, cx + bw * 0.22f - gw / 2f, gy - gh / 2f, gw, gh);
                    g.DrawLine(gPen, cx - bw * 0.22f + gw / 2f, gy, cx + bw * 0.22f - gw / 2f, gy);
                }
                else if (kind == AccessoryVisualKind.MedalBadge || kind == AccessoryVisualKind.ShieldBadge || kind == AccessoryVisualKind.RoyalBadge)
                {
                    // Wearable Achievement Badge pinned onto top-left rim + gleaming ribbon & star
                    float bx = boxRect.Left + 14f;
                    float by = topY + 6f;
                    float br = 12f;
                    float sway = FastSin(phaseSec * 3.1) * 2.2f;
                    // Hanging ribbons behind medal
                    PointF[] ribL = new PointF[] { new PointF(bx - 6f, by + 4f), new PointF(bx - 10f + sway, by + 23f), new PointF(bx - 2f, by + 17f) };
                    PointF[] ribR = new PointF[] { new PointF(bx + 6f, by + 4f), new PointF(bx + 10f + sway, by + 23f), new PointF(bx + 2f, by + 17f) };
                    g.FillPolygon(GetCachedBrush(Color.FromArgb(220, 239, 68, 68)), ribL);
                    g.FillPolygon(GetCachedBrush(Color.FromArgb(220, 56, 189, 248)), ribR);

                    if (kind == AccessoryVisualKind.ShieldBadge)
                    {
                        PointF[] shPts = new PointF[]
                        {
                            new PointF(bx - br, by - br * 0.7f),
                            new PointF(bx + br, by - br * 0.7f),
                            new PointF(bx + br * 0.85f, by + br * 0.3f),
                            new PointF(bx, by + br * 1.15f),
                            new PointF(bx - br * 0.85f, by + br * 0.3f)
                        };
                        g.FillPolygon(fill, shPts);
                        g.DrawPolygon(GetCachedPen(Color.White, 1.5f), shPts);
                        g.FillEllipse(accentFill, bx - 4.5f, by - 4.5f, 9f, 9f);
                    }
                    else
                    {
                        g.FillEllipse(GetCachedBrush(Color.FromArgb(85, col)), bx - br - 3f, by - br - 3f, (br + 3f) * 2f, (br + 3f) * 2f);
                        g.FillEllipse(fill, bx - br, by - br, br * 2f, br * 2f);
                        g.DrawEllipse(GetCachedPen(Color.White, 1.6f), bx - br, by - br, br * 2f, br * 2f);
                        if (kind == AccessoryVisualKind.RoyalBadge)
                        {
                            // Mini golden crown crest on medal
                            PointF[] mc = new PointF[]
                            {
                                new PointF(bx - 6f, by + 4f),
                                new PointF(bx - 7f, by - 4f),
                                new PointF(bx - 2f, by - 1f),
                                new PointF(bx, by - 7f),
                                new PointF(bx + 2f, by - 1f),
                                new PointF(bx + 7f, by - 4f),
                                new PointF(bx + 6f, by + 4f)
                            };
                            g.FillPolygon(GetCachedBrush(Color.Gold), mc);
                        }
                        else
                        {
                            g.FillPolygon(GetCachedBrush(Color.White), new PointF[]
                            {
                                new PointF(bx, by - 6.5f),
                                new PointF(bx + 5.5f, by + 2f),
                                new PointF(bx, by + 6.5f),
                                new PointF(bx - 5.5f, by + 2f)
                            });
                        }
                    }
                }
                else
                {
                    // StarAntenna
                    g.DrawLine(GetCachedPen(col, 3f), cx, topY + 2f, cx, topY - 22f);
                    g.FillEllipse(accentFill, cx - 6f, topY - 28f, 12f, 12f);
                }
            }
        }

        private static Color ControlPaintLight(Color c)
        {
            return Color.FromArgb(Math.Min(255, c.R + 65), Math.Min(255, c.G + 65), Math.Min(255, c.B + 65));
        }
    }
}
