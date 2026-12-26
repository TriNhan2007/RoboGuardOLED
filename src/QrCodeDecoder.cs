using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace RoboGuardOLED
{
    // Pure-C# offline QR Code Decoder (Version 1-10, Byte/Alphanumeric/Numeric, GF(256) Reed-Solomon,
    // normal & inverted dark-mode QR support) + small QR test encoder for self-testing.
    public static class QrCodeDecoder
    {
        private static readonly int[] GfExp = new int[512];
        private static readonly int[] GfLog = new int[256];
        private static readonly char[] AlnumTable = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:".ToCharArray();

        // Format info table: 32 entries mapping (ecLevel 2b + mask 3b) -> 15-bit BCH masked word (0x5412)
        private static readonly int[][] FormatDecodeInfo = BuildFormatDecodeInfo();

        // Alignment centers for Versions 1..10
        private static readonly int[][] AlignmentCenters = new int[][]
        {
            new int[0],
            new int[0],
            new int[] { 6, 18 },
            new int[] { 6, 22 },
            new int[] { 6, 26 },
            new int[] { 6, 30 },
            new int[] { 6, 34 },
            new int[] { 6, 22, 38 },
            new int[] { 6, 24, 42 },
            new int[] { 6, 26, 46 },
            new int[] { 6, 28, 50 },
            new int[] { 6, 30, 54 }
        };

        // Total codewords for Version 1..10 and EC blocks for EC levels { M=0, L=1, H=2, Q=3 }
        // Each entry: { ecCodewordsPerBlock, group1Blocks, group1DataCw, group2Blocks, group2DataCw }
        private static readonly Dictionary<int, int[]> BlockTable = BuildBlockTable();

        static QrCodeDecoder()
        {
            int x = 1;
            for (int i = 0; i < 255; i++)
            {
                GfExp[i] = x;
                GfLog[x] = i;
                x <<= 1;
                if ((x & 0x100) != 0) x ^= 0x11D;
            }
            for (int i = 255; i < 512; i++) GfExp[i] = GfExp[i - 255];
        }

        private static int[][] BuildFormatDecodeInfo()
        {
            int[] raw = new int[]
            {
                0x5412, 0x00, 0x5125, 0x01, 0x5E7C, 0x02, 0x5B4B, 0x03,
                0x45F9, 0x04, 0x40CE, 0x05, 0x4F97, 0x06, 0x4AA0, 0x07,
                0x77C4, 0x08, 0x72F3, 0x09, 0x7DAA, 0x0A, 0x789D, 0x0B,
                0x662F, 0x0C, 0x6318, 0x0D, 0x6C41, 0x0E, 0x6976, 0x0F,
                0x1689, 0x10, 0x13BE, 0x11, 0x1CE7, 0x12, 0x19D0, 0x13,
                0x0762, 0x14, 0x0255, 0x15, 0x0D0C, 0x16, 0x083B, 0x17,
                0x355F, 0x18, 0x3068, 0x19, 0x3F31, 0x1A, 0x3A06, 0x1B,
                0x24B4, 0x1C, 0x2183, 0x1D, 0x2EDA, 0x1E, 0x2BED, 0x1F
            };
            var list = new int[32][];
            for (int i = 0; i < 32; i++) list[i] = new int[] { raw[i * 2], raw[i * 2 + 1] };
            return list;
        }

        private static Dictionary<int, int[]> BuildBlockTable()
        {
            // key = version * 4 + ecCode (ecCode: 0=M, 1=L, 2=H, 3=Q)
            // value = { ecPerBlock, g1Count, g1Data, g2Count, g2Data }
            var d = new Dictionary<int, int[]>();
            // Ver 1 (26 total)
            d[1 * 4 + 1] = new int[] { 7, 1, 19, 0, 0 };
            d[1 * 4 + 0] = new int[] { 10, 1, 16, 0, 0 };
            d[1 * 4 + 3] = new int[] { 13, 1, 13, 0, 0 };
            d[1 * 4 + 2] = new int[] { 17, 1, 9, 0, 0 };
            // Ver 2 (44 total)
            d[2 * 4 + 1] = new int[] { 10, 1, 34, 0, 0 };
            d[2 * 4 + 0] = new int[] { 16, 1, 28, 0, 0 };
            d[2 * 4 + 3] = new int[] { 22, 1, 22, 0, 0 };
            d[2 * 4 + 2] = new int[] { 28, 1, 16, 0, 0 };
            // Ver 3 (70 total)
            d[3 * 4 + 1] = new int[] { 15, 1, 55, 0, 0 };
            d[3 * 4 + 0] = new int[] { 26, 1, 44, 0, 0 };
            d[3 * 4 + 3] = new int[] { 18, 2, 17, 0, 0 };
            d[3 * 4 + 2] = new int[] { 22, 2, 13, 0, 0 };
            // Ver 4 (100 total)
            d[4 * 4 + 1] = new int[] { 20, 1, 80, 0, 0 };
            d[4 * 4 + 0] = new int[] { 18, 2, 32, 0, 0 };
            d[4 * 4 + 3] = new int[] { 26, 2, 24, 0, 0 };
            d[4 * 4 + 2] = new int[] { 16, 4, 9, 0, 0 };
            // Ver 5 (134 total)
            d[5 * 4 + 1] = new int[] { 26, 1, 108, 0, 0 };
            d[5 * 4 + 0] = new int[] { 24, 2, 43, 0, 0 };
            d[5 * 4 + 3] = new int[] { 18, 2, 15, 2, 16 };
            d[5 * 4 + 2] = new int[] { 22, 2, 11, 2, 12 };
            // Ver 6 (172 total)
            d[6 * 4 + 1] = new int[] { 18, 2, 68, 0, 0 };
            d[6 * 4 + 0] = new int[] { 16, 4, 27, 0, 0 };
            d[6 * 4 + 3] = new int[] { 24, 4, 19, 0, 0 };
            d[6 * 4 + 2] = new int[] { 28, 4, 15, 0, 0 };
            // Ver 7 (196 total)
            d[7 * 4 + 1] = new int[] { 20, 2, 78, 0, 0 };
            d[7 * 4 + 0] = new int[] { 18, 4, 31, 0, 0 };
            d[7 * 4 + 3] = new int[] { 18, 2, 14, 4, 15 };
            d[7 * 4 + 2] = new int[] { 26, 4, 13, 1, 14 };
            // Ver 8 (242 total)
            d[8 * 4 + 1] = new int[] { 24, 2, 97, 0, 0 };
            d[8 * 4 + 0] = new int[] { 22, 2, 38, 2, 39 };
            d[8 * 4 + 3] = new int[] { 22, 4, 18, 2, 19 };
            d[8 * 4 + 2] = new int[] { 26, 4, 14, 2, 15 };
            // Ver 9 (292 total)
            d[9 * 4 + 1] = new int[] { 30, 2, 116, 0, 0 };
            d[9 * 4 + 0] = new int[] { 22, 3, 36, 2, 37 };
            d[9 * 4 + 3] = new int[] { 20, 4, 16, 4, 17 };
            d[9 * 4 + 2] = new int[] { 24, 4, 12, 4, 13 };
            // Ver 10 (346 total)
            d[10 * 4 + 1] = new int[] { 18, 2, 68, 2, 69 };
            d[10 * 4 + 0] = new int[] { 26, 4, 43, 1, 44 };
            d[10 * 4 + 3] = new int[] { 24, 6, 19, 2, 20 };
            d[10 * 4 + 2] = new int[] { 28, 6, 15, 2, 16 };
            return d;
        }

        public static bool LooksLikeApiKey(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string t = text.Trim();
            if (t.Contains(" ") || t.Contains("\n")) return false;
            return t.StartsWith("AIza", StringComparison.Ordinal) ||
                   t.StartsWith("gsk_", StringComparison.Ordinal) ||
                   t.StartsWith("sk-", StringComparison.Ordinal) ||
                   t.StartsWith("AQ.", StringComparison.Ordinal);
        }

        public static string DetectProviderFromKey(string key)
        {
            string t = (key ?? "").Trim();
            if (t.StartsWith("gsk_", StringComparison.Ordinal)) return "Groq";
            if (t.StartsWith("sk-", StringComparison.Ordinal)) return "OpenAI";
            return "Gemini";
        }

        public static bool TryDecode(Bitmap bmp, out string resultText)
        {
            resultText = "";
            if (bmp == null) return false;
            try
            {
                // Downscale giant photos cleanly while preserving crisp QR modules
                Bitmap work = bmp;
                bool ownWork = false;
                int maxDim = Math.Max(bmp.Width, bmp.Height);
                if (maxDim > 960)
                {
                    double sc = 960.0 / maxDim;
                    work = new Bitmap(Math.Max(1, (int)(bmp.Width * sc)), Math.Max(1, (int)(bmp.Height * sc)));
                    using (var g = Graphics.FromImage(work))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(bmp, 0, 0, work.Width, work.Height);
                    }
                    ownWork = true;
                }

                try
                {
                    int w = work.Width, h = work.Height;
                    byte[] gray = ExtractGrayscale(work);
                    bool[] dark = BinarizeAdaptive(gray, w, h, false);
                    if (TryDecodeBinaryGrid(dark, w, h, out resultText))
                        return true;

                    // Retry inverted dark-mode QR (light modules on dark background)
                    bool[] inv = new bool[dark.Length];
                    for (int i = 0; i < dark.Length; i++) inv[i] = !dark[i];
                    if (TryDecodeBinaryGrid(inv, w, h, out resultText))
                        return true;
                }
                finally
                {
                    if (ownWork) work.Dispose();
                }
            }
            catch { }
            return false;
        }

        private static byte[] ExtractGrayscale(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            byte[] gray = new byte[w * h];
            var rect = new Rectangle(0, 0, w, h);
            BitmapData bd = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = bd.Stride;
                byte[] row = new byte[w * 4];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(bd.Scan0, y * stride), row, 0, row.Length);
                    int baseIdx = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        int b = row[x * 4], g = row[x * 4 + 1], r = row[x * 4 + 2];
                        gray[baseIdx + x] = (byte)((r * 77 + g * 150 + b * 29) >> 8);
                    }
                }
            }
            finally { bmp.UnlockBits(bd); }
            return gray;
        }

        private static bool[] BinarizeAdaptive(byte[] gray, int w, int h, bool globalOnly)
        {
            long[] integral = new long[(w + 1) * (h + 1)];
            int iw = w + 1;
            for (int y = 1; y <= h; y++)
            {
                long rowSum = 0;
                int gOff = (y - 1) * w;
                int iOff = y * iw;
                int iPrev = (y - 1) * iw;
                for (int x = 1; x <= w; x++)
                {
                    rowSum += gray[gOff + x - 1];
                    integral[iOff + x] = integral[iPrev + x] + rowSum;
                }
            }

            bool[] dark = new bool[w * h];
            int rad = Math.Max(8, Math.Min(w, h) / 14);
            for (int y = 0; y < h; y++)
            {
                int y0 = Math.Max(0, y - rad);
                int y1 = Math.Min(h - 1, y + rad);
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Max(0, x - rad);
                    int x1 = Math.Min(w - 1, x + rad);
                    long count = (x1 - x0 + 1) * (y1 - y0 + 1);
                    long sum = integral[(y1 + 1) * iw + (x1 + 1)]
                             - integral[y0 * iw + (x1 + 1)]
                             - integral[(y1 + 1) * iw + x0]
                             + integral[y0 * iw + x0];
                    // Pixel is dark if noticeably below local block mean OR strictly dark (< 115) when contrast is tiny
                    byte px = gray[y * w + x];
                    dark[y * w + x] = (px * count * 100L < sum * 93L) || (px < 88 && (sum / count) < 120);
                }
            }
            return dark;
        }

        private class FinderCandidate
        {
            public double X, Y, ModuleSize;
            public int Hits;
        }

        private static bool TryDecodeBinaryGrid(bool[] dark, int w, int h, out string decoded)
        {
            decoded = "";
            List<FinderCandidate> cands = FindFinderPatterns(dark, w, h);
            if (cands.Count < 3) return false;

            // Try top triad combinations ordered by hits
            int limit = Math.Min(8, cands.Count);
            for (int i = 0; i < limit; i++)
            for (int j = i + 1; j < limit; j++)
            for (int k = j + 1; k < limit; k++)
            {
                FinderCandidate a = cands[i], b = cands[j], c = cands[k];
                FinderCandidate tl, tr, bl;
                if (!OrderFinderTriad(a, b, c, out tl, out tr, out bl)) continue;

                double estMod = (tl.ModuleSize + tr.ModuleSize + bl.ModuleSize) / 3.0;
                double dTop = Dist(tl.X, tl.Y, tr.X, tr.Y);
                double dLeft = Dist(tl.X, tl.Y, bl.X, bl.Y);
                if (estMod < 1.2 || dTop < 10 || dLeft < 10) continue;

                int approxDim = (int)Math.Round(((dTop + dLeft) / (2.0 * estMod)) + 7.0);
                int baseVer = Math.Max(1, Math.Min(10, (int)Math.Round((approxDim - 17) / 4.0)));
                int[] tryVers = new int[] { baseVer, Math.Max(1, baseVer - 1), Math.Min(10, baseVer + 1) };

                for (int vi = 0; vi < tryVers.Length; vi++)
                {
                    int ver = tryVers[vi];
                    if (vi > 0 && ver == baseVer) continue;
                    bool[,] modules = SampleModules(dark, w, h, ver, tl, tr, bl);
                    if (modules != null && TryDecodeMatrix(modules, ver, out decoded))
                        return true;
                }
            }
            return false;
        }

        private static List<FinderCandidate> FindFinderPatterns(bool[] dark, int w, int h)
        {
            var cands = new List<FinderCandidate>();
            int step = Math.Max(1, Math.Min(3, Math.Min(w, h) / 220));
            int[] sc = new int[5];

            for (int y = 0; y < h; y += step)
            {
                sc[0] = sc[1] = sc[2] = sc[3] = sc[4] = 0;
                int state = 0;
                for (int x = 0; x < w; x++)
                {
                    bool isDark = dark[y * w + x];
                    if (isDark)
                    {
                        if ((state & 1) == 1) state++;
                        sc[state]++;
                    }
                    else
                    {
                        if ((state & 1) == 0)
                        {
                            if (state == 4)
                            {
                                if (CheckRatio(sc))
                                    TryAddFinderHit(dark, w, h, sc, x, y, cands);
                                sc[0] = sc[2]; sc[1] = sc[3]; sc[2] = sc[4]; sc[3] = 1; sc[4] = 0;
                                state = 3;
                            }
                            else { state++; sc[state]++; }
                        }
                        else { sc[state]++; }
                    }
                }
                if (state == 4 && CheckRatio(sc))
                    TryAddFinderHit(dark, w, h, sc, w, y, cands);
            }

            cands.Sort(delegate(FinderCandidate p, FinderCandidate q) { return q.Hits.CompareTo(p.Hits); });
            return cands;
        }

        private static bool CheckRatio(int[] sc)
        {
            int total = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            if (total < 7) return false;
            double mod = total / 7.0;
            double maxVar = mod * 0.55;
            return Math.Abs(mod - sc[0]) < maxVar &&
                   Math.Abs(mod - sc[1]) < maxVar &&
                   Math.Abs(3.0 * mod - sc[2]) < 3.0 * maxVar &&
                   Math.Abs(mod - sc[3]) < maxVar &&
                   Math.Abs(mod - sc[4]) < maxVar;
        }

        private static void TryAddFinderHit(bool[] dark, int w, int h, int[] sc, int xEnd, int y, List<FinderCandidate> cands)
        {
            double cx = xEnd - sc[4] - sc[3] - sc[2] / 2.0;
            int totalH = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            double cy = CrossCheckVertical(dark, w, h, (int)Math.Round(cx), y, sc[2], totalH);
            if (double.IsNaN(cy)) return;
            double cx2 = CrossCheckHorizontal(dark, w, h, (int)Math.Round(cx), (int)Math.Round(cy), sc[2], totalH);
            if (double.IsNaN(cx2)) return;

            double mod = totalH / 7.0;
            for (int i = 0; i < cands.Count; i++)
            {
                if (Math.Abs(cands[i].X - cx2) <= mod * 2.0 && Math.Abs(cands[i].Y - cy) <= mod * 2.0)
                {
                    int n = cands[i].Hits;
                    cands[i].X = (cands[i].X * n + cx2) / (n + 1);
                    cands[i].Y = (cands[i].Y * n + cy) / (n + 1);
                    cands[i].ModuleSize = (cands[i].ModuleSize * n + mod) / (n + 1);
                    cands[i].Hits = n + 1;
                    return;
                }
            }
            cands.Add(new FinderCandidate { X = cx2, Y = cy, ModuleSize = mod, Hits = 1 });
        }

        private static double CrossCheckVertical(bool[] dark, int w, int h, int cx, int sy, int maxCenter, int origTotal)
        {
            if (cx < 0 || cx >= w) return double.NaN;
            int[] sc = new int[5];
            int y = sy;
            while (y >= 0 && dark[y * w + cx]) { sc[2]++; y--; }
            if (y < 0) return double.NaN;
            while (y >= 0 && !dark[y * w + cx] && sc[1] <= maxCenter) { sc[1]++; y--; }
            if (y < 0 || sc[1] > maxCenter) return double.NaN;
            while (y >= 0 && dark[y * w + cx] && sc[0] <= maxCenter) { sc[0]++; y--; }
            if (sc[0] > maxCenter) return double.NaN;

            y = sy + 1;
            while (y < h && dark[y * w + cx]) { sc[2]++; y++; }
            if (y >= h) return double.NaN;
            while (y < h && !dark[y * w + cx] && sc[3] <= maxCenter) { sc[3]++; y++; }
            if (y >= h || sc[3] > maxCenter) return double.NaN;
            while (y < h && dark[y * w + cx] && sc[4] <= maxCenter) { sc[4]++; y++; }
            if (sc[4] > maxCenter) return double.NaN;

            int total = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            if (5 * Math.Abs(total - origTotal) >= 2 * origTotal) return double.NaN;
            return CheckRatio(sc) ? (y - sc[4] - sc[3] - sc[2] / 2.0) : double.NaN;
        }

        private static double CrossCheckHorizontal(bool[] dark, int w, int h, int sx, int cy, int maxCenter, int origTotal)
        {
            if (cy < 0 || cy >= h) return double.NaN;
            int[] sc = new int[5];
            int x = sx;
            while (x >= 0 && dark[cy * w + x]) { sc[2]++; x--; }
            if (x < 0) return double.NaN;
            while (x >= 0 && !dark[cy * w + x] && sc[1] <= maxCenter) { sc[1]++; x--; }
            if (x < 0 || sc[1] > maxCenter) return double.NaN;
            while (x >= 0 && dark[cy * w + x] && sc[0] <= maxCenter) { sc[0]++; x--; }
            if (sc[0] > maxCenter) return double.NaN;

            x = sx + 1;
            while (x < w && dark[cy * w + x]) { sc[2]++; x++; }
            if (x >= w) return double.NaN;
            while (x < w && !dark[cy * w + x] && sc[3] <= maxCenter) { sc[3]++; x++; }
            if (x >= w || sc[3] > maxCenter) return double.NaN;
            while (x < w && dark[cy * w + x] && sc[4] <= maxCenter) { sc[4]++; x++; }
            if (sc[4] > maxCenter) return double.NaN;

            int total = sc[0] + sc[1] + sc[2] + sc[3] + sc[4];
            if (5 * Math.Abs(total - origTotal) >= 2 * origTotal) return double.NaN;
            return CheckRatio(sc) ? (x - sc[4] - sc[3] - sc[2] / 2.0) : double.NaN;
        }

        private static double Dist(double x1, double y1, double x2, double y2)
        {
            double dx = x1 - x2, dy = y1 - y2;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static bool OrderFinderTriad(FinderCandidate a, FinderCandidate b, FinderCandidate c,
            out FinderCandidate tl, out FinderCandidate tr, out FinderCandidate bl)
        {
            double dab = Dist(a.X, a.Y, b.X, b.Y);
            double dac = Dist(a.X, a.Y, c.X, c.Y);
            double dbc = Dist(b.X, b.Y, c.X, c.Y);
            FinderCandidate p1, p2;
            if (dbc >= dab && dbc >= dac) { tl = a; p1 = b; p2 = c; }
            else if (dac >= dab && dac >= dbc) { tl = b; p1 = a; p2 = c; }
            else { tl = c; p1 = a; p2 = b; }

            double leg1 = Dist(tl.X, tl.Y, p1.X, p1.Y);
            double leg2 = Dist(tl.X, tl.Y, p2.X, p2.Y);
            double hyp = Dist(p1.X, p1.Y, p2.X, p2.Y);
            if (leg1 < 5 || leg2 < 5) { tr = bl = tl; return false; }
            if (Math.Abs(leg1 - leg2) > Math.Max(leg1, leg2) * 0.25) { tr = bl = tl; return false; }
            double cosAngle = ((p1.X - tl.X) * (p2.X - tl.X) + (p1.Y - tl.Y) * (p2.Y - tl.Y)) / (leg1 * leg2);
            if (Math.Abs(cosAngle) > 0.28 || hyp < Math.Max(leg1, leg2) * 1.15) { tr = bl = tl; return false; }

            // In screen coordinates (Y grows down), (p1 - tl) x (p2 - tl) > 0 means p1 is TR (clockwise to BL = p2)
            double cross = (p1.X - tl.X) * (p2.Y - tl.Y) - (p1.Y - tl.Y) * (p2.X - tl.X);
            if (cross >= 0) { tr = p1; bl = p2; }
            else { tr = p2; bl = p1; }
            return true;
        }

        private static bool[,] SampleModules(bool[] dark, int w, int h, int version, FinderCandidate tl, FinderCandidate tr, FinderCandidate bl)
        {
            int dim = 17 + version * 4;
            double span = dim - 7.0;
            double vxX = (tr.X - tl.X) / span;
            double vxY = (tr.Y - tl.Y) / span;
            double vyX = (bl.X - tl.X) / span;
            double vyY = (bl.Y - tl.Y) / span;

            var grid = new bool[dim, dim];
            for (int r = 0; r < dim; r++)
            {
                double mr = r - 3.5;
                for (int c = 0; c < dim; c++)
                {
                    double mc = c - 3.5;
                    int px = (int)Math.Round(tl.X + mc * vxX + mr * vyX);
                    int py = (int)Math.Round(tl.Y + mc * vxY + mr * vyY);
                    if (px < 0 || px >= w || py < 0 || py >= h) return null;
                    grid[r, c] = dark[py * w + px];
                }
            }
            return grid;
        }

        private static bool TryDecodeMatrix(bool[,] grid, int version, out string decoded)
        {
            decoded = "";
            int dim = 17 + version * 4;

            // Read Format Info Copy 1 (around TL finder) and Copy 2 (around BL/TR finders)
            int f1 = 0;
            for (int i = 0; i <= 5; i++) f1 = (f1 << 1) | (grid[i, 8] ? 1 : 0);
            f1 = (f1 << 1) | (grid[7, 8] ? 1 : 0);
            f1 = (f1 << 1) | (grid[8, 8] ? 1 : 0);
            f1 = (f1 << 1) | (grid[8, 7] ? 1 : 0);
            for (int j = 5; j >= 0; j--) f1 = (f1 << 1) | (grid[8, j] ? 1 : 0);

            int f2 = 0;
            for (int j = dim - 1; j >= dim - 8; j--) f2 = (f2 << 1) | (grid[8, j] ? 1 : 0);
            for (int i = dim - 7; i < dim; i++) f2 = (f2 << 1) | (grid[i, 8] ? 1 : 0);

            int fmt = DecodeFormatBits(f1, f2);
            if (fmt < 0) return false;

            int ecLevelBits = (fmt >> 3) & 3; // 0=M, 1=L, 2=H, 3=Q
            int maskPattern = fmt & 7;

            int[] spec;
            if (!BlockTable.TryGetValue(version * 4 + ecLevelBits, out spec)) return false;

            bool[,] funcMask = BuildFunctionMask(dim, version);
            byte[] rawCodewords = ReadCodewords(grid, funcMask, dim, maskPattern, spec);
            if (rawCodewords == null) return false;

            // De-interleave & Reed-Solomon correct each block
            int ecPerBlock = spec[0];
            int g1Count = spec[1], g1Data = spec[2];
            int g2Count = spec[3], g2Data = spec[4];
            int totalBlocks = g1Count + g2Count;
            byte[][] dataBlocks = new byte[totalBlocks][];
            byte[][] ecBlocks = new byte[totalBlocks][];
            for (int b = 0; b < totalBlocks; b++)
            {
                int dLen = b < g1Count ? g1Data : g2Data;
                dataBlocks[b] = new byte[dLen];
                ecBlocks[b] = new byte[ecPerBlock];
            }

            int idx = 0;
            int maxDataLen = g2Count > 0 ? g2Data : g1Data;
            for (int col = 0; col < maxDataLen; col++)
            {
                for (int b = 0; b < totalBlocks; b++)
                {
                    if (col < dataBlocks[b].Length && idx < rawCodewords.Length)
                        dataBlocks[b][col] = rawCodewords[idx++];
                }
            }
            for (int col = 0; col < ecPerBlock; col++)
            {
                for (int b = 0; b < totalBlocks; b++)
                {
                    if (idx < rawCodewords.Length)
                        ecBlocks[b][col] = rawCodewords[idx++];
                }
            }

            var finalBytes = new List<byte>();
            for (int b = 0; b < totalBlocks; b++)
            {
                byte[] combined = new byte[dataBlocks[b].Length + ecBlocks[b].Length];
                Array.Copy(dataBlocks[b], 0, combined, 0, dataBlocks[b].Length);
                Array.Copy(ecBlocks[b], 0, combined, dataBlocks[b].Length, ecBlocks[b].Length);
                if (!RsCorrect(combined, ecPerBlock)) return false;
                for (int k = 0; k < dataBlocks[b].Length; k++) finalBytes.Add(combined[k]);
            }

            return ParseDecodedSegments(finalBytes.ToArray(), version, out decoded);
        }

        private static int DecodeFormatBits(int f1, int f2)
        {
            int bestDiff = 99, bestVal = -1;
            for (int i = 0; i < FormatDecodeInfo.Length; i++)
            {
                int target = FormatDecodeInfo[i][0];
                int diff1 = BitCount(f1 ^ target);
                if (diff1 < bestDiff) { bestDiff = diff1; bestVal = FormatDecodeInfo[i][1]; }
                int diff2 = BitCount(f2 ^ target);
                if (diff2 < bestDiff) { bestDiff = diff2; bestVal = FormatDecodeInfo[i][1]; }
            }
            return bestDiff <= 3 ? bestVal : -1;
        }

        private static int BitCount(int x)
        {
            int c = 0;
            while (x != 0) { c += (x & 1); x >>= 1; }
            return c;
        }

        private static bool[,] BuildFunctionMask(int dim, int version)
        {
            var m = new bool[dim, dim];
            // 3 finders + separators (9x9 TL, 9x8 BL, 8x9 TR incl. format info)
            MarkRect(m, 0, 0, 9, 9);
            MarkRect(m, dim - 8, 0, 8, 9);
            MarkRect(m, 0, dim - 8, 9, 8);
            // Timing lines
            for (int i = 8; i < dim - 8; i++) { m[6, i] = true; m[i, 6] = true; }
            // Dark module
            m[dim - 8, 8] = true;
            // Alignment patterns
            int[] centers = AlignmentCenters[version];
            for (int i = 0; i < centers.Length; i++)
            for (int j = 0; j < centers.Length; j++)
            {
                int r = centers[i], c = centers[j];
                if ((r == 6 && (c == 6 || c == dim - 7)) || (c == 6 && r == dim - 7)) continue;
                MarkRect(m, r - 2, c - 2, 5, 5);
            }
            // Version info >= 7
            if (version >= 7)
            {
                MarkRect(m, 0, dim - 11, 6, 3);
                MarkRect(m, dim - 11, 0, 3, 6);
            }
            return m;
        }

        private static void MarkRect(bool[,] m, int r0, int c0, int h, int w)
        {
            int maxR = m.GetLength(0), maxC = m.GetLength(1);
            for (int r = Math.Max(0, r0); r < Math.Min(maxR, r0 + h); r++)
            for (int c = Math.Max(0, c0); c < Math.Min(maxC, c0 + w); c++)
                m[r, c] = true;
        }

        private static byte[] ReadCodewords(bool[,] grid, bool[,] funcMask, int dim, int maskPattern, int[] spec)
        {
            int totalCw = (spec[1] * spec[2] + spec[3] * spec[4]) + (spec[1] + spec[3]) * spec[0];
            byte[] cws = new byte[totalCw];
            int bitIdx = 0, byteIdx = 0, curByte = 0;
            bool upward = true;

            for (int col = dim - 1; col > 0; col -= 2)
            {
                if (col == 6) col--;
                for (int step = 0; step < dim; step++)
                {
                    int r = upward ? (dim - 1 - step) : step;
                    for (int dc = 0; dc < 2; dc++)
                    {
                        int c = col - dc;
                        if (funcMask[r, c]) continue;
                        bool bit = grid[r, c] ^ IsMaskDark(maskPattern, r, c);
                        curByte = (curByte << 1) | (bit ? 1 : 0);
                        bitIdx++;
                        if (bitIdx == 8)
                        {
                            if (byteIdx < totalCw) cws[byteIdx++] = (byte)curByte;
                            bitIdx = 0;
                            curByte = 0;
                        }
                    }
                }
                upward = !upward;
            }
            return byteIdx >= totalCw ? cws : null;
        }

        private static bool IsMaskDark(int p, int r, int c)
        {
            switch (p)
            {
                case 0: return ((r + c) & 1) == 0;
                case 1: return (r & 1) == 0;
                case 2: return (c % 3) == 0;
                case 3: return ((r + c) % 3) == 0;
                case 4: return (((r >> 1) + (c / 3)) & 1) == 0;
                case 5: return ((r * c) & 1) + ((r * c) % 3) == 0;
                case 6: return ((((r * c) & 1) + ((r * c) % 3)) & 1) == 0;
                case 7: return ((((r + c) & 1) + ((r * c) % 3)) & 1) == 0;
                default: return false;
            }
        }

        private static int GfMul(int a, int b)
        {
            if (a == 0 || b == 0) return 0;
            return GfExp[GfLog[a] + GfLog[b]];
        }

        private static int GfInv(int a)
        {
            if (a == 0) throw new DivideByZeroException();
            return GfExp[255 - GfLog[a]];
        }

        private static bool RsCorrect(byte[] msg, int nSym)
        {
            int[] syn = new int[nSym];
            int synErr = 0;
            for (int i = 0; i < nSym; i++)
            {
                int val = 0;
                int evalAt = GfExp[i];
                for (int j = 0; j < msg.Length; j++) val = GfMul(val, evalAt) ^ msg[j];
                syn[i] = val;
                synErr |= val;
            }
            if (synErr == 0) return true;

            // Berlekamp-Massey for error locator polynomial Lambda
            int[] C = new int[nSym + 1]; C[0] = 1;
            int[] B = new int[nSym + 1]; B[0] = 1;
            int L = 0, m = 1, b = 1;
            for (int n = 0; n < nSym; n++)
            {
                int d = syn[n];
                for (int i = 1; i <= L; i++) d ^= GfMul(C[i], syn[n - i]);
                if (d == 0) { m++; }
                else
                {
                    int[] T = (int[])C.Clone();
                    int coef = GfMul(d, GfInv(b));
                    for (int i = 0; i <= nSym - m; i++)
                        if (B[i] != 0) C[i + m] ^= GfMul(coef, B[i]);
                    if (2 * L <= n) { L = n + 1 - L; B = T; b = d; m = 1; }
                    else { m++; }
                }
            }
            if (L * 2 > nSym) return false;

            // Chien search for error positions
            var errPos = new List<int>();
            for (int i = 0; i < msg.Length; i++)
            {
                int xInv = GfExp[255 - ((msg.Length - 1 - i) % 255)];
                int eval = C[0];
                int xp = 1;
                for (int j = 1; j <= L; j++)
                {
                    xp = GfMul(xp, xInv);
                    eval ^= GfMul(C[j], xp);
                }
                if (eval == 0) errPos.Add(i);
            }
            if (errPos.Count != L) return false;

            // Forney error magnitude evaluation
            int[] omega = new int[L];
            for (int i = 0; i < L; i++)
            {
                int acc = 0;
                for (int j = 0; j <= i; j++) acc ^= GfMul(C[j], syn[i - j]);
                omega[i] = acc;
            }

            for (int e = 0; e < L; e++)
            {
                int pos = errPos[e];
                int xi = GfExp[(msg.Length - 1 - pos) % 255];
                int xiInv = GfInv(xi);

                int num = 0;
                int xp = 1;
                for (int j = 0; j < L; j++) { num ^= GfMul(omega[j], xp); xp = GfMul(xp, xiInv); }

                int den = 0;
                int xp2 = 1;
                for (int j = 1; j <= L; j += 2)
                {
                    den ^= GfMul(C[j], xp2);
                    xp2 = GfMul(xp2, GfMul(xiInv, xiInv));
                }
                if (den == 0) return false;
                msg[pos] ^= (byte)GfMul(num, GfInv(den));
            }
            return true;
        }

        private static bool ParseDecodedSegments(byte[] data, int version, out string text)
        {
            text = "";
            int bitPos = 0, totalBits = data.Length * 8;
            var sb = new StringBuilder();
            bool hasSegment = false;

            while (bitPos + 4 <= totalBits)
            {
                int mode = ReadBits(data, ref bitPos, 4);
                if (mode == 0) break;
                hasSegment = true;

                if (mode == 7) // ECI mode skip
                {
                    int b0 = ReadBits(data, ref bitPos, 8);
                    if (b0 < 0) return false;
                    if ((b0 & 0x80) != 0) ReadBits(data, ref bitPos, 8);
                    continue;
                }

                int ccBits = (mode == 1) ? (version <= 9 ? 10 : 12)
                           : (mode == 2) ? (version <= 9 ? 9 : 11)
                           : 8;
                int count = ReadBits(data, ref bitPos, ccBits);
                if (count < 0) return false;

                if (mode == 1) // Numeric
                {
                    while (count >= 3) { int v = ReadBits(data, ref bitPos, 10); if (v < 0 || v > 999) return false; sb.Append(v.ToString("000")); count -= 3; }
                    if (count == 2) { int v = ReadBits(data, ref bitPos, 7); if (v < 0 || v > 99) return false; sb.Append(v.ToString("00")); }
                    else if (count == 1) { int v = ReadBits(data, ref bitPos, 4); if (v < 0 || v > 9) return false; sb.Append(v.ToString("0")); }
                }
                else if (mode == 2) // Alphanumeric
                {
                    while (count >= 2)
                    {
                        int v = ReadBits(data, ref bitPos, 11);
                        if (v < 0 || v >= 45 * 45) return false;
                        sb.Append(AlnumTable[v / 45]);
                        sb.Append(AlnumTable[v % 45]);
                        count -= 2;
                    }
                    if (count == 1)
                    {
                        int v = ReadBits(data, ref bitPos, 6);
                        if (v < 0 || v >= 45) return false;
                        sb.Append(AlnumTable[v]);
                    }
                }
                else if (mode == 4) // Byte (UTF-8)
                {
                    byte[] raw = new byte[count];
                    for (int i = 0; i < count; i++)
                    {
                        int v = ReadBits(data, ref bitPos, 8);
                        if (v < 0) return false;
                        raw[i] = (byte)v;
                    }
                    sb.Append(Encoding.UTF8.GetString(raw));
                }
                else return false;
            }

            text = sb.ToString();
            return hasSegment && text.Length > 0;
        }

        private static int ReadBits(byte[] data, ref int bitPos, int count)
        {
            if (bitPos + count > data.Length * 8) return -1;
            int val = 0;
            for (int i = 0; i < count; i++)
            {
                int b = (data[bitPos >> 3] >> (7 - (bitPos & 7))) & 1;
                val = (val << 1) | b;
                bitPos++;
            }
            return val;
        }

        // Compact Version 3 EC-M Byte-mode QR encoder (up to 42 UTF-8 bytes) used by --self-test to prove round-trip decoding
        public static Bitmap EncodeTestQrBitmap(string payload, int scale = 8)
        {
            byte[] utf8 = Encoding.UTF8.GetBytes(payload ?? "");
            if (utf8.Length > 42) throw new ArgumentException("Payload too long for V3-M test QR.");

            const int version = 3; // 29x29, 70 total codewords: 44 data + 26 EC
            const int dim = 29;
            var bits = new List<int>();
            AppendBits(bits, 4, 4); // Byte mode
            AppendBits(bits, utf8.Length, 8);
            for (int i = 0; i < utf8.Length; i++) AppendBits(bits, utf8[i], 8);
            AppendBits(bits, 0, Math.Min(4, 44 * 8 - bits.Count));
            while ((bits.Count & 7) != 0) bits.Add(0);
            int padIdx = 0;
            while (bits.Count < 44 * 8)
            {
                AppendBits(bits, (padIdx & 1) == 0 ? 0xEC : 0x11, 8);
                padIdx++;
            }

            byte[] dataCw = new byte[44];
            for (int i = 0; i < 44; i++)
            {
                int b = 0;
                for (int k = 0; k < 8; k++) b = (b << 1) | bits[i * 8 + k];
                dataCw[i] = (byte)b;
            }
            byte[] ecCw = ComputeRsEc(dataCw, 26);
            byte[] allCw = new byte[70];
            Array.Copy(dataCw, 0, allCw, 0, 44);
            Array.Copy(ecCw, 0, allCw, 44, 26);

            bool[,] func = BuildFunctionMask(dim, version);
            bool[,] grid = new bool[dim, dim];
            PlaceFinder(grid, 0, 0);
            PlaceFinder(grid, 0, dim - 7);
            PlaceFinder(grid, dim - 7, 0);
            for (int i = 8; i < dim - 8; i++) grid[6, i] = grid[i, 6] = ((i & 1) == 0);
            grid[dim - 8, 8] = true;
            PlaceAlignment(grid, 22, 22);

            // Place data with mask pattern 0
            int bitPos = 0;
            bool up = true;
            for (int col = dim - 1; col > 0; col -= 2)
            {
                if (col == 6) col--;
                for (int step = 0; step < dim; step++)
                {
                    int r = up ? (dim - 1 - step) : step;
                    for (int dc = 0; dc < 2; dc++)
                    {
                        int c = col - dc;
                        if (func[r, c]) continue;
                        bool dBit = bitPos < allCw.Length * 8 && ((allCw[bitPos >> 3] >> (7 - (bitPos & 7))) & 1) != 0;
                        bitPos++;
                        grid[r, c] = dBit ^ IsMaskDark(0, r, c);
                    }
                }
                up = !up;
            }

            // Write Format Info for M (0) + mask 0 -> 0x5412
            int fmtWord = 0x5412;
            for (int i = 0; i <= 5; i++) grid[i, 8] = ((fmtWord >> (14 - i)) & 1) != 0;
            grid[7, 8] = ((fmtWord >> 8) & 1) != 0;
            grid[8, 8] = ((fmtWord >> 7) & 1) != 0;
            grid[8, 7] = ((fmtWord >> 6) & 1) != 0;
            for (int j = 5; j >= 0; j--) grid[8, j] = ((fmtWord >> j) & 1) != 0;
            for (int j = 0; j < 8; j++) grid[8, dim - 1 - j] = ((fmtWord >> (14 - j)) & 1) != 0;
            for (int i = 0; i < 7; i++) grid[dim - 7 + i, 8] = ((fmtWord >> (6 - i)) & 1) != 0;

            int quiet = 4;
            int pxSize = (dim + quiet * 2) * scale;
            var bmp = new Bitmap(pxSize, pxSize);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                using (var br = new SolidBrush(Color.Black))
                {
                    for (int r = 0; r < dim; r++)
                    for (int c = 0; c < dim; c++)
                        if (grid[r, c])
                            g.FillRectangle(br, (c + quiet) * scale, (r + quiet) * scale, scale, scale);
                }
            }
            return bmp;
        }

        private static void AppendBits(List<int> list, int val, int count)
        {
            for (int i = count - 1; i >= 0; i--) list.Add((val >> i) & 1);
        }

        private static byte[] ComputeRsEc(byte[] data, int nSym)
        {
            int[] gen = new int[] { 1 };
            for (int i = 0; i < nSym; i++)
            {
                int root = GfExp[i];
                int[] next = new int[gen.Length + 1];
                for (int j = 0; j < gen.Length; j++)
                {
                    next[j] ^= gen[j];
                    next[j + 1] ^= GfMul(gen[j], root);
                }
                gen = next;
            }
            int[] rem = new int[data.Length + nSym];
            for (int i = 0; i < data.Length; i++) rem[i] = data[i];
            for (int i = 0; i < data.Length; i++)
            {
                int coef = rem[i];
                if (coef != 0)
                    for (int j = 0; j < gen.Length; j++) rem[i + j] ^= GfMul(gen[j], coef);
            }
            byte[] ec = new byte[nSym];
            for (int i = 0; i < nSym; i++) ec[i] = (byte)rem[data.Length + i];
            return ec;
        }

        private static void PlaceFinder(bool[,] g, int r0, int c0)
        {
            for (int r = 0; r < 7; r++)
            for (int c = 0; c < 7; c++)
                g[r0 + r, c0 + c] = (r == 0 || r == 6 || c == 0 || c == 6 || (r >= 2 && r <= 4 && c >= 2 && c <= 4));
        }

        private static void PlaceAlignment(bool[,] g, int r0, int c0)
        {
            for (int r = -2; r <= 2; r++)
            for (int c = -2; c <= 2; c++)
                g[r0 + r, c0 + c] = (Math.Abs(r) == 2 || Math.Abs(c) == 2 || (r == 0 && c == 0));
        }
    }
}
