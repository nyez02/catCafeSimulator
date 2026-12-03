using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Phần mở rộng Bảo Toàn & Chống Gian Lận của SaveManager:
/// - Tính và kiểm tra mã băm SHA256 có muối nội bộ cho GameSaveData (tương thích ngược với file save cũ chưa có hash).
/// - Kiểm tra biên hợp lý theo thời gian chơi (Anti-Cheat Sanity) trước khi đẩy lên Cloud Save / Bảng Xếp Hạng.
/// - Phân giải xung đột Local vs Cloud xác định (Deterministic Conflict Resolution) giữa WebGL / Mobile / PC.
/// </summary>
public partial class SaveManager
{
    private const string INTEGRITY_SALT = "CatCafeCozy2026_MieuTra_v1";
    private const float MAX_MONEY_PER_SECOND_BURST = 50000f;
    private const int MAX_GEMS_PER_SECOND_BURST = 500;
    private const int MAX_LEVEL_JUMP_PER_SAVE = 20;

    public static string ComputeIntegrityHash(GameSaveData data)
    {
        if (data == null) return string.Empty;

        string payload = string.Format(
            CultureInfo.InvariantCulture,
            "{0}|{1:F2}|{2}|{3}|{4:F2}|{5}|{6:F1}|{7}",
            INTEGRITY_SALT,
            data.currentMoney,
            data.pawGems,
            data.cafeLevel,
            data.lifetimeRevenue,
            data.unlockedTableCount,
            data.totalPlayTimeSeconds,
            data.lastSaveTimestamp);

        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder sb = new StringBuilder(64);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }
    }

    public static bool VerifyIntegrityHash(GameSaveData data)
    {
        if (data == null) return false;
        // Tương thích ngược với file save cũ trước khi có trường integrityHash
        if (string.IsNullOrEmpty(data.integrityHash)) return true;

        string expected = ComputeIntegrityHash(data);
        return string.Equals(data.integrityHash, expected, StringComparison.OrdinalIgnoreCase);
    }

    public static bool ValidateEconomySanity(GameSaveData previous, GameSaveData candidate, out string reason)
    {
        reason = string.Empty;
        if (candidate == null)
        {
            reason = "GameSaveData candidate is null.";
            return false;
        }

        if (float.IsNaN(candidate.currentMoney) || float.IsInfinity(candidate.currentMoney) || candidate.currentMoney < 0f)
        {
            reason = $"Invalid currentMoney={candidate.currentMoney} (expected finite >= 0).";
            return false;
        }

        if (candidate.pawGems < 0 || candidate.cafeLevel < 1)
        {
            reason = $"Invalid pawGems={candidate.pawGems} or cafeLevel={candidate.cafeLevel}.";
            return false;
        }

        if (!VerifyIntegrityHash(candidate))
        {
            reason = "Checksum integrityHash mismatch (possible tampering).";
            return false;
        }

        if (previous == null) return true;

        float elapsedSec = Mathf.Max(1f, candidate.totalPlayTimeSeconds - previous.totalPlayTimeSeconds);
        float timeStampDelta = Mathf.Max(1f, candidate.lastSaveTimestamp - previous.lastSaveTimestamp);
        float effectiveWindow = Mathf.Max(elapsedSec, timeStampDelta);

        float moneyGain = candidate.currentMoney - previous.currentMoney;
        float maxAllowedMoneyGain = Mathf.Max(250000f, effectiveWindow * MAX_MONEY_PER_SECOND_BURST);
        if (moneyGain > maxAllowedMoneyGain)
        {
            reason = $"Unrealistic money delta +{moneyGain:F0} in {effectiveWindow:F1}s (max allowed {maxAllowedMoneyGain:F0}).";
            return false;
        }

        int gemGain = candidate.pawGems - previous.pawGems;
        int maxAllowedGemGain = Mathf.Max(2500, Mathf.RoundToInt(effectiveWindow * MAX_GEMS_PER_SECOND_BURST));
        if (gemGain > maxAllowedGemGain)
        {
            reason = $"Unrealistic pawGems delta +{gemGain} in {effectiveWindow:F1}s (max allowed {maxAllowedGemGain}).";
            return false;
        }

        int levelGain = candidate.cafeLevel - previous.cafeLevel;
        if (levelGain > MAX_LEVEL_JUMP_PER_SAVE && effectiveWindow < 10f)
        {
            reason = $"Unrealistic cafeLevel jump +{levelGain} in {effectiveWindow:F1}s.";
            return false;
        }

        return true;
    }

    public static GameSaveData ResolveSaveConflict(GameSaveData local, GameSaveData cloud, out bool mergedFromBoth)
    {
        mergedFromBoth = false;
        bool localValid = local != null && VerifyIntegrityHash(local);
        bool cloudValid = cloud != null && VerifyIntegrityHash(cloud);

        if (!localValid && !cloudValid) return local ?? cloud;
        if (!localValid) return cloud;
        if (!cloudValid) return local;

        bool localHasHigherAxis = local.cafeLevel > cloud.cafeLevel ||
                                  local.lifetimeRevenue > cloud.lifetimeRevenue + 1f ||
                                  (local.ownedCatNames != null && cloud.ownedCatNames != null && local.ownedCatNames.Count > cloud.ownedCatNames.Count) ||
                                  HasMoreGachaProgress(local.gachaState, cloud.gachaState);

        bool cloudHasHigherAxis = cloud.cafeLevel > local.cafeLevel ||
                                  cloud.lifetimeRevenue > local.lifetimeRevenue + 1f ||
                                  (cloud.ownedCatNames != null && local.ownedCatNames != null && cloud.ownedCatNames.Count > local.ownedCatNames.Count) ||
                                  HasMoreGachaProgress(cloud.gachaState, local.gachaState);

        // Nếu cả 2 thiết bị đều có tiến trình vượt trội ở trục khác nhau -> hợp nhất an toàn theo mức cao nhất
        if (localHasHigherAxis && cloudHasHigherAxis)
        {
            mergedFromBoth = true;
            GameSaveData primary = cloud.lastSaveTimestamp >= local.lastSaveTimestamp ? cloud : local;
            GameSaveData secondary = primary == cloud ? local : cloud;

            GameSaveData merged = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(primary));
            merged.currentMoney = Mathf.Max(primary.currentMoney, secondary.currentMoney);
            merged.pawGems = Mathf.Max(primary.pawGems, secondary.pawGems);
            merged.cafeLevel = Mathf.Max(primary.cafeLevel, secondary.cafeLevel);
            merged.currentExp = Mathf.Max(primary.currentExp, secondary.currentExp);
            merged.unlockedTableCount = Mathf.Max(primary.unlockedTableCount, secondary.unlockedTableCount);
            merged.lifetimeRevenue = Mathf.Max(primary.lifetimeRevenue, secondary.lifetimeRevenue);
            merged.totalPlayTimeSeconds = Mathf.Max(primary.totalPlayTimeSeconds, secondary.totalPlayTimeSeconds);
            merged.lastSaveTimestamp = Math.Max(primary.lastSaveTimestamp, secondary.lastSaveTimestamp);
            merged.ownedCatNames = MergeUniqueStrings(primary.ownedCatNames, secondary.ownedCatNames);
            merged.unlockedDecorations = MergeUniqueStrings(primary.unlockedDecorations, secondary.unlockedDecorations);
            merged.hiredStaffIds = MergeUniqueStrings(primary.hiredStaffIds, secondary.hiredStaffIds);
            merged.gachaState = MergeGachaState(primary.gachaState, secondary.gachaState);
            merged.integrityHash = ComputeIntegrityHash(merged);
            return merged;
        }

        if (cloud.lastSaveTimestamp > local.lastSaveTimestamp) return cloud;
        if (local.lastSaveTimestamp > cloud.lastSaveTimestamp) return local;

        return cloud.lifetimeRevenue >= local.lifetimeRevenue ? cloud : local;
    }

    private static List<string> MergeUniqueStrings(List<string> a, List<string> b)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();

        if (a != null)
        {
            for (int i = 0; i < a.Count; i++)
            {
                if (!string.IsNullOrEmpty(a[i]) && set.Add(a[i])) result.Add(a[i]);
            }
        }
        if (b != null)
        {
            for (int i = 0; i < b.Count; i++)
            {
                if (!string.IsNullOrEmpty(b[i]) && set.Add(b[i])) result.Add(b[i]);
            }
        }
        return result;
    }

    private static bool HasMoreGachaProgress(CatCafe.Gacha.CatGachaSaveState a, CatCafe.Gacha.CatGachaSaveState b)
    {
        if (a == null) return false;
        if (b == null) return a.totalSummons > 0 || (a.ownedSummonCatIds != null && a.ownedSummonCatIds.Count > 0);
        int aOwned = a.ownedSummonCatIds != null ? a.ownedSummonCatIds.Count : 0;
        int bOwned = b.ownedSummonCatIds != null ? b.ownedSummonCatIds.Count : 0;
        return a.totalSummons > b.totalSummons || aOwned > bOwned;
    }

    private static CatCafe.Gacha.CatGachaSaveState MergeGachaState(
        CatCafe.Gacha.CatGachaSaveState primary,
        CatCafe.Gacha.CatGachaSaveState secondary)
    {
        if (primary == null) return secondary;
        if (secondary == null) return primary;

        var merged = new CatCafe.Gacha.CatGachaSaveState
        {
            summonTickets = Mathf.Max(primary.summonTickets, secondary.summonTickets),
            epicPityCount = primary.epicPityCount,
            mythicPityCount = primary.mythicPityCount,
            totalSummons = Mathf.Max(primary.totalSummons, secondary.totalSummons),
            activeEventRotationOverride = primary.activeEventRotationOverride,
            ownedSummonCatIds = MergeUniqueStrings(primary.ownedSummonCatIds, secondary.ownedSummonCatIds),
            starShards = new List<CatCafe.Gacha.CatStarShardRecord>()
        };

        var shardMap = new Dictionary<string, CatCafe.Gacha.CatStarShardRecord>(StringComparer.Ordinal);
        MergeShardListIntoMap(shardMap, primary.starShards);
        MergeShardListIntoMap(shardMap, secondary.starShards);
        foreach (var kv in shardMap)
        {
            merged.starShards.Add(kv.Value);
        }
        return merged;
    }

    private static void MergeShardListIntoMap(
        Dictionary<string, CatCafe.Gacha.CatStarShardRecord> map,
        List<CatCafe.Gacha.CatStarShardRecord> list)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            CatCafe.Gacha.CatStarShardRecord rec = list[i];
            if (rec == null || string.IsNullOrEmpty(rec.catKey)) continue;

            if (!map.TryGetValue(rec.catKey, out CatCafe.Gacha.CatStarShardRecord existing))
            {
                map[rec.catKey] = new CatCafe.Gacha.CatStarShardRecord
                {
                    catKey = rec.catKey,
                    displayName = rec.displayName,
                    shardCount = Mathf.Max(0, rec.shardCount),
                    starLevel = Mathf.Clamp(rec.starLevel, 1, 5),
                    rarity = rec.rarity
                };
            }
            else
            {
                existing.shardCount = Mathf.Max(existing.shardCount, rec.shardCount);
                existing.starLevel = Mathf.Max(existing.starLevel, Mathf.Clamp(rec.starLevel, 1, 5));
                if (rec.rarity > existing.rarity) existing.rarity = rec.rarity;
                if (string.IsNullOrEmpty(existing.displayName)) existing.displayName = rec.displayName;
            }
        }
    }
}
