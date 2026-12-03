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
                    branchName = "Tiem Nho Dau Ngo",
                    themeId = "cozy_vintage",
                    badgeLabel = "B1",
                    description = "Quan ca phe meo am cung dau tien trong con hem nho.",
                    specialMechanicDesc = "Co ban: Phuc vu khach, vuot ve meo va mo rong 4 ban.",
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
                        new BranchConfigMenuEntry { itemId = "espresso", displayName = "Espresso Co Dien", iconLabel = "ESP", price = 15f },
                        new BranchConfigMenuEntry { itemId = "latte_meo", displayName = "Latte Ve Meo", iconLabel = "LAT", price = 22f },
                        new BranchConfigMenuEntry { itemId = "croissant_bo", displayName = "Banh Sung Bo", iconLabel = "CRO", price = 18f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Sakura,
                    branchNumber = 2,
                    branchName = "Vuon Tra Anh Dao",
                    themeId = "sakura_zen",
                    badgeLabel = "B2",
                    description = "Khong gian tra dao thanh tinh duoi tan hoa anh dao.",
                    specialMechanicDesc = "Goc Ghi Dấu Lưu Niệm: Tuong tac nhan them Kim Cuong Meo.",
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
                        new BranchConfigMenuEntry { itemId = "matcha_latte", displayName = "Matcha Latte", iconLabel = "MAT", price = 28f },
                        new BranchConfigMenuEntry { itemId = "sakura_mochi", displayName = "Banh Mochi Anh Dao", iconLabel = "MOC", price = 32f },
                        new BranchConfigMenuEntry { itemId = "houjicha_tea", displayName = "Tra Houjicha Rang", iconLabel = "HOU", price = 26f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Beach,
                    branchNumber = 3,
                    branchName = "Quan Ca Phe Bai Bien",
                    themeId = "tropical_beach",
                    badgeLabel = "B3",
                    description = "Quan ven bien ruc nang voi do uong nhiet doi mat lanh.",
                    specialMechanicDesc = "Nang Nong: Kich hoat may lam mat de giu khach va meo vui ve.",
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
                        new BranchConfigMenuEntry { itemId = "cold_brew_coconut", displayName = "Cold Brew Dua Tuoi", iconLabel = "CLD", price = 36f },
                        new BranchConfigMenuEntry { itemId = "mango_smoothie", displayName = "Sinh To Xoai Bien", iconLabel = "MNG", price = 42f },
                        new BranchConfigMenuEntry { itemId = "passion_soda", displayName = "Soda Chanh Day", iconLabel = "PAS", price = 34f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Royal,
                    branchNumber = 4,
                    branchName = "Tiem Banh Hoang Gia",
                    themeId = "royal_patisserie",
                    badgeLabel = "B4",
                    description = "Phong tra kieu Phap sang trong voi banh ngot thuong hang.",
                    specialMechanicDesc = "VIP Nha Phe Binh: Meo quy toc vui ve nhan doi tip.",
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
                        new BranchConfigMenuEntry { itemId = "royal_macaron", displayName = "Set Macaron Hoang Gia", iconLabel = "MAC", price = 52f },
                        new BranchConfigMenuEntry { itemId = "earl_grey_gold", displayName = "Tra Ba Tuoc Dat Vang", iconLabel = "TEA", price = 60f },
                        new BranchConfigMenuEntry { itemId = "truffle_tiramisu", displayName = "Tiramisu Truffle", iconLabel = "TIR", price = 56f }
                    }
                },
                new BranchConfigEntry
                {
                    branchId = GameConstants.Branches.Penthouse,
                    branchNumber = 5,
                    branchName = "Penthouse Tren May",
                    themeId = "skyline_penthouse",
                    badgeLabel = "B5",
                    description = "Tiem ca phe meo dinh cao tren tang thuong thanh pho.",
                    specialMechanicDesc = "Dạ Tiệc Tinh Tú: Kich hoat su kien x3 doanh thu toan quan.",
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
                        new BranchConfigMenuEntry { itemId = "skyline_gold_latte", displayName = "Skyline Gold Latte", iconLabel = "SKY", price = 75f },
                        new BranchConfigMenuEntry { itemId = "gala_champagne_tea", displayName = "Tra Gala Thuong Hang", iconLabel = "GAL", price = 90f },
                        new BranchConfigMenuEntry { itemId = "starlight_parfait", displayName = "Parfait Anh Sao", iconLabel = "PAR", price = 82f }
                    }
                }
            };
        }
    }
}
