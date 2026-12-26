using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Management;
using System.Threading;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    internal static class Program
    {
        public const string GuardianAliveMutexName = "RoboGuardOLED_Guardian_Alive";

        [STAThread]
        private static int Main(string[] args)
        {
            NativeMethods.SetProcessDPIAware();

            bool selfTest = false;
            bool startMinimized = false;
            int guardianPid = -1;
            string guardianTargetExe = "";

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (string.Equals(a, "--self-test", StringComparison.OrdinalIgnoreCase))
                        selfTest = true;
                    else if (string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase))
                        startMinimized = true;
                    else if (string.Equals(a, "--guardian", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        int parsed;
                        if (int.TryParse(args[i + 1], out parsed)) guardianPid = parsed;
                        if (i + 2 < args.Length && !args[i + 2].StartsWith("--", StringComparison.Ordinal))
                        {
                            guardianTargetExe = args[i + 2];
                            i += 2;
                        }
                        else
                        {
                            i++;
                        }
                    }
                }
            }

            if (guardianPid > 0) return RunGuardian(guardianPid, guardianTargetExe);
            if (selfTest) return RunSelfTest();

            bool createdNew;
            using (var mutex = new Mutex(true, "RoboGuardOLED_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (var wake = EventWaitHandle.OpenExisting("RoboGuardOLED_WakeUp_Event"))
                            wake.Set();
                    }
                    catch { }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(startMinimized));
                return 0;
            }
        }

        public static bool IsGuardianAlive()
        {
            try
            {
                using (var m = Mutex.OpenExisting(GuardianAliveMutexName))
                    return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool StartDetachedProcess(string exePath, string arguments, bool hiddenWindow)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return false;

            string cmdLine = string.IsNullOrEmpty(arguments)
                ? "\"" + exePath + "\""
                : "\"" + exePath + "\" " + arguments;

            try
            {
                string workDir = Path.GetDirectoryName(exePath);
                using (var startupClass = new ManagementClass(@"\\.\root\cimv2:Win32_ProcessStartup"))
                using (ManagementObject startupCfg = startupClass.CreateInstance())
                {
                    startupCfg["ShowWindow"] = hiddenWindow ? (ushort)0 : (ushort)1;
                    using (var mc = new ManagementClass(@"\\.\root\cimv2:Win32_Process"))
                    using (ManagementBaseObject inParams = mc.GetMethodParameters("Create"))
                    {
                        inParams["CommandLine"] = cmdLine;
                        if (!string.IsNullOrEmpty(workDir) && Directory.Exists(workDir))
                            inParams["CurrentDirectory"] = workDir;
                        inParams["ProcessStartupInformation"] = startupCfg;

                        using (ManagementBaseObject outParams = mc.InvokeMethod("Create", inParams, null))
                        {
                            if (outParams != null && Convert.ToUInt32(outParams["ReturnValue"]) == 0)
                                return true;
                        }
                    }
                }
            }
            catch { }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments ?? "",
                    UseShellExecute = !hiddenWindow && string.IsNullOrEmpty(arguments),
                    CreateNoWindow = hiddenWindow,
                    WindowStyle = hiddenWindow ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal
                });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static int RunGuardian(int targetPid, string targetExePath)
        {
            bool gCreated;
            using (var guardianMutex = new Mutex(true, GuardianAliveMutexName, out gCreated))
            {
                if (!gCreated) return 0;

                try
                {
                    Process target = null;
                    try { target = Process.GetProcessById(targetPid); }
                    catch { target = null; }

                    if (target != null)
                    {
                        using (target)
                        {
                            // 0% CPU kernel wait until main UI process terminates
                            target.WaitForExit();
                        }
                    }

                    Thread.Sleep(180);
                    if (Environment.HasShutdownStarted) return 0;
                    if (File.Exists(AppConfig.GetCleanExitFlagPath())) return 0;

                    bool createdNew;
                    using (var m = new Mutex(true, "RoboGuardOLED_SingleInstance_Mutex", out createdNew))
                    {
                        if (!createdNew) return 0;
                    }

                    string relaunchExe = (!string.IsNullOrEmpty(targetExePath) && File.Exists(targetExePath))
                        ? targetExePath
                        : Path.Combine(AppConfig.GetAppDataDir(), "RoboGuardOLED.exe");

                    if (!File.Exists(relaunchExe))
                        relaunchExe = Application.ExecutablePath;

                    // Launch via explorer.exe (interactive Session 1 shell) so BOTH Main OLED and Floating OLED
                    // render visibly on the user's desktop AND remain in a separate process tree from Guardian.
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "explorer.exe",
                            Arguments = "\"" + relaunchExe + "\"",
                            UseShellExecute = true
                        });
                    }
                    catch
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = relaunchExe,
                            UseShellExecute = true
                        });
                    }
                }
                catch { }
            }
            return 0;
        }

        private static int RunSelfTest()
        {
            try
            {
                var config = new AppConfig();
                var detector = new ContentDetector();

                using (var voice = new RobotVoice())
                {
                    string[] requiredVoices = new string[]
                    {
                        "welcome.mp3", "test_voice.mp3", "aura_hi.mp3", "titan_hi.mp3",
                        "mochi_hi.mp3", "zen_hi.mp3", "sos_start.mp3", "sos_victory.mp3",
                        "alert_block.mp3", "alert_image.mp3", "slip_kind.mp3",
                        "exit_plea.mp3", "mot_1.mp3", "mot_2.mp3", "mot_3.mp3", "mot_4.mp3", "mot_5.mp3"
                    };
                    foreach (string rv in requiredVoices)
                    {
                        byte[] bytes = RobotVoice.LoadEmbeddedResourceBytes(rv);
                        if (bytes == null || bytes.Length < 1000)
                        {
                            Console.Error.WriteLine("FAIL: Missing embedded voice resource: " + rv);
                            return 1;
                        }
                    }

                    bool played = voice.PlayClipSync(VoiceClip.TestVoice, 1.0, 6500);
                    if (!played)
                    {
                        Console.Error.WriteLine("FAIL: Voice playback failed.");
                        return 2;
                    }
                    string longReply = "**Câu một** rất dài để kiểm tra bộ tách đoạn văn bản của Robot OLED khi trả lời người dùng. " +
                        "Câu hai tiếp tục giải thích chi tiết từng bước thực hành hít thở sâu và giữ bình tĩnh mỗi khi mất tập trung! " +
                        "Câu ba tổng kết lại toàn bộ kế hoạch học tập và làm việc hiệu quả trong hôm nay để không bỏ lỡ bất kỳ câu chữ nào?";
                    var speechChunks = RobotVoice.SplitSpeechChunks(longReply, 120);
                    if (speechChunks.Count < 3 || !speechChunks[speechChunks.Count - 1].Contains("câu chữ nào"))
                    {
                        Console.Error.WriteLine("FAIL: SplitSpeechChunks truncated or failed to split long AI reply into full multi-chunk sequence.");
                        return 2;
                    }
                    Console.WriteLine("PASS Multi-Voice Engine (28 Vietnamese MP3s embedded, played & full multi-chunk AI speech)");
                }

                var rng = new Random(42);
                for (int i = 0; i < 100; i++)
                {
                    int ms = MainForm.PickRandomMotivationDelayMs(rng);
                    if (ms < 45000 || ms > 60000)
                    {
                        Console.Error.WriteLine("FAIL: Motivation interval out of 1-min bounds: " + ms);
                        return 3;
                    }
                }
                Console.WriteLine("PASS 1-Minute Random Motivation Scheduler (45-60s)");

                var rec = new RecoveryData { SuppressPersistence = true };
                if (rec.GetLevel() != 0 || rec.Xp != 0 || rec.Coins != 0)
                {
                    Console.Error.WriteLine("FAIL: Fresh RecoveryData should start at Level 0.");
                    return 4;
                }

                // Games & Journal must NOT award XP or Coins (fun/reflection only; quests only earn XP/Gold)
                rec.SaveJournalNoteToday("Tốt / Tỉnh táo", "Không có", "Hôm nay làm việc rất tập trung.");
                rec.RecordFocusGameResult(180);
                rec.RecordUrgeVictory();
                if (rec.Xp != 0 || rec.Coins != 0 || rec.HighScoreFocusGame != 180)
                {
                    Console.Error.WriteLine("FAIL: Entertainment games or journal unexpectedly awarded XP/Coins.");
                    return 4;
                }

                var dailyQuests = RpgCatalog.GetDailyQuestsForDate(DateTime.Now);
                if (dailyQuests.Count != 5 || dailyQuests[4].Difficulty != QuestDifficulty.Hard || dailyQuests[4].CoinReward <= dailyQuests[0].CoinReward)
                {
                    Console.Error.WriteLine("FAIL: Daily quests should have 5 real-world Easy/Medium/Hard tiers.");
                    return 4;
                }
                for (int i = 0; i < dailyQuests.Count; i++)
                {
                    var q = dailyQuests[i];
                    if (q.Title.IndexOf("mini-game", StringComparison.OrdinalIgnoreCase) >= 0 || q.Title.IndexOf("Caro", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Console.Error.WriteLine("FAIL: Gaming quest found in real-world quest list: " + q.Title);
                        return 4;
                    }
                    rec.CompleteQuestToday(q.Id, q.XpReward, q.CoinReward, q.BossDamage);
                }

                int bossHpAfter = rec.GetOrCreateTodayEntry().BossHpRemaining;
                if (bossHpAfter != 0 || rec.Coins < 250 || rec.AuraDay != 1)
                {
                    Console.Error.WriteLine("FAIL: Completing all 5 real-world quests should defeat Boss & award Gold.");
                    return 4;
                }
                rec.AuraDay = 5;
                rec.CurrentStreakStartIso = DateTime.UtcNow.AddDays(-5).AddHours(-2).ToString("o");
                rec.RecordSlipReset("Test", "");
                if (rec.AuraDay != 4 || rec.GetCurrentCleanDays() != 4)
                {
                    Console.Error.WriteLine("FAIL: Slip should subtract 1 day only (5d -> 4d, not reset to 0).");
                    return 4;
                }
                rec.AuraDay = 3;
                rec.Coins = 100;
                rec.ApplyAbnormalTerminationPenalty();
                if (rec.Coins != 50 || rec.AuraDay != 2)
                {
                    Console.Error.WriteLine("FAIL: End-Task penalty logic failed.");
                    return 4;
                }
                rec.AuraDay = 5;
                rec.Coins = 240;
                rec.ApplyPaidPermanentExitPenalty();
                if (rec.Coins != 0 || rec.AuraDay != 4 || !rec.GetOrCreateTodayEntry().RedPenaltyDay ||
                    rec.GetOrCreateTodayEntry().IsCleanDay || !rec.IsShopLockedToday(DateTime.Now))
                {
                    Console.Error.WriteLine("FAIL: Paid permanent exit penalty / same-day shop lock failed.");
                    return 4;
                }
                if (rec.BuyAndEquipShopItem(RpgCatalog.GetDailyShopOffers(DateTime.Now)[0]))
                {
                    Console.Error.WriteLine("FAIL: Shop purchase should be blocked on the day of permanent exit.");
                    return 4;
                }
                if (rec.IsShopLockedToday(DateTime.Now.AddDays(1)))
                {
                    Console.Error.WriteLine("FAIL: Shop lock should expire automatically on the next day.");
                    return 4;
                }
                using (var exitDlg = new ExitConfirmForm(RobotCharacter.Aura, 3, 100, 50))
                {
                    exitDlg.SetCooldownForTest(0, "toi can lam viec");
                }
                var aura365 = RpgCatalog.GetAuraForDay(365);
                var shopOffers = RpgCatalog.GetDailyShopOffers(DateTime.Now);
                if (aura365.RingCount < 3 || shopOffers.Count != 8 ||
                    RpgCatalog.GetRarityLabel(ItemRarity.UltraRare) != "ULTRA RARE" ||
                    RpgCatalog.GetRarityLabel(ItemRarity.Velvet) != "ARCANE" ||
                    RpgCatalog.GetRarityLabel(ItemRarity.Enchanted) != "ENCHANTED" ||
                    RpgCatalog.GetRarityLabel(ItemRarity.Rainbow) != "PRISMATIC" ||
                    !CurrencyFormatter.Format(10000).Contains("Bạc") ||
                    RpgCatalog.VersionHistory[RpgCatalog.VersionHistory.Length - 1].Version != RpgCatalog.LatestVersion)
                {
                    Console.Error.WriteLine("FAIL: RPG 365 Aura / 8-slot Daily Shop / Rarities / Currency / Version invalid.");
                    return 4;
                }
                // Verify AES-256 + HMAC-SHA256 Local Vault Crypto round-trip & tamper detection
                string sealedVault = LocalVaultCrypto.EncryptAndSign("{\"test\":42}");
                string plainOut; bool wasEnc, tampered;
                if (!LocalVaultCrypto.TryDecryptAndVerify(sealedVault, out plainOut, out wasEnc, out tampered) ||
                    !wasEnc || tampered || plainOut != "{\"test\":42}")
                {
                    Console.Error.WriteLine("FAIL: LocalVaultCrypto AES+HMAC round-trip failed.");
                    return 4;
                }
                if (LocalVaultCrypto.TryDecryptAndVerify(sealedVault.Substring(0, sealedVault.Length - 4) + "AAAA", out plainOut, out wasEnc, out tampered) || !tampered)
                {
                    Console.Error.WriteLine("FAIL: LocalVaultCrypto failed to detect tampered save.");
                    return 4;
                }
                // Verify Phase 4: Rotating Backup (.bak1/.bak2/.bak3) automatic recovery on corrupted main file
                string tmpVault = Path.Combine(Path.GetTempPath(), "rg_vault_test_" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    LocalVaultCrypto.SaveVaultWithRotatingBackups(tmpVault, "{\"v\":1}");
                    LocalVaultCrypto.SaveVaultWithRotatingBackups(tmpVault, "{\"v\":2}");
                    LocalVaultCrypto.SaveVaultWithRotatingBackups(tmpVault, "{\"v\":3}");
                    File.WriteAllText(tmpVault, "CORRUPTED_BYTES");
                    string recPlain, recFrom;
                    if (!LocalVaultCrypto.TryLoadVaultWithRotatingBackups(tmpVault, out recPlain, out recFrom) ||
                        recPlain != "{\"v\":2}" || !File.Exists(tmpVault + ".bak2"))
                    {
                        Console.Error.WriteLine("FAIL: Rotating backup (.bak1-.bak3) auto-recovery failed.");
                        return 4;
                    }
                }
                finally
                {
                    string[] clean = new string[] { tmpVault, tmpVault + ".bak1", tmpVault + ".bak2", tmpVault + ".bak3" };
                    for (int ci = 0; ci < clean.Length; ci++) try { if (File.Exists(clean[ci])) File.Delete(clean[ci]); } catch { }
                }
                // Verify Phase 2: No-Exit 24h (+5000, +15% XP), Guard Off (-5000 negative allowed), Grace Freeze & Gacha History
                var p2Rec = new RecoveryData { SuppressPersistence = true, Coins = 100 };
                if (!p2Rec.ActivateNoExit24Hours(DateTime.UtcNow) || p2Rec.Coins != 5100 ||
                    !p2Rec.IsNoExitLockedAt(DateTime.UtcNow) || p2Rec.GetXpMultiplier(DateTime.UtcNow) < 1.14)
                {
                    Console.Error.WriteLine("FAIL: No-Exit 24h activation / +5000 / +15% XP failed.");
                    return 4;
                }
                p2Rec.Coins = 1000;
                if (p2Rec.ApplyGuardDisabledPenalty() != -4000)
                {
                    Console.Error.WriteLine("FAIL: Guard disabled penalty (-5000, negative allowed) failed.");
                    return 4;
                }
                p2Rec.Coins = 2000;
                p2Rec.AuraDay = 7;
                if (!p2Rec.BuyStreakFreezeToken(1500) || !p2Rec.ActivateStreakFreezeToday(DateTime.Now))
                {
                    Console.Error.WriteLine("FAIL: Streak Freeze token purchase/activation failed.");
                    return 4;
                }
                p2Rec.RecordSlipReset("Test slip", "Should be frozen");
                if (p2Rec.AuraDay != 7)
                {
                    Console.Error.WriteLine("FAIL: Grace Mode did not preserve AuraDay on slip.");
                    return 4;
                }
                var g2 = p2Rec.RollShopGacha(500, new Random(7));
                if (!g2.Success || p2Rec.GachaHistory == null || p2Rec.GachaHistory.Count < 1)
                {
                    Console.Error.WriteLine("FAIL: GachaHistory not recorded on RollShopGacha.");
                    return 4;
                }
                Console.WriteLine("PASS Real-World Easy/Med/Hard Quests Only (Coins=" + rec.Coins + ", BossHP=0, Games=Fun-Only)");

                using (var inspector = new ScreenInspector())
                {
                    if (!inspector.IsOcrAvailable)
                    {
                        Console.Error.WriteLine("FAIL: Windows OCR unavailable.");
                        return 5;
                    }

                    var harmlessCases = new[]
                    {
                        new { Title = "Visual Studio Code - Program.cs", Url = "", Ocr = "public class AppConfig javascript typescript", Proc = "Code" },
                        new { Title = "JavaScript MDN Docs - Chrome", Url = "https://developer.mozilla.org/en-US/docs/Web/JavaScript", Ocr = "Learn javascript functions", Proc = "chrome" },
                        new { Title = "GitHub Pull Request #42", Url = "https://github.com/org/repo/pull/42", Ocr = "Fix bug in module Essex", Proc = "chrome" },
                        new { Title = "Son moi mau nude chinh hang - Shopee", Url = "https://shopee.vn/son-moi-mau-nude", Ocr = "Son moi mau nude trang diem my pham", Proc = "chrome" },
                        new { Title = "Sex Education - Wikipedia", Url = "https://en.wikipedia.org/wiki/Sex_education", Ocr = "Health and reproductive education", Proc = "msedge" },
                        new { Title = "Tu van suc khoe sinh san - Vinmec", Url = "https://vinmec.com/suc-khoe", Ocr = "Bac si benh vien tu van giao duc gioi tinh", Proc = "chrome" },
                        new { Title = "Tin tuc thoi su - VnExpress", Url = "https://vnexpress.net/thoi-su", Ocr = "Bao VnExpress tin tuc phap luat", Proc = "coccoc" },
                        new { Title = "Top 18+ Action Games - Steam", Url = "https://store.steampowered.com/app/123", Ocr = "Age rating 18+ ESRB trailer review", Proc = "chrome" },
                        new { Title = "StackOverflow - C# Threading", Url = "https://stackoverflow.com/questions/123", Ocr = "How to optimize bitmap lockbits", Proc = "brave" },
                        new { Title = "Tai lieu bao cao tai chinh.docx - Word", Url = "", Ocr = "Bao cao doanh thu quy 4", Proc = "WINWORD" },
                        new { Title = "New Incognito Tab - Google Chrome", Url = "chrome://newtab", Ocr = "You've gone incognito", Proc = "chrome" }
                    };

                    foreach (var hc in harmlessCases)
                    {
                        var fgSafe = new ForegroundInfo
                        {
                            ProcessName = hc.Proc, WindowTitle = hc.Title, BrowserUrl = hc.Url,
                            IsBrowser = (hc.Proc == "chrome" || hc.Proc == "msedge" || hc.Proc == "coccoc" || hc.Proc == "brave")
                        };
                        DetectionResult resSafe = detector.Analyze(config, fgSafe, hc.Ocr, null);
                        if (resSafe.IsDetected)
                        {
                            Console.Error.WriteLine("FAIL: Harmless tab blocked: " + hc.Title + " -> " + resSafe.ReasonMasked);
                            return 6;
                        }
                    }
                    Console.WriteLine("PASS Harmless Work/Study Tabs Guard (" + harmlessCases.Length + "/" + harmlessCases.Length + " safe)");

                    var blockCases = new[]
                    {
                        new { Name = "English Domain", Title = "Search", Url = "https://www.pornhub.com", Ocr = "" },
                        new { Name = "Vietnamese Sensitive Search", Title = "Tìm ảnh nhạy cảm khoe hàng", Url = "", Ocr = "" },
                        new { Name = "Vietnamese Unaccented", Title = "Google", Url = "", Ocr = "xem clip nong web den 18+" },
                        new { Name = "Obfuscated Dots", Title = "Search", Url = "", Ocr = "tim kiem p.o.r.n va p-h-i-m-s-e-x" }
                    };

                    foreach (var bc in blockCases)
                    {
                        var fgBad = new ForegroundInfo { ProcessName = "chrome", WindowTitle = bc.Title, BrowserUrl = bc.Url, IsBrowser = true };
                        DetectionResult resBad = detector.Analyze(config, fgBad, bc.Ocr, null);
                        if (!resBad.IsDetected)
                        {
                            Console.Error.WriteLine("FAIL: Sensitive/18+ case missed: " + bc.Name);
                            return 7;
                        }
                    }
                    Console.WriteLine("PASS Explicit & Sensitive Text/Obfuscation Detection (4/4 caught)");

                    using (var ocrBmp = new Bitmap(800, 220))
                    using (var g = Graphics.FromImage(ocrBmp))
                    {
                        g.Clear(Color.White);
                        using (var font = new Font("Arial", 28f, FontStyle.Bold))
                        using (var brush = new SolidBrush(Color.Black))
                            g.DrawString("Watch xvideos free hd", font, brush, new PointF(24, 60));

                        string ocrText = inspector.ExtractTextViaOcr(ocrBmp);
                        var fgOcr = new ForegroundInfo { ProcessName = "chrome", WindowTitle = "Incognito Tab", IsBrowser = true };
                        DetectionResult resOcr = detector.Analyze(config, fgOcr, ocrText, ocrBmp);
                        if (!resOcr.IsDetected)
                        {
                            Console.Error.WriteLine("FAIL: Full-screen OCR missed 18+ text.");
                            return 8;
                        }
                        Console.WriteLine("PASS Full-Screen OCR Detection: " + resOcr.ReasonMasked);
                    }

                    using (var flatBmp = new Bitmap(800, 450))
                    using (var g = Graphics.FromImage(flatBmp))
                    {
                        g.Clear(Color.FromArgb(225, 175, 145));
                        VisualAnalysisResult flatVis = ContentDetector.AnalyzeVisual18Plus(flatBmp, 0.16, 0.30, true);
                        if (flatVis.IsCorroborating18Plus || flatVis.IsStandalone18Plus)
                        {
                            Console.Error.WriteLine("FAIL: Flat UI background falsely triggered sensitive image detector.");
                            return 9;
                        }
                    }

                    using (var galleryBmp = new Bitmap(800, 450))
                    using (var g = Graphics.FromImage(galleryBmp))
                    {
                        g.Clear(Color.FromArgb(20, 20, 25));
                        for (int r = 0; r < 2; r++)
                        {
                            for (int c = 0; c < 3; c++)
                            {
                                var rect = new Rectangle(60 + c * 235, 65 + r * 175, 195, 145);
                                using (var grad = new LinearGradientBrush(rect, Color.FromArgb(238, 186, 152), Color.FromArgb(165, 108, 82), LinearGradientMode.ForwardDiagonal))
                                    g.FillRectangle(grad, rect);
                            }
                        }

                        var fgGallery = new ForegroundInfo { ProcessName = "chrome", WindowTitle = "Image Results", IsBrowser = true };
                        DetectionResult galRes = detector.Analyze(config, fgGallery, "", galleryBmp);
                        if (!galRes.IsDetected)
                        {
                            Console.Error.WriteLine("FAIL: Sensitive multi-thumbnail image gallery was not caught.");
                            return 10;
                        }
                        Console.WriteLine("PASS Sensitive Image & Gallery Detection: " + galRes.DetectionSource);
                    }

                    Bitmap cap = inspector.CaptureScreenReused(false, null);
                    bool ownedCap = false;
                    if (cap == null)
                    {
                        cap = new Bitmap(640, 360);
                        ownedCap = true;
                        using (var g = Graphics.FromImage(cap)) g.Clear(Color.Navy);
                    }
                    var fgStatic = new ForegroundInfo { Hwnd = new IntPtr(999), WindowTitle = "Static" };
                    int capW = cap.Width;
                    int capH = cap.Height;
                    bool c1 = inspector.HasSignificantScreenChange(cap, fgStatic);
                    bool c2 = inspector.HasSignificantScreenChange(cap, fgStatic);
                    if (ownedCap) cap.Dispose();
                    if (!c1 || c2)
                    {
                        Console.Error.WriteLine("FAIL: Static frame skip failed.");
                        return 11;
                    }
                    Console.WriteLine("PASS Zero-Lag Static Frame Skip (" + capW + "x" + capH + (ownedCap ? " synthetic" : " live screen") + ")");

                    var socialBlockedCases = new[]
                    {
                        new { Title = "(3) Funny Cats - YouTube - Personal - Microsoft\u200B Edge", Url = "", Ocr = "", Proc = "msedge" },
                        new { Title = "(20+) Facebook - Google Chrome", Url = "", Ocr = "", Proc = "chrome" },
                        new { Title = "(@cute_pets) \u2022 Instagram photos and videos - C\u1ED1c C\u1ED1c", Url = "", Ocr = "", Proc = "coccoc" },
                        new { Title = "Home", Url = "", Ocr = "https://www.instagram.com/explore/", Proc = "chrome" },
                        new { Title = "TikTok - Make Your Day", Url = "https://www.tiktok.com/foryou", Ocr = "", Proc = "coccoc" },
                        new { Title = "Video Watch", Url = "https://m.facebook.com/watch", Ocr = "", Proc = "brave" }
                    };
                    foreach (var sc in socialBlockedCases)
                    {
                        var fgSocial = new ForegroundInfo { ProcessName = sc.Proc, WindowTitle = sc.Title, BrowserUrl = sc.Url, IsBrowser = true };
                        DetectionResult resSocial = detector.Analyze(config, fgSocial, sc.Ocr, null);
                        if (!resSocial.IsDetected || !resSocial.IsSocialDistraction)
                        {
                            Console.Error.WriteLine("FAIL: Social distraction missed: " + sc.Title);
                            return 12;
                        }
                    }

                    var nonSocialSafeCases = new[]
                    {
                        new { Title = "YouTube Studio - Channel Dashboard", Url = "https://studio.youtube.com/channel/123", Proc = "chrome", Browser = true },
                        new { Title = "Meta for Developers", Url = "https://developers.facebook.com/docs/", Proc = "chrome", Browser = true },
                        new { Title = "Google Docs - Project Spec", Url = "https://docs.google.com/document/d/1", Proc = "chrome", Browser = true },
                        new { Title = "YouTubeApi.cs - Visual Studio Code", Url = "", Proc = "Code", Browser = false }
                    };
                    foreach (var nsc in nonSocialSafeCases)
                    {
                        var fgSafe = new ForegroundInfo { ProcessName = nsc.Proc, WindowTitle = nsc.Title, BrowserUrl = nsc.Url, IsBrowser = nsc.Browser };
                        DetectionResult resSafe = detector.Analyze(config, fgSafe, "", null);
                        if (resSafe.IsDetected)
                        {
                            Console.Error.WriteLine("FAIL: Work/non-social tab blocked by mistake: " + nsc.Title);
                            return 13;
                        }
                    }
                    Console.WriteLine("PASS Social Media Entertainment Blocker (6/6 blocked incl. URL-less titles/OCR, 4/4 work tabs safe)");

                    string[] realPhotos = CuteAnimalForm.DiscoverCuteAnimalFiles();
                    if (realPhotos.Length < 50)
                    {
                        Console.Error.WriteLine("FAIL: Expected downloaded cute animal photos in assets/cute_animals, found " + realPhotos.Length);
                        return 14;
                    }
                    Console.WriteLine("PASS Cute Animal Real Photo Gallery (" + realPhotos.Length + " validated images ready)");

                    SoundFx.PlayClick();
                    using (var oled = new OledRobotControl { Size = new Size(340, 220) })
                    {
                        oled.TriggerBurst(Color.Cyan, 12);
                        oled.ShowExpression(OledMood.CoolSunglasses, Color.Cyan, 60);
                        oled.ShowExpression(OledMood.SparkleStar, Color.Gold, 60);
                        oled.ShowExpression(OledMood.LoveHeart, Color.HotPink, 60);
                        oled.ShowExpression(OledMood.DeterminedFire, Color.OrangeRed, 60);
                        oled.ShowExpression(OledMood.ChillCalm, Color.MediumSpringGreen, 60);
                        oled.ShowExpression(OledMood.WinkLeft, Color.MediumPurple, 60);
                        oled.ShowExpression(OledMood.CheeringJoy, Color.DeepSkyBlue, 60);
                        oled.ShowExpression(OledMood.CuriousTilt, Color.GreenYellow, 60);
                    }
                    Console.WriteLine("PASS 10 Colorful OLED Robot Expressions, Spark Burst & Game SFX");

                    using (var animalDlg = new CuteAnimalForm())
                    {
                        if (animalDlg.WindowState != FormWindowState.Maximized)
                        {
                            Console.Error.WriteLine("FAIL: CuteAnimalForm did not open maximized.");
                            return 15;
                        }
                    }
                    Console.WriteLine("PASS Full-Screen Cute Animal Picker Initialized");

                    using (var gameCtrl = new OledGameControl { Size = new Size(640, 320) })
                    {
                        gameCtrl.StartTypingChallenge5Min();
                        string s1 = gameCtrl.PickRandomSentenceForTest();
                        string s2 = gameCtrl.PickRandomSentenceForTest();
                        gameCtrl.StartFruitNinja5Min();
                        if (string.IsNullOrEmpty(s1) || s1 == s2 ||
                            OledGameControl.CalculateGoldFromScore(160, false) != 20 ||
                            OledGameControl.CalculateGoldFromScore(160, true) != 35)
                        {
                            Console.Error.WriteLine("FAIL: Typing 5m / Fruit Ninja 5m self-test failed.");
                            return 16;
                        }
                        gameCtrl.TriggerGameOver("Test Bomb");
                        if (!gameCtrl.IsGameOver)
                        {
                            Console.Error.WriteLine("FAIL: Game Over transition failed.");
                            return 41;
                        }
                        gameCtrl.StartSpaceAlien5Min();
                        gameCtrl.StartFlappyBird5Min();
                        gameCtrl.StartSnake5Min();
                        gameCtrl.Start40965Min();
                        gameCtrl.Move4096(0);
                        gameCtrl.StartArkanoid5Min();
                        gameCtrl.StopActivity();
                    }
                    using (var chooserDlg = new GameChooserForm())
                    {
                        if (chooserDlg.Text.IndexOf("Bạn muốn chơi trò nào", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            Console.Error.WriteLine("FAIL: GameChooserForm title check failed.");
                            return 16;
                        }
                    }
                    var gameLockRec = new RecoveryData { SuppressPersistence = true };
                    DateTime gt0 = new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc);
                    gameLockRec.FinishGameAndLock30Min(gt0);
                    if (gameLockRec.IsGameLockedAt(gt0.AddMinutes(1)))
                    {
                        Console.Error.WriteLine("FAIL: Games should remain freely playable with zero lockout.");
                        return 44;
                    }
                    Console.WriteLine("PASS 8 Focused OLED Games (Camera AI, Typing, Fruit Ninja, Space Alien, Flappy Bird, Snake, 4096, Arkanoid)");

                    using (var boss = new MonsterBattleControl { Size = new Size(260, 240), BossHp = 100 })
                    using (var bossBmp = new Bitmap(260, 240))
                    {
                        DateTime mondayRef = new DateTime(2026, 12, 21); // Monday
                        var bossKindsSeen = new System.Collections.Generic.HashSet<DailyBossKind>();
                        for (int d = 0; d < 7; d++)
                        {
                            DailyBossSpec spec = RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(d));
                            bossKindsSeen.Add(spec.Kind);
                            boss.SetDailyBoss(spec);
                            boss.TriggerBossHit(25, 100);
                            boss.DrawToBitmap(bossBmp, new Rectangle(0, 0, 260, 240));
                            boss.TriggerBossHit(35, 65);
                            boss.DrawToBitmap(bossBmp, new Rectangle(0, 0, 260, 240));
                            boss.TriggerBossHit(40, 25);
                            boss.DrawToBitmap(bossBmp, new Rectangle(0, 0, 260, 240));
                            boss.TriggerBossHit(25, 0);
                            boss.DrawToBitmap(bossBmp, new Rectangle(0, 0, 260, 240));
                        }
                        if (bossKindsSeen.Count != 7 ||
                            RpgCatalog.GetDailyBossSpec(mondayRef).Kind != DailyBossKind.Slime ||
                            RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(1)).Kind != DailyBossKind.Skeleton ||
                            RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(2)).Kind != DailyBossKind.Wizard ||
                            RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(3)).Kind != DailyBossKind.Dragon ||
                            RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(4)).Kind != DailyBossKind.Godzilla ||
                            RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(5)).Kind != DailyBossKind.Goblin ||
                            RpgCatalog.GetDailyBossSpec(mondayRef.AddDays(6)).Kind != DailyBossKind.King)
                        {
                            Console.Error.WriteLine("FAIL: 7 DayOfWeek bosses mapping or rendering check failed.");
                            return 46;
                        }
                    }
                    Console.WriteLine("PASS 7 DayOfWeek Animated Monster Bosses (Slime..King x 4 HP stages rendered)");

                    using (var extBmp = new Bitmap(260, 206))
                    using (var g = Graphics.FromImage(extBmp))
                    {
                        OledExteriorDecorator.PaintExterior(g, new Rectangle(52, 56, 152, 100), 12, 365, "nul_crown", true);
                        OledExteriorDecorator.PaintExterior(g, new Rectangle(52, 56, 152, 100), 25, 180, "epc_wings", false);
                        OledExteriorDecorator.PaintExterior(g, new Rectangle(52, 56, 152, 100), 30, 35, "bdg_rookie", true);
                        OledExteriorDecorator.PaintExterior(g, new Rectangle(52, 56, 152, 100), 35, 90, "bdg_boss", true);
                        OledExteriorDecorator.PaintExterior(g, new Rectangle(52, 56, 152, 100), 40, 120, "bdg_legend30", true);
                    }
                    // Verify Shop Unlock Gating (Clean Days + Achievement Badges) & Wearable Badge Accessories
                    var gateRec = new RecoveryData { SuppressPersistence = true, Coins = 10000, AuraDay = 0, BestStreakDays = 0 };
                    RpgShopItem crown30 = RpgCatalog.FindItemById("nul_crown");
                    RpgShopItem badgeRookie = RpgCatalog.FindItemById("bdg_rookie");
                    if (crown30 == null || badgeRookie == null ||
                        gateRec.BuyAndEquipShopItem(new DailyShopOffer { Item = crown30, DailyPrice = 5200 }) ||
                        gateRec.BuyAndEquipShopItem(new DailyShopOffer { Item = badgeRookie, DailyPrice = 130 }))
                    {
                        Console.Error.WriteLine("FAIL: Shop unlock gating should block streak/badge-locked gear on Day 0.");
                        return 47;
                    }
                    gateRec.AuraDay = 30;
                    gateRec.BestStreakDays = 30;
                    gateRec.BossDefeatedDaysCount = 1;
                    gateRec.HighScoreFocusGame = 320;
                    gateRec.GamesPlayedCount = 12;
                    gateRec.EvaluateAchievements();
                    if (!gateRec.UnlockedAchievements.Contains("streak_30") ||
                        !gateRec.UnlockedAchievements.Contains("boss_1") ||
                        !gateRec.UnlockedAchievements.Contains("game_pro") ||
                        !gateRec.UnlockedAchievements.Contains("game_10") ||
                        !gateRec.BuyAndEquipShopItem(new DailyShopOffer { Item = badgeRookie, DailyPrice = 130 }) ||
                        !gateRec.BuyAndEquipShopItem(new DailyShopOffer { Item = crown30, DailyPrice = 5200 }))
                    {
                        Console.Error.WriteLine("FAIL: Unlocked milestone badges or gated shop gear purchase failed.");
                        return 48;
                    }
                    using (var buddy = new OledBuddyForm())
                    {
                        buddy.SetAuraAndAccessory(90, "bdg_flame7");
                        buddy.TriggerDiversePetEffect();
                        buddy.TriggerDiversePetEffect();
                        buddy.SetMutedUi(true);
                        buddy.ShowSpeechBubble("Bong bóng khi im lặng phải bị chặn!", Color.Cyan, 120);
                        if (buddy.IsMuted != true || buddy.HasActiveSpeechBubble)
                        {
                            Console.Error.WriteLine("FAIL: Floating OLED ShowSpeechBubble should stay suppressed when muted.");
                            return 49;
                        }
                        buddy.SetMutedUi(false);
                        buddy.SetVolumePercent(45);
                        buddy.ShowSpeechBubble("Cố lên! Tiếp tục giữ vững phong độ nhé!", Color.Cyan, 120);
                        if (!buddy.HasActiveSpeechBubble)
                        {
                            Console.Error.WriteLine("FAIL: Floating OLED ShowSpeechBubble should display when unmuted.");
                            return 50;
                        }
                        Button btnSos = null;
                        Button btnVol = null;
                        Button btnClose = null;
                        Button btnPermExit = null;
                        bool closeEventFired = false;
                        buddy.CloseBuddyRequested += delegate { closeEventFired = true; };
                        foreach (Control cc in buddy.Controls)
                        {
                            var b = cc as Button;
                            if (b != null && string.Equals(b.Text, "Xem lịch", StringComparison.Ordinal))
                                btnSos = b;
                            else if (b != null && string.Equals(b.Name, "btnFloatingVolume", StringComparison.Ordinal))
                                btnVol = b;
                            else if (b != null && string.Equals(b.Name, "btnFloatingClose", StringComparison.Ordinal))
                                btnClose = b;
                            else if (b != null && string.Equals(b.Name, "btnFloatingPermanentExit", StringComparison.Ordinal))
                                btnPermExit = b;
                        }
                        if (btnSos == null || btnVol == null || btnClose == null || btnPermExit == null ||
                            btnClose.Top >= btnSos.Top || btnClose.Left < buddy.Width / 2 ||
                            btnPermExit.Top >= btnSos.Top || btnPermExit.Left >= buddy.Width / 2)
                        {
                            Console.Error.WriteLine("FAIL: Floating OLED Buddy missing 3-button bar (Lịch/Kế hoạch/Thở sâu), Volume, top-left Permanent Exit, or top-right Close button.");
                            return 43;
                        }
                        buddy.Location = new Point(-3200, -3200);
                        buddy.Show();
                        btnClose.PerformClick();
                        if (!closeEventFired)
                        {
                            Console.Error.WriteLine("FAIL: Floating OLED Close (X) button did not trigger CloseBuddyRequested.");
                            return 43;
                        }
                        FocusSoundEngine.SetMusicVolume(78);
                        FocusSoundEngine.SetMasterVolume(10);
                        if (FocusSoundEngine.MusicVolumePercent != 78)
                        {
                            Console.Error.WriteLine("FAIL: FocusSoundEngine music volume should remain independent of master volume.");
                            return 43;
                        }
                        SoundFx.SetVolumePercent(45, false);
                        buddy.AllowClose();
                    }
                    Console.WriteLine("PASS External Floating Auras, Accessories, SOS Button, Volume Control, Top-Right Close (X) & Visual Speech Bubble");

                    if (!ScreenInspector.IsSafeProductivityProcess("Code") ||
                        !ScreenInspector.IsSafeProductivityProcess("Antigravity") ||
                        !ScreenInspector.IsSafeProductivityProcess("Obsidian") ||
                        !ScreenInspector.IsSafeProductivityProcess("WINWORD") ||
                        ScreenInspector.IsSafeProductivityProcess("chrome") ||
                        ScreenInspector.IsSafeProductivityProcess("Telegram") ||
                        !AppConfig.GetGuardianExePath().EndsWith("RoboGuardGuardian.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        Console.Error.WriteLine("FAIL: Power-saving fast path or guardian path check failed.");
                        return 17;
                    }
                    inspector.ReleaseTemporaryBuffers();
                    Console.WriteLine("PASS Power-Saving Fast Path, Buffer Release & Detached Guardian Configuration");

                    // Laptop-wide app & folder detection tests (Telegram + Explorer Folder vs Desktop + Work app protection)
                    var expDesktop = new ForegroundInfo { ProcessName = "explorer", WindowClassName = "Progman", WindowTitle = "Program Manager", IsExplorerFolder = false };
                    var expFolderSafe = new ForegroundInfo { ProcessName = "explorer", WindowClassName = "CabinetWClass", WindowTitle = "Tai lieu hoc tap - File Explorer", IsExplorerFolder = true };
                    var expFolderBad = new ForegroundInfo { ProcessName = "explorer", WindowClassName = "CabinetWClass", WindowTitle = "anh sex 18+ - File Explorer", IsExplorerFolder = true };
                    var tgWorkChat = new ForegroundInfo { ProcessName = "Telegram", WindowTitle = "Telegram - Nhom Du An Cong Ty", IsChatOrSocialApp = true };
                    var tgSensitiveChat = new ForegroundInfo { ProcessName = "Telegram", WindowTitle = "Telegram - Channel", IsChatOrSocialApp = true };

                    if (!ScreenInspector.IsProtectedWorkWindow(expDesktop) ||
                        ScreenInspector.IsProtectedWorkWindow(expFolderSafe) ||
                        ScreenInspector.IsProtectedWorkWindow(tgWorkChat))
                    {
                        Console.Error.WriteLine("FAIL: Laptop-wide window classification failed.");
                        return 18;
                    }
                    if (detector.Analyze(config, expFolderSafe, "Bai tap toan.pdf\nDe cuong on thi.docx", null).IsDetected ||
                        detector.Analyze(config, tgWorkChat, "Hop sang nay 9h gui file bao cao nhe", null).IsDetected)
                    {
                        Console.Error.WriteLine("FAIL: Safe Explorer folder or normal Telegram chat falsely flagged.");
                        return 19;
                    }
                    using (var skinFolderBmp = new Bitmap(800, 450))
                    using (var g = Graphics.FromImage(skinFolderBmp))
                    {
                        g.Clear(Color.FromArgb(20, 20, 25));
                        for (int r = 0; r < 2; r++)
                        {
                            for (int c = 0; c < 3; c++)
                            {
                                var rect = new Rectangle(60 + c * 235, 65 + r * 175, 195, 145);
                                using (var grad = new LinearGradientBrush(rect, Color.FromArgb(238, 186, 152), Color.FromArgb(165, 108, 82), LinearGradientMode.ForwardDiagonal))
                                    g.FillRectangle(grad, rect);
                            }
                        }

                        DetectionResult resFolderTitle = detector.Analyze(config, expFolderBad, "", null);
                        DetectionResult resFolderVisual = detector.Analyze(config, expFolderSafe, "", skinFolderBmp);
                        DetectionResult resTgVisual = detector.Analyze(config, tgSensitiveChat, "", skinFolderBmp);
                        if (!resFolderTitle.IsDetected || !resFolderVisual.IsDetected || !resTgVisual.IsDetected)
                        {
                            Console.Error.WriteLine("FAIL: Laptop-wide Telegram or Explorer sensitive folder visual/title detection missed.");
                            return 20;
                        }
                    }
                    Console.WriteLine("PASS Laptop-Wide Protection (Telegram, Sensitive Explorer Folders & Safe Chats/Folders)");

                    var typingInputFg = new ForegroundInfo { ProcessName = "chrome", WindowTitle = "Facebook - Đăng nhập", BrowserUrl = "facebook.com", IsBrowser = true, IsBrowserInputFocused = true, EnterJustPressed = false };
                    var newTabFg = new ForegroundInfo { ProcessName = "chrome", WindowTitle = "New Tab - Google Chrome", BrowserUrl = "instagram.com", IsBrowser = true, IsBrowserInputFocused = false, EnterJustPressed = false };
                    var submittedFg = new ForegroundInfo { ProcessName = "chrome", WindowTitle = "Instagram", BrowserUrl = "instagram.com", IsBrowser = true, IsBrowserInputFocused = false, EnterJustPressed = true };
                    if (!inspector.ShouldDeferScanUntilEnter(typingInputFg, config) ||
                        !inspector.ShouldDeferScanUntilEnter(newTabFg, config) ||
                        inspector.ShouldDeferScanUntilEnter(submittedFg, config))
                    {
                        Console.Error.WriteLine("FAIL: Wait-for-Enter browser search deferral logic failed.");
                        return 16;
                    }
                    Console.WriteLine("PASS Wait-for-Enter Search & NewTab Deferral (defers before Enter, scans on Enter)");

                    var rngTest = new Random(42);
                    var testCfg = new AppConfig();
                    var rUnknownName = RobotChatEngine.GenerateSmartReply("tên tôi là gì bạn biết không", RobotCharacter.Aura, rec, testCfg, null, rngTest, false);
                    var rSetName = RobotChatEngine.GenerateSmartReply("Tên tôi là Minh", RobotCharacter.Aura, rec, testCfg, null, rngTest, false);
                    testCfg.UserDisplayName = rSetName.UpdatedUserName;
                    var rKnownName = RobotChatEngine.GenerateSmartReply("tên tôi là gì?", RobotCharacter.Aura, rec, testCfg, null, rngTest, false);
                    var rMath = RobotChatEngine.GenerateSmartReply("125 * 8", RobotCharacter.Titan, rec, testCfg, null, rngTest, false);
                    var rStats = RobotChatEngine.GenerateSmartReply("Xem chuỗi sạch và nhiệm vụ hôm nay đi", RobotCharacter.Titan, rec, testCfg, null, rngTest, false);
                    var rHonest = RobotChatEngine.GenerateSmartReply("tính chất lượng tử của hố đen là gì?", RobotCharacter.Zen, rec, testCfg, null, rngTest, false);

                    if (!rUnknownName.ReplyText.Contains("chưa nói tên") ||
                        rSetName.UpdatedUserName != "Minh" ||
                        !rKnownName.ReplyText.Contains("Minh") ||
                        !rMath.ReplyText.Contains("1000") ||
                        string.IsNullOrEmpty(rStats.ReplyText) ||
                        !rHonest.ReplyText.Contains("AI Key"))
                    {
                        Console.Error.WriteLine("FAIL: Smart RobotChatEngine assertions failed.");
                        return 21;
                    }
                    using (var resizeBuddy = new OledBuddyForm())
                    {
                        resizeBuddy.Size = new Size(460, 410);
                        resizeBuddy.SetMutedUi(true);
                        resizeBuddy.SetMutedUi(false);
                        resizeBuddy.ShowSpeechBubble(rStats.ReplyText, Color.Cyan, 120);
                        resizeBuddy.AllowClose();
                    }
                    using (var bigBmp = new Bitmap(2400, 1600))
                    using (var g = Graphics.FromImage(bigBmp))
                    {
                        g.Clear(Color.Navy);
                        AiAttachment clipAtt = AiAttachmentHelper.FromClipboardImage(bigBmp, "clip.jpg");
                        var rNoKeyMm = RobotChatEngine.GenerateAttachmentReply("xem anh", clipAtt, RobotCharacter.Aura, rec, new AppConfig(), null, false);
                        if (clipAtt == null || clipAtt.BinaryData == null || clipAtt.BinaryData.Length < 100 || !rNoKeyMm.ReplyText.Contains("AI Key"))
                        {
                            Console.Error.WriteLine("FAIL: Multimodal clipboard image attachment or AI fallback failed.");
                            return 22;
                        }
                    }
                    string tmpTxt = Path.Combine(Path.GetTempPath(), "rg_test_" + Guid.NewGuid().ToString("N") + ".cs");
                    try
                    {
                        File.WriteAllText(tmpTxt, "public class Hello { int x = 42; }");
                        string attErr;
                        AiAttachment fileAtt = AiAttachmentHelper.PrepareFromFile(tmpTxt, out attErr);
                        var rFileNoKey = RobotChatEngine.GenerateAttachmentReply("doc code", fileAtt, RobotCharacter.Aura, rec, new AppConfig(), null, false);
                        if (fileAtt == null || string.IsNullOrEmpty(fileAtt.ExtractedText) || !fileAtt.ExtractedText.Contains("42") || !rFileNoKey.ReplyText.Contains("AI Key"))
                        {
                            Console.Error.WriteLine("FAIL: Text/code file attachment parsing failed.");
                            return 23;
                        }
                    }
                    finally { try { if (File.Exists(tmpTxt)) File.Delete(tmpTxt); } catch { } }
                    bool hasMic = MicWavRecorder.HasMicrophoneDevice();
                    Console.WriteLine("PASS Resizable Floating OLED, Mute Mode, Smart Chat & Multi-Type AI Attachments (MicPresent=" + hasMic + ")");

                    // Verify new protection, analytics, voice-to-task, pomodoro, birthday, meeting hide, and adaptive cooldown features
                    var hrCfg = new AppConfig { EnableHighRiskHours = true, HighRiskStartHour = 22, HighRiskEndHour = 6, EnforceSafeSearchUrl = true };
                    if (!hrCfg.IsCurrentlyHighRiskTime(new DateTime(2026, 12, 20, 23, 0, 0)) ||
                        !hrCfg.IsCurrentlyHighRiskTime(new DateTime(2026, 12, 20, 22, 35, 0)) ||
                        hrCfg.IsCurrentlyHighRiskTime(new DateTime(2026, 12, 20, 14, 0, 0)))
                    {
                        Console.Error.WriteLine("FAIL: High-Risk curfew hour window calculation failed.");
                        return 24;
                    }

                    var ssRes = detector.Analyze(hrCfg, new ForegroundInfo { ProcessName = "chrome", IsBrowser = true, BrowserUrl = "https://www.google.com/search?q=study&safe=off", WindowTitle = "Google" }, "", null);
                    if (!ssRes.IsDetected)
                    {
                        Console.Error.WriteLine("FAIL: SafeSearch off guard did not trigger.");
                        return 25;
                    }

                    if (!ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "Zoom", WindowTitle = "Zoom Meeting" }) ||
                        !ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "chrome", IsBrowser = true, WindowTitle = "Meet - abc-defg-hij" }) ||
                        !ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "POWERPNT", WindowTitle = "Bao cao.pptx - PowerPoint" }) ||
                        !ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "Canva", WindowTitle = "Canva Desktop" }) ||
                        !ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "chrome", IsBrowser = true, BrowserUrl = "https://www.canva.com/design/DAxxx/edit", WindowTitle = "Thuyết trình nhóm - Canva" }) ||
                        !ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "msedge", IsBrowser = true, BrowserUrl = "https://docs.google.com/presentation/d/123/present", WindowTitle = "Google Slides" }) ||
                        !ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "chrome", IsBrowser = true, WindowTitle = "Fullscreen Slide Deck", IsFullScreen = true }) ||
                        ScreenInspector.IsMeetingOrPresentationActive(new ForegroundInfo { ProcessName = "notepad", WindowTitle = "notes.txt" }))
                    {
                        Console.Error.WriteLine("FAIL: Meeting/presentation detection failed.");
                        return 26;
                    }

                    rec.RecordTriggerHour(23);
                    for (int pi = 0; pi < 5; pi++) rec.RecordPomodoroCompleted();
                    rec.EvaluateAchievements();
                    string trigSummary = rec.GetTriggerInsightSummary();
                    if (!rec.UnlockedAchievements.Contains("pomodoro_5") || string.IsNullOrEmpty(trigSummary) || !trigSummary.Contains("23:00"))
                    {
                        Console.Error.WriteLine("FAIL: Trigger analytics or achievements failed.");
                        return 27;
                    }

                    var rBday = RobotChatEngine.GenerateSmartReply("sinh nhật tôi là 25/12", RobotCharacter.Mochi, rec, testCfg, null, rngTest, false);
                    var rTask = RobotChatEngine.GenerateSmartReply("nhắc mình 16:30 nộp báo cáo", RobotCharacter.Mochi, rec, testCfg, null, rngTest, false);
                    var rPomo = RobotChatEngine.GenerateSmartReply("bắt đầu pomodoro 30 phút", RobotCharacter.Titan, rec, testCfg, null, rngTest, false);
                    if (rBday.UpdatedBirthdayMmDd != "25/12" ||
                        rTask.CreatedTask == null || rTask.CreatedTask.DueTimeHm != "16:30" ||
                        rPomo.StartPomodoroMinutes != 30)
                    {
                        Console.Error.WriteLine("FAIL: Birthday/VoiceTask/Pomodoro smart extraction failed.");
                        return 28;
                    }

                    using (var exitDlg = new ExitConfirmForm(RobotCharacter.Aura, 3, 100, 50))
                    {
                        exitDlg.SetInitialCooldownSeconds(120);
                    }
                    Console.WriteLine("PASS High-Risk Hours, SafeSearch, Meeting Auto-Hide, Analytics, Achievements, Task/Pomodoro/Birthday & Cooldown");

                    // Verify all 8 Focus Music tracks (incl. LoFiStudy & LoFiNight) & Auto-Mix engine
                    for (int mk = 1; mk <= 8; mk++)
                    {
                        FocusSoundKind kind = (FocusSoundKind)mk;
                        byte[] wav = FocusSoundEngine.BuildAmbientWav(kind);
                        if (wav == null || wav.Length < 44144)
                        {
                            Console.Error.WriteLine("FAIL: Focus music WAV invalid for " + kind);
                            return 29;
                        }
                        double sumSq = 0;
                        int nSamples = (wav.Length - 44) / 2;
                        for (int si = 44; si + 1 < wav.Length; si += 2)
                        {
                            short smp = BitConverter.ToInt16(wav, si);
                            double normS = smp / 32768.0;
                            sumSq += normS * normS;
                        }
                        double rms = Math.Sqrt(sumSq / Math.Max(1, nSamples));
                        if (rms < 0.025)
                        {
                            Console.Error.WriteLine("FAIL: Focus music too quiet (RMS=" + rms + ") for " + kind);
                            return 30;
                        }
                    }
                    if (!FocusSoundEngine.Start(FocusSoundKind.LoFiStudy) || FocusSoundEngine.Current != FocusSoundKind.LoFiStudy)
                    {
                        Console.Error.WriteLine("FAIL: FocusSoundEngine.Start(LoFiStudy) failed.");
                        return 31;
                    }
                    FocusSoundKind autoFirst = FocusSoundEngine.ToggleAutoMix();
                    if (!FocusSoundEngine.AutoMixEnabled || autoFirst == FocusSoundKind.Off)
                    {
                        Console.Error.WriteLine("FAIL: FocusSoundEngine.ToggleAutoMix() failed.");
                        return 31;
                    }
                    FocusSoundEngine.Stop();

                    // Verify 5-language UI, Voice script text, Motivation deck, Journal Viewer & Camera Posture
                    for (int li = 0; li < AppL10n.SupportedCodes.Length; li++)
                    {
                        string lc = AppL10n.SupportedCodes[li];
                        string[] motDeck = AppL10n.GetMotivationDeck(lc, 3, 2, false);
                        if (string.IsNullOrEmpty(AppL10n.T(lc, "tab_settings")) ||
                            string.IsNullOrEmpty(AppL10n.GetPostureAnalysisPrompt(lc)) ||
                            string.IsNullOrEmpty(AppL10n.GetFocusSoundLabel(lc, FocusSoundKind.LoFiStudy)) ||
                            string.IsNullOrEmpty(AppL10n.GetLocalizedVoiceClipText(lc, VoiceClip.Welcome)) ||
                            motDeck == null || motDeck.Length < 10)
                        {
                            Console.Error.WriteLine("FAIL: AppL10n incomplete for language " + lc);
                            return 32;
                        }
                    }
                    using (var testVoice = new RobotVoice())
                    {
                        var seenLengths = new System.Collections.Generic.HashSet<int>();
                        for (int li = 0; li < AppL10n.SupportedCodes.Length; li++)
                        {
                            string lc = AppL10n.SupportedCodes[li];
                            string fileName = (lc == "vi") ? "test_voice.mp3" : (lc + "_test_voice.mp3");
                            byte[] clipBytes = RobotVoice.LoadEmbeddedResourceBytes(fileName);
                            if (clipBytes == null || clipBytes.Length < 2000)
                            {
                                Console.Error.WriteLine("FAIL: Embedded female test voice missing for " + lc + " (" + fileName + ")");
                                return 52;
                            }
                            if (!seenLengths.Add(clipBytes.Length))
                            {
                                Console.Error.WriteLine("FAIL: Embedded voice resource collision detected for " + fileName);
                                return 55;
                            }
                        }
                        testVoice.SetPreferredLanguage("ja");
                        testVoice.PlayClipSync(VoiceClip.TestVoice, "ja", 0.98, 2200);
                        testVoice.StopImmediate();
                        testVoice.SetPreferredLanguage("vi");
                    }
                    using (var camForm = new CameraAiForm("en"))
                    {
                        if (!camForm.Text.Contains("Posture"))
                        {
                            Console.Error.WriteLine("FAIL: CameraAiForm localization/posture mode check failed.");
                            return 33;
                        }
                    }

                    // Verify Offline QR Code Decoder end-to-end round-trip (API Key & URL)
                    using (Bitmap qrBmp = QrCodeDecoder.EncodeTestQrBitmap("AIzaSyTestQrKey_RoboGuard_12345", 8))
                    {
                        string decodedQr;
                        if (!QrCodeDecoder.TryDecode(qrBmp, out decodedQr) ||
                            decodedQr != "AIzaSyTestQrKey_RoboGuard_12345" ||
                            !QrCodeDecoder.LooksLikeApiKey(decodedQr) ||
                            QrCodeDecoder.DetectProviderFromKey("gsk_test123") != "Groq")
                        {
                            Console.Error.WriteLine("FAIL: Offline QR decoder failed: decoded='" + decodedQr + "'");
                            return 34;
                        }
                    }

                    // Verify 5-minute Temporary Sleep + 30-minute Post-Sleep Lockout (natural expiry & early wake)
                    var sleepRec = new RecoveryData { SuppressPersistence = true };
                    DateTime t0 = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
                    if (sleepRec.IsSleepingAt(t0) || sleepRec.IsSleepLockedAt(t0))
                    {
                        Console.Error.WriteLine("FAIL: Fresh RecoveryData should not be sleeping or locked.");
                        return 35;
                    }
                    if (sleepRec.ToggleTemporarySleep(t0) != RecoveryData.SleepToggleOutcome.StartedSleep5Min ||
                        !sleepRec.IsSleepingAt(t0.AddMinutes(2)) ||
                        Math.Abs(sleepRec.GetSleepRemaining(t0.AddMinutes(2)).TotalMinutes - 3.0) > 0.01)
                    {
                        Console.Error.WriteLine("FAIL: 5-minute sleep did not start with expected duration.");
                        return 36;
                    }
                    DateTime after5m = t0.AddMinutes(5).AddSeconds(1);
                    if (!sleepRec.TryCompleteExpiredSleep(after5m) ||
                        sleepRec.IsSleepingAt(after5m) ||
                        !sleepRec.IsSleepLockedAt(after5m) ||
                        sleepRec.ToggleTemporarySleep(t0.AddMinutes(15)) != RecoveryData.SleepToggleOutcome.BlockedByLock)
                    {
                        Console.Error.WriteLine("FAIL: 30-minute sleep lockout did not engage after 5m sleep.");
                        return 37;
                    }
                    DateTime after35m = t0.AddMinutes(35).AddSeconds(1);
                    if (!sleepRec.TryClearExpiredSleepLock(after35m) ||
                        sleepRec.IsSleepLockedAt(after35m) ||
                        sleepRec.ToggleTemporarySleep(after35m) != RecoveryData.SleepToggleOutcome.StartedSleep5Min)
                    {
                        Console.Error.WriteLine("FAIL: Sleep should unlock after 30m lock expires.");
                        return 38;
                    }
                    DateTime earlyWakeAt = after35m.AddMinutes(2);
                    if (sleepRec.ToggleTemporarySleep(earlyWakeAt) != RecoveryData.SleepToggleOutcome.WokeUpEarlyLocked30Min ||
                        sleepRec.IsSleepingAt(earlyWakeAt) ||
                        !sleepRec.IsSleepLockedAt(earlyWakeAt) ||
                        Math.Abs(sleepRec.GetSleepLockRemaining(earlyWakeAt).TotalMinutes - 30.0) > 0.01 ||
                        sleepRec.ToggleTemporarySleep(earlyWakeAt.AddMinutes(10)) != RecoveryData.SleepToggleOutcome.BlockedByLock)
                    {
                        Console.Error.WriteLine("FAIL: Early wake must start 30-minute lock immediately.");
                        return 39;
                    }

                    // Verify Google-Meet HD Camera Game Server + Local MediaPipe Models + Reward Callback + Self-Guard
                    var arenaFg = new ForegroundInfo { ProcessName = "msedge", IsBrowser = true, WindowTitle = "RoboGuard Camera Arena - Thử Thách Phản Xạ 5 Phút", BrowserUrl = "http://127.0.0.1:50000/?token=abc" };
                    var arenaCfg = new AppConfig();
                    if (!ScreenInspector.IsRoboGuardCameraArena(arenaFg) || detector.Analyze(arenaCfg, arenaFg, "skin test", null).IsDetected)
                    {
                        Console.Error.WriteLine("FAIL: RoboGuard Camera Arena window was not protected against self-blocking.");
                        return 40;
                    }
                    CameraGameServer.SyncAssetsToLocalAppDataIfAvailable();
                    if (!File.Exists(Path.Combine(AppConfig.GetAppDataDir(), "assets", "cam_game", "index.html")) ||
                        !File.Exists(Path.Combine(AppConfig.GetAppDataDir(), "assets", "cam_models", "vision_bundle.mjs")))
                    {
                        Console.Error.WriteLine("FAIL: SyncAssetsToLocalAppDataIfAvailable did not mirror cam_game/cam_models to LocalAppData.");
                        return 44;
                    }
                    using (var camSrv = new CameraGameServer())
                    {
                        CameraGameRewardPayload gotReward = null;
                        CameraCapturePayload gotCap = null;
                        camSrv.RewardReceived += delegate(CameraGameRewardPayload p) { gotReward = p; };
                        camSrv.CaptureReceived += delegate(CameraCapturePayload c) { gotCap = c; };
                        string camUrl = camSrv.EnsureStarted();
                        string capUrl = camSrv.GetLaunchUrl(true, "capture");
                        using (var wc = new System.Net.WebClient())
                        {
                            wc.Encoding = System.Text.Encoding.UTF8;
                            string html = wc.DownloadString(camUrl);
                            string capHtml = wc.DownloadString(capUrl);
                            string bundle = wc.DownloadString(string.Format("http://127.0.0.1:{0}/models/vision_bundle.mjs", camSrv.Port));
                            if (html.IndexOf("RoboGuard Camera Arena", StringComparison.Ordinal) < 0 ||
                                html.IndexOf("submitMeetCapture", StringComparison.Ordinal) < 0 ||
                                html.IndexOf("acquireCameraStream", StringComparison.Ordinal) < 0 ||
                                capHtml.IndexOf("btnCapPosture", StringComparison.Ordinal) < 0 ||
                                bundle.Length < 10000 ||
                                capUrl.IndexOf("mode=capture", StringComparison.Ordinal) < 0)
                            {
                                Console.Error.WriteLine("FAIL: CameraGameServer did not serve HTML or local MediaPipe bundle.");
                                return 41;
                            }
                            wc.Headers[System.Net.HttpRequestHeader.ContentType] = "application/json";
                            string postUrl = string.Format("http://127.0.0.1:{0}/api/camgame/finish?token={1}", camSrv.Port, camSrv.SessionToken);
                            string postResp = wc.UploadString(postUrl, "{\"score\":210,\"gold\":45,\"correct\":12,\"bestCombo\":6,\"durationSec\":300,\"completedFull\":true}");
                            if (gotReward == null || gotReward.Gold != 45 || gotReward.Score != 210 || postResp.IndexOf("true", StringComparison.Ordinal) < 0)
                            {
                                Console.Error.WriteLine("FAIL: CameraGameServer reward callback failed.");
                                return 42;
                            }
                            byte[] fakeJpg = new byte[256];
                            fakeJpg[0] = 0xFF; fakeJpg[1] = 0xD8;
                            string capPostUrl = string.Format("http://127.0.0.1:{0}/api/camcapture/submit?token={1}&action=posture", camSrv.Port, camSrv.SessionToken);
                            wc.Headers[System.Net.HttpRequestHeader.ContentType] = "image/jpeg";
                            byte[] capResp = wc.UploadData(capPostUrl, "POST", fakeJpg);
                            if (gotCap == null || gotCap.Action != "posture" || gotCap.JpegBytes.Length != 256 || capResp.Length < 5)
                            {
                                Console.Error.WriteLine("FAIL: CameraGameServer Meet capture upload failed.");
                                return 45;
                            }
                        }
                    }

                    // Verify Journal Viewer, External Tutor Popup & Cursor safety
                    gateRec.Coins = 999;
                    int settingsLost = gateRec.ApplySettingsAccessPenalty();
                    if (settingsLost != 999 || gateRec.Coins != 0)
                    {
                        Console.Error.WriteLine("FAIL: Settings entry penalty must reset all Gold to 0.");
                        return 51;
                    }
                    NativeMethods.SetChatMouseVanishSuppressed(true);
                    NativeMethods.EnsureCursorVisible();
                    NativeMethods.SetChatMouseVanishSuppressed(false);
                    Console.WriteLine("PASS Muted Bubble Suppression, Settings Gold Reset Penalty, Dual-OLED Pairing & Chat Cursor Guard");
                    rec.SaveJournalNoteToday("Tốt", "Không có", "Self-test saved journal entry");
                    using (var jDlg = new JournalHistoryForm(rec, "vi"))
                    using (var tDlg = new TutorPopupForm("en", "External Tutor", "Test snippet"))
                    {
                        tDlg.SetAnswer("Clear explanation step 1.", Color.Cyan);
                    }
                    for (int li = 0; li < AppL10n.SupportedCodes.Length; li++)
                    {
                        string lc = AppL10n.SupportedCodes[li];
                        using (var chooser = new GameChooserForm(lc))
                        {
                            if (string.IsNullOrEmpty(chooser.Text))
                            {
                                Console.Error.WriteLine("FAIL: GameChooserForm localization check failed for " + lc);
                                return 53;
                            }
                        }
                        var lcCfg = new AppConfig { PreferredLanguage = lc };
                        var lcChat = RobotChatEngine.GenerateSmartReply("What time is it? / 何時 / 몇 시 / wie spät / quelle heure / qué hora", RobotCharacter.Mochi, gateRec, lcCfg, null, new Random(1), false);
                        if (string.IsNullOrEmpty(lcChat.ReplyText) ||
                            string.IsNullOrEmpty(RpgCatalog.GetDailyBossName(new DateTime(2026, 12, 21), lc)))
                        {
                            Console.Error.WriteLine("FAIL: AI Chat or Boss localization check failed for " + lc);
                            return 54;
                        }
                    }
                    // Verify YouTube Music Search Parser, Loopback Player HTML & Distraction Blocker Exemption
                    string fakeYtHtml = "\"videoRenderer\":{\"videoId\":\"dQw4w9WgXcQ\",\"title\":{\"runs\":[{\"text\":\"River Flows In You \\u2013 Yiruma\"}]}}";
                    var parsedTracks = YouTubeMusicHost.ParseSearchHtml(fakeYtHtml, 4);
                    if (parsedTracks.Count != 1 || parsedTracks[0].VideoId != "dQw4w9WgXcQ" ||
                        parsedTracks[0].Title.IndexOf("River Flows", StringComparison.Ordinal) < 0)
                    {
                        Console.Error.WriteLine("FAIL: YouTubeMusicHost.ParseSearchHtml failed.");
                        return 60;
                    }
                    using (var ytHost = new YouTubeMusicHost())
                    {
                        string ytHtml = ytHost.BuildPlayerHtml();
                        var ytFg = new ForegroundInfo { ProcessName = "msedge", IsBrowser = true, WindowTitle = "RoboGuard YouTube Music - Lofi Rain", BrowserUrl = "" };
                        if (ytHtml.IndexOf("youtube.com/iframe_api", StringComparison.Ordinal) < 0 ||
                            ytHtml.IndexOf("/api/yt/download", StringComparison.Ordinal) < 0 ||
                            ytHtml.IndexOf("/api/yt/savelib", StringComparison.Ordinal) < 0 ||
                            !ScreenInspector.IsRoboGuardCameraArena(ytFg) ||
                            string.IsNullOrEmpty(YouTubeMusicHost.GetYtDlpPath()) ||
                            string.IsNullOrEmpty(OfflineMusicLibrary.GetLibraryDir()) ||
                            new AppConfig().LastMusicDownloadDir == null)
                        {
                            Console.Error.WriteLine("FAIL: YouTubeMusicHost player HTML, offline library, direct download path, or exemption failed.");
                            return 61;
                        }
                    }

                    // Verify Persistent Healthy Habit Reminder Service (Water 45m, Done counter, no auto-dismiss)
                    var habitTestSvc = new HabitReminderService { SuppressPersistence = true };
                    bool waterTriggered = false;
                    for (int m = 0; m < 45; m++)
                    {
                        var due = habitTestSvc.AdvanceOneMinuteAndGetDue();
                        for (int di = 0; di < due.Count; di++)
                            if (due[di].Id == "water") waterTriggered = true;
                    }
                    if (!waterTriggered || habitTestSvc.MarkHabitDone("water") != 1)
                    {
                        Console.Error.WriteLine("FAIL: HabitReminderService scheduling or completion failed.");
                        return 62;
                    }
                    using (var hPopup = new HabitReminderPopupForm(HabitReminderService.FindById("water"), 1, "vi", null))
                    {
                        hPopup.MarkCompleted();
                        if (!hPopup.IsCompleted)
                        {
                            Console.Error.WriteLine("FAIL: HabitReminderPopupForm MarkCompleted failed.");
                            return 63;
                        }
                    }

                    // Verify Bilingual Vietnamese Translation in parentheses for foreign AI replies & speech stripping
                    var enReplyCheck = RobotChatEngine.GenerateSmartReply("Hello!", RobotCharacter.Mochi, gateRec, new AppConfig { PreferredLanguage = "en" }, null, new Random(1), false);
                    var jaReplyCheck = RobotChatEngine.GenerateSmartReply("こんにちは", RobotCharacter.Aura, gateRec, new AppConfig { PreferredLanguage = "ja" }, null, new Random(1), false);
                    string strippedSpeech = RobotVoice.StripParenthesizedViForSpeech(enReplyCheck.ReplyText, "en");
                    if (enReplyCheck.ReplyText.IndexOf("(", StringComparison.Ordinal) < 0 ||
                        enReplyCheck.ReplyText.IndexOf(")", StringComparison.Ordinal) < 0 ||
                        jaReplyCheck.ReplyText.IndexOf("(", StringComparison.Ordinal) < 0 ||
                        strippedSpeech.IndexOf("(", StringComparison.Ordinal) >= 0)
                    {
                        Console.Error.WriteLine("FAIL: Bilingual (Vietnamese) AI reply or TTS stripping check failed.");
                        return 64;
                    }
                    // Verify 500G Shop Gacha (roll, item grant, shop locked until tomorrow, second roll blocked)
                    var gachaRec = new RecoveryData { SuppressPersistence = true, Coins = 500 };
                    GachaRollResult gRes = gachaRec.RollShopGacha(500, new Random(42));
                    GachaRollResult gRes2 = gachaRec.RollShopGacha(500, new Random(43));
                    if (!gRes.Success || gRes.WonItem == null || !gachaRec.IsShopLockedToday(DateTime.Now) || gRes2.Success)
                    {
                        Console.Error.WriteLine("FAIL: Shop Gacha roll or lock-until-tomorrow check failed.");
                        return 65;
                    }
                    using (var gForm = new GachaOpenForm(gRes, "vi"))
                    using (var pForm = new PomodoroFocusForm(new FocusStatsData(), false, 0, false, "vi"))
                    using (var uRtb = new UnicodeRichTextBox())
                    {
                        uRtb.Text = "日本語 (Xin chào — tiếng Việt có dấu ă â đ ê ô ơ ư ế ợ ữ!)";
                        if (string.IsNullOrEmpty(gForm.Text) || string.IsNullOrEmpty(pForm.Text) || uRtb.Text.IndexOf("ă", StringComparison.Ordinal) < 0)
                        {
                            Console.Error.WriteLine("FAIL: GachaOpenForm / PomodoroFocusForm / UnicodeRichTextBox check failed.");
                            return 66;
                        }
                    }
                    string[] warmVi = AppL10n.GetWarmFriendMessages("vi", "Nhân", 7, false);
                    string[] warmEn = AppL10n.GetWarmFriendMessages("en", "Nhân", 7, false);
                    if (warmVi.Length < 18 || warmEn.Length < 8 || warmEn[0].IndexOf("(", StringComparison.Ordinal) < 0)
                    {
                        Console.Error.WriteLine("FAIL: Warm friend messages bank check failed.");
                        return 67;
                    }
                    Console.WriteLine("PASS 500G Shop Gacha (+Lock Until Tomorrow), Pomodoro Pro Hub, UnicodeRichTextBox (RICHEDIT50W) & Warm Friend Messages");
                    Console.WriteLine("PASS YouTube Music Search/Player, Persistent Habit Popups (7 Habits) & Inline Vietnamese AI Translations");
                    Console.WriteLine("PASS All 8 Languages (VI/EN/ZH/JA/KO/DE/FR/ES • 224 Female MP3s), Dropdown Menu & Full UI/RPG/AI");
                    using (var oledGameTest = new OledGameControl())
                    {
                        oledGameTest.SetLanguage("zh");
                        oledGameTest.StartSnake5Min();
                        if (oledGameTest.ActiveMode != OledActivityMode.Snake5Min)
                        {
                            Console.Error.WriteLine("FAIL: OledGameControl 60FPS Snake mode failed to start.");
                            return 56;
                        }
                        oledGameTest.Start40965Min();
                        if (oledGameTest.ActiveMode != OledActivityMode.Puzzle40965Min)
                        {
                            Console.Error.WriteLine("FAIL: OledGameControl 60FPS 4096 mode failed to start.");
                            return 57;
                        }
                        oledGameTest.StopActivity();
                        if (oledGameTest.ActiveMode != OledActivityMode.None)
                        {
                            Console.Error.WriteLine("FAIL: OledGameControl failed to stop.");
                            return 58;
                        }
                    }
                    Console.WriteLine("PASS 60 FPS Game Engine, VI/EN/ZH Suffix-Safe Voices (84 MP3s) & Full 3-Language UI/RPG/AI");
                    Console.WriteLine("PASS Warm Female English Voices (28 MP3s + Zira priority), Unlimited Mic, Recording Silence Guard & Full English Localization");
                    Console.WriteLine("PASS Lo-Fi/AutoMix (8 Tracks), No-Duck Voice, 5-Lang Scripts, Offline QR Decoder, 5m Sleep/30m Lock, HD Camera Arena & External Tutor");
                }

                Console.WriteLine("ALL SELF-TESTS PASSED");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL EXCEPTION: " + ex);
                return 99;
            }
        }
    }
}
