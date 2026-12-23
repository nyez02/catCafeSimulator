using System;
using System.Collections.Generic;
using CatCafe.Core;
using UnityEngine;

namespace CatCafe.Data.Configs
{
    [Serializable]
    public class BranchConfigMenuEntry
    {
        public string itemId;
        public string displayName;
        public string iconLabel;
        public float price;
    }

    [Serializable]
    public class BranchConfigEntry
    {
        public string branchId;
        public int branchNumber;
        public string branchName;
        public string themeId;
        public string badgeLabel;
        [TextArea(2, 3)] public string description;
        [TextArea(2, 3)] public string specialMechanicDesc;

        public int requiredStars;
        public float requiredRevenue;
        public int initialUnlockedTables = 2;
        public int maxTables = 4;
        public float shiftDurationSeconds = 90f;
        public float rushHourStartTime = 30f;
        public float rushHourDuration = 25f;
        public float rushHourSpawnInterval = 4f;
        public float targetRevenue1Star = 100f;
        public float targetRevenue2Star = 250f;
        public float targetRevenue3Star = 400f;
        public int completionGems = 12;
        public float completionBonusMoney = 60f;

        public bool hasCheckInCorner;
        public bool hasHeatwaveMechanic;
        public bool hasRoyalCriticVIP;
        public bool hasNightGalaEvent;

        public List<BranchConfigMenuEntry> menuItems = new List<BranchConfigMenuEntry>();
    }

    /// <summary>
    /// ScriptableObject storing balance and progression settings for all 5 cafe branches.
    /// Loads from Resources/Configs/BranchBalanceConfig with automatic runtime fallback defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "BranchBalanceConfig", menuName = "Cat Cafe/Configs/Branch Balance Config")]
    public class BranchBalanceConfig : ScriptableObject
    {
        [Header("5-Branch Progression Definitions")]
        public List<BranchConfigEntry> branches = new List<BranchConfigEntry>();

        [Header("Special Branch Mechanics")]
        public float checkInCooldownSeconds = 20f;
        public int checkInGemReward = 2;
        public float coolingBoostDurationSeconds = 25f;
        public float nightGalaDurationSeconds = 20f;
        public float nightGalaRevenueMultiplier = 3f;

        private static BranchBalanceConfig _cached;

        public static BranchBalanceConfig Default
        {
            get
            {
                if (_cached == null) Reload();
                return _cached;
            }
        }

        public static void Reload()
        {
            _cached = Resources.Load<BranchBalanceConfig>(GameConstants.ResourcesPaths.BranchConfig);
            if (_cached == null)
            {
                _cached = CreateInstance<BranchBalanceConfig>();
                _cached.name = "BranchBalanceConfig (Fallback)";
                _cached.PopulateDefaultsIfEmpty();
            }
            else
            {
                _cached.PopulateDefaultsIfEmpty();
            }
        }

        public void PopulateDefaultsIfEmpty()
        {
            if (branches != null && branches.Count >= 5) return;

            branches = new List<BranchConfigEntry>
            {
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Vintage,
                    branchNumber = 1,
                    branchName = "Tiểu Quán Đầu Ngõ",
                    themeId = "cozy_vintage",
                    badgeLabel = "B1",
                    description = "Quán cà phê mèo ấm cúng đầu tiên trong con hẻm nhỏ gia truyền.",
                    specialMechanicDesc = "Cơ bản: Phục vụ khách, vuốt ve mèo và mở rộng 4 bàn.",
                    requiredStars = 0,
                    requiredRevenue = 0f,
                    initialUnlockedTables = 2,
                    maxTables = 4,
                    shiftDurationSeconds = 90f,
                    rushHourStartTime = 30f,
                    rushHourDuration = 25f,
                    rushHourSpawnInterval = 4f,
                    targetRevenue1Star = 100f,
                    targetRevenue2Star = 250f,
                    targetRevenue3Star = 400f,
                    completionGems = 12,
                    completionBonusMoney = 60f,
                    menuItems = new List<BranchConfigMenuEntry>
                    {
                        new BranchConfigMenuEntry { itemId = "espresso", displayName = "Hắc Phê Cổ Điển", iconLabel = "ESP", price = 15f },
                        new BranchConfigMenuEntry { itemId = "latte_meo", displayName = "Sữa Cà Phê Dấu Trảo", iconLabel = "LAT", price = 22f },
                        new BranchConfigMenuEntry { itemId = "croissant_bo", displayName = "Bánh Sừng Bò Bơ Vàng", iconLabel = "CRO", price = 18f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Sakura,
                    branchNumber = 2,
                    branchName = "Vườn Trà Anh Đào",
                    themeId = "sakura_zen",
                    badgeLabel = "B2",
                    description = "Không gian trà đạo thanh tịnh dưới tán hoa anh đào rơi nhẹ.",
                    specialMechanicDesc = "Góc Ghi Dấu Lưu Niệm: Tương tác nhận thêm Ngọc Trảo.",
                    requiredStars = 3,
                    requiredRevenue = 500f,
                    initialUnlockedTables = 3,
                    maxTables = 6,
                    shiftDurationSeconds = 95f,
                    rushHourStartTime = 30f,
                    rushHourDuration = 25f,
                    rushHourSpawnInterval = 3.6f,
                    targetRevenue1Star = 220f,
                    targetRevenue2Star = 450f,
                    targetRevenue3Star = 700f,
                    completionGems = 18,
                    completionBonusMoney = 120f,
                    hasCheckInCorner = true,
                    menuItems = new List<BranchConfigMenuEntry>
                    {
                        new BranchConfigMenuEntry { itemId = "matcha_latte", displayName = "Lục Trà Anh Đào Sương Sữa", iconLabel = "MAT", price = 28f },
                        new BranchConfigMenuEntry { itemId = "sakura_mochi", displayName = "Bánh Nếp Hoa Đào", iconLabel = "MOC", price = 32f },
                        new BranchConfigMenuEntry { itemId = "houjicha_tea", displayName = "Hồng Trà Rang Thanh Hương", iconLabel = "HOU", price = 26f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Beach,
                    branchNumber = 3,
                    branchName = "Hải Phong Trà Quán",
                    themeId = "tropical_beach",
                    badgeLabel = "B3",
                    description = "Quán ven biển rực nắng với thức uống nhiệt đới mát lạnh.",
                    specialMechanicDesc = "Nắng Nóng: Kích hoạt bảo vật làm mát để giữ khách và mèo hoan hỉ.",
                    requiredStars = 6,
                    requiredRevenue = 1500f,
                    initialUnlockedTables = 4,
                    maxTables = 8,
                    shiftDurationSeconds = 100f,
                    rushHourStartTime = 28f,
                    rushHourDuration = 28f,
                    rushHourSpawnInterval = 3.2f,
                    targetRevenue1Star = 360f,
                    targetRevenue2Star = 700f,
                    targetRevenue3Star = 1050f,
                    completionGems = 24,
                    completionBonusMoney = 200f,
                    hasHeatwaveMechanic = true,
                    menuItems = new List<BranchConfigMenuEntry>
                    {
                        new BranchConfigMenuEntry { itemId = "cold_brew_coconut", displayName = "Cà Phê Dừa Hải Phong", iconLabel = "CLD", price = 36f },
                        new BranchConfigMenuEntry { itemId = "mango_smoothie", displayName = "Sinh Tố Xoài Nắng Biển", iconLabel = "MNG", price = 42f },
                        new BranchConfigMenuEntry { itemId = "passion_soda", displayName = "Trà Chanh Dây Sủi Bọt", iconLabel = "PAS", price = 34f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Royal,
                    branchNumber = 4,
                    branchName = "Tiệm Bánh Hoàng Gia",
                    themeId = "royal_patisserie",
                    badgeLabel = "B4",
                    description = "Phòng trà quý tộc sang trọng với bánh ngọt thượng hạng.",
                    specialMechanicDesc = "Giám Thẩm Quan VIP: Mèo quý tộc hoan hỉ nhân đôi lộc thưởng.",
                    requiredStars = 9,
                    requiredRevenue = 3500f,
                    initialUnlockedTables = 5,
                    maxTables = 10,
                    shiftDurationSeconds = 105f,
                    rushHourStartTime = 26f,
                    rushHourDuration = 30f,
                    rushHourSpawnInterval = 2.9f,
                    targetRevenue1Star = 550f,
                    targetRevenue2Star = 1050f,
                    targetRevenue3Star = 1550f,
                    completionGems = 32,
                    completionBonusMoney = 350f,
                    hasRoyalCriticVIP = true,
                    menuItems = new List<BranchConfigMenuEntry>
                    {
                        new BranchConfigMenuEntry { itemId = "royal_macaron", displayName = "Bánh Hạnh Nhân Hoàng Gia", iconLabel = "MAC", price = 52f },
                        new BranchConfigMenuEntry { itemId = "earl_grey_gold", displayName = "Hồng Trà Bá Tước Kim Quang", iconLabel = "TEA", price = 60f },
                        new BranchConfigMenuEntry { itemId = "truffle_tiramisu", displayName = "Bánh Kem Tiramisu Hoàng Kim", iconLabel = "TIR", price = 56f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Penthouse,
                    branchNumber = 5,
                    branchName = "Vân Đỉnh Trà Các",
                    themeId = "skyline_penthouse",
                    badgeLabel = "B5",
                    description = "Tiệm trà mèo đỉnh cao trên tầng mây nhìn xuống toàn thành phố.",
                    specialMechanicDesc = "Dạ Tiệc Tinh Tú: Kích hoạt sự kiện x3 doanh thu toàn quán.",
                    requiredStars = 12,
                    requiredRevenue = 7000f,
                    initialUnlockedTables = 6,
                    maxTables = 12,
                    shiftDurationSeconds = 110f,
                    rushHourStartTime = 25f,
                    rushHourDuration = 32f,
                    rushHourSpawnInterval = 2.6f,
                    targetRevenue1Star = 850f,
                    targetRevenue2Star = 1600f,
                    targetRevenue3Star = 2400f,
                    completionGems = 45,
                    completionBonusMoney = 600f,
                    hasNightGalaEvent = true,
                    menuItems = new List<BranchConfigMenuEntry>
                    {
                        new BranchConfigMenuEntry { itemId = "skyline_gold_latte", displayName = "Cà Phê Kim Quang Vân Đỉnh", iconLabel = "SKY", price = 75f },
                        new BranchConfigMenuEntry { itemId = "gala_champagne_tea", displayName = "Trà Dạ Tiệc Tinh Tú", iconLabel = "GAL", price = 90f },
                        new BranchConfigMenuEntry { itemId = "starlight_parfait", displayName = "Bánh Kem Ly Ánh Sao", iconLabel = "PAR", price = 82f }
                    }
                }
            };
        }
    }
}
