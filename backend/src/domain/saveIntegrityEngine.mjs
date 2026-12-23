import crypto from "node:crypto";

const INTEGRITY_SALT = process.env.CATCAFE_SAVE_SALT || "CatCafeTeahouse_IntegritySalt_v2";

/**
 * Save Integrity & Multi-device Merge Engine (node:crypto SHA-256).
 * Preserves achievements, daily quests, branches, wardrobe, upgrades, and gacha state.
 */
export class SaveIntegrityEngine {
  computeHash(save) {
    const canonical = JSON.stringify({
      m: Math.round((Number(save?.currentMoney ?? 0)) * 100),
      g: Number(save?.pawGems ?? 0),
      l: Number(save?.cafeLevel ?? 1),
      e: Number(save?.currentExp ?? 0),
      t: Number(save?.unlockedTableCount ?? 2),
      r: Math.round(Number(save?.lifetimeRevenue ?? 0)),
      cats: Array.isArray(save?.ownedCatNames) ? save.ownedCatNames.length : 0,
      decor: Array.isArray(save?.unlockedDecorations) ? save.unlockedDecorations.length : 0,
      staff: Array.isArray(save?.hiredStaffIds) ? save.hiredStaffIds.length : 0,
      ach: Array.isArray(save?.achievementRecords) ? save.achievementRecords.length : 0,
      q: Number(save?.dailyActivityPoints ?? 0)
    });
    return crypto.createHash("sha256").update(`${INTEGRITY_SALT}:${canonical}`).digest("hex");
  }

  signSave(save) {
    const copy = structuredClone(save || {});
    copy.integrityHash = this.computeHash(copy);
    return copy;
  }

  verifySave(save) {
    if (!save || typeof save !== "object") {
      return { valid: false, reason: "INVALID_PAYLOAD" };
    }
    const money = Number(save.currentMoney ?? 0);
    const gems = Number(save.pawGems ?? 0);
    const level = Number(save.cafeLevel ?? 1);
    if (!Number.isFinite(money) || money < 0 || money > 100_000_000) {
      return { valid: false, reason: `MONEY_OUT_OF_BOUNDS:${money}` };
    }
    if (!Number.isFinite(gems) || gems < 0 || gems > 1_000_000) {
      return { valid: false, reason: `GEMS_OUT_OF_BOUNDS:${gems}` };
    }
    if (!Number.isFinite(level) || level < 1 || level > 999) {
      return { valid: false, reason: `LEVEL_OUT_OF_BOUNDS:${level}` };
    }
    const expectedHash = this.computeHash(save);
    if (save.integrityHash && save.integrityHash !== expectedHash) {
      return { valid: false, reason: "HASH_MISMATCH", expectedHash };
    }
    return { valid: true, hash: expectedHash };
  }

  mergeSaves(localSave, cloudSave) {
    if (!localSave) return this.signSave(cloudSave);
    if (!cloudSave) return this.signSave(localSave);

    const localTs = Number(localSave.lastSaveTimestamp ?? 0);
    const cloudTs = Number(cloudSave.lastSaveTimestamp ?? 0);
    const primary = cloudTs > localTs ? cloudSave : localSave;
    const secondary = cloudTs > localTs ? localSave : cloudSave;

    const merged = structuredClone(primary);
    merged.currentMoney = Math.max(Number(localSave.currentMoney ?? 0), Number(cloudSave.currentMoney ?? 0));
    merged.pawGems = Math.max(Number(localSave.pawGems ?? 0), Number(cloudSave.pawGems ?? 0));
    merged.cafeLevel = Math.max(Number(localSave.cafeLevel ?? 1), Number(cloudSave.cafeLevel ?? 1));
    merged.lifetimeRevenue = Math.max(Number(localSave.lifetimeRevenue ?? 0), Number(cloudSave.lifetimeRevenue ?? 0));
    merged.unlockedDecorations = [...new Set([...(primary.unlockedDecorations || []), ...(secondary.unlockedDecorations || [])])];
    merged.hiredStaffIds = [...new Set([...(primary.hiredStaffIds || []), ...(secondary.hiredStaffIds || [])])];
    merged.availableCatChests = Math.max(Number(primary.availableCatChests ?? 0), Number(secondary.availableCatChests ?? 0));
    merged.openedCatChests = Math.max(Number(primary.openedCatChests ?? 0), Number(secondary.openedCatChests ?? 0));
    merged.dailyActivityPoints = Math.max(Number(primary.dailyActivityPoints ?? 0), Number(secondary.dailyActivityPoints ?? 0));
    merged.claimedDailyMilestones = [...new Set([...(primary.claimedDailyMilestones || []), ...(secondary.claimedDailyMilestones || [])])];
    merged.achievementRecords = this.mergeById(primary.achievementRecords, secondary.achievementRecords, (a, b) => ({
      id: a.id,
      currentProgress: Math.max(Number(a.currentProgress ?? 0), Number(b.currentProgress ?? 0)),
      isClaimed: Boolean(a.isClaimed || b.isClaimed)
    }));

    return this.signSave(merged);
  }

  mergeById(listA = [], listB = [], combine) {
    const map = new Map();
    for (const item of listA || []) if (item?.id) map.set(item.id, structuredClone(item));
    for (const item of listB || []) {
      if (!item?.id) continue;
      map.set(item.id, map.has(item.id) ? combine(map.get(item.id), item) : structuredClone(item));
    }
    return [...map.values()];
  }
}
