/**
 * Pure Economy domain engine (server-authoritative math).
 * Unity UI sends player intent and renders the returned payout/validation results.
 */
export class EconomyEngine {
  /** @param {ReturnType<import("../config/gameConfig.mjs").loadGameCatalog>} catalog */
  constructor(catalog) {
    this.catalog = catalog;
    this.balance = catalog.balance;
  }

  /** Calculate effective customer payout including branch/recipe/VIP/gala/synergy multipliers. */
  calculateServePayout(input) {
    const basePrice = Math.max(0, Number(input.basePrice ?? 15));
    const baseTip = Math.max(0, Number(input.baseTip ?? 0));
    const recipeStar = Math.max(1, Math.min(this.balance.maxUpgradeStarLevel, Number(input.recipeStar ?? 1)));
    const pastryLevel = Math.max(1, Math.min(this.balance.maxUpgradeStarLevel, Number(input.pastryLevel ?? 1)));
    const isVip = Boolean(input.isVip);
    const isCriticSatisfied = Boolean(input.isCriticSatisfied);
    const isNightGala = Boolean(input.isNightGala);
    const isSynergyActive = Boolean(input.isSynergyActive);
    const isHeatwavePenalty = Boolean(input.isHeatwavePenalty);

    const recipeMult = 1 + (recipeStar - 1) * this.balance.recipePriceStepPercent;
    const pastryMult = 1 + (pastryLevel - 1) * this.balance.equipmentPastryStepPercent;
    const criticMult = isCriticSatisfied ? 2 : 1;
    const vipMult = isVip ? 3 : 1;
    const galaMult = isNightGala ? 3 : 1;
    const synergyMult = isSynergyActive ? 1.35 : 1;
    const tipHeatMult = isHeatwavePenalty ? 0.7 : 1;

    const effectiveTip = Math.round(baseTip * tipHeatMult * (isVip ? 2 : 1) * galaMult * (isSynergyActive ? 1.25 : 1));
    const totalMoney = Math.round((basePrice * recipeMult * pastryMult + baseTip * tipHeatMult) * criticMult * vipMult * galaMult * synergyMult);
    const expGain = isVip ? 30 * Math.max(1, Number(input.vipStarMultiplier ?? 1)) : 10;

    return { totalMoney, effectiveTip, expGain };
  }

  /** Validate & compute table unlock transaction. */
  buyTableUnlock(input) {
    const currentMoney = Number(input.currentMoney ?? 0);
    const unlockedCount = Number(input.unlockedCount ?? 2);
    const maxTables = Number(input.maxTables ?? 4);
    const tableCost = Math.max(1, Number(input.tableCost ?? 100));

    if (unlockedCount >= maxTables) {
      return { ok: false, code: "TABLE_CAP_REACHED", error: `Đã mở tối đa ${maxTables} bàn ở chi nhánh này.` };
    }
    if (currentMoney < tableCost) {
      return { ok: false, code: "INSUFFICIENT_MONEY", error: `Cần ${tableCost} Kim Xu, hiện có ${currentMoney}.` };
    }

    return {
      ok: true,
      newMoney: Math.round((currentMoney - tableCost) * 100) / 100,
      newUnlockedCount: unlockedCount + 1,
      nextTableCost: Math.round(tableCost * this.balance.tableUnlockCostMultiplier)
    };
  }

  /** Validate staff hiring using StaffCatalog as Single Source of Truth. */
  hireStaff(input) {
    const staffId = String(input.staffId ?? "");
    const currentMoney = Number(input.currentMoney ?? 0);
    const hiredIds = Array.isArray(input.hiredStaffIds) ? input.hiredStaffIds : [];
    const entry = (this.catalog.progression.staffCatalog || []).find((s) => s.staffId === staffId);

    if (!entry) {
      return { ok: false, code: "STAFF_NOT_FOUND", error: `Không tìm thấy nhân sự '${staffId}'.` };
    }
    if (hiredIds.includes(staffId)) {
      return { ok: false, code: "ALREADY_HIRED", error: `Nhân sự '${staffId}' đã được thuê.` };
    }
    if (currentMoney < entry.costMoney) {
      return { ok: false, code: "INSUFFICIENT_MONEY", error: `Cần ${entry.costMoney} Kim Xu để thuê '${staffId}', hiện có ${currentMoney}.` };
    }

    return {
      ok: true,
      staffId,
      costMoney: entry.costMoney,
      passiveIncomePerSec: entry.passiveIncomePerSec,
      newMoney: Math.round((currentMoney - entry.costMoney) * 100) / 100,
      hiredStaffIds: [...hiredIds, staffId]
    };
  }

  /** Validate & break Lucky Piggy Bank. */
  breakPiggyBank(input) {
    const balance = Math.max(0, Number(input.balance ?? 0));
    const maxCapacity = Math.max(1, Number(input.maxCapacity ?? 150));
    const bonusGemsOnBreak = Math.max(1, Number(input.bonusGemsOnBreak ?? 10));
    const minBreakAmount = Number(input.minBreakAmount ?? 10);

    if (balance < minBreakAmount) {
      return { ok: false, code: "PIGGY_TOO_LOW", error: `Hũ cần tối thiểu ${minBreakAmount} Kim Xu để đập (hiện có ${balance}).` };
    }

    const isFull = balance >= maxCapacity;
    const rewardedGems = isFull ? bonusGemsOnBreak : Math.round(bonusGemsOnBreak * (balance / maxCapacity));
    return {
      ok: true,
      jackpotMoney: Math.round(balance),
      rewardedGems,
      nextMaxCapacity: Math.round(maxCapacity * 1.25)
    };
  }

  /** Compute offline earnings capped at configured max hours. */
  calculateOfflineEarnings(input) {
    const elapsedSeconds = Math.max(0, Number(input.elapsedSeconds ?? 0));
    if (elapsedSeconds < 60) return { eligible: false, cappedSeconds: 0, offlineRevenue: 0 };

    const maxSeconds = (this.balance.maxOfflineEarningsHours || 8) * 3600;
    const cappedSeconds = Math.min(elapsedSeconds, maxSeconds);
    const catCount = Math.max(2, Number(input.catCount ?? 2));
    const offlineMultiplier = Math.max(1, Number(input.offlineMultiplier ?? 1));
    const offlineRevenue = Math.round(cappedSeconds * catCount * 0.05 * offlineMultiplier);

    return {
      eligible: offlineRevenue >= 5,
      cappedSeconds,
      offlineRevenue
    };
  }
}
