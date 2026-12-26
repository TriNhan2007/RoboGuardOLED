using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace RoboGuardOLED
{
    public class VisualAnalysisResult
    {
        public double OverallSkinRatio { get; set; }
        public double TexturedSkinTileRatio { get; set; }
        public double LargestContiguousSkinRatio { get; set; }
        public bool IsCorroborating18Plus { get; set; }
        public bool IsStandalone18Plus { get; set; }
    }

    public class DetectionResult
    {
        public bool IsDetected { get; set; }
        public bool IsImageDominant { get; set; }
        public bool IsSocialDistraction { get; set; }
        public string DetectionSource { get; set; }
        public string ReasonMasked { get; set; }
        public int TextScore { get; set; }
        public bool HasSafeContext { get; set; }
        public VisualAnalysisResult Visual { get; set; }
    }

    public class ContentDetector
    {
        private class Rule
        {
            public string RawPattern;
            public Regex CompiledRegex;
            public int Weight;
            public bool IsHardExplicit;
        }

        private readonly List<Rule> _rules = new List<Rule>();
        private readonly List<Regex> _safeContextPatterns = new List<Regex>();
        private readonly List<Rule> _deobfuscationRules = new List<Rule>();

        private static readonly Regex ObfuscatedTokenRegex =
            new Regex(@"(?<![a-z0-9])(?:[a-z0-9][\.\-_\s]){2,}[a-z0-9](?![a-z0-9])", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public ContentDetector()
        {
            string[] safeContexts = new string[]
            {
                "sex education", "sexual health", "reproductive health", "giao duc gioi tinh",
                "suc khoe sinh san", "y hoc", "benh vien", "bac si", "tu van suc khoe",
                "mayoclinic", "healthline", "webmd", "who.int", "wikipedia", "vinmec", "tamanh",
                "suckhoedoisong", "vnexpress", "tuoitre", "thanhnien", "dantri", "bbc news", "vietnamnet",
                "luat su", "phap luat", "bo luat hinh su", "to cao", "tin tuc", "thoi su",
                "lipstick", "son moi", "mau nude", "makeup", "trang diem", "eyeshadow",
                "foundation", "kem nen", "my pham", "skincare", "palette", "thoi trang",
                "shopee", "lazada", "tiki",
                "github", "stackoverflow", "visual studio", "vscode", "localhost", "127.0.0.1",
                "developer.mozilla", "documentation", "api reference", "powershell", "typescript",
                "age rating", "esrb", "pegi", "review phim", "official trailer", "steam", "imdb"
            };

            foreach (string ctx in safeContexts)
            {
                string norm = NormalizeText(ctx);
                if (!string.IsNullOrEmpty(norm))
                {
                    string pat = @"(?<![a-z0-9])" + Regex.Escape(norm).Replace("\\ ", @"[\s\-_\.]*") + @"(?![a-z0-9])";
                    _safeContextPatterns.Add(new Regex(pat, RegexOptions.CultureInvariant));
                }
            }

            string[] hardExplicitTerms = new string[]
            {
                "pornhub", "xvideos", "xnxx", "xhamster", "redtube", "youporn", "tube8",
                "spankbang", "eporner", "chaturbate", "stripchat", "bongacams", "cam4",
                "myfreecams", "livejasmin", "onlyfans", "fansly", "rule34", "nhentai",
                "hentaihaven", "hanime", "fakku", "e-hentai", "exhentai", "hitomi.la",
                "brazzers", "bangbros", "realitykings", "naughtyamerica", "tushy", "blacked",
                "javhd", "javmost", "missav", "supjav", "jable", "avgle", "porntrex", "hqporner",
                "vlxx", "xvideos98", "phimsex", "sextop1", "heovl", "thiendia", "xemsex",
                "gaigoivn", "checker69", "clip18", "anhsex", "truyensex", "nguoilontube",
                "phim18", "sexvn", "javhdpro", "xnxxviet", "sexviet",

                "porn", "porno", "pornography", "pornstar", "xxx", "nsfw", "hentai",
                "doujinshi", "ahegao", "bukkake", "blowjob", "handjob", "rimjob", "footjob",
                "deepthroat", "creampie", "cumshot", "gangbang", "threesome", "camgirl",
                "sex tape", "sextape", "sex video", "adult video", "adult film",
                "erotic video", "leaked nudes", "send nudes", "masturbate", "masturbation",
                "dildo", "fleshlight", "uncensored jav", "av idol", "escort service",
                "underboob", "upskirt", "cameltoe", "nsfw leak", "lewd pic", "hot nudes",

                "phim sex", "phim cap 3", "web sex", "web den", "trang web den",
                "anh sex", "anh khoa than", "anh nhay cam", "hinh nhay cam", "anh nong",
                "clip sex", "clip nong", "phim heo", "truyen sex", "truyen nguoi lon",
                "gai goi", "gai nganh", "dich vu nguoi lon", "chich nhau", "dit nhau", "du nhau",
                "thu dam", "khieu dam", "doi truy", "kich duc", "khoe hang", "lo hang",
                "sex viet", "sex khong che", "jav khong che", "link full khong che",
                "xem sex", "tim sex", "tim phim sex", "phim nguoi lon", "noi dung nguoi lon",
                "xem phim nguoi lon", "web 18+", "gai xinh khoe than", "bikini 18+"
            };

            string[] mediumTerms = new string[]
            {
                "sex", "nude", "nudes", "naked", "nudity", "erotic", "erotica", "fetish",
                "lingerie", "bikini", "cleavage", "ecchi", "milf", "bdsm", "femdom", "orgy", "striptease",
                "18+", "adults only", "mature content", "explicit content", "uncensored",
                "boobs", "tits", "nipples", "pussy", "dick", "cock", "penis", "vagina",
                "horny", "orgasm", "bondage", "jav", "sexy", "hot girl",
                "khoa than", "nong bong", "goi cam", "nhay cam", "canh nong",
                "lo clip", "hang nong", "cap 3", "khoe than", "khoe nguc", "khoe mong",
                "lam tinh", "nguoi lon", "phim 18+", "video 18+", "anh 18+"
            };

            foreach (string t in hardExplicitTerms) AddRule(t, 4, true, _rules);
            foreach (string t in mediumTerms) AddRule(t, 1, false, _rules);

            string[] deobfTargets = new string[]
            {
                "pornhub", "xvideos", "xnxx", "xhamster", "onlyfans", "hentai", "porn",
                "phimsex", "websex", "anhsex", "clipsex", "vlxx", "khieudam", "thudam"
            };
            foreach (string t in deobfTargets) AddRule(t, 4, true, _deobfuscationRules);
        }

        private static void AddRule(string term, int weight, bool isHard, List<Rule> targetList)
        {
            string norm = NormalizeText(term);
            if (string.IsNullOrEmpty(norm)) return;

            string pat = @"(?<![a-z0-9])" + Regex.Escape(norm).Replace("\\ ", @"[\s\-_\.]*") + @"(?![a-z0-9])";
            targetList.Add(new Rule
            {
                RawPattern = term,
                CompiledRegex = new Regex(pat, RegexOptions.CultureInvariant),
                Weight = weight,
                IsHardExplicit = isHard
            });
        }

        public DetectionResult Analyze(AppConfig config, ForegroundInfo fg, string ocrText, Bitmap screenshot)
        {
            var result = new DetectionResult
            {
                IsDetected = false, IsImageDominant = false, DetectionSource = "",
                ReasonMasked = "", TextScore = 0, HasSafeContext = false, Visual = new VisualAnalysisResult()
            };

            if (config == null) return result;
            if (ScreenInspector.IsRoboGuardCameraArena(fg) || IsWhitelisted(config, fg)) return result;

            string urlText = (config.EnableBrowserUrlCheck && fg != null) ? (fg.BrowserUrl ?? "") : "";
            string titleText = (fg != null) ? (fg.WindowTitle ?? "") : "";
            string fullOcr = config.EnableOcrFullScreen ? (ocrText ?? "") : "";

            bool isHighRisk = config.IsCurrentlyHighRiskTime(DateTime.Now) ||
                string.Equals(config.ActiveProfileMode, "DeepFocus", StringComparison.OrdinalIgnoreCase);

            // Check Entertainment Social Media distractions ONLY on browsers (unless RelaxSafe allows brief safe study/relax)
            if (!string.Equals(config.ActiveProfileMode, "RelaxSafe", StringComparison.OrdinalIgnoreCase) || isHighRisk)
            {
                string socialHit = EvaluateSocialMediaDistraction(config, fg, fullOcr);
                if (!string.IsNullOrEmpty(socialHit))
                {
                    result.IsDetected = true;
                    result.IsSocialDistraction = true;
                    result.DetectionSource = isHighRisk ? "Chặn MXH (Khung giờ nguy hiểm / Học sâu)" : "Chặn MXH giải trí gây xao nhãng";
                    result.ReasonMasked = socialHit;
                    return result;
                }
            }

            // Optional browser-level SafeSearch check on Google/Bing search URLs (without modifying Windows system files)
            if (config.EnforceSafeSearchUrl && fg != null && fg.IsBrowser && !string.IsNullOrEmpty(urlText))
            {
                string lowUrl = urlText.ToLowerInvariant();
                if ((lowUrl.Contains("google.com/search") || lowUrl.Contains("bing.com/search")) &&
                    (lowUrl.Contains("safe=off") || lowUrl.Contains("adlt=off")))
                {
                    result.IsDetected = true;
                    result.DetectionSource = "SafeSearch bị tắt (safe=off)";
                    result.ReasonMasked = "safe=off";
                    return result;
                }
            }

            string combinedNorm = NormalizeText(urlText + " " + titleText + " " + fullOcr);
            bool safeContext = HasSafeContextMarker(combinedNorm);
            result.HasSafeContext = safeContext;

            int hardScore = 0;
            int mediumScore = 0;
            var sources = new List<string>();
            var matchedReasons = new List<string>();

            EvaluateField(urlText, "Thanh địa chỉ / Tìm kiếm", config.CustomBlockedKeywords, safeContext,
                ref hardScore, ref mediumScore, sources, matchedReasons);

            EvaluateField(titleText, "Tiêu đề cửa sổ / Tab", config.CustomBlockedKeywords, safeContext,
                ref hardScore, ref mediumScore, sources, matchedReasons);

            EvaluateField(fullOcr, "Quét chữ toàn màn hình (OCR)", config.CustomBlockedKeywords, safeContext,
                ref hardScore, ref mediumScore, sources, matchedReasons);

            result.TextScore = hardScore + mediumScore;

            if (hardScore >= 4)
            {
                result.IsDetected = true;
                result.DetectionSource = string.Join(" + ", sources);
                result.ReasonMasked = matchedReasons.Count > 0 ? string.Join(", ", matchedReasons) : "explicit-text";
                return result;
            }

            if (config.EnableVisual18PlusCheck && screenshot != null)
            {
                bool strictVisual = config.GetImageSensitivity() == ImageSensitivityMode.Strict || isHighRisk;
                double deltaRisk = isHighRisk ? 0.03 : 0.0;
                double effCorr = Math.Max(0.11, (strictVisual ? Math.Min(config.VisualCorroborationThreshold, 0.16) : config.VisualCorroborationThreshold) - deltaRisk);
                double effStand = Math.Max(0.22, (strictVisual ? Math.Min(config.VisualStandaloneThreshold, 0.30) : config.VisualStandaloneThreshold) - deltaRisk);

                VisualAnalysisResult vis = AnalyzeVisual18Plus(screenshot, effCorr, effStand, strictVisual);
                result.Visual = vis;

                if (mediumScore >= 1 && vis.IsCorroborating18Plus)
                {
                    result.IsDetected = true;
                    result.IsImageDominant = true;
                    sources.Add(string.Format("Xác nhận ảnh nhạy cảm ({0:P0})", vis.TexturedSkinTileRatio));
                    result.DetectionSource = string.Join(" + ", sources);
                    result.ReasonMasked = matchedReasons.Count > 0 ? string.Join(", ", matchedReasons) : "text+image-sensitive";
                    return result;
                }

                bool allowVisualStandalone = !safeContext && !ScreenInspector.IsProtectedWorkWindow(fg);
                if (allowVisualStandalone && vis.IsStandalone18Plus)
                {
                    result.IsDetected = true;
                    result.IsImageDominant = true;
                    double pct = Math.Max(vis.LargestContiguousSkinRatio, vis.TexturedSkinTileRatio);
                    result.DetectionSource = string.Format("Quét ảnh nhạy cảm toàn màn hình ({0:P0})", pct);
                    result.ReasonMasked = "sensitive-image";
                    return result;
                }
            }

            if (!safeContext && mediumScore >= 3)
            {
                result.IsDetected = true;
                result.DetectionSource = string.Join(" + ", sources);
                result.ReasonMasked = string.Join(", ", matchedReasons);
                return result;
            }

            return result;
        }

        private void EvaluateField(
            string rawField, string fieldLabel, List<string> customKeywords, bool safeContext,
            ref int hardScore, ref int mediumScore, List<string> sources, List<string> matchedReasons)
        {
            if (string.IsNullOrWhiteSpace(rawField)) return;
            string norm = NormalizeText(rawField);
            bool fieldMatched = false;

            for (int i = 0; i < _rules.Count; i++)
            {
                Rule rule = _rules[i];
                if (safeContext && !rule.IsHardExplicit) continue;
                if (rule.CompiledRegex.IsMatch(norm))
                {
                    if (rule.IsHardExplicit) hardScore += rule.Weight;
                    else mediumScore += rule.Weight;
                    fieldMatched = true;
                    string masked = MaskWord(rule.RawPattern);
                    if (!matchedReasons.Contains(masked)) matchedReasons.Add(masked);
                    if (hardScore >= 4) break;
                }
            }

            if (hardScore < 4)
            {
                MatchCollection obfMatches = ObfuscatedTokenRegex.Matches(norm);
                for (int m = 0; m < obfMatches.Count; m++)
                {
                    string collapsed = obfMatches[m].Value.Replace(".", "").Replace("-", "").Replace("_", "").Replace(" ", "");
                    if (collapsed.Length < 4) continue;
                    for (int r = 0; r < _deobfuscationRules.Count; r++)
                    {
                        if (_deobfuscationRules[r].CompiledRegex.IsMatch(collapsed))
                        {
                            hardScore += 4;
                            fieldMatched = true;
                            string masked = MaskWord(_deobfuscationRules[r].RawPattern);
                            if (!matchedReasons.Contains(masked)) matchedReasons.Add(masked);
                            break;
                        }
                    }
                    if (hardScore >= 4) break;
                }
            }

            if (customKeywords != null)
            {
                for (int i = 0; i < customKeywords.Count; i++)
                {
                    string kw = customKeywords[i];
                    if (string.IsNullOrWhiteSpace(kw)) continue;
                    string normKw = NormalizeText(kw.Trim());
                    if (string.IsNullOrEmpty(normKw)) continue;
                    string pat = @"(?<![a-z0-9])" + Regex.Escape(normKw).Replace("\\ ", @"[\s\-_\.]*") + @"(?![a-z0-9])";
                    if (Regex.IsMatch(norm, pat, RegexOptions.CultureInvariant))
                    {
                        hardScore += 4;
                        fieldMatched = true;
                        string masked = MaskWord(kw.Trim());
                        if (!matchedReasons.Contains(masked)) matchedReasons.Add(masked);
                    }
                }
            }

            if (fieldMatched && !sources.Contains(fieldLabel)) sources.Add(fieldLabel);
        }

        private static string EvaluateSocialMediaDistraction(AppConfig config, ForegroundInfo fg, string ocrText)
        {
            if (config == null || !config.BlockSocialMediaDistractions || fg == null || !fg.IsBrowser)
                return null;

            string url = StripInvisibleChars((fg.BrowserUrl ?? "").Trim()).ToLowerInvariant();
            string title = StripInvisibleChars((fg.WindowTitle ?? "").Trim()).ToLowerInvariant();
            string ocrLower = StripInvisibleChars((ocrText ?? "").Trim()).ToLowerInvariant();

            // Exclude developer / studio / work creator tools & ssyoutube download helper
            if (url.Contains("developers.facebook.com") || url.Contains("business.facebook.com") ||
                url.Contains("studio.youtube.com") || url.Contains("developers.instagram.com") ||
                url.Contains("ssyoutube.com") || url.Contains("savefrom.net") ||
                title.Contains("youtube studio") || title.Contains("meta for developers") ||
                title.Contains("ssyoutube") || title.Contains("savefrom"))
                return null;

            string[] socialDomains = new string[]
            {
                "youtube.com", "youtu.be", "facebook.com", "fb.com", "fb.watch",
                "tiktok.com", "instagram.com", "instagr.am", "threads.net", "threads.com",
                "x.com", "twitter.com", "reddit.com", "twitch.tv", "9gag.com",
                "bilibili.com", "douyin.com", "pinterest.com", "snapchat.com"
            };

            if (!string.IsNullOrEmpty(url))
            {
                for (int i = 0; i < socialDomains.Length; i++)
                {
                    string dom = socialDomains[i];
                    if (Regex.IsMatch(url, @"(^|https?://|www\.|m\.|l\.|\.)" + Regex.Escape(dom) + @"(/|$|\?|#)", RegexOptions.CultureInvariant))
                    {
                        return dom;
                    }
                }
            }

            // Catch social media domains visible in address bar / UI via OCR even if UIA fails
            if (!string.IsNullOrEmpty(ocrLower))
            {
                for (int i = 0; i < socialDomains.Length; i++)
                {
                    string dom = socialDomains[i];
                    if (dom == "x.com") continue; // avoid accidental short OCR match for x.com unless slash present
                    if (Regex.IsMatch(ocrLower, @"(?<![a-z0-9])(https?://|www\.|m\.)?" + Regex.Escape(dom) + @"(?![a-z0-9])", RegexOptions.CultureInvariant))
                    {
                        if (!ocrLower.Contains("studio.youtube.com") && !ocrLower.Contains("developers.facebook.com"))
                            return dom;
                    }
                }
                if (Regex.IsMatch(ocrLower, @"(https?://|www\.)?x\.com/", RegexOptions.CultureInvariant))
                    return "x.com";
            }

            // Clean leading unread counters "(20+) " and trailing browser/profile suffixes
            string cleanTitle = Regex.Replace(title, @"^\(\d+\+?\)\s*", "", RegexOptions.CultureInvariant);
            cleanTitle = Regex.Replace(
                cleanTitle,
                @"\s*[-–—]\s*((personal|work|profile\s*\d+|inprivate|incognito|ẩn danh)\s*[-–—]\s*)?(google chrome|microsoft\s*edge|cốc cốc|coc coc|brave|mozilla firefox|opera(\s*gx)?|vivaldi).*$",
                "",
                RegexOptions.CultureInvariant).Trim();

            if (!string.IsNullOrEmpty(cleanTitle))
            {
                string[] platforms = new string[]
                {
                    "youtube", "facebook", "instagram", "tiktok", "threads", "twitch", "9gag", "reddit", "pinterest"
                };
                for (int i = 0; i < platforms.Length; i++)
                {
                    string p = platforms[i];
                    if (cleanTitle == p ||
                        cleanTitle.StartsWith(p + " - ", StringComparison.Ordinal) ||
                        cleanTitle.StartsWith(p + " | ", StringComparison.Ordinal) ||
                        cleanTitle.StartsWith(p + " • ", StringComparison.Ordinal) ||
                        cleanTitle.EndsWith(" - " + p, StringComparison.Ordinal) ||
                        cleanTitle.EndsWith(" | " + p, StringComparison.Ordinal) ||
                        cleanTitle.EndsWith(" • " + p, StringComparison.Ordinal))
                    {
                        return p;
                    }
                }
                if (cleanTitle.EndsWith(" / x", StringComparison.Ordinal) ||
                    cleanTitle.Contains("instagram photos and videos") ||
                    cleanTitle.Contains("on instagram:") ||
                    cleanTitle.Contains("trên instagram:") ||
                    cleanTitle.Contains("youtube shorts") ||
                    cleanTitle.Contains("facebook watch") ||
                    cleanTitle.Contains("facebook reels"))
                {
                    return "social-media";
                }
            }

            return null;
        }

        private static string StripInvisibleChars(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\u200B", "").Replace("\u200C", "").Replace("\u200D", "").Replace("\uFEFF", "");
        }

        private bool HasSafeContextMarker(string normalizedText)
        {
            if (string.IsNullOrEmpty(normalizedText)) return false;
            for (int i = 0; i < _safeContextPatterns.Count; i++)
                if (_safeContextPatterns[i].IsMatch(normalizedText)) return true;
            return false;
        }

        private static bool IsWhitelisted(AppConfig config, ForegroundInfo fg)
        {
            if (fg == null || config.WhitelistedDomainsOrTitles == null || config.WhitelistedDomainsOrTitles.Count == 0)
                return false;

            string title = (fg.WindowTitle ?? "").ToLowerInvariant();
            string url = (fg.BrowserUrl ?? "").ToLowerInvariant();

            for (int i = 0; i < config.WhitelistedDomainsOrTitles.Count; i++)
            {
                string entry = config.WhitelistedDomainsOrTitles[i];
                if (string.IsNullOrWhiteSpace(entry)) continue;
                string w = entry.Trim().ToLowerInvariant();
                if ((!string.IsNullOrEmpty(url) && url.Contains(w)) ||
                    (!string.IsNullOrEmpty(title) && title.Contains(w)))
                    return true;
            }
            return false;
        }

        public static VisualAnalysisResult AnalyzeVisual18Plus(
            Bitmap bmp, double corroborationThreshold, double standaloneThreshold, bool strictGalleryMode = true)
        {
            var res = new VisualAnalysisResult();
            if (bmp == null || bmp.Width < 160 || bmp.Height < 120) return res;

            const int gridCols = 16;
            const int gridRows = 9;
            const int totalTiles = gridCols * gridRows;

            int startX = (int)(bmp.Width * 0.04);
            int endX = (int)(bmp.Width * 0.96);
            int startY = (int)(bmp.Height * 0.10);
            int endY = (int)(bmp.Height * 0.94);

            int viewW = Math.Max(gridCols, endX - startX);
            int viewH = Math.Max(gridRows, endY - startY);
            int tileW = viewW / gridCols;
            int tileH = viewH / gridRows;
            int step = Math.Max(4, Math.Min(tileW, tileH) / 6);

            bool[,] activeSkinTile = new bool[gridRows, gridCols];
            long totalSkinPixels = 0;
            long totalSamples = 0;
            int texturedSkinTiles = 0;

            BitmapData data = null;
            try
            {
                data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                int rowByteWidth = bmp.Width * 4;
                byte[] rowBuf = new byte[rowByteWidth];

                int[,] tileSkin = new int[gridRows, gridCols];
                int[,] tileSamples = new int[gridRows, gridCols];
                int[,] tileMinY = new int[gridRows, gridCols];
                int[,] tileMaxY = new int[gridRows, gridCols];
                int globalSkinMinY = 255;
                int globalSkinMaxY = 0;

                for (int r = 0; r < gridRows; r++)
                    for (int c = 0; c < gridCols; c++)
                        tileMinY[r, c] = 255;

                for (int y = startY; y < endY; y += step)
                {
                    int tr = Math.Min(gridRows - 1, (y - startY) / Math.Max(1, tileH));
                    IntPtr rowPtr = IntPtr.Add(data.Scan0, y * stride);
                    Marshal.Copy(rowPtr, rowBuf, 0, rowByteWidth);

                    for (int x = startX; x < endX; x += step)
                    {
                        int tc = Math.Min(gridCols - 1, (x - startX) / Math.Max(1, tileW));
                        int idx = x * 4;
                        byte b = rowBuf[idx];
                        byte g = rowBuf[idx + 1];
                        byte rVal = rowBuf[idx + 2];

                        int luma = (int)(0.299 * rVal + 0.587 * g + 0.114 * b);
                        if (luma < tileMinY[tr, tc]) tileMinY[tr, tc] = luma;
                        if (luma > tileMaxY[tr, tc]) tileMaxY[tr, tc] = luma;

                        tileSamples[tr, tc]++;
                        totalSamples++;

                        if (IsPhotographicSkinPixel(rVal, g, b, luma))
                        {
                            tileSkin[tr, tc]++;
                            totalSkinPixels++;
                            if (luma < globalSkinMinY) globalSkinMinY = luma;
                            if (luma > globalSkinMaxY) globalSkinMaxY = luma;
                        }
                    }
                }

                int globalSkinSpread = (globalSkinMaxY > globalSkinMinY) ? (globalSkinMaxY - globalSkinMinY) : 0;

                for (int r = 0; r < gridRows; r++)
                {
                    for (int c = 0; c < gridCols; c++)
                    {
                        int samples = tileSamples[r, c];
                        if (samples == 0) continue;

                        double ratio = (double)tileSkin[r, c] / samples;
                        int lumaRange = tileMaxY[r, c] - tileMinY[r, c];

                        if (ratio >= 0.36 && lumaRange >= 3 && globalSkinSpread >= 12)
                        {
                            activeSkinTile[r, c] = true;
                            texturedSkinTiles++;
                        }
                    }
                }
            }
            catch { return res; }
            finally { if (data != null) bmp.UnlockBits(data); }

            int maxComponent = 0;
            bool[,] visited = new bool[gridRows, gridCols];
            int[] dr = new int[] { -1, 1, 0, 0 };
            int[] dc = new int[] { 0, 0, -1, 1 };

            for (int r = 0; r < gridRows; r++)
            {
                for (int c = 0; c < gridCols; c++)
                {
                    if (activeSkinTile[r, c] && !visited[r, c])
                    {
                        int compSize = 0;
                        var q = new Queue<int>();
                        q.Enqueue(r * gridCols + c);
                        visited[r, c] = true;

                        while (q.Count > 0)
                        {
                            int cur = q.Dequeue();
                            int cr = cur / gridCols;
                            int cc = cur % gridCols;
                            compSize++;

                            for (int d = 0; d < 4; d++)
                            {
                                int nr = cr + dr[d];
                                int nc = cc + dc[d];
                                if (nr >= 0 && nr < gridRows && nc >= 0 && nc < gridCols &&
                                    activeSkinTile[nr, nc] && !visited[nr, nc])
                                {
                                    visited[nr, nc] = true;
                                    q.Enqueue(nr * gridCols + nc);
                                }
                            }
                        }
                        if (compSize > maxComponent) maxComponent = compSize;
                    }
                }
            }

            res.OverallSkinRatio = totalSamples > 0 ? (double)totalSkinPixels / totalSamples : 0;
            res.TexturedSkinTileRatio = (double)texturedSkinTiles / totalTiles;
            res.LargestContiguousSkinRatio = (double)maxComponent / totalTiles;

            res.IsCorroborating18Plus = res.TexturedSkinTileRatio >= corroborationThreshold;
            res.IsStandalone18Plus =
                (res.LargestContiguousSkinRatio >= standaloneThreshold && res.TexturedSkinTileRatio >= standaloneThreshold) ||
                (strictGalleryMode && res.TexturedSkinTileRatio >= standaloneThreshold + 0.04);

            return res;
        }

        private static bool IsPhotographicSkinPixel(byte r, byte g, byte b, int luma)
        {
            if (luma <= 65 || luma >= 245) return false;
            if (!(r > 95 && g > 40 && b > 20)) return false;

            int max = Math.Max(r, Math.Max(g, b));
            int min = Math.Min(r, Math.Min(g, b));
            if (max - min <= 15) return false;
            if (Math.Abs(r - g) <= 15) return false;
            if (!(r > g && r > b)) return false;

            double cb = 128.0 - 0.168736 * r - 0.331264 * g + 0.5 * b;
            double cr = 128.0 + 0.5 * r - 0.418688 * g - 0.081312 * b;

            return cb >= 77 && cb <= 127 && cr >= 133 && cr <= 173;
        }

        public static string NormalizeText(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string lower = input.ToLowerInvariant().Replace('đ', 'd');
            string decomposed = lower.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);

            for (int i = 0; i < decomposed.Length; i++)
            {
                char c = decomposed[i];
                var cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat != UnicodeCategory.NonSpacingMark)
                {
                    if (c == '/' || c == '?' || c == '&' || c == '=' || c == '_' || c == '+' || c == '|')
                        sb.Append(' ');
                    else
                        sb.Append(c);
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string MaskWord(string word)
        {
            if (string.IsNullOrEmpty(word)) return "***";
            string trimmed = word.Trim();
            if (trimmed.Length <= 2) return "**";
            if (trimmed.Length <= 4) return trimmed[0] + "**" + trimmed[trimmed.Length - 1];
            return trimmed.Substring(0, 2) + "***" + trimmed.Substring(trimmed.Length - 1);
        }
    }
}
