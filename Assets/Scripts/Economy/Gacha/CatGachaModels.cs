using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCafe.Gacha
{
    public enum GachaRewardKind
    {
        Cat = 0,
        Accessory = 1,
        CultivationElixir = 2
    }

    public enum GachaBannerType
    {
        Permanent = 0,
        EventBranch = 1
    }

    [Serializable]
    public class GachaPoolEntry
    {
        public string entryId;
        public string nameKey;
        public string fallbackName;
        public CatRarity rarity;
        public GachaRewardKind kind;
        public string branchAffinityId;
        public string accessoryId;
        public float starExpGrant;
        public string coatColorHex = "#F5D7B2";
        public string rimColorHex = "#FFD966";
        public string passiveKey;
        public string fallbackPassive;
    }

    [Serializable]
    public class GachaBannerDef
    {
        public string bannerId;
        public GachaBannerType bannerType;
        public string titleKey;
        public string fallbackTitle;
        public string subtitleKey;
        public string fallbackSubtitle;
        public string branchThemeId;
        public string featuredMythicId;
        public string featuredEpicId;
        public float featuredRateUpChance = 0.70f;
    }

    [Serializable]
    public class GachaPullResult
    {
        public GachaPoolEntry entry;
        public CatRarity rolledRarity;
        public bool isDuplicate;
        public bool isNewUnlock;
        public int grantedStarShards;
        public float grantedStarExp;
        public bool triggeredEpicPity;
        public bool triggeredMythicPity;
        public string resolvedDisplayName;
    }

    [Serializable]
    public class CatStarShardRecord
    {
        public string catKey;
        public string displayName;
        public int shardCount;
        public int starLevel = 1;
        public CatRarity rarity = CatRarity.Common;
    }

    [Serializable]
    public class CatGachaSaveState
    {
        public int summonTickets = 0;
        public int epicPityCount = 0;
        public int mythicPityCount = 0;
        public int totalSummons = 0;
        public int activeEventRotationOverride = -1;
        public List<string> ownedSummonCatIds = new List<string>();
        public List<CatStarShardRecord> starShards = new List<CatStarShardRecord>();
    }
}
