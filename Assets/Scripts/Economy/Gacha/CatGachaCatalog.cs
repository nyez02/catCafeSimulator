using System;
using System.Collections.Generic;
using CatCafe.Core;

namespace CatCafe.Gacha
{
    /// <summary>
    /// Danh mục hồ quẻ và các Quẻ Chiêu Triệu (Quẻ Thường Trực + 3 Quẻ Sự Kiện Chi Nhánh xoay vòng).
    /// </summary>
    public static class CatGachaCatalog
    {
        public const string PermanentBannerId = "banner_permanent_mieu_duyen";
        public const string EventSakuraBannerId = "banner_event_sakura";
        public const string EventRoyalBannerId = "banner_event_royal";
        public const string EventSkylineBannerId = "banner_event_skyline";

        public static List<GachaPoolEntry> BuildDefaultPool()
        {
            return new List<GachaPoolEntry>
            {
                // --- THƯỜNG (55%) ---
                new GachaPoolEntry
                {
                    entryId = "cat_common_tam_the",
                    nameKey = "gacha.cat.tam_the",
                    fallbackName = "Tiểu Mèo Tam Thể",
                    rarity = CatRarity.Common,
                    kind = GachaRewardKind.Cat,
                    coatColorHex = "#F3C692",
                    passiveKey = "gacha.passive.common",
                    fallbackPassive = "Bồi dưỡng Tu Vi và giữ ấm không gian trà quán"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_common_muop",
                    nameKey = "gacha.cat.muop",
                    fallbackName = "Mèo Mướp Đầu Ngõ",
                    rarity = CatRarity.Common,
                    kind = GachaRewardKind.Cat,
                    coatColorHex = "#C9A882",
                    passiveKey = "gacha.passive.common",
                    fallbackPassive = "Bồi dưỡng Tu Vi và giữ ấm không gian trà quán"
                },
                new GachaPoolEntry
                {
                    entryId = "elixir_common_minor",
                    nameKey = "gacha.item.elixir_minor",
                    fallbackName = "Linh Đan Tu Vi Sơ Cấp",
                    rarity = CatRarity.Common,
                    kind = GachaRewardKind.CultivationElixir,
                    starExpGrant = 25f,
                    passiveKey = "gacha.item.elixir_minor_desc",
                    fallbackPassive = "Tăng +25 Tu Vi cho toàn bộ đàn mèo trong quán"
                },
                new GachaPoolEntry
                {
                    entryId = "elixir_common_medium",
                    nameKey = "gacha.item.elixir_medium",
                    fallbackName = "Trà Đan Dưỡng Tâm",
                    rarity = CatRarity.Common,
                    kind = GachaRewardKind.CultivationElixir,
                    starExpGrant = 40f,
                    passiveKey = "gacha.item.elixir_medium_desc",
                    fallbackPassive = "Tăng +40 Tu Vi và hồi phục Độ Hoan Hỉ cho đàn mèo"
                },
                new GachaPoolEntry
                {
                    entryId = "acc_common_flower_collar",
                    nameKey = "gacha.acc.flower_collar",
                    fallbackName = "Vòng Cổ Cúc Họa Mi",
                    rarity = CatRarity.Common,
                    kind = GachaRewardKind.Accessory,
                    accessoryId = "flower_collar",
                    starExpGrant = 20f,
                    passiveKey = "gacha.passive.acc_common",
                    fallbackPassive = "Phụ kiện thời trang 3D thanh tao cho mèo cưng"
                },

                // --- HIẾM (30%) ---
                new GachaPoolEntry
                {
                    entryId = "cat_rare_anh_long_ngan",
                    nameKey = "gacha.cat.anh_long_ngan",
                    fallbackName = "Mèo Anh Lam Ngọc",
                    rarity = CatRarity.Rare,
                    kind = GachaRewardKind.Cat,
                    coatColorHex = "#9CB2C9",
                    passiveKey = "gacha.passive.rare",
                    fallbackPassive = "Nội tại: +10% Lộc Thưởng từ thực khách"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_rare_tai_cup",
                    nameKey = "gacha.cat.tai_cup",
                    fallbackName = "Mèo Tai Cụp Bạch Tuyết",
                    rarity = CatRarity.Rare,
                    kind = GachaRewardKind.Cat,
                    coatColorHex = "#FFF5EA",
                    passiveKey = "gacha.passive.rare",
                    fallbackPassive = "Nội tại: +10% Lộc Thưởng từ thực khách"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_rare_xiem",
                    nameKey = "gacha.cat.xiem",
                    fallbackName = "Mèo Xiêm Thanh Nhã",
                    rarity = CatRarity.Rare,
                    kind = GachaRewardKind.Cat,
                    coatColorHex = "#E5D3BE",
                    passiveKey = "gacha.passive.rare",
                    fallbackPassive = "Nội tại: +10% Lộc Thưởng từ thực khách"
                },
                new GachaPoolEntry
                {
                    entryId = "acc_rare_gold_bell",
                    nameKey = "gacha.acc.gold_bell",
                    fallbackName = "Chuông Vàng Chiêu Tài",
                    rarity = CatRarity.Rare,
                    kind = GachaRewardKind.Accessory,
                    accessoryId = "gold_bell",
                    starExpGrant = 35f,
                    passiveKey = "gacha.passive.rare",
                    fallbackPassive = "Nội tại: +10% Lộc Thưởng từ thực khách"
                },

                // --- TRÂN PHẨM (12%) ---
                new GachaPoolEntry
                {
                    entryId = "cat_epic_bach_mieu_anh_dao",
                    nameKey = "gacha.cat.bach_mieu_anh_dao",
                    fallbackName = "Bạch Miêu Anh Đào",
                    rarity = CatRarity.Epic,
                    kind = GachaRewardKind.Cat,
                    branchAffinityId = GameConstants.Branches.Sakura,
                    coatColorHex = "#FFE3EE",
                    rimColorHex = "#FF9CC2",
                    passiveKey = "gacha.passive.epic_sakura",
                    fallbackPassive = "Tuyệt kỹ Anh Đào Trà Viên: +20% lợi tức và tăng duyên đón khách"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_epic_hai_phong_mieu",
                    nameKey = "gacha.cat.hai_phong_mieu",
                    fallbackName = "Hải Phong Miêu",
                    rarity = CatRarity.Epic,
                    kind = GachaRewardKind.Cat,
                    branchAffinityId = GameConstants.Branches.Beach,
                    coatColorHex = "#BCE8F5",
                    rimColorHex = "#4FC3F7",
                    passiveKey = "gacha.passive.epic_beach",
                    fallbackPassive = "Tuyệt kỹ Hải Phong Trà Quán: +20% lợi tức và xua dịu khí nóng"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_epic_ngoc_lo_hoang_gia",
                    nameKey = "gacha.cat.ngoc_lo_hoang_gia",
                    fallbackName = "Ngọc Lộ Ba Tư",
                    rarity = CatRarity.Epic,
                    kind = GachaRewardKind.Cat,
                    branchAffinityId = GameConstants.Branches.Royal,
                    coatColorHex = "#F5E6D3",
                    rimColorHex = "#C69CFF",
                    passiveKey = "gacha.passive.epic_royal",
                    fallbackPassive = "Tuyệt kỹ Hoàng Gia Bính Đường: +20% lợi tức và làm hài lòng Giám Thẩm Quan"
                },
                new GachaPoolEntry
                {
                    entryId = "acc_epic_royal_crown",
                    nameKey = "gacha.acc.royal_crown",
                    fallbackName = "Vương Miện Hoàng Gia",
                    rarity = CatRarity.Epic,
                    kind = GachaRewardKind.Accessory,
                    accessoryId = "royal_crown",
                    starExpGrant = 60f,
                    passiveKey = "gacha.passive.epic",
                    fallbackPassive = "Phụ kiện Trân Phẩm tăng mạnh Lộc Thưởng và uy danh trà quán"
                },

                // --- THẦN PHẨM (3%) ---
                new GachaPoolEntry
                {
                    entryId = "cat_mythic_thien_van_linh_mieu",
                    nameKey = "gacha.cat.thien_van_linh_mieu",
                    fallbackName = "Thiên Vân Linh Miêu",
                    rarity = CatRarity.Mythic,
                    kind = GachaRewardKind.Cat,
                    branchAffinityId = GameConstants.Branches.Penthouse,
                    coatColorHex = "#FFF8E7",
                    rimColorHex = "#FFE066",
                    passiveKey = "gacha.passive.mythic",
                    fallbackPassive = "Hào quang Linh Miêu: x1.5 doanh thu và Độ Hoan Hỉ"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_mythic_hoang_kim_chieu_tai",
                    nameKey = "gacha.cat.hoang_kim_chieu_tai",
                    fallbackName = "Hoàng Kim Chiêu Tài Miêu",
                    rarity = CatRarity.Mythic,
                    kind = GachaRewardKind.Cat,
                    branchAffinityId = GameConstants.Branches.Royal,
                    coatColorHex = "#FFE082",
                    rimColorHex = "#FFD54F",
                    passiveKey = "gacha.passive.mythic",
                    fallbackPassive = "Hào quang Linh Miêu: x1.5 doanh thu và Độ Hoan Hỉ"
                },
                new GachaPoolEntry
                {
                    entryId = "cat_mythic_anh_dao_tien_mieu",
                    nameKey = "gacha.cat.anh_dao_tien_mieu",
                    fallbackName = "Anh Đào Tiên Miêu",
                    rarity = CatRarity.Mythic,
                    kind = GachaRewardKind.Cat,
                    branchAffinityId = GameConstants.Branches.Sakura,
                    coatColorHex = "#FFD1E3",
                    rimColorHex = "#FFE082",
                    passiveKey = "gacha.passive.mythic",
                    fallbackPassive = "Hào quang Linh Miêu: x1.5 doanh thu và Độ Hoan Hỉ"
                }
            };
        }

        public static GachaBannerDef GetPermanentBanner()
        {
            return new GachaBannerDef
            {
                bannerId = PermanentBannerId,
                bannerType = GachaBannerType.Permanent,
                titleKey = "gacha.banner.permanent_title",
                fallbackTitle = "Quẻ Thường Trực • Miêu Duyên Trà Quán",
                subtitleKey = "gacha.banner.permanent_sub",
                fallbackSubtitle = "Hội tụ toàn bộ linh miêu, phụ kiện quý và Linh Đan Tu Vi bốn tầng phẩm chất.",
                branchThemeId = GameConstants.Branches.Vintage,
                featuredMythicId = "cat_mythic_hoang_kim_chieu_tai",
                featuredEpicId = "cat_epic_bach_mieu_anh_dao",
                featuredRateUpChance = 0.35f
            };
        }

        public static List<GachaBannerDef> GetEventBannerRotation()
        {
            return new List<GachaBannerDef>
            {
                new GachaBannerDef
                {
                    bannerId = EventSakuraBannerId,
                    bannerType = GachaBannerType.EventBranch,
                    titleKey = "gacha.banner.event_sakura_title",
                    fallbackTitle = "Quẻ Sự Kiện • Anh Đào Tiên Duyên",
                    subtitleKey = "gacha.banner.event_sakura_sub",
                    fallbackSubtitle = "Tăng mạnh duyên triệu hồi Anh Đào Tiên Miêu và Bạch Miêu Anh Đào.",
                    branchThemeId = GameConstants.Branches.Sakura,
                    featuredMythicId = "cat_mythic_anh_dao_tien_mieu",
                    featuredEpicId = "cat_epic_bach_mieu_anh_dao",
                    featuredRateUpChance = 0.70f
                },
                new GachaBannerDef
                {
                    bannerId = EventRoyalBannerId,
                    bannerType = GachaBannerType.EventBranch,
                    titleKey = "gacha.banner.event_royal_title",
                    fallbackTitle = "Quẻ Sự Kiện • Hoàng Gia Kim Điện",
                    subtitleKey = "gacha.banner.event_royal_sub",
                    fallbackSubtitle = "Tăng mạnh duyên triệu hồi Hoàng Kim Chiêu Tài Miêu và Ngọc Lộ Ba Tư.",
                    branchThemeId = GameConstants.Branches.Royal,
                    featuredMythicId = "cat_mythic_hoang_kim_chieu_tai",
                    featuredEpicId = "cat_epic_ngoc_lo_hoang_gia",
                    featuredRateUpChance = 0.70f
                },
                new GachaBannerDef
                {
                    bannerId = EventSkylineBannerId,
                    bannerType = GachaBannerType.EventBranch,
                    titleKey = "gacha.banner.event_skyline_title",
                    fallbackTitle = "Quẻ Sự Kiện • Vân Đỉnh Linh Miêu",
                    subtitleKey = "gacha.banner.event_skyline_sub",
                    fallbackSubtitle = "Tăng mạnh duyên triệu hồi Thiên Vân Linh Miêu và Hải Phong Miêu.",
                    branchThemeId = GameConstants.Branches.Penthouse,
                    featuredMythicId = "cat_mythic_thien_van_linh_mieu",
                    featuredEpicId = "cat_epic_hai_phong_mieu",
                    featuredRateUpChance = 0.70f
                }
            };
        }

        public static GachaBannerDef GetActiveEventBanner(int rotationOverride = -1)
        {
            List<GachaBannerDef> events = GetEventBannerRotation();
            if (events.Count == 0) return GetPermanentBanner();
            int idx = rotationOverride >= 0
                ? rotationOverride % events.Count
                : (DateTime.UtcNow.DayOfYear / 3) % events.Count;
            return events[idx];
        }
    }
}
