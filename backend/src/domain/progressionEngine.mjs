/**
 * Progression domain engine: shift star rating, EXP curve, branch unlock checks,
 * and 7-day login reward cycling.
 */
export class ProgressionEngine {
  /** @param {ReturnType<import("../config/gameConfig.mjs").loadGameCatalog>} catalog */
  constructor(catalog) {
    this.branches = catalog.branches;
    this.dailyRewards = catalog.progression.dailyRewards || [];
    this.dailyQuests = catalog.progression.dailyQuests || [];
    this.activityMilestones = catalog.progression.activityMilestones || [];
  }

  calculateExpRequirement(level) {
    const targetLv = Math.max(1, Math.floor(Number(level ?? 1)));
    let req = 100;
    for (let i = 1; i < targetLv; i++) {
      req = Math.round(req * 1.35);
    }
    return req;
  }

  applyExp(currentLevel, currentExp, addedExp) {
    let level = Math.max(1, Math.floor(Number(currentLevel ?? 1)));
    let exp = Math.max(0, Math.floor(Number(currentExp ?? 0))) + Math.max(0, Math.floor(Number(addedExp ?? 0)));
    let req = this.calculateExpRequirement(level);
    let levelsGained = 0;

    while (exp >= req) {
      exp -= req;
      level++;
      levelsGained++;
      req = Math.round(req * 1.35);
    }
    return { level, exp, expToNextLevel: req, levelsGained };
  }

  evaluateShiftComplete(input) {
    const branch = this.branches.find((b) => b.branchId === input.branchId) || this.branches[0];
    const revenue = Math.max(0, Number(input.shiftRevenue ?? 0));
    let stars = 0;
    if (revenue >= branch.targetRevenue3Star) stars = 3;
    else if (revenue >= branch.targetRevenue2Star) stars = 2;
    else if (revenue >= branch.targetRevenue1Star) stars = 1;

    const expReward = stars * 40;
    const gemReward = stars >= 1 ? branch.completionGems : 0;
    const bonusMoney = stars >= 1 ? branch.completionBonusMoney : 0;

    return { branchId: branch.branchId, shiftRevenue: revenue, stars, expReward, gemReward, bonusMoney };
  }

  checkBranchUnlock(input) {
    const branch = this.branches.find((b) => b.branchId === input.branchId);
    if (!branch) return { ok: false, code: "BRANCH_NOT_FOUND", error: `Không tìm thấy chi nhánh '${input.branchId}'.` };
    const totalStars = Math.max(0, Number(input.totalStars ?? 0));
    const lifetimeRevenue = Math.max(0, Number(input.lifetimeRevenue ?? 0));
    const unlocked = totalStars >= branch.requiredStars && lifetimeRevenue >= branch.requiredRevenue;

    return {
      ok: true,
      branchId: branch.branchId,
      unlocked,
      missingStars: Math.max(0, branch.requiredStars - totalStars),
      missingRevenue: Math.max(0, branch.requiredRevenue - lifetimeRevenue)
    };
  }

  getDailyReward(streakIndex) {
    if (this.dailyRewards.length === 0) return null;
    const idx = Math.abs(Math.floor(Number(streakIndex ?? 0))) % this.dailyRewards.length;
    return this.dailyRewards[idx];
  }
}
