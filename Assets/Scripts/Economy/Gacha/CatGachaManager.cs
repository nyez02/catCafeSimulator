using System;
using System.Collections.Generic;
using CatCafe.Core;
using CatCafe.Localization;
using CatCafe.Wardrobe;
using UnityEngine;

namespace CatCafe.Gacha
{
    /// <summary>
    /// Quản lý hệ thống Miêu Duyên Chiêu Triệu (Quẻ Mèo Hữu Duyên):
    /// - 4 tầng phẩm chất (Thường 55% / Hiếm 30% / Trân Phẩm 12% / Thần Phẩm 3%).
    /// - Quay đơn (1 Vé Chiêu Mèo hoặc 15 Ngọc Trảo) & Thập Liên (135 Ngọc Trảo, bảo đảm Trân Phẩm).
    /// - Bảo Hiểm Hữu Duyên (mốc 10 Trân Phẩm, mốc 50 Thần Phẩm) lưu trong GameSaveData.
    /// - Chuyển hóa trùng mèo thành Linh Hồn Sao để đột phá 1->5 sao & kích hoạt nội tại thực chiến.
    /// </summary>
    public partial class CatGachaManager : PersistentSingleton<CatGachaManager>
    {
        public const int SinglePullGemCost = 15;
        public const int TenPullGemCost = 135;
        public const int EpicPityThreshold = 10;
        public const int MythicPityThreshold = 50;

        public const double RateCommon = 0.55;
        public const double RateRare = 0.30;
        public const double RateEpic = 0.12;
        public const double RateMythic = 0.03;

        [Header("Visual Assets")]
        [SerializeField] private Shader mythicRimShader;

        [Header("Runtime State")]
        public int summonTickets = 0;
        public int epicPityCount = 0;
        public int mythicPityCount = 0;
        public int totalSummons = 0;
        public int activeEventRotationOverride = -1;

        public List<string> ownedSummonCatIds = new List<string>();
        public List<CatStarShardRecord> starShards = new List<CatStarShardRecord>();

        private List<GachaPoolEntry> pool = new List<GachaPoolEntry>();

        /// <summary>
        /// Cho phép tiêm nguồn số ngẫu nhiên [0, 1) khi chạy kiểm thử tự động.
        /// </summary>
        public Func<double> RngProvider { get; set; }

        public event Action OnGachaStateChanged;
        public event Action<List<GachaPullResult>> OnSummonCompleted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        protected override void OnSingletonAwake()
        {
            EnsurePoolInitialized();
        }

        public void EnsurePoolInitialized()
        {
            if (pool == null || pool.Count == 0)
            {
                pool = CatGachaCatalog.BuildDefaultPool();
            }
        }

        public List<GachaPoolEntry> GetPool()
        {
            EnsurePoolInitialized();
            return pool;
        }

        public GachaBannerDef GetBanner(string bannerId)
        {
            if (string.IsNullOrEmpty(bannerId) || bannerId == CatGachaCatalog.PermanentBannerId)
            {
                return CatGachaCatalog.GetPermanentBanner();
            }

            List<GachaBannerDef> events = CatGachaCatalog.GetEventBannerRotation();
            GachaBannerDef found = events.Find(b => b.bannerId == bannerId);
            return found ?? CatGachaCatalog.GetActiveEventBanner(activeEventRotationOverride);
        }

        public GachaBannerDef GetActiveEventBanner()
        {
            return CatGachaCatalog.GetActiveEventBanner(activeEventRotationOverride);
        }

        public int GetPullsUntilEpicPity() => Mathf.Max(1, EpicPityThreshold - epicPityCount);
        public int GetPullsUntilMythicPity() => Mathf.Max(1, MythicPityThreshold - mythicPityCount);

        public void AddSummonTickets(int amount)
        {
            if (amount <= 0) return;
            summonTickets += amount;
            OnGachaStateChanged?.Invoke();
        }

        public bool CanAffordSingle()
        {
            if (summonTickets >= 1) return true;
            return GameManager.Instance != null && GameManager.Instance.pawGems >= SinglePullGemCost;
        }

        public bool CanAffordTenPull()
        {
            if (summonTickets >= 10) return true;
            return GameManager.Instance != null && GameManager.Instance.pawGems >= TenPullGemCost;
        }

        /// <summary>
        /// Hàm thuần tính toán Phẩm Chất từ số ngẫu nhiên [0,1) cùng hai mốc Bảo Hiểm 10 và 50.
        /// </summary>
        public static CatRarity RollRarityWithPity(
            double rollValue,
            ref int currentEpicPity,
            ref int currentMythicPity,
            out bool triggeredEpicPity,
            out bool triggeredMythicPity)
        {
            triggeredEpicPity = false;
            triggeredMythicPity = false;

            int nextEpicPity = currentEpicPity + 1;
            int nextMythicPity = currentMythicPity + 1;

            CatRarity result;
            if (nextMythicPity >= MythicPityThreshold)
            {
                result = CatRarity.Mythic;
                triggeredMythicPity = true;
            }
            else
            {
                double clamped = rollValue < 0.0 ? 0.0 : (rollValue >= 1.0 ? 0.999999 : rollValue);
                if (clamped < RateMythic)
                {
                    result = CatRarity.Mythic;
                }
                else if (clamped < RateMythic + RateEpic)
                {
                    result = CatRarity.Epic;
                }
                else if (clamped < RateMythic + RateEpic + RateRare)
                {
                    result = CatRarity.Rare;
                }
                else
                {
                    result = CatRarity.Common;
                }

                if (nextEpicPity >= EpicPityThreshold && result < CatRarity.Epic)
                {
                    result = CatRarity.Epic;
                    triggeredEpicPity = true;
                }
            }

            if (result == CatRarity.Mythic)
            {
                currentMythicPity = 0;
                currentEpicPity = 0;
            }
            else if (result == CatRarity.Epic)
            {
                currentEpicPity = 0;
                currentMythicPity = nextMythicPity;
            }
            else
            {
                currentEpicPity = nextEpicPity;
                currentMythicPity = nextMythicPity;
            }

            return result;
        }

        public GachaPullResult PullSingle(string bannerId = null, bool bypassCurrencyCheck = false)
        {
            EnsurePoolInitialized();
            if (!bypassCurrencyCheck && !TrySpendSingleCost())
            {
                ToastManager.Instance?.ShowToast(
                    LocalizationManager.Tr("gacha.err.not_enough_single", "Chưa đủ 15 Ngọc Trảo hoặc 1 Vé Chiêu Mèo để gieo quẻ!"),
                    "",
                    new Color(0.79f, 0.29f, 0.24f, 0.96f));
                return null;
            }

            GachaBannerDef banner = GetBanner(bannerId);
            GachaPullResult result = ExecuteOneRoll(banner, forceAtLeastEpic: false);
            List<GachaPullResult> batch = new List<GachaPullResult> { result };

            FinalizeSummonBatch(batch);
            return result;
        }

        public List<GachaPullResult> PullTen(string bannerId = null, bool bypassCurrencyCheck = false)
        {
            EnsurePoolInitialized();
            if (!bypassCurrencyCheck && !TrySpendTenPullCost())
            {
                ToastManager.Instance?.ShowToast(
                    LocalizationManager.Tr("gacha.err.not_enough_ten", "Cần 135 Ngọc Trảo hoặc 10 Vé Chiêu Mèo cho Thập Liên Chiêu Triệu!"),
                    "",
                    new Color(0.79f, 0.29f, 0.24f, 0.96f));
                return null;
            }

            GachaBannerDef banner = GetBanner(bannerId);
            List<GachaPullResult> results = new List<GachaPullResult>(10);
            bool hasEpicOrHigher = false;

            for (int i = 0; i < 10; i++)
            {
                bool forceEpic = (i == 9 && !hasEpicOrHigher);
                GachaPullResult res = ExecuteOneRoll(banner, forceEpic);
                if (res.rolledRarity >= CatRarity.Epic) hasEpicOrHigher = true;
                results.Add(res);
            }

            FinalizeSummonBatch(results);
            return results;
        }

        private bool TrySpendSingleCost()
        {
            if (summonTickets >= 1)
            {
                summonTickets--;
                return true;
            }
            return GameManager.Instance != null && GameManager.Instance.SpendGems(SinglePullGemCost);
        }

        private bool TrySpendTenPullCost()
        {
            if (summonTickets >= 10)
            {
                summonTickets -= 10;
                return true;
            }
            return GameManager.Instance != null && GameManager.Instance.SpendGems(TenPullGemCost);
        }

        private GachaPullResult ExecuteOneRoll(GachaBannerDef banner, bool forceAtLeastEpic)
        {
            double roll = NextRandomDouble();
            CatRarity rarity = RollRarityWithPity(
                roll,
                ref epicPityCount,
                ref mythicPityCount,
                out bool hitEpicPity,
                out bool hitMythicPity);

            if (forceAtLeastEpic && rarity < CatRarity.Epic)
            {
                rarity = CatRarity.Epic;
                epicPityCount = 0;
                hitEpicPity = true;
            }

            totalSummons++;
            GachaPoolEntry entry = SelectPoolEntry(banner, rarity);
            return GrantEntryReward(entry, rarity, hitEpicPity, hitMythicPity);
        }

        private GachaPoolEntry SelectPoolEntry(GachaBannerDef banner, CatRarity rarity)
        {
            List<GachaPoolEntry> candidates = pool.FindAll(e => e.rarity == rarity);
            if (candidates.Count == 0) candidates = pool;

            if (banner != null && NextRandomDouble() < banner.featuredRateUpChance)
            {
                string featuredId = rarity == CatRarity.Mythic ? banner.featuredMythicId
                    : (rarity == CatRarity.Epic ? banner.featuredEpicId : string.Empty);

                if (!string.IsNullOrEmpty(featuredId))
                {
                    GachaPoolEntry featured = candidates.Find(c => c.entryId == featuredId);
                    if (featured != null) return featured;
                }
            }

            int index = Mathf.Clamp((int)(NextRandomDouble() * candidates.Count), 0, candidates.Count - 1);
            return candidates[index];
        }

        private GachaPullResult GrantEntryReward(GachaPoolEntry entry, CatRarity rarity, bool hitEpicPity, bool hitMythicPity)
        {
            string displayName = LocalizationManager.Tr(entry.nameKey, entry.fallbackName);
            var res = new GachaPullResult
            {
                entry = entry,
                rolledRarity = rarity,
                triggeredEpicPity = hitEpicPity,
                triggeredMythicPity = hitMythicPity,
                resolvedDisplayName = displayName
            };

            if (entry.kind == GachaRewardKind.Cat)
            {
                bool alreadyOwned = IsCatOwned(entry.entryId, displayName);
                if (alreadyOwned)
                {
                    int shards = CatRarityHelper.GetDuplicateShardReward(rarity);
                    res.isDuplicate = true;
                    res.grantedStarShards = shards;
                    AddStarShards(entry.entryId, displayName, shards, rarity);
                }
                else
                {
                    res.isNewUnlock = true;
                    if (!ownedSummonCatIds.Contains(entry.entryId))
                    {
                        ownedSummonCatIds.Add(entry.entryId);
                    }
                    EnsureShardRecord(entry.entryId, displayName, rarity);
                    SpawnSummonedCatInCafe(entry, displayName);
                }
            }
            else if (entry.kind == GachaRewardKind.Accessory)
            {
                bool alreadyOwned = CatWardrobeManager.Instance != null && CatWardrobeManager.Instance.IsOwned(entry.accessoryId);
                if (alreadyOwned)
                {
                    res.isDuplicate = true;
                    res.grantedStarExp = Mathf.Max(20f, entry.starExpGrant);
                    GrantStarExpToAllCats(res.grantedStarExp);
                }
                else
                {
                    res.isNewUnlock = true;
                    CatWardrobeManager.Instance?.GrantAccessory(entry.accessoryId);
                }
            }
            else
            {
                res.grantedStarExp = Mathf.Max(20f, entry.starExpGrant);
                GrantStarExpToAllCats(res.grantedStarExp);
            }

            return res;
        }

        private void FinalizeSummonBatch(List<GachaPullResult> results)
        {
            CatRarity highest = CatRarity.Common;
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i] != null && results[i].rolledRarity > highest)
                {
                    highest = results[i].rolledRarity;
                }
            }

            TriggerSummonWorldVFX(highest);
            OnGachaStateChanged?.Invoke();
            OnSummonCompleted?.Invoke(results);
            SaveManager.Instance?.SaveGame();
        }

        private void TriggerSummonWorldVFX(CatRarity highestRarity)
        {
            if (CatVFXManager.Instance == null) return;
            Camera cam = Camera.main;
            Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 3f : Vector3.zero;
            Color rarityColor = CatRarityHelper.GetRarityColor(highestRarity);
            CatVFXManager.Instance.SpawnRaritySummonBurst(vfxPos, rarityColor, highestRarity == CatRarity.Mythic);

            if (highestRarity >= CatRarity.Epic)
            {
                CafeCameraController.Instance?.TriggerShake(highestRarity == CatRarity.Mythic ? 0.18f : 0.10f, 0.22f);
            }
        }

        public bool IsCatOwned(string entryId, string displayName)
        {
            if (!string.IsNullOrEmpty(entryId) && ownedSummonCatIds.Contains(entryId)) return true;
            if (CatManager.Instance == null || string.IsNullOrEmpty(displayName)) return false;

            foreach (CatAI cat in CatManager.Instance.GetAllCats())
            {
                if (cat != null && string.Equals(cat.catName, displayName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private void SpawnSummonedCatInCafe(GachaPoolEntry entry, string displayName)
        {
            if (CatManager.Instance == null) return;
            CatData runtimeData = ScriptableObject.CreateInstance<CatData>();
            runtimeData.catName = displayName;
            runtimeData.breed = displayName;
            runtimeData.rarity = entry.rarity;
            runtimeData.purchaseCost = 100;

            CatAI spawned = CatManager.Instance.SpawnCat(runtimeData);
            if (spawned == null) return;

            spawned.rarity = entry.rarity;
            spawned.catName = displayName;

            if (entry.rarity == CatRarity.Mythic)
            {
                Color coat = GameConstants.Colors.ParseHex(entry.coatColorHex, new Color(1f, 0.92f, 0.65f));
                Color rim = GameConstants.Colors.ParseHex(entry.rimColorHex, new Color(1f, 0.85f, 0.30f));
                ApplyMythicRimAura(spawned, coat, rim, mythicRimShader);
            }
        }

        private void GrantStarExpToAllCats(float exp)
        {
            if (CatManager.Instance == null || exp <= 0f) return;
            foreach (CatAI cat in CatManager.Instance.GetAllCats())
            {
                if (cat != null)
                {
                    cat.AddStarExp(exp);
                    cat.happiness = Mathf.Min(100f, cat.happiness + 12f);
                }
            }
        }

        private double NextRandomDouble()
        {
            if (RngProvider != null) return RngProvider();
            return UnityEngine.Random.value;
        }
    }
}
