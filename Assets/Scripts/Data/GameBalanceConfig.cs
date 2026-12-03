using System;
using CatCafe.Core;
using UnityEngine;

namespace CatCafe.Data
{
    [Serializable]
    public class GameBalanceData
    {
        public float networkSnapshotHz = 10f;
        public int maxSyncedCats = 24;
        public int maxSyncedCustomers = 16;
        public int maxReconnectAttempts = 3;
        public int reconnectBackoffMs = 1500;
        public float coopPetRewardMoney = 8f;
        public int coopPetRewardGems = 1;
        public float coopPetHappinessBoost = 12f;
        public float coopServeRewardMoney = 15f;
        public float coopPetCooldownSec = 0.6f;
        public float coopServeCooldownSec = 0.8f;
        public int maxUpgradeStarLevel = 5;
        public float recipePriceStepPercent = 0.22f;
        public float recipeCostGrowth = 1.75f;
        public float equipmentSpeedStepPercent = 0.15f;
        public float equipmentPastryStepPercent = 0.10f;
        public float equipmentVipStepPercent = 0.04f;
        public float equipmentCoolingStepPercent = 0.25f;
        public float equipmentCostGrowth = 1.85f;
        public float maxVipBonusChance = 0.35f;
        public float maxTipMultiplierBonus = 2.5f;
        public float minHappinessDecayMultiplier = 0.45f;
        public float tableUnlockCostMultiplier = 1.5f;
        public float defaultVipSpawnChance = 0.15f;
        public float maxOfflineEarningsHours = 8f;
        public float vfxBurstLifetimeSec = 1.4f;
        public int vfxPrewarmPerType = 4;

        public float NetworkSnapshotIntervalSec => 1f / Mathf.Max(1f, networkSnapshotHz);
    }

    /// <summary>
    /// Nguồn cấu hình cân bằng duy nhất nạp từ Resources/Data/game-balance.json.
    /// Giúp tinh chỉnh kinh tế, nâng cấp, mạng Co-op & VFX mà không cần sửa số hardcode trong C#.
    /// </summary>
    public static class GameBalanceConfig
    {
        private static GameBalanceData cached;

        public static GameBalanceData Data
        {
            get
            {
                if (cached == null) Reload();
                return cached;
            }
        }

        public static void Reload()
        {
            TextAsset asset = Resources.Load<TextAsset>(GameConstants.ResourcesPaths.GameBalance);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    cached = JsonUtility.FromJson<GameBalanceData>(asset.text);
                }
                catch { cached = null; }
            }
            if (cached == null) cached = new GameBalanceData();
        }
    }
}
