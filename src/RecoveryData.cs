using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace RoboGuardOLED
{
    [DataContract]
    public class JournalEntry
    {
        [DataMember] public string DateKey { get; set; }
        [DataMember] public string Mood { get; set; }
        [DataMember] public string TriggerTag { get; set; }
        [DataMember] public string Note { get; set; }
        [DataMember] public bool IsCleanDay { get; set; }
        [DataMember] public bool RedPenaltyDay { get; set; }
        [DataMember] public bool CheckedIn { get; set; }
        [DataMember] public List<string> CompletedQuests { get; set; }
        [DataMember] public int BossHpRemaining { get; set; }

        public JournalEntry()
        {
            Mood = "Bình thường";
            TriggerTag = "Không có";
            Note = "";
            IsCleanDay = true;
            BossHpRemaining = 100;
            CompletedQuests = new List<string>();
        }
    }

    [DataContract]
    public class RecoveryData
    {
        [DataMember] public int RpgSchemaVersion { get; set; }
        [DataMember] public string JourneyStartDate { get; set; }
        [DataMember] public string CurrentStreakStartIso { get; set; }
        [DataMember] public int BestStreakDays { get; set; }
        [DataMember] public int TotalCleanDaysCheckedIn { get; set; }
        [DataMember] public int UrgesOvercomeCount { get; set; }
        [DataMember] public int BlockedAttemptsCount { get; set; }
        [DataMember] public int GamesPlayedCount { get; set; }
        [DataMember] public int HighScoreFocusGame { get; set; }
        [DataMember] public int Xp { get; set; }
        [DataMember] public int Coins { get; set; }
        [DataMember] public int AuraDay { get; set; }
        [DataMember] public string LastAuraAdvancedDate { get; set; }
        [DataMember] public string EquippedAccessoryId { get; set; }
        [DataMember] public int PomodoroCompletedCount { get; set; }
        [DataMember] public int BossDefeatedDaysCount { get; set; }
        [DataMember] public int HardQuestsCompletedCount { get; set; }
        [DataMember] public int DailyExitPenaltyCount { get; set; }
        [DataMember] public string DailyExitPenaltyDateKey { get; set; }
        [DataMember] public string ShopLockedDateKey { get; set; }
        [DataMember] public string LastBackupDateKey { get; set; }
        [DataMember] public string SleepUntilUtcIso { get; set; }
        [DataMember] public string SleepLockUntilUtcIso { get; set; }
        [DataMember] public string GameLockUntilUtcIso { get; set; }
        [DataMember] public string NoExitUntilUtcIso { get; set; }
        [DataMember] public string XpBuffUntilUtcIso { get; set; }
        [DataMember] public int GraceFreezeTokens { get; set; }
        [DataMember] public string StreakFrozenDateKey { get; set; }
        [DataMember] public List<string> GachaHistory { get; set; }
        [DataMember] public List<string> UnlockedAchievements { get; set; }
        [DataMember] public List<int> HourlyTriggerCounts { get; set; }
        [DataMember] public List<string> OwnedAccessoryIds { get; set; }
        [DataMember] public List<JournalEntry> Entries { get; set; }

        [IgnoreDataMember]
        public bool SuppressPersistence { get; set; }

        public RecoveryData()
        {
            RpgSchemaVersion = 3;
            ResetToFreshLevelZero(false);
        }

        public void ResetToFreshLevelZero(bool saveNow)
        {
            DateTime now = DateTime.Now;
            RpgSchemaVersion = 3;
            JourneyStartDate = now.ToString("yyyy-MM-dd");
            CurrentStreakStartIso = DateTime.UtcNow.ToString("o");
            BestStreakDays = 0;
            TotalCleanDaysCheckedIn = 0;
            UrgesOvercomeCount = 0;
            BlockedAttemptsCount = 0;
            GamesPlayedCount = 0;
            HighScoreFocusGame = 0;
            Xp = 0;
            Coins = 0;
            AuraDay = 0;
            LastAuraAdvancedDate = "";
            EquippedAccessoryId = "";
            PomodoroCompletedCount = 0;
            BossDefeatedDaysCount = 0;
            HardQuestsCompletedCount = 0;
            DailyExitPenaltyCount = 0;
            DailyExitPenaltyDateKey = "";
            ShopLockedDateKey = "";
            LastBackupDateKey = "";
            SleepUntilUtcIso = "";
            SleepLockUntilUtcIso = "";
            GameLockUntilUtcIso = "";
            NoExitUntilUtcIso = "";
            XpBuffUntilUtcIso = "";
            GraceFreezeTokens = 0;
            StreakFrozenDateKey = "";
            GachaHistory = new List<string>();
            UnlockedAchievements = new List<string>();
            HourlyTriggerCounts = new List<int>(new int[24]);
            OwnedAccessoryIds = new List<string>();
            Entries = new List<JournalEntry>();
            if (saveNow) Save();
        }

        public TimeSpan GetCurrentCleanDuration()
        {
            DateTime start;
            if (DateTime.TryParse(CurrentStreakStartIso, null, System.Globalization.DateTimeStyles.RoundtripKind, out start))
            {
                TimeSpan diff = DateTime.UtcNow - start;
                return diff.TotalSeconds > 0 ? diff : TimeSpan.Zero;
            }
            return TimeSpan.Zero;
        }

        public int GetCurrentCleanDays()
        {
            return (int)GetCurrentCleanDuration().TotalDays;
        }

        public int GetLevel()
        {
            if (Xp >= 1500) return 5;
            if (Xp >= 900) return 4;
            if (Xp >= 500) return 3;
            if (Xp >= 250) return 2;
            if (Xp >= 100) return 1;
            return 0;
        }

        public void GetExpBarProgress(out int level, out int curInLevel, out int neededInLevel)
        {
            level = GetLevel();
            int[] floors = new int[] { 0, 100, 250, 500, 900, 1500, 2500 };
            int lo = floors[Math.Min(level, floors.Length - 2)];
            int hi = floors[Math.Min(level + 1, floors.Length - 1)];
            curInLevel = Math.Max(0, Xp - lo);
            neededInLevel = Math.Max(1, hi - lo);
        }

        public string GetRankTitle(string lang = "vi")
        {
            return AppL10n.GetRankTitle(lang, GetLevel());
        }

        public JournalEntry GetOrCreateTodayEntry()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            for (int i = 0; i < Entries.Count; i++)
            {
                if (string.Equals(Entries[i].DateKey, today, StringComparison.Ordinal))
                {
                    if (Entries[i].CompletedQuests == null) Entries[i].CompletedQuests = new List<string>();
                    if (Entries[i].BossHpRemaining < 0 || Entries[i].BossHpRemaining > 100)
                        Entries[i].BossHpRemaining = Math.Max(0, 100 - Entries[i].CompletedQuests.Count * 20);
                    return Entries[i];
                }
            }

            var entry = new JournalEntry { DateKey = today, BossHpRemaining = 100 };
            Entries.Add(entry);
            return entry;
        }

        public bool CompleteQuestToday(string questId, int xpReward, int coinReward = 25, int bossDmg = 20)
        {
            JournalEntry today = GetOrCreateTodayEntry();
            if (today.CompletedQuests.Contains(questId)) return false;

            today.CompletedQuests.Add(questId);
            int boostedXp = (int)Math.Round(xpReward * GetXpMultiplier(DateTime.UtcNow));
            Xp += boostedXp;
            Coins += coinReward;
            today.BossHpRemaining = Math.Max(0, today.BossHpRemaining - bossDmg);

            if (today.BossHpRemaining == 0 && today.CompletedQuests.Count == 5)
            {
                Xp += 50;
                Coins += 60;
                BossDefeatedDaysCount++;
            }

            var questsToday = RpgCatalog.GetDailyQuestsForDate(DateTime.Now);
            for (int q = 0; q < questsToday.Count; q++)
            {
                if (questsToday[q].Id == questId && questsToday[q].Difficulty == QuestDifficulty.Hard)
                {
                    HardQuestsCompletedCount++;
                    break;
                }
            }

            if (!today.CheckedIn)
            {
                today.CheckedIn = true;
                today.IsCleanDay = true;
                TotalCleanDaysCheckedIn++;
            }

            string todayKey = DateTime.Now.ToString("yyyy-MM-dd");
            if (!string.Equals(LastAuraAdvancedDate, todayKey, StringComparison.Ordinal) && today.IsCleanDay)
            {
                AuraDay = Math.Min(365, AuraDay + 1);
                LastAuraAdvancedDate = todayKey;
            }

            int cleanDays = Math.Max(GetCurrentCleanDays(), TotalCleanDaysCheckedIn);
            if (cleanDays > BestStreakDays) BestStreakDays = cleanDays;
            EvaluateAchievements();
            Save();
            return true;
        }

        public void RecordPomodoroCompleted()
        {
            PomodoroCompletedCount++;
            Xp += 20;
            Coins += 25;
            EvaluateAchievements();
            Save();
        }

        public void RecordTriggerHour(int hour)
        {
            if (HourlyTriggerCounts == null || HourlyTriggerCounts.Count != 24)
                HourlyTriggerCounts = new List<int>(new int[24]);
            if (hour >= 0 && hour < 24) HourlyTriggerCounts[hour]++;
            Save();
        }

        public string GetTriggerInsightSummary()
        {
            int peakHour = -1, peakVal = 0;
            if (HourlyTriggerCounts != null)
            {
                for (int i = 0; i < Math.Min(24, HourlyTriggerCounts.Count); i++)
                {
                    if (HourlyTriggerCounts[i] > peakVal) { peakVal = HourlyTriggerCounts[i]; peakHour = i; }
                }
            }
            var trigFreq = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var moodFreq = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (Entries != null)
            {
                int start = Math.Max(0, Entries.Count - 14);
                for (int i = start; i < Entries.Count; i++)
                {
                    string tg = Entries[i].TriggerTag ?? "";
                    if (!string.IsNullOrEmpty(tg) && tg != "Không có")
                    {
                        int c; trigFreq.TryGetValue(tg, out c); trigFreq[tg] = c + 1;
                    }
                    string md = Entries[i].Mood ?? "";
                    if (!string.IsNullOrEmpty(md))
                    {
                        int c; moodFreq.TryGetValue(md, out c); moodFreq[md] = c + 1;
                    }
                }
            }
            string topTrig = "Chưa ghi nhận nhiều";
            int bestTc = 0;
            foreach (var kv in trigFreq) if (kv.Value > bestTc) { bestTc = kv.Value; topTrig = kv.Key; }
            string hourTxt = peakHour >= 0 ? string.Format("{0:00}:00-{1:00}:59 ({2} lần)", peakHour, peakHour, peakVal) : "Chưa có";
            return string.Format("Giờ dễ xao nhãng: {0} | Tác nhân chính: {1}", hourTxt, topTrig);
        }

        public List<string> EvaluateAchievements()
        {
            if (UnlockedAchievements == null) UnlockedAchievements = new List<string>();
            var newlyUnlocked = new List<string>();
            int cleanDays = Math.Max(GetCurrentCleanDays(), BestStreakDays);
            TryUnlock("streak_1", cleanDays >= 1, newlyUnlocked);
            TryUnlock("streak_3", cleanDays >= 3, newlyUnlocked);
            TryUnlock("streak_7", cleanDays >= 7, newlyUnlocked);
            TryUnlock("streak_14", cleanDays >= 14, newlyUnlocked);
            TryUnlock("streak_30", cleanDays >= 30, newlyUnlocked);
            TryUnlock("streak_90", cleanDays >= 90, newlyUnlocked);
            TryUnlock("streak_365", cleanDays >= 365, newlyUnlocked);
            TryUnlock("urge_5", UrgesOvercomeCount >= 5, newlyUnlocked);
            TryUnlock("urge_10", UrgesOvercomeCount >= 10, newlyUnlocked);
            TryUnlock("urge_25", UrgesOvercomeCount >= 25, newlyUnlocked);
            TryUnlock("boss_1", BossDefeatedDaysCount >= 1, newlyUnlocked);
            TryUnlock("boss_5", BossDefeatedDaysCount >= 5 || Xp >= 500, newlyUnlocked);
            TryUnlock("boss_14", BossDefeatedDaysCount >= 14, newlyUnlocked);
            TryUnlock("boss_30", BossDefeatedDaysCount >= 30, newlyUnlocked);
            TryUnlock("quest_hard", HardQuestsCompletedCount >= 1, newlyUnlocked);
            TryUnlock("quest_hard_5", HardQuestsCompletedCount >= 5, newlyUnlocked);
            TryUnlock("pomodoro_5", PomodoroCompletedCount >= 5, newlyUnlocked);
            TryUnlock("pomodoro_20", PomodoroCompletedCount >= 20, newlyUnlocked);
            TryUnlock("game_pro", HighScoreFocusGame >= 250, newlyUnlocked);
            TryUnlock("game_10", GamesPlayedCount >= 10, newlyUnlocked);
            return newlyUnlocked;
        }

        private void TryUnlock(string id, bool cond, List<string> added)
        {
            if (cond && !UnlockedAchievements.Contains(id))
            {
                UnlockedAchievements.Add(id);
                added.Add(id);
            }
        }

        public int RegisterRepeatKillCooldownSeconds()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (!string.Equals(DailyExitPenaltyDateKey, today, StringComparison.Ordinal))
            {
                DailyExitPenaltyDateKey = today;
                DailyExitPenaltyCount = 0;
            }
            DailyExitPenaltyCount++;
            Save();
            return DailyExitPenaltyCount >= 2 ? 120 : 60;
        }

        public void SaveJournalNoteToday(string mood, string trigger, string note)
        {
            JournalEntry today = GetOrCreateTodayEntry();
            today.Mood = string.IsNullOrWhiteSpace(mood) ? "Bình thường" : mood;
            today.TriggerTag = string.IsNullOrWhiteSpace(trigger) ? "Không có" : trigger;
            today.Note = note ?? "";
            Save();
        }

        public bool IsStreakFrozenToday(DateTime nowLocal)
        {
            return !string.IsNullOrEmpty(StreakFrozenDateKey) &&
                   string.Equals(StreakFrozenDateKey, nowLocal.ToString("yyyy-MM-dd"), StringComparison.Ordinal);
        }

        public bool BuyStreakFreezeToken(int cost = 1500)
        {
            if (Coins < cost) return false;
            Coins -= cost;
            GraceFreezeTokens++;
            Save();
            return true;
        }

        public bool ActivateStreakFreezeToday(DateTime nowLocal)
        {
            if (IsStreakFrozenToday(nowLocal)) return false;
            if (GraceFreezeTokens <= 0) return false;
            GraceFreezeTokens--;
            StreakFrozenDateKey = nowLocal.ToString("yyyy-MM-dd");
            Save();
            return true;
        }

        public void RecordSlipReset(string triggerReason, string note)
        {
            if (IsStreakFrozenToday(DateTime.Now))
            {
                // Grace Mode active today: preserve clean streak & Aura!
                JournalEntry frozenToday = GetOrCreateTodayEntry();
                frozenToday.TriggerTag = "Đang bật Đóng băng chuỗi (Grace Mode)";
                if (!string.IsNullOrWhiteSpace(note)) frozenToday.Note = note;
                Save();
                return;
            }
            int curDays = GetCurrentCleanDays();
            if (curDays > BestStreakDays) BestStreakDays = curDays;

            JournalEntry today = GetOrCreateTodayEntry();
            today.IsCleanDay = false;
            today.TriggerTag = string.IsNullOrWhiteSpace(triggerReason) ? "Cám dỗ bất ngờ" : triggerReason;
            if (!string.IsNullOrWhiteSpace(note)) today.Note = note;

            // Step Aura & Clean Streak back by 1 day only (never wipe back to 0)
            if (AuraDay > 0) AuraDay--;
            DateTime startUtc = ParseUtcIsoOrMin(CurrentStreakStartIso);
            DateTime nowUtc = DateTime.UtcNow;
            if (startUtc != DateTime.MinValue && (nowUtc - startUtc).TotalDays >= 1.0)
                CurrentStreakStartIso = startUtc.AddDays(1).ToString("o");
            else
                CurrentStreakStartIso = nowUtc.ToString("o");
            Save();
        }

        public void RecordUrgeVictory()
        {
            UrgesOvercomeCount++;
            Save();
        }

        public void RecordFocusGameResult(int score)
        {
            GamesPlayedCount++;
            if (score > HighScoreFocusGame) HighScoreFocusGame = score;
            Save();
        }

        public void IncrementBlockedAttempt()
        {
            BlockedAttemptsCount++;
            Save();
        }

        public void ApplyAbnormalTerminationPenalty()
        {
            Coins = Math.Max(0, Coins - 50);
            if (AuraDay > 0) AuraDay--;
            JournalEntry today = GetOrCreateTodayEntry();
            today.TriggerTag = "Tắt ngang Task Manager";
            Save();
        }

        public bool IsShopLockedToday(DateTime nowLocal)
        {
            if (string.IsNullOrEmpty(ShopLockedDateKey)) return false;
            return string.Equals(ShopLockedDateKey, nowLocal.ToString("yyyy-MM-dd"), StringComparison.Ordinal);
        }

        public int ApplySettingsAccessPenalty()
        {
            int lost = Math.Max(0, Coins);
            if (Coins > 0) Coins = 0; // Never reset negative debt up to 0
            Save();
            return lost;
        }

        public void ApplyPaidPermanentExitPenalty()
        {
            RecordSlipReset("Thoát hẳn RoboGuard (Bỏ cuộc)", "");
            JournalEntry today = GetOrCreateTodayEntry();
            today.IsCleanDay = false;
            today.RedPenaltyDay = true;
            if (Coins > 0) Coins = 0; // Never reset negative debt up to 0
            ShopLockedDateKey = DateTime.Now.ToString("yyyy-MM-dd");
            Save();
        }

        public string GetShopRequirementFailureReason(RpgShopItem item)
        {
            if (item == null) return "Vật phẩm không tồn tại.";
            if (OwnedAccessoryIds != null && OwnedAccessoryIds.Contains(item.Id)) return "";
            if (IsShopLockedToday(DateTime.Now)) return "Cửa hàng đã bị khóa hôm nay do bạn thoát hẳn bỏ cuộc.";
            EvaluateAchievements();
            int effectiveDays = Math.Max(GetCurrentCleanDays(), Math.Max(BestStreakDays, AuraDay));
            if (item.MinCleanDaysRequired > 0 && effectiveDays < item.MinCleanDaysRequired)
                return string.Format("Cần đạt ít nhất {0} ngày sạch / hào quang (bạn mới đạt {1} ngày).", item.MinCleanDaysRequired, effectiveDays);
            if (!string.IsNullOrEmpty(item.RequiredAchievementId) &&
                (UnlockedAchievements == null || !UnlockedAchievements.Contains(item.RequiredAchievementId)))
            {
                return string.Format("Cần mở khóa huy hiệu: {0}.", RpgCatalog.GetAchievementDisplayName(item.RequiredAchievementId));
            }
            if (Coins < item.BasePrice && false) return "";
            return "";
        }

        public bool CanMeetItemUnlockRequirements(RpgShopItem item)
        {
            if (item == null) return false;
            if (OwnedAccessoryIds != null && OwnedAccessoryIds.Contains(item.Id)) return true;
            EvaluateAchievements();
            int effectiveDays = Math.Max(GetCurrentCleanDays(), Math.Max(BestStreakDays, AuraDay));
            if (item.MinCleanDaysRequired > 0 && effectiveDays < item.MinCleanDaysRequired) return false;
            if (!string.IsNullOrEmpty(item.RequiredAchievementId) &&
                (UnlockedAchievements == null || !UnlockedAchievements.Contains(item.RequiredAchievementId)))
                return false;
            return true;
        }

        public bool IsNoExitLockedAt(DateTime nowUtc)
        {
            return ParseUtcIsoOrMin(NoExitUntilUtcIso) > nowUtc;
        }

        public TimeSpan GetNoExitRemaining(DateTime nowUtc)
        {
            DateTime u = ParseUtcIsoOrMin(NoExitUntilUtcIso);
            return u > nowUtc ? (u - nowUtc) : TimeSpan.Zero;
        }

        public double GetXpMultiplier(DateTime nowUtc)
        {
            return ParseUtcIsoOrMin(XpBuffUntilUtcIso) > nowUtc ? 1.15 : 1.0;
        }

        public bool ActivateNoExit24Hours(DateTime nowUtc)
        {
            if (IsNoExitLockedAt(nowUtc)) return false;
            NoExitUntilUtcIso = nowUtc.AddHours(24).ToString("o");
            XpBuffUntilUtcIso = nowUtc.AddHours(24).ToString("o");
            Coins += 5000;
            Save();
            return true;
        }

        public int ApplyGuardDisabledPenalty()
        {
            // Explicitly allows negative balance per user rule (-5,000)
            Coins -= 5000;
            Save();
            return Coins;
        }

        public bool BuyAndEquipShopItem(DailyShopOffer offer)
        {
            if (offer == null || offer.Item == null) return false;
            if (OwnedAccessoryIds == null) OwnedAccessoryIds = new List<string>();

            if (OwnedAccessoryIds.Contains(offer.Item.Id))
            {
                EquippedAccessoryId = offer.Item.Id;
                Save();
                return true;
            }

            if (IsShopLockedToday(DateTime.Now)) return false;
            if (!CanMeetItemUnlockRequirements(offer.Item)) return false;
            if (Coins < offer.DailyPrice) return false;
            Coins -= offer.DailyPrice;
            OwnedAccessoryIds.Add(offer.Item.Id);
            EquippedAccessoryId = offer.Item.Id;
            Save();
            return true;
        }

        public GachaRollResult RollShopGacha(int cost, Random rng)
        {
            if (IsShopLockedToday(DateTime.Now))
                return new GachaRollResult { Success = false, ErrorMessage = "Cửa hàng đã bị khóa hôm nay!" };
            if (Coins < cost)
                return new GachaRollResult { Success = false, ErrorMessage = string.Format("Cần {0} Gold để quay Gacha (bạn đang có {1} Gold).", cost, Coins) };
            if (rng == null) rng = new Random();
            if (OwnedAccessoryIds == null) OwnedAccessoryIds = new List<string>();
            if (GachaHistory == null) GachaHistory = new List<string>();

            Coins -= cost;
            ShopLockedDateKey = DateTime.Now.ToString("yyyy-MM-dd");

            // Exact weighted game probabilities:
            // Common 55%, Uncommon 25%, Rare 12%, Epic 5.5%, Legendary 2%, Mythic 0.5%
            double roll = rng.NextDouble() * 100.0;
            ItemRarity tier;
            if (roll < 55.0) tier = ItemRarity.Common;
            else if (roll < 80.0) tier = ItemRarity.Uncommon;
            else if (roll < 92.0) tier = ItemRarity.Rare;
            else if (roll < 97.5) tier = ItemRarity.Epic;
            else if (roll < 99.5) tier = ItemRarity.Legendary;
            else tier = ItemRarity.Mythical;

            var tierItems = new List<RpgShopItem>();
            var unownedTier = new List<RpgShopItem>();
            for (int i = 0; i < RpgCatalog.AllItems.Length; i++)
            {
                RpgShopItem it = RpgCatalog.AllItems[i];
                if (it.Rarity == tier)
                {
                    tierItems.Add(it);
                    if (!OwnedAccessoryIds.Contains(it.Id)) unownedTier.Add(it);
                }
            }
            RpgShopItem won = unownedTier.Count > 0
                ? unownedTier[rng.Next(unownedTier.Count)]
                : (tierItems.Count > 0 ? tierItems[rng.Next(tierItems.Count)] : RpgCatalog.AllItems[rng.Next(RpgCatalog.AllItems.Length)]);

            bool dup = OwnedAccessoryIds.Contains(won.Id);
            int refund = 0;
            if (dup)
            {
                refund = Math.Max(60, Math.Min(350, (int)(won.BasePrice * 0.25)));
                Coins += refund;
            }
            else
            {
                OwnedAccessoryIds.Add(won.Id);
                EquippedAccessoryId = won.Id;
            }

            // Rare bonus chance (8%) to earn a Streak Freeze token from Gacha!
            if (rng.NextDouble() < 0.08)
            {
                GraceFreezeTokens++;
            }

            string histLine = string.Format("[{0:dd/MM HH:mm}] {1} — {2}{3}",
                DateTime.Now, RpgCatalog.GetRarityLabel(won.Rarity), won.Name, dup ? (" (Trùng +" + refund + ")") : "");
            GachaHistory.Insert(0, histLine);
            if (GachaHistory.Count > 40) GachaHistory.RemoveAt(GachaHistory.Count - 1);

            Save();
            return new GachaRollResult
            {
                Success = true,
                WonItem = won,
                WasDuplicate = dup,
                DuplicateGoldRefund = refund
            };
        }

        public bool EquipOwnedAccessory(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                EquippedAccessoryId = "";
                Save();
                return true;
            }
            if (OwnedAccessoryIds != null && OwnedAccessoryIds.Contains(itemId))
            {
                EquippedAccessoryId = itemId;
                Save();
                return true;
            }
            return false;
        }

        public static RecoveryData Load()
        {
            string path = AppConfig.GetRecoveryPath();
            string bakPath = AppConfig.GetRecoveryBackupPath();
            if (!File.Exists(path) && !File.Exists(bakPath))
            {
                var def = new RecoveryData();
                def.Save();
                return def;
            }

            RecoveryData loaded = TryReadRecoveryWithBackups(path);
            if (loaded == null) return new RecoveryData();

            if (loaded.Entries == null) loaded.Entries = new List<JournalEntry>();
            if (loaded.OwnedAccessoryIds == null) loaded.OwnedAccessoryIds = new List<string>();
            if (loaded.UnlockedAchievements == null) loaded.UnlockedAchievements = new List<string>();
            if (loaded.GachaHistory == null) loaded.GachaHistory = new List<string>();
            if (loaded.NoExitUntilUtcIso == null) loaded.NoExitUntilUtcIso = "";
            if (loaded.XpBuffUntilUtcIso == null) loaded.XpBuffUntilUtcIso = "";
            if (loaded.StreakFrozenDateKey == null) loaded.StreakFrozenDateKey = "";
            if (loaded.SleepUntilUtcIso == null) loaded.SleepUntilUtcIso = "";
            if (loaded.SleepLockUntilUtcIso == null) loaded.SleepLockUntilUtcIso = "";
            if (loaded.GameLockUntilUtcIso == null) loaded.GameLockUntilUtcIso = "";
            if (loaded.HourlyTriggerCounts == null || loaded.HourlyTriggerCounts.Count != 24)
                loaded.HourlyTriggerCounts = new List<int>(new int[24]);
            if (loaded.RpgSchemaVersion < 3)
                loaded.ResetToFreshLevelZero(true);
            loaded.EvaluateAchievements();
            return loaded;
        }

        private static RecoveryData TryReadRecoveryWithBackups(string mainPath)
        {
            string plainJson, recoveredFrom;
            if (!LocalVaultCrypto.TryLoadVaultWithRotatingBackups(mainPath, out plainJson, out recoveredFrom))
                return null;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(plainJson);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(RecoveryData));
                    return (RecoveryData)ser.ReadObject(ms);
                }
            }
            catch { return null; }
        }

        private static RecoveryData TryReadRecovery(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            try
            {
                string raw = File.ReadAllText(filePath, Encoding.UTF8);
                string plainJson;
                bool wasEncrypted, tamperDetected;
                if (!LocalVaultCrypto.TryDecryptAndVerify(raw, out plainJson, out wasEncrypted, out tamperDetected))
                    return null;
                byte[] bytes = Encoding.UTF8.GetBytes(plainJson);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(RecoveryData));
                    return (RecoveryData)ser.ReadObject(ms);
                }
            }
            catch { return null; }
        }

        public bool ExportToFile(string destPath)
        {
            try
            {
                Save();
                string src = AppConfig.GetRecoveryPath();
                if (!File.Exists(src)) return false;
                File.Copy(src, destPath, true);
                return true;
            }
            catch { return false; }
        }

        public static RecoveryData ImportFromFile(string srcPath)
        {
            RecoveryData imported = TryReadRecovery(srcPath);
            if (imported == null) return null;
            if (imported.Entries == null) imported.Entries = new List<JournalEntry>();
            if (imported.OwnedAccessoryIds == null) imported.OwnedAccessoryIds = new List<string>();
            if (imported.UnlockedAchievements == null) imported.UnlockedAchievements = new List<string>();
            if (imported.SleepUntilUtcIso == null) imported.SleepUntilUtcIso = "";
            if (imported.SleepLockUntilUtcIso == null) imported.SleepLockUntilUtcIso = "";
            if (imported.GameLockUntilUtcIso == null) imported.GameLockUntilUtcIso = "";
            if (imported.HourlyTriggerCounts == null || imported.HourlyTriggerCounts.Count != 24)
                imported.HourlyTriggerCounts = new List<int>(new int[24]);
            imported.Save();
            return imported;
        }

        public const int TemporarySleepMinutes = 5;
        public const int SleepLockoutMinutes = 30;
        public const int GameDurationMinutes = 5;
        public const int GameLockoutMinutes = 30;

        public DateTime GetGameLockUntilUtc() { return DateTime.MinValue; }

        public bool IsGameLockedAt(DateTime nowUtc)
        {
            return false;
        }

        public TimeSpan GetGameLockRemaining(DateTime nowUtc)
        {
            return TimeSpan.Zero;
        }

        public bool TryClearExpiredGameLock(DateTime nowUtc)
        {
            if (!string.IsNullOrEmpty(GameLockUntilUtcIso))
            {
                GameLockUntilUtcIso = "";
                Save();
            }
            return false;
        }

        public void StartActiveGameSessionLock(DateTime nowUtc)
        {
            GameLockUntilUtcIso = "";
        }

        public void FinishGameAndLock30Min(DateTime nowUtc)
        {
            GameLockUntilUtcIso = "";
            Save();
        }

        public enum SleepToggleOutcome
        {
            StartedSleep5Min,
            WokeUpEarlyLocked30Min,
            BlockedByLock
        }

        private static DateTime ParseUtcIsoOrMin(string iso)
        {
            DateTime dt;
            if (!string.IsNullOrEmpty(iso) &&
                DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out dt))
            {
                return dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
            }
            return DateTime.MinValue;
        }

        public DateTime GetSleepUntilUtc() { return ParseUtcIsoOrMin(SleepUntilUtcIso); }
        public DateTime GetSleepLockUntilUtc() { return ParseUtcIsoOrMin(SleepLockUntilUtcIso); }

        public bool IsSleepingAt(DateTime nowUtc)
        {
            return GetSleepUntilUtc() > nowUtc;
        }

        public bool IsSleepLockedAt(DateTime nowUtc)
        {
            if (IsSleepingAt(nowUtc)) return false;
            return GetSleepLockUntilUtc() > nowUtc;
        }

        public TimeSpan GetSleepRemaining(DateTime nowUtc)
        {
            DateTime until = GetSleepUntilUtc();
            return until > nowUtc ? (until - nowUtc) : TimeSpan.Zero;
        }

        public TimeSpan GetSleepLockRemaining(DateTime nowUtc)
        {
            if (IsSleepingAt(nowUtc)) return TimeSpan.Zero;
            DateTime lockUntil = GetSleepLockUntilUtc();
            return lockUntil > nowUtc ? (lockUntil - nowUtc) : TimeSpan.Zero;
        }

        /// <summary>
        /// Clears an expired 5-minute sleep marker while keeping its 30-minute post-sleep lock intact.
        /// Returns true if sleep just finished naturally.
        /// </summary>
        public bool TryCompleteExpiredSleep(DateTime nowUtc)
        {
            DateTime until = GetSleepUntilUtc();
            if (until != DateTime.MinValue && nowUtc >= until)
            {
                SleepUntilUtcIso = "";
                if (GetSleepLockUntilUtc() == DateTime.MinValue)
                    SleepLockUntilUtcIso = until.AddMinutes(SleepLockoutMinutes).ToString("o");
                Save();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Clears an expired 30-minute sleep lock marker and returns true if it just unlocked.
        /// </summary>
        public bool TryClearExpiredSleepLock(DateTime nowUtc)
        {
            if (IsSleepingAt(nowUtc)) return false;
            DateTime lockUntil = GetSleepLockUntilUtc();
            if (lockUntil != DateTime.MinValue && nowUtc >= lockUntil)
            {
                SleepLockUntilUtcIso = "";
                Save();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Toggles temporary 5-minute sleep:
        /// - If ready: sleeps for 5m and schedules a 30m lock right after the 5m ends.
        /// - If currently sleeping: wakes early and immediately starts a 30m lock to prevent infinite resets.
        /// - If currently locked: rejects and keeps remaining 30m lock.
        /// </summary>
        public SleepToggleOutcome ToggleTemporarySleep(DateTime nowUtc)
        {
            TryCompleteExpiredSleep(nowUtc);
            TryClearExpiredSleepLock(nowUtc);

            if (IsSleepingAt(nowUtc))
            {
                SleepUntilUtcIso = "";
                SleepLockUntilUtcIso = nowUtc.AddMinutes(SleepLockoutMinutes).ToString("o");
                Save();
                return SleepToggleOutcome.WokeUpEarlyLocked30Min;
            }

            if (IsSleepLockedAt(nowUtc))
            {
                return SleepToggleOutcome.BlockedByLock;
            }

            DateTime wakeAt = nowUtc.AddMinutes(TemporarySleepMinutes);
            SleepUntilUtcIso = wakeAt.ToString("o");
            SleepLockUntilUtcIso = wakeAt.AddMinutes(SleepLockoutMinutes).ToString("o");
            Save();
            return SleepToggleOutcome.StartedSleep5Min;
        }

        public void Save()
        {
            if (SuppressPersistence) return;
            try
            {
                string path = AppConfig.GetRecoveryPath();
                string plainJson;
                using (var ms = new MemoryStream())
                {
                    using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
                    {
                        var ser = new DataContractJsonSerializer(typeof(RecoveryData));
                        ser.WriteObject(writer, this);
                    }
                    plainJson = Encoding.UTF8.GetString(ms.ToArray());
                }
                LocalVaultCrypto.SaveVaultWithRotatingBackups(path, plainJson);

                // Weekly auto-backup to recovery.json.bak
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                string bakPath = AppConfig.GetRecoveryBackupPath();
                if (!File.Exists(bakPath) || string.IsNullOrEmpty(LastBackupDateKey) ||
                    (DateTime.Now - DateTime.ParseExact(LastBackupDateKey, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)).TotalDays >= 7)
                {
                    LastBackupDateKey = today;
                    File.Copy(path, bakPath, true);
                }
            }
            catch { }
        }
    }
}
