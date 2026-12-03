using System;
using System.Collections.Generic;
using CatCafe.Localization;
using UnityEngine;

namespace CatCafe.Gacha
{
    /// <summary>
    /// Phần mở rộng của CatGachaManager:
    /// - Chuyển hóa Linh Hồn Sao & Đột Phá Phẩm Cấp 1 -> 5 Sao.
    /// - Tính toán nội tại thực chiến (Hiếm +10% Lộc Thưởng, Trân Phẩm kỹ năng chi nhánh, Thần Phẩm x1.5 doanh thu/hoan hỉ).
    /// - Hào quang shader CozyCatRimLit cho Linh Miêu Thần Phẩm & Lưu/Tải trạng thái.
    /// </summary>
    public partial class CatGachaManager
    {
        public static void ApplyMythicRimAura(CatAI cat, Color baseColor, Color rimColor, Shader overrideShader = null)
        {
            if (cat == null) return;
            Shader rimShader = overrideShader != null ? overrideShader : Shader.Find("CatCafe/CozyCatRimLit");
            if (rimShader == null) return;

            Renderer[] renderers = cat.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer rend = renderers[i];
                if (rend == null || rend is ParticleSystemRenderer) continue;

                Material auraMat = new Material(rimShader) { name = $"CozyCatRimLit_Mythic_{cat.catName}" };
                if (rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_BaseMap"))
                {
                    auraMat.SetTexture("_BaseMap", rend.sharedMaterial.GetTexture("_BaseMap"));
                }
                else if (rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_MainTex"))
                {
                    auraMat.SetTexture("_BaseMap", rend.sharedMaterial.GetTexture("_MainTex"));
                }

                auraMat.SetColor("_BaseColor", baseColor);
                auraMat.SetColor("_RimColor", rimColor);
                auraMat.SetFloat("_RimPower", 2.0f);
                auraMat.SetFloat("_RimStrength", 1.35f);
                rend.sharedMaterial = auraMat;
            }
        }

        private CatStarShardRecord EnsureShardRecord(string catKey, string displayName, CatRarity rarity)
        {
            CatStarShardRecord rec = starShards.Find(r => r != null && r.catKey == catKey);
            if (rec == null)
            {
                rec = new CatStarShardRecord
                {
                    catKey = catKey,
                    displayName = displayName,
                    shardCount = 0,
                    starLevel = 1,
                    rarity = rarity
                };
                starShards.Add(rec);
            }
            return rec;
        }

        public void AddStarShards(string catKey, string displayName, int amount, CatRarity rarity)
        {
            if (string.IsNullOrEmpty(catKey) || amount <= 0) return;
            CatStarShardRecord rec = EnsureShardRecord(catKey, displayName, rarity);
            rec.shardCount += amount;
        }

        public int GetStarShards(string catKey)
        {
            CatStarShardRecord rec = starShards.Find(r => r != null && r.catKey == catKey);
            return rec != null ? rec.shardCount : 0;
        }

        public int GetCatStarLevel(string catKey)
        {
            CatStarShardRecord rec = starShards.Find(r => r != null && r.catKey == catKey);
            return rec != null ? Mathf.Clamp(rec.starLevel, 1, 5) : 1;
        }

        public bool TryBreakthroughCat(string catKey)
        {
            CatStarShardRecord rec = starShards.Find(r => r != null && r.catKey == catKey);
            if (rec == null || rec.starLevel >= 5) return false;

            int cost = CatRarityHelper.GetBreakthroughShardCost(rec.starLevel);
            if (cost <= 0 || rec.shardCount < cost) return false;

            rec.shardCount -= cost;
            rec.starLevel = Mathf.Clamp(rec.starLevel + 1, 1, 5);

            if (CatManager.Instance != null)
            {
                CatAI liveCat = CatManager.Instance.GetAllCats().Find(
                    c => c != null && string.Equals(c.catName, rec.displayName, StringComparison.OrdinalIgnoreCase));
                if (liveCat != null)
                {
                    liveCat.starLevel = Mathf.Max(liveCat.starLevel, rec.starLevel);
                    CatVFXManager.Instance?.SpawnStarSparkleBurst(liveCat.transform.position + Vector3.up * 0.8f);
                }
            }

            SoundManager.Instance?.PlayUpgrade();
            ToastManager.Instance?.ShowToast(
                string.Format(
                    LocalizationManager.Tr("gacha.breakthrough.success", "{0} đã đột phá thành công lên {1} Sao!"),
                    rec.displayName,
                    rec.starLevel),
                "",
                CatRarityHelper.GetRarityColor(rec.rarity));

            OnGachaStateChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public float GetRareTipBonusMultiplier()
        {
            EnsurePoolInitialized();
            int rareCount = 0;
            for (int i = 0; i < ownedSummonCatIds.Count; i++)
            {
                GachaPoolEntry e = pool.Find(p => p.entryId == ownedSummonCatIds[i]);
                if (e != null && e.rarity >= CatRarity.Rare) rareCount++;
            }
            return 1f + Mathf.Min(0.60f, rareCount * 0.10f);
        }

        public float GetBranchSkillRevenueMultiplier(string branchId)
        {
            if (string.IsNullOrEmpty(branchId)) return 1f;
            EnsurePoolInitialized();
            for (int i = 0; i < ownedSummonCatIds.Count; i++)
            {
                GachaPoolEntry e = pool.Find(p => p.entryId == ownedSummonCatIds[i]);
                if (e != null && e.rarity >= CatRarity.Epic && e.branchAffinityId == branchId)
                {
                    return 1.20f;
                }
            }
            return 1f;
        }

        public bool HasMythicCat()
        {
            EnsurePoolInitialized();
            for (int i = 0; i < ownedSummonCatIds.Count; i++)
            {
                GachaPoolEntry e = pool.Find(p => p.entryId == ownedSummonCatIds[i]);
                if (e != null && e.rarity == CatRarity.Mythic) return true;
            }
            return false;
        }

        public float GetMythicRevenueAndHappinessMultiplier() => HasMythicCat() ? 1.5f : 1f;

        public CatGachaSaveState ExportState()
        {
            var state = new CatGachaSaveState
            {
                summonTickets = Mathf.Max(0, summonTickets),
                epicPityCount = Mathf.Clamp(epicPityCount, 0, EpicPityThreshold),
                mythicPityCount = Mathf.Clamp(mythicPityCount, 0, MythicPityThreshold),
                totalSummons = Mathf.Max(0, totalSummons),
                activeEventRotationOverride = activeEventRotationOverride,
                ownedSummonCatIds = new List<string>(ownedSummonCatIds),
                starShards = new List<CatStarShardRecord>()
            };

            for (int i = 0; i < starShards.Count; i++)
            {
                CatStarShardRecord s = starShards[i];
                if (s == null || string.IsNullOrEmpty(s.catKey)) continue;
                state.starShards.Add(new CatStarShardRecord
                {
                    catKey = s.catKey,
                    displayName = s.displayName,
                    shardCount = Mathf.Max(0, s.shardCount),
                    starLevel = Mathf.Clamp(s.starLevel, 1, 5),
                    rarity = s.rarity
                });
            }
            return state;
        }

        public void ImportState(CatGachaSaveState state)
        {
            if (state == null) return;
            summonTickets = Mathf.Max(0, state.summonTickets);
            epicPityCount = Mathf.Clamp(state.epicPityCount, 0, EpicPityThreshold);
            mythicPityCount = Mathf.Clamp(state.mythicPityCount, 0, MythicPityThreshold);
            totalSummons = Mathf.Max(0, state.totalSummons);
            activeEventRotationOverride = state.activeEventRotationOverride;
            ownedSummonCatIds = state.ownedSummonCatIds != null ? new List<string>(state.ownedSummonCatIds) : new List<string>();
            starShards = new List<CatStarShardRecord>();

            if (state.starShards != null)
            {
                for (int i = 0; i < state.starShards.Count; i++)
                {
                    CatStarShardRecord s = state.starShards[i];
                    if (s == null || string.IsNullOrEmpty(s.catKey)) continue;
                    starShards.Add(new CatStarShardRecord
                    {
                        catKey = s.catKey,
                        displayName = s.displayName,
                        shardCount = Mathf.Max(0, s.shardCount),
                        starLevel = Mathf.Clamp(s.starLevel, 1, 5),
                        rarity = s.rarity
                    });
                }
            }

            OnGachaStateChanged?.Invoke();
            SyncSummonedCatsToScene();
        }

        /// <summary>
        /// Khôi phục Phẩm Chất, Cấp Sao đột phá và Hào Quang CozyCatRimLit lên các linh miêu đang có trong quán sau khi tải Save.
        /// </summary>
        public void SyncSummonedCatsToScene()
        {
            if (CatManager.Instance == null) return;
            EnsurePoolInitialized();

            List<CatAI> activeCats = CatManager.Instance.GetAllCats();
            for (int i = 0; i < activeCats.Count; i++)
            {
                CatAI cat = activeCats[i];
                if (cat == null) continue;

                GachaPoolEntry matchedEntry = FindMatchingCatPoolEntry(cat.catName);
                if (matchedEntry != null)
                {
                    if (matchedEntry.rarity > cat.rarity)
                    {
                        cat.rarity = matchedEntry.rarity;
                    }
                    CatStarShardRecord rec = starShards.Find(r => r != null && r.catKey == matchedEntry.entryId);
                    if (rec != null)
                    {
                        cat.starLevel = Mathf.Max(cat.starLevel, Mathf.Clamp(rec.starLevel, 1, 5));
                    }
                    if (cat.rarity == CatRarity.Mythic)
                    {
                        Color coat = CatCafe.Core.GameConstants.Colors.ParseHex(matchedEntry.coatColorHex, new Color(1f, 0.92f, 0.65f));
                        Color rim = CatCafe.Core.GameConstants.Colors.ParseHex(matchedEntry.rimColorHex, new Color(1f, 0.85f, 0.30f));
                        ApplyMythicRimAura(cat, coat, rim, mythicRimShader);
                    }
                }
                else if (cat.rarity == CatRarity.Mythic)
                {
                    ApplyMythicRimAura(cat, new Color(1f, 0.92f, 0.65f), new Color(1f, 0.85f, 0.30f), mythicRimShader);
                }
            }
        }

        private GachaPoolEntry FindMatchingCatPoolEntry(string catName)
        {
            if (string.IsNullOrEmpty(catName)) return null;
            for (int i = 0; i < pool.Count; i++)
            {
                GachaPoolEntry e = pool[i];
                if (e == null || e.kind != GachaRewardKind.Cat) continue;
                string localized = LocalizationManager.Tr(e.nameKey, e.fallbackName);
                if (string.Equals(catName, localized, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(catName, e.fallbackName, StringComparison.OrdinalIgnoreCase))
                {
                    return e;
                }
            }
            return null;
        }
    }
}
