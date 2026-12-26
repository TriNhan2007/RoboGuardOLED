using System;
using System.Collections.Generic;
using System.Drawing;

namespace RoboGuardOLED
{
    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        UltraRare = 3,
        Epic = 4,
        Velvet = 5,
        Enchanted = 6,
        Legendary = 7,
        Mythical = 8,
        Rainbow = 9,
        NullRarity = 10
    }

    public enum AccessoryVisualKind
    {
        None = 0,
        SportCap,
        FocusBand,
        CatEars,
        CyberHeadset,
        NeonGlasses,
        WizardHat,
        NinjaBand,
        AngelHalo,
        DragonHorns,
        RoyalCrown,
        StarAntenna,
        AngelWings,
        PhoenixCrown,
        VoidBlackHole,
        NullGlitchCrown,
        MedalBadge,
        ShieldBadge,
        RoyalBadge
    }

    public enum DailyBossKind
    {
        Slime = 0,
        Skeleton = 1,
        Wizard = 2,
        Dragon = 3,
        Godzilla = 4,
        Goblin = 5,
        King = 6
    }

    public class DailyBossSpec
    {
        public DailyBossKind Kind { get; set; }
        public string BossName { get; set; }
        public string DayLabel { get; set; }
        public Color PrimaryColor { get; set; }
        public Color SecondaryColor { get; set; }
    }

    public class RpgShopItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public ItemRarity Rarity { get; set; }
        public int BasePrice { get; set; }
        public AccessoryVisualKind VisualKind { get; set; }
        public Color PrimaryColor { get; set; }
        public int MinCleanDaysRequired { get; set; }
        public string RequiredAchievementId { get; set; }
        public bool IsBadgeAccessory { get; set; }
        public bool RequiresRealWorldConfirm { get; set; }
    }

    public class AppVersionEntry
    {
        public string Version { get; set; }
        public string Title { get; set; }
        public string Notes { get; set; }
    }

    public static class CurrencyFormatter
    {
        // Rollover base: reaching 9,999 -> 10,000 promotes 1 unit to the next tier!
        public const long TierBase = 10000;
        public static readonly string[] TierNames = new string[]
        {
            "Đồng", "Bạc", "Vàng", "Kim cương", "Emerald", "Ruby", "Master Coin"
        };

        public static string Format(long rawAmount)
        {
            bool neg = rawAmount < 0;
            long val = neg ? -rawAmount : rawAmount;
            if (val < TierBase)
                return (neg ? "-" : "") + val.ToString("N0") + " Đồng";

            var parts = new List<string>();
            int tier = 0;
            while (val > 0 && tier < TierNames.Length)
            {
                long rem = (tier == TierNames.Length - 1) ? val : (val % TierBase);
                val = (tier == TierNames.Length - 1) ? 0 : (val / TierBase);
                if (rem > 0)
                    parts.Add(rem.ToString("N0") + " " + TierNames[tier]);
                tier++;
            }
            parts.Reverse();
            return (neg ? "-" : "") + string.Join(" ", parts.ToArray());
        }

        public static string FormatCompact(long rawAmount)
        {
            bool neg = rawAmount < 0;
            long val = neg ? -rawAmount : rawAmount;
            int tier = 0;
            while (val >= TierBase && tier < TierNames.Length - 1)
            {
                val /= TierBase;
                tier++;
            }
            return (neg ? "-" : "") + val.ToString("N0") + " " + TierNames[tier];
        }
    }

    public class DailyShopOffer
    {
        public RpgShopItem Item { get; set; }
        public int DailyPrice { get; set; }
        public bool IsFeatured { get; set; }
    }

    public class AuraVisualSpec
    {
        public int Day { get; set; }
        public Color Primary { get; set; }
        public Color Secondary { get; set; }
        public int RingCount { get; set; }
        public int ParticleCount { get; set; }
        public bool HasSparkRays { get; set; }
        public bool HasCrownOrbs { get; set; }
        public string TierName { get; set; }
    }

    public enum QuestDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    public class DailyQuestDef
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public QuestDifficulty Difficulty { get; set; }
        public int XpReward { get; set; }
        public int CoinReward { get; set; }
        public int BossDamage { get; set; }
    }

    public static class RpgCatalog
    {
        public static readonly RpgShopItem[] AllItems = new RpgShopItem[]
        {
            // Common (85 - 125 Gold: Mua được ngay trong ngày 1 nếu chăm chỉ)
            new RpgShopItem { Id = "com_cap", Name = "Mũ Lưỡi Trai Khởi Đầu", Description = "Gọn nhẹ, tinh thần sẵn sàng làm việc", Rarity = ItemRarity.Common, BasePrice = 85, VisualKind = AccessoryVisualKind.SportCap, PrimaryColor = Color.FromArgb(148, 163, 184) },
            new RpgShopItem { Id = "com_band", Name = "Băng Đô Tập Trung", Description = "Giữ cái đầu lạnh suốt cả ngày", Rarity = ItemRarity.Common, BasePrice = 100, VisualKind = AccessoryVisualKind.FocusBand, PrimaryColor = Color.FromArgb(203, 213, 225) },
            new RpgShopItem { Id = "com_ant", Name = "Ăng-ten Tín Hiệu", Description = "Thu sóng tích cực cho Robot OLED", Rarity = ItemRarity.Common, BasePrice = 115, VisualKind = AccessoryVisualKind.StarAntenna, PrimaryColor = Color.FromArgb(148, 163, 184) },

            // Uncommon (175 - 220 Gold: ~1 ngày nhiệm vụ)
            new RpgShopItem { Id = "unc_cat", Name = "Tai Mèo Neon Xanh", Description = "Đáng yêu + nhạy bén chặn xao nhãng", Rarity = ItemRarity.Uncommon, BasePrice = 175, VisualKind = AccessoryVisualKind.CatEars, PrimaryColor = Color.FromArgb(52, 211, 153) },
            new RpgShopItem { Id = "unc_headset", Name = "Tai Nghe Lo-fi Cyber", Description = "Nhịp tập trung sâu không tạp âm", Rarity = ItemRarity.Uncommon, BasePrice = 195, VisualKind = AccessoryVisualKind.CyberHeadset, PrimaryColor = Color.FromArgb(34, 197, 94) },
            new RpgShopItem { Id = "unc_glasses", Name = "Kính Chống Mỏi Mắt", Description = "Ngầu nhẹ mà làm việc vẫn tỉnh táo", Rarity = ItemRarity.Uncommon, BasePrice = 220, VisualKind = AccessoryVisualKind.NeonGlasses, PrimaryColor = Color.FromArgb(74, 222, 128) },

            // Rare (300 - 370 Gold: ~1.5 ngày)
            new RpgShopItem { Id = "rar_wiz", Name = "Mũ Phù Thủy Băng", Description = "Triệu hồi năng lượng học tập cấp tốc", Rarity = ItemRarity.Rare, BasePrice = 300, VisualKind = AccessoryVisualKind.WizardHat, PrimaryColor = Color.FromArgb(56, 189, 248) },
            new RpgShopItem { Id = "rar_ninja", Name = "Băng Trán Ninja Xanh", Description = "Cắt đứt cám dỗ trong chớp mắt (Cần 3 ngày sạch)", Rarity = ItemRarity.Rare, BasePrice = 335, VisualKind = AccessoryVisualKind.NinjaBand, PrimaryColor = Color.FromArgb(14, 165, 233), MinCleanDaysRequired = 3 },
            new RpgShopItem { Id = "rar_halo", Name = "Vòng Ánh Sáng Tinh Khiết", Description = "Tâm trí thanh lọc, nhẹ nhàng bình an", Rarity = ItemRarity.Rare, BasePrice = 370, VisualKind = AccessoryVisualKind.AngelHalo, PrimaryColor = Color.FromArgb(125, 211, 252) },

            // Ultra Rare (460 - 540 Gold: ~2 ngày)
            new RpgShopItem { Id = "ura_glasses", Name = "Kính Hologram Tốc Độ", Description = "Tăng cường phản xạ tập trung cao độ", Rarity = ItemRarity.UltraRare, BasePrice = 460, VisualKind = AccessoryVisualKind.NeonGlasses, PrimaryColor = Color.FromArgb(96, 165, 250) },
            new RpgShopItem { Id = "ura_headset", Name = "Mũ Giáp Không Gian Xanh", Description = "Chặn đứng tiếng ồn mạng xã hội", Rarity = ItemRarity.UltraRare, BasePrice = 510, VisualKind = AccessoryVisualKind.CyberHeadset, PrimaryColor = Color.FromArgb(59, 130, 246) },
            new RpgShopItem { Id = "ura_cat", Name = "Tai Mèo Plasma Sấm Sét", Description = "Cảm biến phát hiện cám dỗ cực nhạy", Rarity = ItemRarity.UltraRare, BasePrice = 540, VisualKind = AccessoryVisualKind.CatEars, PrimaryColor = Color.FromArgb(37, 99, 235) },

            // Epic (660 - 780 Gold: ~3 ngày)
            new RpgShopItem { Id = "epc_dragon", Name = "Sừng Rồng Tím Huyền Bí", Description = "Khí chất chiến binh diệt Boss (Cần Diệt 1 Boss)", Rarity = ItemRarity.Epic, BasePrice = 660, VisualKind = AccessoryVisualKind.DragonHorns, PrimaryColor = Color.FromArgb(168, 85, 247), RequiredAchievementId = "boss_1" },
            new RpgShopItem { Id = "epc_wings", Name = "Đôi Cánh Hologram Tím", Description = "Bay vọt lên khỏi thói quen cũ", Rarity = ItemRarity.Epic, BasePrice = 720, VisualKind = AccessoryVisualKind.AngelWings, PrimaryColor = Color.FromArgb(192, 132, 252) },
            new RpgShopItem { Id = "epc_headset", Name = "Mũ Giáp Cyber Tím", Description = "Chắn 100% nhiễu loạn tâm trí", Rarity = ItemRarity.Epic, BasePrice = 780, VisualKind = AccessoryVisualKind.CyberHeadset, PrimaryColor = Color.FromArgb(217, 70, 239) },

            // Arcane (was Velvet: 920 - 1060)
            new RpgShopItem { Id = "vel_wiz", Name = "Mũ Bí Thuật Huyền Ảo", Description = "Vẻ đẹp bí thuật quý phái rèn kỷ luật thép", Rarity = ItemRarity.Velvet, BasePrice = 1650, VisualKind = AccessoryVisualKind.WizardHat, PrimaryColor = Color.FromArgb(219, 39, 119) },
            new RpgShopItem { Id = "vel_crown", Name = "Vương Miện Bí Thuật Hoàng Gia", Description = "Quyền uy điềm tĩnh (Cần 5 ngày sạch)", Rarity = ItemRarity.Velvet, BasePrice = 2100, VisualKind = AccessoryVisualKind.RoyalCrown, PrimaryColor = Color.FromArgb(244, 114, 182), MinCleanDaysRequired = 5 },

            // Enchanted
            new RpgShopItem { Id = "enc_halo", Name = "Vòng Phù Phép Ngọc Lục", Description = "Ánh sáng ma thuật xua tan mệt mỏi", Rarity = ItemRarity.Enchanted, BasePrice = 4200, VisualKind = AccessoryVisualKind.AngelHalo, PrimaryColor = Color.FromArgb(45, 212, 191) },
            new RpgShopItem { Id = "enc_wings", Name = "Cánh Phù Phép Rừng Sâu", Description = "Tâm hồn thanh thản, học tập siêu bền", Rarity = ItemRarity.Enchanted, BasePrice = 5600, VisualKind = AccessoryVisualKind.AngelWings, PrimaryColor = Color.FromArgb(20, 184, 166) },

            // Legendary (> 9,999 = 1 Bạc+, yêu cầu xác nhận ngoài đời thật)
            new RpgShopItem { Id = "leg_crown", Name = "Vương Miện Hoàng Kim", Description = "Biểu tượng bậc thầy (Cần 7 ngày sạch & Xác nhận thật)", Rarity = ItemRarity.Legendary, BasePrice = 12500, VisualKind = AccessoryVisualKind.RoyalCrown, PrimaryColor = Color.FromArgb(250, 204, 21), MinCleanDaysRequired = 7, RequiresRealWorldConfirm = true },
            new RpgShopItem { Id = "leg_wings", Name = "Cánh Mặt Trời Vàng", Description = "Tỏa sáng hào quang rực rỡ chói lọi", Rarity = ItemRarity.Legendary, BasePrice = 15200, VisualKind = AccessoryVisualKind.AngelWings, PrimaryColor = Color.FromArgb(245, 158, 11), RequiresRealWorldConfirm = true },
            new RpgShopItem { Id = "leg_halo", Name = "Hào Quang Thái Dương", Description = "Sức mạnh kỷ luật bền bỉ không gục ngã", Rarity = ItemRarity.Legendary, BasePrice = 18000, VisualKind = AccessoryVisualKind.AngelHalo, PrimaryColor = Color.FromArgb(251, 191, 36), RequiresRealWorldConfirm = true },

            // Mythic (22,000 - 30,500)
            new RpgShopItem { Id = "myt_phoenix", Name = "Mũ Phượng Hoàng Tái Sinh", Description = "Hóa phượng bất diệt (Cần Diệt 5 Boss & Xác nhận thật)", Rarity = ItemRarity.Mythical, BasePrice = 22000, VisualKind = AccessoryVisualKind.PhoenixCrown, PrimaryColor = Color.FromArgb(251, 113, 133), RequiredAchievementId = "boss_5", RequiresRealWorldConfirm = true },
            new RpgShopItem { Id = "myt_dragon", Name = "Song Sừng Thần Thoại Đỏ", Description = "Áp chế tuyệt đối quái vật cám dỗ", Rarity = ItemRarity.Mythical, BasePrice = 26500, VisualKind = AccessoryVisualKind.DragonHorns, PrimaryColor = Color.FromArgb(244, 63, 94), RequiresRealWorldConfirm = true },
            new RpgShopItem { Id = "myt_wings", Name = "Cánh Lửa Thần Thoại", Description = "Đốt cháy mọi thói quen xấu tức thì", Rarity = ItemRarity.Mythical, BasePrice = 30500, VisualKind = AccessoryVisualKind.AngelWings, PrimaryColor = Color.FromArgb(239, 68, 68), RequiresRealWorldConfirm = true },

            // Rainbow (36,000 - 42,000)
            new RpgShopItem { Id = "rbw_crown", Name = "Vương Miện Cầu Vồng Prismatic", Description = "Tỏa 7 sắc cầu vồng (Cần 14 ngày sạch & Xác nhận thật)", Rarity = ItemRarity.Rainbow, BasePrice = 36000, VisualKind = AccessoryVisualKind.RoyalCrown, PrimaryColor = Color.FromArgb(56, 189, 248), MinCleanDaysRequired = 14, RequiresRealWorldConfirm = true },
            new RpgShopItem { Id = "rbw_wings", Name = "Đôi Cánh Cực Quang 7 Sắc", Description = "Vượt qua thử thách để khoác sắc cầu vồng", Rarity = ItemRarity.Rainbow, BasePrice = 42000, VisualKind = AccessoryVisualKind.AngelWings, PrimaryColor = Color.FromArgb(167, 139, 250), RequiresRealWorldConfirm = true },

            // Null (55,000 - 65,000)
            new RpgShopItem { Id = "nul_crown", Name = "[NULL]_CROWN.exe", Description = "Vương miện hư vô tối thượng (Cần 30 ngày sạch & Xác nhận thật)", Rarity = ItemRarity.NullRarity, BasePrice = 55000, VisualKind = AccessoryVisualKind.NullGlitchCrown, PrimaryColor = Color.FromArgb(232, 121, 249), MinCleanDaysRequired = 30, RequiresRealWorldConfirm = true },
            new RpgShopItem { Id = "nul_void", Name = "[NULL]_VOID_RING", Description = "Lỗ đen kỳ dị (Cần 14 Boss & Xác nhận thật)", Rarity = ItemRarity.NullRarity, BasePrice = 65000, VisualKind = AccessoryVisualKind.VoidBlackHole, PrimaryColor = Color.FromArgb(34, 211, 238), RequiredAchievementId = "boss_14", RequiresRealWorldConfirm = true },

            // Wearable Achievement Badges (Phụ kiện Huy Hiệu Đeo lên OLED nổi!)
            new RpgShopItem { Id = "bdg_rookie", Name = "Huy Hiệu Tân Binh (Đeo)", Description = "Gắn huy chương chiến sĩ lên góc mặt Robot OLED", Rarity = ItemRarity.Uncommon, BasePrice = 130, VisualKind = AccessoryVisualKind.MedalBadge, PrimaryColor = Color.FromArgb(52, 211, 153), RequiredAchievementId = "streak_1", IsBadgeAccessory = true },
            new RpgShopItem { Id = "bdg_boss", Name = "Huy Hiệu Thợ Săn Boss (Đeo)", Description = "Khiên danh dự đeo cho chiến binh từng hạ Boss", Rarity = ItemRarity.Rare, BasePrice = 320, VisualKind = AccessoryVisualKind.ShieldBadge, PrimaryColor = Color.FromArgb(56, 189, 248), RequiredAchievementId = "boss_1", IsBadgeAccessory = true },
            new RpgShopItem { Id = "bdg_flame7", Name = "Huy Hiệu Ngọn Lửa 7 Ngày (Đeo)", Description = "Huy hiệu tuần lễ thép gắn trực tiếp lên OLED nổi", Rarity = ItemRarity.Epic, BasePrice = 680, VisualKind = AccessoryVisualKind.RoyalBadge, PrimaryColor = Color.FromArgb(251, 146, 60), MinCleanDaysRequired = 7, RequiredAchievementId = "streak_7", IsBadgeAccessory = true },
            new RpgShopItem { Id = "bdg_legend30", Name = "Huy Hiệu Huyền Thoại 30 Ngày (Đeo)", Description = "Huy chương 7 sắc đỉnh cao danh vọng trên OLED", Rarity = ItemRarity.Rainbow, BasePrice = 3400, VisualKind = AccessoryVisualKind.RoyalBadge, PrimaryColor = Color.FromArgb(34, 211, 238), MinCleanDaysRequired = 30, RequiredAchievementId = "streak_30", IsBadgeAccessory = true }
        };

        private static readonly DailyQuestDef[] QuestPool = new DailyQuestDef[]
        {
            // DỄ (10 XP, 15 Gold, 15 Boss DMG)
            new DailyQuestDef { Id = "q_e1", Difficulty = QuestDifficulty.Easy, Title = "Uống đủ 2 ly nước lọc mát và hít thở sâu 10 nhịp để đầu óc tỉnh táo hoàn toàn", XpReward = 10, CoinReward = 15, BossDamage = 15 },
            new DailyQuestDef { Id = "q_e2", Difficulty = QuestDifficulty.Easy, Title = "Mở rèm cửa sổ, đứng dậy nhìn ra xa ít nhất 20 mét trong 3 phút để thư giãn mắt", XpReward = 10, CoinReward = 15, BossDamage = 15 },
            new DailyQuestDef { Id = "q_e3", Difficulty = QuestDifficulty.Easy, Title = "Dọn sạch sẽ bàn học / bàn làm việc, sắp xếp gọn gàng dây sạc và cất đồ thừa", XpReward = 10, CoinReward = 15, BossDamage = 15 },
            new DailyQuestDef { Id = "q_e4", Difficulty = QuestDifficulty.Easy, Title = "Rửa mặt bằng nước mát và giãn cơ cổ vai gáy nhẹ nhàng suốt 5 phút", XpReward = 10, CoinReward = 15, BossDamage = 15 },
            new DailyQuestDef { Id = "q_e5", Difficulty = QuestDifficulty.Easy, Title = "Viết ra giấy 3 việc cụ thể bạn muốn hoàn thành trong ngày hôm nay", XpReward = 10, CoinReward = 15, BossDamage = 15 },

            // VỪA (25 XP, 45 Gold, 20 Boss DMG)
            new DailyQuestDef { Id = "q_m1", Difficulty = QuestDifficulty.Medium, Title = "Đi bộ nhanh ngoài trời hoặc leo cầu thang liên tục 15 phút cho cơ thể nóng lên", XpReward = 25, CoinReward = 45, BossDamage = 20 },
            new DailyQuestDef { Id = "q_m2", Difficulty = QuestDifficulty.Medium, Title = "Đọc liền mạch ít nhất 15 trang sách giấy hoặc tài liệu học tập chuyên môn", XpReward = 25, CoinReward = 45, BossDamage = 20 },
            new DailyQuestDef { Id = "q_m3", Difficulty = QuestDifficulty.Medium, Title = "Để điện thoại ở chế độ im lặng xa tầm tay và tập trung làm việc sâu 30 phút", XpReward = 25, CoinReward = 45, BossDamage = 20 },
            new DailyQuestDef { Id = "q_m4", Difficulty = QuestDifficulty.Medium, Title = "Giải quyết dứt điểm 1 đầu việc quan trọng mà bạn đã trì hoãn từ hôm qua", XpReward = 25, CoinReward = 45, BossDamage = 20 },
            new DailyQuestDef { Id = "q_m5", Difficulty = QuestDifficulty.Medium, Title = "Tự chuẩn bị một bữa ăn hoặc thức uống lành mạnh thay cho đồ ngọt / ăn vặt", XpReward = 25, CoinReward = 45, BossDamage = 20 },

            // KHÓ (50 XP, 110 Gold, 30 Boss DMG)
            new DailyQuestDef { Id = "q_h1", Difficulty = QuestDifficulty.Hard, Title = "Hoàn thành 1 buổi tập thể dục nghiêm túc 35–45 phút (hít đất, chạy bộ, gym hoặc plank)", XpReward = 50, CoinReward = 110, BossDamage = 30 },
            new DailyQuestDef { Id = "q_h2", Difficulty = QuestDifficulty.Hard, Title = "Làm việc sâu (Deep Work) 60 phút liên tục vào dự án hoặc môn học cốt lõi không xao nhãng", XpReward = 50, CoinReward = 110, BossDamage = 30 },
            new DailyQuestDef { Id = "q_h3", Difficulty = QuestDifficulty.Hard, Title = "Giữ kỷ luật tuyệt đối không chạm bất kỳ nội dung tiêu cực hay lướt mạng vô thức cả buổi", XpReward = 50, CoinReward = 110, BossDamage = 30 },
            new DailyQuestDef { Id = "q_h4", Difficulty = QuestDifficulty.Hard, Title = "Dành trọn 45 phút học thêm kiến thức mới hoặc thực hành kỹ năng chuyên môn khó", XpReward = 50, CoinReward = 110, BossDamage = 30 },
            new DailyQuestDef { Id = "q_h5", Difficulty = QuestDifficulty.Hard, Title = "Cam kết rời màn hình trước 22:45 tối nay và đặt điện thoại xa giường ngủ qua đêm", XpReward = 50, CoinReward = 110, BossDamage = 30 }
        };

        private static readonly string[] BossNames = new string[]
        {
            "Bóng Ma Xao Nhãng", "Slime Cám Dỗ Tím", "Quái Vật Lướt Vô Thức",
            "Ác Quỷ Trì Hoãn", "Ảo Ảnh Đêm Khuya", "Bọ Hung Mất Tập Trung",
            "Golem Lười Biếng", "Rồng Đỏ Bốc Đồng"
        };

        public static string GetRarityLabel(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return "COMMON";
                case ItemRarity.Uncommon: return "UNCOMMON";
                case ItemRarity.Rare: return "RARE";
                case ItemRarity.UltraRare: return "ULTRA RARE";
                case ItemRarity.Epic: return "EPIC";
                case ItemRarity.Velvet: return "ARCANE";
                case ItemRarity.Enchanted: return "ENCHANTED";
                case ItemRarity.Legendary: return "LEGENDARY";
                case ItemRarity.Mythical: return "MYTHIC";
                case ItemRarity.Rainbow: return "PRISMATIC";
                default: return "MASTER";
            }
        }

        public const string GachaRatesSummary = "Tỷ lệ Gacha: Common 55% • Uncommon 25% • Rare 12% • Epic 5.5% • Legendary 2% • Mythic 0.5%";

        public const string LatestVersion = "7";

        public static string NormalizeVersion(string v)
        {
            string s = (v ?? "").Trim().TrimStart('v', 'V');
            if (s == "1.0.0") return "1";
            if (s == "2.5.0") return "2";
            if (s == "3.0.0") return "3";
            if (s == "4.0.0") return "4";
            if (s == "22.12.26" || string.IsNullOrEmpty(s)) return LatestVersion;
            return s;
        }

        public static readonly AppVersionEntry[] VersionHistory = new AppVersionEntry[]
        {
            new AppVersionEntry { Version = "1", Title = "Khởi đầu RoboGuard OLED", Notes = "Màn hình OLED vector biểu cảm, quét URL/OCR cơ bản và phát giọng nói Windows." },
            new AppVersionEntry { Version = "2", Title = "Người Bạn Đồng Hành RPG", Notes = "Thêm 7 Boss theo ngày trong tuần, 365 Hào quang, nhiệm vụ thực tế & kho 100 ảnh động vật cute." },
            new AppVersionEntry { Version = "3", Title = "Đa ngôn ngữ & AI Chat", Notes = "224 giọng nữ nhúng sẵn (8 ngôn ngữ), Chat Gemini AI, Camera AI, QR Decoder và Pomodoro Pro." },
            new AppVersionEntry { Version = "4", Title = "Kho nhạc Offline OLED", Notes = "Tích hợp tìm/tải nhạc thẳng về máy, Kho nhạc Offline không cần mạng & tự nhắc thói quen sức khỏe." },
            new AppVersionEntry { Version = "5", Title = "Bản Nâng Cấp Toàn Diện", Notes = "Paint nổi OLED, Lịch & Kế hoạch 10 năm, Pomodoro chuyển cảnh kiểu Nhật, Spotify Offline Music, Asteroid/Cờ vua/Cờ tướng, Học ngôn ngữ theo tuổi, Vault AES+HMAC, Chống trộm Camera AI, Quét Virus SHA-256 & Dev Admin." },
            new AppVersionEntry { Version = "6", Title = "Chống Trộm Thông Minh & Cloudflare Dev Relay", Notes = "Nhận diện nghiêng/di chuyển laptop bằng 10 ô viền nền đồng hướng, còi 10s + AI tự nói 'Có trộm!', chạy ngầm khi thu nhỏ Taskbar, Dev Studio tự code/AI code .rgmod + giám sát màn hình live qua Cloudflare Workers." },
            new AppVersionEntry { Version = "7", Title = "Hoàn Thiện Kho Nhạc, Game & Version Thật", Notes = "Bản hiện tại: + Playlist dropdown, bỏ gắn mặc định 'Chill', cắt nhạc Windows native (không cần ffmpeg), Lyrics tự tìm LRCLIB xuống dòng chuẩn, bấm thanh thời gian & phím ←/→ tua 5s, lọc theo loại, Asteroid bay ngang, Cờ vua & Cờ tướng luật chuẩn + AI Alpha-Beta/PST, bịt lỗ hổng âm tiền nút đỏ, chuyển đổi version thật theo số 1, 2, 3..." }
        };

        public static Color GetRarityColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return Color.FromArgb(148, 163, 184);
                case ItemRarity.Uncommon: return Color.FromArgb(34, 197, 94);
                case ItemRarity.Rare: return Color.FromArgb(56, 189, 248);
                case ItemRarity.UltraRare: return Color.FromArgb(59, 130, 246);
                case ItemRarity.Epic: return Color.FromArgb(168, 85, 247);
                case ItemRarity.Velvet: return Color.FromArgb(219, 39, 119);
                case ItemRarity.Enchanted: return Color.FromArgb(45, 212, 191);
                case ItemRarity.Legendary: return Color.FromArgb(250, 204, 21);
                case ItemRarity.Mythical: return Color.FromArgb(251, 113, 133);
                case ItemRarity.Rainbow: return Color.FromArgb(34, 211, 238);
                default: return Color.FromArgb(232, 121, 249);
            }
        }

        public static RpgShopItem[] GetAllItems() { return AllItems; }

        public static RpgShopItem FindItemById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < AllItems.Length; i++)
                if (string.Equals(AllItems[i].Id, id, StringComparison.Ordinal)) return AllItems[i];
            return null;
        }

        public static List<DailyQuestDef> GetDailyQuestsForDate(DateTime date)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var rng = new Random(seed ^ 0x5A3C);

            var easy = new List<DailyQuestDef>();
            var med = new List<DailyQuestDef>();
            var hard = new List<DailyQuestDef>();
            for (int i = 0; i < QuestPool.Length; i++)
            {
                if (QuestPool[i].Difficulty == QuestDifficulty.Easy) easy.Add(QuestPool[i]);
                else if (QuestPool[i].Difficulty == QuestDifficulty.Medium) med.Add(QuestPool[i]);
                else hard.Add(QuestPool[i]);
            }
            ShuffleList(easy, rng);
            ShuffleList(med, rng);
            ShuffleList(hard, rng);

            // 2 Easy (15*2=30 dmg) + 2 Medium (20*2=40 dmg) + 1 Hard (30 dmg) = 100 Boss HP total!
            var result = new List<DailyQuestDef>(5);
            if (easy.Count >= 2) { result.Add(easy[0]); result.Add(easy[1]); }
            if (med.Count >= 2) { result.Add(med[0]); result.Add(med[1]); }
            if (hard.Count >= 1) result.Add(hard[0]);
            return result;
        }

        private static void ShuffleList<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }

        public static string GetAchievementDisplayName(string id, string lang = "vi")
        {
            if (string.IsNullOrEmpty(id)) return "";
            string l = AppL10n.NormalizeCode(lang);
            switch (id)
            {
                case "streak_1": return AppL10n.Pick(l, "Khởi đầu 1 ngày", "Day 1 Starter", "第1天启航", "1日目スタート", "1일차 시작", "Tag-1-Starter", "Départ Jour 1", "Inicio Día 1");
                case "streak_3": return AppL10n.Pick(l, "3 Ngày Kiên Định", "3-Day Steadfast", "3天坚定", "3日間継続", "3일 연속", "3 Tage Standhaft", "3 Jours Constant", "3 Días Firme");
                case "streak_7": return AppL10n.Pick(l, "Tuần lễ thép 7 ngày", "7-Day Iron Week", "7天钢铁周", "7日鉄壁週間", "7일 강철 주간", "7-Tage-Eisenwoche", "Semaine de Fer 7j", "Semana de Acero 7d");
                case "streak_14": return AppL10n.Pick(l, "2 Tuần Bền Bỉ", "2-Week Resilience", "14天韧性", "2週間達成", "2주 불굴", "2 Wochen Ausdauer", "2 Semaines Fortes", "2 Semanas Fuerte");
                case "streak_30": return AppL10n.Pick(l, "Huyền thoại 30 ngày", "30-Day Legend", "30天传奇", "30日の伝説", "30일의 전설", "30-Tage-Legende", "Légende 30 Jours", "Leyenda 30 Días");
                case "streak_90": return AppL10n.Pick(l, "Chiến thần 90 ngày", "90-Day Guardian", "90天战神", "90日の守護神", "90일 수호신", "90-Tage-Wächter", "Gardien 90 Jours", "Guardián 90 Días");
                case "streak_365": return AppL10n.Pick(l, "Bất bại 365 ngày", "365-Day Invincible", "365天不败", "365日無敵", "365일 무적", "365 Tage Unbesiegbar", "Invincible 365 Jours", "Invencible 365 Días");
                case "urge_5": return AppL10n.Pick(l, "5 lần thắng cơn thèm", "5 Urge Victories", "战胜5次冲动", "誘惑に5回勝利", "충동 5회 극복", "5 Dränge besiegt", "5 Pulsions Vaincues", "5 Impulsos Vencidos");
                case "urge_10": return AppL10n.Pick(l, "10 lần thắng cơn thèm", "10 Urge Victories", "战胜10次冲动", "誘惑に10回勝利", "충동 10회 극복", "10 Dränge besiegt", "10 Pulsions Vaincues", "10 Impulsos Vencidos");
                case "urge_25": return AppL10n.Pick(l, "Lá chắn thép 25 cơn thèm", "25 Urges Shield", "25次冲动护盾", "25回の鉄壁シールド", "25회 극복 방패", "25-Dränge-Schild", "Bouclier 25 Pulsions", "Escudo 25 Impulsos");
                case "boss_1": return AppL10n.Pick(l, "Diệt Boss Đầu Tiên", "First Boss Slayer", "首杀 Boss", "初ボス撃破", "첫 보스 처치", "Erster Boss-Sieger", "1er Boss Vaincu", "1er Jefe Derrotado");
                case "boss_5": return AppL10n.Pick(l, "Diệt Boss 5 ngày", "5 Bosses Defeated", "击败5个 Boss", "ボス5体撃破", "보스 5마리 처치", "5 Bosse besiegt", "5 Boss Vaincus", "5 Jefes Derrotados");
                case "boss_14": return AppL10n.Pick(l, "Chinh Phục 14 Boss", "14 Bosses Conquered", "征服14个 Boss", "ボス14体制覇", "보스 14마리 정복", "14 Bosse erobert", "14 Boss Conquis", "14 Jefes Conquistados");
                case "boss_30": return AppL10n.Pick(l, "Huyền Thoại Diệt Boss 30 Ngày", "30-Day Boss Legend", "30天屠龙传奇", "30日ボス伝説", "30일 보스 전설", "30-Tage-Boss-Legende", "Légende 30 Boss", "Leyenda 30 Jefes");
                case "quest_hard": return AppL10n.Pick(l, "Chinh phục Nhiệm vụ Khó", "Hard Quest Finisher", "完成困难任务", "難関クエスト達成", "어려운 퀘스트 완료", "Schwere Quest geschafft", "Quête Difficile Réussie", "Misión Difícil Cumplida");
                case "quest_hard_5": return AppL10n.Pick(l, "5 Nhiệm Vụ Khó", "5 Hard Quests", "5个困难任务", "難関クエスト5個", "어려운 퀘스트 5개", "5 Schwere Quests", "5 Quêtes Difficiles", "5 Misiones Difíciles");
                case "pomodoro_5": return AppL10n.Pick(l, "5 phiên Pomodoro", "5 Pomodoro Sessions", "5轮番茄钟", "ポモドーロ5回", "뽀모도로 5회", "5 Pomodoro-Sitzungen", "5 Sessions Pomodoro", "5 Sesiones Pomodoro");
                case "pomodoro_20": return AppL10n.Pick(l, "20 Phiên Deep Work", "20 Deep Work Sessions", "20轮深度专注", "ディープワーク20回", "딥워크 20회", "20 Deep-Work-Sitzungen", "20 Sessions Deep Work", "20 Sesiones Deep Work");
                case "game_pro": return AppL10n.Pick(l, "Cao Thủ Tập Trung (>=250đ)", "Focus Pro (>=250)", "专注高手 (>=250分)", "集中マスター (>=250)", "집중 고수 (>=250)", "Fokus-Profi (>=250)", "Pro du Focus (>=250)", "Experto Enfoque (>=250)");
                case "game_10": return AppL10n.Pick(l, "10 Ván Rèn Não OLED", "10 OLED Brain Games", "10局 OLED 健脑", "OLED脳トレ10回", "OLED 두뇌게임 10판", "10 OLED-Denkspiele", "10 Jeux Cérébraux OLED", "10 Juegos Mentales OLED");
                default: return id;
            }
        }

        public static string GetDailyQuestTitle(DailyQuestDef q, string lang = "vi")
        {
            if (q == null) return "";
            string l = AppL10n.NormalizeCode(lang);
            if (l == "vi") return q.Title;
            switch (q.Id)
            {
                case "q_e1": return AppL10n.Pick(l, q.Title, "Drink 2 full glasses of cool water and take 10 deep breaths to refresh your mind", "喝满两杯凉白开并深呼吸 10 次让头脑彻底清醒", "冷たい水を2杯飲み、深呼吸を10回して頭をすっきりさせる", "시원한 물 2잔을 마시고 심호흡 10회로 정신을 맑게 하기", "2 Gläser kühles Wasser trinken und 10-mal tief durchatmen", "Boire 2 grands verres d'eau et respirer profondément 10 fois", "Beber 2 vasos de agua y hacer 10 respiraciones profundas");
                case "q_e2": return AppL10n.Pick(l, q.Title, "Look away at least 20 meters out the window for 3 minutes to relax your eyes", "打开窗帘远眺 20 米外 3 分钟放松双眼", "窓の外20m以上先を3分間眺めて目を休める", "창밖 20m 이상 먼 곳을 3분간 바라보며 눈 휴식하기", "3 Minuten mindestens 20 m aus dem Fenster blicken (Augenpflege)", "Regarder au loin par la fenêtre 3 minutes pour reposer les yeux", "Mirar a lo lejos por la ventana 3 minutos para descansar la vista");
                case "q_e3": return AppL10n.Pick(l, q.Title, "Clear and organize your study desk, tuck cables neatly, and remove clutter", "整理书桌/工作台，理顺充电线并收好杂物", "机の上を整理し、ケーブルをまとめてスッキリさせる", "책상을 정돈하고 케이블과 잡동사니 깔끔히 치우기", "Schreibtisch aufräumen, Kabel ordnen und Unordnung beseitigen", "Ranger son bureau, organiser les câbles et dégager l'espace", "Ordenar el escritorio, acomodar cables y quitar el desorden");
                case "q_e4": return AppL10n.Pick(l, q.Title, "Splash cool water on your face and gently stretch your neck & shoulders for 5 minutes", "用冷水洗脸并轻柔拉伸肩颈 5 分钟", "冷水で顔を洗い、首と肩を5分間やさしくストレッチ", "찬물로 세수하고 목과 어깨를 5분간 부드럽게 스트레칭하기", "Gesicht kalt abwaschen und 5 Min. Nacken & Schultern dehnen", "Se rafraîchir le visage et étirer nuque et épaules 5 minutes", "Lavarse la cara con agua fría y estirar cuello y hombros 5 min");
                case "q_e5": return AppL10n.Pick(l, q.Title, "Write down on paper 3 concrete tasks you want to finish today", "在纸上写下今天最想完成的 3 件具体事项", "今日やり遂げたい具体的な3つの作業を紙に書き出す", "오늘 꼭 끝내고 싶은 구체적인 할 일 3가지 종이에 적기", "3 konkrete Aufgaben für heute auf Papier aufschreiben", "Écrire sur papier 3 tâches précises à accomplir aujourd'hui", "Escribir en papel 3 tareas concretas para completar hoy");
                case "q_m1": return AppL10n.Pick(l, q.Title, "Take a brisk walk outdoors or climb stairs continuously for 15 minutes", "户外快走或连续爬楼梯 15 分钟让身体发热活力满满", "屋外を早歩きするか階段を上り下りして15分間体を動かす", "야외 빠르게 걷기 또는 계단 오르기 15분 연속 운동하기", "15 Minuten draußen zügig spazieren oder Treppen steigen", "Marcher d'un pas vif dehors ou monter des escaliers 15 min", "Caminar rápido al aire libre o subir escaleras 15 minutos");
                case "q_m2": return AppL10n.Pick(l, q.Title, "Read at least 15 pages of a physical book or focused study material", "专注连续阅读纸质书或专业资料至少 15 页", "紙の本または学習資料を集中して15ページ以上読む", "종이책이나 학습 자료를 집중해서 최소 15쪽 이상 읽기", "Mindestens 15 Seiten eines Buchs oder Lerntexts fokussiert lesen", "Lire au moins 15 pages d'un livre papier ou cours sans pause", "Leer al menos 15 páginas de un libro físico o apuntes");
                case "q_m3": return AppL10n.Pick(l, q.Title, "Put your phone on silent far out of reach and do 30 minutes of deep work", "手机静音放远并深度工作 30 分钟", "スマホをマナーモードで離れた場所に置き30分集中作業", "스마트폰을 무음으로 멀리 두고 30분간 딥워크 집중하기", "Handy lautlos weglegen und 30 Minuten konzentriert arbeiten", "Mettre le téléphone loin en silence et travailler 30 min à fond", "Dejar el móvil en silencio lejos y trabajar 30 min sin pausas");
                case "q_m4": return AppL10n.Pick(l, q.Title, "Finish 1 important task you have been postponing since yesterday", "彻底搞定 1 件昨天拖延的重要事项", "昨日から先延ばしにしていた大切な用事を1つ片付ける", "어제부터 미뤄왔던 중요한 일 1가지 완전히 끝내기", "1 wichtige Aufgabe erledigen, die seit gestern liegen blieb", "Terminer 1 tâche importante remise à plus tard depuis hier", "Terminar 1 tarea importante pospuesta desde ayer");
                case "q_m5": return AppL10n.Pick(l, q.Title, "Prepare a healthy meal or drink instead of sugary snacks or junk food", "自己准备一顿健康餐食或饮品代替高糖零食", "甘いお菓子やジャンクフードの代わりに健康的な食事を用意する", "군것질 대신 건강한 식사나 음료를 직접 준비해 먹기", "Eine gesunde Mahlzeit statt zuckerhaltiger Snacks zubereiten", "Préparer un repas ou une boisson saine au lieu de grignoter", "Preparar una comida o bebida saludable en lugar de dulces");
                case "q_h1": return AppL10n.Pick(l, q.Title, "Complete a solid 35-45 min workout (pushups, running, gym, or plank)", "完成 35-45 分钟认真锻炼（俯卧撑、跑步、健身或平板支撑）", "35〜45分間の本格トレーニング（腕立て・ランニング・筋トレ等）を行う", "35~45분간 집중 운동(팔굽혀펴기, 러닝, 헬스 또는 플랭크) 완수하기", "35–45 Min. intensiv trainieren (Liegestütze, Laufen, Gym oder Plank)", "Faire 35 à 45 min de sport sérieux (pompes, course, gainage)", "Completar 35-45 min de ejercicio intenso (flexiones, correr o plancha)");
                case "q_h2": return AppL10n.Pick(l, q.Title, "Do 60 uninterrupted minutes of Deep Work on your core project or subject", "对核心项目或学科连续进行 60 分钟深度工作不分心", "重要プロジェクト・科目に60分間ぶっ通しで集中する", "핵심 프로젝트나 전공 공부를 60분간 방해 없이 몰입하기", "60 Min. ununterbrochenen Deep Work am Hauptprojekt leisten", "Effectuer 60 minutes continues de travail profond sans distraction", "Hacer 60 minutos seguidos de trabajo profundo en tu proyecto");
                case "q_h3": return AppL10n.Pick(l, q.Title, "Stay 100% disciplined with zero adult content or mindless social scrolling", "严守纪律整段时间内绝不触碰任何不良内容或无意识刷屏", "不適切なコンテンツも無意味なSNS巡回もゼロで過ごした", "유해 콘텐츠 및 무의식적 SNS 접속 0회로 완벽한 절제 유지하기", "100 % Disziplin: null Erwachseneninhalte und null sinnloses Scrollen", "Zéro contenu adulte et zéro défilement passif sur les réseaux", "Cero contenido adulto y cero desplazamiento pasivo en redes");
                case "q_h4": return AppL10n.Pick(l, q.Title, "Spend 45 focused minutes learning a new skill or practicing hard problems", "投入 45 分钟系统学习新技能或攻克难题", "45分間集中して新しいスキルや難問の演習に取り組む", "45분 동안 새로운 기술 학습이나 어려운 문제 풀이에 몰두하기", "45 konzentrierte Minuten für eine neue Fähigkeit oder schwere Aufgaben", "Passer 45 min focalisées sur une nouvelle compétence ou exercice difficile", "Dedicar 45 min enfocados a aprender una habilidad o resolver retos");
                case "q_h5": return AppL10n.Pick(l, q.Title, "Step away from screens before 22:45 tonight and leave your phone outside the bedroom", "今晚 22:45 前离开屏幕并将手机放在卧室之外", "今夜22:45前に画面を閉じ、スマホは寝室の外に置いて休む", "오늘 밤 22:45 전 화면을 끄고 스마트폰은 침실 밖에 두기", "Vor 22:45 Uhr Bildschirme ausmachen und Handy außerhalb des Schlafzimmers lassen", "Couper les écrans avant 22h45 et laisser le téléphone hors de la chambre", "Apagar pantallas antes de las 22:45 y dejar el móvil fuera del dormitorio");
                default: return q.Title;
            }
        }

        public static string GetShopItemName(RpgShopItem item, string lang = "vi")
        {
            if (item == null) return "";
            string l = AppL10n.NormalizeCode(lang);
            if (l == "vi") return item.Name;
            switch (item.Id)
            {
                case "com_cap": return AppL10n.Pick(l, item.Name, "Starter Sport Cap", "新手运动鸭舌帽", "スポーツキャップ", "스타터 스포츠 캡", "Starter-Sportkappe", "Casquette Sport Débutant", "Gorra Deportiva Inicial");
                case "com_band": return AppL10n.Pick(l, item.Name, "Focus Headband", "专注头带", "集中ヘッドバンド", "집중 헤어밴드", "Fokus-Stirnband", "Bandeau Focus", "Cinta de Enfoque");
                case "com_ant": return AppL10n.Pick(l, item.Name, "Positive Signal Antenna", "正能量信号天线", "ポジティブアンテナ", "긍정 시그널 안테나", "Positiv-Antenne", "Antenne Signal Positif", "Antena Señal Positiva");
                case "unc_cat": return AppL10n.Pick(l, item.Name, "Neon Emerald Cat Ears", "霓虹翡翠猫耳", "ネオン猫耳", "네온 에메랄드 고양이 귀", "Neon-Katzenohren", "Oreilles de Chat Néon", "Orejas de Gato Neón");
                case "unc_headset": return AppL10n.Pick(l, item.Name, "Lo-Fi Cyber Headset", "Lo-Fi 赛博耳机", "Lo-Fi サイバーヘッドセット", "Lo-Fi 사이버 헤드셋", "Lo-Fi Cyber-Headset", "Casque Cyber Lo-Fi", "Auriculares Cyber Lo-Fi");
                case "unc_glasses": return AppL10n.Pick(l, item.Name, "Anti-Glare Focus Glasses", "防蓝光护目镜", "集中ブルーライト眼鏡", "눈부심 방지 안경", "Fokus-Schutzbrille", "Lunettes Focus Anti-Reflet", "Gafas Enfoque Antirreflejo");
                case "rar_wiz": return AppL10n.Pick(l, item.Name, "Frost Mage Hat", "冰晶魔法师帽", "氷の魔法帽", "서리 마법사 모자", "Frostmagier-Hut", "Chapeau de Mage de Givre", "Sombrero Mago de Hielo");
                case "rar_ninja": return AppL10n.Pick(l, item.Name, "Azure Ninja Band", "蔚蓝忍者护额", "蒼の忍ハチマキ", "푸른 닌자 머리띠", "Azur-Ninjaband", "Bandeau Ninja Azur", "Cinta Ninja Azul");
                case "rar_halo": return AppL10n.Pick(l, item.Name, "Pure Light Halo", "纯净光环", "清浄の光輪", "순수한 빛의 고리", "Heiligenschein des Lichts", "Halo de Lumière Pure", "Halo de Luz Pura");
                case "ura_glasses": return AppL10n.Pick(l, item.Name, "Hologram Reflex Visor", "全息反射目镜", "ホログラムバイザー", "홀로그램 바이저", "Hologramm-Visier", "Visière Hologramme", "Visor Holograma");
                case "ura_headset": return AppL10n.Pick(l, item.Name, "Space Helm Blue", "深空蓝头盔", "スペースヘルム・ブルー", "스페이스 헬름 블루", "Raumhelm Blau", "Casque Spatial Bleu", "Casco Espacial Azul");
                case "ura_cat": return AppL10n.Pick(l, item.Name, "Plasma Storm Cat Ears", "等离子风暴猫耳", "プラズマ嵐の猫耳", "플라즈마 고양이 귀", "Plasmasturm-Katzenohren", "Oreilles Chat Plasma", "Orejas Gato Plasma");
                case "epc_dragon": return AppL10n.Pick(l, item.Name, "Mystic Violet Dragon Horns", "幻紫神龙双角", "神秘の紫竜角", "신비한 보라 드래곤 뿔", "Mystische Drachenhörner", "Cornes de Dragon Violet", "Cuernos Dragón Violeta");
                case "epc_wings": return AppL10n.Pick(l, item.Name, "Violet Hologram Wings", "幻紫全息光翼", "紫のホログラム翼", "보라빛 홀로그램 날개", "Violette Hologramm-Flügel", "Ailes Hologramme Violet", "Alas Holograma Violeta");
                case "epc_headset": return AppL10n.Pick(l, item.Name, "Violet Cyber Helm", "幻紫赛博战盔", "バイオレット・サイバー兜", "바이올렛 사이버 헬름", "Violetter Cyber-Helm", "Casque Cyber Violet", "Casco Cyber Violeta");
                case "vel_wiz": return AppL10n.Pick(l, item.Name, "Crimson Velvet Wizard Hat", "绯红天鹅绒法师帽", "深紅ベルベット魔法帽", "진홍 벨벳 마법사 모자", "Karmesin-Samt-Magierhut", "Chapeau Velours Pourpre", "Sombrero Terciopelo Carmesí");
                case "vel_crown": return AppL10n.Pick(l, item.Name, "Royal Velvet Crown", "皇家天鹅绒王冠", "ロイヤルベルベット王冠", "로얄 벨벳 왕관", "Königliche Samtkrone", "Couronne de Velours Royal", "Corona Terciopelo Real");
                case "enc_halo": return AppL10n.Pick(l, item.Name, "Emerald Enchanted Halo", "附魔翡翠圣环", "翡翠のエンチャント光輪", "마법 에메랄드 후광", "Verzauberter Smaragd-Halo", "Halo Enchanté Émeraude", "Halo Encantado Esmeralda");
                case "enc_wings": return AppL10n.Pick(l, item.Name, "Deep Forest Enchanted Wings", "秘境森林附魔羽翼", "深緑のエンチャント翼", "깊은 숲 마법 날개", "Wald-Verzauberungsflügel", "Ailes Enchantées Forêt", "Alas Encantadas Bosque");
                case "leg_crown": return AppL10n.Pick(l, item.Name, "Golden Sovereign Crown", "黄金至尊皇冠", "黄金の覇者王冠", "황금 군주 왕관", "Goldene Herrscherkrone", "Couronne Souveraine Or", "Corona Soberana Dorada");
                case "leg_wings": return AppL10n.Pick(l, item.Name, "Solar Gold Wings", "耀日黄金双翼", "太陽の黄金翼", "태양의 황금 날개", "Goldene Sonnenflügel", "Ailes d'Or Solaire", "Alas Doradas Solares");
                case "leg_halo": return AppL10n.Pick(l, item.Name, "Sunburst Halo", "烈日圣辉光环", "陽光バースト光輪", "태양광 후광", "Sonnenglut-Halo", "Halo Éclat Solaire", "Halo Destello Solar");
                case "myt_phoenix": return AppL10n.Pick(l, item.Name, "Phoenix Rebirth Crown", "涅槃凤凰神冠", "不死鳥の転生王冠", "불사조 부활 왕관", "Phönix-Wiedergeburt-Krone", "Couronne Phénix Renaissance", "Corona Renacer Fénix");
                case "myt_dragon": return AppL10n.Pick(l, item.Name, "Mythic Crimson Dragon Horns", "神话炽焰龙角", "神話の紅蓮竜角", "신화 홍염 드래곤 뿔", "Mythische Purpur-Drachenhörner", "Cornes Dragon Mythique", "Cuernos Dragón Mítico");
                case "myt_wings": return AppL10n.Pick(l, item.Name, "Mythic Flame Wings", "神话赤焰圣翼", "神話の紅炎翼", "신화 불꽃 날개", "Mythische Flammenflügel", "Ailes de Flamme Mythiques", "Alas de Llama Míticas");
                case "rbw_crown": return AppL10n.Pick(l, item.Name, "Prismatic Rainbow Crown", "七彩棱镜皇冠", "虹色プリズム王冠", "무지개 프리즘 왕관", "Prismatische Regenbogenkrone", "Couronne Arc-en-ciel", "Corona Arcoíris Prismática");
                case "rbw_wings": return AppL10n.Pick(l, item.Name, "7-Color Aurora Wings", "极光七彩神翼", "七色オーロラの翼", "7색 오로라 날개", "7-Farben-Aurora-Flügel", "Ailes Aurore 7 Couleurs", "Alas Aurora 7 Colores");
                case "nul_crown": return "[NULL]_CROWN.exe";
                case "nul_void": return "[NULL]_VOID_RING";
                case "bdg_rookie": return AppL10n.Pick(l, item.Name, "Rookie Medal (Wearable)", "1日新手勋章（可佩戴）", "1日目ルーキー勲章", "1일차 루키 훈장", "Anfänger-Medaille", "Médaille Débutant", "Medalla Novato");
                case "bdg_boss": return AppL10n.Pick(l, item.Name, "Boss Slayer Shield (Wearable)", "Boss 猎手之盾（可佩戴）", "ボス撃破の盾", "보스 슬레이어 방패", "Boss-Jäger-Schild", "Bouclier Chasseur Boss", "Escudo Mataboss");
                case "bdg_flame7": return AppL10n.Pick(l, item.Name, "7-Day Flame Badge (Wearable)", "7日烈焰徽章（可佩戴）", "7日炎のバッジ", "7일 불꽃 배지", "7-Tage-Flammen-Abzeichen", "Badge Flamme 7 Jours", "Insignia Llama 7 Días");
                case "bdg_legend30": return AppL10n.Pick(l, item.Name, "30-Day Rainbow Medal (Wearable)", "30日七彩奖章（可佩戴）", "30日虹色メダル", "30일 무지개 메달", "30-Tage-Regenbogen-Orden", "Médaille Arc-en-ciel 30j", "Medalla Arcoíris 30d");
                default: return item.Name;
            }
        }

        public static string GetShopItemDescription(RpgShopItem item, string lang = "vi")
        {
            if (item == null) return "";
            string l = AppL10n.NormalizeCode(lang);
            if (l == "vi") return item.Description;
            if (item.MinCleanDaysRequired > 0 && !string.IsNullOrEmpty(item.RequiredAchievementId))
            {
                string bdg = GetAchievementDisplayName(item.RequiredAchievementId, l);
                return string.Format(AppL10n.Pick(l, "",
                    "Requires {0} clean days & badge: {1}",
                    "需要连续 {0} 天清醒与徽章：{1}",
                    "クリーン継続 {0} 日＆実績「{1}」が必要",
                    "클린 {0}일 & 배지 '{1}' 필요",
                    "Erfordert {0} saubere Tage & Abzeichen: {1}",
                    "Requiert {0} jours propres & badge : {1}",
                    "Requiere {0} días limpios e insignia: {1}"), item.MinCleanDaysRequired, bdg);
            }
            if (item.MinCleanDaysRequired > 0)
            {
                return string.Format(AppL10n.Pick(l, "",
                    "Wearable RPG gear • Unlocks at {0} clean days",
                    "可佩戴装备 • 连续清醒 {0} 天解锁",
                    "装着可能アイテム • {0}日達成でアンロック",
                    "장착형 장비 • 클린 {0}일 달성 시 해금",
                    "Tragbares Gear • Freischaltung bei {0} sauberen Tagen",
                    "Équipement portable • Débloqué à {0} jours propres",
                    "Equipo equipable • Se desbloquea a los {0} días"), item.MinCleanDaysRequired);
            }
            if (!string.IsNullOrEmpty(item.RequiredAchievementId))
            {
                return string.Format(AppL10n.Pick(l, "",
                    "Unlocks with badge: {0}",
                    "达成徽章解锁：{0}",
                    "実績バッジで解放：{0}",
                    "배지 해금 조건: {0}",
                    "Freischaltung mit Abzeichen: {0}",
                    "Débloqué avec le badge : {0}",
                    "Se desbloquea con insignia: {0}"), GetAchievementDisplayName(item.RequiredAchievementId, l));
            }
            return item.IsBadgeAccessory
                ? AppL10n.Pick(l, item.Description, "Gleaming achievement badge pinned on Floating OLED", "专属成就徽章，可直接佩戴在悬浮 OLED 上", "ミニOLEDに輝く実績バッジを装着", "플로팅 OLED에 빛나는 업적 배지 장착", "Glänzendes Erfolgsabzeichen für Mini-OLED", "Badge brillant épinglé sur l'OLED flottant", "Insignia brillante para el OLED flotante")
                : AppL10n.Pick(l, item.Description, "Glowing cosmetic gear worn on Main & Floating OLED", "炫彩发光饰品，主屏与悬浮 OLED 同步佩戴", "メイン＆ミニOLED両方に光る装飾を装備", "메인·플로팅 OLED에 착용하는 발광 장식", "Leuchtendes Accessoire für Haupt- & Mini-OLED", "Accessoire lumineux porté sur les OLED", "Accesorio luminoso para ambos OLED");
        }

        public static DailyBossSpec GetDailyBossSpec(DateTime date, string lang = "vi")
        {
            string l = AppL10n.NormalizeCode(lang);
            switch (date.DayOfWeek)
            {
                case DayOfWeek.Monday:
                    return new DailyBossSpec { Kind = DailyBossKind.Slime, BossName = AppL10n.Pick(l, "Thứ 2 • Slime Cám Dỗ", "Mon • Temptation Slime", "周一 • 诱惑史莱姆", "月曜 • 誘惑スライム", "월요일 • 유혹 슬라임", "Mo • Versuchungs-Schleim", "Lun • Slime Tentation", "Lun • Slime Tentación"), DayLabel = AppL10n.Pick(l, "Thứ 2", "Mon", "周一", "月曜", "월", "Mo", "Lun", "Lun"), PrimaryColor = Color.FromArgb(168, 85, 247), SecondaryColor = Color.FromArgb(52, 211, 153) };
                case DayOfWeek.Tuesday:
                    return new DailyBossSpec { Kind = DailyBossKind.Skeleton, BossName = AppL10n.Pick(l, "Thứ 3 • Skeleton Thức Khuya", "Tue • Late-Night Skeleton", "周二 • 熬夜骷髅", "火曜 • 夜更かし骸骨", "화요일 • 밤샘 스켈레톤", "Di • Nachteulen-Skelett", "Mar • Squelette Nocturne", "Mar • Esqueleto Nocturno"), DayLabel = AppL10n.Pick(l, "Thứ 3", "Tue", "周二", "火曜", "화", "Di", "Mar", "Mar"), PrimaryColor = Color.FromArgb(226, 232, 240), SecondaryColor = Color.FromArgb(244, 63, 94) };
                case DayOfWeek.Wednesday:
                    return new DailyBossSpec { Kind = DailyBossKind.Wizard, BossName = AppL10n.Pick(l, "Thứ 4 • Phù Thủy Ảo Ảnh", "Wed • Illusion Wizard", "周三 • 幻影巫师", "水曜 • 幻影ウィザード", "수요일 • 환영 마법사", "Mi • Illusions-Zauberer", "Mer • Sorcier d'Illusion", "Mié • Mago de Ilusión"), DayLabel = AppL10n.Pick(l, "Thứ 4", "Wed", "周三", "水曜", "수", "Mi", "Mer", "Mié"), PrimaryColor = Color.FromArgb(139, 92, 246), SecondaryColor = Color.FromArgb(34, 211, 238) };
                case DayOfWeek.Thursday:
                    return new DailyBossSpec { Kind = DailyBossKind.Dragon, BossName = AppL10n.Pick(l, "Thứ 5 • Rồng Lửa Bốc Đồng", "Thu • Impulse Dragon", "周四 • 冲动火龙", "木曜 • 衝動ドラゴン", "목요일 • 충동 드래곤", "Do • Impuls-Drache", "Jeu • Dragon Impulsif", "Jue • Dragón Impulsivo"), DayLabel = AppL10n.Pick(l, "Thứ 5", "Thu", "周四", "木曜", "목", "Do", "Jeu", "Jue"), PrimaryColor = Color.FromArgb(239, 68, 68), SecondaryColor = Color.FromArgb(251, 191, 36) };
                case DayOfWeek.Friday:
                    return new DailyBossSpec { Kind = DailyBossKind.Godzilla, BossName = AppL10n.Pick(l, "Thứ 6 • Godzilla Hỗn Loạn", "Fri • Chaos Godzilla", "周五 • 混沌哥斯拉", "金曜 • 混沌ゴジラ", "금요일 • 혼돈 고질라", "Fr • Chaos-Godzilla", "Ven • Godzilla du Chaos", "Vie • Godzilla del Caos"), DayLabel = AppL10n.Pick(l, "Thứ 6", "Fri", "周五", "金曜", "금", "Fr", "Ven", "Vie"), PrimaryColor = Color.FromArgb(20, 184, 166), SecondaryColor = Color.FromArgb(56, 189, 248) };
                case DayOfWeek.Saturday:
                    return new DailyBossSpec { Kind = DailyBossKind.Goblin, BossName = AppL10n.Pick(l, "Thứ 7 • Goblin Lười Biếng", "Sat • Sloth Goblin", "周六 • 懒惰哥布林", "土曜 • 怠惰ゴブリン", "토요일 • 나태 고블린", "Sa • Faultier-Goblin", "Sam • Gobelin Paresse", "Sáb • Goblin Pereza"), DayLabel = AppL10n.Pick(l, "Thứ 7", "Sat", "周六", "土曜", "토", "Sa", "Sam", "Sáb"), PrimaryColor = Color.FromArgb(34, 197, 94), SecondaryColor = Color.FromArgb(250, 204, 21) };
                default:
                    return new DailyBossSpec { Kind = DailyBossKind.King, BossName = AppL10n.Pick(l, "Chủ Nhật • Vua Hư Vô", "Sun • Void King", "周日 • 虚空之王", "日曜 • 虚無の王", "일요일 • 공허의 왕", "So • König der Leere", "Dim • Roi du Néant", "Dom • Rey del Vacío"), DayLabel = AppL10n.Pick(l, "Chủ Nhật", "Sun", "周日", "日曜", "일", "So", "Dim", "Dom"), PrimaryColor = Color.FromArgb(250, 204, 21), SecondaryColor = Color.FromArgb(219, 39, 119) };
            }
        }

        public static string GetDailyBossName(DateTime date, string lang = "vi")
        {
            return GetDailyBossSpec(date, lang).BossName;
        }

        public static List<DailyShopOffer> GetDailyShopOffers(DateTime date)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var rng = new Random(seed ^ 0x1357);

            // 8 full slots per day: 1 Featured high/mid highlight + 7 curated slots covering beginner-friendly to ultra-rare tiers!
            var offers = new List<DailyShopOffer>(8);
            var used = new HashSet<string>();

            ItemRarity[] slotTiers = new ItemRarity[]
            {
                ItemRarity.Common,
                ItemRarity.Uncommon,
                rng.Next(100) < 55 ? ItemRarity.Rare : ItemRarity.UltraRare,
                rng.Next(100) < 55 ? ItemRarity.Epic : ItemRarity.Velvet,
                rng.Next(100) < 55 ? ItemRarity.Enchanted : ItemRarity.Legendary,
                rng.Next(100) < 60 ? ItemRarity.Mythical : ItemRarity.Rainbow,
                ItemRarity.NullRarity
            };

            // Slot 1: Daily Featured Roll across top & mid rarities
            int roll = rng.Next(100);
            ItemRarity featuredRarity = roll < 16 ? ItemRarity.Uncommon
                : (roll < 32 ? ItemRarity.Rare
                : (roll < 48 ? ItemRarity.UltraRare
                : (roll < 64 ? ItemRarity.Epic
                : (roll < 76 ? ItemRarity.Velvet
                : (roll < 86 ? ItemRarity.Enchanted
                : (roll < 93 ? ItemRarity.Legendary
                : (roll < 97 ? ItemRarity.Mythical
                : (roll < 99 ? ItemRarity.Rainbow : ItemRarity.NullRarity))))))));

            RpgShopItem feat = PickRandomByRarity(featuredRarity, rng, used) ?? AllItems[rng.Next(AllItems.Length)];
            used.Add(feat.Id);
            int featPrice = Math.Max(70, (int)(feat.BasePrice * (0.86 + rng.NextDouble() * 0.24)));
            offers.Add(new DailyShopOffer { Item = feat, DailyPrice = featPrice, IsFeatured = true });

            // Guarantee 1 Wearable Achievement Badge in daily 8-slot rotation so players see & equip badges on OLED!
            var badgePool = new List<RpgShopItem>();
            for (int bi = 0; bi < AllItems.Length; bi++)
                if (AllItems[bi].IsBadgeAccessory && !used.Contains(AllItems[bi].Id)) badgePool.Add(AllItems[bi]);
            if (badgePool.Count > 0)
            {
                RpgShopItem badgeOffer = badgePool[rng.Next(badgePool.Count)];
                used.Add(badgeOffer.Id);
                int bp = Math.Max(70, (int)(badgeOffer.BasePrice * (0.90 + rng.NextDouble() * 0.18)));
                offers.Add(new DailyShopOffer { Item = badgeOffer, DailyPrice = bp, IsFeatured = false });
            }

            for (int ti = 0; ti < slotTiers.Length && offers.Count < 8; ti++)
            {
                RpgShopItem cand = PickRandomByRarity(slotTiers[ti], rng, used);
                if (cand == null) continue;
                used.Add(cand.Id);
                int p = Math.Max(70, (int)(cand.BasePrice * (0.90 + rng.NextDouble() * 0.22)));
                offers.Add(new DailyShopOffer { Item = cand, DailyPrice = p, IsFeatured = false });
            }

            var shuffled = new List<RpgShopItem>(AllItems);
            ShuffleList(shuffled, rng);
            for (int i = 0; i < shuffled.Count && offers.Count < 8; i++)
            {
                if (used.Contains(shuffled[i].Id)) continue;
                used.Add(shuffled[i].Id);
                int price = Math.Max(70, (int)(shuffled[i].BasePrice * (0.90 + rng.NextDouble() * 0.22)));
                offers.Add(new DailyShopOffer { Item = shuffled[i], DailyPrice = price, IsFeatured = false });
            }

            return offers;
        }

        private static RpgShopItem PickRandomByRarity(ItemRarity r, Random rng, HashSet<string> used)
        {
            var pool = new List<RpgShopItem>();
            for (int i = 0; i < AllItems.Length; i++)
                if (AllItems[i].Rarity == r && !used.Contains(AllItems[i].Id)) pool.Add(AllItems[i]);
            if (pool.Count == 0) return null;
            return pool[rng.Next(pool.Count)];
        }

        // Generates 365 unique progressive Aura levels (Day 0 = none; Days 1..365 = unique evolving halos)
        public static AuraVisualSpec GetAuraForDay(int day, string lang = "vi")
        {
            string l = AppL10n.NormalizeCode(lang);
            int d = Math.Max(0, Math.Min(365, day));
            if (d == 0)
            {
                return new AuraVisualSpec
                {
                    Day = 0, Primary = Color.FromArgb(40, 56, 76), Secondary = Color.FromArgb(40, 56, 76),
                    RingCount = 0, ParticleCount = 0, HasSparkRays = false, HasCrownOrbs = false,
                    TierName = AppL10n.Pick(l,
                        "Ngày 0 • Chưa kích hoạt hào quang",
                        "Day 0 • Aura Not Activated",
                        "第0天 • 尚未激活光环",
                        "0日目 • オーラ未発動",
                        "0일차 • 오라 미활성",
                        "Tag 0 • Aura Inaktiv",
                        "Jour 0 • Aura Inactive",
                        "Día 0 • Aura Inactiva")
                };
            }

            // Deterministic HSV hue progression across 365 days + escalating geometry every milestone
            double hue1 = ((d * 29.0) % 360.0);
            double hue2 = (hue1 + 45.0 + (d % 90)) % 360.0;
            int rings = d <= 7 ? 1 : (d <= 30 ? 2 : (d <= 120 ? 3 : 4));
            int particles = Math.Min(14, 2 + d / 24);
            bool rays = d >= 31;
            bool orbs = d >= 90;

            string tier;
            if (d <= 7)
                tier = AppL10n.Pick(l, "Tia Sáng Tân Thủ", "Novice Spark", "新手微光", "新人の輝き", "초보의 불꽃", "Neulings-Funke", "Étincelle Débutant", "Chispa Novata");
            else if (d <= 30)
                tier = AppL10n.Pick(l, "Vầng Hào Quang Bạc", "Silver Halo", "白银光环", "白銀オーラ", "실버 오라", "Silber-Halo", "Halo d'Argent", "Halo Plateado");
            else if (d <= 90)
                tier = AppL10n.Pick(l, "Quầng Sáng Chiến Binh", "Warrior Radiance", "战士光晕", "戦士の輝き", "전사의 광채", "Kriegerglanz", "Éclat du Guerrier", "Resplandor Guerrero");
            else if (d <= 180)
                tier = AppL10n.Pick(l, "Vòng Sao Sử Thi", "Epic Star Ring", "史诗星环", "エピック星環", "에픽 별 고리", "Epischer Sternring", "Anneau Stellaire Épique", "Anillo Estelar Épico");
            else if (d <= 300)
                tier = AppL10n.Pick(l, "Thiên Hà Huyền Thoại", "Legendary Galaxy", "传奇银河", "伝説の銀河", "전설의 은하", "Legendäre Galaxie", "Galaxie Légendaire", "Galaxia Legendaria");
            else
                tier = AppL10n.Pick(l, "Thần Khí Thần Thoại 365", "Mythic 365 Crown", "神话365皇冠", "神話365王冠", "신화 365 왕관", "Mythische 365-Krone", "Couronne Mythique 365", "Corona Mítica 365");

            return new AuraVisualSpec
            {
                Day = d,
                Primary = FromHsv(hue1, 0.85, 0.98),
                Secondary = FromHsv(hue2, 0.80, 0.96),
                RingCount = rings,
                ParticleCount = particles,
                HasSparkRays = rays,
                HasCrownOrbs = orbs,
                TierName = string.Format(AppL10n.Pick(l,
                    "Ngày {0}/365 • {1}", "Day {0}/365 • {1}", "第{0}/365天 • {1}", "{0}/365日目 • {1}", "{0}/365일차 • {1}", "Tag {0}/365 • {1}", "Jour {0}/365 • {1}", "Día {0}/365 • {1}"), d, tier)
            };
        }

        public static Color FromHsv(double h, double s, double v)
        {
            int hi = Convert.ToInt32(Math.Floor(h / 60.0)) % 6;
            double f = h / 60.0 - Math.Floor(h / 60.0);
            int val = (int)(v * 255);
            int p = (int)(v * (1 - s) * 255);
            int q = (int)(v * (1 - f * s) * 255);
            int t = (int)(v * (1 - (1 - f) * s) * 255);
            if (hi == 0) return Color.FromArgb(val, t, p);
            if (hi == 1) return Color.FromArgb(q, val, p);
            if (hi == 2) return Color.FromArgb(p, val, t);
            if (hi == 3) return Color.FromArgb(p, q, val);
            if (hi == 4) return Color.FromArgb(t, p, val);
            return Color.FromArgb(val, p, q);
        }
    }
}
