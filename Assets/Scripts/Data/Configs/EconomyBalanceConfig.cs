using CatCafe.Core;
using UnityEngine;

namespace CatCafe.Data.Configs
{
    /// <summary>
    /// ScriptableObject holding core cafe economy, customer timing, and piggy-bank parameters.
    /// Automatically loads from Resources/Configs/EconomyBalanceConfig with runtime fallback defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyBalanceConfig", menuName = "Cat Cafe/Configs/Economy Balance Config")]
    public class EconomyBalanceConfig : ScriptableObject
    {
        [Header("Starting Currencies")]
        public float startingMoney = 150f;
        public int startingGems = 15;

        [Header("Shop & Table Expansion")]
        public float initialTableUnlockCost = 100f;
        public float tableUnlockCostMultiplier = 1.5f;
        public float premiumFoodCost = 30f;

        [Header("Customer Economy & Timing")]
        public float baseServiceFee = 15f;
        public float baseTipAmount = 5f;
        public float vipMultiplier = 2.5f;
        public float rushHourMultiplier = 2f;
        public float nightGalaMultiplier = 3f;
        public float customerBasePatienceSec = 30f;
        public float vipPatienceBonusSec = 10f;
        public float customerBaseServeSec = 2.5f;
        public float defaultVipSpawnChance = 0.15f;

        [Header("Lucky Piggy Bank (Hu Hui Meo)")]
        public float piggyBankMaxCapacity = 150f;
        [Range(0.05f, 0.5f)] public float piggyBankTipCutRate = 0.15f;
        public int piggyBankBonusGemsOnBreak = 15;
        public float piggyBankMinBreakAmount = 10f;

        [Header("Offline & Idle")]
        public float maxOfflineEarningsHours = 8f;

        private static EconomyBalanceConfig _cached;

        public static EconomyBalanceConfig Default
        {
            get
            {
                if (_cached == null) Reload();
                return _cached;
            }
        }

        public static void Reload()
        {
            _cached = Resources.Load<EconomyBalanceConfig>(GameConstants.ResourcesPaths.EconomyConfig);
            if (_cached == null)
            {
                _cached = CreateInstance<EconomyBalanceConfig>();
                _cached.name = "EconomyBalanceConfig (Fallback)";
            }
        }
    }
}
