using CatCafe.Localization;
using UnityEngine;

namespace CatCafe.Gacha
{
    /// <summary>
    /// 4 tầng Phẩm Chất gắn trực tiếp lên Mèo và Phụ Kiện trong hệ thống Miêu Duyên Chiêu Triệu.
    /// </summary>
    public enum CatRarity
    {
        Common = 0, // Thường (55%)
        Rare = 1,   // Hiếm (30%)
        Epic = 2,   // Trân Phẩm (12%)
        Mythic = 3  // Thần Phẩm (3%)
    }

    public static class CatRarityHelper
    {
        // Mảng số Linh Hồn Sao cần thiết để đột phá từ 1->2, 2->3, 3->4, 4->5 sao
        private static readonly int[] BreakthroughShardCosts = { 20, 40, 60, 100 };

        public static string GetLocalizedName(CatRarity rarity)
        {
            switch (rarity)
            {
                case CatRarity.Rare:
                    return LocalizationManager.Tr("gacha.rarity.rare", "Hiếm");
                case CatRarity.Epic:
                    return LocalizationManager.Tr("gacha.rarity.epic", "Trân Phẩm");
                case CatRarity.Mythic:
                    return LocalizationManager.Tr("gacha.rarity.mythic", "Thần Phẩm");
                default:
                    return LocalizationManager.Tr("gacha.rarity.common", "Thường");
            }
        }

        public static string GetPassiveSummary(CatRarity rarity)
        {
            switch (rarity)
            {
                case CatRarity.Rare:
                    return LocalizationManager.Tr("gacha.passive.rare", "Nội tại: +10% Lộc Thưởng từ thực khách");
                case CatRarity.Epic:
                    return LocalizationManager.Tr("gacha.passive.epic", "Tuyệt kỹ: +20% lợi tức tại chi nhánh sở trường");
                case CatRarity.Mythic:
                    return LocalizationManager.Tr("gacha.passive.mythic", "Hào quang Linh Miêu: x1.5 doanh thu và Độ Hoan Hỉ");
                default:
                    return LocalizationManager.Tr("gacha.passive.common", "Bồi dưỡng Tu Vi và giữ ấm không gian trà quán");
            }
        }

        /// <summary>
        /// Màu ánh sáng và viền thẻ theo phẩm chất (Xanh Ngọc -> Xanh Lam -> Tím Lưu Ly -> Vàng Kim).
        /// </summary>
        public static Color GetRarityColor(CatRarity rarity)
        {
            switch (rarity)
            {
                case CatRarity.Rare:
                    return new Color(0.31f, 0.76f, 0.97f, 1f); // Xanh Lam Ngọc
                case CatRarity.Epic:
                    return new Color(0.70f, 0.53f, 1.00f, 1f); // Tím Lưu Ly
                case CatRarity.Mythic:
                    return new Color(1.00f, 0.84f, 0.31f, 1f); // Vàng Kim Huyền Thoại
                default:
                    return new Color(0.66f, 0.84f, 0.73f, 1f); // Xanh Ngọc Dịu
            }
        }

        public static int GetDuplicateShardReward(CatRarity rarity)
        {
            switch (rarity)
            {
                case CatRarity.Rare: return 20;
                case CatRarity.Epic: return 40;
                case CatRarity.Mythic: return 80;
                default: return 10;
            }
        }

        public static int GetBreakthroughShardCost(int currentStarLevel)
        {
            if (currentStarLevel < 1 || currentStarLevel >= 5) return 0;
            return BreakthroughShardCosts[currentStarLevel - 1];
        }

        public static CatRarity InferAccessoryRarity(float price)
        {
            if (price >= 300f) return CatRarity.Mythic;
            if (price >= 180f) return CatRarity.Epic;
            if (price >= 95f) return CatRarity.Rare;
            return CatRarity.Common;
        }
    }
}
